using System.Collections.Generic;
using UnityEngine;

/// Maç akışı: menü -> geri sayım -> dövüş -> raunt sonu -> maç sonu.
public class MatchManager : MonoBehaviour
{
    public enum Phase { Menu, Countdown, Fight, RoundEnd, MatchEnd, Intro }

    public Tuning tuning = new Tuning();
    Celebration celebration;
    [Header("Menü seçimleri")]
    public GameMode mode = GameMode.TakimDovusu;
    [Range(2, 8)] public int people = 8;
    [Range(0, 2)] public int humans = 1;
    public bool humansSameTeam = true;
    public int[] picks = { 0, 1 }; // oyuncu 1 ve 2'nin karakteri
    public bool hideHud;
    [Range(0, 2)] public int difficulty = 1;
    /// Oyunun genel hızı: 0 ağır, 1 orta, 2 hızlı.
    public int pace = 2;
    public static readonly float[] Paces = { .7f, .84f, 1f };
    /// Hız ayarı kaldırıldı: oyun her zaman hızlı oynanır.
    public float Pace => Paces[2];
    /// Bu rauntta süper kullanıldı mı (herkes için tek hak).
    public bool RoundSuper;
    public float RoundAge => tuning.roundSeconds - TimeLeft;

    public Phase State { get; private set; } = Phase.Menu;
    public bool Fighting => State == Phase.Fight;
    public Twist Twist { get; private set; }
    public float Grip => Twist == Twist.BuzRing ? .18f : 1f;
    public float FenceBounce => Twist == Twist.LastikIpler ? 1.9f : .65f;
    public int[] Wins { get; private set; } = new int[0];
    public int Round { get; private set; }
    public float TimeLeft { get; private set; }
    public float PhaseTimer { get; private set; }
    public string Banner { get; private set; } = "";
    public readonly List<Fighter> Fighters = new List<Fighter>();
    public float ArenaHalf { get; private set; } = 7f;

