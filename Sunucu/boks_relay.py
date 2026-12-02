#!/usr/bin/env python3
"""Boks Parti aktarma sunucusu. Yalnızca Python 3.8+ standart kütüphanesi gerekir.

Oda kuran oyuncu oyunu çalıştırır; sunucu sadece mesajları odadakiler arasında taşır.
Çerçeve: 4 bayt uzunluk (big endian) + 1 bayt tür + veri
  istemci -> sunucu: H[sürüm, açık] oda kur | J<kod> katıl | Q<sürüm> açık oda bul, yoksa kur
                     O<0/1> oda açık mı (kurucu) | D veri | P nabız
  sunucu -> istemci: C<kod> oda açıldı | I<id> katıldın | N<id> yeni oyuncu | L<id> ayrıldı
                     D veri | E<mesaj> hata | X oda kapandı | P nabız
Kurucunun D verisi: 1 bayt hedef (255 = herkes) + içerik. Kurucuya gelen D: 1 bayt gönderen + içerik.
"""
import argparse, asyncio, logging, secrets, time

ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
MAX_FRAME = 32 * 1024
MAX_CLIENTS = 7
MAX_ROOMS = 300
MAX_PER_IP = 12
RATE_BYTES = 400 * 1024      # bağlantı başına saniyede
IDLE_SECONDS = 25
MAX_BUFFER = 256 * 1024      # yavaş istemcide biriken veri sınırı
JOIN_TRIES = 8               # bir IP'nin dakikada yanlış kod hakkı

rooms, per_ip, bad_joins = {}, {}, {}
log = logging.getLogger("boks")


class Room:
    def __init__(self, code, host, version=0, is_open=False):
        self.code, self.host, self.clients = code, host, {}
        self.version, self.open = version, is_open


def frame(kind, payload=b""):
    return (len(payload) + 1).to_bytes(4, "big") + kind + payload


class Peer:
    def __init__(self, reader, writer, ip):
        self.r, self.w, self.ip = reader, writer, ip
        self.room, self.id = None, 0     # id 0 = kurucu
        self.tokens, self.stamp = float(RATE_BYTES), time.monotonic()

    def send(self, kind, payload=b""):
        if self.w.is_closing():
            return
        if self.w.transport.get_write_buffer_size() > MAX_BUFFER:
            self.w.transport.abort()     # çok geride kalan bağlantıyı bırak
            return
        self.w.write(frame(kind, payload))

    def allow(self, n):
        now = time.monotonic()
        self.tokens = min(RATE_BYTES, self.tokens + (now - self.stamp) * RATE_BYTES)
        self.stamp = now
        self.tokens -= n
        return self.tokens >= 0


def new_code():
    while True:
        c = "".join(secrets.choice(ALPHABET) for _ in range(5))
        if c not in rooms:
            return c


def join_allowed(ip):
    now = time.monotonic()
    recent = [t for t in bad_joins.get(ip, []) if now - t < 60]
    bad_joins[ip] = recent
    return len(recent) < JOIN_TRIES


def create(peer, version, is_open):
    if len(rooms) >= MAX_ROOMS:
        peer.send(b"E", "Sunucu dolu".encode())
        return False
    code = new_code()
    peer.room = rooms[code] = Room(code, peer, version, is_open)
    peer.send(b"C", code.encode())
    log.info("oda acildi, toplam=%d", len(rooms))
    return True


def enter(peer, room):
    peer.id = next(i for i in range(1, 255) if i not in room.clients)
    peer.room = room
    room.clients[peer.id] = peer
    peer.send(b"I", bytes([peer.id]))
    room.host.send(b"N", bytes([peer.id]))


def find_open(version):
    """Aynı sürümde, açık, yeri olan odalardan en kalabalığı."""
    best = None
    for room in rooms.values():
        if not room.open or room.version != version or len(room.clients) >= MAX_CLIENTS or room.host.w.is_closing():
            continue
        if best is None or len(room.clients) > len(best.clients):
            best = room
    return best


