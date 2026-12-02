using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// Takma adlar.
public static class Names
{
    static readonly string[] A = { "Tatlı", "Deli", "Uykulu", "Çılgın", "Paslı", "Gürbüz", "Tombik", "Sessiz", "Turbo", "Yaman", "Kıtır", "Acar" };
    static readonly string[] B = { "Kroşe", "Nakavt", "Dirsek", "Tekme", "Kafes", "Gonk", "Yumruk", "Aparkat", "Havlu", "Kemer", "Gard" };
    static readonly string[] Bots =
    {
        "Kroşe Kamil", "Nakavt Nuri", "Dirsek Dilek", "Gonk Gönül", "Havlu Atan", "Aparkat Aslı", "Tekme Tekin", "Çelme Çetin",
        "Minder Müjde", "Kafes Kadir", "Bandaj Banu", "Yumruk Yeter", "Gardsız Galip", "Çene Cemil", "Salto Saliha", "Kemer Kenan",
        "Şişko Şaban", "Ters Tarık", "Ring Rıza", "Faul Fatoş", "Kaval Kazım", "Buz Torbası", "Dişlik Dursun", "Tur Atan"
    };
    public static string Random() => A[UnityEngine.Random.Range(0, A.Length)] + " " + B[UnityEngine.Random.Range(0, B.Length)];
    /// Maçta tekrar etmeyen bot adı.
    public static string Bot(List<Fighter> used)
    {
        for (int t = 0; t < 60; t++)
        {
            string n = Bots[UnityEngine.Random.Range(0, Bots.Length)];
            bool ok = true;
            foreach (var f in used) if (f != null && f.DisplayName == n) ok = false;
            if (ok) return n;
        }
        return "Bot";
    }
    public static string ForSlot(int i) => Bots[i * 5 % Bots.Length];
}

public class NetPlayer
{
    public int Id; public string Name = "Oyuncu"; public int Look; public int Rating = global::Rating.Start;
    public readonly NetSeat Seat = new NetSeat();
}

/// Uzak oyuncunun ham tuşları; kombolar kurucuda çözülür.
public class NetSeat : ISeatInput, IComboInput
{
    public ComboDriver Combo { get; } = new ComboDriver();
    public Vector3 Stick, Dash; public byte DashN;
    Pad now, pending; byte dashSeen; bool init;

    /// Aynı karede birden çok paket gelse bile kısa basış kaybolmaz.
    public void Push(Pad p) { pending |= p; now = p; }

    public SeatIntent Read(Fighter b, Seat s)
    {
        if (!init) { init = true; dashSeen = DashN; }
        var i = new SeatIntent { Stick = Stick };
        if (DashN != dashSeen) { dashSeen = DashN; i.Dodge = true; if (Dash.sqrMagnitude > .1f) i.Stick = Dash; }
        Combo.Apply(ref i, b, pending | now);
        pending = Pad.None;
        return i;
    }
}

/// Ağ oturumu. Kurucu oyunu çalıştırır; katılanlar tuş yollar, görüntüyü alır.
[DefaultExecutionOrder(-40)]
public class NetGame : MonoBehaviour
{
    public enum Role { None, Host, Client }
    public const byte Version = 14;
    public const string DefaultServer = "134.122.82.226";
    const int LanIds = 100; // aynı Wi-Fi'den gelenlerin kimliği 100'den başlar
    public static NetGame I;
    public Role Mode { get; private set; }
    public bool Connected { get; private set; }
    public string Code { get; private set; } = "";
    public string Status = "";
    public int MyId { get; private set; }
    public readonly List<NetPlayer> Players = new List<NetPlayer>();
    public LanBeacon Beacon { get; private set; }
    public bool Lan { get; private set; }
    public bool Quick { get; private set; }   // HEMEN OYNA ile girildi
    public bool Open = true;                  // oda HEMEN OYNA'ya açık mı
    public bool Seeking => Quick && !Connected && Mode != Role.None;
    public bool Shared => InRoom && Players.Count > 1;
    public bool LanUp { get; private set; }
    public string Toast = ""; public float ToastAt = -9f;
    public void Say(string t) { Toast = t; ToastAt = Time.unscaledTime; }
    public int SnapCount { get; private set; }
    public int BytesOut { get; private set; }
    public string MyName = "Oyuncu";

    MatchManager m;
    NetLink link, lanLink;
    enum Step { None, Lan, Server }
    Step step; float stepEnd, lastRequeue = -99f; bool autoStart, gotLobby;
    public static string ServerOverride; // otomatik test
    static string Server => ServerOverride ?? DefaultServer;
    LocalRelay relay;
    string joinCode;
    float nextSend, nextPing;
    readonly MemoryStream ev = new MemoryStream();
    BinaryWriter evw;
    ushort evCount;
    byte dashN; Vector3 dash; Pad sticky;
    readonly Dictionary<int, GameObject> props = new Dictionary<int, GameObject>();
    int builtRound = -1; Twist builtTwist;

