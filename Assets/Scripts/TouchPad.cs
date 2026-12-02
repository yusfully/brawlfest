using System.Collections.Generic;
using UnityEngine;

/// Ekran ölçüleri: 720 birim yükseklik, çentik dışı alan. HUD ve dokunmatik aynı birimi kullanır.
public static class Ui
{
    public static float S = 1f, W = 1280f, H = 720f, X, Y; // ölçek, genişlik, yükseklik, sol/üst boşluk

    public static void Refresh()
    {
        Rect a = Screen.safeArea;
        if (a.width < 10f) a = new Rect(0, 0, Screen.width, Screen.height);
        S = Mathf.Min(a.height / 720f, a.width / 1280f); // iPad gibi kare ekranlarda genişliğe sığdır
        W = a.width / S; H = a.height / S;
        X = a.x; Y = Screen.height - a.yMax;
    }

    /// Piksel (sol alt köşe) -> HUD birimi (sol üst köşe)
    public static Vector2 FromScreen(Vector2 p) => new Vector2((p.x - X) / S, (Screen.height - p.y - Y) / S);
    public static Vector2 ToScreen(Vector2 u) => new Vector2(u.x * S + X, Screen.height - (u.y * S + Y));
}

/// Dokunmatik kumanda: sol yarıda serbest çubuk, sağda dört düğme.
[DefaultExecutionOrder(-50)]
public class TouchPad : MonoBehaviour
{
    public static bool Force; // masaüstünde deneme
    public static bool Enabled => Application.isMobilePlatform || Force;
    public struct Point { public int Id; public Vector2 Pos; public bool Began; }
    public static readonly List<Point> Fake = new List<Point>();

    public enum Kind { Yumruk, Tekme, Celme, Korun, Egil, Kac, Super, Atis, Tuzak, Zipla, KopruTut, KopruCelme, Ozel }
    public class Button { public Kind Kind; public string Label; public Vector2 Off; public float R; public bool Show, Held, Down, Hidden, Bridge, Ghost; /* Ghost: çizilmez ama basılır */ public int Finger = -1; public Vector2 From; /* parmağın bastığı yer */ }

