using UnityEngine;

/// Bir karedeki tuşlar (bit alanı). Telefonda Punch/Kick, klavyede ayrı kol ve bacak bitleri kullanılır.
[System.Flags]
public enum Pad
{
    None = 0, Punch = 1, Kick = 2, DodgeGuard = 4, // telefon: 3 tuş
    LeftArm = 8, RightArm = 16, LeftLeg = 32, RightLeg = 64,
    Guard = 128, Dodge = 256, SpinPunch = 512, SpinKick = 1024, Trip = 2048, Super = 4096, Sig = 8192, Dive = 16384, Duck = 32768, Shot = 65536, Trap = 131072, Touch = 262144, Jump = 524288, ComboPunch = 1048576, ComboKick = 2097152
}

/// Tuşları hareketlere çevirir (Y = herhangi yumruk, T = herhangi tekme).
///  Düz:  Y yumruk (basılı: koca)   T tekme (basılı: dönen)   Ç çelme
///  Çubuğu rakipten geri çek: KORUN (tam vuruş anında çekersen savuşturur)
///  Geri -> ileri + Y: KOMBO YUMRUK | + T: KOMBO TEKME | + Ç: ÖZEL TUTUŞ (karakterin imza hareketi)
///  Eğil  -> Y: APARKAT  | Eğil -> Ç: FIRLAT | Kaç -> Y: DÖNEN YUMRUK | Kaç -> T: UÇAN TEKME
///  Y Y T: dönen tekmeyle bitir | T T Y: koca yumrukla bitir
public class ComboDriver
{
    const float Gap = .62f;
    string seq = "";
    float lastPress = -9f, dodgedAt = -9f, duckAt = -9f, backSince = -9f, backAt = -9f, motionAt = -9f;
    Pad prev;
    bool guarding;
    readonly bool[] block = new bool[4];
    int arm = 1, leg = 3;
    public string Last = "";     // ekranda göstermek için son kombo
    public float LastAt = -9f;

