using UnityEngine;

/// Online ekranı (yeni düzen): solda kahraman, sağda ad / HEMEN OYNA / ODA KUR / kodla gir; odada oyuncu kartları.
public partial class Hud
{
    string joinCode = ""; float copiedAt = -9f;
    GUIStyle fieldSt;

    GUIStyle Field()
    {
        if (fieldSt != null) return fieldSt;
        fieldSt = new GUIStyle(GUI.skin.textField) { fontSize = Fs(26), alignment = TextAnchor.MiddleCenter, fontStyle = Heavy != null ? FontStyle.Normal : FontStyle.Bold, border = new RectOffset(13, 13, 13, 13) };
        if (Heavy != null) fieldSt.font = Heavy;
        var bgT = RoundTex(40, 13);
        fieldSt.normal.background = fieldSt.focused.background = fieldSt.hover.background = fieldSt.active.background = bgT;
        fieldSt.normal.textColor = fieldSt.focused.textColor = fieldSt.hover.textColor = Color.white;
        return fieldSt;
    }
    string TextBox(Rect r, string val, int max)
    {
        Card(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(.35f, .6f, 1f, .7f));
        var old = GUI.backgroundColor; GUI.backgroundColor = new Color(.03f, .03f, .16f, 1f);
        string s = GUI.TextField(r, val, max, Field());
        GUI.backgroundColor = old;
        return s;
    }

    void OnlineScreen(float w)
    {
        MenuStyles();
        Shop.Kit = m.picks[0];
        float pw = Mathf.Clamp(w * .52f, 640f, 820f), px = w - pw - 22, lw = px - 24;
        PreviewFrac = (12f + lw * .5f) / w;
        Backdrop2(w);
        HeroColumn(12, lw);
        TopBar2(w);
        var a = new Rect(px, 84, pw, 610);
        Panel2(a);
        var net = NetGame.I;
        if (net.Mode == NetGame.Role.None) OnlineEntry(a, net);
        else if (!net.Connected || net.Quick && net.Mode == NetGame.Role.Host || net.Mode == NetGame.Role.Client && net.Players.Count == 0) OnlineWait(a, net);
        else OnlineRoom(a, net);
    }