    public readonly Button[] Buttons =
    {
        // Sağda iki büyük düğme (altta YUMRUK, üstte TEKME), solunda üç düğme (EĞİL, KAÇ, ZIPLA), yukarıda SÜPER ve yanında iki küçük simgeli düğme (ÖZEL, ATIŞ).
        // Parmağı kaydır: EĞİL → VUR = TUZAK · VUR → KAÇ = DÖNEN YUMRUK · TEKME → ZIPLA = hızlı DÖNEN TEKME · VUR → TEKME = YUMRUK-TEKME kombosu · TEKME → VUR = TEKME-YUMRUK kombosu · YUMRUK + TEKME aynı anda = TUTMA · küçük düğmeler: ÖZEL TUTUŞ ve ATIŞ
        new Button { Kind = Kind.Yumruk, Label = "YUMRUK", Off = new Vector2(120, 125), R = 72 },
        new Button { Kind = Kind.Tekme,  Label = "TEKME",  Off = new Vector2(120, 290), R = 68 },
        new Button { Kind = Kind.Celme,  Label = "ÇELME",  Off = new Vector2(-999, -999), R = 1, Hidden = true },
        new Button { Kind = Kind.Korun,  Label = "KORUN",  Off = new Vector2(-999, -999), R = 1, Hidden = true },
        new Button { Kind = Kind.Egil,   Label = "EĞİL",   Off = new Vector2(285, 85),  R = 46 },
        new Button { Kind = Kind.Kac,    Label = "KAÇ",    Off = new Vector2(295, 200), R = 46 },
        new Button { Kind = Kind.Super,  Label = "SÜPER",  Off = new Vector2(95, 430),  R = 48 },
        new Button { Kind = Kind.Atis,   Label = "ATIŞ",   Off = new Vector2(272, 440), R = 33 }, // küçük: karakterin atışı (bomba, top...), simgeli
        new Button { Kind = Kind.Tuzak,  Label = "TUZAK",  Off = new Vector2(-999, -999), R = 1, Hidden = true },
        new Button { Kind = Kind.Zipla,  Label = "ZIPLA",  Off = new Vector2(290, 315), R = 46 },
        new Button { Kind = Kind.KopruTut,   Label = "TUT",   Off = new Vector2(-999, -999), R = 1, Hidden = true, Bridge = true },
        new Button { Kind = Kind.KopruCelme, Label = "ÇELME", Off = new Vector2(-999, -999), R = 1, Hidden = true, Bridge = true },
        new Button { Kind = Kind.Ozel,   Label = "ÖZEL",   Off = new Vector2(190, 440), R = 33 }, // küçük: karakterin özel tutuşu (ata binme...), simgeli
    };
    /// Bir düğmeden komşusuna parmak kaydırınca çıkan hareketler.
    public struct Slide { public Kind From, To; public Pad Bits; public string Name, Short; } // Short: ekrandaki kısa yazı
    public static readonly Slide[] Slides =
    {
        new Slide { From = Kind.Egil,   To = Kind.Yumruk, Bits = Pad.Trap,       Name = "TUZAK",        Short = "TUZAK" },
        new Slide { From = Kind.Yumruk, To = Kind.Kac,    Bits = Pad.SpinPunch,  Name = "DÖNEN YUMRUK", Short = "DÖNER" },
        new Slide { From = Kind.Tekme,  To = Kind.Zipla,  Bits = Pad.SpinKick,   Name = "DÖNEN TEKME",  Short = "TOPAÇ" },
        new Slide { From = Kind.Yumruk, To = Kind.Tekme,  Bits = Pad.ComboPunch, Name = "YUMRUK-TEKME", Short = "KOMBO" },
        new Slide { From = Kind.Tekme,  To = Kind.Yumruk, Bits = Pad.ComboKick,  Name = "TEKME-YUMRUK", Short = "KOMBO" },
    };
    Pad slideBits; float slideUntil;
    readonly HashSet<int> spent = new HashSet<int>(); // kaydırması biten parmak kalkana dek başka şey yapmaz
    public Vector2 StickBase, StickPos;
    public bool StickOn;
    public Vector3 Stick { get; private set; }
    int stickFinger = -1;
    MatchManager match;
    readonly List<Point> points = new List<Point>();

    public void Setup(MatchManager m) { match = m; }
    public Vector2 Center(Button b) => new Vector2(Ui.W - b.Off.x, Ui.H - b.Off.y);
    public bool Held(Kind k) => Buttons[(int)k].Held;
    public bool Down(Kind k) => Buttons[(int)k].Down;

    public Pad Bits()
    {
        Pad p = Pad.None;
        if (Held(Kind.Yumruk)) p |= Pad.Punch;
        if (Held(Kind.Tekme)) p |= Pad.Kick;
        if (Held(Kind.Celme)) p |= Pad.Trip;
        if (Held(Kind.Korun)) p |= Pad.Guard;
        if (Held(Kind.Egil)) p |= Pad.Duck;
        if (Held(Kind.Kac)) p |= Pad.Dodge;
        if (Held(Kind.Super)) p |= Pad.Super;
        if (Held(Kind.Atis)) p |= Pad.Shot;
        if (Held(Kind.Ozel)) p |= Pad.Sig;
        if (Held(Kind.Tuzak)) p |= Pad.Trap;
        if (Held(Kind.Zipla)) p |= Pad.Jump;
        if (Held(Kind.KopruTut)) p |= Pad.Punch | Pad.Kick;   // köprü: iki düğme aynı anda
        if (Held(Kind.KopruCelme)) p |= Pad.Kick | Pad.Duck;
        if (Time.unscaledTime < slideUntil) p |= slideBits; // kaydırma: kısa süre tutulur ki ağda da kaybolmasın
        return p | Pad.Touch; // sade telefon düzeni (ağda da aynı yorumlansın)
    }

    void Update()
    {
        Ui.Refresh();
        if (!Enabled) return;
        Seat seat = null;
        foreach (var f in match.Fighters) if (f != null) foreach (var s in f.Seats) if (s.Input is TouchSeat) seat = s;
        bool active = seat != null && match.State != MatchManager.Phase.Menu && match.State != MatchManager.Phase.MatchEnd && match.State != MatchManager.Phase.Intro;
        foreach (var b in Buttons)
        {
            b.Down = false;
            b.Show = active && !b.Hidden;
        }
        if (!active) { Release(); return; }

        points.Clear();
        points.AddRange(Fake);
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
            points.Add(new Point { Id = t.fingerId, Pos = t.position, Began = t.phase == TouchPhase.Began });
        }
        if (Force && Input.GetMouseButton(0)) points.Add(new Point { Id = 99, Pos = Input.mousePosition, Began = Input.GetMouseButtonDown(0) });