    public void Setup(MatchManager match)
    {
        I = this; m = match;
        evw = new BinaryWriter(ev);
        MyName = PlayerPrefs.GetString("boksName", "");
        if (MyName.Trim() == "" || MyName == "Oyuncu") SetName(Names.Random());
    }

    public bool InRoom => Mode != Role.None && Connected;
    public bool IsClient => Mode == Role.Client;
    bool Emitting => Mode == Role.Host && Connected && m.State != MatchManager.Phase.Menu && Players.Count > 1;

    public void SetName(string n) { MyName = n; PlayerPrefs.SetString("boksName", n); }

    // ---------- Bağlantı ----------
    /// Oda kur: hem internetten kodla hem aynı Wi-Fi'den girilir.
    public void Host(bool internet = true, string server = null)
    {
        Leave();
        BeHost();
        StartLan();
        if (internet) link = Dial(server ?? Server);
        stepEnd = Time.unscaledTime + 7f;
        Status = "Oda kuruluyor…";
    }

    void BeHost()
    {
        Mode = Role.Host; MyId = 0; Lan = false;
        if (Players.Count == 0) Players.Add(new NetPlayer { Id = 0, Name = Clean(MyName), Look = m.picks[0], Rating = global::Rating.Mine });
    }

    void StartLan()
    {
        LanUp = false;
        relay = new LocalRelay();
        if (!relay.Start(NetLink.Port, out string err)) { relay = null; return; } // kapı dolu: yalnızca internet
        lanLink = Dial("127.0.0.1");
    }

    /// Kod ya da (aynı Wi-Fi'de) IP ile gir.
    public void Join(bool lan, string target, string server = null)
    {
        Leave();
        Dialing(lan, target, server);
    }

    void Dialing(bool lan, string target, string server)
    {
        Lan = lan; Mode = Role.Client; joinCode = lan ? "WIFI" : target.Trim().ToUpperInvariant();
        Status = "Bağlanıyor…"; stepEnd = Time.unscaledTime + 7f;
        link = Dial(lan ? target.Trim() : server ?? Server);
    }

    NetLink Dial(string address)
    {
        string host = address.Trim(); int port = NetLink.Port;
        int c = host.LastIndexOf(':');
        if (c > 0 && int.TryParse(host.Substring(c + 1), out int p)) { port = p; host = host.Substring(0, c); }
        var l = new NetLink();
        l.Connect(host, port);
        return l;
    }

    /// HEMEN OYNA: yakındaki oda -> internetteki açık oda -> kimse yoksa botlarla başla.
    public void QuickPlay()
    {
        string near = null;
        if (Beacon != null) foreach (var f in Beacon.Rooms.Values) if (f.Open && f.Fresh) near = f.Ip;
        Leave();
        Quick = true; m.online.Open = true;
        if (near != null) { step = Step.Lan; Dialing(true, near, null); stepEnd = Time.unscaledTime + 4f; }
        else SeekServer();
        Status = "Rakip aranıyor…";
    }

    void SeekServer()
    {
        step = Step.Server; Lan = false; Mode = Role.Client; gotLobby = false;
        stepEnd = Time.unscaledTime + 5f;
        link = Dial(Server);
    }

    /// Aramada bir adım tutmadı: sıradakine geç.
    void NextStep()
    {
        link?.Close(); link = null; Connected = false; gotLobby = false; Players.Clear();
        if (step == Step.Lan) { SeekServer(); return; }
        // Sunucu yok: aynı Wi-Fi'ye açık, botlarla oyna
        step = Step.None; autoStart = true;
        BeHost(); StartLan();
        if (lanLink == null) { Leave(); m.humans = Mathf.Max(1, m.humans); m.StartMatch(); Say("İnternet yok, botlarla oynuyorsun"); return; }
        stepEnd = Time.unscaledTime + 3f;
        Say("İnternet yok, botlarla oynuyorsun");
    }

    void Requeue(string why)
    {
        bool again = Quick && Time.unscaledTime - lastRequeue > 8f;
        Leave(why);
        if (!again) return;
        lastRequeue = Time.unscaledTime;
        QuickPlay();
    }

    public void Listen() { if (Mode != Role.None || Beacon != null) return; Beacon = new LanBeacon(); Beacon.Listen(); }
    public void StopListen() { if (Mode == Role.None && Beacon != null) { Beacon.Stop(); Beacon = null; } }

    public void Leave(string why = "")
    {
        bool was = Mode != Role.None;
        link?.Close(); link = null;
        lanLink?.Close(); lanLink = null; LanUp = false;
        relay?.Stop(); relay = null;
        Beacon?.Stop(); Beacon = null;
        Mode = Role.None; Connected = false; Code = ""; Players.Clear(); Status = why; SnapCount = 0; builtRound = -1;
        Quick = false; step = Step.None; autoStart = false; gotLobby = false;
        ClearProps();
        if (was && m != null && m.State != MatchManager.Phase.Menu) m.ToMenu();
    }

