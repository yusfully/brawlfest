using UnityEngine;

/// Klavye tuş takımı: ayrı kol ve bacaklar.
public class KeyLayout
{
    public KeyCode[] Dir;   // yukarı, aşağı, sol, sağ
    public KeyCode[] Limbs; // sol kol, sağ kol, sol bacak, sağ bacak
    public KeyCode Guard, Duck, Dodge, Super, SpinPunch, SpinKick, Trip, Sig, Dive, Shot, Trap; // Super sonrası isteğe bağlı
    public string DirName, GuardName, DodgeName, DuckName;

    public static readonly KeyLayout Solo = new KeyLayout
    {
        Dir = new[] { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow }, DirName = "Oklar",
        Limbs = new[] { KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.F },
        Guard = KeyCode.LeftShift, GuardName = "Shift", Duck = KeyCode.Z, DuckName = "Z", Dodge = KeyCode.Space, DodgeName = "Boşluk", Super = KeyCode.R,
        SpinPunch = KeyCode.Q, SpinKick = KeyCode.W, Trip = KeyCode.E, Sig = KeyCode.X, Dive = KeyCode.C, Shot = KeyCode.V, Trap = KeyCode.B
    };
    /// İki kişi: klavyenin sol yarısı.
    public static readonly KeyLayout Left = new KeyLayout
    {
        Dir = new[] { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D }, DirName = "W A S D",
        Limbs = new[] { KeyCode.F, KeyCode.G, KeyCode.V, KeyCode.B },
        Guard = KeyCode.R, GuardName = "R", Duck = KeyCode.E, DuckName = "E", Dodge = KeyCode.T, DodgeName = "T", Super = KeyCode.Q
    };
    /// İki kişi: klavyenin sağ yarısı.
    public static readonly KeyLayout Right = new KeyLayout
    {
        Dir = new[] { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow }, DirName = "Oklar",
        Limbs = new[] { KeyCode.J, KeyCode.K, KeyCode.N, KeyCode.M },
        Guard = KeyCode.L, GuardName = "L", Duck = KeyCode.U, DuckName = "U", Dodge = KeyCode.I, DodgeName = "I", Super = KeyCode.O
    };

    public static KeyLayout For(int slot, int humans) => humans < 2 ? Solo : slot == 1 ? Left : Right;
    public string SuperName => Super.ToString();

    public KeyCode[] All()
    {
        var l = new System.Collections.Generic.List<KeyCode>(Dir);
        l.AddRange(Limbs);
        foreach (var k in new[] { Guard, Duck, Dodge, Super, SpinPunch, SpinKick, Trip, Sig, Dive, Shot, Trap }) if (k != KeyCode.None) l.Add(k);
        return l.ToArray();
    }

    public Pad Read()
    {
        Pad p = Pad.None;
        if (Input.GetKey(Limbs[0])) p |= Pad.LeftArm;
        if (Input.GetKey(Limbs[1])) p |= Pad.RightArm;
        if (Input.GetKey(Limbs[2])) p |= Pad.LeftLeg;
        if (Input.GetKey(Limbs[3])) p |= Pad.RightLeg;
        if (Input.GetKey(Guard)) p |= Pad.Guard;
        if (Input.GetKey(Duck)) p |= Pad.Duck;
        if (Input.GetKey(Dodge)) p |= Pad.Dodge;
        if (Input.GetKey(Super)) p |= Pad.Super;
        if (SpinPunch != KeyCode.None && Input.GetKey(SpinPunch)) p |= Pad.SpinPunch;
        if (SpinKick != KeyCode.None && Input.GetKey(SpinKick)) p |= Pad.SpinKick;
        if (Trip != KeyCode.None && Input.GetKey(Trip)) p |= Pad.Trip;
        if (Sig != KeyCode.None && Input.GetKey(Sig)) p |= Pad.Sig;
        if (Dive != KeyCode.None && Input.GetKey(Dive)) p |= Pad.Dive;
        if (Shot != KeyCode.None && Input.GetKey(Shot)) p |= Pad.Shot;
        if (Trap != KeyCode.None && Input.GetKey(Trap)) p |= Pad.Trap;
        return p;
    }
}

/// Kombolu girişi olan oyuncu (klavye / dokunmatik / ağ).
public interface IComboInput { ComboDriver Combo { get; } }

public class KeyboardSeat : ISeatInput, IComboInput
{
    public readonly KeyLayout Keys;
    public ComboDriver Combo { get; } = new ComboDriver();
    readonly float[] lastTap = { -9f, -9f, -9f, -9f };
    public KeyboardSeat(KeyLayout keys) { Keys = keys; }

