using UnityEngine;

/// Online ekranı: adın, HEMEN OYNA, ODA KUR, kodla gir. Solda karakter seçimi durur.
public class OnlineUi : MonoBehaviour
{
    public bool Open;
    MatchManager m;
    Hud h;
    string code = "";
    float copiedAt = -9f;
    GUIStyle field, huge;
    static readonly Color Panel = new Color(.05f, .02f, .1f, .8f), Yellow = new Color(1f, .9f, .4f), Orange = new Color(1f, .3f, .02f),
                          Dark = new Color(.13f, .09f, .25f), Red = new Color(.9f, .04f, .05f), Blue = new Color(.1f, .4f, 1f), Green = new Color(.1f, .62f, .2f);

    public void Setup(MatchManager match) { m = match; }

    public void Draw(Hud hud, float w)
    {
        h = hud;
        if (field == null)
        {
            field = new GUIStyle(GUI.skin.textField) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            huge = new GUIStyle(h.button) { fontSize = 38 };
        }
        float x = w - 560; // ana menüyle aynı panel
        Hud.Box(new Rect(x - 30, 0, 590, 720), Panel);
        var net = NetGame.I;
        if (net.Mode == NetGame.Role.None) Entry(x, net);
        else if (!net.Connected || net.Quick && net.Mode == NetGame.Role.Host || net.Mode == NetGame.Role.Client && net.Players.Count == 0) Wait(x, net);
        else Room(x, net);
        GUI.backgroundColor = Color.white;
    }

    bool B(Rect r, string s, Color c, GUIStyle st = null)
    {
        GUI.backgroundColor = c;
        bool hit = L.Button(r, s, st ?? h.button);
        GUI.backgroundColor = Color.white;
        return hit;
    }

    void Entry(float x, NetGame net)
    {
        net.Listen();
        Hud.Outline(new Rect(x - 30, 14, 590, 80), "ONLINE", h.big, new Color(1f, .85f, .25f));

        Hud.Outline(new Rect(x - 10, 110, 90, 54), "Adın", h.mid, Color.white);
        string nm = GUI.TextField(new Rect(x + 84, 110, 300, 54), net.MyName, 14, field);
        if (nm != net.MyName) net.SetName(nm);
        if (B(new Rect(x + 394, 110, 136, 54), "Başka ad", Dark)) { GUI.FocusControl(null); net.SetName(Names.Random()); }

        if (B(new Rect(x, 196, 530, 104), "HEMEN OYNA", Red, huge)) { net.QuickPlay(); return; }
        Hud.Outline(new Rect(x, 302, 530, 26), "Açık oda bulur. Kimse yoksa botlarla başlar.", h.small, Color.white);

        if (B(new Rect(x, 352, 530, 74), "ODA KUR", Orange)) { net.Open = true; net.Host(); return; }
        Hud.Outline(new Rect(x, 428, 530, 26), "Arkadaşların kodla girer", h.small, Color.white);

        Hud.Outline(new Rect(x, 478, 110, 58), "Kodun", h.mid, Color.white);
        code = GUI.TextField(new Rect(x + 114, 478, 246, 58), code, 24, field).ToUpperInvariant();
        if (B(new Rect(x + 370, 478, 160, 58), "GİR", Blue) && code.Trim() != "") { string c = code.Trim(); net.StopListen(); net.Join(c.Contains("."), c); return; }

        // Aynı Wi-Fi'deki oda kendiliğinden çıkar
        if (net.Beacon != null)
        {
            int row = 0;
            foreach (var f in net.Beacon.Rooms.Values)
            {
                if (!f.Fresh || row >= 1) continue;
                if (B(new Rect(x, 552, 530, 54), "Yanındaki oda: " + f.Name, Green)) { string ip = f.Ip; net.StopListen(); net.Join(true, ip); return; }
                row++;
            }
            if (row == 0 && net.Status != "") Hud.Outline(new Rect(x, 552, 530, 54), net.Status, h.mid, new Color(1f, .5f, .4f));
        }
        if (B(new Rect(x + 165, 630, 200, 58), "Geri", Dark)) { net.StopListen(); net.Status = ""; Open = false; }
    }

    void Wait(float x, NetGame net)
    {
        Hud.Outline(new Rect(x - 30, 250, 590, 60), net.Status == "" ? "Başlıyor…" : net.Status, h.mid, Yellow);
        int dots = (int)(Time.unscaledTime * 3f) % 4;
        for (int i = 0; i < 3; i++) Hud.Box(new Rect(x + 225 + i * 30, 322, 20, 20), i < dots ? Color.white : new Color(1, 1, 1, .15f));
        if (net.Quick) Hud.Outline(new Rect(x - 30, 360, 590, 30), "Kimse yoksa botlarla başlayacaksın", h.small, Color.white);
        if (B(new Rect(x + 165, 440, 200, 58), "Vazgeç", Dark)) net.Leave();
    }