    void OnDestroy() { link?.Close(); lanLink?.Close(); relay?.Stop(); Beacon?.Stop(); if (I == this) I = null; }

    void Update()
    {
        if (Mode == Role.None) return;
        float now = Time.unscaledTime;
        Pump(false); Pump(true);
        if (Mode == Role.None) return;
        if (link != null && link.Closed && link.In.IsEmpty) { LinkLost(); if (Mode == Role.None) return; }
        if (lanLink != null && lanLink.Closed && lanLink.In.IsEmpty)
        {
            lanLink = null; LanUp = false; relay?.Stop(); relay = null; Beacon?.Stop(); Beacon = null;
            foreach (var p in new List<NetPlayer>(Players)) if (p.Id >= LanIds) Gone(p);
            if (link == null) HostDead();
            if (Mode == Role.None) return;
        }
        // Takılan bağlantı
        if (now > stepEnd)
        {
            if (Mode == Role.Client && (!Connected || !gotLobby)) { if (Quick && step != Step.None) HostSilent(); else Leave(Connected ? "Kurucu cevap vermiyor" : "Bağlanılamadı"); return; }
            if (Mode == Role.Host && link != null && Code == "") { link.Close(); LinkLost(); if (Mode == Role.None) return; }
            if (Mode == Role.Host && !Connected) { HostDead(); if (Mode == Role.None) return; }
        }
        if (autoStart && Connected && m.State == MatchManager.Phase.Menu) { autoStart = false; m.StartMatch(); }
        if (now > nextPing) { nextPing = now + 5f; link?.Send('P', Array.Empty<byte>()); lanLink?.Send('P', Array.Empty<byte>()); }
        if (!Connected) return;
        if (Mode == Role.Client) ReadMyKeys();
        if (now < nextSend) return;
        nextSend = now + 1f / 30f;
        if (Mode == Role.Client) SendInput();
        else if (m.State != MatchManager.Phase.Menu) { if (Players.Count > 1) SendSnapshot(); else { ev.SetLength(0); evCount = 0; } }
    }

    /// Odaya girdik ama kurucu ses vermiyor (ya da sunucu cevapsız).
    void HostSilent()
    {
        bool ghost = Connected && step == Step.Server;
        if (!ghost) { NextStep(); return; }
        // ölü oda: kendi odamızı açıp başla
        link?.Close(); Connected = false; Players.Clear(); step = Step.None; autoStart = true;
        BeHost(); StartLan(); link = Dial(Server); stepEnd = Time.unscaledTime + 5f;
    }

    void LinkLost()
    {
        link = null;
        if (Mode == Role.Client)
        {
            if (Quick && step != Step.None && !Connected) NextStep();
            else if (Connected) Requeue("Bağlantı koptu");
            else Leave("Bağlanılamadı");
            return;
        }
        Code = "";
        foreach (var p in new List<NetPlayer>(Players)) if (p.Id > 0 && p.Id < LanIds) Gone(p); // internetten gelenler düştü
        if (lanLink == null) HostDead();
        else if (!Quick) Say("İnternet yok, oda yalnızca aynı Wi-Fi'ye açık");
    }

    /// Kurucunun bütün bağlantıları gitti.
    void HostDead()
    {
        if (Quick || m.State != MatchManager.Phase.Menu) Solo();
        else Leave("Bağlanılamadı, internetine bak");
    }

    /// Maç botlarla sürsün.
    void Solo()
    {
        foreach (var p in new List<NetPlayer>(Players)) if (p.Id > 0) { Players.Remove(p); m.NetPlayerLeft(p); }
        bool inMatch = m.State != MatchManager.Phase.Menu;
        Mode = Role.None; // Leave menüye atmasın
        Leave();
        if (!inMatch) { m.humans = Mathf.Max(1, m.humans); m.StartMatch(); }
        Say("İnternet yok, botlarla oynuyorsun");
    }

    void Pump(bool lan)
    {
        int guard = 0;
        while (guard++ < 400)
        {
            var l = lan ? lanLink : link; // Handle içinde değişebilir
            if (l == null || !l.In.TryDequeue(out var f)) return;
            try { Handle(f.Key, f.Value, lan, l); }
            catch (Exception e) when (e is EndOfStreamException || e is ArgumentException || e is IndexOutOfRangeException || e is IOException) { } // bozuk paket
        }
    }

