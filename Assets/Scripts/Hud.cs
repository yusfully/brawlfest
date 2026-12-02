using UnityEngine;

public partial class Hud : MonoBehaviour
{
    public static string Title => L.Turkish ? "DAYAK FESTİVALİ" : "BRAWL FEST";
    static Texture2D glove;
    public static Texture2D Glove { get { if (glove == null) glove = Resources.Load<Texture2D>("eldiven"); return glove; } }
    MatchManager m;
    public GUIStyle big, mid, small, button, card;

    public void Setup(MatchManager match) { m = match; }

    // ---- Oyun yazı tipi: cihazdaki kalın, dar aile (indirme gerekmez); yoksa varsayılan kalın ----
    public static Font Heavy, Demi; static bool fontsTried;
    static Font OsFont(string[] installed, params string[] want)
    {
        foreach (var n in want) foreach (var i in installed) if (string.Equals(i, n, System.StringComparison.OrdinalIgnoreCase)) return Font.CreateDynamicFontFromOSFont(i, 32);
        foreach (var n in want) foreach (var i in installed) if (i.Replace(" ", "").IndexOf(n.Replace(" ", ""), System.StringComparison.OrdinalIgnoreCase) >= 0) return Font.CreateDynamicFontFromOSFont(i, 32);
        return null;
    }
    static void LoadFonts()
    {
        if (fontsTried) return; fontsTried = true;
        // Cihazın kendi yazı tipleri IMGUI'de harf çizmiyor; oyuna gömülü yazı dosyası varsa onu kullan.
        Heavy = Resources.Load<Font>("OyunYazi"); // Titan One (OFL) + eklenen İ harfi
        Demi = Resources.Load<Font>("OyunYaziOrta"); // yoksa küçük yazılar varsayılan yazı tipinde kalır
        // Titan One'da Çince/Japonca/Rusça harf yok: o dillerde kendi yazı tipleri (OFL)
        L.T("");
        if (L.Cur == L.Lang.ZH) Heavy = Demi = Resources.Load<Font>("YaziCin");
        else if (L.Cur == L.Lang.JA || L.Cur == L.Lang.RU) Heavy = Demi = Resources.Load<Font>("YaziJapon");
    }

    /// Oyun yazı tipi geniş olduğu için boyutlar biraz küçülür.
    public static int Fs(int size) => Heavy != null ? Mathf.RoundToInt(size * .86f) : size;

    void Styles()
    {
        if (big != null) return;
        LoadFonts();
        big = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = Heavy != null ? FontStyle.Normal : FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        if (Heavy != null) big.font = Heavy;
        mid = new GUIStyle(big) { fontSize = Fs(28) };
        card = new GUIStyle(big) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
        small = new GUIStyle(big) { fontSize = Fs(16), clipping = TextClipping.Overflow };
        button = new GUIStyle(GUI.skin.button) { fontSize = Fs(26), fontStyle = Heavy != null ? FontStyle.Normal : FontStyle.Bold, border = new RectOffset(14, 14, 14, 14) };
        if (Heavy != null) button.font = Heavy;
        var face = Rounded();
        button.normal.background = button.hover.background = button.active.background = button.focused.background = face;
        button.normal.textColor = button.hover.textColor = button.active.textColor = button.focused.textColor = Color.white;
    }

