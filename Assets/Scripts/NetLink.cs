using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

/// Sunucu/boks_relay.py ile aynı çerçeve: 4 bayt uzunluk + 1 bayt tür + veri.
public class NetLink
{
    public const int Port = 47800, MaxFrame = 32 * 1024;
    public readonly ConcurrentQueue<KeyValuePair<char, byte[]>> In = new ConcurrentQueue<KeyValuePair<char, byte[]>>();
    readonly BlockingCollection<byte[]> outgoing = new BlockingCollection<byte[]>(512);
    TcpClient tcp;
    volatile bool closed;
    public bool Closed => closed;
    public string Error { get; private set; } = "";

    public void Connect(string host, int port)
    {
        var t = new Thread(() =>
        {
            try
            {
                tcp = new TcpClient();
                var ar = tcp.BeginConnect(host, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(6000)) throw new Exception("zaman aşımı");
                tcp.EndConnect(ar);
                tcp.NoDelay = true;
                new Thread(Writer) { IsBackground = true }.Start();
                In.Enqueue(new KeyValuePair<char, byte[]>('+', Array.Empty<byte>())); // bağlandı
                Reader();
            }
            catch (Exception e) { Error = e.Message; }
            Close();
        }) { IsBackground = true };
        t.Start();
    }

    public void Send(char kind, byte[] data, int count = -1)
    {
        if (closed) return;
        outgoing.TryAdd(Frame(kind, data, count < 0 ? data.Length : count)); // kuyruk doluysa kareyi at
    }

    public static byte[] Frame(char kind, byte[] d, int n)
    {
        var f = new byte[n + 5];
        int len = n + 1;
        f[0] = (byte)(len >> 24); f[1] = (byte)(len >> 16); f[2] = (byte)(len >> 8); f[3] = (byte)len; f[4] = (byte)kind;
        Buffer.BlockCopy(d, 0, f, 5, n);
        return f;
    }

    void Writer()
    {
        try
        {
            var s = tcp.GetStream();
            while (!closed) { if (outgoing.TryTake(out var f, 500)) s.Write(f, 0, f.Length); }
        }
        catch { Close(); }
    }

    void Reader()
    {
        var s = tcp.GetStream();
        while (!closed && ReadFrame(s, out char k, out byte[] d)) In.Enqueue(new KeyValuePair<char, byte[]>(k, d));
    }

    public static bool ReadFrame(NetworkStream s, out char kind, out byte[] data)
    {
        kind = '\0'; data = null;
        var h = new byte[4];
        if (!Fill(s, h, 4)) return false;
        int n = (h[0] << 24) | (h[1] << 16) | (h[2] << 8) | h[3];
        if (n < 1 || n > MaxFrame) return false;
        var b = new byte[n];
        if (!Fill(s, b, n)) return false;
        kind = (char)b[0];
        data = new byte[n - 1];
        Buffer.BlockCopy(b, 1, data, 0, n - 1);
        return true;
    }

    static bool Fill(NetworkStream s, byte[] b, int n)
    {
        int got = 0;
        while (got < n)
        {
            int k = s.Read(b, got, n - got);
            if (k <= 0) return false;
            got += k;
        }
        return true;
    }

    public void Close()
    {
        if (closed) return;
        closed = true;
        try { tcp?.Close(); } catch { }
    }

    /// Bu cihazın yerel ağ adresi.
    public static string LocalIp()
    {
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var a in ni.GetIPProperties().UnicastAddresses)
                {
                    if (a.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    string s = a.Address.ToString();
                    if (s.StartsWith("192.168.") || s.StartsWith("10.") || IsPrivate172(a.Address)) return s;
                }
            }
        }
        catch { }
        return "?";
    }

    static bool IsPrivate172(IPAddress a) { var b = a.GetAddressBytes(); return b[0] == 172 && b[1] >= 16 && b[1] < 32; }
}

/// Wi-Fi odası: kurucunun cihazında çalışan küçük aktarıcı (tek oda).
public class LocalRelay
{
    class Peer { public TcpClient Tcp; public NetworkStream S; public int Id; public readonly BlockingCollection<byte[]> Out = new BlockingCollection<byte[]>(512); }
    readonly object gate = new object();
    readonly Dictionary<int, Peer> clients = new Dictionary<int, Peer>();
    Peer host;
    TcpListener listener;
    volatile bool stop;

    public bool Start(int port, out string error)
    {
        error = "";
        try { listener = new TcpListener(IPAddress.Any, port); listener.Start(); }
        catch (Exception e) { error = e.Message; return false; }
        new Thread(() =>
        {
            while (!stop)
            {
                try { var t = listener.AcceptTcpClient(); new Thread(() => Serve(t)) { IsBackground = true }.Start(); }
                catch { if (stop) return; Thread.Sleep(50); }
            }
        }) { IsBackground = true }.Start();
        return true;
    }