    void Handle(char k, byte[] d, bool lan, NetLink l)
    {
        int off = lan ? LanIds : 0;
        switch (k)
        {
            case '+':
                if (Mode == Role.Host) l.Send('H', new[] { Version, (byte)(Open ? 1 : 0) });
                else if (step == Step.Server) l.Send('Q', new[] { Version });
                else l.Send('J', Encoding.ASCII.GetBytes(joinCode));
                break;
            case 'C':
                if (lan) { LanUp = true; Announce(); }
                else
                {
                    Code = Encoding.ASCII.GetString(d);
                    if (Mode == Role.Client) { step = Step.None; autoStart = true; BeHost(); StartLan(); } // açık oda yokmuş, biz kurduk
                }
                Connected = true; Status = ""; SendLobby();
                break;
            case 'I':
                MyId = d[0] + (Lan ? LanIds : 0); Connected = true; Status = "Odaya giriliyor…"; stepEnd = Time.unscaledTime + 4f;
                using (var b = new Msg(1)) { b.W.Write(Version); b.W.Write(MyName); b.W.Write((byte)m.picks[0]); b.W.Write((short)global::Rating.Mine); ToHost(b); }
                break;
            case 'E':
                if (Mode == Role.Host) { l.Close(); break; }
                if (Quick && step != Step.None) NextStep(); else Leave(Encoding.UTF8.GetString(d));
                break;
            case 'X': Requeue("Oda kapandı"); break;
            case 'L': { var p = Find(d[0] + off); if (p != null) Gone(p); break; }
            case 'D':
                if (Mode == Role.Host) { if (d.Length > 1) FromClient(d[0] + off, new BinaryReader(new MemoryStream(d, 1, d.Length - 1))); }
                else FromHost(new BinaryReader(new MemoryStream(d)));
                break;
        }
    }

    void Gone(NetPlayer p) { Players.Remove(p); m.NetPlayerLeft(p); SendLobby(); }

    /// Aynı Wi-Fi'ye duyuru (açık/kapalı değişince yenilenir).
    void Announce()
    {
        if (!LanUp) return;
        bool open = Open && Players.Count < 8;
        if (Beacon != null) { Beacon.OpenFlag = open; return; }
        Beacon = new LanBeacon { OpenFlag = open };
        Beacon.Announce(Clean(MyName));
    }

    public void SetOpen(bool o) { Open = o; SendLobby(); }

    NetPlayer Find(int id) { foreach (var p in Players) if (p.Id == id) return p; return null; }

    // ---------- Mesajlar ----------
    class Msg : IDisposable
    {
        public readonly MemoryStream S = new MemoryStream(); public readonly BinaryWriter W;
        public Msg(byte kind) { W = new BinaryWriter(S); W.Write(kind); }
        public void Dispose() { W.Dispose(); }
    }
    void ToHost(Msg b) { b.W.Flush(); link?.Send('D', b.S.ToArray()); }
    void ToClients(Msg b, byte target = 255)
    {
        b.W.Flush();
        var body = b.S.ToArray();
        var d = new byte[body.Length + 1];
        d[0] = target; Buffer.BlockCopy(body, 0, d, 1, body.Length);
        BytesOut += d.Length;
        // oda açılmadan veri yollanırsa sunucu bağlantıyı keser
        if (target == 255) { if (Code != "") link?.Send('D', d); if (LanUp) lanLink?.Send('D', d); }
        else if (target >= LanIds) { d[0] = (byte)(target - LanIds); lanLink?.Send('D', d); }
        else link?.Send('D', d);
    }