    void Room(float x, NetGame net)
    {
        bool host = net.Mode == NetGame.Role.Host, team = m.TeamMode;
        if (host && net.Code != "")
        {
            Hud.Outline(new Rect(x - 30, 10, 420, 70), net.Code, h.big, new Color(1f, .85f, .25f));
            if (B(new Rect(x + 366, 22, 164, 50), Time.unscaledTime - copiedAt < 1.5f ? "Tamam!" : "Kopyala", Dark)) { GUIUtility.systemCopyBuffer = net.Code; copiedAt = Time.unscaledTime; }
            Hud.Outline(new Rect(x - 30, 76, 590, 26), "Arkadaşına bu kodu yolla", h.small, Color.white);
        }
        else if (host)
        {
            Hud.Outline(new Rect(x - 30, 10, 590, 70), "ODA", h.big, new Color(1f, .85f, .25f));
            Hud.Outline(new Rect(x - 30, 76, 590, 26), net.Status != "" ? net.Status : "Aynı Wi-Fi'den girilir    " + Ip(), h.small, Color.white);
        }
        else
        {
            Hud.Outline(new Rect(x - 30, 10, 590, 70), "ODADASIN", h.big, new Color(1f, .85f, .25f));
            Hud.Outline(new Rect(x - 30, 76, 590, 26), "Kurucu başlatınca maç açılır", h.small, Color.white);
        }

        int n = Mathf.Max(m.people, net.Players.Count);
        for (int i = 0; i < n; i++)
        {
            var p = i < net.Players.Count ? net.Players[i] : null;
            // takımda iki sütun: solda kırmızı, sağda mavi
            Rect r = team ? new Rect(x + i % 2 * 268, 110 + i / 2 * 62, 262, 56) : new Rect(x + i % 2 * 268, 110 + i / 2 * 62, 262, 56);
            Color c = team ? MatchManager.TeamColors[i % 2] : new Color(.5f, .4f, .75f);
            c.a = p != null ? .8f : .22f;
            Hud.Box(r, c);
            if (p != null)
            {
                Hud.Outline(new Rect(r.x, r.y + 3, r.width, 30), (p.Id == net.MyId ? "▶ " : "") + p.Name, h.mid.fontSize > 0 ? Name : h.mid, p.Id == net.MyId ? Yellow : Color.white);
                Hud.Outline(new Rect(r.x, r.y + 31, r.width, 22), CharacterKit.Get(p.Look).Name, h.small, Color.white);
            }
            else Hud.Outline(r, "bot", h.small, new Color(1, 1, 1, .6f));
        }

        if (host)
        {
            if (B(new Rect(x, 372, 262, 52), team ? "Takım Dövüşü" : "Herkes Tek", Dark)) { m.mode = team ? GameMode.HerkesTek : GameMode.TakimDovusu; net.SendLobby(); }
            if (B(new Rect(x + 268, 372, 262, 52), "Botlar: " + new[] { "Kolay", "Orta", "Zor" }[m.difficulty], Dark)) { m.difficulty = (m.difficulty + 1) % 3; net.SendLobby(); }
            if (B(new Rect(x, 432, 60, 52), "-", Dark)) { m.people = Mathf.Max(2, net.Players.Count, m.people - 1); net.SendLobby(); }
            Hud.Outline(new Rect(x + 60, 432, 142, 52), n + " kişi", h.mid, Yellow);
            if (B(new Rect(x + 202, 432, 60, 52), "+", Dark)) { m.people = Mathf.Min(8, m.people + 1); net.SendLobby(); }
            if (B(new Rect(x + 268, 432, 262, 52), net.Open ? "Herkese açık" : "Yalnız kodla", Dark)) net.SetOpen(!net.Open);
            if (B(new Rect(x, 508, 530, 96), "BAŞLAT!", Red, huge)) m.StartMatch();
        }
        else Hud.Outline(new Rect(x, 430, 530, 52), (team ? "Takım Dövüşü" : "Herkes Tek") + "    " + n + " kişi", h.mid, Yellow);
        if (B(new Rect(x + 165, 630, 200, 58), "Odadan çık", Dark)) net.Leave();
    }

    string ip; string Ip() => ip ?? (ip = NetLink.LocalIp());
    GUIStyle name;
    GUIStyle Name => name ?? (name = new GUIStyle(h.mid) { fontSize = 22, clipping = TextClipping.Overflow });
}