    /// Yön ve çift basışla kaçma.
    public SeatIntent ReadRaw()
    {
        float x = (Input.GetKey(Keys.Dir[3]) ? 1 : 0) - (Input.GetKey(Keys.Dir[2]) ? 1 : 0);
        float z = (Input.GetKey(Keys.Dir[0]) ? 1 : 0) - (Input.GetKey(Keys.Dir[1]) ? 1 : 0);
        var i = new SeatIntent { Stick = Vector3.ClampMagnitude(new Vector3(x, 0, z), 1f) };
        for (int d = 0; d < 4; d++)
            if (Input.GetKeyDown(Keys.Dir[d]))
            {
                if (Time.unscaledTime - lastTap[d] < .26f)
                {
                    i.Dodge = true;
                    i.Stick = d == 0 ? Vector3.forward : d == 1 ? Vector3.back : d == 2 ? Vector3.left : Vector3.right;
                }
                lastTap[d] = Time.unscaledTime;
            }
        return i;
    }

    public SeatIntent Read(Fighter body, Seat seat)
    {
        var i = ReadRaw();
        Combo.Apply(ref i, body, Keys.Read());
        return i;
    }
}

/// Bot: mesafe tutar, hazırlanan vuruşu görüp doğru savunmayı seçer, açık bulunca kısa seri atar.
public class BotSeat : ISeatInput
{
    protected readonly MatchManager match;
    protected readonly float skill;
    public float SuperGuardChance => .1f + skill * .4f;
    readonly float[] holdUntil = new float[4];
    float retarget, nextMash, nextAct, seenAt = -9f, guardUntil, duckUntil, orbitFlip, queueAt, dodgeFlag = -9f, restUntil = -9f;
    int threat, queue, orbit = 1, arm, leg = 2;
    bool answered, retreat;

    public BotSeat(MatchManager m, float skill) { match = m; this.skill = skill; }

    /// 0 yok, 1 yukarıdan (yumruk), 2 ortadan (tekme), 3 alttan (çelme)
    static int Threat(Fighter t)
    {
        foreach (var l in t.Limbs)
            if (l.Attacking && l.Progress < l.ActiveEnd) return l.Move == Move.Celme ? 3 : l.Move == Move.Tekme || l.Move == Move.DonenTekme || l.Move == Move.UcanTekme ? 2 : 1;
        return 0;
    }

    public SeatIntent Read(Fighter self, Seat seat)
    {
        float now = Time.time;
        var i = new SeatIntent();
        if (now > nextMash) { nextMash = now + Random.Range(.12f, .3f); i.Mash = true; }
        if (self.BotTarget == null || self.BotTarget.KnockedOut || now > retarget) { self.BotTarget = match.PickTarget(self); retarget = now + Random.Range(3f, 6f); }
        var t = self.BotTarget;
        if (t == null) return i;
        Vector3 d = t.transform.position - self.transform.position; d.y = 0;
        float dist = d.magnitude;
        Vector3 dir = dist > .01f ? d / dist : self.transform.forward, side = new Vector3(-dir.z, 0, dir.x);
        bool waiting = match.Crowding(self, t) && dist > 1.5f;
        bool facing = Vector3.Dot(t.transform.forward, -dir) > .3f;

        // --- Savunma: hazırlığı görür, tepki süresi sonunda cevap verir
        int th = dist < 2.6f && facing ? Threat(t) : 0;
        if (th != threat) { threat = th; answered = th == 0; seenAt = now + Mathf.Lerp(.3f, .1f, skill) * Random.Range(.7f, 1.3f); }
        if (th != 0 && !answered && now >= seenAt)
        {
            answered = true;
            if (Random.value < .18f + skill * .42f)
            {
                int k = Random.value < .3f * (1f - skill) ? Random.Range(1, 4) : th; // acemi yanlış okur
                float r = Random.value;
                if (k == 3) { if (r < .65f) duckUntil = now + .5f; else Dodge(now); }
                else if (k == 2) { if (r < .62f) guardUntil = now + .45f; else Dodge(now); }
                else if (r < .45f) guardUntil = now + .45f;
                else if (r < .78f) duckUntil = now + .4f;
                else Dodge(now);
            }
        }

        // --- Hücum
        bool open = t.Recovering || t.Dizzy || t.Stunned || self.PunishReady;
        bool tired = self.Stamina < 28f;
        if (tired) retreat = true; else if (self.Stamina > 70f) retreat = false;
        bool defending = now < guardUntil || now < duckUntil;
        if (queue > 0 && now > queueAt && !defending)
        {
            queue--; queueAt = now + .34f; if (queue == 0) { nextAct = now + Mathf.Lerp(1.9f, 1.25f, skill); restUntil = now + 1f; }
            if (dist < 2.1f && !t.Down) Strike(ref i, self, t, now);
        }
        else if (queue == 0 && now > nextAct && now > restUntil && !waiting && !defending && !t.Down && (!retreat || open) && dist < 2f)
        {
            nextAct = now + Mathf.Lerp(1.7f, 1f, skill) * Random.Range(.7f, 1.4f) * (open ? .4f : 1f);
            if (t.IsGuarding && Random.value < .35f + skill * .4f) { if (self.SigReady && Random.value < .35f) Want(ref i, 1, Move.Dalis); else Want(ref i, leg = 5 - leg, Move.Celme); }
            else if (t.Ducking && Random.value < .4f + skill * .4f) Hold(leg = 5 - leg, now + .05f);
            else if (t.Dizzy && Random.value < .7f) Hold(arm = 1 - arm, now + Random.Range(.8f, 1.1f));
            else { queue = Random.Range(0, 2 + Mathf.RoundToInt(skill)); queueAt = now + .34f; Strike(ref i, self, t, now); }
        }
        if (!waiting && dist < 2.4f && !t.Down && self.SigReady && !retreat && (open || t.IsGuarding || Random.value < .3f) && Random.value < Time.deltaTime * (.05f + skill * .18f)) Want(ref i, 1, t.IsGuarding ? Move.Dalis : PickSpecial());

        // --- Ayak oyunu: menzilin ucunda dolan, açık görünce gir, nefes bitince çekil
        if (now > orbitFlip) { orbitFlip = now + Random.Range(1.2f, 2.8f); orbit = Random.value < .5f ? -1 : 1; }
        if (t.Unlockable) restUntil = Mathf.Max(restUntil, now + .5f);
        float keep = waiting ? 3.6f : now < restUntil ? 2.7f : retreat && !open ? 3.1f : open || queue > 0 ? 1.25f : now > nextAct - .25f ? 1.45f : 2.2f;
        i.Stick = Vector3.ClampMagnitude(dir * Mathf.Clamp((dist - keep) * 1.5f, -.75f, 1f) + side * (orbit * (open || queue > 0 ? .08f : .34f)), 1f);
        Vector3 pos = self.transform.position; pos.y = 0;
        if (pos.magnitude > match.ArenaHalf * .8f && !open) i.Stick = Vector3.ClampMagnitude(i.Stick - pos.normalized * .9f, 1f);

        if (dodgeFlag == now && self.CanDodge) { i.Dodge = true; i.Stick = (side * orbit - dir * .25f).normalized; }
        i.Special = now < guardUntil; i.Duck = now < duckUntil && !i.Special;
        foreach (int l in seat.Limbs) i.SetHeld(l, now < holdUntil[l]);
        if (match.UnionOpenFor(self) && self.Super >= match.tuning.unionMin && Random.value < Time.deltaTime * (3f + skill * 4f)) i.Super = true;
        if (self.Super >= 100f && !self.SuperSpent && (match.humans == 0 || match.RoundAge > 30f) && dist < 3.5f && Random.value < Time.deltaTime * (.3f + skill)) i.Super = true;
        return i;
    }

    void Dodge(float now) { dodgeFlag = now; }
    void Hold(int l, float until) { holdUntil[l] = until; }
    static void Want(ref SeatIntent i, int limb, Move m) { i.HasWant = true; i.WantLimb = limb; i.WantMove = m; }
    /// Botlar dört özel hareketten birini seçer.
    static Move PickSpecial() { float r = Random.value; return r < .35f ? Move.Ozel : r < .5f ? Move.KomboYumruk : r < .65f ? Move.KomboTekme : r < .85f ? Move.Firlat : Move.Tuzak; }

    void Strike(ref SeatIntent i, Fighter self, Fighter t, float now)
    {
        float r = Random.value;
        if (r < .58f) Hold(arm = 1 - arm, now + .05f);
        else if (r < .8f) Hold(leg = 5 - leg, now + .05f);
        else if (r < .9f) Want(ref i, leg = 5 - leg, Move.Celme);
        else Hold(arm = 1 - arm, now + Random.Range(.55f, .9f)); // koca yumruk: hazırlığı görünür
    }
}