    static string Clean(string s)
    {
        var b = new StringBuilder();
        foreach (char c in s) if (b.Length < 14 && (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-')) b.Append(c);
        return b.Length == 0 ? "Oyuncu" : b.ToString();
    }

    void FromClient(int id, BinaryReader r)
    {
        byte kind = r.ReadByte();
        var p = Find(id);
        if (kind == 1)
        {
            byte v = r.ReadByte();
            if (v != Version) { using (var b = new Msg(19)) { b.W.Write("Oyun sürümleri farklı"); ToClients(b, (byte)id); } return; }
            string name = Clean(r.ReadString());
            int look = Mathf.Clamp(r.ReadByte(), 0, CharacterKit.Count - 1);
            int rating = Mathf.Clamp(r.ReadInt16(), 0, 9999);
            bool fresh = p == null;
            if (fresh && Players.Count >= 8) { using (var b = new Msg(19)) { b.W.Write("Oda dolu"); ToClients(b, (byte)id); } return; }
            if (fresh) { p = new NetPlayer { Id = id }; Players.Add(p); }
            p.Name = name; p.Look = look; p.Rating = rating;
            SendLobby();
            if (m.State != MatchManager.Phase.Menu)
            {
                if (fresh) m.NetPlayerJoined(p); // bir botun yerine geçer
                SendStart((byte)id);
            }
            else if (fresh) Say(p.Name + " geldi!");
        }
        else if (kind == 2 && p != null)
        {
            float x = r.ReadSByte() / 127f, z = r.ReadSByte() / 127f;
            var bits = (Pad)r.ReadUInt32();
            byte dn = r.ReadByte();
            var dv = new Vector3(r.ReadSByte(), 0, r.ReadSByte()) / 127f;
            var s = p.Seat;
            s.Stick = Vector3.ClampMagnitude(new Vector3(x, 0, z), 1f);
            s.Push(bits);
            s.Dash = Vector3.ClampMagnitude(dv, 1f); s.DashN = dn;
        }
        else if (kind == 4 && p != null)
        {
            int e = r.ReadByte();
            foreach (var f in m.Fighters) if (f != null && f.NetOwner == id) m.ShowEmote(f, e);
        }
        else if (kind == 3 && p != null)
        {
            p.Look = Mathf.Clamp(r.ReadByte(), 0, CharacterKit.Count - 1);
            SendLobby();
        }
    }

    /// Müşteri emojisini kurucuya yollar.
    public void SendEmote(int e) { if (Mode == Role.Client && Connected) using (var b = new Msg(4)) { b.W.Write((byte)e); ToHost(b); } }
    public static void EmoteEv(int idx, int e) { if (I != null && I.Begin(13)) { I.evw.Write((byte)idx); I.evw.Write((byte)e); } }

    public void ChangeLook(int look)
    {
        var me = Find(MyId);
        if (me != null) me.Look = look;
        if (Mode == Role.Host) SendLobby();
        else if (Connected) using (var b = new Msg(3)) { b.W.Write((byte)look); ToHost(b); }
    }

    public void SendLobby()
    {
        if (Mode != Role.Host || !Connected) return;
        if (Code != "") link?.Send('O', new[] { (byte)(Open && Players.Count < 8 ? 1 : 0) });
        Announce();
        using (var b = new Msg(10))
        {
            b.W.Write((byte)m.mode); b.W.Write((byte)m.people); b.W.Write((byte)m.difficulty);
            b.W.Write((byte)Players.Count);
            foreach (var p in Players) { b.W.Write((byte)p.Id); b.W.Write(p.Name); b.W.Write((byte)p.Look); b.W.Write((short)p.Rating); }
            ToClients(b);
        }
    }

    public void SendStart(byte target = 255)
    {
        if (Mode != Role.Host || !Connected) return;
        using (var b = new Msg(11))
        {
            b.W.Write((byte)m.mode); b.W.Write((byte)m.pace); b.W.Write((byte)m.Fighters.Count);
            foreach (var f in m.Fighters)
            {
                b.W.Write((byte)Array.IndexOf(CharacterKit.All, f.Kit)); b.W.Write((byte)f.Team); b.W.Write((sbyte)f.NetOwner);
                b.W.Write(f.DisplayName); b.W.Write(f.MaxHp); b.W.Write((byte)(f.SideColor.r * 255)); b.W.Write((byte)(f.SideColor.g * 255)); b.W.Write((byte)(f.SideColor.b * 255));
            }
            ToClients(b, target);
        }
        if (target == 255) { ev.SetLength(0); evCount = 0; NetProp.ResetAnnounced(); } else NetProp.ResetAnnounced();
    }

    /// Boksörün sahibi değişti (oyuncu botun yerine geçti ya da tersi).
    public void SendOwner(Fighter f, string toast)
    {
        Say(toast);
        if (Mode != Role.Host || !Connected) return;
        using (var b = new Msg(14)) { b.W.Write((byte)m.Fighters.IndexOf(f)); b.W.Write((sbyte)f.NetOwner); b.W.Write(f.DisplayName); b.W.Write(toast); ToClients(b); }
    }

    public void SendMenu() { if (Mode == Role.Host && Connected) using (var b = new Msg(13)) ToClients(b); }

    void SendSnapshot()
    {
        using (var b = new Msg(12))
        {
            var w = b.W;
            w.Write((byte)m.State); w.Write((byte)Mathf.Clamp(m.Round, 0, 255)); w.Write((byte)m.Twist);
            w.Write((short)(m.TimeLeft * 10f)); w.Write(m.Banner);
            if (m.State == MatchManager.Phase.Intro) { V(w, m.IntroPos); w.Write(m.IntroRot.x); w.Write(m.IntroRot.y); w.Write(m.IntroRot.z); w.Write(m.IntroRot.w); w.Write(m.IntroFov); w.Write((sbyte)m.IntroCard); }
            w.Write((byte)m.Wins.Length); foreach (int x in m.Wins) w.Write((byte)x);
            w.Write((byte)m.Fighters.Count); foreach (var f in m.Fighters) f.NetWrite(w);
            NetProp.WriteAll(w);
            w.Write(evCount);
            evw.Flush();
            w.Write(ev.GetBuffer(), 0, (int)ev.Length);
            ev.SetLength(0); evCount = 0;
            ToClients(b);
        }
        SnapCount++;
    }

    void FromHost(BinaryReader r)
    {
        switch (r.ReadByte())
        {
            case 10:
            {
                m.mode = (GameMode)Mathf.Clamp(r.ReadByte(), 0, 1); m.people = Mathf.Clamp(r.ReadByte(), 2, 8); m.difficulty = Mathf.Clamp(r.ReadByte(), 0, 2);
                int n = r.ReadByte();
                gotLobby = true; Status = ""; step = Step.None;
                Players.Clear();
                for (int i = 0; i < n; i++) Players.Add(new NetPlayer { Id = r.ReadByte(), Name = Clean(r.ReadString()), Look = Mathf.Clamp(r.ReadByte(), 0, CharacterKit.Count - 1), Rating = Mathf.Clamp(r.ReadInt16(), 0, 9999) });
                break;
            }
            case 11:
            {
                var mode = (GameMode)Mathf.Clamp(r.ReadByte(), 0, 1); m.pace = Mathf.Clamp(r.ReadByte(), 0, 2);
                int n = Mathf.Clamp(r.ReadByte(), 0, 8);
                var list = new List<MatchManager.NetFighter>();
                for (int i = 0; i < n; i++)
                    list.Add(new MatchManager.NetFighter { Look = Mathf.Clamp(r.ReadByte(), 0, CharacterKit.Count - 1), Team = r.ReadByte(), Owner = r.ReadSByte(), Name = r.ReadString(), MaxHp = r.ReadSingle(), Color = new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f) });
                ClearProps(); builtRound = -1;
                m.NetBuild(mode, list, MyId);
                break;
            }
            case 12: ReadSnapshot(r); break;
            case 13: ClearProps(); m.ToMenu(); break;
            case 14:
            {
                int i = r.ReadByte(); int owner = r.ReadSByte(); string nm = r.ReadString(); Say(r.ReadString());
                if (i < m.Fighters.Count) { m.Fighters[i].NetOwner = owner; m.Fighters[i].Rename(nm); }
                break;
            }
            case 19: Requeue(r.ReadString()); break;
        }
    }

    void ReadSnapshot(BinaryReader r)
    {
        if (m.State == MatchManager.Phase.Menu || m.Fighters.Count == 0) return;
        var st = (MatchManager.Phase)Mathf.Clamp(r.ReadByte(), 1, 5);
        int round = r.ReadByte(); var tw = (Twist)Mathf.Clamp(r.ReadByte(), 0, 6);
        float time = r.ReadInt16() / 10f; string banner = r.ReadString();
        if (st == MatchManager.Phase.Intro)
        {
            var ip = V(r); var ir = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()).normalized;
            m.NetIntro(ip, ir, Mathf.Clamp(r.ReadSingle(), 20f, 80f), r.ReadSByte());
        }
        int wn = r.ReadByte(); var wins = new int[wn]; for (int i = 0; i < wn; i++) wins[i] = r.ReadByte();
        bool rebuild = round != builtRound || tw != builtTwist;
        builtRound = round; builtTwist = tw;
        m.NetState(st, round, tw, time, banner, wins, rebuild);
        int n = r.ReadByte();
        if (n != m.Fighters.Count) return;
        foreach (var f in m.Fighters) f.NetRead(r);
        ReadProps(r);
        int e = r.ReadUInt16();
        for (int i = 0; i < e; i++) PlayEvent(r);
        SnapCount++;
    }

