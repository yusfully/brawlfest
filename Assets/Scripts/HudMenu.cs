using UnityEngine;

/// Oyun tarzı ana menü: üst çubuk (seviye, altın), solda karakter, sağda sekme içeriği, altta sekmeler.
public partial class Hud
{
    /// Menü kamerası karakteri ekranın bu kesrine koyar (sol sütunun ortası).
    public static float PreviewFrac = .27f;

    enum HubTab { Oyna, Karakter, Magaza, Odul }
    HubTab hub;
    Shop.Tab shopTab;
    int titleTaps; float titleTapAt = -9f;
    string note = ""; float noteAt = -9f;
    void Note(string t) { note = t; noteAt = Time.unscaledTime; }

    static readonly System.Globalization.CultureInfo Tr = new System.Globalization.CultureInfo("tr-TR");
    static readonly Color Good = new Color(.32f, .82f, .22f), Gold = new Color(1f, .8f, .2f), Deep = new Color(.05f, .05f, .24f, .96f), Blue = new Color(.15f, .55f, 1f);

    GUIStyle St(GUIStyle b, int size, TextAnchor a = TextAnchor.MiddleLeft, bool wrap = false, bool bold = true)
    {
        var f = bold ? Heavy : Demi; // oyun yazı tipi varsa sahte kalınlaştırma yapma
        var st = new GUIStyle(b) { fontSize = bold ? Fs(size) : size, alignment = a, wordWrap = wrap, fontStyle = f != null ? FontStyle.Normal : bold ? FontStyle.Bold : FontStyle.Normal, clipping = TextClipping.Overflow };
        if (f != null) st.font = f;
        else if (!bold && Heavy != null) st.font = GUI.skin.label.font; // küçük açıklamalar sade yazı tipinde
        return st;
    }