    public void Apply(ref SeatIntent i, Fighter b, Pad p)
    {
        float now = Time.unscaledTime;
        Pad down = p & ~prev;
        prev = p;
        const Pad Arms = Pad.LeftArm | Pad.RightArm | Pad.Punch, Legs = Pad.LeftLeg | Pad.RightLeg | Pad.Kick;
        if ((down & (Arms | Legs)) != 0) i.Mash = true;
        bool touch = (p & Pad.Touch) != 0;
        if ((down & Pad.Jump) != 0) i.Jump = true;
        // Telefon: VUR/TEKME basar basmaz vurur; öbürü 60 ms içinde gelirse başlayan vuruş kesilir, ikili hareket çıkar
        // Telefonda parmak kaydırma (TUZAK / DÖNEN YUMRUK / DÖNEN TEKME): bekleyen tek basışı unut, isabet etmemiş düz vuruşu kes
        if (touch && (down & (Pad.SpinPunch | Pad.SpinKick | Pad.Trap | Pad.ComboPunch | Pad.ComboKick)) != 0) { if (b != null) b.CancelPlain(); }
        if ((p & Pad.Super) != 0 && (down & Pad.Super) != 0)
        {
            // telefonda büyük düğme SÜPER: doluysa hemen; dolmamışken basılı tutunca tuzak
            if (b == null || b.SuperReady) i.Super = true;
            else if (touch) { superDownAt = now; superWait = true; }
            else Want(ref i, arm, b.SigReady ? Move.Ozel : Move.Dalis, "ÖZEL TUTUŞ");
        }
        if (superWait && b != null)
        {
            if ((p & Pad.Super) != 0 && now - superDownAt >= .4f) { superWait = false; if (b.TrapReady) Want(ref i, leg, Move.Tuzak, "TUZAK"); }
            else if ((p & Pad.Super) == 0)
            {
                superWait = false; // özel tutuş ve atış artık kendi küçük düğmelerinde
                if (b.match != null) b.match.Popup("SÜPER DOLMADI", b.transform.position + Vector3.up * 1.2f, Color.gray, .6f);
            }
        }
        if ((down & Pad.Dodge) != 0) i.Dodge = true;

        // Telefon: yönle kaç, yönsüz basılı = gard
        if ((down & Pad.DodgeGuard) != 0) { if (i.Stick.sqrMagnitude > .06f) i.Dodge = true; else guarding = true; }
        if ((p & Pad.DodgeGuard) == 0 || (down & (Arms | Legs)) != 0) guarding = false;
        bool guard = guarding || (p & Pad.Guard) != 0;
        bool duck = (p & Pad.Duck) != 0;
        if (duck) { i.Duck = true; guard = false; }
        // Geri çekme: yakındaki rakibe göre geri = korunma; geri -> ileri = özel hareket kapısı
        const Pad Hits = Pad.Punch | Pad.Kick | Pad.Trip | Pad.Sig | Pad.Dive | Pad.SpinPunch | Pad.SpinKick | Pad.ComboPunch | Pad.ComboKick;
        bool back = false;
        if ((down & (Hits | Arms | Legs)) != 0) lastHit = now;
        if (b != null && b.ToThreat(3.6f, out Vector3 to, out float gap))
        {
            float dot = i.Stick.sqrMagnitude > .2f ? Vector3.Dot(i.Stick.normalized, to) : 0f;
            if (dot < -.6f)
            {
                if (backSince < 0f) backSince = now;
                backAt = now;
                // geri çekmek yalnız biri vurmaya hazırlanırken korunur; yoksa karakter dönüp kaçar
                back = gap < 3f && b.Threat != null && (p & (Hits | Arms | Legs)) == 0 && now - lastHit > .28f && !duck;
                // telefonda ayrı eğil düğmesi yok: alttan çelme gelirken geri çekmek eğiltir
                if (back && touch && b.match != null && b.match.DangerTo(b) == 3) { duck = true; i.Duck = true; back = false; }
            }
            else
            {
                if (dot > .55f && backSince >= 0f && backAt - backSince > .07f && now - backAt < .45f) motionAt = now;
                if (now - backAt > .45f || dot > .55f) backSince = -9f;
            }
        }
        else backSince = -9f;
        Backing = back;
        if (guard || back) i.Special = true;
        if ((down & Pad.Duck) != 0) { duckAt = now; seq = ""; }
        if (i.Dodge || b != null && b.Dodging) { dodgedAt = now; motionAt = duckAt = -9f; }
        State = now - dodgedAt < DodgeWindow ? 3 : now - motionAt < Link ? 1 : duck || now - duckAt < Link ? 2 : 0;
        if (now - lastPress > Gap) seq = "";

        if ((down & Pad.SpinPunch) != 0) Want(ref i, arm = 1 - arm, Move.DonenYumruk, "DÖNEN YUMRUK");
        if ((down & Pad.SpinKick) != 0) { Want(ref i, leg = 5 - leg, Move.DonenTekme, "DÖNEN TEKME"); i.WantAir = true; } // hızlı, alçak, yerdekine de vurur
        // Telefonda YUMRUK → TEKME kaydır: yumruk kombosu · TEKME → YUMRUK kaydır: tekme kombosu
        if ((down & Pad.ComboPunch) != 0) Want(ref i, arm, Move.KomboYumruk, "YUMRUK-TEKME");
        if ((down & Pad.ComboKick) != 0) Want(ref i, leg, Move.KomboTekme, "TEKME-YUMRUK");
        if ((down & Pad.Trip) != 0)
        {
            if (State == 1) { Want(ref i, arm, b == null || b.SigReady ? Move.Ozel : Move.Dalis, "ÖZEL TUTUŞ"); motionAt = -9f; }
            else if (State == 2) { Want(ref i, arm, Move.Firlat, "FIRLAT"); duckAt = -9f; }
            else Want(ref i, leg = 5 - leg, Move.Celme, "ÇELME");
        }

        if ((down & Pad.Sig) != 0) Want(ref i, arm, Move.Ozel, "ÖZEL TUTUŞ");
        if ((down & Pad.Shot) != 0) Want(ref i, arm, Move.Firlat, "ATIŞ");
        if ((down & Pad.Trap) != 0) Want(ref i, leg, Move.Tuzak, "TUZAK");
        if ((down & Pad.Dive) != 0) Want(ref i, arm, Move.Dalis, "TUTMA");
        // rakibin dibindeyken YUMRUK: TUTMA (yakala, yere yatır, üç yumruk)
        bool grab = (down & (Pad.Punch | Pad.LeftArm | Pad.RightArm)) != 0 && State == 0 && !duck && b != null && b.CanCloseGrab();
        if (grab) Want(ref i, arm, Move.Dalis, "TUTMA");
        else
        {
            if ((down & Pad.Punch) != 0) Press(ref i, arm = 1 - arm, now, guard, b);
            if ((down & Pad.LeftArm) != 0) Press(ref i, arm = 0, now, guard, b);
            if ((down & Pad.RightArm) != 0) Press(ref i, arm = 1, now, guard, b);
        }
        if ((down & Pad.Kick) != 0)
        {
            Press(ref i, leg = 5 - leg, now, guard, b);
        }
        if ((down & Pad.LeftLeg) != 0) Press(ref i, leg = 2, now, guard, b);
        if ((down & Pad.RightLeg) != 0) Press(ref i, leg = 3, now, guard, b);

        bool[] held = { (p & Pad.LeftArm) != 0, (p & Pad.RightArm) != 0, (p & Pad.LeftLeg) != 0, (p & Pad.RightLeg) != 0 };
        if ((p & Pad.Punch) != 0) held[arm] = true;
        if ((p & Pad.Kick) != 0) held[leg] = true;
        for (int l = 0; l < 4; l++)
        {
            if (!held[l]) block[l] = false;
            else if (!block[l] && !guard && !duck) i.SetHeld(l, true);
        }
    }