def handle(peer, kind, data):
    """False dönerse bağlantı kapanır."""
    if kind == b"P":
        peer.send(b"P")
    elif kind == b"H" and peer.room is None:
        # eski sürümler boş H yollar: oda gizli kalır
        return create(peer, data[0] if data else 0, len(data) > 1 and data[1] == 1)
    elif kind == b"Q" and peer.room is None and data:
        room = find_open(data[0])
        if room is None:
            return create(peer, data[0], True)
        enter(peer, room)
        log.info("hizli giris, odada=%d", len(room.clients) + 1)
    elif kind == b"O" and peer.room is not None and peer is peer.room.host and data:
        peer.room.open = data[0] == 1
    elif kind == b"J" and peer.room is None:
        if not join_allowed(peer.ip):
            peer.send(b"E", "Çok fazla deneme, bir dakika bekle".encode())
            return False
        code = data[:8].decode("ascii", "ignore").upper()
        room = rooms.get(code)
        if room is None:
            bad_joins.setdefault(peer.ip, []).append(time.monotonic())
            peer.send(b"E", "Oda bulunamadı".encode())
            return False
        if len(room.clients) >= MAX_CLIENTS:
            peer.send(b"E", "Oda dolu".encode())
            return False
        enter(peer, room)
    elif kind == b"D" and peer.room is not None and data:
        room = peer.room
        if peer is room.host:
            target, body = data[0], data[1:]
            if target == 255:
                for c in list(room.clients.values()):
                    c.send(b"D", body)
            elif target in room.clients:
                room.clients[target].send(b"D", body)
        else:
            room.host.send(b"D", bytes([peer.id]) + data)
    else:
        return False
    return True


def leave(peer):
    room, peer.room = peer.room, None
    if room is None:
        return
    if peer is room.host:
        rooms.pop(room.code, None)
        for c in list(room.clients.values()):
            c.room = None
            c.send(b"X")
            c.w.close()
        log.info("oda kapandi, toplam=%d", len(rooms))
    elif room.clients.pop(peer.id, None):
        room.host.send(b"L", bytes([peer.id]))


async def serve(reader, writer):
    ip = (writer.get_extra_info("peername") or ("?",))[0]
    if per_ip.get(ip, 0) >= MAX_PER_IP:
        writer.close()
        return
    per_ip[ip] = per_ip.get(ip, 0) + 1
    sock = writer.get_extra_info("socket")
    if sock is not None:
        import socket
        sock.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
    peer = Peer(reader, writer, ip)
    why = "?"
    try:
        while True:
            head = await asyncio.wait_for(reader.readexactly(4), IDLE_SECONDS)
            n = int.from_bytes(head, "big")
            if not 1 <= n <= MAX_FRAME:
                why = "gecersiz cerceve"
                break
            if not peer.allow(n + 4):
                why = "hiz siniri"
                break
            body = await asyncio.wait_for(reader.readexactly(n), IDLE_SECONDS)
            if not handle(peer, body[:1], body[1:]):
                why = "gecersiz istek"
                break
    except asyncio.IncompleteReadError:
        why = "karsi taraf kapatti"
    except asyncio.TimeoutError:
        why = "sessiz kaldi"
    except (ConnectionError, OSError) as e:
        why = type(e).__name__
    finally:
        if peer.room is not None:
            log.info("%s ayrildi: %s", "kurucu" if peer is peer.room.host else "misafir", why)
        leave(peer)
        per_ip[ip] -= 1
        if per_ip[ip] <= 0:
            del per_ip[ip]
        try:
            await asyncio.wait_for(writer.drain(), 1)
        except Exception:
            pass
        writer.close()


async def cleanup():
    while True:
        await asyncio.sleep(120)
        now = time.monotonic()
        for ip in [k for k, v in bad_joins.items() if not any(now - t < 60 for t in v)]:
            del bad_joins[ip]


async def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--host", default="0.0.0.0")
    ap.add_argument("--port", type=int, default=47800)
    a = ap.parse_args()
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(message)s")
    server = await asyncio.start_server(serve, a.host, a.port, limit=MAX_FRAME * 2)
    task = asyncio.create_task(cleanup())
    log.info("dinleniyor %s:%d", a.host, a.port)
    async with server:
        await server.serve_forever()
    task.cancel()


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass
