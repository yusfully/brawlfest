#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// Geliştirme sürümünde "-boksTest <klasör>" ile botlara maç oynatır, görüntü ve istatistik kaydeder.
public class AutoTest : MonoBehaviour
{
    static string outDir;
    int errors;
    readonly Dictionary<string, int> popups = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var a = BoksArgs.All;
        int i = System.Array.IndexOf(a, "-boksTest");
        if (i < 0 || i + 1 >= a.Length) return;
        outDir = a[i + 1]; Application.runInBackground = true;
        Directory.CreateDirectory(outDir);
        new GameObject("AutoTest").AddComponent<AutoTest>();
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        AudioListener.volume = 0f;
        MatchManager.NoIntro = System.Array.IndexOf(BoksArgs.All, "-boksGirisAg") < 0;
        if (System.Array.IndexOf(BoksArgs.All, "-boksOrtak") >= 0) { yield return UnionTest(FindFirstObjectByType<MatchManager>()); Application.Quit(); yield break; }
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t != LogType.Error && t != LogType.Exception && t != LogType.Assert) return;
            errors++;
            if (errors < 10) Debug.Log("[TEST-HATA] " + m + "\n" + st);
        };
        var m = FindFirstObjectByType<MatchManager>();
        var argv = BoksArgs.All;
        int nh = System.Array.IndexOf(argv, "-boksAgKur"), nj = System.Array.IndexOf(argv, "-boksAgKatil");
        if (nh >= 0 || nj >= 0) { yield return NetTest(m, nh >= 0, argv[(nh >= 0 ? nh : nj) + 1]); yield break; }
        int sv = System.Array.IndexOf(argv, "-boksSunucu"); if (sv >= 0) NetGame.ServerOverride = argv[sv + 1];
        int ho = System.Array.IndexOf(argv, "-boksHemen");
        if (ho >= 0) { yield return QuickTest(m, argv[ho + 1], float.Parse(argv[ho + 2], System.Globalization.CultureInfo.InvariantCulture)); yield break; }
        if (System.Array.IndexOf(argv, "-boksPoz") >= 0) { yield return Poses(); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksTuzak") >= 0) { yield return GearTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksSuperHepsi") >= 0) { yield return AllSupersTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksSonEkran") >= 0) { yield return EndScreenTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksAnaliz") >= 0)
        {
            float w = Time.unscaledTime + 15f; while (!Analiz.Ready && Time.unscaledTime < w) yield return null;
            Analiz.Olay("test:olay", 3f); Analiz.Ilerleme("Start", "antrenman"); Analiz.Say("TUTMA"); Analiz.HareketGonder(); Analiz.Satis("altin", "altin500", 99);
            Analiz.Flush(); w = Time.unscaledTime + 15f; while (Analiz.Sent == 0 && Analiz.Failed == 0 && Time.unscaledTime < w) yield return null;
            Debug.Log("[ANALIZ] hazır=" + Analiz.Ready + " gönderilen=" + Analiz.Sent + " hata=" + Analiz.Failed + " " + Analiz.LastError);
            Application.Quit(); yield break;
        }
        if (System.Array.IndexOf(argv, "-boksCift") >= 0) { TouchPad.Force = true; yield return ChordTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksMesafe") >= 0) { yield return PunchDistance(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksDugme") >= 0) { TouchPad.Force = true; yield return SmallButtonShot(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksYer") >= 0) { yield return DownTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksYorgun") >= 0) { yield return TiredTest(m); Application.Quit(); yield break; }
        { int gi = System.Array.IndexOf(argv, "-donus"); if (gi >= 0) Fighter.GuardTurn = float.Parse(argv[gi + 1], System.Globalization.CultureInfo.InvariantCulture); }
        { int mk = System.Array.IndexOf(argv, "-makarna"); if (mk >= 0) Fighter.MakarnaReach = float.Parse(argv[mk + 1], System.Globalization.CultureInfo.InvariantCulture); }
        if (System.Array.IndexOf(argv, "-boksArka") >= 0) { yield return BackGuardTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksSuperDolum") >= 0) { yield return SuperFill(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksTur") >= 0) { yield return MenuTour(m); yield return EndScreenTest(m); L.Dump(); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksStilEtki") >= 0) { yield return StyleEffectTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksKilit") >= 0) { yield return LockTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksSuper") >= 0) { yield return Supers(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksOzel") >= 0) { yield return Sigs(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksSuperSay") >= 0) { yield return SuperCount(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksSavunma") >= 0) { yield return DefenseTest(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksOrtaklar") >= 0) { yield return UnionAll(m); Application.Quit(); yield break; }
        if (System.Array.IndexOf(argv, "-boksGiris") >= 0) { yield return IntroTest(m); yield break; }
        if (TouchPad.Force) { yield return TouchTest(m); yield break; }
        if (System.Array.IndexOf(BoksArgs.All, "-boksDuel") >= 0) { yield return Duels(m); yield break; }
        if (System.Array.IndexOf(BoksArgs.All, "-boksZor") >= 0) m.difficulty = hardRun = 2;
        if (System.Array.IndexOf(BoksArgs.All, "-boksVurus") >= 0) { yield return HitTest(m); yield break; }
        if (System.Array.IndexOf(BoksArgs.All, "-boksOlc") >= 0) { yield return Measure(m); yield break; }
        m.PopupShown += s => { popups.TryGetValue(s, out int n); popups[s] = n + 1; };
        for (int i = 0; i < 8; i += 3) { m.picks[0] = i; yield return new WaitForSecondsRealtime(.7f); Shot("menu_" + i); yield return new WaitForSecondsRealtime(.2f); }
        foreach (var k in KeyLayout.Left.All()) if (System.Array.IndexOf(KeyLayout.Right.All(), k) >= 0) Debug.LogError("Tuş çakışması " + k);
        foreach (var l in new[] { KeyLayout.Solo, KeyLayout.Left, KeyLayout.Right })
            if (new HashSet<KeyCode>(l.All()).Count != l.All().Length) Debug.LogError("Aynı tuş iki kez " + l.DirName);
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 0; m.StartMatch();
        while (!m.Fighting) yield return null;
        var spin = new SpinSeat(); m.Fighters[0].Seats[0].Input = spin;
        m.hideHud = true;
        GameCamera.Override = true;
        float end = Time.unscaledTime + 2.5f; int sh = 0;
        while (Time.unscaledTime < end)
        {
            Vector3 c = m.Fighters[0].transform.position;
            GameCamera.OverridePos = c + new Vector3(0, 2.6f, -6f);
            GameCamera.OverrideRot = Quaternion.LookRotation(c - GameCamera.OverridePos);
            if (m.Fighters[0].SpinningLimb >= 0 && sh < 4) { spin.Seen = true; Shot("donen_" + sh++); yield return new WaitForSecondsRealtime(.11f); }
            yield return null;
        }
        Debug.Log("[TEST] dönen yumruk çalıştı=" + spin.Seen);
        GameCamera.Override = false; m.hideHud = false;
        m.humans = 2; m.mode = GameMode.HerkesTek; m.ToMenu(); yield return new WaitForSecondsRealtime(.5f); Shot("iki_menu"); yield return new WaitForSecondsRealtime(.3f);
        m.people = 4; m.StartMatch(); yield return new WaitForSecondsRealtime(4.5f); Shot("iki_mac"); yield return new WaitForSecondsRealtime(.3f);
        m.mode = GameMode.TakimDovusu; m.people = 4; m.humansSameTeam = true; m.StartMatch(); yield return new WaitForSecondsRealtime(4.5f); Shot("iki_uzuv"); yield return new WaitForSecondsRealtime(.3f);
        m.ToMenu(); m.humans = 0;
        MatchManager.ForceLooks = new[] { 8, 9, 10, 11, 12, 13, 14, 15 };
        yield return LineUp(m);
        MatchManager.ForceLooks = null;
        yield return Keys(m);
        yield return Sigs(m);
        yield return UnionTest(m);
        yield return Supers(m);
        m.PopupShown += s => { if (heavyShots < 10 && Time.unscaledTime > nextHeavy && (s == "KONTRA!" || s.StartsWith("KOMBO") || s == "ŞLAAAP!" || s == "BAAAM!" || s == "ŞAAAK!")) { nextHeavy = Time.unscaledTime + 4f; StartCoroutine(Late("vurus" + heavyShots++)); } };
        m.tuning.winsNeeded = 1;
        m.tuning.roundSeconds = 120f;
        yield return new WaitForSecondsRealtime(1f);
        Shot("0_menu");
        yield return new WaitForSecondsRealtime(.5f);

        yield return Play(m, GameMode.TakimDovusu, 8, "4v4");
        m.tuning.winsNeeded = 1;
        yield return Play(m, GameMode.TakimDovusu, 4, "2v2");
        yield return Play(m, GameMode.TakimDovusu, 5, "3v2");
        yield return Play(m, GameMode.HerkesTek, 5, "tek5");
        Debug.Log("[TEST] BİTTİ hata=" + errors);
        Application.Quit(errors == 0 ? 0 : 3);
    }

    /// Giriş filmi: FFA iki yarı, takım, atlama. Her kart için iki kare.
    IEnumerator IntroTest(MatchManager m)
    {
        MatchManager.NoIntro = false;
        for (int run = 0; run < 3; run++)
        {
            MatchManager.ForceLooks = run == 0 ? new[] { 0, 1, 2, 3, 4, 5, 6, 7 } : run == 1 ? new[] { 8, 9, 10, 11, 12, 13, 14, 15 } : new[] { 0, 3, 12, 9, 13, 6, 15, 7 };
            m.mode = run < 2 ? GameMode.HerkesTek : GameMode.TakimDovusu; m.people = 8; m.humans = 1; m.picks[0] = MatchManager.ForceLooks[0];
            m.StartMatch();
            float t0 = Time.unscaledTime, next = 0f; int n = 0, last = -2; float worst = 0f; int frames = 0;
            while (m.State == MatchManager.Phase.Intro && Time.unscaledTime - t0 < 60f)
            {
                frames++; if (frames > 5) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                if (m.IntroCard != last) { last = m.IntroCard; next = Time.unscaledTime + .38f; }
                if (Time.unscaledTime > next) { Shot("giris" + run + "_" + (n++).ToString("00") + "_k" + last); next = Time.unscaledTime + .42f; }
                yield return null;
            }
            float took = Time.unscaledTime - t0;
            while (!m.Fighting) yield return null;
            int bad = 0; foreach (var f in m.Fighters) if (f.Staged || f.Gesture != 0 || f.Body.isKinematic || f.transform.position.y > 3f || f.KnockedOut || f.HasProp) bad++;
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log("[GIRIS] " + m.mode + " süre=" + took.ToString("0.0") + " kare=" + (frames / took).ToString("0") + " en yavaş=" + (worst * 1000).ToString("0") + "ms bozuk=" + bad + " eşya=" + FindObjectsByType<SigProp>(FindObjectsSortMode.None).Length + " hata=" + errors);
        }
        // Atlama ve yarıda menüye dönme
        m.StartMatch(); yield return new WaitForSecondsRealtime(3f); m.SkipIntro();
        yield return new WaitForSecondsRealtime(.3f); Shot("giris_atla");
        bool ok = m.State == MatchManager.Phase.Countdown; foreach (var f in m.Fighters) ok &= !f.Staged && f.transform.position.y < 2f;
        m.StartMatch(); yield return new WaitForSecondsRealtime(2f); m.ToMenu(); yield return new WaitForSecondsRealtime(.6f); Shot("giris_menu"); yield return new WaitForSecondsRealtime(.4f);
        m.StartMatch(); yield return new WaitForSecondsRealtime(1f); m.StartMatch(); yield return new WaitForSecondsRealtime(1f); ok &= m.State == MatchManager.Phase.Intro; m.SkipIntro();
        Debug.Log("[GIRIS] atlama=" + ok + " BİTTİ hata=" + errors);
        Application.Quit(errors == 0 ? 0 : 3);
    }

    IEnumerator Play(MatchManager m, GameMode mode, int people, string tag)
    {
        popups.Clear();
        m.mode = mode; m.people = people; m.humans = 0; m.difficulty = hardRun;
        m.StartMatch();
        float t0 = Time.unscaledTime, next = t0 + 1.5f;
        int shot = 0;
        while (m.State != MatchManager.Phase.MatchEnd && Time.unscaledTime - t0 < 150f)
        {
            if (Time.unscaledTime > next && shot < 7) { Shot(tag + "_" + shot++); next = Time.unscaledTime + (shot < 2 ? 4f : 7f); }
            foreach (var f in m.Fighters)
            {
                Vector3 p = f.transform.position;
                if (float.IsNaN(p.x) || p.y < -400f) Debug.LogError("Boksör kayboldu " + f.name + " " + p);
            }
            yield return null;
        }
        yield return new WaitForSecondsRealtime(.6f);
        Shot(tag + "_son");
        yield return new WaitForSecondsRealtime(.5f);
        var list = new List<string>();
        foreach (var kv in popups) list.Add(kv.Key + "x" + kv.Value);
        Debug.Log("[TEST] " + tag + " bitti=" + (m.State == MatchManager.Phase.MatchEnd) + " süre=" + (Time.unscaledTime - t0).ToString("0")
                  + " raunt=" + m.Round + " | " + string.Join(", ", list));
    }

    /// Sabit yön + tek tuşa basan sahte oyuncu: gecikme, isabet ve kontrol kaybını ölçer.
    class ProbeSeat : ISeatInput
    {
        public MatchManager M; public float PressAt, Next; public int Presses, Started; public float LatencySum; bool wasAttack, pending; float nextMash;
        public float Helpless, Total;
        public SeatIntent Read(Fighter b, Seat s)
        {
            var i = new SeatIntent();
            float now = Time.unscaledTime;
            Total += Time.unscaledDeltaTime;
            if (b.Dizzy || b.Down || b.Stunned) Helpless += Time.unscaledDeltaTime;
            var e = M.NearestEnemy(b, 99f);
            if (e != null) { Vector3 d = e.transform.position - b.transform.position; d.y = 0; i.Stick = d.magnitude > 1.4f ? d.normalized : Vector3.zero; }
            bool atk = b.Limbs[0].Attacking;
            if (atk && !wasAttack && pending) { Started++; LatencySum += now - PressAt; pending = false; }
            wasAttack = atk;
            if (now > Next) { Next = now + .8f; PressAt = now; pending = true; Presses++; }
            i.Held0 = now - PressAt < .08f; // insan dokunuşu ~80 ms
            if (now > nextMash) { nextMash = now + .15f; i.Mash = true; } // insan hızında
            return i;
        }
    }

    /// Sahte parmaklarla dokunmatik denemesi.
    IEnumerator TouchTest(MatchManager m)
    {
        yield return new WaitForSecondsRealtime(1f);
        Shot("dokun_menu"); yield return new WaitForSecondsRealtime(.4f);
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.difficulty = 0; m.StartMatch();
        var a = m.Fighters[0]; m.Fighters[1].Seats[0].Input = new ScriptSeat();
        while (!m.Fighting) yield return null;
        yield return new WaitForSecondsRealtime(1.2f);
        Vector3 p0 = a.transform.position;
        yield return Finger(1, new Vector2(200, Ui.H - 180), new Vector2(285, Ui.H - 180), .5f, false);
        float moved = a.transform.position.x - p0.x;
        var seen = new HashSet<Move>(); bool guard = false, dodge = false;
        System.Action look = () => { worstDt = Mathf.Max(worstDt, Time.unscaledDeltaTime); foreach (var l in a.Limbs) if (l.Attacking) seen.Add(l.Move); guard |= a.IsGuarding; dodge |= a.Dodging; if (a.InSig) sigSeenAt = Time.unscaledTime; if (a.InStyle) styleSeenAt = Time.unscaledTime; };
        Vector2 Y = m.pad.Center(m.pad.Buttons[0]), T = m.pad.Center(m.pad.Buttons[1]), C = m.pad.Center(m.pad.Buttons[2]), G = m.pad.Center(m.pad.Buttons[3]), E = m.pad.Center(m.pad.Buttons[4]), K = m.pad.Center(m.pad.Buttons[5]);
        string[] seqs = { "Y", "T", "YYYYYYY", "YYT", "TTTTT", "TTY", "KT", "C", "BY", "BT", "BC", "EY", "KY", "EC" };
        Move[] expect = { Move.Yumruk, Move.Tekme, Move.Yumruk, Move.DonenTekme, Move.Tekme, Move.KocaYumruk, Move.UcanTekme, Move.Celme, Move.KomboYumruk, Move.KomboTekme, Move.Ozel, Move.KocaYumruk, Move.DonenYumruk, Move.Firlat };
        bool sigSeen = false; var foe0 = m.Fighters[1];
        string report = ""; bool all = true, kb = false;
        for (int q = 0; q < seqs.Length; q++)
        {
            seen.Clear(); float q0t = Time.unscaledTime + .9f;
            a.ResetFor(new Vector3(-3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(.9f);
            foe0.ResetFor(new Vector3(-1.2f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            foreach (char ch in seqs[q])
            {
                if (ch == 'B') { yield return Swipe(new Vector2(200, Ui.H - 180), look); continue; }
                Vector2 c = ch == 'Y' ? Y : ch == 'T' ? T : ch == 'C' ? C : ch == 'G' ? G : ch == 'E' ? E : K;
                if (ch == 'K')
                {
                    float ke = Time.unscaledTime + .2f; bool sf = true, kf = true;
                    while (Time.unscaledTime < ke)
                    {
                        TouchPad.Fake.Clear();
                        TouchPad.Fake.Add(new TouchPad.Point { Id = 80, Pos = Ui.ToScreen(sf ? new Vector2(200, Ui.H - 180) : new Vector2(290, Ui.H - 180)), Began = sf });
                        if (ke - Time.unscaledTime < .1f) { TouchPad.Fake.Add(new TouchPad.Point { Id = 81, Pos = Ui.ToScreen(c), Began = kf }); kf = false; }
                        sf = false; look(); yield return null;
                    }
                    TouchPad.Fake.Clear();
                }
                else yield return FingerWatch(20 + q, c, c, .07f, look);
                float e = Time.unscaledTime + (ch == 'K' ? .06f : .13f); while (Time.unscaledTime < e) { look(); yield return null; }
            }
            float e3 = Time.unscaledTime + 1.5f; while (Time.unscaledTime < e3) { look(); yield return null; }
            bool sg = expect[q] == Move.Ozel || expect[q] == Move.Dalis; sigSeen = sigSeenAt > q0t;
            bool st = expect[q] == Move.KomboYumruk || expect[q] == Move.KomboTekme || expect[q] == Move.Firlat;
            bool ok = (sg ? sigSeen : st ? styleSeenAt > q0t : seen.Contains(expect[q])) && ((q != 2 && q != 4) || seen.Count == 1); all &= ok;
            float maxDt = worstDt; worstDt = 0f;
            report += seqs[q] + "=" + expect[q] + (ok ? " ✓" : " ✗(" + string.Join("/", seen) + ")") + "[" + (maxDt * 1000).ToString("0") + "ms]  ";
        }
        // Parmak kayması: sonraki tuşa, önceki bırakılmadan basılır; rakip menzilde, her vuruş değiyor
        string roll = ""; bool rollAll = true;
        var foe = m.Fighters[1];
        for (int q = 2; q < 6; q++) // düz diziler
        {
            seen.Clear();
            a.ResetFor(new Vector3(-1f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(.6f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(.9f);
            bool faint = false, fell = false; int blows = 0; var on = new bool[4]; System.Action was = look; look = () => { was(); for (int l = 0; l < 4; l++) { if (a.Limbs[l].Attacking && !on[l]) blows++; on[l] = a.Limbs[l].Attacking; } faint |= foe.Dizzy; fell |= foe.Down; };
            float hp0 = foe.Hp, t0 = Time.unscaledTime, step = .3f, hold = .34f; // 60 ms üst üste binme
            string sq = seqs[q]; var began = new bool[sq.Length];
            while (Time.unscaledTime - t0 < sq.Length * step + hold)
            {
                float tt = Time.unscaledTime - t0;
                TouchPad.Fake.Clear();
                for (int n = 0; n < sq.Length; n++)
                {
                    float from = n * step, to = from + hold;
                    if (n + 1 < sq.Length && sq[n + 1] == sq[n]) to = from + step - .04f; // aynı tuş: önce bırakılır
                    if (tt < from || tt > to) continue;
                    TouchPad.Fake.Add(new TouchPad.Point { Id = 60 + n, Pos = Ui.ToScreen(sq[n] == 'Y' ? Y : T), Began = !began[n] });
                    began[n] = true;
                }
                look(); yield return null;
            }
            TouchPad.Fake.Clear();
            float e4 = Time.unscaledTime + .9f; while (Time.unscaledTime < e4) { look(); yield return null; }
            bool ok = seen.Contains(expect[q]) && ((q != 2 && q != 4) || seen.Count == 1); rollAll &= ok;
            roll += sq + (ok ? " ✓" : " ✗(" + string.Join("/", seen) + ")") + " vuruş " + blows + " hasar " + (hp0 - foe.Hp).ToString("0") + " ara " + (foe.transform.position - a.transform.position).magnitude.ToString("0.0") + (faint ? " BAYILDI" : "") + (fell ? " DÜŞTÜ" : "") + "  "; look = was;
        }
        a.ResetFor(new Vector3(-3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
        yield return new WaitForSecondsRealtime(.9f);
        guard = false;
        foe.ResetFor(new Vector3(-1.4f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
        yield return FingerWatch(40, G, G, .4f, look); bool gbtn = guard; guard = false; yield return FingerWatch(44, new Vector2(200, Ui.H - 180), new Vector2(110, Ui.H - 180), .5f, look); guard &= gbtn; // tuş ve geri çekme
        bool duck = false; System.Action lk = look; look = () => { lk(); duck |= a.Ducking; }; yield return FingerWatch(43, E, E, .4f, look);
        bool onlyGuard = guard && !a.Dodging;
        dodge = false; bool gf = true; float ge = Time.unscaledTime + .35f;
        while (Time.unscaledTime < ge) // yön + kaç = sıyrılma
        {
            TouchPad.Fake.Clear();
            TouchPad.Fake.Add(new TouchPad.Point { Id = 41, Pos = Ui.ToScreen(gf ? new Vector2(200, Ui.H - 180) : new Vector2(285, Ui.H - 180)), Began = gf });
            if (ge - Time.unscaledTime < .2f) TouchPad.Fake.Add(new TouchPad.Point { Id = 42, Pos = Ui.ToScreen(K), Began = !kb });
            if (ge - Time.unscaledTime < .2f) kb = true;
            gf = false; look(); yield return null;
        }
        TouchPad.Fake.Clear();
        Debug.Log("[KAYMA] " + roll + "hepsi=" + rollAll + " gard=" + onlyGuard + " eğilme=" + duck);
        Debug.Log("[KOMBO] " + report + "gard=" + guard + " kaçma=" + dodge + " hepsi=" + (all && guard && dodge));
        yield return new WaitForSecondsRealtime(.6f);
        bool both = false;
        // İki başparmak aynı anda: yürürken yumruk
        float end = Time.unscaledTime + .6f; bool first = true; Vector3 q0 = a.transform.position; bool punched = false;
        while (Time.unscaledTime < end)
        {
            TouchPad.Fake.Clear();
            TouchPad.Fake.Add(new TouchPad.Point { Id = 6, Pos = Ui.ToScreen(first ? new Vector2(250, Ui.H - 180) : new Vector2(150, Ui.H - 180)), Began = first });
            TouchPad.Fake.Add(new TouchPad.Point { Id = 7, Pos = Ui.ToScreen(Y), Began = first });
            first = false; punched |= a.Limbs[0].Attacking || a.Limbs[1].Attacking;
            if (Time.unscaledTime > end - .3f) Shot("dokun_mac");
            yield return null;
        }
        TouchPad.Fake.Clear();
        both = punched && a.transform.position.x < q0.x - .3f;
        yield return new WaitForSecondsRealtime(.4f);
        Debug.Log("[DOKUN] ekran=" + Screen.width + "x" + Screen.height + " yürüme=" + moved.ToString("0.0") + "m ikiparmak=" + both + " hata=" + errors);
        Application.Quit();
    }

    IEnumerator Finger(int id, Vector2 from, Vector2 to, float secs, bool x) => FingerWatch(id, from, to, secs, () => { });

    /// Çubuğu geri çekip ileri iter.
    IEnumerator Swipe(Vector2 o, System.Action each)
    {
        float t = 0f; bool first = true;
        while (t < .36f)
        {
            Vector2 p = t < .03f ? o : t < .2f ? o + Vector2.left * 80f : o + Vector2.right * 80f;
            TouchPad.Fake.Clear(); TouchPad.Fake.Add(new TouchPad.Point { Id = 70, Pos = Ui.ToScreen(p), Began = first });
            first = false; t += Time.unscaledDeltaTime; each(); yield return null;
        }
        TouchPad.Fake.Clear();
    }

    IEnumerator FingerWatch(int id, Vector2 from, Vector2 to, float secs, System.Action each)
    {
        float t = 0f; bool first = true;
        while (t < secs)
        {
            TouchPad.Fake.Clear();
            TouchPad.Fake.Add(new TouchPad.Point { Id = id, Pos = Ui.ToScreen(Vector2.Lerp(from, to, Mathf.Clamp01(t / (secs * .5f)))), Began = first });
            first = false; t += Time.unscaledDeltaTime; each();
            yield return null;
        }
        TouchPad.Fake.Clear();
    }

    /// HEMEN OYNA: -boksHemen <ad> <saniye>. Durum değiştikçe yazar.
    IEnumerator QuickTest(MatchManager m, string who, float secs)
    {
        var net = m.net;
        m.mode = GameMode.TakimDovusu; m.people = 6; m.difficulty = 1;
        if (System.Array.IndexOf(BoksArgs.All, "-boksBitir") >= 0) { m.tuning.roundSeconds = 12f; m.tuning.winsNeeded = 1; }
        m.online.Open = true; net.Listen();
        yield return new WaitForSecondsRealtime(1.6f);
        if (who == "A")
        {
            Shot("online_giris"); yield return new WaitForSecondsRealtime(.4f);
            net.Host(); yield return new WaitForSecondsRealtime(2f); Shot("online_oda"); yield return new WaitForSecondsRealtime(.4f);
            Debug.Log("[HEMEN] A oda kod=" + net.Code + " wifi=" + net.LanUp); net.Leave(); yield return new WaitForSecondsRealtime(.5f);
            net.Listen(); yield return new WaitForSecondsRealtime(1.5f);
        }
        net.MyName = "Test " + who; m.picks[0] = who[0] % 16;
        bool wifi = System.Array.IndexOf(BoksArgs.All, "-boksWifi") >= 0;
        if (!wifi) net.StopListen();
        net.QuickPlay(); yield return null; Shot("hemen_ara_" + who);
        float t0 = Time.unscaledTime; string last = ""; float nx = 0f;
        while (Time.unscaledTime - t0 < secs)
        {
            Fighter me = null; foreach (var f in m.Fighters) if (f.IsHuman) me = f;
            string names = ""; foreach (var f in m.Fighters) names += f.DisplayName + (f.NetOwner >= 0 ? "#" + f.NetOwner : "") + ", ";
            string now = net.Mode + " kod=" + net.Code + " wifi=" + net.LanUp + " bağlı=" + net.Connected + " lan=" + net.Lan + " oyuncu=" + net.Players.Count + " kimlik=" + net.MyId + " faz=" + m.State + " ben=" + (me != null ? me.DisplayName + "/" + me.Kit.Name : "yok") + " | " + names + "| " + net.Toast + " | " + net.Status;
            if (now != last) { last = now; Debug.Log("[HEMEN] " + who + " " + (Time.unscaledTime - t0).ToString("0.0") + " " + now); }
            if (Time.unscaledTime > nx) { nx = Time.unscaledTime + 5f; Shot("hemen_" + who + "_" + (int)(Time.unscaledTime - t0)); }
            yield return null;
        }
        Debug.Log("[HEMEN] " + who + " bitti kare=" + net.SnapCount + " hata=" + errors);
        net.Leave(); yield return new WaitForSecondsRealtime(.4f);
        Application.Quit();
    }

    /// İki süreçli ağ testi. where: "wifi" ya da sunucu adresi. Kod, outDir/kod.txt üzerinden paylaşılır.
    IEnumerator NetTest(MatchManager m, bool host, string where)
    {
        Application.runInBackground = true;
        bool lan = where == "wifi";
        string codeFile = Path.Combine(outDir, "kod.txt"), tag = host ? "KUR" : "KATIL";
        var net = m.net;
        net.MyName = host ? "Kurucu" : "Misafir";
        float end;
        if (host)
        {
            net.Host(!lan, lan ? null : where);
            end = Time.unscaledTime + 10f; while (!net.Connected && Time.unscaledTime < end) yield return null;
            Debug.Log("[AG] KUR bağlandı=" + net.Connected + " kod=" + net.Code + " durum=" + net.Status);
            end = Time.unscaledTime + 4f; while (!lan && net.Code == "" && Time.unscaledTime < end) yield return null;
            File.WriteAllText(codeFile, lan ? "127.0.0.1" : net.Code);
            end = Time.unscaledTime + 25f; while (net.Players.Count < 2 && Time.unscaledTime < end) yield return null;
            Debug.Log("[AG] KUR oyuncu=" + net.Players.Count);
            yield return new WaitForSecondsRealtime(1f);
            m.online.Open = true; Shot("ag_oda"); yield return new WaitForSecondsRealtime(.5f);
            m.mode = GameMode.TakimDovusu; m.people = 4; m.difficulty = 0; m.tuning.soloHp = 400f;
            m.StartMatch();
            foreach (var f in m.Fighters) if (f.NetOwner < 0 || f.NetOwner == 0) f.Seats[0].Input = new ScriptSeat();
            while (!m.Fighting) yield return null;
            var g = m.Fighters[1]; Vector3 p0 = g.transform.position; var moves = new HashSet<Move>(); float far = 0f;
            int b0 = net.BytesOut; float t0 = Time.unscaledTime; bool sup = false; bool gave = false, uni = false;
            string owner = g.NetOwner.ToString(); while (Time.unscaledTime - t0 < 21f)
            {
                foreach (var l in g.Limbs) if (l.Attacking) moves.Add(l.Move);
                far = Mathf.Max(far, (g.transform.position - p0).magnitude);
                if (!gave && Time.unscaledTime - t0 > 9f) { gave = true; g.GainSuper(300f * 4f); }
                if (gave && g.Super < 99f) sup = true;
                if (!uni && Time.unscaledTime - t0 > 13f && !m.SuperBusy) { uni = true; m.SuperUsed(m.Fighters[0]); m.Fighters[2].GainSuper(300f * 4f); m.SuperUsed(m.Fighters[0]); m.StartUnion(m.Fighters[2]); }
                if (Time.frameCount % 20 == 0) File.WriteAllText(Path.Combine(outDir, "konum.txt"), Time.unscaledTime.ToString(System.Globalization.CultureInfo.InvariantCulture));
                yield return null;
            }
            Shot("ag_kur");
            Debug.Log("[AG] KUR misafir: sahip=" + owner + " ad=" + g.DisplayName + " yürüme=" + far.ToString("0.0") + "m hareketler=" + string.Join("/", moves) + " süper=" + sup + " veri=" + ((net.BytesOut - b0) / 11.6f / 1024f).ToString("0.0") + "KB/sn hata=" + errors);
            end = Time.unscaledTime + 12f; while (net.Players.Count > 1 && Time.unscaledTime < end) yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            Debug.Log("[AG] KUR ayrılınca oyuncu=" + net.Players.Count + " bot devraldı=" + (g.Seats[0].Input is BotSeat));
            net.Leave();
        }
        else
        {
            end = Time.unscaledTime + 25f; while (!File.Exists(codeFile) && Time.unscaledTime < end) yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            string code = File.ReadAllText(codeFile);
            if (lan)
            {
                net.Listen(); yield return new WaitForSecondsRealtime(2.5f);
                Debug.Log("[AG] KATIL bulunan oda=" + net.Beacon.Rooms.Count);
                net.StopListen();
            }
            m.picks[0] = 12;
            net.Join(lan, code, lan ? null : where);
            end = Time.unscaledTime + 10f; while (!net.Connected && Time.unscaledTime < end) yield return null;
            Debug.Log("[AG] KATIL bağlandı=" + net.Connected + " kimlik=" + net.MyId + " durum=" + net.Status);
            end = Time.unscaledTime + 45f; float nx = 0f, camJump = 0f; int ni = 0; var cards = new List<int>(); Vector3 lp = Vector3.zero;
            while (!m.Fighting && Time.unscaledTime < end)
            {
                if (m.State == MatchManager.Phase.Intro)
                {
                    if (!cards.Contains(m.IntroCard)) cards.Add(m.IntroCard);
                    if (Time.unscaledTime > nx) { nx = Time.unscaledTime + .9f; Shot("ag_giris_" + (ni++).ToString("00")); }
                }
                yield return null;
            }
            Debug.Log("[AG] KATIL giriş kartları=" + string.Join(",", cards));
            yield return new WaitForSecondsRealtime(.3f);
            float t0 = Time.unscaledTime; int s0 = net.SnapCount; int pops = 0;
            net.FakeKeys = () =>
            {
                float t = Time.unscaledTime - t0;
                Vector3 st = t < 2f ? Vector3.left : t < 4f ? Vector3.forward : Vector3.zero;
                bool Tap(float at) => t > at && t < at + .08f;
                bool y = Tap(4.5f) || Tap(4.75f) || Tap(5f), k = Tap(7f) || Tap(7.25f);
                bool dodge = t > 8.5f && t < 8.52f, sup = t > 10.5f && t < 11f && Time.frameCount % 6 == 0;
                Pad bits = Pad.None; if (y) bits |= Pad.Punch; if (k) bits |= Pad.Kick; if (dodge) bits |= Pad.DodgeGuard; if (sup) bits |= Pad.Super;
                return new NetGame.Raw { Stick = st, Bits = bits };
            };
            Fighter me = null; foreach (var f in m.Fighters) if (f.IsHuman) me = f;
            var seen = new HashSet<Move>(); Vector3 p0 = me != null ? me.transform.position : Vector3.zero; float far = 0f, jump = 0f; Vector3 last = p0; int scSeen = 0;
            while (Time.unscaledTime - t0 < 21.5f && me != null)
            {
                foreach (var l in me.Limbs) if (l.Attacking) seen.Add(l.Move);
                far = Mathf.Max(far, (me.transform.position - p0).magnitude);
                if (Time.unscaledTime - t0 > .5f) jump = Mathf.Max(jump, (me.transform.position - last).magnitude); last = me.transform.position;
                pops = Mathf.Max(pops, FindObjectsByType<ComicText>(FindObjectsSortMode.None).Length);
                if (Time.frameCount % 200 == 0) Shot("ag_katil");
                if (m.ScOn) { scSeen++; if (scSeen % 25 == 5) Shot("ag_super_" + (scSeen / 25)); }
                yield return null;
            }
            float secs = Time.unscaledTime - t0;
            Debug.Log("[AG] KATIL benim=" + (me != null ? me.DisplayName + "/" + me.Kit.Name : "yok") + " boksör=" + m.Fighters.Count + " yürüme=" + far.ToString("0.0") + "m gördüğüm hareketler=" + string.Join("/", seen) + " görüntü=" + ((net.SnapCount - s0) / secs).ToString("0") + "/sn en büyük sıçrama=" + jump.ToString("0.00") + "m süper kamera karesi=" + scSeen + " yazı=" + pops + " hata=" + errors);
            yield return new WaitForSecondsRealtime(.4f);
            net.Leave();
        }
        yield return new WaitForSecondsRealtime(.6f);
        Application.Quit();
    }

    float worstDt, sigSeenAt = -9f, styleSeenAt = -9f;
    int hardRun = 1;

    /// Aynı karakterle bire bir: eski zor / yeni zor / takviyeli yeni zor, hepsi orta bota karşı.
    IEnumerator Duels(MatchManager m)
    {
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = 400;
        string[] names = { "eski zor", "yeni zor (takviyesiz)", "yeni zor" };
        for (int kind = 0; kind < 3; kind++)
        {
            int win = 0, lose = 0, draw = 0; float left = 0f, secs = 0f;
            for (int g = 0; g < 10; g++)
            {
                MatchManager.TestSpeed = 1f;
                m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 2; m.difficulty = 1; m.tuning.winsNeeded = 1; m.tuning.roundSeconds = 120f;
                m.picks[0] = m.picks[1] = g % 8;
                m.StartMatch();
                m.humans = 0;
                int me = g % 2;
                var a = m.Fighters[me]; var b = m.Fighters[1 - me];
                foreach (var f in m.Fighters) f.Seats[0].HumanSlot = 0;
                a.Seats[0].Input = kind == 0 ? (ISeatInput)new BotSeat(m, .9f) : new ProBotSeat(m);
                b.Seats[0].Input = new BotSeat(m, .5f);
                if (kind == 2) { a.Boost(m.tuning.hardHp, m.tuning.hardPower); a.ResetFor(a.transform.position, a.transform.rotation, Twist.Normal); }
                while (!m.Fighting) yield return null;
                MatchManager.TestSpeed = 4f;
                float t0 = Time.time;
                while (m.State == MatchManager.Phase.Fight) yield return null;
                secs += Time.time - t0;
                if (m.Wins[a.Side] > 0) win++; else if (m.Wins[b.Side] > 0) lose++; else draw++;
                left += a.Hp / a.MaxHp;
                MatchManager.TestSpeed = 1f;
            }
            Debug.Log("[DUEL] " + names[kind] + " vs orta: " + win + " galibiyet, " + lose + " mağlubiyet, " + draw + " berabere | kalan can %" + (left * 10f).ToString("0") + " süre " + (secs / 10f).ToString("0") + "sn");
        }
        Application.Quit();
    }

    class ScriptSeat : ISeatInput
    {
        public int Limb = -1; public float Until; public bool Special;
        public SeatIntent Read(Fighter b, Seat s)
        {
            var i = new SeatIntent { Special = Special };
            if (Limb >= 0 && Time.unscaledTime < Until) i.SetHeld(Limb, true);
            return i;
        }
    }

    /// Duran rakibe tek vuruş: itilme, hamle, isabet anı ve kareler.
    /// Her karakterin kısa süperi öndeki rakibe (yakın ve uzak) çarpıyor mu?
    IEnumerator AllSupersTest(MatchManager m)
    {
        var use = typeof(Fighter).GetMethod("UseSuper", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int k = 0; k < CharacterKit.Count; k++)
        {
            m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.picks[0] = k;
            m.StartMatch();
            var a = m.Fighters[0]; var b = m.Fighters[1];
            foreach (var f in m.Fighters) f.Seats[0].Input = new ScriptSeat();
            m.humans = 1; a.Seats[0].HumanSlot = 1;
            float w0 = Time.unscaledTime; while (!m.Fighting && Time.unscaledTime - w0 < 30f) yield return null;
            string line = "[SUPER] " + k + " " + a.Kit.Name + " (" + a.Kit.SuperName + "):";
            var spots = new (string n, Vector3 o)[] { ("on1.6", new Vector3(1.6f, 0, 0)), ("on2.7", new Vector3(2.7f, 0, 0)), ("arka2", new Vector3(-2f, 0, 0)), ("yan2", new Vector3(0, 0, 2f)), ("uzak5", new Vector3(5f, 0, 0)) };
            foreach (var sp in spots)
            {
                b.TrainHeal();
                a.ResetFor(new Vector3(-1f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
                b.ResetFor(new Vector3(-1f, .95f, 0) + sp.o, Quaternion.Euler(0, -90, 0), Twist.Normal);
                yield return new WaitForSecondsRealtime(.4f);
                typeof(Fighter).GetField("spent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(a, false);
                a.GainSuper(300f * 4f); float h = b.Hp, t0 = Time.unscaledTime;
                use.Invoke(a, null);
                while (!m.SuperBusy && Time.unscaledTime - t0 < 1f) yield return null;
                while (m.SuperBusy && Time.unscaledTime - t0 < 8f) yield return null;
                yield return new WaitForSecondsRealtime(.2f);
                line += "  " + sp.n + "=" + (h - b.Hp).ToString("0.0") + (sp.n == "on1.6" ? "(" + (Time.unscaledTime - t0 - .2f).ToString("0.0") + "sn)" : "");
            }
            Debug.Log(line);
        }
        Debug.Log("[SUPER] bitti");
    }

    IEnumerator GearTest(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.picks[0] = 3; // Asker Limon: el bombası + mayın
        m.StartMatch();
        var a = m.Fighters[0]; var b = m.Fighters[1];
        foreach (var f in m.Fighters) f.Seats[0].Input = new ScriptSeat();
        m.humans = 1; a.Seats[0].HumanSlot = 1;
        float w0 = Time.unscaledTime; while (!m.Fighting && Time.unscaledTime - w0 < 30f) yield return null;
        Debug.Log("[TUZAK] atis=" + a.ShotDef.Name + " tuzak=" + a.TrapDef.Name);
        foreach (Gear.TrapKind k in System.Enum.GetValues(typeof(Gear.TrapKind)))
        {
            b.TrainHeal();
            a.ResetFor(new Vector3(-3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            b.ResetFor(new Vector3(2f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(.4f);
            float hp = b.Hp; Vector3 b0 = b.transform.position;
            TrapProp.Place(a, new Gear.Trap { Name = k.ToString(), Kind = k, Color = Color.red }, b.transform.position, m.ArenaRoot, 1f, .95f, 1);
            yield return new WaitForSecondsRealtime(1.2f);
            Debug.Log("[TUZAK] " + k + " hasar=" + (hp - b.Hp).ToString("0.0") + " itilme=" + Vector3.Distance(b.transform.position, b0).ToString("0.0") + " sersem=" + b.Stunned + " kalan=" + TrapProp.CountFor(a));
            yield return new WaitForSecondsRealtime(1.5f);
        }
        // bomba atışı
        b.TrainHeal();
        a.ResetFor(new Vector3(-3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
        b.ResetFor(new Vector3(2f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
        yield return new WaitForSecondsRealtime(.5f);
        float h2 = b.Hp; Thrown.Spawn(a, b, a.Style, 7f, m.ArenaRoot, 0f);
        yield return new WaitForSecondsRealtime(2f);
        Debug.Log("[TUZAK] bomba hasar=" + (h2 - b.Hp).ToString("0.0"));
        // süper yalnız öne
        a.ResetFor(new Vector3(0, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
        b.ResetFor(new Vector3(-3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
        yield return new WaitForSecondsRealtime(.3f);
        bool behind = new SuperShow(m, a).Pick();
        b.ResetFor(new Vector3(3f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
        yield return new WaitForSecondsRealtime(.3f);
        bool front = new SuperShow(m, a).Pick();
        Debug.Log("[TUZAK] super arkadaki=" + behind + " ondeki=" + front);
        b.TrainHeal(); a.ResetFor(new Vector3(0, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal); b.ResetFor(new Vector3(2.5f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
        yield return new WaitForSecondsRealtime(.3f);
        a.GainSuper(200f * 4f); float h3 = b.Hp, t3 = Time.unscaledTime;
        typeof(Fighter).GetMethod("UseSuper", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(a, null);
        while (!m.SuperBusy && Time.unscaledTime - t3 < 1f) yield return null;
        while (m.SuperBusy && Time.unscaledTime - t3 < 8f) yield return null;
        Debug.Log("[TUZAK] kisa super hasar=" + (h3 - b.Hp).ToString("0.0") + " sure=" + (Time.unscaledTime - t3).ToString("0.00") + "sn");
        foreach (float bx in new[] { -1f, -2.5f })
        {
            b.TrainHeal(); a.ResetFor(new Vector3(0, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal); b.ResetFor(new Vector3(bx, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(.3f);
            typeof(Fighter).GetField("spent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(a, false);
            a.GainSuper(200f * 4f); float hb = b.Hp, tb = Time.unscaledTime;
            typeof(Fighter).GetMethod("UseSuper", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(a, null);
            while (!m.SuperBusy && Time.unscaledTime - tb < 1f) yield return null;
            while (m.SuperBusy && Time.unscaledTime - tb < 8f) yield return null;
            Debug.Log("[TUZAK] arkadaki(" + bx + "m) super hasar=" + (hb - b.Hp).ToString("0.0") + " super=" + a.Super);
        }
        var tt = typeof(Fighter).GetMethod("TryTrap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        TrapProp.ClearAll(); a.ResetTraps(); b.ResetFor(new Vector3(-6f, .95f, 3f), Quaternion.identity, Twist.Normal);
        for (int i = 0; i < 4; i++) { tt.Invoke(a, null); yield return new WaitForSecondsRealtime(.7f); }
        Debug.Log("[TUZAK] 4 basista kurulan=" + TrapProp.CountFor(a) + " kalan hak=" + a.TrapsLeft);
        foreach (int ev in new[] { 2, 3, 5 })
        {
            b.TrainHeal(); a.ResetFor(new Vector3(0, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal); b.ResetFor(new Vector3(1.8f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(1.2f);
            float h4 = b.Hp; a.VerExtra(ev, b);
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log("[TUZAK] V" + ev + " ekler hasar=" + (h4 - b.Hp).ToString("0.0") + " beklenen~" + VerExtras.Bonus(ev).ToString("0"));
        }
        Debug.Log("[TUZAK] bitti");
    }

    IEnumerator StyleEffectTest(MatchManager m)
    {
        int bad = 0;
        for (int k = 0; k < CharacterKit.Count; k++)
        {
            var hs = KitStyles.For(k);
            if (hs.Length != 11) bad++;
            foreach (var h in hs) if (h.Effect < 1 || h.Effect > 11 || string.IsNullOrEmpty(KitStyles.EffectDesc(h.Effect))) bad++;
        }
        Debug.Log("[STIL] tablo hatasi=" + bad);
        m.mode = GameMode.HerkesTek; m.people = 3; m.humans = 1; m.picks[0] = 0;
        m.StartMatch();
        var a = m.Fighters[0]; var b = m.Fighters[1]; var c = m.Fighters[2];
        foreach (var f in m.Fighters) f.Seats[0].Input = new ScriptSeat();
        m.humans = 1; a.Seats[0].HumanSlot = 1;
        float w0 = Time.unscaledTime;
        while (!m.Fighting && Time.unscaledTime - w0 < 30f) yield return null;
        Debug.Log("[STIL] dovus=" + m.Fighting + " durum=" + m.State);
        var take = typeof(Fighter).GetMethod("TakeHit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int e = 1; e <= 11; e++)
        {
            a.HitStyle = e;
            a.ResetFor(new Vector3(-.8f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            b.ResetFor(new Vector3(.8f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            c.ResetFor(new Vector3(1.6f, .95f, .8f), Quaternion.Euler(0, -90, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(.3f);
            float hb = b.Hp, hc = c.Hp; a.TrainHeal(); float ha0 = a.Hp; 
            // a biraz yaralı olsun (vampir için)
            Vector3 b0 = b.transform.position; bool dz = false;
            for (int i = 0; i < 6; i++) { take.Invoke(b, new object[] { a, i % 2 == 0 ? 1 : 3, 4f, 3f, Vector3.right, true }); dz |= b.Dizzy; yield return new WaitForSecondsRealtime(.12f); if (b.KnockedOut) break; }
            float hb1 = b.Hp; yield return new WaitForSecondsRealtime(1f);
            Debug.Log("[STIL] etki=" + e + " b hasar=" + (hb - hb1).ToString("0.0") + " sonra=" + (hb1 - b.Hp).ToString("0.0") + " c hasar=" + (hc - c.Hp).ToString("0.0") + " itilme=" + Vector3.Distance(b.transform.position, b0).ToString("0.0") + " basdon=" + dz);
            b.TrainHeal(); c.TrainHeal();
        }
        // yükseltme: hareket ve stil
        Shop.Gold = 20000; Progress.AddKitXp(5, Progress.KitStep * 4);
        int got = 0; for (int i = 0; i < 6; i++) if (Upgrades.Buy(5, Upgrades.Up.Yumruk)) got++;
        Debug.Log("[STIL] yumruk aldi=" + got + " sv=" + Upgrades.Level(5, Upgrades.Up.Yumruk) + " kitSv=" + Progress.KitLevel(5) + " carpan=" + Upgrades.Mul(Upgrades.Levels(5), Upgrades.Up.Yumruk) + " altin=" + Shop.Gold);
        Progress.AddKitXp(5, Progress.KitStep * 10); int kv = 0; for (int i = 0; i < 7; i++) if (Upgrades.Buy(5, Upgrades.Up.KomboYumruk)) kv++;
        Debug.Log("[STIL] kombo versiyon=" + kv + " ad=" + Upgrades.VersionName(5, Upgrades.Up.KomboYumruk, Upgrades.Level(5, Upgrades.Up.KomboYumruk)) + " kitSv=" + Progress.KitLevel(5));
        var hz = KitStyles.Find(5, Shop.Kritik); int sb = 0; for (int i = 0; i < 7; i++) if (KitStyles.Buy(hz)) sb++;
        Debug.Log("[STIL] kritik aldi=" + sb + " sv=" + KitStyles.Level(hz) + " takili=" + KitStyles.Equipped(5) + " svTakili=" + KitStyles.LevelFor(5) + " sayi=" + KitStyles.For(5).Length + " altin=" + Shop.Gold);
        Debug.Log("[STIL] bitti");
    }

    IEnumerator HitTest(MatchManager m)
    {
        Application.targetFrameRate = 60;
        for (int look = 0; look < 8; look++)
        {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.picks[0] = look;
        m.StartMatch();
        var a = m.Fighters[0]; var b = m.Fighters[1];
        var sa = new ScriptSeat(); a.Seats[0].Input = sa; b.Seats[0].Input = new ScriptSeat();
        m.humans = 1; a.Seats[0].HumanSlot = 1;
        while (!m.Fighting) yield return null;
        yield return new WaitForSecondsRealtime(1.2f);
        m.hideHud = true; GameCamera.Override = true;
        string[] names = { "yumruk", "koca", "tekme", "donentekme", "donenyumruk" };
        for (int k = 0; k < 5; k++)
        {
            a.ResetFor(new Vector3(-.8f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            b.ResetFor(new Vector3(.8f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            GameCamera.OverridePos = new Vector3(.4f, 2f, -5.5f); GameCamera.OverrideRot = Quaternion.LookRotation(new Vector3(.4f, .9f, 0) - GameCamera.OverridePos);
            yield return new WaitForSecondsRealtime(.7f);
            Vector3 a0 = a.transform.position, b0 = b.transform.position; float hp = b.Hp;
            sa.Special = k == 4; yield return null; yield return null;
            sa.Limb = k == 2 || k == 3 ? 3 : 1; sa.Until = Time.unscaledTime + (k == 1 || k == 3 ? 1.55f : .07f);
            if (k == 1 || k == 3) { b.ResetFor(new Vector3(4.2f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal); yield return new WaitForSecondsRealtime(1.45f); a0 = a.transform.position; b.ResetFor(new Vector3(a0.x + 1.6f, .95f, a0.z), Quaternion.Euler(0, -90, 0), Twist.Normal); b0 = b.transform.position; hp = b.Hp; }
            float gt0 = Time.time, minScale = 1f, maxCharge = 0f; bool atk = false; string st = a.Dizzy + "/" + a.Down + "/" + a.Stunned + "/" + m.State + " bakış=" + a.transform.eulerAngles.y.ToString("0");
            float t0 = Time.unscaledTime, hit = -1f, maxPush = 0f, lunge = 0f; int fr = 0;
            while (Time.unscaledTime - t0 < 1.1f)
            {
                if (hit < 0f && b.Hp < hp) { hit = Time.unscaledTime - t0; }
                minScale = Mathf.Min(minScale, Time.timeScale); maxCharge = Mathf.Max(maxCharge, Mathf.Max(a.Limbs[1].Charge, a.Limbs[3].Charge)); atk |= a.AnyAttack;
                maxPush = Mathf.Max(maxPush, Vector3.Distance(b.transform.position, b0)); lunge = Mathf.Max(lunge, Vector3.Distance(a.transform.position, a0));
                if (hit >= 0f && fr < 5) Shot("v_" + names[k] + "_" + fr++);
                yield return null;
            }
            Debug.Log("[VURUS] " + names[k] + " isabet=" + (hit >= 0f) + " an=" + (hit * 1000).ToString("0") + "ms itilme=" + (maxPush * 100).ToString("0") + "cm hamle=" + (lunge * 100).ToString("0") + "cm hasar=" + (hp - b.Hp).ToString("0.0") + " | " + a.DisplayName + " vs " + b.DisplayName + " süre=" + (Time.time - gt0).ToString("0.00") + " ölçek=" + minScale + " şarj=" + maxCharge.ToString("0.00") + " saldırı=" + atk + " durum=" + st);
            sa.Limb = -1; sa.Special = false;
        }
        }
        Application.Quit();
    }

    class SpinSeat : ISeatInput
    {
        public bool Seen; float t;
        public SeatIntent Read(Fighter b, Seat s)
        {
            t += Time.deltaTime;
            float q = Mathf.Repeat(t, 1.6f);
            return new SeatIntent { HasWant = q > .5f && q < .53f, WantLimb = 1, WantMove = Move.DonenYumruk };
        }
    }

    IEnumerator Measure(MatchManager m)
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 300;
        m.mode = GameMode.HerkesTek; m.people = 6; m.humans = 1; m.difficulty = 1; m.tuning.winsNeeded = 99;
        m.StartMatch();
        var probe = new ProbeSeat { M = m };
        m.Fighters[0].Seats[0].Input = probe;
        while (!m.Fighting) yield return null;
        var ft = new List<float>(); float frozen = 0f, slow = 0f, t = 0f, shake = 0f; int stops = 0; bool was = false;
        while (t < 30f)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (m.Fighting)
            {
                ft.Add(dt);
                bool fz = Time.timeScale < .1f; if (fz) { frozen += dt; if (!was) stops++; } was = fz;
                if (Time.timeScale > .1f && Time.timeScale < .9f) slow += dt;
                if (m.CamShake > .05f) shake += dt;
            }
            yield return null;
        }
        float sum = 0; foreach (var f in ft) sum += f; ft.Sort();
        float p99 = ft[(int)(ft.Count * .99f)];
        Debug.Log("[OLC] fps ort=" + (ft.Count / sum).ToString("0") + " %1 düşük=" + (1f / p99).ToString("0") + " | donma=%" + (100 * frozen / sum).ToString("0.0") + " (" + (stops / sum).ToString("0.00") + "/sn) ağır çekim=%" + (100 * slow / sum).ToString("0.0") + " sarsıntı=%" + (100 * shake / sum).ToString("0.0")
            + " | basış=" + probe.Presses + " vuruşa dönen=" + probe.Started + " gecikme=" + (1000 * probe.LatencySum / Mathf.Max(1, probe.Started)).ToString("0") + "ms | çaresiz=%" + (100 * probe.Helpless / Mathf.Max(.1f, probe.Total)).ToString("0") + " süre=" + sum.ToString("0"));
        Application.Quit();
    }

    /// Arkadan saldırı: savunan sırtı dönükken çubuğu saldırandan uzağa çekince döner ve korunur mu.
    IEnumerator BackGuardTest(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 0; m.tuning.winsNeeded = 9; m.StartMatch();
        var a = m.Fighters[0]; var b = m.Fighters[1];
        var sa = new PadSeat(); var sb = new PadSeat(); a.Seats[0].Input = sa; b.Seats[0].Input = sb;
        while (!m.Fighting) yield return null;
        string rep = "";
        foreach (var hit in new[] { ("yumruk", Pad.Punch), ("tekme", Pad.Kick) })
            foreach (var d in new[] { "arkası dönük, dur", "arkası dönük, uzağa çek", "arkası dönük, vuruş başlayınca çek", "arkası dönük, biraz önce çek", "yüz yüze, geri çek", "yüz yüze, vuruş başlayınca çek" })
            {
                bool back = d.StartsWith("arka");
                a.ResetFor(new Vector3(-.8f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
                b.ResetFor(new Vector3(.7f, .95f, 0), Quaternion.Euler(0, back ? 90 : -90, 0), Twist.Normal);
                sa.Bits = sb.Bits = Pad.None; sb.Stick = Vector3.zero; yield return new WaitForSecondsRealtime(.5f);
                b.ResetFor(new Vector3(.7f, .95f, 0), Quaternion.Euler(0, back ? 90 : -90, 0), Twist.Normal);
                float hp = b.Hp, g0 = b.Guard, t0 = Time.unscaledTime; bool guarded = false, dodged = false; float hitT = -1f, guardT0 = -1f; bool aAtk = false, aDive = false; float minGap = 9f;
                while (Time.unscaledTime - t0 < 1.4f)
                {
                    float t = Time.unscaledTime - t0;
                    sa.Bits = t > .35f && t < .42f ? hit.Item2 : Pad.None;
                    bool kac = d.Contains("KAÇ") && t > (d.EndsWith("geç") ? .45f : .2f);
                    bool pull = !d.Contains("KAÇ") && d != "arkası dönük, dur" && (!d.Contains("başlayınca") || t > .36f) && (!d.Contains("biraz önce") || t > .2f);
                    sb.Bits = Pad.Touch | (kac ? Pad.DodgeGuard : Pad.None); sb.Stick = pull ? Vector3.right * .8f : Vector3.zero; // saldırandan uzağa (+x)
                    guarded |= b.IsGuarding; dodged |= b.Dodging;
                    aAtk |= a.AnyAttack; aDive |= a.InDive; minGap = Mathf.Min(minGap, (a.transform.position - b.transform.position).magnitude);
                    if (b.IsGuarding && guardT0 < 0f) guardT0 = t;
                    if (hitT < 0f && (b.Hp < hp - .01f || b.Guard < g0 - .1f)) hitT = t;
                    yield return null;
                }
                float face = Vector3.Dot(b.transform.forward, (a.transform.position - b.transform.position).normalized);
                rep += "\n  " + hit.Item1 + " / " + d + (aDive ? " [TUTMA]" : "") + (aAtk ? "" : " [vurmadı]") + " yakın=" + minGap.ToString("0.00") + ": hasar=" + (hp - b.Hp).ToString("0.0") + " korundu=" + guarded + (b.Guard < g0 - .1f ? " blok" : "") + " yüzü saldırana=" + (face > .5f) + (dodged ? " KAÇTI" : "") + " gard@" + guardT0.ToString("0.00") + " vuruş@" + hitT.ToString("0.00");
            }
        // Rakip boştayken geri çek: dönüp yürümeli (korunmamalı)
        b.Seats[0].HumanSlot = 1; // oyuncu gibi dönsün
        foreach (bool attack in new[] { false, true })
        {
            a.ResetFor(new Vector3(-.4f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            b.ResetFor(new Vector3(.9f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            sa.Bits = sb.Bits = Pad.None; sb.Stick = Vector3.zero; yield return new WaitForSecondsRealtime(.5f);
            float t0 = Time.unscaledTime; bool guarded = false; float hp = b.Hp;
            while (Time.unscaledTime - t0 < .9f)
            {
                float t = Time.unscaledTime - t0;
                sa.Bits = attack && t > .1f && t < .17f ? Pad.Punch : Pad.None;
                sb.Bits = Pad.Touch; sb.Stick = Vector3.right * .9f; guarded |= b.IsGuarding;
                yield return null;
            }
            float face = Vector3.Dot(b.transform.forward, (a.transform.position - b.transform.position).normalized);
            rep += "\n  rakip " + (attack ? "vururken" : "boştayken") + " geri çek: korundu=" + guarded + " yüzü " + (face > .5f ? "rakipte" : face < -.5f ? "arkaya döndü" : "yanda") + " hasar=" + (hp - b.Hp).ToString("0.0");
        }
        Debug.Log("[ARKA]" + rep + "\n  hata=" + errors);
    }

    /// Telefon düzeni: tek dokunuşlar, iki düğmeye birlikte basış, köprüler, zıpla, eğil, yuvarlan.
    // Botlar dövüşürken yumruk atılan anda rakibe uzaklık: "dibinde" eşiği için
    IEnumerator PunchDistance(MatchManager m)
    {
        MatchManager.TestSpeed = 2f;
        var ds = new List<float>();
        foreach (var gm in new[] { GameMode.HerkesTek, GameMode.TakimDovusu })
        {
            m.mode = gm; m.people = gm == GameMode.HerkesTek ? 2 : 4; m.humans = 0; m.difficulty = 1; m.StartMatch();
            var was = new Dictionary<LimbState, bool>(); float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 45f && m.State != MatchManager.Phase.MatchEnd)
            {
                if (m.Fighting) foreach (var f in m.Fighters)
                    foreach (var l in f.Limbs)
                    {
                        bool at = l.Attacking && (l.Move == Move.Yumruk || l.Move == Move.KocaYumruk); was.TryGetValue(l, out bool w);
                        if (at && !w) { var e = m.NearestEnemy(f, 6f); if (e != null) { var d = e.transform.position - f.transform.position; d.y = 0; ds.Add(d.magnitude); } }
                        was[l] = at;
                    }
                yield return null;
            }
        }
        ds.Sort();
        System.Func<float, float> P = q => ds.Count == 0 ? 0f : ds[Mathf.Clamp((int)(q * ds.Count), 0, ds.Count - 1)];
        int under(float x) { int c = 0; foreach (var v in ds) if (v < x) c++; return c; }
        Debug.Log("[MESAFE] yumruk=" + ds.Count + " en az=" + P(0f).ToString("0.00") + " %10=" + P(.1f).ToString("0.00") + " %25=" + P(.25f).ToString("0.00") + " orta=" + P(.5f).ToString("0.00") + " %75=" + P(.75f).ToString("0.00")
            + " | <0.95m=" + under(.95f) + " <1.05m=" + under(1.05f) + " <1.15m=" + under(1.15f) + " <1.3m=" + under(1.3f));
    }

    // Küçük ÖZEL / ATIŞ düğmeleri: saat gibi açılan bekleme ve saniye görüntüsü
    IEnumerator SmallButtonShot(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.difficulty = 0; m.tuning.winsNeeded = 9; m.StartMatch();
        var a = m.Fighters[0]; var foe = m.Fighters[1]; foe.Seats[0].Input = new ScriptSeat();
        while (!m.Fighting) yield return null;
        yield return new WaitForSecondsRealtime(1f);
        Vector2 C(TouchPad.Kind k) => m.pad.Center(m.pad.Buttons[(int)k]);
        a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
        foe.ResetFor(new Vector3(.2f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
        yield return new WaitForSecondsRealtime(.6f);
        Shot("dugme_0_hazir");
        foreach (var k in new[] { TouchPad.Kind.Ozel, TouchPad.Kind.Atis })
        {
            float t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < .12f) { TouchPad.Fake.Clear(); TouchPad.Fake.Add(new TouchPad.Point { Id = 90, Pos = Ui.ToScreen(C(k)), Began = Time.unscaledTime - t0 < .02f }); yield return null; }
            TouchPad.Fake.Clear();
            yield return new WaitForSecondsRealtime(.9f);
        }
        Shot("dugme_1_ikisi_beklemede");
        string rep = "[DUGME] ozel=" + a.SigCdFrac.ToString("0.00") + " atis=" + a.ThrowCdFrac.ToString("0.00");
        yield return new WaitForSecondsRealtime(2f);
        Shot("dugme_2_yarisi");
        rep += " -> ozel=" + a.SigCdFrac.ToString("0.00") + " atis=" + a.ThrowCdFrac.ToString("0.00");
        yield return new WaitForSecondsRealtime(3f);
        Shot("dugme_3_doldu");
        rep += " -> ozel=" + a.SigCdFrac.ToString("0.00") + " atis=" + a.ThrowCdFrac.ToString("0.00");
        yield return new WaitForSecondsRealtime(.5f);
        Debug.Log(rep);
    }

    IEnumerator ChordTest(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.difficulty = 0; m.tuning.winsNeeded = 9; m.StartMatch();
        var a = m.Fighters[0]; var foe = m.Fighters[1]; foe.Seats[0].Input = new ScriptSeat();
        while (!m.Fighting) yield return null;
        yield return new WaitForSecondsRealtime(1f);
        Vector2 C(TouchPad.Kind k) => m.pad.Center(m.pad.Buttons[(int)k]);
        var V = TouchPad.Kind.Yumruk; var T = TouchPad.Kind.Tekme; var E = TouchPad.Kind.Egil; var Z = TouchPad.Kind.Zipla;
        // (ad, parmaklar: (düğme, başla, bitir), yakın mı, beklenen)
        var cases = new (string, (TouchPad.Kind, float, float)[], bool, string)[]
        {
            ("YUMRUK dokun (80 ms)",         new[] { (V, 0f, .08f) }, true, "Yumruk"),
            ("YUMRUK çok kısa (30 ms)",      new[] { (V, 0f, .03f) }, true, "Yumruk"),
            ("TEKME dokun",                  new[] { (T, 0f, .08f) }, true, "Tekme"),
            ("YUMRUK basılı tut (1 sn)",      new[] { (V, 0f, 1f) }, true, "KocaYumruk"),
            ("YUMRUK, rakibin dibinde (1 m)", new[] { (V, 0f, .08f) }, true, "TUTMA"),
            ("YUMRUK + TEKME aynı an",       new[] { (V, 0f, .12f), (T, 0f, .12f) }, true, "Yumruk+Tekme"),
            ("YUMRUK, 150 ms sonra TEKME",    new[] { (V, 0f, .08f), (T, .15f, .23f) }, true, "Yumruk+Tekme"),
            ("TEKME + EĞİL aynı an",         new[] { (T, 0f, .12f), (E, 0f, .2f) }, true, "Celme"),
            ("EĞİL + YUMRUK",                new[] { (E, 0f, .3f), (V, .05f, .13f) }, true, "KocaYumruk"),
            ("EĞİL basılı",                  new[] { (E, 0f, .5f) }, true, "eğildi"),
            ("ZIPLA",                        new[] { (Z, 0f, .08f) }, true, "zıpladı"),
            ("ZIPLA, havada TEKME",          new[] { (Z, 0f, .08f), (T, .2f, .28f) }, true, "UcanTekme"),
            ("Küçük ÖZEL dokun, yakın",      new[] { (TouchPad.Kind.Ozel, 0f, .1f) }, true, "ÖZEL"),
            ("SÜPER dokun, dolmamış",        new[] { (TouchPad.Kind.Super, 0f, .1f) }, true, "boş"),
        };
        string rep = ""; int good = 0;
        foreach (var c in cases)
        {
            a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            float fx = c.Item1.Contains("dibinde") ? -.3f : c.Item3 ? .2f : 4.5f; // dibinde: gövdeler neredeyse değer
            foe.ResetFor(new Vector3(fx, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            TouchPad.Fake.Clear();
            yield return new WaitForSecondsRealtime(.8f);
            a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(fx, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            a.GainSuper(-a.Super); // süper dolmamış olsun
            var seen = new List<Move>(); bool sig = false, dive = false, style = false, ducked = false, jumped = false, dodged = false; float first = -1f;
            var began = new bool[c.Item2.Length]; float t0 = Time.unscaledTime; var was = new bool[4]; bool shotTaken = false, plainHit = false; float liveC = -1f;
            while (Time.unscaledTime - t0 < 1.8f)
            {
                float t = Time.unscaledTime - t0;
                TouchPad.Fake.Clear();
                for (int k = 0; k < c.Item2.Length; k++)
                {
                    var f = c.Item2[k];
                    Vector2 at = C(f.Item1);
                    if (t >= f.Item2 && t < f.Item3) { TouchPad.Fake.Add(new TouchPad.Point { Id = 60 + k, Pos = Ui.ToScreen(at), Began = !began[k] }); began[k] = true; }
                }
                for (int l = 0; l < 4; l++) { if (a.Limbs[l].Attacking && !was[l]) { seen.Add(a.Limbs[l].Move); if (first < 0f) first = t; } was[l] = a.Limbs[l].Attacking; }
                sig |= a.InSig; dive |= a.InDive; style |= a.InStyle; ducked |= a.Ducking; dodged |= a.Dodging; jumped |= a.Body.linearVelocity.y > 2.5f;
                foreach (var l in a.Limbs) if (l.Live) { if (liveC < 0f) liveC = t; if (!sig && !style && (l.Move == Move.Yumruk || l.Move == Move.Tekme)) plainHit = true; }
                if (!Application.isBatchMode && !shotTaken && t > .06f && TouchPad.Fake.Count > 0) { shotTaken = true; Shot("cift_" + good + "_" + System.Array.IndexOf(cases, c)); }
                yield return null;
            }
            TouchPad.Fake.Clear();
            string got = string.Join("+", seen) + (dive ? " TUTMA" : sig ? " ÖZEL" : "") + (style ? " STİL" : "") + (ducked ? " eğildi" : "") + (jumped ? " zıpladı" : "") + (dodged ? " yuvarlandı" : "");
            string ex = c.Item4; bool ok;
            if (ex == "TUTMA") ok = dive && !plainHit;
            else if (ex == "TUTMA+") ok = dive; // ilk yumruk çoktan vurmuş olabilir, tutma yine çıkmalı // ilk basışla başlayan düz vuruş isabet anına gelmeden kesildi
            else if (ex == "ÖZEL") ok = sig && !dive && !style; // küçük ÖZEL düğmesi: karakterin kendi tutuşu
            else if (ex == "boş") ok = !sig && !style && seen.Count == 0; // süper dolmadan büyük düğme bir şey yapmaz
            else if (ex == "Yumruk+Tekme") ok = seen.Contains(Move.Yumruk) && seen.Contains(Move.Tekme) && !sig;
            else if (ex == "eğildi") ok = ducked && seen.Count == 0;
            else if (ex == "zıpladı") ok = jumped;
            else ok = seen.Count > 0 && (seen[0].ToString() == ex || ex == "KocaYumruk" && seen.Contains(Move.KocaYumruk)) && !sig;
            if (ok) good++;
            rep += "\n  " + (ok ? "✓ " : "✗ ") + c.Item1 + " → " + (got.Length > 0 ? got.Trim() : "hiçbir şey") + (first >= 0f ? "  (başladı " + (first * 1000).ToString("0") + " ms" + (liveC >= 0f ? ", isabet anı " + (liveC * 1000).ToString("0") + " ms" : "") + ")" : "");
        }
        // Parmak kaydırma: bir düğmeye bas, komşusuna kaydır
        var slides = new (string, TouchPad.Kind, TouchPad.Kind, string)[]
        {
            ("EĞİL → YUMRUK kaydır", E, V, "TUZAK"),
            ("YUMRUK → KAÇ kaydır", V, TouchPad.Kind.Kac, "DonenYumruk"),
            ("TEKME → ZIPLA kaydır", T, Z, "HavadaDonenTekme"),
            ("YUMRUK → TEKME kaydır", V, T, "KomboYumruk"),
            ("TEKME → YUMRUK kaydır", T, V, "KomboTekme"),
            ("KAÇ dokun", TouchPad.Kind.Kac, TouchPad.Kind.Kac, "kaçtı"),
            ("Küçük ATIŞ dokun", TouchPad.Kind.Atis, TouchPad.Kind.Atis, "ATIŞ"),
            ("Süper dolu, küçük ATIŞ dokun", TouchPad.Kind.Atis, TouchPad.Kind.Atis, "ATIŞ"),
            ("Süper dolu, küçük ÖZEL dokun", TouchPad.Kind.Ozel, TouchPad.Kind.Ozel, "ÖZELTUT"),
            ("Süper dolu, SÜPER dokun", TouchPad.Kind.Super, TouchPad.Kind.Super, "SÜPER"),
        };
        a.GainSuper(-a.Super); a.GainSuper(10f); float superRate0 = a.Super; a.GainSuper(-a.Super); // süper hiç kullanılmamışken dolum hızı
        foreach (var c in slides)
        {
            a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(.2f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            TouchPad.Fake.Clear();
            yield return new WaitForSecondsRealtime(.8f);
            a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            if (c.Item1.StartsWith("Süper dolu")) a.GainSuper(1000f);
            int traps0 = TrapProp.CountFor(a), su0 = a.SuperUses; bool superUsed = false, inSig = false;
            var seen = new List<Move>(); bool jumped = false, dodged = false, airSpin = false, plainLive = false; var was = new bool[4];
            float t0 = Time.unscaledTime; bool began = false; float y0 = a.transform.position.y, peak = y0, liveAt = -1f; int styleNow = 0; string order = "";
            while (Time.unscaledTime - t0 < 1.6f)
            {
                float t = Time.unscaledTime - t0;
                TouchPad.Fake.Clear();
                if (t < .3f)
                {
                    Vector2 pos = Vector2.Lerp(C(c.Item2), C(c.Item3), Mathf.InverseLerp(.05f, .17f, t));
                    TouchPad.Fake.Add(new TouchPad.Point { Id = 75, Pos = Ui.ToScreen(pos), Began = !began }); began = true;
                }
                for (int l = 0; l < 4; l++) { if (a.Limbs[l].Attacking && !was[l]) { if (a.InStyle || styleNow != 0) order += l < 2 ? "Y" : "T"; /* bitiriş karesinde stil biter */ seen.Add(a.Limbs[l].Move); if (a.Limbs[l].Move == Move.DonenTekme && a.transform.position.y > 1.2f) airSpin = true; } was[l] = a.Limbs[l].Attacking; }
                if (a.Limbs[2].Attacking && a.Limbs[2].Move == Move.DonenTekme || a.Limbs[3].Attacking && a.Limbs[3].Move == Move.DonenTekme) airSpin |= a.transform.position.y > 1.15f;
                jumped |= a.Body.linearVelocity.y > 2.5f; dodged |= a.Dodging;
                if (a.StyleMoveNow != 0 && styleNow == 0) styleNow = a.StyleMoveNow;
                superUsed |= a.SuperUses > su0; inSig |= a.InSig;
                if (styleNow == 0) foreach (var l in a.Limbs) if (l.Live && (l.Move == Move.Yumruk || l.Move == Move.Tekme)) plainLive = true; // düz vuruş isabet anına geldi mi
                foreach (var l in a.Limbs) if (liveAt < 0f && l.Live && l.Spin) liveAt = t; // parmak değdikten kaç ms sonra vurabiliyor
                peak = Mathf.Max(peak, a.transform.position.y);
                yield return null;
            }
            TouchPad.Fake.Clear();
            bool trap = TrapProp.CountFor(a) > traps0;
            float hop = peak - y0;
            string got = string.Join("+", seen) + (trap ? " TUZAK" : "") + (jumped ? " zıpladı" : "") + (dodged ? " kaçtı" : "") + (airSpin ? " (havada)" : "");
            bool ok = c.Item4 == "TUZAK" ? trap && !plainLive
                    : c.Item4 == "DonenYumruk" ? seen.Contains(Move.DonenYumruk)
                    : c.Item4 == "HavadaDonenTekme" ? seen.Contains(Move.DonenTekme) && !plainLive && hop > .1f && hop < .6f && liveAt > 0f && liveAt <= .26f
                    : c.Item4 == "ATIŞ" ? styleNow == 3 && !superUsed && !inSig && !trap // atış: süper gitmez, tutuş çıkmaz
                    : c.Item4 == "SÜPER" ? superUsed && styleNow == 0
                    : c.Item4 == "ÖZELTUT" ? inSig && !superUsed && styleNow == 0 // süper doluyken de küçük düğme süperi harcamaz
                    : c.Item4 == "KomboYumruk" ? styleNow == 1 && Squash(order) == "YT" && order.Length >= 3 // önce yumruklar, sonra tekmeler
                    : c.Item4 == "KomboTekme" ? styleNow == 2 && !plainLive && Squash(order) == "TY" && order.Length >= 3 // önce tekmeler, sonra yumruklar
                    : dodged;
            got += plainLive ? " [düz vuruş da isabet etti]" : seen.Contains(Move.Yumruk) || seen.Contains(Move.Tekme) ? " [düz vuruş kesildi]" : "";
            if (styleNow != 0) got += (styleNow == 1 ? " YUMRUK-TEKME" : styleNow == 2 ? " TEKME-YUMRUK" : " ATIŞ") + (order.Length > 0 ? " sıra=" + order : "");
            if (superUsed) got += " SÜPER"; if (inSig) got += " TUTUŞ";
            if (liveAt > 0f) got += "  (parmak değdikten " + (liveAt * 1000).ToString("0") + " ms sonra isabet anı, sıçrayış " + (hop * 100).ToString("0") + " cm)";
            if (ok) good++;
            rep += "\n  " + (ok ? "✓ " : "✗ ") + c.Item1 + " → " + (got.Trim().Length > 0 ? got.Trim() : "hiçbir şey");
        }
        while (m.SuperBusy) yield return null; // süper gösterisi bitsin
        {   // süper her raunt bir kez: kullanınca o raunt dolmaz, yeni rauntta ilk seferki hızla dolar
            bool spentNow = a.SuperSpent; a.GainSuper(50f); bool stayed = a.Super == 0f;
            a.NewRoundSuper(); a.GainSuper(10f); float rate = a.Super; a.GainSuper(1000f);
            bool ok = spentNow && stayed && Mathf.Abs(rate - superRate0) < .01f && a.SuperReady;
            if (ok) good++;
            rep += "\n  " + (ok ? "✓ " : "✗ ") + "Süper kullanıldı → o raunt " + (stayed ? "dolmadı" : "doldu") + ", yeni raunt dolum hızı " + rate.ToString("0.00") + " (ilk " + superRate0.ToString("0.00") + ")" + (a.SuperReady ? ", yine doldu" : ", dolmadı");
            a.GainSuper(-a.Super);
        }
        // Yerde yatan rakibe hızlı dönen tekme: düz düşüşte de, zincirle düşüp dokunulmaz olduğunda da işler; aynı düşüşte ikincisi işlemez
        var downCases = new (string, float, float)[] { ("yerde yatan rakip, 1,6 m", 1.6f, 0f), ("zincirle düşmüş (dokunulmaz), 2,4 m", 2.4f, 1.3f) };
        foreach (var c in downCases)
        {
            a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(-1.3f + c.Item2, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            TouchPad.Fake.Clear();
            yield return new WaitForSecondsRealtime(.6f);
            a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(-1.3f + c.Item2, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            yield return null;
            foe.TestFall(2.2f, c.Item3);
            float hp0 = foe.Hp, hpMid = -1f, hitAt = -1f, t0 = Time.unscaledTime; var fb = new bool[2]; bool stayedDown = true;
            while (Time.unscaledTime - t0 < 1.5f)
            {
                float t = Time.unscaledTime - t0;
                TouchPad.Fake.Clear();
                for (int k = 0; k < 2; k++) // iki kaydırma: 0–0,3 sn ve 0,7–1,0 sn
                {
                    float s0 = k * .7f;
                    if (t < s0 || t >= s0 + .3f) continue;
                    Vector2 pos = Vector2.Lerp(C(T), C(Z), Mathf.InverseLerp(s0 + .05f, s0 + .17f, t));
                    TouchPad.Fake.Add(new TouchPad.Point { Id = 80 + k, Pos = Ui.ToScreen(pos), Began = !fb[k] }); fb[k] = true;
                }
                if (hitAt < 0f && foe.Hp < hp0 - .01f) hitAt = t;
                if (t < .69f) { hpMid = foe.Hp; stayedDown &= foe.Down; }
                yield return null;
            }
            TouchPad.Fake.Clear();
            float dmg1 = hp0 - hpMid, dmg2 = hpMid - foe.Hp;
            // dokunulmazken ikinci tekme hiç işlemez; değilken her vuruş gibi yarım hasarla işler
            bool second = c.Item3 > 0f ? dmg2 < .01f : dmg2 < dmg1 * .75f;
            bool ok = hitAt > 0f && dmg1 > 5f && second && stayedDown;
            if (ok) good++;
            rep += "\n  " + (ok ? "✓ " : "✗ ") + "TEKME → ZIPLA, " + c.Item1 + " → " + (hitAt > 0f ? "vurdu (" + (hitAt * 1000).ToString("0") + " ms, " + dmg1.ToString("0.0") + " hasar)" : "VURAMADI")
                 + (dmg2 < .01f ? ", aynı düşüşte 2. tekme işlemedi" : ", 2. tekme yarım işledi (" + dmg2.ToString("0.0") + ")") + (stayedDown ? "" : ", rakip kalktı");
        }
        int total = cases.Length + slides.Length + downCases.Length + 1; // +1: süper her raunt
        Debug.Log("[CIFT] " + good + "/" + total + rep + "\n  hata=" + errors);
    }

    IEnumerator DownTest(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 0; m.tuning.winsNeeded = 9; m.StartMatch();
        var a = m.Fighters[0]; var b = m.Fighters[1];
        var botA = a.Seats[0].Input; var sa = new PadSeat(); var sb = new PadSeat(); b.Seats[0].Input = sb;
        while (!m.Fighting) yield return null;
        string rep = "";
        foreach (var d in new[] { "boş, rakip durur", "geri çek, rakip durur", "boş, bot saldırır", "geri çek, bot saldırır", "VUR bas, bot saldırır" })
        {
            bool bot = d.Contains("bot"), pull = d.StartsWith("geri"), mash = d.StartsWith("VUR");
            a.Seats[0].Input = bot ? botA : sa; sa.Bits = Pad.None;
            a.ResetFor(new Vector3(-1f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            b.ResetFor(new Vector3(.4f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            sb.Bits = Pad.Touch; sb.Stick = Vector3.zero; yield return new WaitForSecondsRealtime(.3f);
            b.TestFall(.8f);
            float t0 = Time.unscaledTime, lying = 0f, guardDown = 0f, duck = 0f, guardUp = 0f, firstUp = -1f; int falls = 0; bool wasDown = true;
            Vector3 p0 = b.transform.position; float hp = b.Hp;
            while (Time.unscaledTime - t0 < 4f)
            {
                float t = Time.unscaledTime - t0, dt = Time.unscaledDeltaTime;
                sb.Bits = Pad.Touch | (mash && ((int)(t * 8f) % 2 == 0) ? Pad.Punch : Pad.None);
                sb.Stick = pull ? (b.transform.position - a.transform.position).normalized * .9f : Vector3.zero;
                if (b.Down) { lying += dt; if (b.IsGuarding) guardDown += dt; if (!wasDown) falls++; }
                else { if (firstUp < 0f) firstUp = t; if (b.Ducking) duck += dt; if (b.IsGuarding) guardUp += dt; }
                wasDown = b.Down;
                yield return null;
            }
            Vector3 mv = b.transform.position - p0; mv.y = 0;
            rep += "\n  " + d + ": kalktı=" + firstUp.ToString("0.00") + "sn yerde=" + lying.ToString("0.00") + " tekrar düştü=" + falls + " yerdeyken gard=" + guardDown.ToString("0.00") + " ayakta eğik=" + duck.ToString("0.00") + " ayakta gard=" + guardUp.ToString("0.00") + " gitti=" + mv.magnitude.ToString("0.0") + "m hasar=" + (hp - b.Hp).ToString("0");
        }
        // Uzun bot maçı: yerde takılan, yerdeyken korunan var mı?
        foreach (var mode in new[] { GameMode.HerkesTek, GameMode.TakimDovusu })
        {
            m.mode = mode; m.people = 4; m.humans = 0; m.tuning.winsNeeded = 3; m.StartMatch();
            while (!m.Fighting) yield return null;
            var downFor = new Dictionary<Fighter, float>(); float worst = 0f; string worstWho = ""; int gd = 0, lyingUp = 0, n = 0; float tEnd = Time.unscaledTime + 120f;
            while (Time.unscaledTime < tEnd && m.Fighters.Count > 0)
            {
                foreach (var f in m.Fighters)
                {
                    if (f == null) continue;
                    float v = 0f; downFor.TryGetValue(f, out v);
                    v = f.Down ? v + Time.deltaTime : 0f; downFor[f] = v;
                    if (v > worst) { worst = v; worstWho = f.DisplayName + (f.Held ? " (tutuluyor)" : "") + (f.InSig ? " (özelde)" : ""); }
                    if (f.Down && f.IsGuarding) gd++;
                    if (!f.Down && !f.KnockedOut && f.LyingDown) lyingUp++;
                }
                n++; yield return null;
            }
            rep += "\n  " + mode + " maç: en uzun yerde=" + worst.ToString("0.0") + "sn " + worstWho + " yerdeyken gard kare=" + gd + " ayaktayken yatık=" + lyingUp + " kare=" + n;
        }
        Debug.Log("[YER]" + rep + "\n  hata=" + errors);
    }

    /// Vuran bayılmaz, yorulur; düz yumruk az, art arda özel hareket/kombo çok yorar; seri dayak yiyen yıldızlarla sallanıp yere düşer.
    IEnumerator TiredTest(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.difficulty = 0; m.tuning.winsNeeded = 9; m.StartMatch();
        var a = m.Fighters[0]; var foe = m.Fighters[1];
        var sa = new PadSeat(); a.Seats[0].Input = sa; var sf = new PadSeat(); foe.Seats[0].Input = sf;
        while (!m.Fighting) yield return null;
        string rep = ""; int good = 0, total = 0;
        void Place(float foeX) { a.ResetFor(new Vector3(-1.3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal); foe.ResetFor(new Vector3(foeX, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal); sa.Bits = sf.Bits = Pad.None; sa.Stick = sf.Stick = Vector3.zero; }
        // 1) havaya durmadan düz yumruk: geç yorulur, bırakınca toparlanır
        Place(6f); yield return new WaitForSecondsRealtime(.4f);
        float t0 = Time.unscaledTime, tiredAt = -1f, freshAt = -1f; int swings = 0; var was = new bool[4]; bool dizzy = false;
        while (Time.unscaledTime - t0 < 16f && freshAt < 0f)
        {
            float t = Time.unscaledTime - t0;
            sa.Bits = tiredAt < 0f && ((int)(t * 6f) % 2 == 0) ? Pad.Punch : Pad.None;
            for (int l = 0; l < 4; l++) { if (a.Limbs[l].Attacking && !was[l]) swings++; was[l] = a.Limbs[l].Attacking; }
            if (tiredAt < 0f && a.Tired) tiredAt = t;
            if (tiredAt >= 0f && freshAt < 0f && !a.Tired) freshAt = t;
            if (tiredAt > 0f && t - tiredAt > .6f && t - tiredAt < .62f + Time.unscaledDeltaTime) ShotAt(a, "yorgun");
            dizzy |= a.Dizzy;
            yield return null;
        }
        bool ok = tiredAt > 5f && swings >= 18 && freshAt > 0f && !dizzy; total++; if (ok) good++;
        rep += "\n  " + (ok ? "✓ " : "✗ ") + "durmadan düz yumruk → " + (tiredAt > 0f ? "yoruldu (" + tiredAt.ToString("0.0") + " sn, " + swings + " vuruş)" : "yorulmadı (" + swings + " vuruş)") + (freshAt > 0f ? ", soluklanınca " + (freshAt - tiredAt).ToString("0.0") + " sn'de toparlandı" : "") + (dizzy ? " [BAYILDI]" : "");
        // 2) art arda özel hareket / kombo: çabuk yorar
        Place(.3f); yield return new WaitForSecondsRealtime(.4f);
        Pad[] specials = { Pad.ComboPunch, Pad.SpinKick, Pad.SpinPunch, Pad.ComboKick, Pad.SpinKick, Pad.SpinPunch, Pad.SpinKick };
        t0 = Time.unscaledTime; int done = 0, tiredAfter = -1; dizzy = false;
        while (Time.unscaledTime - t0 < 9f && tiredAfter < 0)
        {
            float t = Time.unscaledTime - t0; int k = (int)(t / 1.1f);
            sa.Bits = k < specials.Length && t - k * 1.1f < .1f ? specials[k] : Pad.None;
            if (k < specials.Length) done = Mathf.Max(done, k + 1);
            if (a.Tired) tiredAfter = done;
            dizzy |= a.Dizzy;
            foe.TrainHeal();
            yield return null;
        }
        ok = tiredAfter > 0 && tiredAfter <= 5 && !dizzy; total++; if (ok) good++;
        rep += "\n  " + (ok ? "✓ " : "✗ ") + "art arda kombo/dönen hareket → " + (tiredAfter > 0 ? tiredAfter + ". harekette yoruldu" : "YORULMADI") + (dizzy ? " [BAYILDI]" : "");
        // 3) gard alan rakibe vurunca (YEMEZLER): vuran bayılmaz, sendeler, nefesi gider
        Place(-.1f); yield return new WaitForSecondsRealtime(.5f);
        t0 = Time.unscaledTime; float st0 = a.Stamina, stMin = a.Stamina; bool parried = false; dizzy = false; System.Action<string> pop = s => { if (s == "YEMEZLER!") parried = true; };
        m.PopupShown += pop;
        while (Time.unscaledTime - t0 < 1.5f)
        {
            float t = Time.unscaledTime - t0;
            sa.Bits = t > .2f && t < .28f ? Pad.Punch : Pad.None;
            sf.Bits = a.Limbs[0].Attacking || a.Limbs[1].Attacking || t > .3f ? Pad.Guard : Pad.None; // vuruş başlayınca gard
            stMin = Mathf.Min(stMin, a.Stamina); dizzy |= a.Dizzy;
            yield return null;
        }
        m.PopupShown -= pop;
        ok = parried && !dizzy && st0 - stMin >= 20f; total++; if (ok) good++;
        rep += "\n  " + (ok ? "✓ " : "✗ ") + "gard alan rakibe vurdu → " + (parried ? "YEMEZLER" : "karşılanmadı") + ", vuran " + (dizzy ? "BAYILDI" : "bayılmadı") + ", nefesi " + (st0 - stMin).ToString("0") + " gitti";
        // 4) seri dayak: 3. isabette yıldızlarla sallanır, vurmayı bıraksan da yere düşer
        Place(-.15f); yield return new WaitForSecondsRealtime(.4f);
        t0 = Time.unscaledTime; int hits = 0, reelHit = -1; float hp = foe.Hp, reelAt = -1f, downAt = -1f; bool shot = false;
        while (Time.unscaledTime - t0 < 6f && downAt < 0f)
        {
            float t = Time.unscaledTime - t0;
            sa.Bits = reelHit < 0 && ((int)(t * 6f) % 2 == 0) ? Pad.Punch : Pad.None; // sallanınca vurmayı bırak
            Vector3 d = foe.transform.position - a.transform.position; d.y = 0;
            sa.Stick = reelHit < 0 && d.magnitude > 1.6f ? d.normalized : Vector3.zero;
            if (foe.Hp < hp - .01f) { hits++; hp = foe.Hp; }
            if (foe.Reeling && reelHit < 0) { reelHit = hits; reelAt = t; }
            if (reelAt > 0f && !shot && t - reelAt > .25f) { shot = true; ShotAt(foe, "sersem"); }
            if (foe.Down && downAt < 0f) downAt = t;
            yield return null;
        }
        if (downAt > 0f) { yield return new WaitForSecondsRealtime(.3f); ShotAt(foe, "yerde_yildiz"); }
        sa.Bits = Pad.None; sa.Stick = Vector3.zero;
        ok = reelHit == m.tuning.chainMax && downAt > reelAt && hits == reelHit; total++; if (ok) good++;
        rep += "\n  " + (ok ? "✓ " : "✗ ") + "seri dayak → " + (reelHit > 0 ? reelHit + ". isabette yıldızlarla sallandı" : "SALLANMADI") + ", " + (downAt > 0f ? (downAt - reelAt).ToString("0.0") + " sn sonra kendiliğinden yere düştü" : "düşmedi") + " · toplam " + hits + " isabet";
        // 5) gard alana dönen yumruk: vuran açık verir: sersemlemez, düşmez, yorulur, bir süre korunamaz
        Place(-.1f); yield return new WaitForSecondsRealtime(.5f);
        t0 = Time.unscaledTime; float openAt = -1f; bool guardedOpen = false, fell = false; dizzy = false; bool tiredOpen = false;
        sf.Bits = Pad.Guard;
        while (Time.unscaledTime - t0 < 2.5f)
        {
            float t = Time.unscaledTime - t0;
            sa.Bits = t > .3f && t < .38f ? Pad.SpinPunch : openAt > 0f ? Pad.Guard : Pad.None; // açık verince gard almaya çalışır
            if (a.Exposed && openAt < 0f) openAt = t;
            if (openAt > 0f && a.Exposed) { guardedOpen |= a.IsGuarding; tiredOpen |= a.Tired; dizzy |= a.Dizzy; fell |= a.Down; }
            yield return null;
        }
        sa.Bits = sf.Bits = Pad.None;
        ok = openAt > 0f && !guardedOpen && !dizzy && !fell && tiredOpen; total++; if (ok) good++;
        rep += "\n  " + (ok ? "✓ " : "✗ ") + "gard alana dönen yumruk → " + (openAt > 0f ? "AÇIK VERDİ" : "açık vermedi") + ", " + (tiredOpen ? "yoruldu" : "yorulmadı") + ", " + (guardedOpen ? "GARD ALABİLDİ" : "korunamadı") + (dizzy ? " [SERSEMLEDİ]" : "") + (fell ? " [DÜŞTÜ]" : "");
        // 6) eğitimdeki gibi: kum torbası kombo yapar, gard alan karşılar, açık veren torbaya vurur
        Place(.2f); yield return new WaitForSecondsRealtime(.5f);
        var dummy = new DummySeat(); foe.Seats[0].Input = dummy; DummySeat.Combo = true;
        t0 = Time.unscaledTime; openAt = -1f; dizzy = fell = false; float hp0 = a.Hp, foeHp = foe.Hp, punishAt = -1f; bool comboSeen = false;
        while (Time.unscaledTime - t0 < 5f && punishAt < 0f)
        {
            float t = Time.unscaledTime - t0;
            comboSeen |= foe.InStyle;
            if (foe.Exposed && openAt < 0f) openAt = t;
            sa.Bits = openAt < 0f ? Pad.Guard : ((int)(t * 6f) % 2 == 0 ? Pad.Punch : Pad.None);
            Vector3 d = foe.transform.position - a.transform.position; d.y = 0;
            sa.Stick = openAt > 0f && d.magnitude > 1.5f ? d.normalized : Vector3.zero;
            if (openAt > 0f && punishAt < 0f) { dizzy |= foe.Dizzy; fell |= foe.Down; }
            if (openAt > 0f && foe.Exposed && foe.Hp < foeHp - .01f) punishAt = t;
            foeHp = foe.Hp;
            yield return null;
        }
        DummySeat.Combo = false; foe.Seats[0].Input = sf; sa.Bits = Pad.None; sa.Stick = Vector3.zero;
        ok = comboSeen && openAt > 0f && punishAt > 0f && !dizzy && !fell && hp0 - a.Hp < 6f; total++; if (ok) good++;
        rep += "\n  " + (ok ? "✓ " : "✗ ") + "eğitim: torba kombo yaptı" + (comboSeen ? "" : " [YAPMADI]") + " → gard " + (openAt > 0f ? "karşıladı, torba AÇIK VERDİ" : "KARŞILAYAMADI") + ", " + (punishAt > 0f ? "açıkken vuruldu (" + (punishAt - openAt).ToString("0.0") + " sn)" : "vurulamadı") + ", gard alan " + (hp0 - a.Hp).ToString("0.0") + " can kaybetti" + (dizzy ? " [SERSEMLEDİ]" : "") + (fell ? " [DÜŞTÜ]" : "");
        Debug.Log("[YORGUN] " + good + "/" + total + rep + "\n  hata=" + errors);
    }

    class PadSeat : ISeatInput
    {
        public Pad Bits; public Vector3 Stick; public readonly ComboDriver Combo = new ComboDriver();
        public SeatIntent Read(Fighter b, Seat s) { var i = new SeatIntent { Stick = Stick }; Combo.Apply(ref i, b, Bits); return i; }
    }

    /// Klavye düzeni: ayrı uzuv tuşları, doğrudan özel vuruşlar, kayan parmaklı kombolar.
    IEnumerator Keys(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 0; m.StartMatch();
        var a = m.Fighters[0]; var foe = m.Fighters[1];
        var seat = new PadSeat(); a.Seats[0].Input = seat; foe.Seats[0].Input = new ScriptSeat();
        while (!m.Fighting) yield return null;
        var cases = new (string, Pad[], int, Move)[]
        {
            ("sol yumruk", new[] { Pad.LeftArm }, 0, Move.Yumruk), ("sağ yumruk", new[] { Pad.RightArm }, 1, Move.Yumruk),
            ("sol tekme", new[] { Pad.LeftLeg }, 2, Move.Tekme), ("sağ tekme", new[] { Pad.RightLeg }, 3, Move.Tekme),
            ("Q", new[] { Pad.SpinPunch }, -1, Move.DonenYumruk), ("W", new[] { Pad.SpinKick }, -1, Move.DonenTekme), ("E", new[] { Pad.Trip }, -1, Move.Celme),
            ("sol-sağ-sol yumruk", new[] { Pad.LeftArm, Pad.RightArm, Pad.LeftArm }, 0, Move.Yumruk),
            ("sol-sağ yumruk-sağ tekme", new[] { Pad.LeftArm, Pad.RightArm, Pad.RightLeg }, 3, Move.DonenTekme),
            ("sol-sağ tekme", new[] { Pad.LeftLeg, Pad.RightLeg }, 3, Move.Tekme), ("tekme-tekme-yumruk", new[] { Pad.LeftLeg, Pad.RightLeg, Pad.LeftArm }, 0, Move.KocaYumruk),
            ("eğil-yumruk", new[] { Pad.Duck, Pad.RightArm }, 1, Move.KocaYumruk),
        };
        string rep = ""; int good = 0;
        foreach (var c in cases)
        {
            a.ResetFor(new Vector3(-1f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(.6f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            seat.Bits = Pad.None;
            yield return new WaitForSecondsRealtime(.75f);
            bool ok = false; float t0 = Time.unscaledTime, step = .16f, hold = .2f;
            while (Time.unscaledTime - t0 < c.Item2.Length * step + 1.5f)
            {
                float t = Time.unscaledTime - t0; Pad p = Pad.None;
                for (int n = 0; n < c.Item2.Length; n++)
                {
                    float to = n * step + hold;
                    for (int q = n + 1; q < c.Item2.Length; q++) if ((c.Item2[q] & c.Item2[n]) != 0 && (c.Item2[n] & Pad.Guard) == 0) to = Mathf.Min(to, q * step - .04f);
                    if (t >= n * step && t <= to) p |= c.Item2[n]; // sonraki tuş 40 ms üst üste
                }
                seat.Bits = p;
                for (int l = 0; l < 4; l++) if (a.Limbs[l].Attacking && a.Limbs[l].Move == c.Item4 && (c.Item3 < 0 || c.Item3 == l)) ok = true;
                yield return null;
            }
            if (ok) good++; else rep += c.Item1 + " ✗  ";
        }
        a.ResetFor(new Vector3(-3f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
        yield return new WaitForSecondsRealtime(.6f);
        bool guard = false, dodge = false; float e = Time.unscaledTime + .4f;
        while (Time.unscaledTime < e) { seat.Bits = Pad.Guard; guard |= a.IsGuarding; yield return null; }
        seat.Bits = Pad.None; yield return null; e = Time.unscaledTime + .3f;
        while (Time.unscaledTime < e) { seat.Bits = Pad.Dodge; seat.Stick = Vector3.right; dodge |= a.Dodging; yield return null; }
        seat.Bits = Pad.None; seat.Stick = Vector3.zero;
        m.hideHud = true; GameCamera.Override = true;
        for (int q = 0; q < 2; q++)
        {
            a.ResetFor(new Vector3(-1.1f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(.9f, .95f, 0), Quaternion.Euler(0, 200, 0), Twist.Normal);
            GameCamera.OverridePos = new Vector3(0, 2.2f, -5f); GameCamera.OverrideRot = Quaternion.LookRotation(new Vector3(0, .5f, 0) - GameCamera.OverridePos);
            yield return new WaitForSecondsRealtime(.8f);
            if (q == 0) { foe.Slip(); yield return new WaitForSecondsRealtime(.5f); Shot("yere_dusme"); }
            else { m.tuning.winsNeeded = 9; foe.SuperHit(a, 99999f, new Vector3(1.5f, 2f, 0), 0f); yield return new WaitForSecondsRealtime(2.2f); Shot("nakavt"); }
            yield return new WaitForSecondsRealtime(.4f);
        }
        m.tuning.winsNeeded = 1;
        m.hideHud = false; GameCamera.Override = false;
        Debug.Log("[KLAVYE] " + good + "/" + cases.Length + " " + rep + "gard=" + guard + " kaçma=" + dodge);
    }

    IEnumerator UnionTest(MatchManager m)
    {
        MatchManager.ForceLooks = new[] { 12, 3, 0, 5, 8, 13 };
        m.mode = GameMode.TakimDovusu; m.people = 6; m.humans = 0; m.StartMatch(); // 3v3
        MatchManager.ForceLooks = null;
        foreach (var f in m.Fighters) f.Seats[0].Input = new ScriptSeat();
        var s1 = new SuperSeat(); var s2 = new SuperSeat();
        var a = m.Fighters[0]; var b = m.Fighters[2];
        a.Seats[0].Input = s1; b.Seats[0].Input = s2;
        while (!m.Fighting) yield return null;
        yield return new WaitForSecondsRealtime(.4f);
        a.GainSuper(200f * 4f); b.GainSuper(70f * 4f);
        var hp = new Dictionary<Fighter, float>(); foreach (var f in m.Fighters) hp[f] = f.Hp;
        s1.Go = true; yield return new WaitForSecondsRealtime(.35f); s2.Press();
        bool busy = false; int sh = 0; float t0 = Time.unscaledTime;
        while (Time.unscaledTime - t0 < 11f && !(busy && !m.UnionBusy)) { busy |= m.UnionBusy; if (m.UnionBusy && sh < 5 && Time.unscaledTime - t0 > .25f + sh * .45f) Shot("ortak_" + sh++); yield return null; }
        int hit = 0; foreach (var f in m.Fighters) if (f.Team == 1 && f.Hp < hp[f] - 1f) hit++;
        bool mates = true; foreach (var f in m.Fighters) if (f.Team == 0 && f.Hp < hp[f] - .1f && f != a && f != b) mates = false;
        Debug.Log("[ORTAK] başladı=" + busy + " vurulan rakip=" + hit + "/3 takım arkadaşı zarar görmedi=" + mates + " bitti=" + !m.UnionBusy + " serbest=" + (!a.InSig && !b.InSig) + " süper harcandı=" + (b.Super < 50f));
        // Nakavt hareketsizliği
        var v = m.Fighters[1]; v.SuperHit(a, 99999f, new Vector3(2f, 3f, 0), 0f);
        yield return new WaitForSecondsRealtime(6f);
        Vector3 p0 = v.transform.position; Quaternion q0 = v.transform.rotation; float mv = 0f, rt = 0f; t0 = Time.unscaledTime;
        m.hideHud = true; GameCamera.Override = true; Vector3 look = v.transform.position;
        GameCamera.OverridePos = look + new Vector3(0, 3.6f, -3.2f); GameCamera.OverrideRot = Quaternion.LookRotation(look - GameCamera.OverridePos);
        while (Time.unscaledTime - t0 < 1.2f) { mv = Mathf.Max(mv, (v.transform.position - p0).magnitude); rt = Mathf.Max(rt, Quaternion.Angle(v.transform.rotation, q0)); yield return null; }
        Shot("olu_yuz"); yield return new WaitForSecondsRealtime(.4f);
        m.hideHud = false; GameCamera.Override = false;
        Debug.Log("[NAKAVT] oynama=" + (mv * 100f).ToString("0.0") + "cm dönme=" + rt.ToString("0.0") + "°");
        m.ToMenu();
    }

    /// Botlu maçlarda raunt başına süper sayısı; herkesin barı hep dolu.
    IEnumerator SuperCount(MatchManager m)
    {
        MatchManager.TestSpeed = 2f; m.tuning.winsNeeded = 3; string rep = ""; bool ok = true; int rounds = 0;
        foreach (var (gm, n, df) in new[] { (GameMode.TakimDovusu, 8, 2), (GameMode.TakimDovusu, 4, 1), (GameMode.TakimDovusu, 5, 2), (GameMode.HerkesTek, 5, 2), (GameMode.HerkesTek, 2, 2) })
        {
            m.mode = gm; m.people = n; m.humans = 0; m.difficulty = df; m.StartMatch();
            int round = 0, max = 0; float t0 = Time.unscaledTime; string per = "";
            while (m.State != MatchManager.Phase.MatchEnd && Time.unscaledTime - t0 < 420f)
            {
                if (m.Round != round) { if (round > 0) per += max + " "; round = m.Round; max = 0; rounds++; }
                max = Mathf.Max(max, m.SupersThisRound); if (m.SupersThisRound > m.Fighters.Count) ok = false;
                if (m.Fighting) foreach (var f in m.Fighters) if (!f.KnockedOut) f.GainSuper(300f * 4f);
                yield return null;
            }
            rep += "\n  " + gm + " " + n + " kişi: raunt başına süper " + per + max + " bitti=" + (m.State == MatchManager.Phase.MatchEnd) + " süre=" + (Time.unscaledTime - t0).ToString("0");
        }
        Debug.Log("[SUPERSAY] hepsi en çok 1=" + ok + " raunt=" + rounds + " hata=" + errors + rep);
    }

    /// Vuruş x savunma tablosu + raunt başına tek süper.
    IEnumerator DefenseTest(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 0; m.tuning.winsNeeded = 9; MatchManager.ForceLooks = new[] { 3, 3 }; m.StartMatch();
        var a = m.Fighters[0]; var b = m.Fighters[1];
        var sa = new PadSeat(); var sb = new PadSeat(); a.Seats[0].Input = sa; b.Seats[0].Input = sb;
        while (!m.Fighting) yield return null;
        var hits = new[] { ("yumruk", Pad.Punch), ("tekme", Pad.Kick), ("çelme", Pad.Trip), ("tut", Pad.Dive) };
        string rep = "";
        foreach (var h in hits)
        {
            rep += "\n  " + h.Item1 + ":";
            foreach (var d in new[] { "ayakta", "korun", "geri", "eğil", "kaç" })
            {
                a.ResetFor(new Vector3(-.8f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal); b.ResetFor(new Vector3(.7f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
                sa.Bits = sb.Bits = Pad.None; sb.Stick = Vector3.zero; yield return new WaitForSecondsRealtime(.5f);
                float hp = b.Hp, t0 = Time.unscaledTime, g0 = b.Guard; bool down = false, dizzyA = false, stunA = false;
                while (Time.unscaledTime - t0 < 1.3f)
                {
                    float t = Time.unscaledTime - t0;
                    sa.Bits = t > .35f && t < .42f ? h.Item2 : Pad.None;
                    sb.Bits = d == "korun" ? Pad.Guard : d == "eğil" ? Pad.Duck : d == "kaç" && t > .46f && t < .5f ? Pad.Dodge : Pad.None;
                    sb.Stick = d == "geri" ? Vector3.right * .6f : d == "kaç" ? Vector3.forward : Vector3.zero;
                    if (d == "kaç" && t < .4f) sb.Stick = Vector3.zero;
                    down |= b.Down; dizzyA |= a.Dizzy; stunA |= a.Stunned;
                    yield return null;
                }
                rep += "  " + d + " " + (hp - b.Hp).ToString("0.0") + (down ? " yere" : "") + (dizzyA ? " savuşturdu" : "") + (stunA ? " tuttu" : "") + (b.Guard < g0 - .1f ? " blok" : "");
            }
        }
        a.ResetFor(new Vector3(-.8f, .95f, 0), Quaternion.identity, Twist.Normal); sa.Bits = sb.Bits = Pad.None; sb.Stick = Vector3.zero;
        a.GainSuper(300f * 4f); yield return null; sa.Bits = Pad.Super; yield return null; yield return null; sa.Bits = Pad.None;
        yield return new WaitForSecondsRealtime(6f); a.GainSuper(300f * 4f);
        // Süperden korunma + rauntta tek süper
        string sup = "";
        foreach (var guardIt in new[] { false, true })
        {
            m.StartMatch(); a = m.Fighters[0]; b = m.Fighters[1]; sa = new PadSeat(); sb = new PadSeat(); a.Seats[0].Input = sa; b.Seats[0].Input = sb;
            while (!m.Fighting) yield return null;
            yield return new WaitForSecondsRealtime(.4f);
            a.GainSuper(300f * 4f); b.GainSuper(300f * 4f); float h0 = b.Hp; yield return null;
            sa.Bits = Pad.Super; yield return null; yield return null; sa.Bits = Pad.None;
            float ts = Time.unscaledTime; while (Time.unscaledTime - ts < 6f) { sb.Bits = guardIt && Time.unscaledTime - ts > .4f && Time.unscaledTime - ts < .6f ? Pad.Guard : Pad.None; yield return null; }
            float took = h0 - b.Hp, ha = a.Hp;
            sb.Bits = Pad.Super; yield return null; yield return null; sb.Bits = Pad.None; yield return new WaitForSecondsRealtime(1f);
            sup += (guardIt ? " korunarak " : " korunmadan ") + took.ToString("0") + " | ikinci süper başladı=" + m.SuperBusy + " hak kapalı=" + b.SuperSpent;
        }
        // Kilitleme: duran rakibe aralıksız yumruk
        m.StartMatch(); a = m.Fighters[0]; b = m.Fighters[1]; sa = new PadSeat(); sb = new PadSeat(); a.Seats[0].Input = sa; b.Seats[0].Input = sb;
        while (!m.Fighting) yield return null;
        int run = 0, maxRun = 0; float lh = b.Hp, lt = -9f; float tl = Time.unscaledTime; int fr = 0;
        while (Time.unscaledTime - tl < 10f) { fr++; sa.Bits = fr % 10 < 4 ? (fr / 10 % 2 == 0 ? Pad.LeftLeg : Pad.RightLeg) : Pad.None; sa.Stick = Vector3.right; if (b.Hp < lh - .5f) { run = Time.time - lt < .75f ? run + 1 : 1; lt = Time.time; maxRun = Mathf.Max(maxRun, run); lh = b.Hp; } yield return null; }
        rep += "\n  süper:" + sup + "\n  en uzun tekme zinciri=" + maxRun + " zaman ölçeği=" + Time.timeScale.ToString("0.00");
        Debug.Log("[SAVUNMA]" + rep + "\n  süper harcandı=" + a.SuperSpent + " yeniden doldu mu=" + a.Super.ToString("0") + " hata=" + errors);
    }

    /// Ortak süper çiftleri: her karakter bir kez, rakipler bot.
    IEnumerator UnionAll(MatchManager m)
    {
        int good = 0; string rep = "";
        var pairs = new[] { (0, 15), (1, 14), (2, 5), (3, 9), (4, 8), (6, 12), (7, 13), (10, 11) };
        foreach (var pr in pairs)
        {
            MatchManager.ForceLooks = new[] { pr.Item1, 3, pr.Item2, 5, 8, 13, 6, 2 };
            m.mode = GameMode.TakimDovusu; m.people = 8; m.humans = 0; m.difficulty = 1; m.tuning.winsNeeded = 9; m.StartMatch();
            MatchManager.ForceLooks = null;
            var a = m.Fighters[0]; var b = m.Fighters[2];
            var s1 = new SuperSeat(); var s2 = new SuperSeat();
            for (int i = 0; i < 8; i++) if (i % 2 == 0) m.Fighters[i].Seats[0].Input = new ScriptSeat();
            a.Seats[0].Input = s1; b.Seats[0].Input = s2;
            while (!m.Fighting) yield return null;
            yield return new WaitForSecondsRealtime(.6f);
            var hp = new Dictionary<Fighter, float>(); foreach (var f in m.Fighters) hp[f] = f.Hp;
            a.GainSuper(300f * 4f); b.GainSuper(300f * 4f); yield return null;
            s1.Go = true; yield return new WaitForSecondsRealtime(.3f); s2.Press();
            bool busy = false; float t0 = Time.unscaledTime, t1 = 0f, nx = 1.55f; int sh = 0;
            while (Time.unscaledTime - t0 < 10f && (!busy || m.UnionBusy))
            {
                busy |= m.UnionBusy; t1 = Time.unscaledTime - t0;
                if (t1 > nx && sh < 14) { Shot("ortak_" + pr.Item1 + "_" + pr.Item2 + "_" + (sh++).ToString("00")); nx += .33f; }
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.5f);
            int hit = 0; string dm = ""; foreach (var f in m.Fighters) if (f.Team == 1) { float d = hp[f] - f.Hp; if (d > 15f) hit++; dm += d.ToString("0") + " "; }
            float hurt = 0f; foreach (var f in m.Fighters) if (f.Team == 0) hurt += Mathf.Max(0f, hp[f] - f.Hp);
            bool ok = busy && hit == 4 && !a.Staged && !b.Staged && Mathf.Abs(a.transform.localScale.x - 1f) < .01f && Mathf.Abs(b.transform.localScale.x - 1f) < .01f && a.transform.position.y < 4f && b.transform.position.y < 4f;
            if (ok) good++;
            rep += "\n  " + a.Kit.Name + "+" + b.Kit.Name + (ok ? " ✓" : " ✗") + " süre " + t1.ToString("0.0") + " hasar " + dm + "| bizim " + hurt.ToString("0");
        }
        Debug.Log("[ORTAKLAR] " + good + "/" + pairs.Length + " hata=" + errors + rep);
        m.ToMenu();
    }

    /// Dalış ve 16 özel vuruş: isabet, hasar, sonunda iki taraf da serbest mi?
    IEnumerator Sigs(MatchManager m)
    {
        int good = 0; string rep = "";
        for (int k = -1; k < CharacterKit.Count; k++)
        {
            MatchManager.ForceLooks = new[] { Mathf.Max(k, 0), 7 };
            m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 0; m.StartMatch();
            MatchManager.ForceLooks = null;
            var a = m.Fighters[0]; var foe = m.Fighters[1];
            var seat = new PadSeat(); a.Seats[0].Input = seat; foe.Seats[0].Input = new ScriptSeat();
            while (!m.Fighting) yield return null;
            m.hideHud = true; GameCamera.Override = true;
            GameCamera.OverridePos = new Vector3(0, 2.6f, -5.6f); GameCamera.OverrideRot = Quaternion.LookRotation(new Vector3(0, .6f, 0) - GameCamera.OverridePos);
            a.ResetFor(new Vector3(-1.2f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            foe.ResetFor(new Vector3(.9f, .95f, 0), Quaternion.Euler(0, -90, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(.4f);
            float hp = foe.Hp; bool used = false, held = false, down = false; float t0 = Time.unscaledTime;
            int sh = 0; while (Time.unscaledTime - t0 < 7.4f)
            {
                float t = Time.unscaledTime - t0;
                seat.Stick = Vector3.ClampMagnitude(foe.transform.position - a.transform.position, 1f) * (a.Pose == SigPose.Binis ? 1f : 0f); seat.Stick.y = 0;
                if (a.InSig && sh < 4 && t > .15f + sh * .38f) { Shot("sig_" + (k + 1).ToString("00") + "_" + sh); sh++; }
                seat.Bits = t < .1f ? (k < 0 ? Pad.Dive : Pad.Sig) : Pad.None;
                used |= a.InSig; held |= foe.Held; down |= foe.Down;
                yield return null;
            }
            bool free = !a.InSig && !foe.Held && (!foe.Down || foe.KnockedOut) && foe.transform.position.y > .3f;
            bool ok = used && foe.Hp < hp && free; if (ok) good++;
            rep += (k < 0 ? "DALIŞ" : SigMove.All[k].Name) + " " + (hp - foe.Hp).ToString("0") + (held ? " tuttu" : "") + (down ? " yere" : "") + (ok ? "" : " ✗(kullan=" + used + " serbest=" + free + ")") + " | ";
            m.hideHud = false; GameCamera.Override = false;
        }
        Debug.Log("[OZEL] " + good + "/" + (CharacterKit.Count + 1) + "  " + rep);
        m.ToMenu();
    }

    /// Her karakterin süperini üç hedefe karşı bir kez dener.
    IEnumerator Supers(MatchManager m)
    {
        for (int k = 0; k < CharacterKit.Count; k++)
        {
            MatchManager.ForceLooks = new[] { k, 7, 3, 4 };
            m.mode = GameMode.HerkesTek; m.people = 4; m.humans = 0; m.StartMatch();
            MatchManager.ForceLooks = null;
            foreach (var f in m.Fighters) f.Seats[0].Input = new ScriptSeat();
            var sup = new SuperSeat(); m.Fighters[0].Seats[0].Input = sup;
            while (!m.Fighting) yield return null;
            var a = m.Fighters[0];
            a.ResetFor(new Vector3(-1.2f, .95f, 0), Quaternion.Euler(0, 90, 0), Twist.Normal);
            m.Fighters[1].ResetFor(new Vector3(1.1f, .95f, .3f), Quaternion.Euler(0, -90, 0), Twist.Normal);
            m.Fighters[2].ResetFor(new Vector3(.3f, .95f, 2f), Quaternion.Euler(0, 180, 0), Twist.Normal);
            m.Fighters[3].ResetFor(new Vector3(0, .95f, -2f), Quaternion.Euler(0, 0, 0), Twist.Normal);
            yield return new WaitForSecondsRealtime(.3f);
            m.hideHud = false;
            var hp0 = new Dictionary<Fighter, float>(); foreach (var f in m.Fighters) hp0[f] = f.Hp;
            a.GainSuper(200f * 4f); sup.Go = true;
            float t0 = Time.unscaledTime; int sh = 0; bool started = false;
            while (Time.unscaledTime - t0 < 8f)
            {
                started |= m.SuperBusy;
                if (started && Time.unscaledTime - t0 > .45f + sh * .42f && sh < 9) Shot("super_" + k.ToString("00") + "_" + sh++);
                if (started && !m.SuperBusy && sh >= 4) break;
                yield return null;
            }
            float took = Time.unscaledTime - t0;
            yield return new WaitForSecondsRealtime(.25f); Shot("super_" + k.ToString("00") + "_son"); yield return new WaitForSecondsRealtime(1.2f);
            string rep = ""; int bad = 0; float tot = 0f;
            foreach (var f in m.Fighters) { if (f != a) { rep += " " + (hp0[f] - f.Hp).ToString("0"); tot += hp0[f] - f.Hp; } if (f.Staged || f.Gesture != 0 || f.Flat || f.Body.isKinematic && !f.KnockedOut || !f.GetComponent<Collider>().enabled || f.transform.localScale.x != 1f) bad++; }
            Debug.Log("[SUPER] " + a.DisplayName + " / " + a.Kit.SuperName + " toplam=" + tot.ToString("0") + " (" + rep.Trim() + ") süre=" + took.ToString("0.0") + " takılı=" + bad + " eşya=" + FindObjectsByType<SigProp>(FindObjectsSortMode.None).Length + " hata=" + errors);
        }
        m.ToMenu();
    }

    class SuperSeat : ISeatInput
    {
        public bool Go; bool once;
        public void Press() { once = true; }
        public SeatIntent Read(Fighter b, Seat s) { var i = new SeatIntent { Super = Go || once }; once = false; if (b.Super < 99f) Go = false; return i; }
    }

    IEnumerator LineUp(MatchManager m)
    {
        m.mode = GameMode.HerkesTek; m.people = 8; m.humans = 0;
        m.hideHud = true;
        m.StartMatch();
        m.Fighters.Sort((a, b) => System.Array.IndexOf(CharacterKit.All, a.Kit).CompareTo(System.Array.IndexOf(CharacterKit.All, b.Kit)));
        for (int i = 0; i < 8; i++)
            m.Fighters[i].ResetFor(new Vector3(-3.6f + (i % 4) * 2.4f, .95f, i < 4 ? 1.4f : -1.2f), Quaternion.Euler(0, 180, 0), Twist.Normal);
        GameCamera.Override = true;
        Vector3[] at = { new Vector3(0, 4.2f, -9.5f), new Vector3(0, 2.1f, -5.2f), new Vector3(0, 2.3f, -3.1f) };
        for (int k = 0; k < 3; k++)
        {
            GameCamera.OverridePos = k == 0 ? at[0] : new Vector3(k == 1 ? -2.4f : 2.4f, 2.6f, -5.2f);
            GameCamera.OverrideRot = Quaternion.LookRotation(new Vector3(k == 0 ? 0 : k == 1 ? -2.4f : 2.4f, k == 0 ? .9f : 1f, 0.2f) - GameCamera.OverridePos);
            yield return new WaitForSecondsRealtime(.45f);
            Shot("kadro_" + k);
            yield return new WaitForSecondsRealtime(.25f);
        }
        GameCamera.Override = false;
        m.hideHud = false;
    }

    int heavyShots; float nextHeavy;
    IEnumerator Late(string n) { yield return null; yield return null; yield return null; Shot(n); }

    /// Puan/kilit: menüde kilitli karakter, maç sonunda puan ve açılan ödül.
    IEnumerator LockTest(MatchManager m)
    {
        int keep = Progress.Points;
        Progress.Set(100);
        string rep = "baş: 16 açık=" + Progress.KitOpen(15) + " 16 açık=" + Progress.KitOpen(16);
        m.picks[0] = 17; yield return new WaitForSecondsRealtime(1.5f); Shot("kilit_menu");
        m.picks[0] = 16; yield return new WaitForSecondsRealtime(.5f);
        m.mode = GameMode.HerkesTek; m.people = 2; m.humans = 1; m.tuning.roundSeconds = 8f; m.tuning.winsNeeded = 1;
        m.StartMatch(false);
        rep += " | maç başladı mı (kilitli seçim)=" + (m.State != MatchManager.Phase.Menu);
        float t0 = Time.unscaledTime;
        while (m.State != MatchManager.Phase.MatchEnd && Time.unscaledTime - t0 < 60f) yield return null;
        yield return new WaitForSecondsRealtime(1f); Shot("kilit_mac_sonu");
        rep += " | bitti=" + (m.State == MatchManager.Phase.MatchEnd) + " kazanç=" + Progress.LastGain + " toplam=" + Progress.Points + " açılan=" + string.Join(",", Progress.LastOpened.ConvertAll(r => r.Name)) + " 16 açık=" + Progress.KitOpen(16);
        m.ToMenu(); Progress.Set(2000); m.picks[0] = 18; yield return new WaitForSecondsRealtime(1.5f); Shot("kilit_hepsi_acik");
        m.picks[0] = 16; m.StartMatch(false); yield return new WaitForSecondsRealtime(4f); Shot("kilit_susler");
        Debug.Log("[KILIT] " + rep);
        m.ToMenu(); Progress.Set(keep);
    }

    static void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(outDir, n + ".png"));
    /// Ekran yokken (batchmode) bir dövüşçüye yakın kameradan resim çizer.
    /// "YYTTT" → "YT": art arda aynı harfleri tek harfe indirir (kombo sırası).
    static string Squash(string s) { var sb = new System.Text.StringBuilder(); foreach (char ch in s) if (sb.Length == 0 || sb[sb.Length - 1] != ch) sb.Append(ch); return sb.ToString(); }

    static void ShotAt(Fighter f, string n)
    {
        var go = new GameObject("TestKamera"); var cam = go.AddComponent<Camera>();
        Vector3 at = f.transform.position + Vector3.up * .5f;
        go.transform.position = at + new Vector3(1.6f, 1.1f, -3.4f); go.transform.LookAt(at);
        cam.fieldOfView = 45f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.15f, .12f, .2f);
        var rt = new RenderTexture(960, 720, 24); cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(960, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(outDir, n + ".png"), tex.EncodeToPNG());
        cam.targetTexture = null; rt.Release(); Object.Destroy(tex); Object.Destroy(go);
    }

    /// Süper dolum hızı: doğal bot maçlarında kişi başı maçta kaç kez dolduğu.
    IEnumerator SuperFill(MatchManager m)
    {
        MatchManager.TestSpeed = 2f; string rep = "";
        int fi = System.Array.IndexOf(BoksArgs.All, "-dolum"); if (fi >= 0) Fighter.SuperFill = float.Parse(BoksArgs.All[fi + 1], System.Globalization.CultureInfo.InvariantCulture);
        rep += " oran=" + Fighter.SuperFill;
        foreach (var (gm, n) in new[] { (GameMode.TakimDovusu, 4), (GameMode.HerkesTek, 4), (GameMode.TakimDovusu, 6), (GameMode.HerkesTek, 2) })
        {
            m.mode = gm; m.people = n; m.humans = 0; m.difficulty = 1; m.StartMatch();
            var fills = new System.Collections.Generic.Dictionary<Fighter, int>(); var was = new System.Collections.Generic.Dictionary<Fighter, bool>();
            float t0 = Time.unscaledTime; int rounds = 0, round = 0;
            while (m.State != MatchManager.Phase.MatchEnd && Time.unscaledTime - t0 < 400f)
            {
                if (m.Round != round) { round = m.Round; rounds++; }
                foreach (var f in m.Fighters)
                {
                    bool full = f.Super >= 100f; was.TryGetValue(f, out bool w);
                    if (full && !w) { fills.TryGetValue(f, out int c); fills[f] = c + 1; }
                    was[f] = full;
                }
                yield return null;
            }
            int tot = 0, mx = 0; foreach (var v in fills.Values) { tot += v; mx = Mathf.Max(mx, v); }
            rep += "\n  " + gm + " " + n + " kişi: raunt=" + rounds + " kişi başı dolum=" + ((float)tot / n).ToString("0.00") + " en çok=" + mx + " süre=" + (Time.unscaledTime - t0).ToString("0") + "sn";
        }
        Debug.Log("[DOLUM] hata=" + errors + rep);
    }

    /// Dil testi: menünün bütün sekmelerini gezip ekran görüntüsü alır.
    IEnumerator MenuTour(MatchManager m)
    {
        yield return new WaitForSecondsRealtime(2.5f);
        var hud = FindFirstObjectByType<Hud>();
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hubF = typeof(Hud).GetField("hub", bf); var shopF = typeof(Hud).GetField("shopTab", bf);
        for (int t = 0; t < 4; t++)
        {
            hubF.SetValue(hud, System.Enum.ToObject(hubF.FieldType, t));
            yield return new WaitForSecondsRealtime(2.5f); Shot("tur_" + t);
            if (t == 2) for (int s = 0; s < 5; s++) { shopF.SetValue(hud, (Shop.Tab)s); yield return new WaitForSecondsRealtime(2.5f); Shot("tur_magaza_" + s); }
        }
        hubF.SetValue(hud, System.Enum.ToObject(hubF.FieldType, 0));
        m.online.Open = true; yield return new WaitForSecondsRealtime(2.5f); Shot("tur_online"); m.online.Open = false;
        yield return new WaitForSecondsRealtime(.5f);
    }

    /// Maç sonu ekranı: kırmızı takımı şampiyon yapar, kutlamayı ve maç içi üst paneli çeker.
    IEnumerator EndScreenTest(MatchManager m)
    {
        m.mode = GameMode.TakimDovusu; m.people = 4; m.humans = 1; m.picks[0] = 2;
        m.StartMatch();
        var a = m.Fighters[0];
        foreach (var f in m.Fighters) f.Seats[0].Input = new ScriptSeat();
        m.humans = 1; a.Seats[0].HumanSlot = 1;
        float w0 = Time.unscaledTime; while (!m.Fighting && Time.unscaledTime - w0 < 30f) yield return null;
        yield return new WaitForSecondsRealtime(1.5f);
        a.GainSuper(70f * 4f);
        Shot("son_ust");
        yield return new WaitForSecondsRealtime(.5f);
        m.Wins[a.Team] = m.tuning.winsNeeded - 1;
        var ko = typeof(Fighter).GetMethod("KnockOut", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        foreach (var f in m.Fighters.ToArray()) if (f.Team != a.Team) ko.Invoke(f, new object[] { Vector3.up, false });
        w0 = Time.unscaledTime; while (m.State != MatchManager.Phase.MatchEnd && Time.unscaledTime - w0 < 20f) yield return null;
        Debug.Log("[SON] durum=" + m.State + " banner=" + m.Banner.Replace("\n", " / "));
        for (int i = 0; i < 4; i++) { yield return new WaitForSecondsRealtime(1.2f); Shot("son_" + i); }
        yield return new WaitForSecondsRealtime(.5f);
        Debug.Log("[SON] bitti");
    }

    /// Her karakteri önden, yandan, arkadan düz fonda çeker (3B model için referans).
    IEnumerator Poses()
    {
        var m = FindFirstObjectByType<MatchManager>();
        if (m != null) m.gameObject.SetActive(false);
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
        var dummyGo = new GameObject("Kukla"); dummyGo.SetActive(false);
        var dummy = dummyGo.AddComponent<Fighter>();
        var camGo = new GameObject("PozKamera"); var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.93f, .93f, .93f, 1f);
        cam.fieldOfView = 18f; cam.nearClipPlane = .1f; cam.farClipPlane = 100f;
        var lightGo = new GameObject("PozIsik"); var li = lightGo.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = 1.1f;
        RenderSettings.ambientLight = new Color(.55f, .55f, .58f); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        var rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt;
        var tex = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
        string dir = Path.Combine(outDir, "karakterler"); Directory.CreateDirectory(dir);
        string[] views = { "on", "yan", "arka", "capraz" };
        float[] angles = { 0f, 90f, 180f, 35f };
        for (int k = 0; k < CharacterKit.Count; k++)
        {
            var go = new GameObject("Poz" + k); go.transform.position = new Vector3(0, 200f, 0);
            var v = go.AddComponent<FighterVisual>();
            v.Build(dummy, new Color(.85f, .85f, .88f), k);
            if (System.Array.IndexOf(BoksArgs.All, "-boksSus") >= 0) v.Wear(1 + k % 3, true, false, true, true);
            for (int w = 0; w < 40; w++) yield return null;
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) if (!(r is TrailRenderer) && !(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.y, b.size.x, b.size.z) * 1.15f;
            float dist = size * .5f / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            string name = CharacterKit.Get(k).Name;
            string safe = (k + 1).ToString("00") + "_" + name.Replace(" ", "_");
            for (int a2 = 0; a2 < views.Length; a2++)
            {
                // Karakter +z'ye bakar; kamera açıya göre döner
                Vector3 d = Quaternion.Euler(0, angles[a2], 0) * Vector3.forward;
                cam.transform.position = b.center + d * dist + Vector3.up * size * .04f;
                cam.transform.LookAt(b.center);
                lightGo.transform.rotation = Quaternion.LookRotation(-d + Vector3.down * .7f + cam.transform.right * .4f);
                cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, safe + "_" + views[a2] + ".png"), tex.EncodeToPNG());
            }
            Debug.Log("[POZ] " + name);
            Destroy(go);
            yield return null;
        }
        Debug.Log("[POZ] bitti");
    }
}
#endif