    static readonly System.Globalization.CultureInfo Tr = new System.Globalization.CultureInfo("tr-TR");
    // ---- Maç öncesi giriş filmi ----
    public static bool NoIntro; // otomatik test
    public Vector3 IntroPos, IntroLook; public Quaternion IntroRot = Quaternion.identity; public float IntroFov = 40f;
    int introCard = -1; public float IntroCardAt { get; private set; } public float IntroAt { get; private set; }
    /// 0..7 boksör, 20/21 takım, 30 kapanış, -1 yok.
    public int IntroCard { get => introCard; set { if (introCard == value) return; introCard = value; IntroCardAt = Time.unscaledTime; } }
    IntroShow intro; Coroutine introRun;
    void BeginIntro()
    {
        intro = new IntroShow(this);
        intro.Begin();
        Banner = ""; IntroAt = Time.unscaledTime;
        Enter(Phase.Intro, 999f);
        introRun = StartCoroutine(IntroRunner());
    }
    System.Collections.IEnumerator IntroRunner() { yield return intro.Run(); FinishIntro(); }
    public void SkipIntro() { if (State == Phase.Intro && intro != null) FinishIntro(); }
    void FinishIntro()
    {
        StopIntro(true);
        Banner = "RAUNT " + Round + "\n" + TwistInfo.Title(Twist);
        Enter(Phase.Countdown, 2.2f);
    }
    void StopIntro(bool restore)
    {
        if (introRun != null) StopCoroutine(introRun);
        introRun = null;
        if (restore) intro?.End();
        intro = null; IntroCard = -1;
    }
    /// Katılan oyuncuda kamera kurucudan gelir; kesmelerde atla, arada yumuşat.
    public void NetIntro(Vector3 p, Quaternion r, float fov, int card)
    {
        netCamPos = p; netCamRot = r; IntroFov = fov; IntroCard = card;
        if ((p - IntroPos).sqrMagnitude > 1.5f || Quaternion.Angle(r, IntroRot) > 25f) { IntroPos = p; IntroRot = r; }
    }
    Vector3 netCamPos; Quaternion netCamRot = Quaternion.identity;
    static bool SkipPressed()
    {
        for (int i = 0; i < Input.touchCount; i++) if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
        return Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.M);
    }

    public TouchPad pad;
    public NetGame net;
    public OnlineUi online;
    public class NetFighter { public int Look, Team, Owner; public string Name; public float MaxHp; public Color Color; }

    /// Katılan oyuncu: kurucunun bildirdiği boksörleri kukla olarak kurar.
    public void NetBuild(GameMode gm, List<NetFighter> list, int myId)
    {
        foreach (var f in Fighters) if (f != null) Destroy(f.gameObject);
        Fighters.Clear();
        mode = gm; humans = 1;
        Wins = new int[TeamMode ? 2 : Mathf.Max(1, list.Count)];
        for (int b = 0; b < list.Count; b++)
        {
            var n = list[b];
            var f = new GameObject("Uzak " + b).AddComponent<Fighter>();
            f.Init(this, b, n.Look, n.Color, n.MaxHp);
            f.Team = Mathf.Clamp(n.Team, 0, Wins.Length - 1); f.NetOwner = n.Owner; f.Rename(n.Name);
            f.ResetFor(new Vector3(0, .95f, 0), Quaternion.identity, Twist.Normal);
            f.MakePuppet(n.MaxHp);
            if (TeamMode) f.ShowTeam(n.Color);
            bool mine = n.Owner == myId;
            var seat = new Seat { HumanSlot = mine ? 1 : 0, Name = n.Name, Color = n.Color, Input = mine ? (TouchPad.Enabled ? (ISeatInput)new TouchSeat(pad) : new KeyboardSeat(KeyLayout.Solo)) : new NetSeat() };
            seat.Limbs.AddRange(new[] { 0, 1, 2, 3 });
            f.Seats.Add(seat);
            f.RefreshOwners();
            if (mine) { Shop.Kit = n.Look; f.WearRewards(); }
            Fighters.Add(f);
        }
        humanKos = 0; awarded = false;
        Enter(Phase.Countdown, 3f);
    }

    public void NetState(Phase p, int round, Twist t, float time, string banner, int[] wins, bool rebuild)
    {
        bool ended = p == Phase.MatchEnd && p != State;
        if (p != State) { if (p == Phase.Intro) IntroAt = Time.unscaledTime; else IntroCard = -1; if (p == Phase.RoundEnd || p == Phase.MatchEnd) Crowd.Excitement = 1.5f; Enter(p, 1f); }
        Round = round; Twist = t; TimeLeft = time; Banner = banner;
        if (wins.Length == Wins.Length) Wins = wins;
        if (ended) AwardMatch();
        if (!rebuild) return;
        if (arena != null) Destroy(arena);
        arena = BuildArena(t);
        foreach (var f in Fighters) f.NetReset(t);
    }

    /// Ayrılan oyuncunun boksörünü bot devralır.
    public void NetPlayerLeft(NetPlayer p)
    {
        foreach (var f in Fighters)
            if (f != null && f.NetOwner == p.Id)
            {
                f.NetOwner = -1; f.Seats[0].Input = new BotSeat(this, .5f);
                f.Rename(Names.Bot(Fighters));
                net.SendOwner(f, p.Name + " kaçtı · " + f.DisplayName + " geldi");
            }
    }

    /// Maç sürerken gelen oyuncu bir botun yerine geçer: önce az insanlı takım, sonra ayakta ve canı çok olan.
    public void NetPlayerJoined(NetPlayer p)
    {
        Fighter best = null; float bs = float.MinValue;
        foreach (var f in Fighters)
        {
            if (f == null || f.NetOwner >= 0) continue;
            int mates = 0;
            foreach (var o in Fighters) if (o != f && o.SameTeam(f) && o.NetOwner >= 0) mates++;
            float s = (f.KnockedOut ? 0f : 5f + f.Hp / f.MaxHp) - mates * 20f;
            if (s > bs) { bs = s; best = f; }
        }
        if (best == null) { net.Say(p.Name + " izliyor, sonraki maçta girer"); return; }
        best.NetOwner = p.Id; best.Rename(p.Name); best.Seats[0].Input = p.Seat;
        net.SendOwner(best, p.Name + " oyuna girdi!");
    }

    CustomArena custom;
    Fighter preview;
    int previewLook = -1;
    public int previewSlot;
    public Transform Preview => State == Phase.Menu && preview != null ? preview.transform : null;
    public Transform ArenaRoot => arena != null ? arena.transform : null;
    public bool TeamMode => mode == GameMode.TakimDovusu;
    public static readonly Color[] TeamColors = { new Color(.95f, .16f, .18f), new Color(.16f, .42f, 1f) };
    public static readonly string[] TeamNames = { "KIRMIZI TAKIM", "MAVİ TAKIM" };
    public float SuperRate => .7f;
    public float SuperDamage => 1f;
    public static int[] ForceLooks; // yalnızca otomatik test
    float slowScale = .22f;
    public string CutText = ""; public string CutWho = ""; public Color CutColor; public float CutAt = -9f;

    // ---- Süper sahnesi ----
    SuperShow show; Coroutine showRun;
    public bool SuperBusy => show != null;
    public int SupersThisRound;
    public void StartSuper(SuperShow s) { SupersThisRound++; StopSuper(); show = s; showRun = StartCoroutine(ShowRunner(s)); }
    System.Collections.IEnumerator ShowRunner(SuperShow s) { yield return s.Run(); if (show == s) { show = null; showRun = null; } }
    void StopSuper()
    {
        if (showRun != null) StopCoroutine(showRun);
        showRun = null;
        var s = show; show = null;
        s?.Abort();
    }
    public void SlowNow(float scale, float secs, Fighter a, Fighter b)
    {
        if (humans > 0 && !a.IsHuman && !b.IsHuman && !net.Shared) return;
        slowScale = scale; slowUntil = Time.unscaledTime + (net.Shared ? secs * .5f : secs);
    }
    // Yakın plan + sahne kamerası (yalnızca sahnede olana)
    public int ScMask; public Fighter ScFighter; public Vector3 ScCenter; public float ScAt = -99f, ScClose; public bool ScOn, ScWide;
    public float FlashAt = -9f, TotalAt = -9f; public int TotalDmg, TotalHit;
    public bool ScCloseUp => ScOn && Time.unscaledTime - ScAt < ScClose;
    public void SuperCam(Fighter f, int mask, Vector3 c, float close, bool wide)
    {
        NetGame.SuperCam(Fighters.IndexOf(f), mask, c, close, wide);
        ShowCam(f, mask, c, close, wide);
    }
    public void ShowCam(Fighter f, int mask, Vector3 c, float close, bool wide)
    {
        // Süperde yakın plan ve kamera değişimi yok: oyuncu kendini kaybetmesin, oyun akmaya devam etsin.
        if (Fighters.Count >= 0) return;
        bool mine = humans == 0;
        for (int i = 0; i < Fighters.Count; i++) if ((mask & 1 << i) != 0 && Fighters[i].IsHuman) mine = true;
        if (!mine) return;
        ScMask = mask; ScFighter = f; ScCenter = c; ScClose = close; ScWide = wide; ScAt = Time.unscaledTime; ScOn = true; ScOffAt = float.MaxValue;
    }
    public void SuperCamEnd(float hold = 0f) { NetGame.SuperEnd(hold); ScHold(hold); }
    public float ScOffAt = float.MaxValue;
    public void ScHold(float s) { if (s <= 0f) ScOn = false; else ScOffAt = Time.unscaledTime + s; }
    public void Flash() { NetGame.FlashFx(0, 0); if (ScOn) FlashAt = Time.unscaledTime; }
    public void SuperTotal(int d, int n) { NetGame.FlashFx(d, n); ShowTotal(d, n); }
    public void ShowTotal(int d, int n) { if (!ScOn) return; if (n == 0) { FlashAt = Time.unscaledTime; return; } TotalDmg = d; TotalHit = n; TotalAt = Time.unscaledTime; }

    /// Süper: kısa ağır çekim + ekran geçişi.
    public void SuperMoment(Fighter f)
    {
        // (yakın plan kaldırıldı)
        Crowd.Excitement = 1f;
        Cut(f.Kit.SuperName, f.DisplayName, f.SideColor);
        NetGame.Cut(f.Kit.SuperName, f.DisplayName, f.SideColor);
    }
    public void Cut(string t, string who, Color c) { CutText = t; CutWho = who; CutColor = c; CutAt = Time.unscaledTime; }

    // ---- Ortak süper: iki takım arkadaşı aynı anda basarsa tüm karşı takıma dalarlar ----
    Coroutine unionRun;
    Fighter unionLead; float unionUntil = -9f; bool unionBusy;
    public bool UnionBusy => unionBusy;
    public void SuperUsed(Fighter f)
    {
        if (!TeamMode || unionBusy) return;
        bool mate = false;
        foreach (var o in Fighters) if (o.SameTeam(f) && !o.KnockedOut && !o.OwnSpent && o.Super >= tuning.unionMin) mate = true;
        if (!mate) return;
        unionLead = f; unionUntil = Time.time + tuning.unionWindow;
        foreach (var o in Fighters) if (o.SameTeam(f) && !o.KnockedOut && !o.OwnSpent && o.Super >= tuning.unionMin && (o.IsHuman || o.NetOwner >= 0)) Popup("SÜPERE BAS: ORTAK!", o.transform.position + Vector3.up * .5f, new Color(1f, .9f, .2f), 1.2f);
    }
    public bool UnionOpenFor(Fighter f) => !unionBusy && !f.OwnSpent && TeamMode && unionLead != null && f != unionLead && unionLead.SameTeam(f) && !unionLead.KnockedOut && Time.time < unionUntil;
    public void StartUnion(Fighter f) { if (unionBusy) return; var lead = unionLead; StopSuper(); unionRun = StartCoroutine(Union(lead, f)); }

    UnionShow unionShow;
    System.Collections.IEnumerator Union(Fighter a, Fighter b)
    {
        unionBusy = true; unionUntil = -9f; unionLead = null;
        unionShow = new UnionShow(this, a, b);
        yield return unionShow.Run();
        unionShow.Abort(); // yarıda kaldıysa toparla
        unionShow = null; unionBusy = false;
    }
    void StopUnion()
    {
        if (unionRun != null) StopCoroutine(unionRun);
        unionRun = null; unionBusy = false; unionLead = null;
        var u = unionShow; unionShow = null;
        u?.Abort();
    }

    /// Özel vuruşta çok kısa ağır çekim; yalnızca oyuncu karışmışsa.
    public void Slow(Fighter a, Fighter b, float scale, float secs)
    {
        if (humans > 0 && !a.IsHuman && !b.IsHuman && !net.Shared || Time.unscaledTime < slowUntil) return;
        slowScale = scale; slowUntil = Time.unscaledTime + secs;
    }

    /// Menüde seçili karakteri canlı gösterir.
    int previewGear = -1;
    void UpdatePreview()
    {
        if (State != Phase.Menu) { if (preview != null) { Destroy(preview.gameObject); preview = null; previewLook = -1; } return; }
        int want = picks[Mathf.Clamp(previewSlot, 0, 1)];
        Shop.Kit = picks[Mathf.Clamp(previewSlot, 0, 1)];
        int gear = (Fighter.AccessoryMask() << 12) + want * 64 + Progress.Glove | (Progress.Has(Progress.Kind.Kemer) ? 4 : 0) | (Progress.Has(Progress.Kind.Aura) ? 8 : 0) | (Progress.Has(Progress.Kind.Tac) ? 16 : 0) | (Progress.Has(Progress.Kind.Pelerin) ? 32 : 0);
        if (preview == null || previewLook != want || previewGear != gear)
        {
            if (preview != null) Destroy(preview.gameObject);
            preview = new GameObject("OnizlemeBoksor").AddComponent<Fighter>();
            preview.Init(this, 0, want, SideColors[previewSlot == 0 ? 0 : 1], 100f);
            preview.ResetFor(new Vector3(0, .95f, 1.2f), Quaternion.Euler(0, 180, 0), Twist.Normal);
            for (int i = 0; i < 4; i++) preview.SetLimbColor(i, SideColors[previewSlot == 0 ? 0 : 1]);
            if (previewSlot == 0) preview.WearRewards();
            previewLook = want; previewGear = gear;
        }
        if (!MoveDemo.Active) preview.Body.MoveRotation(Quaternion.Euler(0, 180f + Mathf.Sin(Time.time * .9f) * 35f, 0));
    }

    GameObject arena;
    GameCamera cam;
    float hitStop;
    float slowUntil;
    Vector3 normalGravity = new Vector3(0, -18f, 0);

    static readonly Color[] SideColors =
    {
        new Color(.92f, .2f, .22f), new Color(.2f, .42f, .95f), new Color(.2f, .75f, .3f), new Color(1f, .75f, .1f),
        new Color(.7f, .3f, .9f), new Color(1f, .5f, .15f), new Color(.1f, .8f, .8f), new Color(1f, .45f, .7f)
    };
    static readonly Color[] SeatColors =
    {
        new Color(1f, .35f, .3f), new Color(.35f, .65f, 1f), new Color(.45f, .9f, .35f), new Color(1f, .85f, .2f)
    };
    static readonly string[] KoLines =
    {
        "{0} yıldızları sayıyor", "{0} rüyalar aleminde", "{0} şekerleme yapıyor", "{0} annesini gördü", "{0} pilini bitirdi"
    };
    static readonly string[] OutLines = { "{0} uçuşa geçti", "{0} seyircilerin kucağında", "{0} çıkışı buldu" };

    void Awake()
    {
        var preview = GameObject.Find("Onizleme");
        if (preview != null) { preview.SetActive(false); Destroy(preview); }
        Application.targetFrameRate = 60;
        Physics.gravity = normalGravity;
        Progress.OwnerSetup();
        Store.Boot(); Analiz.Boot();
        GameCenter.Boot();
        Sfx.Setup(gameObject);
        Fx.Setup(transform);
        cam = new GameObject("Kamera").AddComponent<GameCamera>();
        cam.Setup(this);
        custom = FindFirstObjectByType<CustomArena>();
        Lights(custom != null, custom != null ? custom.half : 5.45f);
        if (custom != null) { ArenaHalf = custom.half; custom.Stylize(); custom.SpawnCrowd(); }
        TouchPad.Force = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-boksDokun") >= 0;
        pad = gameObject.AddComponent<TouchPad>();
        pad.Setup(this);
        Ui.Refresh();
        if (TouchPad.Enabled) { humans = 1; Input.multiTouchEnabled = true; Screen.sleepTimeout = SleepTimeout.NeverSleep; }
        net = gameObject.AddComponent<NetGame>(); net.Setup(this);
        online = gameObject.AddComponent<OnlineUi>(); online.Setup(this);
        gameObject.AddComponent<Hud>().Setup(this);
        gameObject.AddComponent<MoveDemo>().Setup(this);
        gameObject.AddComponent<Portraits>().Setup(this);
        gameObject.AddComponent<HeroView>().Setup(this);
        celebration = gameObject.AddComponent<Celebration>(); celebration.Setup(this);
        gameObject.AddComponent<Music>().Setup(this);
        arena = BuildArena(Twist.Normal);
    }

    GameObject BuildArena(Twist t) => custom != null ? Arena.BuildInvisible(custom.half, t) : Arena.Build(ArenaHalf, t);

    /// "-boksOyna 6": menüyü atla, 1 insan + botlarla Herkes Tek başlat.
    void Start()
    {
        // iOS komut satırını iletmez; aynı seçenekler ortam değişkeninden de okunur
        var a = (string.Join(" ", System.Environment.GetCommandLineArgs()) + " " + System.Environment.GetEnvironmentVariable("BOKS_ARGS")).Split(' ');
        Debug.Log("[BOKS] menü hazır " + Screen.width + "x" + Screen.height + " " + SystemInfo.deviceModel);
        if (System.Array.IndexOf(a, "-boksLog") >= 0) StartCoroutine(FpsLog());
        int i = System.Array.IndexOf(a, "-boksOyna");
        if (i < 0) return;
        if (i + 1 >= a.Length || !int.TryParse(a[i + 1], out people)) people = 6;
        people = Mathf.Clamp(people, 2, 8);
        mode = System.Array.IndexOf(a, "-boksTakim") >= 0 ? GameMode.TakimDovusu : GameMode.HerkesTek; humans = 1;
        StartMatch();
    }

    System.Collections.IEnumerator FpsLog()
    {
        while (true)
        {
            float t = 0f, worst = 0f; int n = 0;
            while (t < 5f) { float d = Time.unscaledDeltaTime; t += d; n++; worst = Mathf.Max(worst, d); yield return null; }
            Debug.Log("[BOKS] fps=" + (n / t).ToString("0") + " en yavaş kare=" + (worst * 1000f).ToString("0") + "ms durum=" + State + " boksör=" + Fighters.Count);
        }
    }

    public static void Lights(bool hall = false, float half = 5.45f)
    {
        QualitySettings.antiAliasing = 4;
        QualitySettings.pixelLightCount = 4;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades = 2;
        if (Application.isMobilePlatform)
        {
            QualitySettings.antiAliasing = 2;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.shadowDistance = 38f;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowCascades = 1;
        }
        var sun = NewLight("AnaIsik", LightType.Directional, new Color(1f, .95f, .86f), .95f);
        sun.transform.rotation = Quaternion.Euler(58f, -24f, 0);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .75f;
        if (hall)
        {
            // Salonun tavanı güneşi keser: ana ışık kafesin üstündeki spot olur
            sun.shadows = LightShadows.None;
            sun.intensity = .42f;
            var key = NewLight("KafesSpotu", LightType.Spot, new Color(1f, .9f, .74f), 2.15f);
            key.transform.position = new Vector3(0, 12f + (half - 5.45f) * 1.2f, -2.5f);
            key.transform.rotation = Quaternion.LookRotation(new Vector3(0, -1f, .2f));
            key.range = 26f + (half - 5.45f) * 3f; key.intensity *= 1f + (half - 5.45f) * .05f; key.spotAngle = 78f; key.innerSpotAngle = 48f;
            key.shadows = LightShadows.Soft; key.shadowStrength = .8f;
        }
        foreach (float x in new[] { -1f, 1f })
        {
            var spot = NewLight("Kose", LightType.Point, x < 0 ? new Color(1f, .25f, .3f) : new Color(.3f, .5f, 1f), .8f);
            spot.range = 13f * half / 5.45f;
            spot.transform.position = new Vector3(x * 8f * half / 5.45f, 4.5f, 3f);
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.24f, .22f, .32f);
        if (hall)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.52f, .44f, .72f);
            RenderSettings.ambientEquatorColor = new Color(.5f, .32f, .5f);
            RenderSettings.ambientGroundColor = new Color(.3f, .2f, .38f);
        }
        RenderSettings.fog = false;
    }

    static Light NewLight(string n, LightType t, Color c, float intensity)
    {
        var l = new GameObject(n).AddComponent<Light>();
        l.type = t; l.color = c; l.intensity = intensity;
        return l;
    }

    public bool Training;
    int[] saved;
    /// Antrenman: seçilen karakter + kum torbası, süre yok, ödül yok.
    public void StartTraining()
    {
        saved = new[] { (int)mode, people, humans, difficulty };
        Training = true; mode = GameMode.HerkesTek; people = 2; humans = 1;
        Training_Begin();
        StartMatch(false);
    }
    void Training_Begin() => global::Training.Begin();

    public void StartMatch(bool withIntro = true)
    {
        matchStartAt = Time.unscaledTime; awardedFor = false;
        bool netHost = net.Mode == NetGame.Role.Host;
        if (net.IsClient) return;
        if (netHost) { humans = 1; if (net.Quick) people = Mathf.Max(4, people); people = Mathf.Clamp(people, Mathf.Max(2, net.Players.Count), 8); net.Players[0].Look = picks[0]; }
        bool named = netHost || online.Open; // online'da botların da adı olur
        online.Open = online.Open && net.InRoom;
        StopIntro(false); StopSuper(); StopUnion();
        foreach (var f in Fighters) if (f != null) Destroy(f.gameObject);
        Fighters.Clear();
        Round = 0;
        bool team = TeamMode;
        Wins = new int[team ? 2 : people];
        ArenaHalf = custom != null ? custom.half : people <= 2 ? 8f : 8f + people * .25f;
        float skill = difficulty == 0 ? .15f : difficulty == 1 ? .5f : .9f;
        if (netHost && net.Players.Count > 0) // online: botlar odadakilerin kupa puanına göre
        {
            float avg = 0f; foreach (var q in net.Players) avg += q.Rating; avg /= net.Players.Count;
            skill = Rating.BotSkill(avg); difficulty = skill > .75f ? 2 : skill > .35f ? 1 : 0;
        }

        // Oyuncular seçtiğini, botlar kalanlardan rastgele alır
        var free = new List<int>();
        for (int i = 0; i < CharacterKit.Count; i++) free.Add(i);
        if (humans >= 1) free.Remove(picks[0]);
        if (humans >= 2) free.Remove(picks[1]);
        if (netHost) foreach (var q in net.Players) free.Remove(q.Look);
        // b çift: kırmızı, tek: mavi. 2. oyuncu aynı takımdaysa 2. sıraya (kırmızı) oturur
        int p2 = team && humansSameTeam && people >= 3 ? 2 : 1;
        for (int b = 0; b < people; b++)
        {
            int t = team ? b % 2 : b;
            int slot = humans >= 1 && b == 0 ? 1 : humans >= 2 && b == p2 ? 2 : 0;
            NetPlayer np = netHost && b < net.Players.Count ? net.Players[b] : null;
            int look;
            if (np != null) look = np.Look;
            else if (ForceLooks != null) look = ForceLooks[b % ForceLooks.Length];
            else if (slot > 0) look = picks[slot - 1];
            else if (free.Count > 0) { int fi = Random.Range(0, free.Count); look = free[fi]; free.RemoveAt(fi); }
            else look = Random.Range(0, CharacterKit.Count);
            Color col = team ? TeamColors[t] : SideColors[b % SideColors.Length];
            var f = new GameObject("Boksor " + (b + 1)).AddComponent<Fighter>();
            f.Init(this, b, look, col, tuning.soloHp);
            f.Team = t;
            f.NetOwner = np != null ? np.Id : -1;
            if (np != null) f.Rename(np.Name);
            else if (named && slot == 0) f.Rename(Names.Bot(Fighters));
            else if (named && slot == 1) f.Rename(net.MyName);
            if (team) f.ShowTeam(col);
            // Zorda rakipler akıllı ve takviyeli; oyuncunun takım arkadaşı botlar orta seviye
            bool ally = np != null || humans >= 1 && (team ? t == 0 || humans >= 2 && !humansSameTeam : slot > 0);
            bool pro = difficulty == 2 && slot == 0 && !ally;
            if (pro && humans > 0) f.Boost(tuning.hardHp, tuning.hardPower);
            var seat = new Seat
            {
                HumanSlot = slot,
                Name = slot > 0 ? "OYUNCU " + slot : "Bot",
                Color = col,
                Input = np != null && b > 0 ? (ISeatInput)np.Seat : slot > 0 ? (TouchPad.Enabled ? (ISeatInput)new TouchSeat(pad) : new KeyboardSeat(KeyLayout.For(slot, humans)))
                      : Training ? (ISeatInput)new DummySeat() : pro ? (ISeatInput)new ProBotSeat(this) : new BotSeat(this, Mathf.Clamp01((difficulty == 2 ? .5f : skill) + Random.Range(-.1f, .1f)))
            };
            seat.Limbs.AddRange(new[] { 0, 1, 2, 3 });
            f.Seats.Add(seat);
            if (slot > 0) { Shop.Kit = look; f.WearRewards(); if (!netHost) { f.UpLv = Upgrades.Levels(look); f.Boost(Progress.HpMul * f.U(Upgrades.Up.Can), f.Power * Progress.PowerFor(look)); f.Armor = Progress.ArmorMul; f.SuperMul = Progress.SuperMul; f.HitStyle = KitStyles.EffectFor(look); f.HitStyleLv = KitStyles.LevelFor(look); f.SigTargets = 1 + (f.V(Upgrades.Up.OzelTutus) >= 3 ? 1 : 0) + (f.V(Upgrades.Up.OzelTutus) >= 5 ? 1 : 0); } } // kalıcı yükseltme yalnız çevrimdışı
            Fighters.Add(f);
        }
        humanKos = 0; awarded = false;
        StartRound();
        if (withIntro && !NoIntro) BeginIntro();
        if (netHost) net.SendStart();
    }

    void StartRound()
    {
        foreach (var f in Fighters) if (f != null && !f.Staged) f.Act(0); // zafer dansı biter
        Round++;
        StopSuper();
        StopUnion(); RoundSuper = false; SupersThisRound = 0;
        foreach (var f in Fighters) if (f != null) f.NewRoundSuper();
        TrapProp.ClearAll();
        foreach (var f in Fighters) if (f != null) f.ResetTraps();
        Twist prev = Twist;
        if (Round == 1) Twist = Twist.Normal; // ilk raunt klasik, sonrası sürpriz
        else do Twist = (Twist)Random.Range(1, 6); while (Twist == prev);

        Physics.gravity = Twist == Twist.AyYercekimi ? normalGravity * .4f : normalGravity;
        if (arena != null) Destroy(arena);
        arena = BuildArena(Twist);

        for (int b = 0; b < Fighters.Count; b++)
        {
            var f = Fighters[b];
            f.RefreshOwners();
            float a = Mathf.PI + b * Mathf.PI * 2f / Fighters.Count;
            Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ArenaHalf * .6f, face = -p;
            if (TeamMode)
            {
                int count = 0, idx = 0;
                for (int k = 0; k < Fighters.Count; k++) if (Fighters[k].Team == f.Team) { if (k < b) idx++; count++; }
                float z = count <= 1 ? 0f : Mathf.Lerp(-ArenaHalf * .5f, ArenaHalf * .5f, idx / (count - 1f));
                p = new Vector3(f.Team == 0 ? -ArenaHalf * .55f : ArenaHalf * .55f, 0, z);
                face = new Vector3(-p.x, 0, 0);
            }
            f.ResetFor(new Vector3(p.x, .95f, p.z), Quaternion.LookRotation(face), Twist);
        }
        TimeLeft = tuning.roundSeconds;
        Banner = "RAUNT " + Round + "\n" + TwistInfo.Title(Twist);
        Enter(Phase.Countdown, 2.8f);
    }

    void Enter(Phase p, float timer) { State = p; PhaseTimer = timer; if (p == Phase.Countdown) Sfx.Play(Sfx.Kind.Count, Vector3.zero); }

    void Update()
    {
        // Vuruş donması ve ağır çekim
        UpdatePreview();
        if (net.IsClient && State != Phase.Menu)
        {
            Time.timeScale = State == Phase.Fight && !ScOn ? Pace : 1f;
            if (State == Phase.Intro) { float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime); IntroPos = Vector3.Lerp(IntroPos, netCamPos, k); IntroRot = Quaternion.Slerp(IntroRot, netCamRot, k); }
            if (Input.GetKeyDown(KeyCode.Escape)) net.Leave();
            return;
        }
        float udt = Time.unscaledDeltaTime;
        hitStop -= udt;
        Time.timeScale = hitStop > 0f ? .05f : Time.unscaledTime < slowUntil ? slowScale : TestSpeed * (State != Phase.Fight || SuperBusy ? 1f : UnionBusy ? .9f : Pace);
        Time.fixedDeltaTime = .02f * (State == Phase.Fight ? Pace : 1f);

        PhaseTimer -= udt;
        switch (State)
        {
            case Phase.Intro:
                if (Time.unscaledTime - IntroAt > .5f && SkipPressed()) SkipIntro();
                break;
            case Phase.Countdown:
                if (PhaseTimer <= 0f)
                {
                    Banner = "DÖVÜŞ!";
                    Sfx.Play(Sfx.Kind.Bell, Vector3.zero);
                    Enter(Phase.Fight, 1f);
                }
                break;
            case Phase.Fight:
                if (PhaseTimer <= 0f) Banner = "";
                if (Training) { TimeLeft = tuning.roundSeconds; global::Training.Tick(this); }
                else if (!SuperBusy) TimeLeft -= Time.deltaTime;
                if (TimeLeft <= 0f) EndRound();
                break;
            case Phase.RoundEnd:
                if (PhaseTimer <= 0f)
                {
                    Fighter champ = null;
                    foreach (var f in Fighters) if (Wins[f.Team] >= tuning.winsNeeded) champ = f;
                    if (champ != null)
                    {
                        Banner = (TeamMode ? TeamNames[champ.Team] : champ.DisplayName.ToUpper(Tr)) + "\nŞAMPİYON!";
                        Crowd.Excitement = 2f;
                        Enter(Phase.MatchEnd, net.Quick ? 10f : 999f);
                        AwardMatch();
                        celebration.Begin(champ);
                    }
                    else StartRound();
                }
                break;
        }
        if (State == Phase.MatchEnd && net.Quick && net.Mode == NetGame.Role.Host && PhaseTimer <= 0f) StartMatch(false); // hızlı oyunda maçlar art arda
        if (Input.GetKeyDown(KeyCode.M) && (State == Phase.Menu || humans < 2)) AudioListener.volume = AudioListener.volume > 0f ? 0f : 1f;
        if (State != Phase.Menu && Input.GetKeyDown(KeyCode.Escape)) ExitMatch();
    }

    /// Maçtan çık: odada kurucuysa odaya döner, hızlı oyunda ya da misafirse bağlantıyı da bırakır.
    public void ExitMatch() { if (net.IsClient || net.Quick) net.Leave(); else ToMenu(); }

    public void ToMenu()
    {
        net.SendMenu();
        StopIntro(false); StopSuper(); StopUnion(); ScOn = false;
        foreach (var f in Fighters) if (f != null) Destroy(f.gameObject);
        Fighters.Clear();
        Banner = ""; Enter(Phase.Menu, 0f);
        if (Training && saved != null) { mode = (GameMode)saved[0]; people = saved[1]; humans = saved[2]; difficulty = saved[3]; }
        Training = false;
    }

    // ---- Emoji ----
    /// Bu cihazın oyuncusu emoji atar.
    public void SendEmote(int e)
    {
        Fighter me = null;
        foreach (var f in Fighters) if (f != null && (net.IsClient ? f.NetOwner == net.MyId : f.IsHuman)) { me = f; break; }
        if (me == null) return;
        ShowEmote(me, e);
        if (net.IsClient) net.SendEmote(e);
    }
    public void ShowEmote(Fighter f, int e)
    {
        if (e < 0 || e >= Emoji.Count) return;
        f.Emote = e; f.EmoteAt = Time.time;
        Sfx.Play(Sfx.Kind.Boing, f.transform.position, .5f, 1.6f);
        if (!net.IsClient) NetGame.EmoteEv(Fighters.IndexOf(f), e);
    }

    // ---- Oynadıkça puan (Progress.cs) ----
    int humanKos; bool awarded;
    int HumanTeam() { foreach (var f in Fighters) if (f != null && f.IsHuman) return f.Team; return -1; }
    float matchStartAt; bool awardedFor;
    void AwardMatch()
    {
        if (!Training && !awardedFor && humans > 0)
        {
            awardedFor = true;
            int hh = HumanTeam(); bool won = hh >= 0 && hh < Wins.Length && Wins[hh] >= tuning.winsNeeded;
            string where = net.Mode != NetGame.Role.None ? "online" : "bot";
            Analiz.Olay("mac:bitti:" + where + ":" + (won ? "kazandi" : "kaybetti"), Mathf.Round(Time.unscaledTime - matchStartAt));
            Analiz.Olay("mac:mod:" + mode + ":" + Fighters.Count);
            foreach (var f in Fighters) if (f != null && f.IsHuman) { Analiz.Olay("karakter:" + System.Array.IndexOf(CharacterKit.All, f.Kit), won ? 1f : 0f); Analiz.Olay("super:kullanim", f.SuperUses); break; }
            Analiz.HareketGonder();
            Analiz.Flush();
        }
        if (Training) return;
        if (awarded) return;
        awarded = true;
        int ht = HumanTeam();
        if (ht < 0 || ht >= Wins.Length) return;
        int pts = Progress.MatchPoints(Wins[ht] >= tuning.winsNeeded, Wins[ht], humanKos, Fighters.Count);
        Progress.Add(pts);
        bool champ = Wins[ht] >= tuning.winsNeeded;
        Progress.KitUp = -1;
        // karakter gücü yalnız kazanınca ve yalnız dövüşen karaktere
        if (champ) foreach (var f in Fighters) if (f != null && (net.IsClient ? f.NetOwner == net.MyId : f.IsHuman)) { Progress.AddKitXp(System.Array.IndexOf(CharacterKit.All, f.Kit), pts); break; }
        if (net.InRoom) OnlineRating(champ);
        Goals.Count(Goals.Kind.Mac);
        if (humanKos > 0) Goals.Count(Goals.Kind.Nakavt, humanKos);
        if (champ) { Goals.Count(Goals.Kind.Galibiyet); if (difficulty == 2) Goals.Count(Goals.Kind.Zor); if (!TeamMode) Goals.Count(Goals.Kind.Sampiyon); }
        Goals.CheckCracks();
        GameCenter.Report();
    }

    /// Online maç bitti: kupa puanı rakiplerin (bot dahil) puanına göre değişir.
    void OnlineRating(bool champ)
    {
        int mine = Rating.Mine, ht = HumanTeam();
        var opp = new List<int>();
        float botR = 0f; foreach (var q in net.Players) botR += q.Rating; botR = net.Players.Count > 0 ? botR / net.Players.Count : Rating.Start;
        foreach (var f in Fighters)
        {
            if (f == null || f.Team == ht) continue;
            NetPlayer owner = null; foreach (var q in net.Players) if (q.Id == f.NetOwner) owner = q;
            opp.Add(owner != null ? owner.Rating : Mathf.RoundToInt(botR - 50f)); // bot biraz zayıf sayılır
        }
        int best = 0; bool tie = false; for (int i = 0; i < Wins.Length; i++) { if (Wins[i] > best) { best = Wins[i]; tie = false; } else if (Wins[i] == best && best > 0) tie = true; }
        float res = champ ? 1f : tie && Wins[ht] == best ? .5f : 0f;
        Rating.Apply(opp, res);
    }

    public void OnKnockOut(Fighter f, bool ringOut)
    {
        { int ht = HumanTeam(); if (ht >= 0 && f.Team != ht && State == Phase.Fight) humanKos++; }
        var lines = ringOut ? OutLines : KoLines;
        Popup(string.Format(lines[Random.Range(0, lines.Length)], f.DisplayName),
              ringOut ? new Vector3(f.transform.position.x, .5f, f.transform.position.z) : f.transform.position, Color.white, 1.8f);
        Sfx.Play(Sfx.Kind.Knockout, f.transform.position);
        Crowd.Excitement = 1.2f;
        if (AliveSides() <= 1) cam.Focus(f.transform, 1.1f); // yalnız raunt biterken yaklaş
        Shake(.5f);
        if (State == Phase.Fight && AliveSides() <= 1) EndRound();
        else if (State == Phase.Fight && f.IsHuman) { slowScale = .22f; slowUntil = Time.unscaledTime + .25f; }
    }

    void EndRound()
    {
        // Ayakta kalan taraf kazanır; süre bittiyse toplam canı yüksek olan
        var score = new float[Wins.Length];
        Fighter any = null;
        foreach (var f in Fighters) if (!f.KnockedOut) score[f.Team] += 1f + f.Hp / f.MaxHp;
        int best = -1; bool tie = false;
        for (int t = 0; t < score.Length; t++)
        {
            if (score[t] <= 0f) continue;
            if (best < 0 || score[t] > score[best] + .001f) { best = t; tie = false; }
            else if (score[t] > score[best] - .001f) tie = true;
        }
        foreach (var f in Fighters) if (f.Team == best) any = f;
        if (best < 0 || tie) Banner = "BERABERE!\nKimse kazanmadı";
        else
        {
            Wins[best]++; Banner = (TeamMode ? TeamNames[best] : any.DisplayName.ToUpper(Tr)) + "\nRAUNDU ALDI!";
            if (Progress.Has(Progress.Kind.ZaferDansi)) // özel hareket ödülü
                foreach (var f in Fighters)
                    if (f != null && f.IsHuman && f.Team == best && !f.KnockedOut)
                    {
                        f.Act(System.Array.IndexOf(CharacterKit.All, f.Kit) + 1);
                        Popup("ZAFER DANSI!", f.transform.position + Vector3.up, new Color(1f, .85f, .3f), 1.6f);
                        for (int i = 0; i < 18; i++) Fx.Puff(f.transform.position + Vector3.up * (2f + Random.value * 1.5f) + Random.insideUnitSphere * 1.5f, Color.HSVToRGB(Random.value, .8f, 1f), 1, .4f, 6f);
                        Sfx.Play(Sfx.Kind.Combo, f.transform.position);
                    }
        }
        slowScale = .22f; slowUntil = Time.unscaledTime + 1.1f;
        Sfx.Play(Sfx.Kind.Bell, Vector3.zero);
        Enter(Phase.RoundEnd, 3.2f);
        Sfx.Play(Sfx.Kind.Crowd, Vector3.zero);
        Debug.Log("[BOKS] Raunt " + Round + " (" + Twist + ") -> " + Banner.Replace("\n", " ") + " | " + string.Join("-", Wins) + " | kalan " + TimeLeft.ToString("0"));
    }

    int AliveSides()
    {
        var seen = new HashSet<int>();
        foreach (var f in Fighters) if (!f.KnockedOut) seen.Add(f.Team);
        return seen.Count;
    }

    public Fighter NearestEnemy(Fighter self, float range)
    {
        Fighter best = null; float bd = range * range;
        foreach (var f in Fighters)
        {
            if (f == self || f.KnockedOut || self.SameTeam(f)) continue;
            float d = (f.transform.position - self.transform.position).sqrMagnitude;
            if (d < bd) { bd = d; best = f; }
        }
        return best;
    }

    /// En yakın ve en az kalabalık rakip.
    public Fighter PickTarget(Fighter self)
    {
        Fighter best = null; float bs = float.MaxValue;
        foreach (var f in Fighters)
        {
            if (f == self || f.KnockedOut || self.SameTeam(f)) continue;
            float s = Vector3.Distance(f.transform.position, self.transform.position) + Random.Range(0f, 1.5f);
            foreach (var o in Fighters) if (o != self && !o.KnockedOut && o.BotTarget == f) s += 2.5f;
            if (difficulty == 2 && f.IsHuman) s -= 3f; // zorda insanı hedefle
            if (s < bs) { bs = s; best = f; }
        }
        return best;
    }

    /// Hedefin başında zaten daha yakın iki kişi var mı?
    public bool Crowding(Fighter self, Fighter target)
    {
        float mine = (self.transform.position - target.transform.position).sqrMagnitude;
        int n = 0;
        foreach (var o in Fighters)
            if (o != self && o != target && !o.KnockedOut && !o.SameTeam(target) && (o.BotTarget == target || o.BotTarget == null) && (o.transform.position - target.transform.position).sqrMagnitude < Mathf.Min(mine, 6f)) n++;
        return n >= (difficulty == 2 && target.IsHuman ? 2 : 1); // zorda insanın üstüne iki bot gelebilir
    }

    /// f'ye gelen hazırlıktaki vuruş: 0 yok, 1 yumruk, 2 tekme, 3 çelme.
    public int DangerTo(Fighter f)
    {
        foreach (var o in Fighters)
        {
            if (o == null || o == f || o.KnockedOut || o.SameTeam(f)) continue;
            Vector3 d = f.transform.position - o.transform.position; d.y = 0;
            if (d.magnitude > 2.5f || Vector3.Dot(o.transform.forward, d.normalized) < .4f) continue;
            foreach (var l in o.Limbs) if (l.Attacking && l.Progress < l.Wind + .06f) return l.Move == Move.Celme ? 3 : l.Move == Move.Tekme || l.Move == Move.DonenTekme || l.Move == Move.UcanTekme ? 2 : 1;
        }
        return 0;
    }

    public static float TestSpeed = 1f; // yalnızca otomatik test
    public float CamShake => cam.ShakeAmount;
    float lastStop = -9f;
    /// Donma yalnızca bir insanın karıştığı darbede ve seyrek olur; botların kavgası oyununu dondurmaz.
    public void HitStop(float s, Fighter a, Fighter b)
    {
        if (net.Shared || humans > 0 && !a.IsHuman && !b.IsHuman) return; // ağda oyunu dondurma
        if (Time.unscaledTime < lastStop + .45f) return;
        lastStop = Time.unscaledTime;
        hitStop = Mathf.Max(hitStop, Mathf.Min(s, .12f));
    }
    public void Shake(float a) => cam.Shake(a);
    public void CameraKick(Vector3 dir, float power) => cam.Kick(dir, power);
    public void FocusOn(Transform t, float seconds) => cam.Focus(t, seconds);
    public event System.Action<string> PopupShown;
    float lastTeamPopup;
    /// Maçta yalnız hasar sayıları ve oyuncuya gri bilgi yazıları çıkar; "ŞAP!", "BUM!" gibi yazılar çıkmaz.
    static bool PopupNeeded(string t, Color c)
    {
        if (string.IsNullOrEmpty(t)) return false;
        bool num = true; foreach (char ch in t) if (!char.IsDigit(ch) && ch != '-' && ch != '+') { num = false; break; }
        if (num) return true;
        bool gray = Mathf.Abs(c.r - c.g) < .06f && Mathf.Abs(c.g - c.b) < .06f && c.r < .7f;
        return gray;
    }

    public void Popup(string text, Vector3 pos, Color c, float life = .8f)
    {
        PopupShown?.Invoke(text);
        if (!PopupNeeded(text, c)) return; // yazı kalabalığı yok: efektler yeterli
        if (text == "TAKIM İŞİ!")
        {
            if (Time.time < lastTeamPopup + 1.5f && Time.time >= lastTeamPopup) return;
            lastTeamPopup = Time.time;
        }
        NetGame.Popup(text, pos + Vector3.up * 1.5f, c, life);
        ComicText.Spawn(text, pos + Vector3.up * 1.5f, c, life);
    }

    void OnDestroy() { Time.timeScale = 1f; }
}