    void Put(Peer p, char k, byte[] d) { if (p != null) p.Out.TryAdd(NetLink.Frame(k, d, d.Length)); }

    void Serve(TcpClient t)
    {
        var p = new Peer { Tcp = t, Id = -1 };
        try
        {
            t.NoDelay = true; t.ReceiveTimeout = 25000;
            p.S = t.GetStream();
            new Thread(() =>
            {
                try { while (!stop) if (p.Out.TryTake(out var f, 500)) p.S.Write(f, 0, f.Length); else if (!t.Connected) return; }
                catch { try { t.Close(); } catch { } }
            }) { IsBackground = true }.Start();
            bool local = IPAddress.IsLoopback(((IPEndPoint)t.Client.RemoteEndPoint).Address);
            while (!stop && NetLink.ReadFrame(p.S, out char k, out byte[] d))
                lock (gate)
                {
                    if (k == 'P') Put(p, 'P', d);
                    else if (k == 'O') { }
                    else if (k == 'H' && host == null && p.Id < 0 && local) { host = p; p.Id = 0; Put(p, 'C', Encoding.ASCII.GetBytes("WIFI")); } // yalnızca bu cihaz kurucu olabilir
                    else if (k == 'J' && p.Id < 0)
                    {
                        if (host == null || clients.Count >= 7) { Put(p, 'E', Encoding.UTF8.GetBytes("Oda dolu")); break; }
                        int id = 1; while (clients.ContainsKey(id)) id++;
                        p.Id = id; clients[id] = p;
                        Put(p, 'I', new[] { (byte)id }); Put(host, 'N', new[] { (byte)id });
                    }
                    else if (k == 'D' && p == host && d.Length > 0)
                    {
                        var body = new byte[d.Length - 1]; Buffer.BlockCopy(d, 1, body, 0, body.Length);
                        if (d[0] == 255) foreach (var c in clients.Values) Put(c, 'D', body);
                        else if (clients.TryGetValue(d[0], out var one)) Put(one, 'D', body);
                    }
                    else if (k == 'D' && p.Id > 0)
                    {
                        var body = new byte[d.Length + 1]; body[0] = (byte)p.Id; Buffer.BlockCopy(d, 0, body, 1, d.Length);
                        Put(host, 'D', body);
                    }
                    else break;
                }
        }
        catch { }
        lock (gate)
        {
            if (p == host) { foreach (var c in clients.Values) Put(c, 'X', Array.Empty<byte>()); host = null; }
            else if (p.Id > 0 && clients.Remove(p.Id)) Put(host, 'L', new[] { (byte)p.Id });
        }
        Thread.Sleep(100);
        try { t.Close(); } catch { }
    }

    public void Stop()
    {
        stop = true;
        try { listener?.Stop(); } catch { }
        lock (gate) { foreach (var c in clients.Values) try { c.Tcp.Close(); } catch { } try { host?.Tcp.Close(); } catch { } }
    }
}

/// Aynı Wi-Fi'deki odaları duyurur / dinler. (iOS yayın izni vermezse IP ile katılınır.)
public class LanBeacon
{
    public const int Port = 47801;
    public class Found { public string Ip, Name; public bool Open; public DateTime Seen; public bool Fresh => (DateTime.UtcNow - Seen).TotalSeconds < 4; }
    public volatile bool OpenFlag = true;
    public readonly ConcurrentDictionary<string, Found> Rooms = new ConcurrentDictionary<string, Found>();
    UdpClient udp;
    volatile bool stop;

    public void Announce(string name)
    {
        new Thread(() =>
        {
            try
            {
                udp = new UdpClient { EnableBroadcast = true };
                while (!stop)
                {
                    var d = Encoding.UTF8.GetBytes("BOKS1|" + name + "|" + NetGame.Version + "|" + (OpenFlag ? "1" : "0"));
                    try { udp.Send(d, d.Length, new IPEndPoint(IPAddress.Broadcast, Port)); } catch { }
                    try { udp.Send(d, d.Length, new IPEndPoint(IPAddress.Loopback, Port)); } catch { }
                    Thread.Sleep(1000);
                }
            }
            catch { }
        }) { IsBackground = true }.Start();
    }

    public void Listen()
    {
        new Thread(() =>
        {
            try
            {
                udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
                while (!stop)
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var d = udp.Receive(ref from);
                    if (d.Length > 80) continue;
                    var p = Encoding.UTF8.GetString(d).Split('|');
                    if (p.Length < 4 || p[0] != "BOKS1" || p[2] != NetGame.Version.ToString() || Rooms.Count > 30) continue;
                    string ip = from.Address.ToString();
                    Rooms[ip] = new Found { Ip = ip, Name = p[1], Open = p[3] == "1", Seen = DateTime.UtcNow };
                }
            }
            catch { }
        }) { IsBackground = true }.Start();
    }

    public void Stop() { stop = true; try { udp?.Close(); } catch { } }
}