    const float Link = .6f, DodgeWindow = .7f;
    float lastHit = -9f, superDownAt = -9f, kickTapAt = -9f;
    bool superWait;
    
    public bool Backing { get; private set; } // geri çekerek korunuyor
    /// 0 düz, 1 geri-ileri, 2 eğilmeden, 3 kaçıştan: düğmeler o an ne çıkaracağını yazar.
    public int State { get; private set; }

    void Press(ref SeatIntent i, int limb, float now, bool guard, Fighter b)
    {
        lastPress = now;
        bool punch = limb < 2;
        if (State == 3) { Want(ref i, limb, punch ? Move.DonenYumruk : Move.UcanTekme, punch ? "DÖNEN YUMRUK" : "UÇAN TEKME"); dodgedAt = -9f; return; }
        if (State == 1)
        {
            if (!punch) { Want(ref i, limb, Move.KomboTekme, "TEKME-YUMRUK"); motionAt = -9f; return; }
            Want(ref i, limb, Move.KomboYumruk, "YUMRUK-TEKME"); motionAt = -9f; return;
        }
        if (State == 2)
        {
            Want(ref i, limb, punch ? Move.KocaYumruk : Move.Celme, punch ? "APARKAT" : "ÇELME"); duckAt = -9f; return;
        }
        if (punch)
        {
            if (seq == "TT") Want(ref i, limb, Move.KocaYumruk, "KOCA YUMRUK");
            else if (seq.Length < 4) seq += "Y";
        }
        else
        {
            if (seq == "YY") Want(ref i, limb, Move.DonenTekme, "DÖNEN TEKME");
            else if (seq.Length < 4) seq += "T";
        }
    }

    void Want(ref SeatIntent i, int limb, Move m, string name)
    {
        i.HasWant = true; i.WantLimb = limb; i.WantMove = m;
        block[limb] = true; // aynı basış ayrıca normal vuruş çıkarmasın
        seq = "*"; // aynı seri sürerken ikinci özel çıkmasın; ara verince sıfırlanır
        if (name != "") { Last = name; LastAt = Time.unscaledTime; Analiz.Say(name); }
    }
}