    // ---------- Tuşlar ----------
    public struct Raw { public Vector3 Stick, Dash; public Pad Bits; public bool Dashed; }
    void ReadMyKeys()
    {
        cur = LocalKeys();
        if (cur.Dashed) { dashN++; dash = cur.Dash; }
        var show = new SeatIntent { Stick = cur.Stick }; Fighter me = null;
        foreach (var f in m.Fighters) if (f != null && f.IsHuman) me = f;
        MyCombo.Apply(ref show, me, cur.Bits); // yalnızca düğme yazıları için; gerçeğini kurucu çözer
        sticky |= cur.Bits; // iki paket arasındaki kısa basış da gitsin
    }
    Raw cur;
    public readonly ComboDriver MyCombo = new ComboDriver();

    readonly KeyboardSeat keys = new KeyboardSeat(KeyLayout.Solo);
    public Func<Raw> FakeKeys; // otomatik test
    Raw LocalKeys()
    {
        if (FakeKeys != null) return FakeKeys();
        if (TouchPad.Enabled) return new Raw { Stick = m.pad.Stick, Bits = m.pad.Bits() };
        var i = keys.ReadRaw();
        return new Raw { Stick = i.Stick, Bits = keys.Keys.Read(), Dashed = i.Dodge, Dash = i.Stick };
    }