public class GameCamera : MonoBehaviour
{
    MatchManager match;
    public static bool Override;
    public static Vector3 OverridePos;
    public static Quaternion OverrideRot;
    public static readonly Vector3 View = new Vector3(0, -.58f, .81f).normalized;
    float shake;
    Vector3 pos;

    public void Setup(MatchManager m)
    {
        match = m;
        var c = gameObject.AddComponent<Camera>();
        c.fieldOfView = 42f;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(.1f, .05f, .2f);
        c.allowHDR = true;
        gameObject.AddComponent<PostFx>();
        gameObject.AddComponent<AudioListener>();
        gameObject.tag = "MainCamera";
        pos = new Vector3(0, 13f, -15f);
    }

    Camera lens;
    Vector3 scPos; Quaternion scRot = Quaternion.identity;
    Vector3 kick, kickVel;
    float dim;
    float zoom, zoomVel, focusUntil;
    Transform focus;

    public float ShakeAmount => shake;
    public void Shake(float a) => shake = Mathf.Max(shake, a);

    /// Darbe yönünde yaylı itme + anlık yakınlaşma.
    public void Kick(Vector3 dir, float power)
    {
        kickVel += dir * power * 9f;
        zoomVel -= power * 45f;
    }

    /// Nakavt anında düşene yaklaş.
    public void Focus(Transform t, float seconds) { focus = t; focusUntil = Time.unscaledTime + seconds; }