    void Icon(Rect r, Texture2D t) { if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true); }

    void Hub(float w)
    {
        MenuStyles();
        Shop.Kit = m.picks[0]; // mağazada alınanlar seçili karaktere
        float pw = Mathf.Clamp(w * .52f, 640f, 820f), px = w - pw - 22, lw = px - 24;
        PreviewFrac = (12f + lw * .5f) / w;
        GUI.enabled = !eggOn && !showSetup; // pencere açıkken alttakiler tıklanmasın
        Backdrop2(w);
        bool full = hub == HubTab.Odul; // hedefler tam ekran: karakter görünmez
        if (!full) HeroColumn(12, lw);
        var area = full ? new Rect(24, 84, w - 48, 546) : new Rect(px, 84, pw, 540);
        if (hub == HubTab.Oyna && !showMoves) HomeTab(area);
        else
        {
            Panel2(area);
            switch (hub)
            {
                case HubTab.Oyna: MovesPanel(area); break;
                case HubTab.Karakter: CharsTab(area); break;
                case HubTab.Magaza: ShopTab(area); break;
                default: GoalsTab(area); break;
            }
        }
        TopBar2(w);
        Nav2(w);
        if (Time.unscaledTime - Goals.NewsAt < 4f) { Note(Goals.News); Goals.NewsAt = -99f; }
        float t = Time.unscaledTime - noteAt;
        if (t < 2.4f && note != "")
        {
            float a = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((2.4f - t) * 3f);
            var r = new Rect(w * .5f - 280, 560, 560, 50);
            Card(r, new Color(.12f, .08f, .2f, .95f * a));
            Outline(r, note, St(big, 22, TextAnchor.MiddleCenter), new Color(1f, .92f, .5f, a));
        }
        GUI.enabled = true;
        if (showSetup) SetupModal(w);
        EggShow(w);
    }

    // ---- Arka plan: canlı mavi zemin; karakter parlayan yuvarlak pencerede görünür ----
    static Texture2D bg; static float bgFrac = -1f, bgAspect;
    void Backdrop(float w, float px)
    {
        if (Event.current.type != EventType.Repaint) return;
        float frac = Mathf.Round(PreviewFrac * 200f) / 200f, aspect = w / 720f;
        if (bg == null || frac != bgFrac || Mathf.Abs(aspect - bgAspect) > .01f)
        {
            bgFrac = frac; bgAspect = aspect;
            int H = 270, W = Mathf.RoundToInt(H * aspect);
            if (bg == null || bg.width != W) bg = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px2 = new Color[W * H];
            float cx = frac * W, cy = H * .5f, rad = H * .3f;
            Color top = new Color(.12f, .36f, 1f), bot = new Color(.22f, .07f, .5f); // mavi → mor
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (float)H; // 0 alt
                    Color c = Color.Lerp(bot, top, v);
                    // altıgen desen izi
                    float hx = x / 14f, hy = y / 12f + (Mathf.FloorToInt(hx) % 2) * .5f;
                    float edge = Mathf.Min(Mathf.Abs(hx - Mathf.Round(hx)), Mathf.Abs(hy - Mathf.Round(hy)));
                    if (edge < .06f) c = Color.Lerp(c, Color.white, .05f);
                    float band = Mathf.Repeat((x + y * .7f) / (float)W * 2.2f, 1f); // çapraz ışık şeritleri
                    if (band < .16f) c = Color.Lerp(c, new Color(.5f, .7f, 1f), .09f * (1f - band / .16f));
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy) * 1.1f);
                    float a = Mathf.Clamp01((d - rad) / 2f); // pencere içi saydam
                    // pencere çevresinde camgöbeği parıltı
                    float ring = Mathf.Exp(-Mathf.Pow((d - rad) / 3.5f, 2f)), glow = Mathf.Exp(-Mathf.Max(0, d - rad) / 14f) * .55f;
                    c = Color.Lerp(c, new Color(.35f, .9f, 1f), Mathf.Max(ring, glow * a));
                    // pencere içi: kafesi biraz sustur
                    if (a < 1f) { c = Color.Lerp(new Color(.08f, .25f, .7f), c, a); a = Mathf.Max(a, .32f * (1f - Mathf.Clamp01(d / rad) * .6f)); a = Mathf.Max(a, ring); }
                    px2[y * W + x] = new Color(c.r, c.g, c.b, a);
                }
            bg.SetPixels(px2); bg.Apply();
        }
        // ekranın tamamını kapla (kenar boşlukları dahil)
        float l = -Ui.X / Ui.S - 4, t = -Ui.Y / Ui.S - 4, fw = Screen.width / Ui.S + 8, fh = Screen.height / Ui.S + 8;
        // doku 0..w x 0..720'ye göre; dışarısını kenar rengiyle doldur (pencereyi kapatmadan)
        Color rim = new Color(.06f, .22f, .66f);
        Box(new Rect(l, t, -l, fh), rim); Box(new Rect(w, t, fw, fh), rim);
        Box(new Rect(0, t, w, -t), rim); Box(new Rect(0, 720, w, fh), rim);
        GUI.DrawTexture(new Rect(0, 0, w, 720), bg);
        // ayak altında parlayan zemin
        float fx = PreviewFrac * w;
        Card(new Rect(fx - 150, 498, 300, 26), new Color(.35f, .9f, 1f, .25f));
    }

    // ---- Üst çubuk ----
    void TopBar(float w)
    {
        Box(new Rect(-Ui.X / Ui.S - 4, -Ui.Y / Ui.S - 4, Screen.width / Ui.S + 8, 82 + Ui.Y / Ui.S + 4), new Color(.06f, .22f, .7f, .97f));
        Box(new Rect(-Ui.X / Ui.S - 4, 78, Screen.width / Ui.S + 8, 5), new Color(.02f, .08f, .3f, .9f));
        if (Glove != null) GUI.DrawTexture(new Rect(14, 8, 66, 66), Glove);
        var logo = new Rect(82, 10, St(big, 30).CalcSize(L.G(Title)).x, 62);
        Outline(logo, Title, St(big, 30), Accent2);
        if (L.Button(logo, GUIContent.none, ghost))
        {
            if (Time.unscaledTime - titleTapAt > 2.5f) titleTaps = 0;
            titleTapAt = Time.unscaledTime;
            if (++titleTaps >= 5 && Progress.DevAllowed)
            {
                titleTaps = 0; Progress.Dev = !Progress.Dev;
                Note(Progress.Dev ? "Geliştirici modu: her şey açık!" : "Geliştirici modu kapandı");
            }
        }
        // hesap seviyesi
        float x = logo.xMax + 22;
        Card(new Rect(x - 3, 11, 60, 60), new Color(1f, 1f, 1f, .9f));
        Card(new Rect(x, 14, 54, 54), new Color(.95f, .35f, .25f));
        Outline(new Rect(x, 14, 54, 54), Progress.Level.ToString(), St(big, 26, TextAnchor.MiddleCenter), Color.white);
        Outline(new Rect(x + 64, 14, 180, 24), "HESAP SEVİYESİ", St(tiny, 13), Muted);
        Card(new Rect(x + 64, 42, 170, 12), new Color(1, 1, 1, .12f));
        float q = Progress.LevelFrac; if (q > .03f) Card(new Rect(x + 64, 42, Mathf.Max(12f, 170 * q), 12), Accent2);
        // online kupa puanı ve ligi
        int kr = Rating.Mine; var lc = Rating.LeagueColor(kr);
        Card(new Rect(x + 250, 14, 170, 54), new Color(0, 0, 0, .25f));
        Outline(new Rect(x + 262, 14, 150, 26), "KUPA " + kr, St(big, 20), lc);
        Outline(new Rect(x + 262, 40, 150, 22), Rating.League(kr) + " LİG", St(tiny, 12), lc);
        // altın ve puan
        var gold = new Rect(w - 16 - 230, 16, 230, 50);
        Card(gold, Deep);
        Icon(new Rect(gold.x + 8, gold.y + 7, 36, 36), Emoji.Coin);
        Outline(new Rect(gold.x + 52, gold.y, 120, 50), Shop.Gold.ToString("N0", Tr), St(big, 24), Gold);
        if (Pill(new Rect(gold.xMax - 48, gold.y + 7, 40, 36), "+", Good, Color.white, St(big, 26, TextAnchor.MiddleCenter))) { hub = HubTab.Magaza; shopTab = Shop.Tab.Altin; }
        var pts = new Rect(gold.x - 12 - 170, 16, 170, 50);
        Card(pts, Deep);
        Icon(new Rect(pts.x + 8, pts.y + 8, 34, 34), Emoji.Star);
        Outline(new Rect(pts.x + 50, pts.y, 120, 50), Progress.Points.ToString("N0", Tr), St(big, 22), Color.white);
    }

    // ---- Sol sütun: seçili karakter ----
    void HubLeft(float x, float lw)
    {
        int pick = m.picks[m.previewSlot];
        var kit = CharacterKit.Get(pick);
        bool open = Progress.KitOpen(pick);
        float cw = Mathf.Min(500f, lw), cx = x + (lw - cw) * .5f;
        Card(new Rect(cx, 92, cw, 70), new Color(.03f, .1f, .36f, .85f));
        Outline(new Rect(cx + 18, 94, cw - 36, 40), kit.Name.ToUpper(Tr), St(big, 30), open ? Color.white : new Color(.75f, .75f, .8f));
        var fs = FightStyle.For(pick);
        Pill(new Rect(cx + cw - 190, 100, 172, 26), fs.Name.ToUpper(Tr) + " · " + fs.Country.ToUpper(Tr), new Color(1f, .8f, .2f, .25f), Accent2, St(tiny, 12, TextAnchor.MiddleCenter));
        int lv = Progress.KitLevel(pick);
        Outline(new Rect(cx + 18, 132, 110, 22), "SV " + lv, St(big, 16), Accent2);
        Card(new Rect(cx + 70, 138, cw - 190, 12), new Color(0, 0, 0, .35f));
        float q = Progress.KitFrac(pick); if (q > .03f) Card(new Rect(cx + 70, 138, Mathf.Max(12f, (cw - 190) * q), 12), Good);
        Outline(new Rect(cx + cw - 110, 132, 92, 22), "Yükseltme " + UpSum(pick) + "/" + Upgrades.Count * Upgrades.Max, St(tiny, 13, TextAnchor.MiddleRight), new Color(.6f, 1f, .7f));
        if (!open)
        {
            var it = Shop.Find("kit" + pick);
            Pill(new Rect(cx + cw * .5f - 160, 170, 320, 34), "KİLİTLİ · " + (it != null ? "Sv " + it.NeedLv + " · " + it.Price + " altın" : ""), new Color(.55f, .08f, .14f, .92f), Color.white, tinyBold);
        }
        // altta bilgi kartı (hareket önizlemesinde hasar kartı)
        float y = 524;
        if (MoveDemo.Active) { DemoCard(cx, y, cw); return; }
        Card(new Rect(cx, y, cw, 104), new Color(.03f, .1f, .36f, .9f));
        void Line(float ly, string tag, string val, Color c)
        {
            Pill(new Rect(cx + 64, ly, 86, 24), tag, new Color(c.r, c.g, c.b, .22f), c, new GUIStyle(tiny) { fontSize = 12, fontStyle = FontStyle.Bold });
            Outline(new Rect(cx + 160, ly, cw - 224, 24), val, St(tinyBold, 16), Color.white);
        }
        Line(y + 10, "SÜPER", kit.SuperName, new Color(.4f, 1f, 1f));
        Line(y + 40, "ÖZEL", SigMove.For(kit).Name, new Color(1f, .6f, 1f));
        Line(y + 70, "AVANTAJ", kit.Perk, new Color(1f, .85f, .4f));
        int d = 0;
        if (Pill(new Rect(cx + 8, y + 24, 48, 56), "<", new Color(1, 1, 1, .1f), Color.white, new GUIStyle(big) { fontSize = 40 })) d = -1;
        if (Pill(new Rect(cx + cw - 56, y + 24, 48, 56), ">", new Color(1, 1, 1, .1f), Color.white, new GUIStyle(big) { fontSize = 40 })) d = 1;
        if (d != 0) { int n = CharacterKit.Count; m.picks[m.previewSlot] = (pick + d + n) % n; }
    }

    // ---- Alt sekmeler: kabarık yuvarlak simge butonları ----
    void BottomNav(float w)
    {
        string[] names = { "OYNA", "KARAKTERLER", "MAĞAZA", "HEDEFLER", "SIRALAMA" };
        Texture2D[] icons = { Emoji.Get(6), Emoji.Get(3), Emoji.Coin, Emoji.Egg, Emoji.Star };
        Color[] cols = { Accent, Blue, Good, new Color(.85f, .3f, 1f), new Color(1f, .55f, .15f) };
        var bar = new Rect(-Ui.X / Ui.S - 4, 640, Screen.width / Ui.S + 8, 80 + Ui.Y / Ui.S + 8);
        Box(bar, new Color(.03f, .1f, .36f, .97f));
        Box(new Rect(bar.x, 636, bar.width, 5), new Color(.35f, .65f, 1f, .8f));
        float slot = (w - 40) / 5f;
        for (int i = 0; i < 5; i++)
        {
            bool on = (int)hub == i;
            float cx = 20 + slot * (i + .5f), sz = on ? 64 : 54;
            var r = new Rect(cx - sz * .5f, on ? 632 : 646, sz, sz);
            if (Pill(r, "", on ? cols[i] : new Color(.12f, .3f, .75f), Color.white)) { if (i == 4) GameCenter.Show(); else hub = (HubTab)i; }
            Icon(new Rect(r.x + 9, r.y + 7, sz - 18, sz - 20), icons[i]);
            Outline(new Rect(cx - 90, 700, 180, 24), names[i], St(big, on ? 17 : 15, TextAnchor.MiddleCenter), on ? Color.white : Muted);
            if (i == 3 && Claimable()) Card(new Rect(r.xMax - 16, r.y - 2, 18, 18), new Color(1f, .2f, .25f));
        }
        if (Time.unscaledTime - GameCenter.StatusAt < 3f)
            Pill(new Rect(w * .5f - 260, 584, 520, 40), GameCenter.Status, new Color(.02f, .07f, .25f, .92f), Color.white, tinyBold);
    }

    // ---- OYNA ----
    bool showMoves;
    void PlayTab(Rect a)
    {
        if (showMoves) { MovesPanel(a); return; }
        bool team = m.mode == GameMode.TakimDovusu;
        float rx = a.x + 24, rw = a.width - 48, y = a.y + 18;
        Outline(new Rect(rx, y, rw, 34), "HIZLI MAÇ", St(big, 26), Color.white); y += 44;
        m.mode = (GameMode)Seg(rx, y, rw, "Mod", new[] { "Takım Dövüşü", "Herkes Tek" }, (int)m.mode); y += 52;
        Outline(new Rect(rx, y, 130, 44), "KİŞİ", label, Muted);
        Card(new Rect(rx + 120, y, rw - 120, 44), Chip);
        if (Pill(new Rect(rx + 124, y + 4, 52, 36), "-", new Color(1, 1, 1, .1f), Color.white)) m.people = Mathf.Max(2, m.people - 1);
        if (Pill(new Rect(rx + rw - 56, y + 4, 52, 36), "+", new Color(1, 1, 1, .1f), Color.white)) m.people = Mathf.Min(8, m.people + 1);
        string split = team ? m.people + " kişi  ·  " + (m.people + 1) / 2 + " v " + m.people / 2 : m.people + " boksör";
        Outline(new Rect(rx + 180, y, rw - 240, 44), split, St(big, 20, TextAnchor.MiddleCenter), Accent2); y += 52;
        m.humans = TouchPad.Enabled ? Seg(rx, y, rw, "Oyna", new[] { "İzle", "Sen oyna" }, Mathf.Min(m.humans, 1)) : Seg(rx, y, rw, "Klavye", new[] { "İzle", "1 kişi", "2 kişi" }, m.humans); y += 52;
        m.difficulty = Seg(rx, y, rw, "Botlar", new[] { "Kolay", "Orta", "Zor" }, m.difficulty); y += 52;
        if (m.humans == 2 && team) { m.humansSameTeam = Seg(rx, y, rw, "İkiniz", new[] { "Aynı takım", "Rakip" }, m.humansSameTeam ? 0 : 1) == 0; y += 52; }
        if (m.humans == 2) { m.previewSlot = Seg(rx, y, rw, "Seçen", new[] { "Oyuncu 1", "Oyuncu 2" }, m.previewSlot); y += 52; } else m.previewSlot = 0;

        // ipucu
        string[] tips = TouchPad.Enabled
            ? new[] { "Sol başparmak yürür, sağ başparmak vurur", "YUMRUK → TEKME kaydır: YUMRUK-TEKME  ·  TEKME → YUMRUK kaydır: TEKME-YUMRUK", "EĞİL → YUMRUK kaydır: TUZAK  ·  YUMRUK → KAÇ kaydır: DÖNEN YUMRUK", "Rakibin dibinde YUMRUK: TUTMA  ·  Küçük düğmeler: ÖZEL TUTUŞ ve ATIŞ", "Komboyu gardla karşıla: rakip açık verir, hemen vur", "Karakterin yalnız KAZANINCA güçlenir" }
            : new[] { "Geri, ileri + Yumruk: KOMBO YUMRUK  ·  + Tekme: KOMBO TEKME", "Geri, ileri + Çelme: ÖZEL TUTUŞ  ·  V: ATIŞ  ·  B: TUZAK", "Süper zor dolar: dolmadan basınca ÖZEL hareket", "Karakterin yalnız KAZANINCA güçlenir" };
        float bw = (rw - 12) * .5f;
        if (Pill(new Rect(rx, a.yMax - 146, bw, 46), "HAREKETLER", new Color(.2f, .45f, 1f), Color.white, St(big, 18, TextAnchor.MiddleCenter))) showMoves = true;
        if (Pill(new Rect(rx + bw + 12, a.yMax - 146, bw, 46), "ANTRENMAN", new Color(.75f, .3f, 1f), Color.white, St(big, 18, TextAnchor.MiddleCenter)))
        {
            if (!Progress.KitOpen(m.picks[0])) Note("Bu karakter kilitli"); else m.StartTraining();
        }
        Outline(new Rect(rx, a.yMax - 176, rw, 24), tips[(int)(Time.unscaledTime / 5f) % tips.Length], St(tiny, 15, TextAnchor.MiddleCenter, false, false), new Color(1f, .75f, 1f));

        bool locked = !Progress.KitOpen(m.picks[0]) || m.humans == 2 && !Progress.KitOpen(m.picks[1]);
        var go = new Rect(rx, a.yMax - 92, rw - 170, 74);
        float pulse = locked ? 0f : .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f);
        if (!locked) Card(new Rect(go.x - 5, go.y - 5, go.width + 10, go.height + 10), new Color(1f, .85f, .3f, .2f + .2f * pulse));
        if (Pill(go, locked ? "KİLİTLİ KARAKTER" : "KAFESE GİR!", locked ? new Color(.35f, .4f, .55f) : Accent, Color.white, St(big, 32, TextAnchor.MiddleCenter)))
        {
            if (locked) { hub = HubTab.Karakter; Note("Bu karakter kilitli: Karakterlerim'den aç"); } else m.StartMatch();
        }
        if (Pill(new Rect(rx + rw - 160, a.yMax - 92, 160, 74), "ONLINE", Good, Color.white, St(big, 24, TextAnchor.MiddleCenter)))
        { m.online.Open = true; m.previewSlot = 0; if (!Progress.KitOpen(m.picks[0])) m.picks[0] = 0; }
    }

    // ---- KARAKTERLERİM ----
    float charScroll, charDragY; bool charDragged;
    static readonly Upgrades.Up[] SpecialOrder = { Upgrades.Up.Super, Upgrades.Up.KomboYumruk, Upgrades.Up.KomboTekme, Upgrades.Up.OzelTutus, Upgrades.Up.Firlat, Upgrades.Up.Tuzak };
    static string ShortMove(Upgrades.Up u) => u == Upgrades.Up.Super ? "SÜPER" : u == Upgrades.Up.KomboYumruk ? "KOMBO" : u == Upgrades.Up.KomboTekme ? "TEKME" : u == Upgrades.Up.OzelTutus ? "ÖZEL" : u == Upgrades.Up.Firlat ? "ATIŞ" : "TUZAK";
    void CharsTab(Rect a)
    {
        Outline(new Rect(a.x + 24, a.y + 12, 400, 34), "KARAKTERLERİM", St(big, 26), Color.white);
        int openN = 0; for (int i = 0; i < CharacterKit.Count; i++) if (Progress.KitOpen(i)) openN++;
        Outline(new Rect(a.xMax - 224, a.y + 12, 200, 34), openN + " / " + CharacterKit.Count + " açık", St(tiny, 16, TextAnchor.MiddleRight), Muted);
        // 2'li kart ızgarası; solda karakterin portresi (yumrukları karenin dışına taşar). Parmakla kaydırılır.
        int cols = 2, rows = Mathf.CeilToInt(CharacterKit.Count / (float)cols);
        var view = new Rect(a.x + 12, a.y + 50, a.width - 24, a.height - 50 - 124);
        float gap = 12, cw = (view.width - gap - 12) / cols, ch = 134, ph = 104;
        float content = rows * (ch + gap) + 14, maxScroll = Mathf.Max(0f, content - view.height);
        var e = Event.current;
        if (view.Contains(e.mousePosition))
        {
            if (e.type == EventType.MouseDown) { charDragY = e.mousePosition.y; charDragged = false; }
            else if (e.type == EventType.MouseDrag) { float d = e.mousePosition.y - charDragY; if (Mathf.Abs(d) > 6f) charDragged = true; charScroll -= d; charDragY = e.mousePosition.y; e.Use(); }
            else if (e.type == EventType.ScrollWheel) { charScroll += e.delta.y * 20f; e.Use(); }
        }
        charScroll = Mathf.Clamp(charScroll, 0f, maxScroll);
        int sel = m.picks[m.previewSlot];
        GUI.BeginGroup(view);
        for (int i = 0; i < CharacterKit.Count; i++)
        {
            var kit = CharacterKit.All[i];
            var r = new Rect(6 + (i % cols) * (cw + gap), 14 + (i / cols) * (ch + gap) - charScroll, cw, ch);
            if (r.yMax < -20 || r.y > view.height + 20) continue;
            bool open = Progress.KitOpen(i), on = i == sel;
            if (on) Card(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Accent);
            Card(new Rect(r.x, r.y + 4, r.width, r.height), new Color(0, 0, 0, .35f));
            Card(r, open ? new Color(.17f, .16f, .4f, .98f) : new Color(.12f, .1f, .2f, .98f));
            if (L.Button(r, GUIContent.none, ghost) && !charDragged) { m.picks[m.previewSlot] = i; if (m.net.InRoom && open) m.net.ChangeLook(i); }
            // portre karesi
            var sq = new Rect(r.x + 8, r.y + 8, ph - 16, ph - 16);
            Card(sq, open ? new Color(kit.Skin.r * .55f + .2f, kit.Skin.g * .55f + .2f, kit.Skin.b * .55f + .3f, 1f) : new Color(.25f, .25f, .3f, 1f));
            var tex = Portraits.Get(i);
            if (tex != null && Event.current.type == EventType.Repaint)
            {
                float big = sq.width * 1.32f; // karenin dışına taşsın
                var pr = new Rect(sq.center.x - big * .5f, sq.yMax - big * .93f, big, big);
                GUI.DrawTexture(pr, tex, ScaleMode.ScaleToFit, true, 0, open ? Color.white : new Color(.25f, .25f, .3f, 1f), 0, 0);
            }
            float tx = sq.xMax + 14, tw = r.xMax - tx - 10;
            Outline(new Rect(tx, r.y + 8, tw, 28), kit.Name.ToUpper(Tr), St(tinyBold, 17), open ? Color.white : Muted);
            Pill(new Rect(tx, r.y + 38, St(tiny, 12).CalcSize(L.G(kit.Role)).x + 20, 22), kit.Role, new Color(1f, .5f, .2f, .3f), new Color(1f, .75f, .5f), St(tiny, 12, TextAnchor.MiddleCenter));
            if (open)
            {
                int lv = Progress.KitLevel(i);
                Outline(new Rect(tx, r.y + 66, 70, 24), "SV " + lv, St(big, 16), Good);
                Card(new Rect(tx + 60, r.y + 74, tw - 60, 10), new Color(0, 0, 0, .35f));
                float q = Progress.KitFrac(i); if (q > .03f) Card(new Rect(tx + 60, r.y + 74, Mathf.Max(10f, (tw - 60) * q), 10), Good);
            }
            else
            {
                var it2 = Shop.Find("kit" + i);
                Outline(new Rect(tx, r.y + 64, tw, 26), "KİLİTLİ · " + (it2 != null ? "Sv " + it2.NeedLv + " · " + it2.Price.ToString("N0", Tr) + " altın" : ""), St(tiny, 13), new Color(1f, .5f, .5f));
            }
            // altta: alınan özel hareket versiyonları etiket olarak
            float cx2 = r.x + 10, cy2 = r.y + ph - 2;
            var chip = St(tinyBold, 11, TextAnchor.MiddleCenter);
            int shown = 0;
            foreach (var u in SpecialOrder)
            {
                int v = Upgrades.Level(i, u); if (v <= 0) continue;
                string lab = Upgrades.PrefixFor(i, v).Trim() + " " + ShortMove(u);
                float cwid = chip.CalcSize(L.G(lab)).x + 16;
                if (cx2 + cwid > r.xMax - 8) break;
                var vc = Fighter.VerColor(v);
                Pill(new Rect(cx2, cy2, cwid, 22), lab, new Color(vc.r, vc.g, vc.b, .3f), vc, chip);
                cx2 += cwid + 5; shown++;
            }
            if (shown == 0) Outline(new Rect(cx2, cy2, r.width - 20, 22), open ? "Özel hareket versiyonu yok · GELİŞTİR'den al" : "", St(tiny, 11), Muted);
        }
        GUI.EndGroup();
        if (maxScroll > 0f) // kaydırma çubuğu
        {
            float bh = view.height * view.height / content, by = view.y + (view.height - bh) * (charScroll / maxScroll);
            Card(new Rect(view.xMax - 5, by, 5, bh), new Color(1, 1, 1, .35f));
        }
        // seçili karakter: özel hareket gelişim yolu (SÜPER / ÖZEL / KOMBO) ya da kilitliyse açma düğmeleri
        var row = new Rect(a.x + 18, a.yMax - 114, a.width - 36, 100);
        Card(row, Deep);
        var sk = CharacterKit.Get(sel);
        if (Progress.KitOpen(sel))
        {
            var ups = new[] { Upgrades.Up.Super, Upgrades.Up.OzelTutus, Upgrades.Up.KomboYumruk };
            string[] tags = { "SÜPER", "ÖZEL", "KOMBO" };
            Color[] tc = { new Color(.3f, .9f, 1f), new Color(1f, .55f, 1f), new Color(1f, .8f, .25f) };
            float colW = (row.width - 20) / 3f;
            for (int k = 0; k < 3; k++)
            {
                var u = ups[k]; int lv = Upgrades.Level(sel, u);
                float bx = row.x + 10 + k * colW;
                Card(new Rect(bx + 2, row.y + 6, 56, 22), tc[k]);
                Outline(new Rect(bx + 2, row.y + 6, 56, 22), tags[k], St(big, 11, TextAnchor.MiddleCenter), new Color(.08f, .06f, .2f));
                string vn = Upgrades.VersionName(sel, u, lv);
                Outline(new Rect(bx + 64, row.y + 4, colW - 70, 26), vn, St(big, vn.Length > 20 ? 10 : vn.Length > 15 ? 12 : 14), lv > 0 ? Fighter.VerColor(lv) : Color.white);
                // 6 aşama: dolu olanlar renkli
                for (int p = 0; p <= Upgrades.Max; p++)
                {
                    var pr = new Rect(bx + 2 + p * 22, row.y + 36, 18, 14);
                    Card(pr, p <= lv ? (p == 0 ? Color.white : Fighter.VerColor(p)) : new Color(1, 1, 1, .12f));
                }
                var b = new Rect(bx + 2, row.y + 58, colW - 14, 34);
                if (lv >= Upgrades.Max) { Pill(b, "EN ÜST AŞAMA", new Color(1, 1, 1, .08f), Good, St(big, 13, TextAnchor.MiddleCenter)); continue; }
                bool early = Upgrades.Early(sel, u); int cost = Upgrades.Cost(sel, u); bool can = Shop.Gold >= cost;
                string nx = Upgrades.PrefixFor(sel, lv + 1).Trim();
                string bt = early ? "HEMEN " + nx + " · " + cost.ToString("N0", Tr) : nx + " AL · " + cost.ToString("N0", Tr);
                if (Pill(b, bt, can ? (early ? Good : Gold) : new Color(.3f, .3f, .42f), can && !early ? new Color(.2f, .1f, 0f) : Color.white, St(big, bt.Length > 22 ? 10 : 12, TextAnchor.MiddleCenter)))
                {
                    bool ok = Upgrades.Buy(sel, u);
                    Note(ok ? Upgrades.VersionName(sel, u, lv + 1) + " açıldı!" : "Altının yetmiyor: " + cost.ToString("N0", Tr) + " lazım" + (early ? " (Sv " + Upgrades.NeedKitLevel(u, lv) + "'te " + Upgrades.Price(u, lv).ToString("N0", Tr) + ")" : ""));
                    if (ok) Sfx.Play(Sfx.Kind.Ding, Vector3.zero);
                }
                if (early) Outline(new Rect(bx + 136, row.y + 34, colW - 146, 18), "Sv " + Upgrades.NeedKitLevel(u, lv) + "'te " + Upgrades.Price(u, lv).ToString("N0", Tr), St(tiny, 10, TextAnchor.MiddleLeft, false, false), Muted);
            }
            return;
        }
        Outline(new Rect(row.x + 16, row.y + 4, row.width * .45f, 40), sk.Name.ToUpper(Tr), St(big, 20), Accent2);
        Outline(new Rect(row.x + 16, row.y + 48, row.width - 32, 40), "Kilitli: hesap seviyen gelince altınla ya da hemen satın alarak aç", St(tiny, 13, TextAnchor.MiddleLeft, true, false), Muted);
        var it = Shop.Find("kit" + sel);
        var btn = new Rect(row.xMax - 250, row.y + 6, 240, 40);
        if (it != null)
        {
            // 1) hesap seviyesi gelince altınla  2) hemen gerçek parayla
            var b1 = new Rect(row.xMax - 470, row.y + 6, 220, 40);
            bool lvOk = Progress.Level >= it.NeedLv, can = lvOk && Shop.Gold >= it.Price;
            string t1 = lvOk ? "AÇ · " + it.Price.ToString("N0", Tr) + " ALTIN" : "Hesap Sv " + it.NeedLv + "'te altınla";
            if (Pill(b1, t1, can ? Gold : new Color(.35f, .33f, .4f), can ? new Color(.2f, .1f, 0f) : Color.white, St(big, lvOk ? 16 : 13, TextAnchor.MiddleCenter)))
                Note(Shop.Buy(it) ? sk.Name + " açıldı!" : !lvOk ? "Hesap seviyen " + it.NeedLv + " olunca altınla açabilirsin" : "Altının yetmiyor: " + it.Price + " lazım");
            var kp = Shop.KitPack(sel);
            if (kp != null && Pill(btn, Store.Busy ? "Bekle…" : "HEMEN AL · " + (kp.Price != "" ? kp.Price : "₺"), Good, Color.white, St(big, 16, TextAnchor.MiddleCenter))) Store.Buy(kp);
        }
    }

    // ---- MAĞAZA ----
    void ShopTab(Rect a)
    {
        float tx = a.x + 16, tw = (a.width - 32) / Shop.TabNames.Length;
        for (int i = 0; i < Shop.TabNames.Length; i++)
        {
            bool on = (int)shopTab == i;
            if (Pill(new Rect(tx + i * tw + 3, a.y + 14, tw - 6, 44), Shop.TabNames[i], on ? (i == 4 ? Good : Accent) : Chip, on ? Color.white : Muted, St(big, 16, TextAnchor.MiddleCenter))) shopTab = (Shop.Tab)i;
        }
        var body = new Rect(a.x + 16, a.y + 70, a.width - 32, a.height - 84);
        if (shopTab == Shop.Tab.Altin) { GoldPacks(body); return; }
        if (shopTab == Shop.Tab.Guc || shopTab == Shop.Tab.Sus)
        {
            Outline(new Rect(body.x, body.y - 4, body.width, 24), "ANA KARAKTERİN: " + CharacterKit.Get(m.picks[0]).Name.ToUpper(Tr) + "  ·  aldıkların yalnız ona işler", St(tinyBold, 14, TextAnchor.MiddleCenter), Accent2);
            body = new Rect(body.x, body.y + 24, body.width, body.height - 24);
        }
        if (shopTab == Shop.Tab.Stil) { StilTab(body); return; }
        var list = new System.Collections.Generic.List<Shop.Item>();
        foreach (var i in Shop.Items) if (i.Tab == shopTab) list.Add(i);
        int cols = list.Count > 12 ? 4 : a.width > 820 ? 3 : 2, rows = Mathf.Max(3, Mathf.CeilToInt(list.Count / (float)cols));
        float gap = 10, cw = (body.width - gap * (cols - 1)) / cols, ch = Mathf.Min(120f, (body.height - gap * (rows - 1)) / rows);
        for (int k = 0; k < list.Count; k++)
        {
            var it = list[k];
            var r = new Rect(body.x + (k % cols) * (cw + gap), body.y + (k / cols) * (ch + gap), cw, ch);
            ItemCard(r, it);
        }
    }

    void ItemCard(Rect r, Shop.Item it)
    {
        bool have = Shop.Unlocked(it);
        Card(r, have ? new Color(.07f, .26f, .2f, .96f) : new Color(.06f, .06f, .26f, .96f));
        bool small = r.height < 95;
        Outline(new Rect(r.x + 12, r.y + 4, r.width - 24, 26), it.Name, St(tinyBold, small ? 15 : 18), have ? Good : Color.white);
        string desc = it.Desc;
        if (it.Level > 0 && !have) desc += "  ·  Hesap Sv " + it.Level + "'de bedava";
        Outline(new Rect(r.x + 12, r.y + (small ? 28 : 34), small ? r.width - 24 : r.width - 28, small ? 18 : r.height - 76), desc, St(tiny, small ? 11 : 13, TextAnchor.UpperLeft, !small, false), Muted);
        var b = small ? new Rect(r.xMax - 112, r.yMax - 32, 104, 28) : new Rect(r.xMax - 150, r.yMax - 42, 140, 34);
        if (it.Style > 0 && have)
        {
            bool on = Shop.Style == it.Style;
            if (Pill(b, on ? "TAKILI" : "TAK", on ? Good : Accent, Color.white, St(big, 16, TextAnchor.MiddleCenter)))
            { Shop.Style = on ? 0 : it.Style; Note(on ? "Vuruş stili çıkarıldı" : it.Name + " takıldı!"); }
        }
        else if (have) Pill(b, "ALINDI", new Color(1, 1, 1, .08f), Good, St(big, 15, TextAnchor.MiddleCenter));
        else if (!Shop.Ready(it)) Pill(b, "Önce: " + Shop.Find(it.Needs).Name, new Color(1, 1, 1, .06f), Muted, St(tiny, 12, TextAnchor.MiddleCenter));
        else
        {
            bool can = Shop.Gold >= it.Price;
            if (Pill(b, it.Price.ToString("N0", Tr), can ? Gold : new Color(.35f, .33f, .4f), can ? new Color(.2f, .1f, 0f) : Color.white, St(big, 18, TextAnchor.MiddleCenter)))
                Note(Shop.Buy(it) ? it.Name + " alındı!" : "Altının yetmiyor: " + it.Price.ToString("N0", Tr) + " lazım");
            Icon(new Rect(b.x + 8, b.y + 6, 22, 22), Emoji.Coin);
        }
    }

    static int UpSum(int kit) { int n = 0; foreach (var l in Upgrades.Levels(kit)) n += l; return n; }
    int devTab; // 0 hareketler, 1 vuruş stilleri
    int demoU = -1, demoV, demoKit = -1; // önizlenen özel hareket ve versiyonu

    /// Soldaki karakterin altında: önizlenen versiyon, hasarı, nasıl açılır; < > ile versiyonlar arası gez.
    void DemoCard(float cx, float y, float cw)
    {
        int kit = MoveDemo.Kit; var u = MoveDemo.Move; int v = MoveDemo.Ver, have = Upgrades.Level(kit, u);
        Card(new Rect(cx, y, cw, 104), new Color(.03f, .1f, .36f, .92f));
        Outline(new Rect(cx + 60, y + 4, cw - 120, 30), Upgrades.VersionName(kit, u, v), St(big, 19, TextAnchor.MiddleCenter), v > 0 ? Fighter.VerColor(v) : Color.white);
        float d = Upgrades.DemoDamage(kit, u, v, out string how);
        float d0 = Upgrades.DemoDamage(kit, u, have, out _);
        string more = v > have && d0 > 0f ? "  (+" + Mathf.RoundToInt((d / d0 - 1f) * 100f) + "%)" : "";
        Outline(new Rect(cx + 60, y + 34, cw - 120, 30), "HASAR " + Mathf.RoundToInt(d) + more + "  ·  " + how, St(big, 18, TextAnchor.MiddleCenter), Gold);
        string tag = v <= have ? (v == have ? "ŞU AN SENDE BU VAR" : "ALDIN") : "Karakter Sv " + Upgrades.NeedKitLevel(u, v - 1) + "'te " + Upgrades.Price(u, v - 1).ToString("N0", Tr) + " altın · hemen: " + (Upgrades.Price(u, v - 1) * 3).ToString("N0", Tr);
        if (v > have + 1) tag = "Önce V" + (have + 1) + " al · Karakter Sv " + Upgrades.NeedKitLevel(u, v - 1);
        Outline(new Rect(cx + 60, y + 66, cw - 120, 26), "V" + v + " · " + Upgrades.VersionAdds(kit, u, v), St(tiny, 13, TextAnchor.MiddleCenter, true, false), Color.white);
        Outline(new Rect(cx + 60, y + 86, cw - 120, 18), tag, St(tiny, 12, TextAnchor.MiddleCenter), v <= have ? Good : Muted);
        if (Pill(new Rect(cx + 8, y + 24, 48, 56), "<", new Color(1, 1, 1, v > 0 ? .15f : .05f), Color.white, new GUIStyle(big) { fontSize = 40 }) && v > 0) demoV = v - 1;
        if (Pill(new Rect(cx + cw - 56, y + 24, 48, 56), ">", new Color(1, 1, 1, v < Upgrades.Max ? .15f : .05f), Color.white, new GUIStyle(big) { fontSize = 40 }) && v < Upgrades.Max) demoV = v + 1;
        // torbanın üstünde hasar sayısı
        var cam = Camera.main;
        if (cam != null && Time.unscaledTime - MoveDemo.ShownAt < 1.4f && MoveDemo.Total > 0f)
        {
            Vector3 p = cam.WorldToScreenPoint(MoveDemo.BagPos + Vector3.up * 1.1f);
            if (p.z > 0)
            {
                Vector2 q = Ui.FromScreen(p);
                float t = Time.unscaledTime - MoveDemo.ShownAt, a = Mathf.Clamp01((1.4f - t) * 3f);
                Outline(new Rect(q.x - 80, q.y - 30 - t * 14f, 160, 44), "-" + Mathf.RoundToInt(MoveDemo.Total), St(big, 34, TextAnchor.MiddleCenter), new Color(1f, .9f, .25f, a));
            }
        }
    }
    /// GELİŞTİR: seçili karakterin hareketlerini ve vuruş stillerini seviye seviye yükselt.
    void StilTab(Rect body)
    {
        int kit = m.picks[0];
        var ck = CharacterKit.Get(kit);
        float hw = Mathf.Min(420f, body.width * .42f);
        Outline(new Rect(body.x, body.y, body.width - hw - 10, 30), ck.Name.ToUpper() + "  ·  Sv " + Progress.KitLevel(kit), St(big, 19, TextAnchor.MiddleLeft), Color.white);
        string[] tabs = { "HAREKETLER", "VURUŞ STİLLERİ" };
        float tw = hw / 2f;
        for (int i = 0; i < 2; i++)
            if (Pill(new Rect(body.xMax - hw + i * tw + 2, body.y, tw - 4, 32), tabs[i], devTab == i ? Accent : Chip, devTab == i ? Color.white : Muted, St(big, 13, TextAnchor.MiddleCenter))) devTab = i;
        var g = new Rect(body.x, body.y + 40, body.width, body.height - 40);
        float gap = 8; int cols = 3, rows = devTab == 0 ? 5 : 4;
        float cw = (g.width - gap * (cols - 1)) / cols, ch = (g.height - gap * (rows - 1)) / rows;
        Rect Cell(int k) => new Rect(g.x + (k % cols) * (cw + gap), g.y + (k / cols) * (ch + gap), cw, ch);
        var tStyle = St(tinyBold, 15); var dStyle = St(tiny, 12, TextAnchor.UpperLeft, true, false); var bStyle = St(big, 13, TextAnchor.MiddleCenter);

        if (devTab == 0)
        {
            if (demoKit != kit) { demoKit = kit; demoU = (int)Upgrades.Up.KomboYumruk; demoV = Mathf.Min(Upgrades.Max, Upgrades.Level(kit, Upgrades.Up.KomboYumruk) + 1); }
            if (demoU >= 0) MoveDemo.Want(kit, (Upgrades.Up)demoU, demoV);
            for (int k = 0; k < Upgrades.Count; k++)
            {
                var u = (Upgrades.Up)k; int lv = Upgrades.Level(kit, u);
                var r = Cell(k);
                bool sp = Upgrades.Special(u);
                bool sel = sp && demoU == k;
                if (sel) Card(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, .8f, .2f, .95f));
                Card(r, sel ? new Color(.1f, .12f, .42f, .98f) : new Color(.06f, .06f, .26f, .96f));
                if (sp && L.Button(new Rect(r.x, r.y, r.width, r.height - 36), GUIContent.none, GUIStyle.none)) { demoU = k; demoV = Mathf.Min(Upgrades.Max, lv + 1); }
                float tx0 = 10;
                if (sp) { Pill(new Rect(r.x + 6, r.y + 4, 24, 22), ">", sel ? Gold : new Color(1, 1, 1, .15f), sel ? new Color(.2f, .1f, 0f) : Color.white, St(big, 13, TextAnchor.MiddleCenter)); tx0 = 36; }
                Outline(new Rect(r.x + tx0, r.y + 4, r.width - 80 - tx0, 22), Upgrades.VersionName(kit, u, lv), tStyle, sp ? (lv >= 5 ? new Color(1f, .85f, .2f) : lv > 0 ? new Color(1f, .6f, 1f) : Color.white) : Color.white);
                Outline(new Rect(r.xMax - 84, r.y + 4, 76, 22), (sp ? "V" : "Sv ") + lv + "/" + Upgrades.Max, St(tiny, 13, TextAnchor.MiddleRight), lv > 0 ? Good : Muted);
                var bar = new Rect(r.x + 10, r.y + 28, r.width - 20, 5);
                GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, .1f), 0, 2);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * lv / Upgrades.Max, bar.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Good, 0, 2);
                string desc = sp ? (lv >= Upgrades.Max ? "En üst versiyon" : "Sonraki: " + Upgrades.PrefixFor(kit, lv + 1).Trim() + " · " + Upgrades.VersionAdds(kit, u, lv + 1).Split('·')[0].Trim())
                    : lv >= Upgrades.Max ? Upgrades.What(u, lv) : (lv > 0 ? Upgrades.What(u, lv) + " → " : "") + Upgrades.What(u, lv + 1).Replace("Hasar ", lv > 0 ? "" : "Hasar ");
                Outline(new Rect(r.x + 10, r.y + 36, r.width - 134, r.height - 40), desc, dStyle, Muted);
                var btn = new Rect(r.xMax - 122, r.yMax - 32, 114, 28);
                if (lv >= Upgrades.Max) { Pill(btn, "EN ÜST", new Color(1, 1, 1, .08f), Good, bStyle); continue; }
                bool can = Upgrades.CanBuy(kit, u, out string why);
                bool lockedLv = Upgrades.Early(kit, u); // seviye gelmeden: 3 katı altınla hemen al
                int price = Upgrades.Cost(kit, u);
                if (lockedLv) Outline(new Rect(btn.x - 4, btn.y - 15, btn.width + 8, 14), "Sv " + Upgrades.NeedKitLevel(u, lv) + "'te " + Upgrades.Price(u, lv).ToString("N0", Tr), St(tiny, 10, TextAnchor.MiddleCenter, false, false), Muted);
                if (Pill(btn, (lockedLv ? "    HEMEN " : "    ") + price.ToString("N0", Tr), can ? (lockedLv ? Good : Gold) : new Color(.35f, .33f, .4f), can && !lockedLv ? new Color(.2f, .1f, 0f) : Color.white, lockedLv ? St(big, 11, TextAnchor.MiddleCenter) : bStyle))
                {
                    bool ok = Upgrades.Buy(kit, u);
                    Note(ok ? (sp ? Upgrades.VersionName(kit, u, lv + 1) + " açıldı!" : Upgrades.Name(kit, u) + " Sv " + (lv + 1) + "!") : "Altının yetmiyor: " + price.ToString("N0", Tr) + " lazım");
                    if (ok && sp) { demoU = k; demoV = lv + 1; }
                }
                Icon(new Rect(btn.x + 6, btn.y + 4, 20, 20), Emoji.Coin);
            }
        }
        else if (devTab == 1)
        {
            var hits = KitStyles.For(kit); int eq = KitStyles.Equipped(kit);
            for (int k = 0; k < hits.Length; k++)
            {
                var h = hits[k]; int lv = KitStyles.Level(h); var col = KitStyles.EffectColor(h.Effect);
                var r = Cell(k);
                Card(r, lv > 0 ? new Color(.07f, .26f, .2f, .96f) : new Color(.06f, .06f, .26f, .96f));
                GUI.DrawTexture(new Rect(r.x, r.y, 5, r.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, col, 0, 0);
                Outline(new Rect(r.x + 12, r.y + 4, r.width - 90, 22), (h.Own ? "★ " : "") + h.Name, tStyle, lv > 0 ? col : Color.white);
                Outline(new Rect(r.xMax - 84, r.y + 4, 76, 22), "Sv " + lv + "/" + KitStyles.MaxLv, St(tiny, 13, TextAnchor.MiddleRight), lv > 0 ? Good : Muted);
                string desc = KitStyles.EffectDesc(h.Effect, Mathf.Max(1, lv)) + (lv == 0 && h.Own ? "  ·  Karakter Sv " + h.FreeAt + "'te bedava" : "");
                Outline(new Rect(r.x + 12, r.y + 28, r.width - 20, r.height - 62), desc, dStyle, Muted);
                if (lv > 0)
                {
                    bool on = eq == h.Effect;
                    if (Pill(new Rect(r.x + 10, r.yMax - 32, 80, 28), on ? "TAKILI" : "TAK", on ? Good : Accent, Color.white, bStyle))
                    { KitStyles.Equip(kit, on ? 0 : h.Effect); Note(on ? "Vuruş stili çıkarıldı" : h.Name + " takıldı!"); }
                }
                var btn = new Rect(r.xMax - 122, r.yMax - 32, 114, 28);
                if (lv >= KitStyles.MaxLv) { Pill(btn, "EN ÜST", new Color(1, 1, 1, .08f), Good, bStyle); continue; }
                int price = KitStyles.Price(h, lv); bool can = Shop.Gold >= price;
                if (Pill(btn, "    " + price.ToString("N0", Tr), can ? Gold : new Color(.35f, .33f, .4f), can ? new Color(.2f, .1f, 0f) : Color.white, bStyle))
                    Note(KitStyles.Buy(h) ? h.Name + (lv == 0 ? " alındı ve takıldı!" : " Sv " + (lv + 1) + "!") : "Altının yetmiyor: " + price.ToString("N0", Tr) + " lazım");
                Icon(new Rect(btn.x + 6, btn.y + 4, 20, 20), Emoji.Coin);
            }
        }
        else
        {
            int k = 0; float w2 = (g.width - gap) / 2;
            foreach (var it in Shop.Items) if (it.Tab == Shop.Tab.Stil) { ItemCard(new Rect(g.x + k * (w2 + gap), g.y, w2, Mathf.Min(130f, g.height)), it); k++; }
        }
    }

    void GoldPacks(Rect body)
    {
        float gap = 14, cw = (body.width - gap * 2) / 3, ch = body.height - 70;
        for (int i = 0; i < Shop.Packs.Length; i++)
        {
            var p = Shop.Packs[i];
            var r = new Rect(body.x + i * (cw + gap), body.y + 4, cw, ch);
            Card(r, new Color(.06f, .06f, .26f, .96f));
            float s = 70 + i * 18;
            for (int c = 0; c <= i; c++) Icon(new Rect(r.center.x - s * .5f + (c - i * .5f) * 26, r.y + 30 - c * 6, s, s), Emoji.Coin);
            Outline(new Rect(r.x, r.y + 150, r.width, 44), "+" + p.Gold.ToString("N0", Tr), St(big, 34, TextAnchor.MiddleCenter), Gold);
            Outline(new Rect(r.x, r.y + 192, r.width, 28), p.Name, St(tiny, 16, TextAnchor.MiddleCenter), Color.white);
            string price = p.Price != "" ? p.Price : "…";
            if (Pill(new Rect(r.x + 18, r.yMax - 64, r.width - 36, 48), Store.Busy ? "Bekle…" : price, Good, Color.white, St(big, 22, TextAnchor.MiddleCenter))) Store.Buy(p);
        }
        string st = Store.Status;
        if (Time.unscaledTime - Shop.PackAt < 4f && Shop.LastPack != null) st = "+" + Shop.LastPack.Gold + " altın eklendi! Teşekkürler!";
        if (st == "") st = "Altınla güç, vuruş stili, aksesuar ve karakter alabilirsin";
        if (Pill(new Rect(body.xMax - 210, body.y - 2, 200, 30), "SATIN ALIMLARI GERİ YÜKLE", new Color(1, 1, 1, .12f), Color.white, St(tiny, 11, TextAnchor.MiddleCenter))) Store.Restore();
        Outline(new Rect(body.x, body.yMax - 58, body.width, 26), st, St(tiny, 16, TextAnchor.MiddleCenter, false, false), Color.white);
        Outline(new Rect(body.x, body.yMax - 30, body.width, 22), "Oynayarak da altın kazanırsın: her maç puanının dörtte biri", St(tiny, 13, TextAnchor.MiddleCenter, false, false), Muted);
    }

    // ---- HEDEFLER: günlük hedefler, giriş serisi, yumurtalar ----
    bool showTrack;
    bool Claimable() { if (Goals.StreakReady || Goals.FreeReady || Goals.Eggs + Goals.GoldEggs > 0) return true; for (int i = 0; i < 3; i++) if (Goals.Done(i) && !Goals.Claimed(i)) return true; return false; }

    void GoalsTab(Rect a)
    {
        if (showTrack) { RewardsTrack(a); return; }
        float lx = a.x + 20, lw2 = a.width * .54f - 26, rx = a.x + a.width * .54f + 6, rw2 = a.xMax - 20 - rx;
        // günlük hedefler
        Outline(new Rect(lx, a.y + 10, lw2, 30), "GÜNÜN HEDEFLERİ", St(big, 22), Color.white);
        var left = System.DateTime.Today.AddDays(1) - System.DateTime.Now;
        Outline(new Rect(lx, a.y + 10, lw2, 30), "yenilenir: " + left.Hours + "s " + left.Minutes + "dk", St(tiny, 13, TextAnchor.MiddleRight, false, false), Muted);
        var today = Goals.Today;
        for (int i = 0; i < 3; i++)
        {
            var g = today[i]; var r = new Rect(lx, a.y + 46 + i * 74, lw2, 66);
            bool done = Goals.Done(i), got = Goals.Claimed(i);
            Card(r, got ? new Color(.14f, .26f, .18f, .9f) : Deep);
            Outline(new Rect(r.x + 14, r.y + 4, r.width - 150, 30), g.Text, St(tinyBold, 17), got ? Good : Color.white);
            int p = Goals.Progress(i);
            Card(new Rect(r.x + 14, r.y + 40, r.width - 170, 12), new Color(1, 1, 1, .1f));
            if (p > 0) Card(new Rect(r.x + 14, r.y + 40, Mathf.Max(12f, (r.width - 170) * p / (float)g.Need), 12), done ? Good : Accent2);
            Outline(new Rect(r.xMax - 152, r.y + 34, 40, 24), p + "/" + g.Need, St(tiny, 13), Muted);
            var b = new Rect(r.xMax - 108, r.y + 14, 98, 38);
            if (got) Pill(b, "ALINDI", new Color(1, 1, 1, .06f), Good, St(big, 15, TextAnchor.MiddleCenter));
            else if (done) { if (Pill(b, "+" + g.Gold, Gold, new Color(.2f, .1f, 0), St(big, 18, TextAnchor.MiddleCenter))) Note("+" + Goals.Claim(i) + " altın!"); }
            else { Pill(b, "+" + g.Gold, new Color(1, 1, 1, .06f), Muted, St(big, 16, TextAnchor.MiddleCenter)); }
        }
        Outline(new Rect(lx, a.y + 270, lw2, 22), "Üçünü de bitir: bonus SÜRPRİZ YUMURTA", St(tiny, 13, TextAnchor.MiddleLeft, false, false), new Color(1f, .8f, .5f));
        // giriş serisi
        Outline(new Rect(lx, a.y + 298, lw2, 30), "GİRİŞ SERİSİ", St(big, 20), Color.white);
        float bw = (lw2 - 6 * 6) / 7f; int streak = Goals.Streak; bool ready = Goals.StreakReady;
        for (int d = 0; d < 7; d++)
        {
            var r = new Rect(lx + d * (bw + 6), a.y + 332, bw, 74);
            bool got = d < (ready ? (streak % 7) : (streak == 0 ? 0 : (streak - 1) % 7 + 1));
            bool next = ready && d == streak % 7;
            Card(r, got ? new Color(.14f, .3f, .2f, .95f) : next ? new Color(1f, .5f, .15f, .45f + .25f * Mathf.Sin(Time.unscaledTime * 4f)) : new Color(1, 1, 1, .06f));
            Outline(new Rect(r.x, r.y + 2, r.width, 20), (d + 1) + ". GÜN", St(tiny, 11, TextAnchor.MiddleCenter), Muted);
            if (d == 6) Icon(new Rect(r.center.x - 18, r.y + 24, 36, 40), Emoji.GoldEgg);
            else { Icon(new Rect(r.center.x - 13, r.y + 24, 26, 26), Emoji.Coin); Outline(new Rect(r.x, r.y + 50, r.width, 20), Goals.StreakGold[d].ToString(), St(tiny, 13, TextAnchor.MiddleCenter), Gold); }
        }
        if (ready && Pill(new Rect(lx, a.y + 414, lw2, 46), "GÜNLÜK ÖDÜLÜ AL!", Good, Color.white, St(big, 20, TextAnchor.MiddleCenter))) Note(Goals.ClaimStreak());
        if (!ready) Outline(new Rect(lx, a.y + 414, lw2, 46), "Yarın gel, seriyi bozma! (" + streak + ". gün)", St(tiny, 15, TextAnchor.MiddleCenter, false, false), Muted);
        if (Pill(new Rect(lx, a.yMax - 54, lw2, 40), "YILDIZ YOLU", new Color(1, 1, 1, .08f), Accent2, St(big, 16, TextAnchor.MiddleCenter))) showTrack = true;

        // yumurtalar
        Card(new Rect(rx, a.y + 10, rw2, a.height - 20), new Color(.05f, .05f, .22f, .92f));
        Outline(new Rect(rx + 16, a.y + 16, rw2 - 32, 30), "SÜRPRİZ YUMURTALAR", St(big, 20), Gold);
        float ex = rx + 16, ey = a.y + 56;
        int n = Goals.Eggs, gn = Goals.GoldEggs;
        for (int k = 0; k < Goals.MaxEggs; k++)
        {
            var r = new Rect(ex + k * ((rw2 - 32) / 4f), ey, (rw2 - 32) / 4f - 8, 110);
            Card(r, new Color(0, 0, 0, .25f));
            bool gold = k < gn, has = k < gn + n;
            if (!has) { Outline(r, "boş", St(tiny, 12, TextAnchor.MiddleCenter, false, false), new Color(1, 1, 1, .25f)); continue; }
            float wob = Mathf.Sin(Time.unscaledTime * 3f + k) * 3f;
            Icon(new Rect(r.center.x - 30, r.y + 10 + wob, 60, 72), gold ? Emoji.GoldEgg : Emoji.Egg);
            if (Pill(new Rect(r.x + 6, r.yMax - 28, r.width - 12, 24), "KIR!", gold ? Gold : Accent, gold ? new Color(.2f, .1f, 0) : Color.white, St(big, 13, TextAnchor.MiddleCenter)))
                StartEgg(gold);
        }
        ey += 126;
        // bedava yumurta
        long fl = Goals.FreeLeft;
        Card(new Rect(rx + 16, ey, rw2 - 32, 60), Deep);
        Icon(new Rect(rx + 26, ey + 8, 38, 44), Emoji.Egg);
        Outline(new Rect(rx + 74, ey + 4, rw2 - 220, 26), "BEDAVA YUMURTA", St(tinyBold, 15), Color.white);
        Outline(new Rect(rx + 74, ey + 30, rw2 - 220, 22), fl > 0 ? (fl / 3600) + "s " + (fl % 3600 / 60) + "dk sonra" : "Hazır!", St(tiny, 13, TextAnchor.MiddleLeft, false, false), fl > 0 ? Muted : Good);
        if (fl <= 0 && Pill(new Rect(rx + rw2 - 126, ey + 12, 100, 36), "AL", Good, Color.white, St(big, 16, TextAnchor.MiddleCenter))) Note(Goals.TakeFree() ? "Yumurta eklendi!" : "Yumurta yuvaların dolu");
        ey += 72;
        // 10 galibiyet
        int need = Goals.WinsToChampion;
        Card(new Rect(rx + 16, ey, rw2 - 32, 60), Deep);
        Icon(new Rect(rx + 26, ey + 8, 38, 44), Emoji.GoldEgg);
        Outline(new Rect(rx + 74, ey + 4, rw2 - 110, 26), "ŞAMPİYON YUMURTASI", St(tinyBold, 15), Gold);
        Card(new Rect(rx + 74, ey + 36, rw2 - 180, 12), new Color(1, 1, 1, .1f));
        if (need < 10) Card(new Rect(rx + 74, ey + 36, Mathf.Max(12f, (rw2 - 180) * (10 - need) / 10f), 12), Gold);
        Outline(new Rect(rx + rw2 - 100, ey + 30, 80, 24), (10 - need) + "/10 galibiyet", St(tiny, 12, TextAnchor.MiddleRight), Muted);
        ey += 72;
        // 4 maçta çatlak
        Card(new Rect(rx + 16, ey, rw2 - 32, 50), Deep);
        Outline(new Rect(rx + 26, ey, rw2 - 52, 50), "Her 4 maçta bir yumurta çatlar:  " + Goals.Cracks + "/4", St(tiny, 14, TextAnchor.MiddleLeft, false, false), Color.white);
    }

    void RewardsTrack(Rect a)
    {
        Outline(new Rect(a.x + 24, a.y + 12, 400, 34), "PUAN YOLU", St(big, 26), Color.white);
        if (Pill(new Rect(a.xMax - 150, a.y + 12, 130, 36), "GERİ", new Color(1, 1, 1, .08f), Color.white, St(big, 15, TextAnchor.MiddleCenter))) showTrack = false;
        Outline(new Rect(a.x + 24, a.y + 50, a.width - 48, 22), "Maç oynadıkça yıldız kazanırsın; yıldızlar seviyeni yükseltir ve burada altın ile yumurta verir", St(tiny, 13, TextAnchor.MiddleLeft, false, false), Muted);
        var all = Progress.All;
        int half = Mathf.CeilToInt(all.Length / 2f);
        float cw = (a.width - 48 - 12) / 2f, rh = (a.height - 96) / half;
        for (int i = 0; i < all.Length; i++)
        {
            var r = all[i];
            bool got = Progress.Points >= r.Need || Progress.Dev;
            var b = new Rect(a.x + 24 + (i / half) * (cw + 12), a.y + 84 + (i % half) * rh, cw, rh - 4);
            Card(b, got ? new Color(.14f, .26f, .18f, .9f) : new Color(1, 1, 1, .05f));
            Outline(new Rect(b.x + 10, b.y, 70, b.height), r.Need.ToString(), St(tinyBold, 14), got ? Good : Accent2);
            Outline(new Rect(b.x + 70, b.y, cw - 110, b.height), r.Name, St(tiny, 14), got ? Color.white : Muted);
            if (got) Card(new Rect(b.xMax - 26, b.center.y - 7, 14, 14), Good);
        }
    }

    // ---- Yumurta kırma gösterisi ----
    bool eggOn, eggGold; float eggAt; Goals.Prize prize;
    void StartEgg(bool gold) { eggOn = true; eggGold = gold; eggAt = Time.unscaledTime; prize = null; eggCracked = false; eggTick = 0f; Sfx.Play(Sfx.Kind.Squeak, Vector3.zero); }
    float eggTick; bool eggCracked;
    void EggShow(float w)
    {
        if (!eggOn) return;
        float t = Time.unscaledTime - eggAt;
        const float Crack = 1.5f;
        Box(new Rect(-Ui.X / Ui.S - 4, -Ui.Y / Ui.S - 4, Screen.width / Ui.S + 8, Screen.height / Ui.S + 8), new Color(.02f, .01f, .08f, Mathf.Clamp01(t * 4f) * .9f));
        Vector2 c = new Vector2(w * .5f, 320);
        Color glowC = eggGold ? new Color(1f, .8f, .2f) : new Color(.3f, .8f, 1f);
        var keep = GUI.matrix;
        if (t < Crack)
        {
            float k = t / Crack;
            // arkada dönen ışınlar ve nabız gibi atan ışık
            for (int i = 0; i < 10; i++)
            {
                Spin(i * 36f + t * 30f, c);
                Card(new Rect(c.x - 9, c.y - 300, 18, 220), new Color(glowC.r, glowC.g, glowC.b, .08f + .1f * k));
                GUI.matrix = keep;
            }
            Glow(new Rect(c.x - 260, c.y - 260, 520, 520), new Color(glowC.r, glowC.g, glowC.b, .25f + .3f * k + .1f * Mathf.Sin(t * 12f)));
            // sallanır, gittikçe hızlanır; zıplar
            float shake = Mathf.Sin(t * (18f + k * 50f)) * Mathf.Lerp(3f, 16f, k);
            float hop = Mathf.Abs(Mathf.Sin(t * (5f + k * 8f))) * 14f * k, sc = 1f + Mathf.Sin(t * 22f) * .03f * k;
            Spin(shake, new Vector2(c.x, c.y + 110));
            Zoom(new Vector2(sc, 2f - sc), new Vector2(c.x, c.y + 120));
            var er = new Rect(c.x - 130, c.y - 150 - hop, 260, 260);
            if (k < .55f) Icon(er, eggGold ? Emoji.GoldEgg : Emoji.Egg);
            else
            {
                // çatladı: aradan ışık sızar
                float gap = (k - .55f) / .45f * 10f;
                Glow(new Rect(c.x - 150, c.y - 60 - hop, 300, 110), new Color(1f, 1f, .8f, .5f + .4f * Mathf.Sin(t * 30f)));
                Icon(new Rect(er.x, er.y + gap, er.width, er.height), Emoji.EggBottom(eggGold));
                Icon(new Rect(er.x, er.y - gap, er.width, er.height), Emoji.EggTop(eggGold));
            }
            GUI.matrix = keep;
            if (Event.current.type == EventType.Repaint)
            {
                // sallandıkça tıkırdar (gittikçe sıklaşır), ortasında çatlar
                if (Time.unscaledTime >= eggTick) { eggTick = Time.unscaledTime + Mathf.Lerp(.32f, .12f, k); Sfx.Play(Sfx.Kind.Pop, Vector3.zero, .45f + .4f * k, 1.6f + .5f * k); }
                if (k >= .55f && !eggCracked) { eggCracked = true; Sfx.Play(Sfx.Kind.EggCrack, Vector3.zero); Feel.Tap(1); }
            }
            if (Event.current.type == EventType.MouseDown) { eggAt -= .25f; Feel.Tap(0); Sfx.Play(Sfx.Kind.Pop, Vector3.zero, .7f, 2.1f); Event.current.Use(); } // dokundukça hızlanır
            return;
        }
        if (prize == null)
        {
            prize = Goals.Open(eggGold, m.picks[0]);
            if (prize == null) { eggOn = false; return; }
            // açılış: zil + parıltı; nadir ödülde ek patlama
            Sfx.Play(Sfx.Kind.EggOpen, Vector3.zero);
            if (prize.Rarity >= 2) Sfx.Play(Sfx.Kind.Boom, Vector3.zero, .5f, 1.4f);
            eggCracked = false;
            Feel.Tap(2); Feel.Notify(0);
        }
        float e = t - Crack, u = Mathf.Clamp01(e / .5f);
        // patlama: beyaz parlama
        if (e < .25f) Box(new Rect(-Ui.X / Ui.S - 4, -Ui.Y / Ui.S - 4, Screen.width / Ui.S + 8, Screen.height / Ui.S + 8), new Color(1, 1, 1, (1f - e / .25f) * .8f));
        // ödül renginde dönen ışınlar
        for (int i = 0; i < 14; i++)
        {
            Spin(i * 25.7f + t * 35f, c);
            Card(new Rect(c.x - 10, c.y - 60 - 300 * u, 20, 260 * u), new Color(prize.Color.r, prize.Color.g, prize.Color.b, .22f));
            GUI.matrix = keep;
        }
        Glow(new Rect(c.x - 320, c.y - 320, 640, 640), new Color(prize.Color.r, prize.Color.g, prize.Color.b, .35f));
        // kabuklar dönerek uçar, düşer
        float fall = e * e * 500f;
        Spin(-e * 260f, new Vector2(c.x - 130 - e * 420f, c.y - 80 - e * 520f + fall));
        Icon(new Rect(c.x - 130 - e * 420f - 130, c.y - 150 - e * 520f + fall, 260, 260), Emoji.EggTop(eggGold));
        GUI.matrix = keep;
        Spin(e * 220f, new Vector2(c.x + 130 + e * 380f, c.y + 60 - e * 380f + fall));
        Icon(new Rect(c.x + e * 380f, c.y - 150 - e * 380f + fall, 260, 260), Emoji.EggBottom(eggGold));
        GUI.matrix = keep;
        // saçılan yıldız ve paralar
        if (Event.current.type == EventType.Repaint)
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.4f, sp = 260f + (i * 53 % 240), px = c.x + Mathf.Cos(a) * sp * e, py = c.y + Mathf.Sin(a) * sp * e + e * e * 420f, sz = 22f + (i * 7 % 18);
                float al = Mathf.Clamp01(1.6f - e);
                var oc = GUI.color; GUI.color = new Color(1, 1, 1, al);
                Spin(e * 300f + i * 40f, new Vector2(px, py));
                GUI.DrawTexture(new Rect(px - sz * .5f, py - sz * .5f, sz, sz), i % 3 == 0 ? Emoji.Coin : Emoji.Star, ScaleMode.ScaleToFit, true);
                GUI.matrix = keep; GUI.color = oc;
            }
        // ödül kartı: zıplayarak gelir
        float pop = u < 1f ? Mathf.Sin(u * Mathf.PI * .5f) * (1f + .25f * Mathf.Sin(u * Mathf.PI)) : 1f + Mathf.Sin(t * 3f) * .015f;
        Zoom(Vector2.one * pop, c);
        var card2 = new Rect(c.x - 290, c.y - 100, 580, 200);
        Card(new Rect(card2.x, card2.y + 8, card2.width, card2.height), new Color(0, 0, 0, .45f));
        Card(new Rect(card2.x - 4, card2.y - 4, card2.width + 8, card2.height + 8), prize.Color);
        Card(card2, new Color(.07f, .07f, .3f, .98f));
        string rar = prize.Rarity == 3 ? "EFSANE!" : prize.Rarity == 2 ? "ENDER!" : prize.Rarity == 1 ? "GÜZEL!" : "";
        if (rar != "") { Pill(new Rect(c.x - 110, card2.y - 26, 220, 46), rar, prize.Color, Color.white, St(big, 24, TextAnchor.MiddleCenter)); }
        Outline(new Rect(card2.x, card2.y + 40, card2.width, 70), prize.Title, St(big, 44, TextAnchor.MiddleCenter), prize.Color);
        Outline(new Rect(card2.x, card2.y + 122, card2.width, 40), prize.Sub, St(big, 20, TextAnchor.MiddleCenter), Color.white);
        GUI.matrix = keep;
        if (e > .7f && Pill(new Rect(c.x - 130, 560, 260, 64), "TAMAM", Good, Color.white, St(big, 28, TextAnchor.MiddleCenter))) eggOn = false;
    }

    // ---- Maçta emoji ----
    bool emojiOpen;
    void EmojiHud(float w)
    {
        MenuStyles();
        var cam = Camera.main;
        foreach (var f in m.Fighters)
        {
            if (f == null || f.Emote < 0 || cam == null) continue;
            float t = Time.time - f.EmoteAt;
            if (t > 2.6f || t < 0f) continue;
            Vector3 p = cam.WorldToScreenPoint(f.transform.position + Vector3.up * 2.6f);
            if (p.z < 0) continue;
            Vector2 u = Ui.FromScreen(p);
            float pop = t < .18f ? Mathf.Lerp(.3f, 1.2f, t / .18f) : t < .3f ? Mathf.Lerp(1.2f, 1f, (t - .18f) / .12f) : 1f;
            float s = 74 * pop * (t > 2.3f ? (2.6f - t) / .3f : 1f), bob = Mathf.Sin(t * 6f) * 3f;
            Card(new Rect(u.x - s * .62f, u.y - s * 1.2f + bob, s * 1.24f, s * 1.12f), new Color(1, 1, 1, .92f));
            Icon(new Rect(u.x - s * .5f, u.y - s * 1.14f + bob, s, s), Emoji.Get(f.Emote));
        }
        if (m.State != MatchManager.Phase.Fight && m.State != MatchManager.Phase.RoundEnd && m.State != MatchManager.Phase.MatchEnd) { emojiOpen = false; return; }
        bool playing = false; foreach (var f in m.Fighters) if (f != null && (m.net.IsClient ? f.NetOwner == m.net.MyId : f.IsHuman)) playing = true;
        if (!playing) return;
        var btn = new Rect(16, 230, 64, 64);
        if (Pill(btn, "", emojiOpen ? Accent : new Color(0, 0, 0, .45f), Color.white)) emojiOpen = !emojiOpen;
        Icon(new Rect(btn.x + 10, btn.y + 10, 44, 44), Emoji.Get(0));
        if (!emojiOpen) return;
        var panel = new Rect(btn.xMax + 8, btn.y - 40, 4 * 62 + 16, 2 * 62 + 16);
        Card(panel, new Color(.08f, .05f, .14f, .92f));
        for (int i = 0; i < Emoji.Count; i++)
        {
            var r = new Rect(panel.x + 8 + (i % 4) * 62, panel.y + 8 + (i / 4) * 62, 58, 58);
            if (Pill(r, "", new Color(1, 1, 1, .08f), Color.white)) { m.SendEmote(i); emojiOpen = false; }
            Icon(new Rect(r.x + 6, r.y + 6, 46, 46), Emoji.Get(i));
        }
    }

    // ---- HAREKETLER: seçili karakterin bütün hareketleri ----
    void MovesPanel(Rect a)
    {
        int pick = m.picks[m.previewSlot];
        var kit = CharacterKit.Get(pick); var st = FightStyle.For(pick); var sig = SigMove.For(kit);
        bool touch = TouchPad.Enabled;
        Outline(new Rect(a.x + 24, a.y + 10, a.width - 200, 34), kit.Name.ToUpper(Tr) + " · HAREKETLER", St(big, 22), Color.white);
        if (Pill(new Rect(a.xMax - 150, a.y + 12, 130, 36), "GERİ", new Color(1, 1, 1, .08f), Color.white, St(big, 15, TextAnchor.MiddleCenter))) showMoves = false;
        Card(new Rect(a.x + 20, a.y + 52, a.width - 40, 56), new Color(1f, .8f, .2f, .14f));
        Outline(new Rect(a.x + 32, a.y + 54, a.width - 64, 24), st.Name.ToUpper(Tr) + " (" + st.Country + ")", St(big, 17), Accent2);
        Outline(new Rect(a.x + 32, a.y + 78, a.width - 64, 26), st.Tarz, St(tiny, 14, TextAnchor.MiddleLeft, true, false), Color.white);
        string[,] rows =
        {
            { "Yumruk", touch ? "YUMRUK" : "A / S" },
            { st.SpinKick ? "Dönerek tekme" : "Tekme", touch ? "TEKME" : "D / F" },
            { "Ağır yumruk / tekme", touch ? "Düğmeyi basılı tut, bırak" : "Tuşu basılı tut, bırak" },
            { "Çelme", touch ? "EĞİL, hemen ardından TEKME" : "E" },
            { "Korun · Eğil · Kaç · Zıpla", touch ? "Geri çek · EĞİL · KAÇ · ZIPLA" : "Shift · Z · Boşluk · —" },
            { "Dönen yumruk", touch ? "YUMRUK'tan KAÇ'a kaydır" : "Q" },
            { "Dönen tekme (yerdekine de)", touch ? "TEKME'den ZIPLA'ya kaydır" : "W" },
            { "Yumruk-tekme kombosu: " + st.Punch, touch ? "YUMRUK'tan TEKME'ye kaydır" : "Geri, ileri + A" },
            { "Tekme-yumruk kombosu: " + st.Kick, touch ? "TEKME'den YUMRUK'a kaydır" : "Geri, ileri + D" },
            { "Tuzak: " + Gear.TrapFor(pick).Name, touch ? "EĞİL'den YUMRUK'a kaydır" : "B" },
            { "Tutma: yakala, yere yatır", touch ? "Rakibin dibindeyken YUMRUK" : "Dibindeyken A" },
            { "Özel tutuş: " + sig.Name, touch ? "Küçük ÖZEL düğmesi" : "X" },
            { "Atış: " + Gear.ShotFor(pick).Name, touch ? "Küçük ATIŞ düğmesi" : "V" },
            { "Süper: " + kit.SuperName, touch ? "Halka dolunca SÜPER" : "Bar dolunca R" },
        };
        float y = a.y + 116, rh = Mathf.Clamp((a.height - 206f) / rows.GetLength(0), 22f, 28f); // satır çoğalınca sığsın
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            Card(new Rect(a.x + 20, y, a.width - 40, rh - 4), i % 2 == 0 ? new Color(1, 1, 1, .06f) : new Color(0, 0, 0, .12f));
            Outline(new Rect(a.x + 32, y, a.width * .55f, rh - 4), rows[i, 0], St(big, 15), i >= 7 ? new Color(1f, .7f, 1f) : Color.white);
            Outline(new Rect(a.x + a.width * .55f, y, a.width * .45f - 32, rh - 4), rows[i, 1], St(tiny, 14, TextAnchor.MiddleRight), Accent2);
            y += rh;
        }
        Outline(new Rect(a.x + 24, y + 2, a.width - 48, 22), "Karakter: " + kit.Perk + "  ·  Mağaza > GELİŞTİR'den her hareketi yükselt", St(tiny, 13, TextAnchor.MiddleLeft, false, false), Muted);
        if (Pill(new Rect(a.x + 24, a.yMax - 60, a.width - 48, 48), "ANTRENMANDA DENE", new Color(.75f, .3f, 1f), Color.white, St(big, 20, TextAnchor.MiddleCenter)))
        {
            if (!Progress.KitOpen(pick)) Note("Bu karakter kilitli"); else { showMoves = false; m.StartTraining(); }
        }
    }

    // ---- Antrenman rehberi ----
    void TrainingHud(float w)
    {
        MenuStyles();
        Fighter me = null; foreach (var f in m.Fighters) if (f != null && f.IsHuman) me = f;
        if (me == null) return;
        var steps = Training.For(me);
        bool done = Training.Index >= steps.Length;
        var r = new Rect(w * .5f - 330, 96, 660, 108);
        Card(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(.35f, .65f, 1f, .9f));
        Card(r, new Color(.06f, .16f, .45f, .95f));
        if (done)
        {
            Outline(new Rect(r.x, r.y + 8, r.width, 50), "ANTRENMAN BİTTİ!", St(big, 30, TextAnchor.MiddleCenter), Accent2);
            Outline(new Rect(r.x, r.y + 58, r.width, 30), "Artık kafese hazırsın. Serbestçe dene ya da çık.", St(tiny, 16, TextAnchor.MiddleCenter, false, false), Color.white);
        }
        else
        {
            var s = steps[Training.Index];
            bool ok = Training.DoneAt > 0f;
            Outline(new Rect(r.x + 20, r.y + 6, 120, 26), (Training.Index + 1) + " / " + steps.Length, St(big, 16), Muted);
            Outline(new Rect(r.x + 20, r.y + 28, r.width - 40, 40), s.Title, St(big, 26, TextAnchor.MiddleCenter), ok ? new Color(.5f, 1f, .5f) : Color.white);
            Outline(new Rect(r.x + 20, r.y + 68, r.width - 40, 30), ok ? "AFERİN!" : TouchPad.Enabled ? s.Touch : s.Keys, St(tiny, 18, TextAnchor.MiddleCenter, false, false), ok ? new Color(.5f, 1f, .5f) : Accent2);
            for (int i = 0; i < steps.Length; i++) Card(new Rect(r.x + r.width - 20 - (steps.Length - i) * 14, r.y + 14, 10, 10), i < Training.Index || i == Training.Index && ok ? Good : new Color(1, 1, 1, .2f));
            if (Pill(new Rect(r.xMax + 12, r.y + 8, 110, 42), "ATLA", new Color(1, 1, 1, .12f), Color.white, St(big, 15, TextAnchor.MiddleCenter))) { Analiz.Olay("antrenman:atla:adim" + (Training.Index + 1)); Training.Index++; Training.DoneAt = -9f; }
        }
        if (Pill(new Rect(r.xMax + 12, r.y + 58, 110, 42), "ÇIK", new Color(.8f, .2f, .25f), Color.white, St(big, 15, TextAnchor.MiddleCenter))) m.ToMenu();
    }
}