    void OnlineEntry(Rect a, NetGame net)
    {
        net.Listen();
        float x = a.x + 24, rw = a.width - 48, y = a.y + 10;
        Outline(new Rect(x, y, rw, 46), "ONLINE", St(big, 34, TextAnchor.MiddleCenter), Accent2); y += 56;
        // ad
        Outline(new Rect(x, y, 90, 52), "ADIN", St(big, 16), Muted);
        string nm = TextBox(new Rect(x + 90, y, rw - 90 - 160, 52), net.MyName, 14);
        if (nm != net.MyName) net.SetName(nm);
        if (Pill(new Rect(x + rw - 150, y + 2, 150, 48), "BAŞKA AD", new Color(.14f, .22f, .62f), Color.white, St(big, 15, TextAnchor.MiddleCenter))) { GUI.FocusControl(null); net.SetName(Names.Random()); }
        y += 70;
        // hemen oyna
        var go = new Rect(x, y, rw, 104);
        float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f);
        Glow(new Rect(go.x - 30, go.y - 26, go.width + 60, go.height + 52), new Color(1f, .8f, .2f, .22f + .18f * pulse));
        if (Pill(go, "HEMEN OYNA", Accent, Color.white, St(big, 44, TextAnchor.MiddleCenter))) { net.QuickPlay(); return; }
        y += 110;
        Outline(new Rect(x, y, rw, 22), "Açık oda bulur. Kimse yoksa seviyene uygun botlarla başlar.", St(tiny, 13, TextAnchor.MiddleCenter, false, false), Muted); y += 34;
        // oda kur
        if (Pill(new Rect(x, y, rw, 72), "ODA KUR", new Color(.15f, .45f, 1f), Color.white, St(big, 28, TextAnchor.MiddleCenter))) { net.Open = true; net.Host(); return; }
        y += 78;
        Outline(new Rect(x, y, rw, 22), "Arkadaşların kodla girer", St(tiny, 13, TextAnchor.MiddleCenter, false, false), Muted); y += 34;
        // kodla gir
        Outline(new Rect(x, y, 90, 56), "KOD", St(big, 16), Muted);
        joinCode = TextBox(new Rect(x + 90, y, rw - 90 - 170, 56), joinCode, 24).ToUpperInvariant();
        if (Pill(new Rect(x + rw - 160, y + 2, 160, 52), "GİR", Good, Color.white, St(big, 22, TextAnchor.MiddleCenter)) && joinCode.Trim() != "") { string c = joinCode.Trim(); net.StopListen(); net.Join(c.Contains("."), c); return; }
        y += 68;
        // aynı Wi-Fi'deki oda
        if (net.Beacon != null)
        {
            int row = 0;
            foreach (var f in net.Beacon.Rooms.Values)
            {
                if (!f.Fresh || row >= 1) continue;
                if (Pill(new Rect(x, y, rw, 50), "YANINDAKİ ODA: " + f.Name, new Color(.1f, .62f, .3f), Color.white, St(big, 17, TextAnchor.MiddleCenter))) { string ip = f.Ip; net.StopListen(); net.Join(true, ip); return; }
                row++;
            }
            if (row == 0 && net.Status != "") Outline(new Rect(x, y, rw, 50), net.Status, St(big, 16, TextAnchor.MiddleCenter), new Color(1f, .5f, .4f));
        }
        if (Pill(new Rect(a.center.x - 100, a.yMax - 62, 200, 48), "GERİ", new Color(.14f, .22f, .62f), Color.white, St(big, 18, TextAnchor.MiddleCenter))) { net.StopListen(); net.Status = ""; m.online.Open = false; }
    }

    void OnlineWait(Rect a, NetGame net)
    {
        Outline(new Rect(a.x, a.y + 190, a.width, 50), net.Status == "" ? "BAŞLIYOR…" : net.Status.ToUpper(Tr), St(big, 26, TextAnchor.MiddleCenter), Accent2);
        int dots = (int)(Time.unscaledTime * 3f) % 4;
        for (int i = 0; i < 3; i++) Card(new Rect(a.center.x - 46 + i * 34, a.y + 256, 24, 24), i < dots ? Color.white : new Color(1, 1, 1, .15f));
        if (net.Quick) Outline(new Rect(a.x, a.y + 300, a.width, 26), "Kimse yoksa botlarla başlayacaksın", St(tiny, 14, TextAnchor.MiddleCenter, false, false), Muted);
        if (Pill(new Rect(a.center.x - 110, a.y + 360, 220, 54), "VAZGEÇ", new Color(.14f, .22f, .62f), Color.white, St(big, 20, TextAnchor.MiddleCenter))) net.Leave();
    }

    void OnlineRoom(Rect a, NetGame net)
    {
        bool host = net.Mode == NetGame.Role.Host, team = m.TeamMode;
        float x = a.x + 24, rw = a.width - 48, y = a.y + 10;
        if (host && net.Code != "")
        {
            Outline(new Rect(x, y, rw - 180, 54), net.Code, St(big, 42), Accent2);
            if (Pill(new Rect(x + rw - 170, y + 6, 170, 44), Time.unscaledTime - copiedAt < 1.5f ? "TAMAM!" : "KOPYALA", new Color(.14f, .22f, .62f), Color.white, St(big, 16, TextAnchor.MiddleCenter))) { GUIUtility.systemCopyBuffer = net.Code; copiedAt = Time.unscaledTime; }
            Outline(new Rect(x, y + 52, rw, 20), "Arkadaşına bu kodu yolla", St(tiny, 13, TextAnchor.MiddleLeft, false, false), Muted);
        }
        else
        {
            Outline(new Rect(x, y, rw, 54), host ? "ODA" : "ODADASIN", St(big, 34), Accent2);
            Outline(new Rect(x, y + 52, rw, 20), host ? (net.Status != "" ? net.Status : "Aynı Wi-Fi'den girilir") : "Kurucu başlatınca maç açılır", St(tiny, 13, TextAnchor.MiddleLeft, false, false), Muted);
        }
        y += 82;
        int n = Mathf.Max(m.people, net.Players.Count);
        float cw = (rw - 10) * .5f;
        for (int i = 0; i < n; i++)
        {
            var p = i < net.Players.Count ? net.Players[i] : null;
            var r = new Rect(x + i % 2 * (cw + 10), y + i / 2 * 58, cw, 52);
            Color tc = team ? MatchManager.TeamColors[i % 2] : new Color(.45f, .4f, .9f);
            Card(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, .3f));
            Card(r, p != null ? new Color(.06f, .06f, .28f, .96f) : new Color(1, 1, 1, .05f));
            Card(new Rect(r.x + 4, r.y + 4, 44, 44), p != null ? tc : new Color(tc.r, tc.g, tc.b, .25f));
            if (p != null)
            {
                var pt = Portraits.Get(p.Look);
                if (pt != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(r.x, r.y - 4, 52, 52), pt, ScaleMode.ScaleToFit, true);
                Outline(new Rect(r.x + 58, r.y + 2, r.width - 130, 28), p.Name, St(big, 17), p.Id == net.MyId ? Accent2 : Color.white);
                Outline(new Rect(r.x + 58, r.y + 28, r.width - 130, 20), CharacterKit.Get(p.Look).Name, St(tiny, 12, TextAnchor.MiddleLeft, false, false), Muted);
                Outline(new Rect(r.xMax - 74, r.y, 68, r.height), p.Rating.ToString(), St(big, 15, TextAnchor.MiddleRight), Rating.LeagueColor(p.Rating));
            }
            else Outline(new Rect(r.x + 58, r.y, r.width - 60, r.height), "BOT", St(big, 14), new Color(1, 1, 1, .45f));
        }
        float by = a.yMax - 250;
        Color chip = new Color(.14f, .22f, .62f);
        if (host)
        {
            if (Pill(new Rect(x, by, cw, 48), team ? "TAKIM DÖVÜŞÜ" : "HERKES TEK", chip, Color.white, St(big, 16, TextAnchor.MiddleCenter))) { m.mode = team ? GameMode.HerkesTek : GameMode.TakimDovusu; net.SendLobby(); }
            if (Pill(new Rect(x + cw + 10, by, cw, 48), net.Open ? "HERKESE AÇIK" : "YALNIZ KODLA", chip, Color.white, St(big, 16, TextAnchor.MiddleCenter))) net.SetOpen(!net.Open);
            if (Pill(new Rect(x, by + 56, 56, 48), "-", chip, Color.white, St(big, 22, TextAnchor.MiddleCenter))) { m.people = Mathf.Max(2, net.Players.Count, m.people - 1); net.SendLobby(); }
            Outline(new Rect(x + 56, by + 56, cw - 112, 48), n + " KİŞİ", St(big, 18, TextAnchor.MiddleCenter), Accent2);
            if (Pill(new Rect(x + cw - 56, by + 56, 56, 48), "+", chip, Color.white, St(big, 22, TextAnchor.MiddleCenter))) { m.people = Mathf.Min(8, m.people + 1); net.SendLobby(); }
            Outline(new Rect(x + cw + 10, by + 56, cw, 48), "Botlar kupa puanına göre", St(tiny, 13, TextAnchor.MiddleCenter, false, false), Muted);
            var go = new Rect(x, by + 114, rw - 190, 84);
            Glow(new Rect(go.x - 30, go.y - 24, go.width + 60, go.height + 48), new Color(1f, .8f, .2f, .3f));
            if (Pill(go, "BAŞLAT!", Accent, Color.white, St(big, 40, TextAnchor.MiddleCenter))) m.StartMatch();
            if (Pill(new Rect(x + rw - 180, by + 114, 180, 84), "ÇIK", new Color(.7f, .15f, .2f), Color.white, St(big, 22, TextAnchor.MiddleCenter))) net.Leave();
        }
        else
        {
            Outline(new Rect(x, by + 40, rw, 48), (team ? "TAKIM DÖVÜŞÜ" : "HERKES TEK") + "  ·  " + n + " KİŞİ", St(big, 20, TextAnchor.MiddleCenter), Accent2);
            if (Pill(new Rect(a.center.x - 120, by + 120, 240, 60), "ODADAN ÇIK", new Color(.7f, .15f, .2f), Color.white, St(big, 20, TextAnchor.MiddleCenter))) net.Leave();
        }
    }
}
