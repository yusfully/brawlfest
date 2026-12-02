using UnityEngine;

/// Yeni menü düzeni: solda büyük kahraman (altıgen çerçeveden taşar), üstte avatar ve para hapları,
/// ana ekranda hedefler + sıradaki ödül + dev OYNA düğmesi, altta yüzen gezinme çubuğu.
public partial class Hud
{
    static Texture2D bg2, hexTex, spotTex;
    bool showSetup;

    // ---- Arka plan: koyu lacivert-mor yumuşak zemin, çapraz ışık huzmeleri, soluk dev altıgenler, süzülen ışıklar ----
    static Texture2D hexLine;
    void Backdrop2(float w)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (bg2 == null)
        {
            const int W = 512, H = 256;
            bg2 = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[W * H];
            Color top = new Color(.07f, .1f, .42f), bot = new Color(.13f, .04f, .3f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)H;
                    Color c = Color.Lerp(bot, top, Mathf.SmoothStep(0, 1, v));
                    // iki geniş çapraz huzme (sol alttan sağ üste)
                    float d1 = Mathf.Abs((u * 1.9f - v) - .55f), d2 = Mathf.Abs((u * 1.9f - v) - 1.05f);
                    c = Color.Lerp(c, new Color(.25f, .35f, 1f), Mathf.Exp(-d1 * d1 * 40f) * .28f);
                    c = Color.Lerp(c, new Color(.75f, .25f, 1f), Mathf.Exp(-d2 * d2 * 70f) * .2f);
                    // kahramanın arkasında geniş mavi ışık
                    float hx = (u - .26f) * 1.9f, hy = (v - .48f) * 1.5f;
                    c = Color.Lerp(c, new Color(.15f, .5f, 1f), Mathf.Exp(-(hx * hx + hy * hy) * 5f) * .42f);
                    float dx = (u - .5f) * 2f, dy = (v - .5f) * 2f;
                    c = Color.Lerp(c, new Color(.03f, .01f, .1f), Mathf.Clamp01((dx * dx * .5f + dy * dy * .7f) - .3f) * .8f); // vinyet
                    c.a = 1f; px[y * W + x] = c;
                }
            bg2.SetPixels(px); bg2.Apply();
        }
        float l = -Ui.X / Ui.S - 4, t = -Ui.Y / Ui.S - 4, fw = Screen.width / Ui.S + 8, fh = Screen.height / Ui.S + 8;
        GUI.DrawTexture(new Rect(l, t, fw, fh), bg2, ScaleMode.StretchToFill, false);
        // soluk dev altıgenler
        if (hexLine == null)
        {
            const int S = 128;
            hexLine = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2f - 1f, v = (y + .5f) / S * 2f - 1f, qx = Mathf.Abs(u), qy = Mathf.Abs(v);
                float d = Mathf.Abs(Mathf.Max(qx, qx * .5f + qy * .866f) - .86f);
                hexLine.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - d / .035f)));
            }
            hexLine.Apply();
        }
        float T = Time.unscaledTime;
        var old = GUI.color; var keep = GUI.matrix;
        for (int i = 0; i < 6; i++)
        {
            float hx = (i * .19f + .08f) * w + Mathf.Sin(T * .15f + i) * 20f, hy = 110 + (i * 233 % 520), sz = 150 + (i * 97 % 190);
            Spin(T * (i % 2 == 0 ? 3f : -2f) + i * 20f, new Vector2(hx, hy));
            GUI.color = new Color(.5f, .7f, 1f, .05f + .03f * Mathf.Sin(T * .6f + i * 1.7f));
            GUI.DrawTexture(new Rect(hx - sz * .5f, hy - sz * .5f, sz, sz), hexLine);
            GUI.matrix = keep;
        }
        // süzülen ışık tanecikleri
        for (int i = 0; i < 22; i++)
        {
            float sp = 14f + (i * 37 % 23), x0 = (i * 0.137f % 1f) * (w + 80) - 40 + Mathf.Sin(T * .4f + i * 2.1f) * 26f;
            float y0 = 760f - ((T * sp + i * 91f) % 820f), sz = 5f + (i * 13 % 9);
            float a = Mathf.Clamp01(y0 / 160f) * Mathf.Clamp01((760f - y0) / 160f);
            GUI.color = (i % 3 == 0 ? new Color(1f, .55f, 1f, .3f * a) : new Color(.55f, .85f, 1f, .32f * a));
            GUI.DrawTexture(new Rect(x0, y0, sz, sz), SpotTex());
        }
        GUI.color = old;
    }

    static Texture2D HexTex()
    {
        if (hexTex != null) return hexTex;
        const int S = 256;
        hexTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2f - 1f, v = (y + .5f) / S * 2f - 1f;
                float qx = Mathf.Abs(u), qy = Mathf.Abs(v);
                float d = Mathf.Max(qx, qx * .5f + qy * .866f) - .74f; // sivri tepeli altıgen
                Color c;
                if (d < -.035f)
                {
                    c = Color.Lerp(new Color(.07f, .14f, .62f), new Color(.16f, .5f, 1f), v * .5f + .5f);
                    float inner = Mathf.Max(qx, qx * .5f + qy * .866f);
                    if (Mathf.Abs(inner - .5f) < .012f) c = Color.Lerp(c, new Color(.5f, .9f, 1f), .5f); // iç çizgi
                    c.a = .92f;
                }
                else if (d < .035f) { c = Color.Lerp(new Color(.45f, .95f, 1f), Color.white, 1f - Mathf.Abs(d) / .035f); c.a = 1f; }
                else { float g = Mathf.Exp(-(d - .035f) / .09f) * Mathf.Clamp01((.24f - d) / .14f); c = new Color(.3f, .85f, 1f, g * .65f); } // kenarda sıfıra iner
                px[y * S + x] = c;
            }
        hexTex.SetPixels(px); hexTex.Apply();
        return hexTex;
    }

    static Texture2D SpotTex()
    {
        if (spotTex != null) return spotTex;
        const int S = 64;
        spotTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float u = (x + .5f) / S * 2f - 1f, v = (y + .5f) / S * 2f - 1f; spotTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)))); }
        spotTex.Apply();
        return spotTex;
    }
    void Glow(Rect r, Color c) { if (Event.current.type != EventType.Repaint) return; var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, SpotTex()); GUI.color = o; }

    // ---- Üst çubuk: avatar + seviye, kupa, yıldız ve altın hapları ----
    void TopBar2(float w)
    {
        int kit = m.picks[0];
        // avatar (5 dokunuş: geliştirici modu)
        var av = new Rect(16, 8, 64, 64);
        Card(new Rect(av.x - 3, av.y - 3, av.width + 6, av.height + 9), new Color(.03f, .03f, .15f, .9f));
        Card(av, new Color(1f, .62f, .1f));
        var pt = Portraits.Get(kit);
        if (pt != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(av.x - 6, av.y - 10, av.width + 12, av.height + 12), pt, ScaleMode.ScaleToFit, true);
        Card(new Rect(av.xMax - 22, av.yMax - 20, 30, 26), new Color(.95f, .25f, .3f));
        Outline(new Rect(av.xMax - 22, av.yMax - 21, 30, 26), Progress.Level.ToString(), St(big, 16, TextAnchor.MiddleCenter), Color.white);
        if (L.Button(av, GUIContent.none, ghost))
        {
            if (Time.unscaledTime - titleTapAt > 2.5f) titleTaps = 0;
            titleTapAt = Time.unscaledTime;
            if (++titleTaps >= 5 && Progress.DevAllowed) { titleTaps = 0; Progress.Dev = !Progress.Dev; Note(Progress.Dev ? "Geliştirici modu: her şey açık!" : "Geliştirici modu kapandı"); }
        }
        // seviye çubuğu
        Outline(new Rect(96, 8, 220, 28), "SEVİYE " + Progress.Level, St(big, 20), Color.white);
        Card(new Rect(96, 40, 190, 16), new Color(.03f, .03f, .15f, .8f));
        float q = Progress.LevelFrac; if (q > .03f) Card(new Rect(98, 42, Mathf.Max(12f, 186 * q), 12), Accent2);
        int need = Progress.NeedForLevel(Progress.Level + 1);
        Outline(new Rect(96, 56, 190, 16), Progress.Level >= Progress.MaxLevel ? "EN ÜST" : Progress.Points + " / " + need + " yıldız", St(tiny, 11, TextAnchor.MiddleLeft, false, false), Muted);
        // kupa hapı
        int kr = Rating.Mine; var lc = Rating.LeagueColor(kr);
        var cup = new Rect(304, 14, 178, 48);
        Card(new Rect(cup.x, cup.y + 4, cup.width, cup.height), new Color(0, 0, 0, .35f));
        Card(cup, new Color(.05f, .05f, .22f, .95f));
        Card(new Rect(cup.x + 5, cup.y + 5, 38, 38), lc);
        TrophyIcon(new Rect(cup.x + 9, cup.y + 8, 30, 32));
        Outline(new Rect(cup.x + 52, cup.y + 2, 120, 26), kr.ToString(), St(big, 20), Color.white);
        Outline(new Rect(cup.x + 52, cup.y + 26, 120, 18), Rating.League(kr) + " LİG", St(tiny, 11, TextAnchor.MiddleLeft, false, false), lc);
        // altın ve yıldız hapları (ikon haptan taşar, yeşil + düğmesi)
        var gold = new Rect(w - 16 - 190, 16, 190, 44);
        Coin(gold, Emoji.Coin, Shop.Gold.ToString("N0", Tr), Gold);
        if (Pill(new Rect(gold.xMax - 42, gold.y + 3, 38, 38), "+", Good, Color.white, St(big, 24, TextAnchor.MiddleCenter))) { hub = HubTab.Magaza; shopTab = Shop.Tab.Altin; }
        var star = new Rect(gold.x - 24 - 150, 16, 150, 44);
        Coin(star, Emoji.Star, Progress.Points.ToString("N0", Tr), Color.white);
        if (L.Button(star, GUIContent.none, ghost)) { hub = HubTab.Odul; showTrack = true; }
        // müzik aç/kapa
        bool mute = Music.Muted;
        var mb = new Rect(star.x - 24 - 112, 16, 112, 44);
        if (Pill(mb, mute ? "MÜZİK KAPALI" : "MÜZİK AÇIK", mute ? new Color(.35f, .35f, .45f, .95f) : new Color(.12f, .3f, .9f), Color.white, St(big, 13, TextAnchor.MiddleCenter))) { Music.Muted = !mute; Sfx.Play(Sfx.Kind.Tap, Vector3.zero, .5f); }
        if (mute) Box(new Rect(mb.x + 10, mb.center.y - 1, mb.width - 20, 3), new Color(1f, .35f, .3f, .9f));
    }
    /// Küçük kupa simgesi (kutularla çizilir).
    void TrophyIcon(Rect r)
    {
        var ink = new Color(.1f, .08f, .22f);
        Card(new Rect(r.x + r.width * .2f, r.y, r.width * .6f, r.height * .55f), ink);
        Card(new Rect(r.x, r.y + r.height * .08f, r.width, r.height * .22f), ink);
        Box(new Rect(r.x + r.width * .42f, r.y + r.height * .5f, r.width * .16f, r.height * .25f), ink);
        Card(new Rect(r.x + r.width * .22f, r.y + r.height * .74f, r.width * .56f, r.height * .2f), ink);
    }
    void Coin(Rect r, Texture2D icon, string val, Color c)
    {
        Card(new Rect(r.x, r.y + 4, r.width, r.height), new Color(0, 0, 0, .35f));
        Card(r, new Color(.05f, .05f, .22f, .95f));
        Icon(new Rect(r.x - 12, r.y - 6, 54, 54), icon);
        Outline(new Rect(r.x + 48, r.y, r.width - 96, r.height), val, St(big, 21), c);
    }

    // ---- Sol: kahraman ----
    void HeroColumn(float x, float lw)
    {
        int pick = m.picks[m.previewSlot];
        var kit = CharacterKit.Get(pick);
        bool open = Progress.KitOpen(pick);
        float cx = x + lw * .5f, S = Mathf.Min(lw + 60f, 540f);
        var hr = new Rect(cx - S * .5f, 640 - S, S, S);
        if (Event.current.type == EventType.Repaint)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 2f);
            Glow(new Rect(cx - S * .62f, hr.y + S * .05f, S * 1.24f, S * 1.0f), new Color(.3f, .8f, 1f, .22f + .08f * pulse));
            float hs = S * .74f;
            GUI.DrawTexture(new Rect(cx - hs * .5f, hr.y + S * .16f, hs, hs), HexTex());
            Glow(new Rect(cx - S * .32f, hr.yMax - S * .2f, S * .64f, S * .12f), new Color(0, 0, .1f, .55f)); // ayak gölgesi
            if (HeroView.Tex != null) GUI.DrawTexture(hr, HeroView.Tex, ScaleMode.ScaleToFit, true);
        }
        // ad ve seviye
        string nm = kit.Name.ToUpper(Tr);
        Outline(new Rect(cx - S * .5f - 40, 76, S + 80, 46), nm, St(big, nm.Length > 17 ? 28 : nm.Length > 13 ? 33 : 40, TextAnchor.MiddleCenter), open ? Color.white : new Color(.75f, .75f, .85f));
        int lv = Progress.KitLevel(pick);
        float bw = Mathf.Min(300f, S - 120f), bx = cx - bw * .5f + 26;
        Card(new Rect(bx - 2, 126, bw + 4, 20), new Color(.03f, .03f, .15f, .85f));
        float q = Progress.KitFrac(pick); if (q > .03f) Card(new Rect(bx, 128, Mathf.Max(14f, bw * q), 16), Good);
        Pill(new Rect(bx - 56, 118, 60, 36), "SV " + lv, Accent, Color.white, St(big, 16, TextAnchor.MiddleCenter));
        var fs = FightStyle.For(pick);
        Outline(new Rect(cx - S * .5f, 152, S, 22), fs.Name.ToUpper(Tr) + " · " + fs.Country.ToUpper(Tr), St(tiny, 12, TextAnchor.MiddleCenter, false, false), Accent2);
        // karakter değiştirme okları
        int d = 0;
        if (Pill(new Rect(cx - S * .5f + 2, 340, 54, 68), "<", new Color(.12f, .3f, .9f), Color.white, St(big, 34, TextAnchor.MiddleCenter))) d = -1;
        if (Pill(new Rect(cx + S * .5f - 56, 340, 54, 68), ">", new Color(.12f, .3f, .9f), Color.white, St(big, 34, TextAnchor.MiddleCenter))) d = 1;
        if (d != 0 && !MoveDemo.Active) { int n = CharacterKit.Count; m.picks[m.previewSlot] = (pick + d + n) % n; }
        if (!open)
        {
            var it = Shop.Find("kit" + pick);
            Pill(new Rect(cx - 170, 180, 340, 36), "KİLİTLİ" + (it != null ? " · SV " + it.NeedLv + " · " + it.Price.ToString("N0", Tr) + " ALTIN" : ""), new Color(.7f, .1f, .18f, .95f), Color.white, St(big, 15, TextAnchor.MiddleCenter));
        }
        if (MoveDemo.Active) { DemoCard(cx - Mathf.Min(250f, S * .5f), 524, Mathf.Min(500f, S)); return; }
        // süper ve özel hareket etiketleri
        float cw = Mathf.Min(250f, S * .5f - 8);
        Chip2(new Rect(cx - cw - 5, 574, cw, 36), "SÜPER", kit.SuperName, new Color(.3f, .9f, 1f));
        Chip2(new Rect(cx + 5, 574, cw, 36), "ÖZEL", SigMove.For(kit).Name, new Color(1f, .55f, 1f));
    }
    void Chip2(Rect r, string tag, string val, Color c)
    {
        Card(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, .35f));
        Card(r, new Color(.05f, .05f, .22f, .95f));
        Card(new Rect(r.x + 4, r.y + 4, 62, r.height - 8), c);
        Outline(new Rect(r.x + 4, r.y + 4, 62, r.height - 8), tag, St(big, 12, TextAnchor.MiddleCenter), new Color(.08f, .06f, .2f));
        Outline(new Rect(r.x + 74, r.y, r.width - 80, r.height), val, St(big, val.Length > 15 ? 12 : 15), Color.white);
    }

    // ---- Ana ekran: hedefler, sıradaki ödül, maç ayarı, dev düğmeler ----
    void HomeTab(Rect a)
    {
        // 1) günün hedefleri
        var g = new Rect(a.x, a.y, a.width, 196);
        Panel2(g);
        Outline(new Rect(g.x + 18, g.y + 6, 300, 32), "GÜNÜN HEDEFLERİ", St(big, 20), Color.white);
        var left = System.DateTime.Today.AddDays(1) - System.DateTime.Now;
        Outline(new Rect(g.xMax - 220, g.y + 8, 200, 28), left.Hours + "s " + left.Minutes + "dk sonra yenilenir", St(tiny, 12, TextAnchor.MiddleRight, false, false), Muted);
        var today = Goals.Today;
        for (int i = 0; i < 3; i++)
        {
            var gl = today[i]; var r = new Rect(g.x + 12, g.y + 42 + i * 50, g.width - 24, 44);
            bool done = Goals.Done(i), got = Goals.Claimed(i);
            Card(r, got ? new Color(.1f, .3f, .2f, .9f) : new Color(.05f, .05f, .24f, .9f));
            Outline(new Rect(r.x + 14, r.y, r.width - 330, r.height), gl.Text, St(big, 15), got ? new Color(.7f, 1f, .75f) : Color.white);
            float pw2 = 150, pxx = r.xMax - 300; int p = Mathf.Min(gl.Need, Goals.Progress(i));
            Card(new Rect(pxx, r.y + 15, pw2, 14), new Color(0, 0, 0, .4f));
            if (p > 0) Card(new Rect(pxx + 2, r.y + 17, Mathf.Max(10f, (pw2 - 4) * p / gl.Need), 10), done ? Good : Accent2);
            Outline(new Rect(pxx, r.y + 12, pw2, 20), p + "/" + gl.Need, St(big, 11, TextAnchor.MiddleCenter), Color.white);
            var b = new Rect(r.xMax - 136, r.y + 5, 130, 34);
            if (got) Outline(b, "ALINDI", St(big, 14, TextAnchor.MiddleCenter), Good);
            else if (done) { if (Pill(b, "AL  +" + gl.Gold, Good, Color.white, St(big, 15, TextAnchor.MiddleCenter))) { int gg = Goals.Claim(i); if (gg > 0) { Note("+" + gg + " altın!"); Sfx.Play(Sfx.Kind.Ding, Vector3.zero); } } }
            else { Icon(new Rect(b.x + 18, b.y + 4, 26, 26), Emoji.Coin); Outline(new Rect(b.x + 50, b.y, 80, b.height), "+" + gl.Gold, St(big, 16), Gold); }
        }
        // 2) sıradaki yıldız ödülü
        var nr = new Rect(a.x, a.y + 206, a.width, 84);
        Panel2(nr);
        var next = Progress.Next; var prev = Progress.Prev;
        Icon(new Rect(nr.x + 10, nr.y + 12, 60, 60), next != null && next.Egg == 2 ? Emoji.GoldEgg : next != null && next.Egg == 1 ? Emoji.Egg : Emoji.Coin);
        if (next != null)
        {
            int from = prev != null ? prev.Need : 0, pts = Progress.Points;
            Outline(new Rect(nr.x + 82, nr.y + 6, nr.width - 240, 28), "YILDIZ ÖDÜLÜ: " + next.Name.ToUpper(Tr), St(big, 17), Color.white);
            Card(new Rect(nr.x + 82, nr.y + 38, nr.width - 250, 18), new Color(0, 0, 0, .4f));
            float fq = Mathf.Clamp01((pts - from) / (float)(next.Need - from));
            if (fq > .02f) Card(new Rect(nr.x + 84, nr.y + 40, Mathf.Max(12f, (nr.width - 254) * fq), 14), Accent2);
            Outline(new Rect(nr.x + 82, nr.y + 58, nr.width - 250, 20), (next.Need - pts) + " yıldız kaldı · maç oynayarak yıldız kazanırsın", St(tiny, 12, TextAnchor.MiddleLeft, false, false), Muted);
        }
        else Outline(new Rect(nr.x + 82, nr.y, nr.width - 240, nr.height), "BÜTÜN YILDIZ ÖDÜLLERİ ALINDI!", St(big, 17), Good);
        if (Pill(new Rect(nr.xMax - 150, nr.y + 20, 136, 44), "ÖDÜL YOLU", new Color(.55f, .3f, 1f), Color.white, St(big, 15, TextAnchor.MiddleCenter))) { hub = HubTab.Odul; showTrack = true; }
        // 3) maç ayarı özeti
        bool team = m.mode == GameMode.TakimDovusu;
        var sr = new Rect(a.x, a.y + 302, a.width, 52);
        Panel2(sr);
        string sum = (team ? "TAKIM DÖVÜŞÜ" : "HERKES TEK") + "  ·  " + m.people + " KİŞİ  ·  BOTLAR " + new[] { "KOLAY", "ORTA", "ZOR" }[Mathf.Clamp(m.difficulty, 0, 2)];
        Outline(new Rect(sr.x + 18, sr.y, sr.width - 180, sr.height), sum, St(big, 16), Accent2);
        if (Pill(new Rect(sr.xMax - 150, sr.y + 6, 142, 40), "DEĞİŞTİR", new Color(.12f, .3f, .9f), Color.white, St(big, 15, TextAnchor.MiddleCenter))) showSetup = true;
        // 4) dev düğmeler
        bool locked = !Progress.KitOpen(m.picks[0]) || m.humans == 2 && !Progress.KitOpen(m.picks[1]);
        var go = new Rect(a.x, a.y + 366, a.width - 200, 100);
        float pulse = locked ? 0f : .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f);
        if (!locked) Glow(new Rect(go.x - 30, go.y - 26, go.width + 60, go.height + 52), new Color(1f, .8f, .2f, .25f + .2f * pulse));
        if (Pill(go, locked ? "KİLİTLİ KARAKTER" : "KAFESE GİR!", locked ? new Color(.35f, .4f, .55f) : Accent, Color.white, St(big, locked ? 30 : 46, TextAnchor.MiddleCenter)))
        {
            if (locked) { hub = HubTab.Karakter; Note("Bu karakter kilitli: Karakterlerim'den aç"); } else m.StartMatch();
        }
        if (Pill(new Rect(a.xMax - 188, a.y + 366, 188, 100), "ONLINE", Good, Color.white, St(big, 28, TextAnchor.MiddleCenter)))
        { m.online.Open = true; m.previewSlot = 0; if (!Progress.KitOpen(m.picks[0])) m.picks[0] = 0; }
        float hw = (a.width - 12) * .5f;
        if (Pill(new Rect(a.x, a.y + 478, hw, 58), "ANTRENMAN", new Color(.7f, .3f, 1f), Color.white, St(big, 20, TextAnchor.MiddleCenter)))
        { if (!Progress.KitOpen(m.picks[0])) Note("Bu karakter kilitli"); else m.StartTraining(); }
        if (Pill(new Rect(a.x + hw + 12, a.y + 478, hw, 58), "HAREKETLER", new Color(.15f, .45f, 1f), Color.white, St(big, 20, TextAnchor.MiddleCenter))) showMoves = true;
    }
    void Panel2(Rect r)
    {
        Card(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0, 0, 0, .35f));
        Card(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(.35f, .6f, 1f, .55f));
        Card(r, new Color(.08f, .09f, .34f, .97f));
    }

    // ---- Maç ayarları penceresi ----
    void SetupModal(float w)
    {
        Box(new Rect(-Ui.X / Ui.S - 4, -Ui.Y / Ui.S - 4, Screen.width / Ui.S + 8, Screen.height / Ui.S + 8), new Color(.02f, .01f, .08f, .72f));
        var a = new Rect(w * .5f - 380, 120, 760, 470);
        Panel2(a);
        bool team = m.mode == GameMode.TakimDovusu;
        float rx = a.x + 28, rw = a.width - 56, y = a.y + 16;
        Outline(new Rect(rx, y, rw, 40), "MAÇ AYARLARI", St(big, 28, TextAnchor.MiddleCenter), Color.white); y += 54;
        m.mode = (GameMode)Seg(rx, y, rw, "Mod", new[] { "Takım Dövüşü", "Herkes Tek" }, (int)m.mode); y += 54;
        Outline(new Rect(rx, y, 130, 44), "KİŞİ", label, Muted);
        Card(new Rect(rx + 120, y, rw - 120, 44), Chip);
        if (Pill(new Rect(rx + 124, y + 4, 52, 36), "-", new Color(1, 1, 1, .1f), Color.white)) m.people = Mathf.Max(2, m.people - 1);
        if (Pill(new Rect(rx + rw - 56, y + 4, 52, 36), "+", new Color(1, 1, 1, .1f), Color.white)) m.people = Mathf.Min(8, m.people + 1);
        string split = team ? m.people + " kişi  ·  " + (m.people + 1) / 2 + " v " + m.people / 2 : m.people + " boksör";
        Outline(new Rect(rx + 180, y, rw - 240, 44), split, St(big, 20, TextAnchor.MiddleCenter), Accent2); y += 54;
        m.humans = TouchPad.Enabled ? Seg(rx, y, rw, "Oyna", new[] { "İzle", "Sen oyna" }, Mathf.Min(m.humans, 1)) : Seg(rx, y, rw, "Klavye", new[] { "İzle", "1 kişi", "2 kişi" }, m.humans); y += 54;
        m.difficulty = Seg(rx, y, rw, "Botlar", new[] { "Kolay", "Orta", "Zor" }, m.difficulty); y += 54;
        if (m.humans == 2 && team) { m.humansSameTeam = Seg(rx, y, rw, "İkiniz", new[] { "Aynı takım", "Rakip" }, m.humansSameTeam ? 0 : 1) == 0; y += 54; }
        if (m.humans == 2) m.previewSlot = Seg(rx, y, rw, "Seçen", new[] { "Oyuncu 1", "Oyuncu 2" }, m.previewSlot); else m.previewSlot = 0;
        if (Pill(new Rect(a.center.x - 140, a.yMax - 74, 280, 58), "TAMAM", Good, Color.white, St(big, 26, TextAnchor.MiddleCenter))) showSetup = false;
    }

    // ---- Alt gezinme: yüzen çubuk; parlak kenarlı kutucuklar, seçili olan büyüyüp yukarı fırlar ----
    void Nav2(float w)
    {
        string[] names = { "OYNA", "KARAKTER", "MAĞAZA", "HEDEFLER", "SIRALAMA" };
        Texture2D[] icons = { Glove, Portraits.Get(m.picks[0]), NavIcons.Shop, NavIcons.Target, NavIcons.Trophy };
        Color[] cols = { new Color(1f, .68f, .08f), new Color(.2f, .6f, 1f), new Color(.3f, .82f, .25f), new Color(.85f, .35f, 1f), new Color(1f, .5f, .2f) };
        float slot = 132, bw = slot * 5 + 28, bx = w * .5f - bw * .5f;
        var bar = new Rect(bx, 648, bw, 68);
        Card(new Rect(bar.x, bar.y + 6, bar.width, bar.height), new Color(0, 0, 0, .45f));
        Card(new Rect(bar.x - 3, bar.y - 3, bar.width + 6, bar.height + 6), new Color(.3f, .75f, 1f, .75f));
        Card(bar, new Color(.04f, .04f, .2f, .98f));
        Card(new Rect(bar.x + 10, bar.y + 3, bar.width - 20, 3), new Color(1, 1, 1, .12f)); // üst ışık çizgisi
        for (int i = 0; i < 5; i++)
        {
            bool on = (int)hub == i;
            float cx = bx + 14 + slot * (i + .5f), sz = on ? 70 : 52;
            var r = new Rect(cx - sz * .5f, on ? 618 : 652, sz, sz);
            if (on) Glow(new Rect(cx - 70, 586, 140, 120), new Color(cols[i].r, cols[i].g, cols[i].b, .5f));
            // kutucuk: gölge, parlak kenar, renkli yüz, üstte parlama
            Card(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0, 0, 0, .45f));
            Card(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), on ? Color.white : new Color(.3f, .75f, 1f, .8f));
            Color face = on ? cols[i] : new Color(.1f, .16f, .52f);
            Card(new Rect(r.x, r.y + 3, r.width, r.height - 3), new Color(face.r * .6f, face.g * .6f, face.b * .65f, 1f));
            Card(new Rect(r.x, r.y, r.width, r.height - 5), face);
            Card(new Rect(r.x + 5, r.y + 4, r.width - 10, r.height * .34f), new Color(1, 1, 1, on ? .28f : .12f));
            if (icons[i] != null && Event.current.type == EventType.Repaint)
            {
                float pad = i == 1 ? -sz * .12f : sz * .12f; // portre kutucuktan taşar
                GUI.DrawTexture(new Rect(r.x + pad, r.y + pad - (i == 1 ? sz * .1f : 3f), sz - pad * 2, sz - pad * 2), icons[i], ScaleMode.ScaleToFit, true);
            }
            if (L.Button(new Rect(cx - slot * .5f, 600, slot, 120), GUIContent.none, ghost)) { if (i == 4) GameCenter.Show(); else { hub = (HubTab)i; showMoves = false; showTrack = false; } }
            Outline(new Rect(cx - 66, on ? 692 : 700, 132, 18), names[i], St(big, on ? 15 : 10, TextAnchor.MiddleCenter), on ? Color.white : Muted);
            if (i == 3 && Claimable()) { Card(new Rect(r.xMax - 10, r.y - 8, 22, 22), Color.white); Card(new Rect(r.xMax - 8, r.y - 6, 18, 18), new Color(1f, .2f, .25f)); }
        }
        if (Time.unscaledTime - GameCenter.StatusAt < 3f)
            Pill(new Rect(w * .5f - 260, 560, 520, 40), GameCenter.Status, new Color(.02f, .07f, .25f, .92f), Color.white, tinyBold);
    }
}