        // Kalkan parmaklar
        foreach (var b in Buttons) if (b.Finger >= 0 && !Alive(b.Finger)) { b.Finger = -1; b.Held = false; }
        if (stickFinger >= 0 && !Alive(stickFinger)) { stickFinger = -1; StickOn = false; Stick = Vector3.zero; }
        spent.RemoveWhere(id => !Alive(id));

        foreach (var p in points)
        {
            Vector2 u = Ui.FromScreen(p.Pos);
            if (p.Id == stickFinger) { MoveStick(u); continue; }
            if (spent.Contains(p.Id)) continue;
            Button own = null;
            foreach (var b in Buttons) if (b.Finger == p.Id) own = b;
            if (own != null)
            {
                // parmak komşu düğmeye kaydı mı?
                foreach (var sl in Slides)
                {
                    if (sl.From != own.Kind) continue;
                    var to = Buttons[(int)sl.To];
                    if (!to.Show) continue;
                    // hedefe vardı ya da o yöne belirgin kaydırdı (yolun yarısında tetiklenir: daha çabuk)
                    Vector2 ax = (Center(to) - Center(own)).normalized, mv = u - own.From;
                    float along = Vector2.Dot(mv, ax), side = Mathf.Abs(ax.x * mv.y - ax.y * mv.x);
                    bool swiped = along >= 70f && side <= along * .5f;
                    if (!swiped && (u - Center(to)).magnitude > to.R * 1.05f) continue;
                    own.Held = false; own.Finger = -1; spent.Add(p.Id);
                    slideBits = sl.Bits; slideUntil = Time.unscaledTime + .12f;
                    break;
                }
                continue;
            }
            if (!p.Began) continue;
            Button hit = null; float best = 1.18f; // biraz taşmaya izin ver
            foreach (var b in Buttons) // önce köprüler (taşma payı yok)
                if (b.Show && b.Bridge && (u - Center(b)).magnitude < b.R) { hit = b; best = 0f; }
            if (hit == null)
                foreach (var b in Buttons)
                {
                    if (!b.Show || b.Bridge) continue;
                    float d = (u - Center(b)).magnitude / b.R;
                    if (d < best) { best = d; hit = b; }
                }
            if (hit != null && hit.Finger < 0)
            {
                hit.Finger = p.Id; hit.Held = hit.Down = true; hit.From = u;
            }
            else if (hit == null && stickFinger < 0 && u.x < Ui.W * .5f && u.y > 110f)
            {
                stickFinger = p.Id; StickOn = true; StickBase = u; MoveStick(u);
            }
        }
    }

    bool Alive(int id) { foreach (var p in points) if (p.Id == id) return true; return false; }

    void MoveStick(Vector2 u)
    {
        const float R = 88f;
        Vector2 d = u - StickBase;
        if (d.magnitude > R) { StickBase = u - d.normalized * R; d = u - StickBase; } // taban parmağı takip eder
        StickPos = u;
        float m = Mathf.InverseLerp(.16f, .85f, d.magnitude / R);
        Stick = m <= 0f ? Vector3.zero : new Vector3(d.x, 0, -d.y).normalized * m;
    }

    void Release()
    {
        foreach (var b in Buttons) { b.Held = b.Down = false; b.Finger = -1; }
        stickFinger = -1; StickOn = false; Stick = Vector3.zero;
        spent.Clear(); slideBits = Pad.None; slideUntil = 0f;
    }
}

public class TouchSeat : ISeatInput, IComboInput
{
    readonly TouchPad pad;
    public ComboDriver Combo { get; } = new ComboDriver();
    public TouchSeat(TouchPad p) { pad = p; }

    public SeatIntent Read(Fighter body, Seat seat)
    {
        var i = new SeatIntent { Stick = pad.Stick };
        Combo.Apply(ref i, body, pad.Bits());
        return i;
    }
}