    void OnGUI()
    {
        if (m.hideHud) return;
        Styles();
        // 720p'ye göre ölçekle
        Ui.Refresh();
        float s = Ui.S, w = Ui.W;
        GUI.matrix = Matrix4x4.TRS(new Vector3(Ui.X, Ui.Y, 0), Quaternion.identity, new Vector3(s, s, 1f));

        if (m.State == MatchManager.Phase.Menu) { if (m.online.Open) OnlineScreen(w); else Hub(w); ToastHud(w); return; }

        if (m.State == MatchManager.Phase.Intro) { IntroHud(w); return; }
        MenuStyles();
        if (m.State != MatchManager.Phase.MatchEnd) Bars(s);
        if (m.State != MatchManager.Phase.MatchEnd) Scores(w);
        Legends(w);
        Combos(w);
        SpeedLines();
        CutIn(w);
        HitCount(w);
        SuperHud(w);
        Touch(w);
        if (m.net.InRoom && !m.ScOn)
        {
            string on = m.net.Players.Count > 1 ? "ONLINE: " + m.net.Players.Count + " oyuncu" : "Biri gelirse botun yerine girer";
            if (!m.net.Quick && m.net.Mode == NetGame.Role.Host && m.net.Code != "") on += "    Kod: " + m.net.Code;
            Outline(new Rect(w / 2 - 200, 84, 400, 22), on, small, new Color(.6f, 1f, .7f));
        }
        ToastHud(w);
        EmojiHud(w);
        if (m.Training) { TrainingHud(w); return; }
        if (m.State != MatchManager.Phase.MatchEnd) TimerBadge(w);

        if (!string.IsNullOrEmpty(m.Banner) && !m.ScOn) FunBanner(w, m.Banner, m.State == MatchManager.Phase.MatchEnd ? 66f : 270f, m.State == MatchManager.Phase.MatchEnd ? .56f : 1f);

        if (m.State == MatchManager.Phase.MatchEnd)
        {
            RewardNews(w);
            if (Time.unscaledTime - Rating.LastAt < 30f && m.net.InRoom)
            {
                int d = Rating.LastDelta;
                var kr = new Rect(w / 2 - 210, 384, 420, 40);
                Card(new Rect(kr.x, kr.y + 4, kr.width, kr.height), new Color(0, 0, 0, .4f));
                Card(kr, new Color(.06f, .06f, .26f, .95f));
                Outline(kr, "KUPA " + (d >= 0 ? "+" : "") + d + "   →   " + Rating.Mine + "  ·  " + Rating.League(Rating.Mine) + " LİG", St2(20), d >= 0 ? new Color(.5f, 1f, .5f) : new Color(1f, .45f, .4f));
            }
            if (m.net.IsClient) Outline(new Rect(0, 620, w, 40), m.net.Quick ? "Yeni maç birazdan…" : "Kurucu bekleniyor…", St2(22), Color.white);
            else
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f);
                var rb = new Rect(w / 2 - 260, 528, 300, 76);
                Glow(new Rect(rb.x - 30, rb.y - 24, rb.width + 60, rb.height + 48), new Color(1f, .8f, .2f, .22f + .2f * pulse));
                if (Pill(rb, "RÖVANŞ!", Accent, Color.white, St2(38))) m.StartMatch(false);
                if (Pill(new Rect(w / 2 + 56, 528, 204, 76), m.net.InRoom && !m.net.Quick ? "ODA" : "MENÜ", new Color(.15f, .4f, 1f), Color.white, St2(28))) m.ExitMatch();
                if (m.net.Quick) Outline(new Rect(0, 690, w, 28), "Yeni maç " + Mathf.CeilToInt(Mathf.Max(0f, m.PhaseTimer)), St2(18), Color.white);
            }
        }
    }

    // ---- Modern menü yardımcıları ----
    GUIStyle round, roundMid, roundSmall, ghost, pillText, label, tiny;
    void MenuStyles()
    {
        if (round != null) return;
        round = new GUIStyle { normal = { background = RoundTex(64, 20) }, border = new RectOffset(20, 20, 20, 20) };
        roundMid = new GUIStyle { normal = { background = RoundTex(40, 13) }, border = new RectOffset(13, 13, 13, 13) };
        roundSmall = new GUIStyle { normal = { background = RoundTex(16, 5) }, border = new RectOffset(5, 5, 5, 5) };
        ghost = new GUIStyle(); // görünmez tıklama alanı
        pillText = new GUIStyle(big) { fontSize = Fs(20), clipping = TextClipping.Overflow };
        label = new GUIStyle(big) { fontSize = Fs(13), alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
        tiny = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
        if (Demi != null) tiny.font = Demi;
    }
    static Texture2D RoundTex(int size, float rad)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(rad - x - .5f, x + .5f - (size - rad))), dy = Mathf.Max(0, Mathf.Max(rad - y - .5f, y + .5f - (size - rad)));
                // dikey degrade: üst açık, alt koyu; en üstte ince ışık çizgisi (y=0 alt)
                float v = y / (float)(size - 1), shade = Mathf.Lerp(.8f, 1.06f, v) + (v > .9f ? .08f : 0f);
                t.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + .5f)));
            }
        t.Apply();
        return t;
    }
    static Color Lin(Color c) => new Color(Mathf.Pow(c.r, 1.6f), Mathf.Pow(c.g, 1.6f), Mathf.Pow(c.b, 1.6f), c.a);
    /// Yuvarlak köşeli dolu kutu.
    void Card(Rect r, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        var old = GUI.color; GUI.color = Lin(c);
        float mn = Mathf.Min(r.width, r.height);
        (mn < 26f ? roundSmall : mn < 64f ? roundMid : round).Draw(r, false, false, false, false);
        GUI.color = old;
    }
    bool Hover(Rect r) => !TouchPad.Enabled && r.Contains(Event.current.mousePosition);
    /// Hap düğme: dolgu + yazı, üstüne gelince parlar.
    bool Pill(Rect r, string t, Color fill, Color text, GUIStyle st = null)
    {
        bool down = GUI.enabled && r.Contains(Event.current.mousePosition) && (Input.GetMouseButton(0) || Input.touchCount > 0);
        Color f = Hover(r) ? Color.Lerp(fill, Color.white, .12f) : fill;
        if (fill.a > .5f)
        {
            // altta koyu kenar, üstte yüz, yüzde parlama: oyun butonu
            float lip = Mathf.Clamp(r.height * .1f, 3f, 6f), press = down ? lip * .7f : 0f;
            Color dark = new Color(f.r * .55f, f.g * .55f, f.b * .6f, f.a);
            Card(new Rect(r.x, r.y + 2, r.width, r.height), new Color(0, 0, 0, .3f));
            Card(r, dark);
            var face = new Rect(r.x, r.y + press, r.width, r.height - lip);
            Card(face, f);
            Card(new Rect(face.x + 4, face.y + 3, face.width - 8, face.height * .42f), new Color(1, 1, 1, .2f));
            Outline(face, t, st ?? pillText, text);
        }
        else
        {
            Card(r, f);
            Outline(r, t, st ?? pillText, text);
        }
        bool hit = L.Button(r, GUIContent.none, ghost);
        if (hit) Sfx.Play(Sfx.Kind.Tap, Vector3.zero);
        return hit;
    }
    static readonly Color Accent = new Color(1f, .68f, .08f), Accent2 = new Color(1f, .86f, .25f), Panel = new Color(.1f, .12f, .42f, .97f), Chip = new Color(.03f, .04f, .2f, .6f), Muted = new Color(.72f, .8f, 1f);
    /// Etiketli segment seçici.
    int Seg(float x, float y, float width, string name, string[] options, int sel)
    {
        Outline(new Rect(x, y, 130, 44), name.ToUpper(), label, Muted);
        float sx = x + 120, sw = width - 120;
        Card(new Rect(sx, y, sw, 44), Chip);
        float bw = (sw - 8) / options.Length;
        for (int i = 0; i < options.Length; i++)
        {
            var r = new Rect(sx + 4 + i * bw, y + 4, bw - (i < options.Length - 1 ? 4 : 0), 36);
            if (Pill(r, options[i], i == sel ? Accent : new Color(0, 0, 0, 0), i == sel ? Color.white : Muted, i == sel ? pillText : tinyBold)) sel = i;
        }
        return sel;
    }
    GUIStyle tinyBold => tb ?? (tb = new GUIStyle(big) { fontSize = Fs(17), clipping = TextClipping.Overflow }); GUIStyle tb;

    void Menu(float w)
    {
        MenuStyles();
        bool team = m.mode == GameMode.TakimDovusu;
        float pw = 560, x = w - pw - 20, y0 = 16;
        Card(new Rect(x, y0, pw, 720 - 32), Panel);
        Card(new Rect(x + 24, y0 + 14, 60, 5), Accent);
        if (Glove != null) GUI.DrawTexture(new Rect(x + 20, y0 + 16, 76, 76), Glove);
        Outline(new Rect(x + 100, y0 + 22, pw - 124, 64), Title, new GUIStyle(big) { fontSize = 44, alignment = TextAnchor.MiddleLeft }, Accent2);
        Outline(new Rect(x + 26, y0 + 80, pw - 48, 22), "Önce vur, sonra özür dile   ·   v" + Application.version, new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft }, Muted);

        float rx = x + 24, rw = pw - 48, y = 128;
        m.mode = (GameMode)Seg(rx, y, rw, "Mod", new[] { "Takım Dövüşü", "Herkes Tek" }, (int)m.mode); y += 54;

        Outline(new Rect(rx, y, 130, 44), "KİŞİ", label, Muted);
        Card(new Rect(rx + 120, y, rw - 120, 44), Chip);
        if (Pill(new Rect(rx + 124, y + 4, 52, 36), "-", new Color(1, 1, 1, .1f), Color.white)) m.people = Mathf.Max(2, m.people - 1);
        if (Pill(new Rect(rx + rw - 56, y + 4, 52, 36), "+", new Color(1, 1, 1, .1f), Color.white)) m.people = Mathf.Min(8, m.people + 1);
        string split = team ? m.people + " kişi  ·  " + (m.people + 1) / 2 + " v " + m.people / 2 : m.people + " boksör";
        Outline(new Rect(rx + 180, y, rw - 300, 44), split, pillText, Accent2); y += 54;

        m.humans = TouchPad.Enabled ? Seg(rx, y, rw, "Oyna", new[] { "İzle", "Sen oyna" }, Mathf.Min(m.humans, 1)) : Seg(rx, y, rw, "Klavye", new[] { "İzle", "1 kişi", "2 kişi" }, m.humans); y += 54;
        m.difficulty = Seg(rx, y, rw, "Botlar", new[] { "Kolay", "Orta", "Zor" }, m.difficulty); y += 54;
        if (m.humans == 2 && team) m.humansSameTeam = Seg(rx, y, rw, "İkiniz", new[] { "Aynı takım", "Rakip" }, m.humansSameTeam ? 0 : 1) == 0;
        y += 54;
        bool second = m.humans == 2;
        if (!second) m.previewSlot = 0;
        if (second) { m.previewSlot = Seg(rx, y, rw, "Seçen", new[] { "Oyuncu 1", "Oyuncu 2" }, m.previewSlot); y += 54; }

        y = Mathf.Max(y + 8, 470);
        bool locked = !Progress.KitOpen(m.picks[0]) || m.humans == 2 && !Progress.KitOpen(m.picks[1]);
        var go = new Rect(rx, y, rw - 150, 66);
        float pulse = locked ? 0f : .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f);
        if (!locked) Card(new Rect(go.x - 4, go.y - 4, go.width + 8, go.height + 8), new Color(1f, .45f, .1f, .18f + .14f * pulse));
        if (Pill(go, locked ? "KİLİTLİ" : "KAFESE GİR!", locked ? new Color(.3f, .3f, .36f) : Accent, Color.white, new GUIStyle(pillText) { fontSize = 28 }) && !locked) m.StartMatch();
        if (Pill(new Rect(rx + rw - 140, y, 140, 66), "ONLINE", new Color(.16f, .42f, 1f), Color.white, new GUIStyle(pillText) { fontSize = 22 })) { m.online.Open = true; m.previewSlot = 0; if (!Progress.KitOpen(m.picks[0])) m.picks[0] = 0; }
        y += 82;

        // Kısa rehber
        Card(new Rect(rx, y, rw, 720 - 32 - y + y0 - 8), Chip);
        var hs = new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft };
        float hy = y + 8; Color pink = new Color(1f, .62f, 1f), ye = new Color(1f, .88f, .45f);
        void L(string t, Color c) { Outline(new Rect(rx + 16, hy, rw - 32, 20), t, hs, c); hy += 21; }
        if (TouchPad.Enabled) L("Sol başparmak: yürü    Sağ başparmak: vur", Color.white);
        else if (m.humans == 2) { L("1. OYUNCU: " + KeyLayout.Left.DirName + " yön   ·   2. OYUNCU: " + KeyLayout.Right.DirName + " yön", Color.white); }
        else L("Yön: " + KeyLayout.Solo.DirName + "   Yumruk " + KeyLayout.Solo.Limbs[0] + " " + KeyLayout.Solo.Limbs[1] + "   Tekme " + KeyLayout.Solo.Limbs[2] + " " + KeyLayout.Solo.Limbs[3] + "   Süper " + KeyLayout.Solo.SuperName, Color.white);
        if (TouchPad.Enabled)
        {
            L("EĞİL → YUMRUK kaydır: TUZAK   ·   YUMRUK → KAÇ kaydır: DÖNEN YUMRUK", pink);
            L("TEKME → ZIPLA kaydır: DÖNEN TEKME   ·   Rakibin dibinde YUMRUK: TUTMA", pink);
            L("Çok vuran yorulur: soluklan   ·   Geri çek: korun", pink);
            L("Küçük düğmeler: ÖZEL TUTUŞ ve ATIŞ   ·   Süper gelirken geri çek: %70 az", ye);
            return;
        }
        L("Geri çek ya da KORUN: korun   ·   Geri → ileri + Yumruk: ÖZEL VURUŞ", pink);
        L("Geri → ileri + Tekme: dönen   ·   Eğil → Yumruk: aparkat", pink);
        L("Kaç → Yumruk: dönen yumruk   ·   Kaç → Tekme: uçan tekme", ye);
        L("Süper zor dolar: dolmadan basınca ÖZEL hareket   ·   Süper gelince KORUN: %70 az", ye);
        if (!TouchPad.Enabled && hy < 690) L("Nefesin biterse vuruşun zayıflar   ·   M: ses", Muted);
    }

    /// Bağlantı haberleri: "X oyuna girdi!"
    void ToastHud(float w)
    {
        float t = Time.unscaledTime - m.net.ToastAt;
        if (t > 3.5f || m.net.Toast == "") return;
        float a = Mathf.Clamp01(t * 5f) * Mathf.Clamp01((3.5f - t) * 2f), x = m.State == MatchManager.Phase.Menu ? (w - 590) * .5f : w * .5f;
        Box(new Rect(x - 260, 128, 520, 42), new Color(.05f, .02f, .1f, .8f * a));
        Outline(new Rect(x - 260, 128, 520, 42), m.net.Toast, mid.fontSize > 0 ? Fit(m.net.Toast, 500) : mid, new Color(1f, .9f, .4f, a));
    }

    GUIStyle fit;
    GUIStyle Fit(string t, float width)
    {
        if (fit == null) fit = new GUIStyle(mid) { clipping = TextClipping.Overflow };
        fit.fontSize = 26;
        while (fit.fontSize > 14 && fit.CalcSize(L.G(t)).x > width) fit.fontSize--;
        return fit;
    }

    /// Menüde ve online'da karakter seçimi.
    void CharCard(float w)
    {
        MenuStyles();
        int pick = m.picks[m.previewSlot];
        var kit = CharacterKit.Get(pick);
        bool open = Progress.KitOpen(pick);
        float right = m.online.Open ? 600f : 600f, cw = Mathf.Min(520f, w - right - 60f), cx = (w - right) * .5f - cw * .5f;
        // Üstte isim
        var nameSt = new GUIStyle(big) { fontSize = 36, clipping = TextClipping.Overflow };
        Card(new Rect(cx, 20, cw, 64), Panel);
        Outline(new Rect(cx, 20, cw, 44), kit.Name.ToUpper(new System.Globalization.CultureInfo("tr-TR")), nameSt, open ? Accent2 : new Color(.75f, .75f, .8f));
        Outline(new Rect(cx, 58, cw, 22), (pick + 1) + " / " + CharacterKit.Count, tiny, Muted);
        if (!open)
        {
            var ki = Shop.Find("kit" + pick);
            string t = "KİLİTLİ  ·  " + (ki != null ? "Hesap Sv " + ki.NeedLv + "'te altınla ya da hemen satın al" : "");
            Pill(new Rect(cx + cw * .5f - 170, 92, 340, 34), t, new Color(.55f, .08f, .14f, .92f), Color.white, tinyBold);
        }
        // Altta bilgi kartı
        float y = 596;
        ProgressBar(cx, y - 58, cw);
        Card(new Rect(cx, y, cw, 104), Panel);
        void Line(float ly, string tag, string val, Color c)
        {
            Pill(new Rect(cx + 64, ly, 86, 24), tag, new Color(c.r, c.g, c.b, .22f), c, new GUIStyle(tiny) { fontSize = 12, fontStyle = FontStyle.Bold });
            Outline(new Rect(cx + 160, ly, cw - 224, 24), val, new GUIStyle(tinyBold) { alignment = TextAnchor.MiddleLeft, fontSize = 17 }, Color.white);
        }
        Line(y + 10, "SÜPER", kit.SuperName, new Color(.4f, 1f, 1f));
        Line(y + 40, "ÖZEL", SigMove.For(kit).Name, new Color(1f, .6f, 1f));
        Line(y + 70, "AVANTAJ", kit.Perk, new Color(1f, .85f, .4f));
        int d = 0;
        if (Pill(new Rect(cx + 8, y + 24, 48, 56), "<", new Color(1, 1, 1, .1f), Color.white, new GUIStyle(big) { fontSize = 40 })) d = -1;
        if (Pill(new Rect(cx + cw - 56, y + 24, 48, 56), ">", new Color(1, 1, 1, .1f), Color.white, new GUIStyle(big) { fontSize = 40 })) d = 1;
        if (d != 0)
        {
            int n = CharacterKit.Count, at = m.picks[m.previewSlot];
            do at = (at + d + n) % n; while (m.net.InRoom && !Progress.KitOpen(at)); // online'da kilitliler atlanır
            m.picks[m.previewSlot] = at;
            if (m.net.InRoom) m.net.ChangeLook(m.picks[0]);
        }
    }

    /// Puan ve sıradaki ödül.
    void ProgressBar(float x, float y, float width)
    {
        MenuStyles();
        var next = Progress.Next; var prev = Progress.Prev;
        int pts = Progress.Points, from = prev != null ? prev.Need : 0;
        Card(new Rect(x, y, width, 48), Panel);
        string a = pts + " PUAN", b = "Vuruş +%" + Mathf.RoundToInt(Progress.Bonus(Progress.Kind.Vurus) * 100) + "  Can +%" + Mathf.RoundToInt(Progress.Bonus(Progress.Kind.Can) * 100);
        Outline(new Rect(x + 16, y + 4, 110, 22), a, new GUIStyle(tinyBold) { alignment = TextAnchor.MiddleLeft }, Accent2);
        Outline(new Rect(x + 126, y + 4, 160, 22), b, new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft, fontSize = 13 }, Muted);
        string n = next != null ? "Sıradaki: " + next.Name + " (" + next.Need + ")" : "Her şey açık!";
        Outline(new Rect(x + width - 16 - 230, y + 4, 230, 22), n, new GUIStyle(tiny) { alignment = TextAnchor.MiddleRight, fontSize = 13 }, Color.white);
        float q = next != null ? Mathf.Clamp01((pts - from) / (float)(next.Need - from)) : 1f;
        Card(new Rect(x + 14, y + 31, width - 28, 9), new Color(1, 1, 1, .1f));
        if (q > .02f) Card(new Rect(x + 14, y + 31, Mathf.Max(12f, (width - 28) * q), 9), Accent2);
    }

    /// Maç sonu: kazanılan puan ve açılan ödüller.
    void RewardNews(float w)
    {
        if (Time.unscaledTime - Progress.NewsAt > 600f || Progress.LastGain <= 0) return;
        // kazançlar: ortada hap kartlar (yıldız, altın, karakter seviyesi, açılan ödül)
        var items = new System.Collections.Generic.List<(Texture2D ic, string val, Color c)>
        {
            (Emoji.Star, "+" + Progress.LastGain, Color.white),
            (Emoji.Coin, "+" + Progress.LastGold, Gold),
        };
        if (Progress.KitUp >= 0) items.Add((Portraits.Get(Progress.KitUp), "SV " + Progress.KitUpLevel + "!", Good));
        foreach (var r in Progress.LastOpened) items.Add((r.Egg > 0 ? (r.Egg == 2 ? Emoji.GoldEgg : Emoji.Egg) : Emoji.Coin, r.Name, Accent2));
        float cw = 190, gap = 14, tw = items.Count * cw + (items.Count - 1) * gap, x = w * .5f - tw * .5f, y = 432;
        for (int i = 0; i < items.Count; i++)
        {
            float pop = Mathf.Clamp01((Time.unscaledTime - Progress.NewsAt - .4f - i * .15f) * 5f);
            if (pop <= 0f) continue;
            var r = new Rect(x + i * (cw + gap), y + (1f - pop) * 30f, cw, 70);
            Card(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0, 0, 0, .45f));
            Card(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(items[i].c.r, items[i].c.g, items[i].c.b, .9f));
            Card(r, new Color(.06f, .06f, .28f, .97f));
            if (items[i].ic != null) Icon(new Rect(r.x + 8, r.y + 8, 54, 54), items[i].ic);
            string v = items[i].val;
            Outline(new Rect(r.x + 66, r.y, r.width - 72, r.height), v, St2(v.Length > 10 ? 14 : 26, TextAnchor.MiddleLeft), items[i].c);
        }
    }

    GUIStyle St2(int size, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var st = new GUIStyle(big) { fontSize = Fs(size), alignment = a, clipping = TextClipping.Overflow };
        return st;
    }

    /// Ortada süre rozeti.
    void TimerBadge(float w)
    {
        int sec = Mathf.CeilToInt(Mathf.Max(0, m.TimeLeft));
        bool hurry = sec <= 10 && m.State == MatchManager.Phase.Fight;
        var r = new Rect(w * .5f - 46, 8, 92, 66);
        Card(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0, 0, 0, .45f));
        Card(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), hurry && Mathf.Repeat(Time.unscaledTime, .5f) < .25f ? new Color(1f, .3f, .25f) : new Color(.3f, .75f, 1f, .9f));
        Card(r, new Color(.05f, .05f, .24f, .97f));
        Outline(new Rect(r.x, r.y + 2, r.width, 46), sec.ToString(), St2(38), hurry ? new Color(1f, .45f, .35f) : Color.white);
        Outline(new Rect(r.x, r.y + 44, r.width, 18), "RAUNT " + m.Round, St2(11), Muted);
        string tw = TwistInfo.Title(m.Twist);
        if (!string.IsNullOrEmpty(tw)) Outline(new Rect(w * .5f - 200, 78, 400, 22), tw, St2(14), new Color(1f, .9f, .4f));
    }

    /// Üst köşe kartı: portre, ad, büyük can çubuğu (sayılı), raunt yıldızları, süper çubuğu.
    void SideCard(Rect r, bool left, int kit, string name, Color col, float hp, float lag, float max, int wins, float super, bool human)
    {
        Card(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0, 0, 0, .45f));
        Card(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), human ? new Color(1f, .85f, .3f) : new Color(col.r, col.g, col.b, .9f));
        Card(r, new Color(.05f, .05f, .24f, .96f));
        // portre kutusu
        var pr = new Rect(left ? r.x + 6 : r.xMax - 70, r.y + 6, 64, 64);
        Card(pr, col);
        var pt = kit >= 0 ? Portraits.Get(kit) : null;
        if (pt != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(pr.x - 6, pr.y - 10, pr.width + 12, pr.height + 12), pt, ScaleMode.ScaleToFit, true);
        float bx = left ? pr.xMax + 10 : r.x + 12, bw = r.width - 92;
        // ad ve raunt yıldızları
        Outline(new Rect(bx, r.y + 2, bw, 26), name, St2(18, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight), human ? Accent2 : Color.white);
        int need = m.tuning.winsNeeded;
        for (int i = 0; i < need; i++)
        {
            float sx = left ? bx + bw - (need - i) * 22 : bx + i * 22;
            var sr = new Rect(sx, r.y + 6, 20, 20);
            Card(sr, i < wins ? new Color(1f, .82f, .2f) : new Color(1, 1, 1, .12f));
            if (i < wins) Outline(sr, "★", St2(12), new Color(.45f, .25f, 0f));
        }
        // can çubuğu
        var hb = new Rect(bx, r.y + 30, bw, 24);
        Card(hb, new Color(0, 0, 0, .55f));
        float q = Mathf.Clamp01(hp / max), ql = Mathf.Clamp01(lag / max);
        float iw = hb.width - 6;
        if (ql > .01f) Card(new Rect(left ? hb.x + 3 : hb.xMax - 3 - iw * ql, hb.y + 3, Mathf.Max(8f, iw * ql), hb.height - 6), new Color(1f, .95f, .8f));
        Color hc = q > .5f ? Color.Lerp(new Color(1f, .85f, .2f), new Color(.35f, .95f, .3f), (q - .5f) * 2f) : Color.Lerp(new Color(1f, .25f, .2f), new Color(1f, .85f, .2f), q * 2f);
        if (q > .01f)
        {
            var fr = new Rect(left ? hb.x + 3 : hb.xMax - 3 - iw * q, hb.y + 3, Mathf.Max(8f, iw * q), hb.height - 6);
            Card(fr, hc); Card(new Rect(fr.x + 3, fr.y + 2, fr.width - 6, fr.height * .38f), new Color(1, 1, 1, .3f));
        }
        Outline(hb, Mathf.CeilToInt(hp) + " / " + Mathf.CeilToInt(max), St2(14), Color.white);
        // süper çubuğu
        if (super >= 0f)
        {
            var sb = new Rect(bx, r.y + 58, bw, 10);
            Card(sb, new Color(0, 0, 0, .55f));
            float sq = Mathf.Clamp01(super / 100f);
            bool full = sq >= 1f;
            if (sq > .02f) Card(new Rect(left ? sb.x + 2 : sb.xMax - 2 - (sb.width - 4) * sq, sb.y + 2, Mathf.Max(6f, (sb.width - 4) * sq), 6), full && Mathf.Repeat(Time.unscaledTime, .4f) < .2f ? Color.white : new Color(.25f, .9f, 1f));
            if (full) Outline(new Rect(left ? sb.xMax - 90 : sb.x, sb.y - 4, 90, 18), "SÜPER!", St2(11, left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft), new Color(.5f, 1f, 1f));
        }
    }

    void Scores(float w)
    {
        int n = m.Fighters.Count;
        if (m.TeamMode) { TeamScores(w); return; }
        if (n == 2)
        {
            for (int i = 0; i < 2; i++)
            {
                var f = m.Fighters[i]; if (f == null) continue;
                var r = new Rect(i == 0 ? 20 : w - 20 - 420, 8, 420, 76);
                SideCard(r, i == 0, f.KitIdx, f.DisplayName, f.SideColor, f.Hp, f.HpLag, f.MaxHp, m.Wins[f.Team], f.Super, f.IsHuman);
            }
            return;
        }
        // 3+ kişi: solda küçük kartlar
        for (int i = 0; i < n; i++)
        {
            var f = m.Fighters[i]; if (f == null) continue;
            var r = new Rect(16, 8 + i * 44, 250, 40);
            Card(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, .4f));
            Card(r, new Color(.05f, .05f, .24f, f.KnockedOut ? .6f : .94f));
            Card(new Rect(r.x + 3, r.y + 3, 34, 34), f.SideColor);
            var pt = Portraits.Get(f.KitIdx);
            if (pt != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(r.x, r.y - 2, 40, 40), pt, ScaleMode.ScaleToFit, true);
            Outline(new Rect(r.x + 44, r.y, 140, 22), f.DisplayName, St2(13, TextAnchor.MiddleLeft), f.KnockedOut ? Color.gray : f.IsHuman ? Accent2 : Color.white);
            Outline(new Rect(r.xMax - 70, r.y, 64, 22), new string('★', Mathf.Min(5, m.Wins[f.Team])), St2(12, TextAnchor.MiddleRight), new Color(1f, .82f, .2f));
            var hb = new Rect(r.x + 44, r.y + 23, r.width - 52, 11);
            Card(hb, new Color(0, 0, 0, .55f));
            float q = Mathf.Clamp01(f.Hp / f.MaxHp);
            if (q > .02f && !f.KnockedOut) Card(new Rect(hb.x + 2, hb.y + 2, Mathf.Max(6f, (hb.width - 4) * q), 7), q > .5f ? new Color(.4f, .95f, .35f) : q > .25f ? new Color(1f, .8f, .2f) : new Color(1f, .3f, .25f));
        }
    }

    void TeamScores(float w)
    {
        for (int t = 0; t < 2; t++)
        {
            float hp = 0, lag = 0, max = 0.01f; Fighter lead = null;
            foreach (var f in m.Fighters) if (f.Team == t) { hp += f.Hp; lag += f.KnockedOut ? 0f : f.HpLag; max += f.MaxHp; if (lead == null || f.IsHuman) lead = f; }
            bool left = t == 0;
            var r = new Rect(left ? 20 : w - 20 - 420, 8, 420, 76);
            bool human = lead != null && lead.IsHuman;
            SideCard(r, left, lead != null ? lead.KitIdx : -1, MatchManager.TeamNames[t], MatchManager.TeamColors[t], hp, lag, max, m.Wins[t], human ? lead.Super : -1f, human);
            int k = 0;
            foreach (var f in m.Fighters)
            {
                if (f.Team != t) continue;
                var cr = new Rect(left ? r.x + 6 + k * 34 : r.xMax - 36 - k * 34, r.yMax + 6, 30, 30);
                Card(cr, f.KnockedOut ? new Color(.2f, .2f, .25f, .8f) : MatchManager.TeamColors[t]);
                var pt = Portraits.Get(f.KitIdx);
                if (pt != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(cr.x - 3, cr.y - 5, 36, 36), pt, ScaleMode.ScaleToFit, true, 0, f.KnockedOut ? new Color(.4f, .4f, .45f, 1f) : Color.white, 0, 0);
                if (f.IsHuman) Card(new Rect(cr.x + 9, cr.yMax + 1, 12, 5), Accent2);
                k++;
            }
        }
    }

    /// Vuruş sayacı: oyuncunun süren kombosu.
    void HitCount(float w)
    {
        foreach (var f in m.Fighters)
        {
            if (f == null || f.ComboCount < 3 || !(f.IsHuman || m.humans == 0 && m.Fighters.Count <= 2)) continue;
            bool left = !m.TeamMode || f.Team == 0;
            float x = left ? 24 : w - 324, y = Ui.H * .34f;
            Outline(new Rect(x, y, 300, 70), f.ComboCount.ToString(), big, new Color(1f, .85f, .2f));
            Outline(new Rect(x, y + 58, 300, 30), f.ComboCount >= 8 ? "EFSANE!" : f.ComboCount >= 5 ? "MÜTHİŞ!" : "VURUŞ!", mid, Color.white);
        }
    }

    /// Yakın planda kenarlardan merkeze hız çizgileri.
    void SpeedLines()
    {
        if (!m.ScCloseUp || Event.current.type != EventType.Repaint) return;
        var old = GUI.matrix; var oc = GUI.color;
        float cx = Ui.W * .5f, cy = Ui.H * .5f, R = Mathf.Max(Ui.W, Ui.H) * .75f;
        int seed = Mathf.FloorToInt(Time.unscaledTime * 22f);
        for (int i = 0; i < 46; i++)
        {
            float h1 = Mathf.Repeat(Mathf.Sin((i + seed * 7) * 12.9898f) * 43758.5f, 1f), h2 = Mathf.Repeat(Mathf.Sin((i + seed * 3) * 78.233f) * 12543.1f, 1f);
            float ang = (i + h1) * 360f / 46f, inner = 300f + h2 * 170f;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(cx, cy, 0), Quaternion.Euler(0, 0, ang), Vector3.one);
            GUI.color = i % 3 == 0 ? new Color(m.ScFighter.SideColor.r, m.ScFighter.SideColor.g, m.ScFighter.SideColor.b, .85f) : new Color(1, 1, 1, .75f);
            GUI.DrawTexture(new Rect(inner, -2f - h1 * 5f, R, 4f + h1 * 10f), Texture2D.whiteTexture);
        }
        GUI.matrix = old; GUI.color = oc;
    }

    void SuperHud(float w)
    {
        // Süperin hedefiysen: korunma uyarısı
        if (m.ScOn && m.ScCloseUp && m.ScFighter != null)
            for (int i = 0; i < m.Fighters.Count; i++)
            {
                var f = m.Fighters[i];
                if (f == null || !f.IsHuman || (m.ScMask & 1 << i) == 0 || f == m.ScFighter || f.SameTeam(m.ScFighter)) continue;
                bool on = Mathf.Repeat(Time.unscaledTime, .2f) < .12f;
                Outline(new Rect(0, Ui.H * .18f, w, 80), f.SuperGuarded ? "KORUNDUN!" : TouchPad.Enabled ? "GERİ ÇEK!" : "KORUN!", big, f.SuperGuarded ? new Color(.5f, .8f, 1f) : on ? new Color(1f, .3f, .25f) : Color.white);
            }
        float fl = 1f - (Time.unscaledTime - m.FlashAt) / .3f;
        if (fl > 0f && fl <= 1f) Box(new Rect(-Ui.X / Ui.S - 4, -Ui.Y / Ui.S - 4, Screen.width / Ui.S + 8, Screen.height / Ui.S + 8), new Color(1, 1, 1, fl * .85f));
        float t = Time.unscaledTime - m.TotalAt;
        if (t < 0f || t > 1.7f) return;
        float k = 1f + Mathf.Max(0f, .25f - t) * 5f, y = Ui.H * .24f;
        var old = GUI.matrix;
        GUI.matrix = old * Matrix4x4.TRS(new Vector3(w / 2, y, 0), Quaternion.Euler(0, 0, -5f), new Vector3(k, k, 1f)) * Matrix4x4.Translate(new Vector3(-w / 2, -y, 0));
        Outline(new Rect(0, y - 50, w, 80), m.TotalDmg + " HASAR!", big, new Color(1f, .85f, .15f, Mathf.Clamp01((1.7f - t) * 3f)));
        if (m.TotalHit > 1) Outline(new Rect(0, y + 22, w, 36), m.TotalHit + " KİŞİ BİRDEN", mid, new Color(1, 1, 1, Mathf.Clamp01((1.7f - t) * 3f)));
        GUI.matrix = old;
    }

    /// Süper geçişi: ekranı kesen renkli bant.
    /// Film şeritleri, isim kartı, takım yazısı.
    void IntroHud(float w)
    {
        float bx = -Ui.X / Ui.S - 4, bw = Screen.width / Ui.S + 8, top = -Ui.Y / Ui.S, bottom = top + Screen.height / Ui.S;
        float bar = 62f * Mathf.Clamp01((Time.unscaledTime - m.IntroAt) * 3f);
        Box(new Rect(bx, top - 2, bw, bar + 2), Color.black);
        Box(new Rect(bx, bottom - bar, bw, bar + 2), Color.black);
        int c = m.IntroCard;
        float t = Time.unscaledTime - m.IntroCardAt;
        float inn = Mathf.Clamp01(t * 5f); inn = 1f - (1f - inn) * (1f - inn);
        if (c >= 0 && c < m.Fighters.Count && m.Fighters[c] != null)
        {
            var f = m.Fighters[c];
            int kit = System.Array.IndexOf(CharacterKit.All, f.Kit);
            Color col = f.SideColor;
            float x = Mathf.Lerp(-900f, 30f, inn), y = Ui.H - 222f;
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(0, y, 0), Quaternion.Euler(0, 0, -3f), Vector3.one) * Matrix4x4.Translate(new Vector3(0, -y, 0));
            Box(new Rect(x - 360, y - 6, 1000, 122), new Color(0, 0, 0, .75f));
            Box(new Rect(x - 360, y, 990, 74), new Color(col.r, col.g, col.b, .92f));
            Box(new Rect(x - 360, y + 78, 900, 34), new Color(.06f, .03f, .12f, .9f));
            string tag = f.IsHuman ? "SEN   " : "";
            if (f.IsHuman && m.humans == 2) tag = "OYUNCU " + f.Seats[0].HumanSlot + "   ";
            string name = f.Kit.Name.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            if (f.DisplayName != f.Kit.Name) tag = f.DisplayName.ToUpper(new System.Globalization.CultureInfo("tr-TR")) + (f.IsHuman ? " (SEN)   " : "   ");
            card.fontSize = 46; Outline(new Rect(x + 6, y + 4, 900, 66), name, card, Color.white);
            card.fontSize = 22; Outline(new Rect(x + 6, y + 78, 860, 34), tag + "\u201C" + Gestures.Lines[Mathf.Max(0, kit)] + "\u201D", card, new Color(1f, .92f, .45f));
            GUI.matrix = old;
        }
        else if (c == 20 || c == 21)
        {
            Color col = MatchManager.TeamColors[c - 20];
            float y = top + 84f, x = Mathf.Lerp(c == 20 ? -w : w, 0f, inn);
            Box(new Rect(bx + x, y - 5, bw, 104), new Color(0, 0, 0, .7f));
            Box(new Rect(bx + x, y, bw, 94), new Color(col.r, col.g, col.b, .9f));
            Outline(new Rect(x, y, w, 94), MatchManager.TeamNames[c - 20], big, Color.white);
        }
        else if (c == 30)
        {
            float k = 1f + (1f - inn) * 1.5f;
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(w / 2, 170, 0), Quaternion.identity, new Vector3(k, k, 1f)) * Matrix4x4.Translate(new Vector3(-w / 2, -170, 0));
            if (m.TeamMode)
            {
                Outline(new Rect(0, 120, w * .5f - 60, 100), "KIRMIZI", big, new Color(1f, .35f, .35f));
                Outline(new Rect(0, 120, w, 100), "VS", big, new Color(1f, .9f, .3f));
                Outline(new Rect(w * .5f + 60, 120, w * .5f - 60, 100), "MAVİ", big, new Color(.45f, .65f, 1f));
            }
            else Outline(new Rect(0, 120, w, 100), "HERKES TEK!", big, new Color(1f, .9f, .3f));
            GUI.matrix = old;
        }
        if (!m.net.IsClient && Time.unscaledTime - m.IntroAt > .6f)
            Outline(new Rect(w - 420, bottom - bar + 6, 400, 34), TouchPad.Enabled ? "Geçmek için dokun" : "Geçmek için bir tuşa bas", small, new Color(1, 1, 1, .75f));
    }

    void CutIn(float w)
    {
        float t = (Time.unscaledTime - m.CutAt) / .95f;
        if (t < 0f || t > 1f) return;
        float inn = Mathf.Clamp01(t * 6f), outt = Mathf.Clamp01((t - .8f) * 5f);
        float x = Mathf.Lerp(-w * 1.2f, 0f, 1f - (1f - inn) * (1f - inn)) + outt * w * 1.3f;
        float y = Ui.H * .60f;
        var old = GUI.matrix;
        GUI.matrix = old * Matrix4x4.TRS(new Vector3(w / 2, y + 50, 0), Quaternion.Euler(0, 0, -4f), Vector3.one) * Matrix4x4.Translate(new Vector3(-w / 2, -y - 50, 0));
        Color c = m.CutColor;
        Box(new Rect(x - 300, y - 8, w + 600, 116), new Color(0, 0, 0, .75f));
        Box(new Rect(x - 300, y, w + 600, 100), new Color(c.r, c.g, c.b, .88f));
        Box(new Rect(x - 300, y + 6, w + 600, 5), new Color(1, 1, 1, .8f));
        Box(new Rect(x - 300, y + 89, w + 600, 5), new Color(1, 1, 1, .8f));
        float slide = (t - .5f) * -60f;
        Outline(new Rect(x + slide, y + 8, w, 62), m.CutText + "!", big, Color.white);
        Outline(new Rect(x - slide, y + 64, w, 28), m.CutWho, mid, new Color(1f, .95f, .5f));
        GUI.matrix = old;
    }

    /// Oyuncunun son kombosu ekranda parlar.
    void Combos(float w)
    {
        foreach (var f in m.Fighters)
            foreach (var st in f.Seats)
            {
                if (!(st.Input is IComboInput ci)) continue;
                var cd = m.net.IsClient && st.HumanSlot > 0 ? m.net.MyCombo : ci.Combo;
                if (Time.unscaledTime - cd.LastAt > .9f) continue;
                float a = 1f - (Time.unscaledTime - cd.LastAt) / .9f;
                Outline(new Rect(st.HumanSlot == 2 ? w - 420 : 20, Ui.H - 190 - (1f - a) * 24f, 400, 40), cd.Last + "!", mid, new Color(1f, .85f, .2f, Mathf.Clamp01(a * 2f)));
            }
    }

    void MenuKeys(float x, float y, string title, KeyLayout k)
    {
        Box(new Rect(x, y, 284, 84), new Color(0, 0, 0, .35f));
        Outline(new Rect(x, y + 2, 284, 20), title, small, new Color(1f, .9f, .4f));
        Outline(new Rect(x, y + 22, 284, 20), "Yön: " + k.DirName, small, Color.white);
        Outline(new Rect(x, y + 42, 284, 20), "Yumruk " + k.Limbs[0] + " " + k.Limbs[1] + "    Tekme " + k.Limbs[2] + " " + k.Limbs[3], small, Color.white);
        Outline(new Rect(x, y + 62, 284, 20), "Korun " + k.GuardName + "  Eğil " + k.DuckName + "  Kaç " + k.DodgeName + "  Süper " + k.SuperName, small, Color.white);
    }

    /// Maçta tuş rehberi: 1. oyuncu sol altta, 2. oyuncu sağ altta.
    void Legends(float w)
    {
        foreach (var f in m.Fighters)
        {
            if (f == null) continue;
            foreach (var st in f.Seats)
            {
                if (!(st.Input is KeyboardSeat ks)) continue;
                var k = ks.Keys;
                bool extra = k.SpinPunch != KeyCode.None;
                float h = extra ? 138 : 116, bw = 280;
                float x = st.HumanSlot == 1 ? 14 : w - bw - 14, y = Ui.H - 14 - h;
                Box(new Rect(x, y, bw, h), new Color(.04f, .02f, .08f, .62f));
                Box(new Rect(x, y, bw, 3), st.Color);
                Outline(new Rect(x, y + 6, bw, 20), (m.humans < 2 ? "SEN" : st.HumanSlot + ". OYUNCU") + "   yön: " + k.DirName, small, new Color(1f, .9f, .4f));
                Outline(new Rect(x, y + 28, bw, 20), k.Limbs[0] + " sol yumruk    " + k.Limbs[1] + " sağ yumruk", small, Color.white);
                Outline(new Rect(x, y + 48, bw, 20), k.Limbs[2] + " sol tekme    " + k.Limbs[3] + " sağ tekme", small, Color.white);
                Outline(new Rect(x, y + 68, bw, 20), "Geri/" + k.GuardName + " korun  " + k.DuckName + " eğil   " + k.DodgeName + " kaç", small, Color.white);
                if (extra) Outline(new Rect(x, y + 90, bw, 20), k.Trip + " çelme  " + k.Sig + " özel  " + k.Dive + " dalış  " + k.SpinPunch + " dönen y.  " + k.SpinKick + " dönen t.", new GUIStyle(small) { fontSize = 11 }, new Color(1f, .8f, .4f));
                Outline(new Rect(x, y + (extra ? 112 : 90), bw, 20), k.SuperName + " süper: " + f.Kit.SuperName, small, f.Super >= 100f ? new Color(.4f, 1f, 1f) : Color.gray);
            }
        }
    }

    Texture2D disc, btnTex; GUIStyle bridgeSt, slideSt, cdSt, capSt;
    readonly System.Collections.Generic.List<Rect> slideRects = new System.Collections.Generic.List<Rect>();
    /// Dairenin dikdörtgene ne kadar girdiği (0: değmiyor).
    static float Pen(Rect r, Vector2 c, float R) { float dx = Mathf.Max(r.xMin - c.x, 0f, c.x - r.xMax), dy = Mathf.Max(r.yMin - c.y, 0f, c.y - r.yMax); return Mathf.Max(0f, R - Mathf.Sqrt(dx * dx + dy * dy)); }
    float hudSigAt = -99f, hudShotAt = -99f; bool hudSigWas = true; // ağda (istemci) bekleme süresi yerelden sayılır

    /// Küçük simgeli düğme (ÖZEL TUTUŞ / ATIŞ): simge, bekleme bitene dek saat yönünde açılan koyu örtü ve kalan saniye.
    void IconButton(MatchManager m, Fighter me, TouchPad.Button b, Vector2 c, float r)
    {
        if (Event.current.type != EventType.Repaint || me == null) return;
        bool sigBtn = b.Kind == TouchPad.Kind.Ozel, client = m.net != null && m.net.IsClient;
        var shot = Gear.ShotFor(me.Kit);
        Texture2D icon = sigBtn ? (me.RidesSig ? Emoji.Horseshoe : Emoji.Burst) : shot.Kind == Gear.ShotKind.Bomba ? Emoji.Bomb : Emoji.Ball;
        float now = Time.unscaledTime, dur, frac;
        if (sigBtn)
        {
            dur = Fighter.SigCdTime;
            bool rd = me.SigReady;
            if (hudSigWas && !rd) hudSigAt = now; hudSigWas = rd;
            frac = !client ? me.SigCdFrac : rd ? 0f : Mathf.Clamp01(1f - (now - hudSigAt) / dur);
        }
        else
        {
            dur = 5f;
            if (b.Down && now - hudShotAt > dur) hudShotAt = now;
            frac = !client ? me.ThrowCdFrac : Mathf.Clamp01(1f - (now - hudShotAt) / dur);
        }
        var old = GUI.color;
        float s = r * 1.3f;
        GUI.color = icon == Emoji.Ball ? Color.Lerp(shot.Color, Color.white, .25f) : Color.white;
        GUI.DrawTexture(new Rect(c.x - s * .5f, c.y - s * .5f, s, s), icon);
        if (frac > 0f)
        {
            GUI.color = new Color(1f, 1f, 1f, .7f);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), Emoji.Pie(frac)); // saat gibi açılır
            GUI.color = old;
            if (cdSt == null) cdSt = new GUIStyle(pad) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Outline(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), Mathf.CeilToInt(frac * dur).ToString(), cdSt, Color.white);
        }
        GUI.color = old;
        if (capSt == null) capSt = new GUIStyle(pad) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        Outline(new Rect(c.x - 50f, c.y + r + 1f, 100f, 16f), sigBtn ? "ÖZEL" : "ATIŞ", capSt, frac > 0f ? new Color(.8f, .8f, .85f, .8f) : new Color(1f, .9f, 1f, 1f));
    }
    GUIStyle pad;

    /// Oyun düğmesi dokusu (gri tonlu, renkle boyanır): üstü açık alta koyulaşan gövde, koyu kenar, üstte parlak yansıma.
    static Texture2D MakeButtonTex()
    {
        const int S = 128; var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - r) * 50f);
                float v = Mathf.Lerp(.68f, 1f, (dy + 1f) * .5f); // y yukarı: üst açık
                if (r > .86f) v *= Mathf.Lerp(1f, .45f, (r - .86f) / .14f); // koyu kenar
                float hx = dx / .62f, hy = (dy - .42f) / .32f; // üstteki parlak yansıma
                float gloss = Mathf.Clamp01(1f - (hx * hx + hy * hy)) * .5f;
                v = Mathf.Min(1.2f, v + gloss);
                t.SetPixel(x, y, new Color(Mathf.Min(1f, v), Mathf.Min(1f, v), Mathf.Min(1f, v), a));
            }
        t.Apply(true); return t;
    }

    /// Dokunmatik düğmeler ve çubuk.
    void Touch(float w)
    {
        if (!TouchPad.Enabled || m.pad == null || m.State == MatchManager.Phase.MatchEnd) return;
        if (disc == null)
        {
            const int S = 128;
            disc = new Texture2D(S, S, TextureFormat.RGBA32, true);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float r = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f;
                    float a = Mathf.Clamp01((1f - r) * 40f);
                    disc.SetPixel(x, y, r > .88f ? new Color(1, 1, 1, a) : new Color(.5f, .5f, .5f, a * .8f));
                }
            disc.Apply(true);
            pad = new GUIStyle(small) { fontSize = 17 };
        }
        Fighter me = null;
        foreach (var f in m.Fighters) if (f != null && f.IsHuman) me = f;
        bool both = m.pad.Held(TouchPad.Kind.KopruTut); // arasına basıldı: iki düğme birden
        foreach (var b in m.pad.Buttons)
        {
            if (!b.Show || b.Ghost) continue;
            Vector2 c = m.pad.Center(b);
            bool held = b.Held || both && (b.Kind == TouchPad.Kind.Yumruk || b.Kind == TouchPad.Kind.Tekme);
            float r = b.R * (held ? .92f : 1f);
            bool ready = b.Kind == TouchPad.Kind.Super && me != null && me.Super >= 100f;
            Color col = b.Kind == TouchPad.Kind.Yumruk ? new Color(1f, .35f, .3f) : b.Kind == TouchPad.Kind.Tekme ? new Color(1f, .62f, .2f) : b.Kind == TouchPad.Kind.Celme ? new Color(1f, .85f, .25f)
                      : b.Kind == TouchPad.Kind.Korun ? new Color(.4f, .65f, 1f) : b.Kind == TouchPad.Kind.Egil ? new Color(.65f, .55f, 1f) : b.Kind == TouchPad.Kind.Kac ? new Color(.45f, .95f, .6f) : b.Kind == TouchPad.Kind.Atis ? new Color(1f, .45f, .55f) : b.Kind == TouchPad.Kind.Tuzak ? new Color(.55f, .85f, .3f)
                      : b.Kind == TouchPad.Kind.Ozel ? new Color(.95f, .45f, 1f) : b.Kind == TouchPad.Kind.Zipla ? new Color(.4f, .9f, .55f) : b.Kind == TouchPad.Kind.KopruTut ? new Color(1f, .5f, .9f) : b.Kind == TouchPad.Kind.KopruCelme ? new Color(1f, .85f, .25f) : new Color(.35f, .95f, 1f);
            col.a = held ? 1f : b.Kind == TouchPad.Kind.Super && !ready ? .45f : .95f;
            // Düğme, o an basılırsa ne çıkaracağını yazar
            string label = b.Label;
            int cs = 0; if (me != null) foreach (var st in me.Seats) if (st.Input is IComboInput ci) cs = m.net.IsClient ? m.net.MyCombo.State : ci.Combo.State;
            if (cs == 1 && b.Kind == TouchPad.Kind.Yumruk) label = me.SigReady ? "ÖZEL" : "YUMRUK";
            else if (cs == 1 && b.Kind == TouchPad.Kind.Tekme) label = "DÖNEN";
            else if (cs == 1 && b.Kind == TouchPad.Kind.Celme) label = "TUT";
            else if (cs == 2 && b.Kind == TouchPad.Kind.Yumruk) label = "APARKAT";
            else if (cs == 3 && b.Kind == TouchPad.Kind.Yumruk) label = "DÖNEN";
            else if (cs == 3 && b.Kind == TouchPad.Kind.Tekme) label = "UÇAN";
            if (label != b.Label) col = new Color(1f, .6f, 1f, 1f);
            int danger = me != null ? m.DangerTo(me) : 0; // doğru savunma tuşu yanıp söner
            if (danger == 3 && b.Kind == TouchPad.Kind.Egil) { r *= 1.15f; col = Mathf.Repeat(Time.unscaledTime, .16f) < .08f ? Color.white : new Color(1f, .25f, .2f, 1f); }
            if (b.Kind == TouchPad.Kind.Tuzak && me != null) label = "TUZAK " + me.TrapsLeft;
            if (b.Kind == TouchPad.Kind.KopruTut && me != null && !me.ToEnemy(2.3f, out _, out _)) label = me.StyleReady(Move.Firlat) ? "ATIŞ" : "DAL";
            if (b.Bridge) { col.a = b.Held ? 1f : .8f; }
            if (me != null && me.Stamina < 18f && (int)b.Kind < 6 && b.Kind != TouchPad.Kind.Egil) col = Color.Lerp(col, Color.gray, .6f);
            if (me != null && b.Kind == TouchPad.Kind.Tuzak && !me.TrapReady) col.a = .4f; // küçük ÖZEL/ATIŞ düğmeleri beklemeyi saat gibi gösterir
            bool superBtn = b.Kind == TouchPad.Kind.Super && me != null, full = superBtn && ready && !me.SuperSpent;
            float tt = Time.unscaledTime;
            if (superBtn) col = full ? Color.Lerp(new Color(.35f, .95f, 1f), Color.white, .5f + .5f * Mathf.Sin(tt * 10f)) : new Color(.75f, .45f, 1f, b.Held ? 1f : .9f); // boşken mor ÖZEL, doluyken parlayan SÜPER
            if (full)
            {
                r *= 1.08f + .08f * Mathf.Sin(tt * 9f); // nabız gibi atar
                Glow(new Rect(c.x - r * 2.4f, c.y - r * 2.4f, r * 4.8f, r * 4.8f), new Color(.35f, .95f, 1f, .5f + .3f * Mathf.Sin(tt * 9f)));
                Glow(new Rect(c.x - r * 1.7f, c.y - r * 1.7f, r * 3.4f, r * 3.4f), new Color(1f, .95f, .5f, .35f + .25f * Mathf.Sin(tt * 13f + 1f)));
            }
            if (btnTex == null) btnTex = MakeButtonTex();
            var old = GUI.color;
            float lift = held ? 0f : r * .07f; // basılınca içe göçer
            GUI.color = new Color(0f, 0f, .05f, .4f * col.a);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r + r * .1f, r * 2, r * 2), disc); // gölge
            GUI.color = new Color(col.r * .45f, col.g * .45f, col.b * .5f, col.a);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r + lift * .3f, r * 2, r * 2), btnTex); // alt kalınlık
            GUI.color = new Color(Mathf.Min(1f, col.r * 1.05f), Mathf.Min(1f, col.g * 1.05f), Mathf.Min(1f, col.b * 1.05f), col.a);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r - lift, r * 2, r * 2 - lift * .2f), btnTex); // yüz
            c.y -= lift;
            if (superBtn && !me.SuperSpent && Event.current.type == EventType.Repaint)
            {
                // etrafında dolan halka: 40 boncuk, süper doldukça yukarıdan saat yönünde yanar
                const int N = 40;
                float fill = Mathf.Clamp01(me.Super / 100f), rr = r + 11f;
                for (int i = 0; i < N; i++)
                {
                    float k = (i + .5f) / N, ang = (k * 360f - 90f) * Mathf.Deg2Rad;
                    float spin = full ? tt * 2.4f : 0f; // dolunca halka döner
                    Vector2 p = c + new Vector2(Mathf.Cos(ang + spin), Mathf.Sin(ang + spin)) * rr;
                    bool lit = k <= fill;
                    float ds = lit ? (full ? 9f + 4f * Mathf.Sin(tt * 12f - i * .6f) : 8f) : 5f;
                    Color dc = !lit ? new Color(1f, 1f, 1f, .18f)
                             : full ? Color.HSVToRGB(Mathf.Repeat(tt * .6f + k, 1f), .55f, 1f)
                             : Color.Lerp(new Color(.4f, .7f, 1f), new Color(.35f, 1f, 1f), k);
                    if (lit && !full && k > fill - 1f / N) dc = Color.white; // dolan uç parlak
                    GUI.color = dc;
                    GUI.DrawTexture(new Rect(p.x - ds * .5f, p.y - ds * .5f, ds, ds), disc);
                }
            }
            GUI.color = old;
            if (me != null && (int)b.Kind < 2)
            {
                int l0 = (int)b.Kind * 2;
                float ch = Mathf.Max(me.Limbs[l0].Charge, me.Limbs[l0 + 1].Charge);
                if (ch > .05f) Box(new Rect(c.x - r * .7f, c.y + r * .5f, r * 1.4f * ch, 8), Color.yellow);
            }
            if (b.Kind == TouchPad.Kind.Ozel || b.Kind == TouchPad.Kind.Atis) IconButton(m, me, b, c, r);
            else if (b.Bridge) { if (bridgeSt == null) bridgeSt = new GUIStyle(pad) { fontSize = 11 }; Outline(new Rect(c.x - r * 1.5f, c.y - r, r * 3f, r * 2), label, bridgeSt, Color.white); }
            else Outline(new Rect(c.x - r, c.y - r, r * 2, r * 2), label, pad, Color.white);
        }
        // kaydırma ipuçları: komşu düğmeler arasında noktalı yol ve hareketin adı
        if (Event.current.type == EventType.Repaint) slideRects.Clear();
        if (Event.current.type == EventType.Repaint)
            foreach (var sl in TouchPad.Slides)
            {
                var fa = m.pad.Buttons[(int)sl.From]; var fb = m.pad.Buttons[(int)sl.To];
                if (!fa.Show || !fb.Show) continue;
                Vector2 ca = m.pad.Center(fa), cb = m.pad.Center(fb), dir = (cb - ca).normalized;
                Vector2 s0 = ca + dir * (fa.R + 5f), s1 = cb - dir * (fb.R + 5f);
                bool hot = fa.Held; // parmak kalkış düğmesindeyse yol parlasın
                // iki yönlü çift (VUR - TEKME): yol bir kez çizilir; basılı düğmeye göre adı, yoksa ortak "KOMBO"
                bool pair = false; foreach (var o in TouchPad.Slides) if (o.From == sl.To && o.To == sl.From) pair = true;
                bool first = sl.From < sl.To;
                if (pair && (fb.Held || !hot && !first)) continue;
                string label = sl.Short; // kısa, büyük, yolun yanında düz
                Color lc = new Color(1f, .9f, 1f, hot ? 1f : .85f);
                if (me != null && (sl.Bits & (Pad.ComboPunch | Pad.ComboKick)) != 0 && hot && !me.StyleReady((sl.Bits & Pad.ComboPunch) != 0 ? Move.KomboYumruk : Move.KomboTekme)) lc = new Color(.7f, .7f, .7f, .8f); // bekleme süresinde soluk
                if (me != null && hot && ((sl.Bits & Pad.Sig) != 0 && !me.SigReady || (sl.Bits & Pad.Shot) != 0 && !me.StyleReady(Move.Firlat))) lc = new Color(.7f, .7f, .7f, .8f);
                if (slideSt == null) slideSt = new GUIStyle(pad) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                // noktalı yol: düğmelerin arasındaki boşluk boyunca, gidilen düğmeye doğru büyüyen noktalar
                float len = (s1 - s0).magnitude;
                int n = Mathf.Clamp(Mathf.RoundToInt(len / 12f), 2, 5);
                var oc = GUI.color;
                for (int k = 0; k < n; k++)
                {
                    Vector2 q = Vector2.Lerp(s0, s1, (k + .5f) / n);
                    float ds = pair ? 6f : 4.5f + 3.5f * k / Mathf.Max(1, n - 1);
                    GUI.color = new Color(1f, 1f, 1f, hot ? .95f : .55f);
                    GUI.DrawTexture(new Rect(q.x - ds * .5f, q.y - ds * .5f, ds, ds), disc);
                }
                GUI.color = oc;
                // adı yolun yanında, noktaları örtmeden; düğmelere ve öbür adlara en az değen taraf seçilir
                string shown = L.T(label);
                float tw = Mathf.Round(slideSt.CalcSize(new GUIContent(shown)).x + 14f), th = 22f;
                Vector2 mid = Vector2.Lerp(s0, s1, .5f), nrm = new Vector2(-dir.y, dir.x);
                float off = tw * .5f * Mathf.Abs(dir.y) + th * .5f * Mathf.Abs(dir.x) + 4f;
                Rect lr = default; float best = float.MaxValue;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 pc = mid + nrm * (off * side);
                    var cand = new Rect(Mathf.Round(pc.x - tw * .5f), Mathf.Round(pc.y - th * .5f), tw, th);
                    float score = 0f;
                    foreach (var ob in m.pad.Buttons) if (ob.Show) score += Pen(cand, m.pad.Center(ob), ob.R + 2f);
                    foreach (var pr in slideRects) score += 50f * Mathf.Max(0f, Mathf.Min(cand.xMax, pr.xMax) - Mathf.Max(cand.xMin, pr.xMin)) * Mathf.Max(0f, Mathf.Min(cand.yMax, pr.yMax) - Mathf.Max(cand.yMin, pr.yMin));
                    if (cand.xMax > Ui.W - 4f || cand.yMax > Ui.H - 4f || cand.yMin < 4f) score += 10000f;
                    if (score < best) { best = score; lr = cand; }
                }
                slideRects.Add(lr);
                Card(lr, hot ? new Color(.55f, .15f, .7f, .92f) : new Color(.08f, .05f, .18f, .72f)); // okunsun diye koyu hap
                Outline(lr, label, slideSt, lc);
            }
        bool on = m.pad.StickOn;
        bool any = false; foreach (var b in m.pad.Buttons) any |= b.Show;
        if (any)
        {
            Vector2 bs = on ? m.pad.StickBase : new Vector2(165, Ui.H - 165), kn = on ? m.pad.StickPos : bs;
            var o2 = GUI.color;
            GUI.color = new Color(1, 1, 1, on ? .45f : .22f);
            GUI.DrawTexture(new Rect(bs.x - 105, bs.y - 105, 210, 210), disc);
            GUI.color = new Color(1, 1, 1, on ? .9f : .4f);
            GUI.DrawTexture(new Rect(kn.x - 46, kn.y - 46, 92, 92), disc);
            GUI.color = o2;
            bool bk = false; if (me != null) foreach (var st in me.Seats) if (st.Input is IComboInput cb) bk = (m.net.IsClient ? m.net.MyCombo : cb.Combo).Backing;
            Outline(new Rect(bs.x - 110, bs.y + 104, 220, 24), bk ? "KORUNUYORSUN" : "geri çek = korun", small, bk ? new Color(.5f, .8f, 1f) : new Color(1, 1, 1, .5f));
        }
        GUI.backgroundColor = new Color(.13f, .09f, .25f);
        if (L.Button(new Rect(w / 2 + 80, 14, 58, 48), "II", button)) m.ExitMatch();
        GUI.backgroundColor = Color.white;
    }

    /// İki takımın toplam canı ve üyeleri.
    static string SeatLabel(Seat st)
    {
        string s = st.Name + ": ";
        for (int i = 0; i < st.Limbs.Count; i++)
        {
            if (i > 0) s += ", ";
            s += LimbPlan.Names[st.Limbs[i]];
        }
        return s;
    }

    int Row(float x, float y, string label, string[] options, int selected)
    {
        Outline(new Rect(x, y, 130, 50), label, small, Color.white);
        float bw = 370f / options.Length;
        for (int i = 0; i < options.Length; i++)
        {
            var old = GUI.backgroundColor;
            GUI.backgroundColor = i == selected ? new Color(1f, .3f, .02f) : new Color(.13f, .09f, .25f);
            if (L.Button(new Rect(x + 130 + i * bw, y, bw - 6, 50), options[i], button)) selected = i;
            GUI.backgroundColor = old;
        }
        return selected;
    }

    void Bars(float s)
    {
        var cam = Camera.main;
        if (cam == null || m.ScCloseUp) return;
        foreach (var f in m.Fighters)
        {
            if (f == null || f.KnockedOut) continue;
            Vector3 p = cam.WorldToScreenPoint(f.transform.position + Vector3.up * 1.75f);
            if (p.z < 0) continue;
            Vector2 u = Ui.FromScreen(p);
            float x = u.x, y = u.y;
            bool top = m.Fighters.Count == 2 && !m.TeamMode; // iki boksörde can yukarıda zaten yazıyor
            if (!top) Box(new Rect(x - 36, y, 72, 9), new Color(0, 0, 0, .7f));
            if (!top) Box(new Rect(x - 35, y + 1, 70 * f.HpLag / f.MaxHp, 7), new Color(1f, .95f, .8f));
            if (!top) Box(new Rect(x - 35, y + 1, 70 * f.Hp / f.MaxHp, 7), f.SideColor);
            if (f.Guard < f.MaxGuard - .5f) Box(new Rect(x - 35, y + 10, 70 * Mathf.Clamp01(f.Guard / f.MaxGuard), 3), Color.white);
            if (!top) Box(new Rect(x - 35, y + 14, 70 * f.Super / 100f, 3), new Color(.2f, .95f, 1f));
            if (f.IsHuman || f.Stamina < 99f) Box(new Rect(x - 35, y + 18, 70 * f.Stamina / 100f, 3), f.Stamina < 20f ? new Color(1f, .3f, .2f) : new Color(1f, .85f, .25f));
            for (int k = 0; k < 4; k++)
                if (f.Limbs[k].Charge > .12f && f.Limbs[k].Owner != null) Box(new Rect(x - 35, y - 5 - k * 5, 70 * f.Limbs[k].Charge, 4), f.Limbs[k].Owner.Color);
            string n = top ? "" : f.DisplayName;
            foreach (var st in f.Seats) if (st.HumanSlot > 0) n = f.Super >= 100f && !f.SuperSpent ? "SÜPER HAZIR" + (st.Input is KeyboardSeat kk ? " [" + kk.Keys.SuperName + "]" : "") : (m.humans < 2 ? "▼ SEN" : "▼ " + st.HumanSlot + ". OYUNCU");
            Color nc = Color.white;
            if (f.IsGuarding) { n = "KORUNUYOR"; nc = new Color(.5f, .8f, 1f); }
            else if (f.Ducking) { n = "EĞİLDİ"; nc = new Color(.8f, .7f, 1f); }
            if (f.IsHuman && m.Fighting)
            {
                int dg = m.DangerTo(f);
                KeyboardSeat kb = null; foreach (var st in f.Seats) kb = kb ?? st.Input as KeyboardSeat;
                if (dg > 0 && !f.IsGuarding && !f.Ducking) { n = TouchPad.Enabled && kb == null ? "GERİ ÇEK!" : dg == 3 ? "EĞİL!" + (kb != null ? " [" + kb.Keys.DuckName + "]" : "") : "KORUN!" + (kb != null ? " [" + kb.Keys.GuardName + "]" : ""); nc = new Color(1f, .35f, .3f); }
            }
            if (!m.ScOn) Outline(new Rect(x - 120, y - 26, 240, 22), n, small, nc);
        }
    }

    static Texture2D Rounded()
    {
        const int S = 48; const float R = 13f;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(R - x, x - (S - 1 - R))), dy = Mathf.Max(0, Mathf.Max(R - y, y - (S - 1 - R)));
                float d = R - Mathf.Sqrt(dx * dx + dy * dy);
                Color c = d < 3.5f ? new Color(.08f, .05f, .12f) : Color.Lerp(new Color(.72f, .72f, .72f), Color.white, y / (float)S);
                c.a = Mathf.Clamp01(d);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    public static void Box(Rect r, Color c)
    {
        var old = GUI.color; GUI.color = new Color(Mathf.Pow(c.r, 1.6f), Mathf.Pow(c.g, 1.6f), Mathf.Pow(c.b, 1.6f), c.a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    // ---- Eğlenceli büyük yazı: kalın kontur, 3B gölge, zıplayarak gelir, arkasında eğik şerit ----
    string bannerLast = ""; float bannerAt;
    void FunBanner(float w, string text, float cy = 270f, float scale = 1f)
    {
        if (text != bannerLast) { bannerLast = text; bannerAt = Time.unscaledTime; }
        float t = Time.unscaledTime - bannerAt;
        string[] lines = text.Split('\n');
        bool win = text.Contains("ŞAMPİYON") || text.Contains("ALDI"), fight = text.StartsWith("DÖVÜŞ"), draw = text.StartsWith("BERABERE");
        Color top = win ? new Color(1f, .86f, .2f) : fight ? new Color(1f, .3f, .2f) : draw ? new Color(.45f, .8f, 1f) : new Color(1f, .9f, .25f);
        Color deep = win ? new Color(.75f, .35f, .02f) : fight ? new Color(.55f, .05f, .08f) : draw ? new Color(.1f, .25f, .6f) : new Color(.85f, .35f, .05f);
        Color ribbon = win ? new Color(.55f, .15f, .7f, .9f) : fight ? new Color(.1f, .1f, .15f, .85f) : draw ? new Color(.1f, .15f, .35f, .85f) : new Color(.1f, .35f, .85f, .9f);
        // zıplayarak büyüme (elastik)
        float pop = t < .45f ? 1f + Mathf.Sin(t / .45f * Mathf.PI * 2.5f) * (1f - t / .45f) * .35f : 1f;
        if (t < .12f) pop = Mathf.Lerp(.2f, 1.3f, t / .12f);
        float tilt = -4f + Mathf.Sin(Time.unscaledTime * 3f) * 1.5f + (fight ? Mathf.Sin(Time.unscaledTime * 40f) * 2f * Mathf.Clamp01(1f - t) : 0f);
        var pivot = new Vector2(w * .5f, cy);
        var keep = GUI.matrix;
        Zoom(Vector2.one * pop * scale, pivot);
        Spin(tilt, pivot);
        // şerit
        float rTop = cy - 65f;
        if (win) Glow(new Rect(w * .5f - 620, rTop - 120, 1240, 400), new Color(1f, .8f, .25f, .35f));
        Card(new Rect(w * .5f - 520, rTop, 1040, lines.Length > 1 ? 150 : 120), ribbon);
        Card(new Rect(w * .5f - 520, rTop, 1040, 8), new Color(1, 1, 1, .25f));
        float y = lines.Length > 1 ? rTop - 9f : rTop + 5f;
        for (int i = 0; i < lines.Length; i++)
        {
            int size = i == 0 ? (lines[i].Length > 12 ? 70 : 88) : win ? 58 : 40;
            var st = new GUIStyle(big) { fontSize = size, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            var r = new Rect(0, y, w, size * 1.25f);
            bool hero = win && i == lines.Length - 1; // "ŞAMPİYON!" satırı altın ve büyük
            Stroke(r, lines[i], st, hero ? new Color(1f, .86f, .2f) : i == 0 ? (win ? Color.white : top) : Color.white, hero ? new Color(.75f, .35f, .02f) : i == 0 ? deep : new Color(.15f, .1f, .2f), i == 0 || hero ? 6 : 3);
            y += size * 1.12f;
        }
        GUI.matrix = keep;
        if (win && Event.current.type == EventType.Repaint) // konfeti
            for (int i = 0; i < 70; i++)
            {
                float a = i * 2.39f, fx = (Mathf.Sin(a * 3.1f) * .5f + .5f) * w + Mathf.Sin(t * 2f + i) * 18f, fy = ((t * (90f + (i % 5) * 30f) + i * 53f) % 760f) - 40f;
                var c = Color.HSVToRGB((i * .13f) % 1f, .7f, 1f);
                Spin(t * 200f + i * 40f, new Vector2(fx, fy));
                GUI.DrawTexture(new Rect(fx - 8, fy - 4, 16, 8 + (i % 3) * 3), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, c, 0, 2);
                GUI.matrix = keep;
            }
    }

    /// Arayüz ölçekliyken doğru çalışan döndürme / büyütme (pivot arayüz biriminde).
    static void Spin(float deg, Vector2 pivot) { GUI.matrix = GUI.matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, deg), Vector3.one) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one); }
    static void Zoom(Vector2 sc, Vector2 pivot) { GUI.matrix = GUI.matrix * Matrix4x4.TRS(pivot, Quaternion.identity, new Vector3(sc.x, sc.y, 1f)) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one); }

    /// Kalın kontur + aşağı doğru 3B gölge + üstte parlama.
    static void Stroke(Rect r, string t, GUIStyle st, Color face, Color depth, int ext)
    {
        var ink = new Color(.07f, .03f, .08f, 1f);
        for (int d = ext; d >= 1; d--) { st.normal.textColor = Color.Lerp(depth, ink, d / (float)ext * .5f); L.Label(new Rect(r.x, r.y + d * 1.4f, r.width, r.height), t, st); }
        st.normal.textColor = ink;
        float k = Mathf.Max(2f, st.fontSize / 22f);
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; L.Label(new Rect(r.x + Mathf.Cos(a) * k, r.y + Mathf.Sin(a) * k, r.width, r.height), t, st); }
        st.normal.textColor = face; L.Label(r, t, st);
        st.normal.textColor = new Color(1f, 1f, 1f, .35f); L.Label(new Rect(r.x, r.y - st.fontSize * .04f, r.width, r.height * .92f), t, st);
    }

    /// Konturlu yazı: büyük yazılarda dört yandan koyu kontur + alt gölge (oyun yazısı), küçüklerde tek gölge.
    public static void Outline(Rect r, string t, GUIStyle st, Color c)
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(t)) return;
        var ink = new Color(.06f, .03f, .14f, .9f * c.a);
        st.normal.textColor = ink;
        if (st.fontSize >= 17)
        {
            float k = st.fontSize >= 30 ? 2.4f : 1.5f;
            L.Label(new Rect(r.x - k, r.y - k, r.width, r.height), t, st); L.Label(new Rect(r.x + k, r.y - k, r.width, r.height), t, st);
            L.Label(new Rect(r.x - k, r.y + k, r.width, r.height), t, st); L.Label(new Rect(r.x + k, r.y + k, r.width, r.height), t, st);
            L.Label(new Rect(r.x, r.y + k * 2.2f, r.width, r.height), t, st);
        }
        else L.Label(new Rect(r.x + 1.2f, r.y + 1.5f, r.width, r.height), t, st);
        st.normal.textColor = c;
        L.Label(r, t, st);
    }
}