    void LateUpdate()
    {
        Vector3 center = Vector3.zero; float spread = match.ArenaHalf * .8f; int n = 0;
        foreach (var f in match.Fighters)
            if (f != null && !f.KnockedOut) { center += f.transform.position; n++; }
        if (n > 0)
        {
            center /= n; spread = 3f;
            foreach (var f in match.Fighters)
                if (f != null && !f.KnockedOut) spread = Mathf.Max(spread, (f.transform.position - center).magnitude);
        }
        // Tek oyuncuda kamera sana yakın durur
        if (match.humans == 1)
            foreach (var f in match.Fighters)
                if (f != null && f.IsHuman && !f.KnockedOut)
                {
                    center = Vector3.Lerp(center, f.transform.position, .55f);
                    var ne = match.NearestEnemy(f, 99f);
                    spread = Mathf.Clamp(ne != null ? (ne.transform.position - f.transform.position).magnitude : spread, 3f, 6f);
                }
        center.y = 0;
        center *= .85f;
        float dist = Mathf.Clamp(8f + spread * 1.4f, 10f, 24f);
        Vector3 want = center - View * dist + Vector3.up * .4f;
        float udt = Mathf.Min(Time.unscaledDeltaTime, .033f);
        bool focused = focus != null && Time.unscaledTime < focusUntil && focus.position.y > -3f;
        if (focused) want = new Vector3(focus.position.x, Mathf.Max(0f, focus.position.y * .5f), focus.position.z) - View * 8.5f;
        kickVel += (-kick * 160f - kickVel * 14f) * udt; kick += kickVel * udt;
        zoomVel += (-zoom * 150f - zoomVel * 16f) * udt; zoom = Mathf.Clamp(zoom + zoomVel * udt, -7f, 5f);
        float ct = Time.unscaledTime - match.CutAt;
        dim = Mathf.MoveTowards(dim, match.ScOn ? (match.ScCloseUp ? .8f : .45f) : ct < .75f ? .72f : match.State == MatchManager.Phase.Intro ? (match.IntroCard == 30 ? .15f : .5f) : 0f, udt * 5f);
        Shader.SetGlobalFloat("_BoksDim", dim);
        if (lens == null) lens = GetComponent<Camera>();
        lens.fieldOfView = 42f + zoom;
        pos = Vector3.Lerp(pos, want, 1f - Mathf.Exp((focused ? -7f : -3.5f) * Time.unscaledDeltaTime));
        shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 1.4f);
        transform.position = pos + kick + Random.insideUnitSphere * shake * .5f;
        // Menüde karaktere yakın plan (karakter solda kalır)
        Quaternion rot = Quaternion.LookRotation(View);
        if (match.Preview != null)
        {
            Vector3 dir = new Vector3(0, -.06f, 1f).normalized;
            const float camDist = 8.4f; // tüm boy görünsün
            float half = camDist * Mathf.Tan(20f * Mathf.Deg2Rad) * lens.aspect; // karakter Hud.PreviewFrac'ta dursun
            transform.position = pos = new Vector3(Mathf.Clamp((.5f - Hud.PreviewFrac) * 2f * half, 0f, 4f), 1.9f, 1.2f - camDist);
            rot = Quaternion.LookRotation(dir);
            lens.fieldOfView = 40f;
        }
        if (match.ScOn && (Time.unscaledTime - match.ScAt > 7f || Time.unscaledTime > match.ScOffAt)) match.ScOn = false;
        if (match.ScOn && match.ScFighter != null && match.Preview == null && match.State != MatchManager.Phase.Intro)
        {
            float st = Time.unscaledTime - match.ScAt;
            if (st < match.ScClose)
            {
                float u = st / match.ScClose; Vector3 fp = match.ScFighter.transform.position;
                if (st < .05f || (scPos - fp).magnitude > 12f) scPos = fp + new Vector3(-1.6f, .3f, -4.2f);
                scPos = Vector3.Lerp(scPos, fp + new Vector3(Mathf.Lerp(-1.1f, .5f, u), Mathf.Lerp(-.1f, .25f, u), Mathf.Lerp(-3.9f, -3.2f, u)), 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                transform.position = scPos + Random.insideUnitSphere * shake * .25f;
                rot = Quaternion.LookRotation(fp + Vector3.up * .05f - scPos) * Quaternion.Euler(0, 0, Mathf.Lerp(-9f, 3f, u)); lens.fieldOfView = 40f;
                scRot = rot;
            }
            else
            {
                Vector3 c0 = match.ScCenter; Vector3 wp = c0 + (match.ScWide ? new Vector3(0, 2.6f, -9f) : new Vector3(0, 2.1f, -7f)), lk = c0 + Vector3.up * (match.ScWide ? 2.35f : 1.3f);
                float k = 1f - Mathf.Exp(-11f * Time.unscaledDeltaTime);
                scPos = Vector3.Lerp(scPos, wp, k); scRot = Quaternion.Slerp(scRot, Quaternion.LookRotation(lk - wp), k);
                transform.position = scPos + kick + Random.insideUnitSphere * shake * .4f; rot = scRot; lens.fieldOfView = 46f + zoom;
            }
            pos = scPos;
        }
        foreach (var f in match.Fighters)
        {
            if (f == null) continue;
            bool hide = false;
            if (match.ScCloseUp && match.ScFighter != null && f != match.ScFighter)
            {
                Vector3 fp = match.ScFighter.transform.position, to = f.transform.position - scPos, ax = fp - scPos;
                float along = Vector3.Dot(to, ax.normalized);
                hide = along < ax.magnitude + .6f && (to - ax.normalized * along).magnitude < 2.2f;
            }
            f.ShowModel(!hide);
        }
        if (match.State == MatchManager.Phase.Intro)
        {
            transform.position = pos = match.IntroPos; rot = match.IntroRot; lens.fieldOfView = match.IntroFov;
        }
        if (Override) { transform.position = OverridePos; rot = OverrideRot; lens.fieldOfView = 34f; }
        transform.rotation = rot;
    }
}

public class ComicText : MonoBehaviour
{
    float life, total, tilt;
    TextMesh tm;
    static Camera eye;
    void Turn()
    {
        if (eye == null) eye = Camera.main;
        transform.rotation = (eye != null ? eye.transform.rotation : Quaternion.LookRotation(GameCamera.View)) * Quaternion.Euler(0, 0, tilt);
    }

    public static void Spawn(string text, Vector3 pos, Color c, float life)
    {
        var go = new GameObject("Yazi");
        go.transform.position = pos + Random.insideUnitSphere * .3f;
        var tm = go.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        tm.text = L.T(text); tm.color = c; tm.fontSize = 64; tm.characterSize = .055f;
        tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        var ct = go.AddComponent<ComicText>();
        ct.tm = tm; ct.life = ct.total = life; ct.tilt = Random.Range(-14f, 14f);
        ct.Turn();
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }
        Turn();
        float p = 1f - life / total;
        transform.position += Vector3.up * Time.deltaTime * .9f;
        transform.localScale = Vector3.one * (p < .15f ? Mathf.Lerp(.3f, 1.25f, p / .15f) : 1f);
        var c = tm.color; c.a = Mathf.Clamp01(life / total * 3f); tm.color = c;
    }
}