    void SendInput()
    {
        using (var b = new Msg(2))
        {
            b.W.Write((sbyte)(Mathf.Clamp(cur.Stick.x, -1, 1) * 127)); b.W.Write((sbyte)(Mathf.Clamp(cur.Stick.z, -1, 1) * 127));
            b.W.Write((uint)sticky); b.W.Write(dashN);
            b.W.Write((sbyte)(Mathf.Clamp(dash.x, -1, 1) * 127)); b.W.Write((sbyte)(Mathf.Clamp(dash.z, -1, 1) * 127));
            ToHost(b);
        }
        sticky = cur.Bits;
    }

    // ---------- Olaylar: yazı, ses, efekt ----------
    static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    static void C(BinaryWriter w, Color c) { w.Write((byte)(Mathf.Clamp01(c.r) * 255)); w.Write((byte)(Mathf.Clamp01(c.g) * 255)); w.Write((byte)(Mathf.Clamp01(c.b) * 255)); w.Write((byte)(Mathf.Clamp01(c.a) * 255)); }
    static Color C(BinaryReader r) => new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f);

    bool Begin(byte k)
    {
        if (!Emitting || evCount > 220 || ev.Length > 12000) return false;
        evw.Write(k); evCount++;
        return true;
    }
    public static void Popup(string s, Vector3 p, Color c, float life) { if (I != null && I.Begin(1)) { I.evw.Write(s); V(I.evw, p); C(I.evw, c); I.evw.Write(life); } }
    public static void Sound(Sfx.Kind k, Vector3 p, float v, float pitch) { if (I != null && I.Begin(2)) { I.evw.Write((byte)k); V(I.evw, p); I.evw.Write(v); I.evw.Write(pitch); } }
    public static void FxImpact(Vector3 p, Vector3 d, float pw, Color c) { if (I != null && I.Begin(3)) { V(I.evw, p); V(I.evw, d); I.evw.Write(pw); C(I.evw, c); } }
    public static void FxBlock(Vector3 p) { if (I != null && I.Begin(4)) V(I.evw, p); }
    public static void FxPuff(Vector3 p, Color c, int n, float size, float sp) { if (I != null && I.Begin(5)) { V(I.evw, p); C(I.evw, c); I.evw.Write((byte)Mathf.Min(n, 255)); I.evw.Write(size); I.evw.Write(sp); } }
    public static void FxRing(Vector3 p, float s, Color c) { if (I != null && I.Begin(6)) { V(I.evw, p); I.evw.Write(s); C(I.evw, c); } }
    public static void FxDust(Vector3 p, int n, float s) { if (n > 2 && I != null && I.Begin(7)) { V(I.evw, p); I.evw.Write((byte)n); I.evw.Write(s); } }
    public static void Cut(string t, string who, Color c) { if (I != null && I.Begin(9)) { I.evw.Write(t); I.evw.Write(who); C(I.evw, c); } }
    public static void SuperCam(int idx, int mask, Vector3 c, float close, bool wide) { if (I != null && I.Begin(10)) { I.evw.Write((byte)idx); I.evw.Write((byte)mask); V(I.evw, c); I.evw.Write(close); I.evw.Write(wide); } }
    public static void SuperEnd(float hold) { if (I != null && I.Begin(11)) I.evw.Write(hold); }
    public static void FlashFx(int d, int n) { if (I != null && I.Begin(12)) { I.evw.Write((ushort)Mathf.Clamp(d, 0, 9999)); I.evw.Write((byte)n); } }
    public static void Hit(Fighter f, Vector3 dir, float power, int limb)
    {
        if (I == null || !I.Emitting) return;
        int idx = I.m.Fighters.IndexOf(f);
        if (idx >= 0 && I.Begin(8)) { I.evw.Write((byte)idx); V(I.evw, dir); I.evw.Write(power); I.evw.Write((byte)limb); }
    }

    void PlayEvent(BinaryReader r)
    {
        switch (r.ReadByte())
        {
            case 1: { string s = r.ReadString(); var p = V(r); var c = C(r); ComicText.Spawn(s, p, c, Mathf.Clamp(r.ReadSingle(), .1f, 4f)); break; }
            case 2: { var k = (Sfx.Kind)r.ReadByte(); var p = V(r); Sfx.Play(k, p, Mathf.Clamp01(r.ReadSingle()), Mathf.Clamp(r.ReadSingle(), .3f, 3f)); break; }
            case 3: { var p = V(r); var d = V(r); float pw = Mathf.Clamp01(r.ReadSingle()); Fx.Impact(p, d, pw, C(r)); break; }
            case 4: Fx.Block(V(r)); break;
            case 5: { var p = V(r); var c = C(r); int n = r.ReadByte(); float s = r.ReadSingle(); Fx.Puff(p, c, Mathf.Min(n, 40), s, r.ReadSingle()); break; }
            case 6: { var p = V(r); float s = r.ReadSingle(); Fx.Ring(p, s, C(r)); break; }
            case 7: { var p = V(r); int n = r.ReadByte(); Fx.Dust(p, Mathf.Min(n, 30), r.ReadSingle()); break; }
            case 8:
            {
                int i = r.ReadByte(); var d = V(r); float pw = r.ReadSingle(); int l = r.ReadByte();
                if (i < m.Fighters.Count) m.Fighters[i].NetHit(d, pw, l);
                break;
            }
            case 9: { string t = r.ReadString(), who = r.ReadString(); m.Cut(t, who, C(r)); break; }
            case 10: { int i = r.ReadByte(), mask = r.ReadByte(); var c = V(r); float cl = Mathf.Clamp(r.ReadSingle(), 0f, 3f); bool wd = r.ReadBoolean(); if (i < m.Fighters.Count) m.ShowCam(m.Fighters[i], mask, c, cl, wd); break; }
            case 11: m.ScHold(Mathf.Clamp(r.ReadSingle(), 0f, 2f)); break;
            case 12: { int d = r.ReadUInt16(), n = r.ReadByte(); m.ShowTotal(d, n); break; }
            case 13: { int i = r.ReadByte(), e = r.ReadByte(); if (i < m.Fighters.Count && m.Fighters[i] != null) m.ShowEmote(m.Fighters[i], e); break; }
            default: throw new IOException();
        }
    }

    // ---------- Fırlatılan cisimler ----------
    void ReadProps(BinaryReader r)
    {
        int n = r.ReadByte();
        var alive = new HashSet<int>();
        for (int k = 0; k < n; k++)
        {
            int id = r.ReadUInt16();
            bool full = r.ReadBoolean();
            alive.Add(id);
            props.TryGetValue(id, out var g);
            if (full)
            {
                int parts = r.ReadByte();
                bool make = g == null;
                if (make) { g = new GameObject("UzakCisim"); props[id] = g; }
                for (int q = 0; q < parts; q++)
                {
                    var t = (PrimitiveType)Mathf.Clamp(r.ReadByte(), 0, 3); var pos = V(r); var rot = V(r); var sc = V(r); var c = C(r);
                    if (make) Make.Part(t, g.transform, pos, sc, Make.Mat(c, .4f), "Parca").localRotation = Quaternion.Euler(rot);
                }
            }
            var p2 = V(r); var r2 = V(r); float s2 = r.ReadSingle(), sy = r.ReadSingle();
            if (g == null) continue;
            g.transform.SetPositionAndRotation(p2, Quaternion.Euler(r2));
            g.transform.localScale = new Vector3(s2, sy, s2);
        }
        var dead = new List<int>();
        foreach (var kv in props) if (!alive.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value); dead.Add(kv.Key); }
        foreach (int id in dead) props.Remove(id);
    }

    void ClearProps() { foreach (var g in props.Values) if (g != null) Destroy(g); props.Clear(); }
}

/// Kurucuda yaşayan her cismi (bomba, terlik, peynir…) katılanlara yansıtır.
public class NetProp : MonoBehaviour
{
    static readonly List<NetProp> all = new List<NetProp>();
    static ushort next = 1;
    ushort id; int announced;
    public static void Attach(GameObject g) { if (g.GetComponent<NetProp>() == null) g.AddComponent<NetProp>(); }
    void OnEnable() { id = next++; all.Add(this); }
    void OnDisable() { all.Remove(this); }
    public static void ResetAnnounced() { foreach (var p in all) p.announced = 0; }

    public static void WriteAll(BinaryWriter w)
    {
        int n = Mathf.Min(all.Count, 40);
        w.Write((byte)n);
        for (int i = 0; i < n; i++)
        {
            var p = all[i];
            bool full = p.announced < 1;
            p.announced++;
            w.Write(p.id); w.Write(full);
            if (full)
            {
                var ms = p.GetComponentsInChildren<MeshFilter>();
                w.Write((byte)Mathf.Min(ms.Length, 16));
                for (int k = 0; k < ms.Length && k < 16; k++)
                {
                    string mesh = ms[k].sharedMesh != null ? ms[k].sharedMesh.name : "";
                    w.Write((byte)(mesh.StartsWith("Capsule") ? PrimitiveType.Capsule : mesh.StartsWith("Cylinder") ? PrimitiveType.Cylinder : mesh.StartsWith("Cube") ? PrimitiveType.Cube : PrimitiveType.Sphere));
                    Vec(w, ms[k].transform.localPosition); Vec(w, ms[k].transform.localEulerAngles); Vec(w, ms[k].transform.localScale);
                    Color c = ms[k].GetComponent<MeshRenderer>().sharedMaterial.color;
                    w.Write((byte)(c.r * 255)); w.Write((byte)(c.g * 255)); w.Write((byte)(c.b * 255)); w.Write((byte)255);
                }
            }
            Vec(w, p.transform.position); Vec(w, p.transform.eulerAngles); w.Write(p.transform.localScale.x); w.Write(p.transform.localScale.y);
        }
    }
    static void Vec(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
}

