using System.Collections.Generic;
using UnityEngine;

public class LimbState
{
    public bool Held, Heavy, Connected;
    public bool Air; // telefondaki hızlı, alçak dönen tekme: kısa hazırlık, yerdekine de vurur
    public Move Move;
    public bool Spin => Move == Move.DonenTekme || Move == Move.DonenYumruk;
    public float Charge, Timer, Length, Damage, Knock, Reach, FullCharge, Cooldown;
    public Seat Owner;
    public readonly HashSet<Fighter> Hit = new HashSet<Fighter>();
    public bool Attacking => Timer > 0f;
    public float Progress => Length > 0f ? 1f - Timer / Length : 0f;
    /// Hazırlığın bittiği ve vuruşun söndüğü an (0..1): rakip hazırlığı görüp cevap verir.
    public float Wind => Air ? .2f : WindOf(Move);
    public float ActiveEnd => Air ? .74f : EndOf(Move);
    static float WindOf(Move m) => m == Move.Yumruk ? .2f : m == Move.Tekme ? .34f : m == Move.KocaYumruk ? .42f : m == Move.Celme ? .36f : m == Move.UcanTekme ? .18f : .32f;
    static float EndOf(Move m) => m == Move.Yumruk ? .5f : m == Move.Tekme ? .54f : m == Move.KocaYumruk ? .6f : m == Move.Celme ? .68f : m == Move.UcanTekme ? .6f : .78f;
    public bool Winding => Attacking && Progress < Wind;
    public bool Live => Attacking && Progress >= Wind && Progress < ActiveEnd;
    public float Extend
    {
        get
        {
            if (Timer <= 0f) return 0f;
            float t = Progress, w = Wind;
            if (Spin || Move == Move.Celme)
                return t < w ? 0f : t < w + .08f ? (t - w) / .08f : t < ActiveEnd ? 1f : 1f - (t - ActiveEnd) / (1f - ActiveEnd);
            // Geri çekilir, çarpar, kısa asılı kalır, yumuşak döner
            float pull = Heavy ? .5f : .3f;
            if (t < w) return -pull * Mathf.Sin(t / w * Mathf.PI * .5f);
            float u = (t - w) / (1f - w);
            if (u < .14f) { float k = 1f - u / .14f; return Mathf.Lerp(1.06f, -pull, k * k * k); }
            if (u < .36f) return 1.06f;
            float r = (u - .36f) / .64f;
            return (1f - r * r * (3f - 2f * r)) * 1.06f;
        }
    }
    public float Buffered = -9f;
    public void Clear() { Buffered = -9f; Held = Heavy = Connected = Air = false; Charge = Timer = Cooldown = 0f; }
}

/// Uzuvları farklı kişilerce yönetilen Muay Thai'ci.
public partial class Fighter : MonoBehaviour
{
    public int Side { get; private set; }
    public int Team;   // takım modunda 0 kırmızı / 1 mavi, tek modda Side ile aynı
    public bool SameTeam(Fighter o) => o != this && o.Team == Team;
    public string DisplayName { get; private set; }
    public void Rename(string n) { DisplayName = n; }

    // ---- Ağ kuklası: katılan oyuncunun ekranındaki boksör ----
    float koTime, koTurn = 1f; Quaternion koFrom, koTo;
    public float KoTime => KnockedOut ? koTime : 0f;
    public int ComboCount => Time.time - comboTime < 1.1f ? combo : 0;
    public bool Puppet { get; private set; }
    public int NetOwner = -1;   // ağ oyuncusu kimliği, bot -1
    Vector3 netPos, netVel; Quaternion netRot = Quaternion.identity; bool netFresh;
    public Vector3 VisualVelocity => Puppet ? netVel : Staged ? stageVel : Body != null ? Body.linearVelocity : Vector3.zero;

    public void MakePuppet(float maxHp)
    {
        Puppet = true; MaxHp = maxHp; Hp = HpLag = maxHp;
        Body.isKinematic = true;
        Body.interpolation = RigidbodyInterpolation.None;
        GetComponent<Collider>().enabled = false;
    }

    static short Q(float v) => (short)Mathf.Clamp(v * 200f, short.MinValue, short.MaxValue);
    static void W(System.IO.BinaryWriter w, Vector3 v) { w.Write(Q(v.x)); w.Write(Q(v.y)); w.Write(Q(v.z)); }
    static Vector3 V(System.IO.BinaryReader r) => new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 200f;

    public void NetWrite(System.IO.BinaryWriter w)
    {
        W(w, transform.position);
        var q = transform.rotation;
        w.Write((sbyte)(q.x * 127)); w.Write((sbyte)(q.y * 127)); w.Write((sbyte)(q.z * 127)); w.Write((sbyte)(q.w * 127));
        W(w, Staged ? stageVel : Body.isKinematic ? Vector3.zero : Body.linearVelocity);
        w.Write((ushort)Mathf.Clamp(Hp * 10f, 0, 65535)); w.Write((byte)Super); w.Write((byte)Mathf.Clamp(Guard, 0, 255)); w.Write((byte)Stamina);
        int f = (KnockedOut ? 1 : 0) | (Dizzy ? 2 : 0) | (LyingDown ? 4 : 0) | (Dodging ? 8 : 0) | (guardHeld[0] > 0f ? 16 : 0) | (guardHeld[1] > 0f ? 32 : 0) | (Whirling ? 64 : 0) | (Dancing ? 128 : 0) | (freezeT > 0f ? 256 : 0) | ((int)Pose << 9) | (Flat ? 4096 : 0) | (Ducking ? 8192 : 0) | (SuperSpent ? 16384 : 0) | (sigCd <= 0f ? 32768 : 0);
        w.Write((ushort)f);
        w.Write((byte)Mathf.Clamp(transform.localScale.x * 100f, 0, 255));
        w.Write((byte)Gesture);
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            w.Write((byte)((l.Attacking ? 128 : 0) | (l.Heavy ? 64 : 0) | (l.Air ? 32 : 0) | (int)l.Move));
            if (l.Attacking) { w.Write((byte)(l.Progress * 255)); w.Write((byte)(l.Length * 200)); w.Write((byte)Mathf.Clamp(l.Reach * 60, 0, 255)); }
            else w.Write((byte)(l.Charge * 255));
        }
    }

    public void NetRead(System.IO.BinaryReader r)
    {
        netPos = V(r);
        netRot = new Quaternion(r.ReadSByte(), r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
        netVel = V(r);
        float hp = r.ReadUInt16() / 10f;
        if (hp < Hp - .01f) hpLagWait = .45f;
        if (hp > HpLag) HpLag = hp;
        Hp = hp; Super = r.ReadByte(); Guard = r.ReadByte(); Stamina = r.ReadByte();
        int f = r.ReadUInt16();
        KnockedOut = (f & 1) != 0;
        dizzyTimer = (f & 2) != 0 ? 1f : 0f; downTimer = (f & 4) != 0 ? 1f : 0f; dodgeTimer = (f & 8) != 0 ? .1f : 0f;
        guardHeld[0] = (f & 16) != 0 ? 1f : 0f; guardHeld[1] = (f & 32) != 0 ? 1f : 0f;
        whirlT = (f & 64) != 0 ? 1f : 0f; danceT = (f & 128) != 0 ? 1f : 0f; freezeT = (f & 256) != 0 ? .05f : 0f; Pose = (SigPose)Mathf.Clamp((f >> 9) & 7, 0, 6); flatT = (f & 4096) != 0 ? 1f : 0f; Ducking = (f & 8192) != 0; SuperSpent = (f & 16384) != 0; sigCd = (f & 32768) != 0 ? 0f : 1f;
        transform.localScale = Vector3.one * Mathf.Max(.3f, r.ReadByte() / 100f);
        Gesture = Mathf.Clamp(r.ReadByte(), 0, Gestures.Last);
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            int b = r.ReadByte();
            l.Heavy = (b & 64) != 0; l.Air = (b & 32) != 0; l.Move = (Move)Mathf.Clamp(b & 31, 0, 8);
            if ((b & 128) != 0)
            {
                float pr = r.ReadByte() / 255f; l.Length = Mathf.Max(.05f, r.ReadByte() / 200f); l.Reach = r.ReadByte() / 60f;
                l.Timer = Mathf.Max(.001f, l.Length * (1f - pr)); l.Charge = 0f;
            }
            else { l.Charge = r.ReadByte() / 255f; l.Timer = 0f; }
        }
        visual.SetBruise(1f - Hp / MaxHp);
        if (!netFresh || (netPos - transform.position).sqrMagnitude > 16f) { netFresh = true; transform.SetPositionAndRotation(netPos, netRot); }
    }

    void PuppetUpdate()
    {
        float dt = Time.deltaTime;
        koTime = KnockedOut ? koTime + dt : 0f;
        if (Hp < HpLag) { hpLagWait -= dt; if (hpLagWait <= 0f) HpLag = Mathf.MoveTowards(HpLag, Hp, MaxHp * .6f * dt); }
        float k = 1f - Mathf.Exp(-20f * dt);
        netPos += netVel * dt * .6f; // paketler arası küçük tahmin
        transform.position = Vector3.Lerp(transform.position, netPos, k);
        transform.rotation = Quaternion.Slerp(transform.rotation, netRot, k);
        if (freezeT > 0f) { freezeT -= dt; return; }
        foreach (var l in Limbs) if (l.Timer > 0f) l.Timer -= dt;
    }

    public void NetHit(Vector3 dir, float power, int limb)
    {
        visual.Hit(dir, Mathf.Clamp(power, 0f, 3f), Mathf.Clamp(limb, 0, 3));
        visual.Freeze(.06f, .06f);
        if (!IsHuman) return;
        match.Shake(.06f + power * .12f);
        match.CameraKick(dir, .1f + power * .2f);
    }

    public void NetReset(Twist t) { netFresh = false; KnockedOut = false; foreach (var l in Limbs) l.Clear(); visual.ResetFor(t); }

    public Color SideColor { get; private set; }
    public readonly List<Seat> Seats = new List<Seat>();
    public readonly LimbState[] Limbs = { new LimbState(), new LimbState(), new LimbState(), new LimbState() };
    public float MaxHp { get; private set; }
    public CharacterKit Kit { get; private set; }
    public float MaxGuard { get; private set; }
    public float Super { get; private set; } // 0..100
    public float Hp { get; private set; }
    public float Guard { get; private set; }
    public bool KnockedOut { get; private set; }
    public float Stamina { get; private set; } = 100f; // nefes
    public bool Ducking { get; private set; }          // eğildi: çelmeyi tutar, yumruk üstünden geçer
    bool spent; public bool OwnSpent => spent;
    public bool SuperSpent { get => spent; private set => spent = value; } // her raunt bir süper: kullanınca o raunt dolmaz, sonraki raunt yeniden dolar
    public int SuperUses; public const int MaxSupers = 2;
    public bool SuperReady => Super >= 100f && !spent;
    public void NewRoundSuper() { spent = false; } // yeni raunt: süper yeniden dolabilir
    // ---- Süperden korunma ----
    bool superGuard; bool? botGuard;
    public void BeginSuperGuard() { superGuard = false; botGuard = null; }
    /// Sahne sırasında korunma denendi mi: geri çek, KORUN ya da EĞİL.
    public bool PollSuperGuard(Vector3 from)
    {
        if (superGuard || KnockedOut) return superGuard;
        bool g = false;
        foreach (var s in Seats)
        {
            if (s.Input is BotSeat bs) { if (botGuard == null) botGuard = Random.value < bs.SuperGuardChance; g |= botGuard.Value; continue; }
            var it = Staged || Puppet ? s.Input.Read(this, s) : s.Intent;
            Vector3 d = transform.position - from; d.y = 0;
            g |= it.Special || it.Duck || it.Stick.sqrMagnitude > .25f && d.sqrMagnitude > .01f && Vector3.Dot(it.Stick.normalized, d.normalized) > .5f;
        }
        if (g) { superGuard = true; match.Popup("KORUNDU!", transform.position + Vector3.up * .9f, new Color(.45f, .75f, 1f), 1.2f); Sfx.Play(Sfx.Kind.Block, transform.position); Fx.Ring(transform.position, 3f, new Color(.45f, .75f, 1f)); }
        return superGuard;
    }
    public bool SuperGuarded => superGuard;

    // ---- Kilitlenme koruması ----
    int chainN; float chainAt = -9f, freeUntil = -9f;
    public bool Unlockable => Time.time < freeUntil;
    public bool SigCooling => sigCd > 0f;
    /// Korunulacak rakip: o an vuruş yapan en yakın rakip (arkadan gelen dahil), yoksa en yakın rakip.
    [System.NonSerialized] public Fighter Threat; float backTurnAt = -9f;
    /// Saldırı ne kadar önce başladı (hazırlanan vuruş: şimdi).
    public float AttackAge { get { float a = 0f; foreach (var l in Limbs) if (l.Attacking) a = Mathf.Max(a, l.Length - l.Timer); return a; } }
    public bool UnderThreat(float range)
    {
        foreach (var o in match.Fighters)
        {
            if (o == null || o == this || o.KnockedOut || o.SameTeam(this) || !(o.AnyAttack || o.AnyCharge)) continue;
            Vector3 d = o.transform.position - transform.position; d.y = 0;
            if (d.magnitude < range) return true;
        }
        return false;
    }
    public bool ToThreat(float range, out Vector3 dir, out float gap)
    {
        Fighter best = null; float bd = range;
        foreach (var o in match.Fighters)
        {
            if (o == null || o == this || o.KnockedOut || o.SameTeam(this) || !(o.AnyAttack || o.AnyCharge)) continue;
            Vector3 d = o.transform.position - transform.position; d.y = 0;
            if (d.magnitude < bd) { bd = d.magnitude; best = o; }
        }
        Threat = best;
        if (best == null) return ToEnemy(range, out dir, out gap);
        dir = best.transform.position - transform.position; dir.y = 0; gap = dir.magnitude;
        if (gap < .01f) return false;
        dir /= gap; return true;
    }
    /// En yakın rakibin yönü ve uzaklığı.
    public bool ToEnemy(float range, out Vector3 dir, out float gap)
    {
        dir = Vector3.zero; gap = 99f;
        var e = match.NearestEnemy(this, range);
        if (e == null) return false;
        dir = e.transform.position - transform.position; dir.y = 0; gap = dir.magnitude;
        if (gap < .01f) return false;
        dir /= gap; return true;
    }
    float staminaWait;
    /// Nefes harcar; yetmiyorsa false (yine de biter).
    bool Spend(float v) { bool ok = Stamina >= v; Stamina = Mathf.Max(0f, Stamina - v); staminaWait = .45f; return ok; }
    public bool Dizzy => dizzyTimer > 0f && !KnockedOut;
    public bool Stunned => stunTimer > 0f;
    public bool Down => downTimer > 0f && !KnockedOut;
    public bool AnyAttack { get { foreach (var l in Limbs) if (l.Attacking) return true; return false; } }
    public bool AnyCharge { get { foreach (var l in Limbs) if (l.Charge > .12f) return true; return false; } }
    public float LegDisagree { get; private set; } // 0 uyumlu .. 1 tam ters
    public Rigidbody Body { get; private set; }
    public float HalfHeight => .9f;
    public bool GuardArm(int limb) => guardHeld[limb] > 0f;
    public Vector3 LegStick(int limb) => transform.InverseTransformDirection(legStick[limb - 2]);

    Tuning tune;
    public MatchManager match;
    FighterVisual visual;
    readonly float[] guardHeld = new float[2];
    readonly Vector3[] legStick = new Vector3[2];
    readonly float[] jumpPress = { -9f, -9f };
    Vector3 armAim;
    float poisonTimer; float dizzyTimer, stunTimer, downTimer, slowTimer, fenceCooldown, splitTimer, lastHitTime;
    float giantT, whirlT, whirlTick, danceT, peelAt = -9f; int slippers; float slipperT;
    public bool Whirling => whirlT > 0f;
    public bool Dancing => danceT > 0f && !KnockedOut;
    readonly Dictionary<Fighter, float> bumpAt = new Dictionary<Fighter, float>();
    Vector3 loco, impulse;   // yürüme ve savrulma ayrı: yürümek savrulmayı yutmaz
    float freezeT, pendingUp;
    public float HpLag { get; private set; }
    float hpLagWait;

    /// Savrulma / hamle itişi.
    public void Push(Vector3 v)
    {
        impulse += new Vector3(v.x, 0, v.z);
        if (v.y <= 0f) return;
        if (freezeT > 0f) pendingUp += v.y; else Body.AddForce(Vector3.up * v.y, ForceMode.VelocityChange);
    }

    /// Yalnızca bu boksörü darbe anında kısa süre dondurur (oyunun geri kalanı akar).
    public void HitFreeze(float t) => freezeT = Mathf.Max(freezeT, t);

    float poiseUntil;
    /// Bu cihazın oyuncusuysa açtığı süsleri giydir.
    public void WearRewards()
    {
        if (visual == null) return;
        visual.Wear(Progress.Glove, Progress.Has(Progress.Kind.Kemer), Progress.Has(Progress.Kind.Aura), Progress.Has(Progress.Kind.Tac), Progress.Has(Progress.Kind.Pelerin));
        visual.WearMore(AccessoryMask());
    }
    static readonly Progress.Kind[] Accs = { Progress.Kind.Gozluk, Progress.Kind.Biyik, Progress.Kind.Papyon, Progress.Kind.Kulaklik, Progress.Kind.Kolye, Progress.Kind.Hale, Progress.Kind.Boynuz, Progress.Kind.Kanat, Progress.Kind.ParitiSapka, Progress.Kind.CicekTac };
    public static int AccessoryMask() { int m = 0; for (int i = 0; i < Accs.Length; i++) if (Progress.Has(Accs[i])) m |= 1 << i; return m; }
    public bool IsHuman { get { foreach (var x in Seats) if (x.HumanSlot > 0) return true; return false; } }

    /// Kontrol kaybı kapısı: peş peşe sersemletip kilitlemeyi engeller.
    bool Lose(float seconds)
    {
        if (Time.time < poiseUntil) return false;
        poiseUntil = Time.time + seconds + tune.poise;
        return true;
    }

    float safeTimer, comboTime, hurtTime = -9f;
    int combo;
    int legClaim = -1; float legClaimUntil = -9f;
    /// Botlar arası bacak sırası: aynı anda tek bacak kalksın.
    public bool ClaimLeg(int l, float seconds)
    {
        if (Time.time < legClaimUntil && legClaim != l) return false;
        if (Limbs[5 - l].Attacking || Limbs[5 - l].Charge > 0f) return false;
        legClaim = l; legClaimUntil = Time.time + seconds;
        return true;
    }
    public float Power { get; private set; } = 1f;
    public bool PunishReady => Time.time < punishUntil;
    public bool CanDodge => dodgeCooldown <= 0f;
    public bool IsGuarding => guardHeld[0] > 0f || guardHeld[1] > 0f;
    public bool Tripping => TrippingLeg >= 0;
    /// Iskalayıp açıkta kaldı mı?
    public bool Recovering { get { foreach (var l in Limbs) if (!l.Attacking && l.Cooldown > .1f) return true; return false; } }

    /// Zor mod takviyesi.
    public void Boost(float hp, float power) { MaxHp *= hp; Power = power; }
    /// Alınan hasar çarpanı (defans yükseltmesi: 1 = normal).
    public float Armor = 1f;
    /// Mağazadan alınan süper dolum çarpanı ve vuruş stili (Shop.Ates…).
    public float SuperMul = 1f; public int HitStyle, HitStyleLv = 1;
    /// Hareket yükseltmeleri (Upgrades.Up sırası); botlarda null.
    public int[] UpLv;
    public float U(Upgrades.Up u) => Upgrades.Mul(UpLv, u);
    /// Özel hareketin versiyonu (0 temel … 5 efsane).
    public int V(Upgrades.Up u) => UpLv == null ? 0 : UpLv[(int)u];
    /// Son atılan emoji (Emoji.cs) ve zamanı.
    public int Emote = -1; public float EmoteAt = -99f;
    /// Özel hareket kademesi (karakter seviyesiyle 1→3).
    public int Tier = 1;

    float dodgeTimer, dodgeCooldown, punishUntil = -9f;
    Vector3 dodgeDir;
    public bool Dodging => dodgeTimer > 0f;
    public Fighter BotTarget;
    int wantLimb = -1; Move wantMove; float wantUntil = -9f; bool wantAir;
    bool groundHit; // bu yere düşüşte hızlı dönen tekmeyi yedi mi (yerdekine tek vuruş)
    float buffTimer, slamTime, slipTime;
    bool slamming;
    Vector3 contact;
    float stepDist, splatTime = -9f;
    Seat lastHitSeat;
    Fighter lastHitTarget;
    static readonly Collider[] Hits = new Collider[32];

    public void Init(MatchManager m, int side, int look, Color color, float hp)
    {
        match = m; tune = m.tuning; Side = Team = side; SideColor = color;
        Kit = CharacterKit.Get(look); MaxHp = hp * Kit.Hp; MaxGuard = tune.maxGuard * Kit.Guard;
        DisplayName = Kit.Name;
        Body = gameObject.AddComponent<Rigidbody>();
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.constraints = RigidbodyConstraints.FreezeRotation;
        var cap = gameObject.AddComponent<CapsuleCollider>();
        cap.height = 1.8f; cap.radius = .45f;
        cap.material = new PhysicsMaterial { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
        visual = gameObject.AddComponent<FighterVisual>();
        visual.Build(this, color, look);
        transform.localScale = Vector3.one * Kit.Size;
        Body.mass = Kit.Size * Kit.Size;
    }

    public void ShowTeam(Color c) => visual.ShowTeam(c);
    public void SetLimbColor(int l, Color c) => visual.SetLimbColor(l, c);

    /// Koltukların uzuv listesi değiştiğinde çağrılır.
    public void RefreshOwners()
    {
        foreach (var s in Seats)
            foreach (int l in s.Limbs) { Limbs[l].Owner = s; visual.SetLimbColor(l, s.Color); }
    }

    public void ResetFor(Vector3 pos, Quaternion rot, Twist twist)
    {
        Hp = MaxHp; Guard = MaxGuard; KnockedOut = false;
        if (Staged) { GetComponent<Collider>().enabled = true; Unstage(); }
        ResetSig();
        giantT = whirlT = danceT = 0f; slippers = 0; transform.localScale = Vector3.one * Kit.Size;
        poiseUntil = -9f; loco = impulse = Vector3.zero; freezeT = pendingUp = 0f; HpLag = MaxHp;
        safeTimer = comboTime = 0f; combo = 0; hurtTime = -9f;
        dizzyTimer = stunTimer = downTimer = slowTimer = splitTimer = poisonTimer = 0f;
        LegDisagree = 0f; lastHitSeat = null; armAim = Vector3.zero;
        guardHeld[0] = guardHeld[1] = 0f; legStick[0] = legStick[1] = Vector3.zero;
        foreach (var l in Limbs) l.Clear();
        wantLimb = -1;
        Stamina = 100f; staminaWait = 0f; Ducking = false;
        dodgeTimer = dodgeCooldown = 0f; punishUntil = -9f; chainAt = freeUntil = -9f; chainN = 0; reeling = tired = false; BotTarget = null;
        buffTimer = 0f; slamming = false; // süper raunt arası korunur (zor dolar)
        Body.isKinematic = false;
        var rc = GetComponent<CapsuleCollider>(); rc.radius = .45f; rc.height = 1.8f;
        Body.constraints = RigidbodyConstraints.FreezeRotation;
        Body.linearVelocity = Body.angularVelocity = Vector3.zero;
        Body.position = pos; Body.rotation = rot;
        transform.SetPositionAndRotation(pos, rot);
        visual.ResetFor(twist);
    }

    void Update()
    {
        if (Puppet) { PuppetUpdate(); return; }
        if (Staged) return;
        if (KnockedOut)
        {
            // Ringden düşen sonsuza kadar düşmesin
            if (!Body.isKinematic && transform.position.y < -12f) Body.isKinematic = true;
            // Yere serilince tamamen hareketsiz kal
            koTime += Time.deltaTime;
            if (!Body.isKinematic && transform.position.y < 1.4f && (koTime > .5f && Body.linearVelocity.magnitude < .9f || koTime > 2.2f))
            {
                Body.linearVelocity = Body.angularVelocity = Vector3.zero;
                Body.isKinematic = true;
                // Sırtüstü: yüzü (X göz, dil) kameraya görünsün
                Vector3 head = transform.up; head.y = 0;
                if (head.sqrMagnitude < .05f) head = -transform.forward;
                head.y = 0;
                koFrom = transform.rotation; koTo = Quaternion.LookRotation((Vector3.up * 1.2f + Vector3.back * .35f).normalized, head.sqrMagnitude > .01f ? head.normalized : Vector3.forward);
                koTurn = 0f;
            }
            if (Body.isKinematic && koTurn < 1f && transform.position.y > -2f)
            {
                koTurn = Mathf.Min(1f, koTurn + Time.deltaTime * 4f);
                transform.rotation = Quaternion.Slerp(koFrom, koTo, koTurn * koTurn * (3f - 2f * koTurn));
                transform.position = new Vector3(transform.position.x, Mathf.Lerp(transform.position.y, .5f, koTurn), transform.position.z);
            }
            return;
        }
        float dt = Time.deltaTime;
        if (transform.position.y < tune.koY) { KnockOut(Vector3.zero, true); return; }

        if (Hp < HpLag) { hpLagWait -= dt; if (hpLagWait <= 0f) HpLag = Mathf.MoveTowards(HpLag, Hp, MaxHp * .6f * dt); }
        if (freezeT > 0f)
        {
            freezeT -= dt;
            foreach (var s in Seats)
            {
                s.Intent = match.Fighting ? s.Input.Read(this, s) : default;
                if (s.Intent.Super && match.UnionOpenFor(this)) UseSuper();
                TakeWant(s);
                foreach (int l in s.Limbs)
                {
                    bool h = s.Intent.Held(l);
                    if (h && !Limbs[l].Held) Limbs[l].Buffered = Time.time;
                    Limbs[l].Held = h;
                }
            }
            return;
        }
        dizzyTimer -= dt; stunTimer -= dt; slowTimer -= dt; safeTimer -= dt; fenceCooldown -= dt;
        if (poisonTimer > 0f) { poisonTimer -= dt; if (!KnockedOut && Hp > 1f) Hp = Mathf.Max(1f, Hp - 3.5f * dt); if (Random.value < dt * 6f) Fx.Puff(transform.position + Vector3.up * 1.3f, new Color(.5f, 1f, .3f, .8f), 1, .25f, 1f); }
        for (int i = 0; i < 4; i++)
        {
            Limbs[i].Cooldown -= dt;
            if (Limbs[i].Timer > 0f) { Limbs[i].Timer -= dt; if (Limbs[i].Timer <= 0f) EndAttack(i); }
        }

        bool fighting = match.Fighting;
        Vector3 fv = Body.linearVelocity; fv.y = 0;
        stepDist += fv.magnitude * dt;
        if (stepDist > 1.3f) { stepDist = 0f; if (Grounded()) Fx.Dust(transform.position + Vector3.down * .85f, 1, .45f); }
        foreach (var s in Seats)
        {
            s.Intent = fighting ? s.Input.Read(this, s) : default;
            TakeWant(s);
            // Yerden kalkmak takım işi: herkes tuşa basar
            if (Down && s.Intent.Mash) downTimer = Mathf.Min(downTimer, Mathf.Max(.02f, downTimer - .14f / Mathf.Max(1, Seats.Count)));
        }
        if (reeling && !Dizzy) { if (!KnockedOut && Hp > 0f && !Down && !Held && !Staged && sig == null && match.Fighting) BeatenDown(reelDir, 2f); else reeling = false; } // sallanma bitti: yıkılır
        if (downTimer > 0f)
        {
            downTimer -= dt;
            if (downTimer <= 0f) { safeTimer = .45f; downTimer = 0f; } // kalkarken kısa dokunulmazlık
        }
        if (!Down) groundHit = false;

        sigCd -= dt; diveCd -= dt; flatT -= dt; StyleCooldowns(dt); GearTick(dt);
        if (sig != null)
        {
            if (sigId != 100 && (!fighting || Dizzy || Down && sigTarget == null && sigT > .05f)) EndSig(false);
            else if (sigId == 100 && !fighting) FreeUnion(); // ağır darbe hareketi keser
            else { UpdateSig(dt); Release(); SuperTick(dt, fighting); dodgeTimer = 0f; dodgeCooldown -= dt; return; }
        }
        SuperTick(dt, fighting);
        buffTimer -= dt; dodgeTimer -= dt; dodgeCooldown -= dt;
        if (buffTimer > 0f && Random.value < dt * 14f) Fx.Puff(transform.position + Vector3.up * .3f, new Color(1f, .4f, .1f, .7f), 1, .6f, 1.2f);
        if (slamming) UpdateSlam(dt);
        if (Kit.Super == SuperMove.Yercekimsiz && Body.linearVelocity.y < -2.5f) Body.AddForce(Vector3.up * 11f, ForceMode.Acceleration); // astronot süzülür

        staminaWait -= dt;
        if (staminaWait <= 0f) Stamina = Mathf.Min(100f, Stamina + tune.staminaRegen * (IsGuarding || Ducking ? .5f : 1f) * dt);
        bool wasTired = tired;
        if (Tired && !wasTired && Time.time > tiredTold) { tiredTold = Time.time + 5f; match.Popup("YORULDU!", transform.position + Vector3.up * .5f, new Color(.6f, .85f, 1f), .9f); }
        Ducking = false;
        if (styleMove != 0 && (!fighting || Dizzy || Down || stunTimer > 0f || KnockedOut)) EndStyle();
        if (!fighting || Dizzy || Down || stunTimer > 0f)
        {
            // Sersemken basılan tuş, kontrol gelir gelmez çalışsın
            foreach (var s in Seats)
                foreach (int l in s.Limbs)
                {
                    bool h = fighting && s.Intent.Held(l);
                    if (h && !Limbs[l].Held) Limbs[l].Buffered = Time.time;
                    Limbs[l].Held = h;
                }
            Release();
            return;
        }

        TryStartSig();
        if (sig != null) { Release(); return; }
        TryStartStyle();
        if (styleMove != 0) { UpdateStyle(dt); Release(); return; }
        armAim = Vector3.zero;
        legStick[0] = legStick[1] = Vector3.zero;
        foreach (var s in Seats)
        {
            bool special = s.Intent.Special && !s.Intent.Duck;
            if (s.Intent.Duck && !AnyAttack && dodgeTimer <= 0f && Grounded()) Ducking = true;
            foreach (int l in s.Limbs)
            {
                if (l < 2)
                {
                    if (!s.HasLeg) armAim += s.Intent.Stick;
                    bool g = special && !AnyAttack && !Exposed; // açık verdiyse korunamaz
                    guardHeld[l] = g ? guardHeld[l] + dt : 0f;
                }
                else
                {
                    legStick[l - 2] = s.Intent.Stick;
                    if (!s.HasArm && special && !s.PrevSpecial) jumpPress[l - 2] = Time.time;
                }
                DriveLimb(l, s.Intent.Held(l), special, dt);
            }
            s.PrevSpecial = special;
            if (s.Intent.Super) UseSuper();
            if (s.Intent.Dodge && s.HasLeg) TryDodge(s.Intent.Stick);
            if (s.Intent.Jump && Grounded() && dodgeTimer <= 0f && !slamming)
            {
                Body.AddForce(Vector3.up * tune.jumpSpeed * Kit.Jump, ForceMode.VelocityChange);
                Sfx.Play(Sfx.Kind.Boing, transform.position, .8f);
            }
        }
        if (guardHeld[0] <= 0f && guardHeld[1] <= 0f) Guard = Mathf.Min(MaxGuard, Guard + dt * 8f);

        // İki bacak aynı anda zıplarsa zıplanır
        if (Grounded() && Mathf.Abs(jumpPress[0] - jumpPress[1]) < .2f && Time.time - Mathf.Min(jumpPress[0], jumpPress[1]) < .25f)
        {
            jumpPress[0] = jumpPress[1] = -9f;
            Body.AddForce(Vector3.up * tune.jumpSpeed * Kit.Jump, ForceMode.VelocityChange);
            Sfx.Play(Sfx.Kind.Boing, transform.position);
        }

        // Bacaklar anlaşamıyorsa spagat
        LegDisagree = Mathf.Clamp01(((legStick[0] - legStick[1]).magnitude - .8f) / 1f);
        splitTimer = LegDisagree > .55f ? splitTimer + dt : Mathf.Max(0f, splitTimer - dt * 2f);
        if (splitTimer > tune.splitTime) { splitTimer = 0f; FallDown(.8f, "SPAGAAAT!"); }

    }

    void Release()
    {
        foreach (var l in Limbs) l.Charge = 0f;
        guardHeld[0] = guardHeld[1] = 0f; Ducking = false;
        legStick[0] = legStick[1] = Vector3.zero;
        LegDisagree = 0f; splitTimer = 0f;
    }

    /// Kombo bitirişi donma ya da sersemleme anında basılsa da saklanır.
    void TakeWant(Seat s)
    {
        if (!s.Intent.HasWant) return;
        if (s.Intent.WantMove == Move.Tuzak) { TryTrap(); return; }
        if (IsStyle(s.Intent.WantMove)) { styleWant = s.Intent.WantMove; styleWantUntil = Time.time + .45f; return; }
        if (s.Intent.WantMove == Move.Ozel || s.Intent.WantMove == Move.Dalis)
        {
            sigWant = s.Intent.WantMove; sigWantUntil = Time.time + .45f;
            return;
        }
        wantLimb = s.Intent.WantLimb; wantMove = s.Intent.WantMove; wantAir = s.Intent.WantAir; wantUntil = Time.time + .6f;
    }

    void DriveLimb(int i, bool held, bool low, float dt)
    {
        var l = Limbs[i];
        if (dodgeTimer > 0f && !(wantLimb == i && wantMove == Move.UcanTekme)) { l.Held = held; l.Charge = 0f; return; }
        // Kombo bitirişi: süren vuruş bitmek üzereyken araya girer
        if (wantLimb == i && Time.time < wantUntil)
        {
            bool busy = false;
            foreach (var o in Limbs) if (o.Attacking && o.Progress < o.ActiveEnd) busy = true;
            if (!busy)
            {
                foreach (var o in Limbs) if (o != l) o.Timer = 0f;
                wantLimb = -1; l.Held = held; l.Charge = 0f; l.Cooldown = 0f;
                if (wantMove == Move.UcanTekme && Grounded()) { dodgeTimer = 0f; Body.AddForce(Vector3.up * 4.5f, ForceMode.VelocityChange); }
                StartAttack(i, wantMove == Move.Celme || wantMove == Move.DonenYumruk || wantMove == Move.UcanTekme || wantMove == Move.Yumruk ? 0f : .55f, false, wantMove, wantAir && wantMove == Move.DonenTekme);
            }
            return;
        }
        // Korunurken ya da eğilmişken düz vuruş çıkmaz (kombinasyonlar Combo.cs'te)
        if (low || Ducking) { l.Held = held; l.Charge = 0f; return; }
        if (l.Attacking || l.Cooldown > 0f)
        {
            if (held && !l.Held) l.Buffered = Time.time; // erken basış kaybolmasın
            l.Held = held; l.Charge = 0f;
            return;
        }
        // Bir vuruş sönmeden öbürü çıkmaz: isabet ettiyse zincir hızlı, ıskaladıysa toparlanmayı bekler
        bool wait = false;
        foreach (var o in Limbs) if (o != l && o.Attacking && (o.Progress < o.ActiveEnd || !o.Connected && o.Progress < .86f)) wait = true;
        if (wait)
        {
            if (held && !l.Held || Time.time - l.Buffered < tune.inputBuffer) l.Buffered = Time.time;
            l.Held = held; l.Charge = 0f;
            return;
        }
        // Basar basmaz hızlı vuruş; basılı tutmaya devam edersen ardından koca vuruş dolar
        bool press = held && !l.Held;
        bool buffered = Time.time - l.Buffered < tune.inputBuffer;
        if (press || buffered) { foreach (var o in Limbs) if (o != l) o.Timer = 0f; l.Held = held; l.Charge = 0f; StartAttack(i, 0f); return; }
        if (held) l.Charge = Mathf.Min(1f, l.Charge + dt / tune.chargeTime);
        else
        {
            float c = l.Charge;
            l.Charge = 0f;
            if (c > .25f) { l.Held = false; StartAttack(i, c); return; }
        }
        l.Held = held;
    }

    /// Yerde kaymadan sıyrılma: kısa süre vurulmaz, ıskalatırsan misilleme hakkı doğar.
    void TryDodge(Vector3 stick)
    {
        if (dodgeCooldown > 0f || slamming || !Grounded()) return;
        foreach (var l in Limbs) if (l.Live) return; // savurduğun vuruştan cayamazsın
        if (Stamina < tune.staminaDodge) { if (Time.time > breathTold) { breathTold = Time.time + 1f; if (IsHuman) match.Popup("NEFES NEFESE!", transform.position, Color.gray, .7f); } return; }
        Spend(tune.staminaDodge);
        stick.y = 0;
        dodgeDir = stick.sqrMagnitude > .05f ? stick.normalized : -transform.forward;
        dodgeTimer = tune.dodgeTime; dodgeCooldown = tune.dodgeCooldown * Kit.DodgeCd * U(Upgrades.Up.Kacis);
        if (Kit.Peel && Time.time > peelAt) { peelAt = Time.time + 2.5f; Peel.Drop(this, match); }
        foreach (var l in Limbs) { l.Charge = 0f; l.Timer = 0f; }
        visual.Dodge(dodgeDir);
        Fx.Dust(transform.position + Vector3.down * .85f, 4, .6f);
        Sfx.Play(Sfx.Kind.Pop, transform.position);
    }

    float breathTold;
    /// Vuruş temposu: küçük karakter (0.7) %20 hızlı, dev (1.45) %25 yavaş.
    float Tempo => Mathf.Pow(Kit.Size, .6f);
    public static float Snappy = .85f; // tüm vuruşlar biraz daha çabuk
    bool freeSwing;
    void StartAttack(int i, float charge, bool trip = false, Move? force = null, bool airSpin = false)
    {
        var l = Limbs[i];
        bool arm = i < 2;
        bool heavy = charge > .25f && !trip;
        bool air = !Grounded();
        l.Move = force ?? (trip ? (arm ? Move.DonenYumruk : Move.Celme) : arm ? (heavy ? Move.KocaYumruk : Move.Yumruk) : heavy ? Move.DonenTekme : air ? Move.UcanTekme : Move.Tekme);
        if (force != null) heavy = force == Move.KocaYumruk || force == Move.DonenTekme;
        float big = match.Twist == Twist.DevEldiven ? 1.25f : 1f;
        // düz yumruk ve tekme hep makarna gibi uzar (UZUN MAKARNA rauntundaki gibi); ağır, dönen ve kombo vuruşları değişmez
        bool plain = force == null && (l.Move == Move.Yumruk || l.Move == Move.Tekme);
        float longer = match.Twist == Twist.MakarnaKol || plain ? MakarnaReach : 1f;
        l.Heavy = heavy || l.Move == Move.UcanTekme || l.Move == Move.DonenYumruk; l.FullCharge = charge; l.Connected = false; l.Hit.Clear();
        l.Air = airSpin && l.Move == Move.DonenTekme;
        float reach = 1.25f, len = .42f, dmg = tune.punchDamage, kn = tune.punchKnock, lunge = 3.2f;
        switch (l.Move)
        {
            case Move.KocaYumruk: reach = 1.42f; len = .85f; dmg = Mathf.Lerp(tune.punchDamage * 1.5f, tune.heavyPunchMax, charge); kn = Mathf.Lerp(5.5f, tune.heavyKnockMax, charge); lunge = 4.5f + charge * 3f; break;
            case Move.Tekme: reach = 1.5f; len = .62f; dmg = tune.kickDamage; kn = tune.kickKnock; lunge = 3f; break;
            case Move.DonenTekme:
                if (l.Air) { reach = 1.75f; len = .5f; dmg = tune.kickDamage * 1.9f; kn = 7f; lunge = 1.6f; break; } // hızlı ve alçak: ~0,1 sn'de isabet
                reach = 1.65f; len = .95f; dmg = Mathf.Lerp(tune.kickDamage * 1.4f, tune.heavyKickMax, charge); kn = Mathf.Lerp(6f, tune.heavyKnockMax, charge); lunge = 1.6f; break;
            case Move.DonenYumruk: reach = 1.45f; len = .85f; dmg = tune.punchDamage * 2.2f; kn = 6.5f; lunge = 1.4f; break;
            case Move.Celme: reach = 1.5f; len = .78f; dmg = tune.celmeDamage; kn = 1.2f; lunge = 1.2f; break;
            case Move.UcanTekme: reach = 1.5f; len = .7f; dmg = tune.kickDamage * 1.9f; kn = 7f; lunge = 6f; break;
        }
        // Dövüş stili: boksör yumrukta, tekmeci tekmede, güreşçi çelmede iyidir
        var fs = Style;
        if (force == null)
        {
            if (l.Move == Move.Celme) { dmg *= fs.TripPow; kn *= fs.TripPow; }
            else if (arm) { len *= fs.PunchSpeed; dmg *= fs.PunchPow; kn *= fs.PunchPow; }
            else
            {
                if (fs.SpinKick && l.Move == Move.Tekme) { l.Move = Move.DonenTekme; reach = 1.6f; len = .66f; dmg = tune.kickDamage * 1.1f; kn = tune.kickKnock * 1.3f; lunge = 1.4f; }
                len *= fs.KickSpeed; dmg *= fs.KickPow; kn *= fs.KickPow; reach *= fs.KickReach;
            }
        }
        if (force == null) dmg *= U(l.Move == Move.Celme ? Upgrades.Up.Celme : arm ? (l.Move == Move.KocaYumruk || l.Move == Move.DonenYumruk ? Upgrades.Up.AgirYumruk : Upgrades.Up.Yumruk) : Upgrades.Up.Tekme);
        l.Reach = reach * longer * Kit.Reach * (l.Spin ? Kit.SpinReach : 1f);
        float cost = l.Move == Move.Yumruk ? tune.staminaPunch : l.Move == Move.Tekme ? tune.staminaKick : l.Move == Move.Celme ? tune.staminaTrip
                   : l.Spin || l.Move == Move.UcanTekme ? tune.staminaSpecial : tune.staminaHeavy; // düz vuruş az, özel hareket çok yorar
        if (freeSwing) cost = 0f; // kombo serisinin vuruşları: bedeli başta ödendi
        if (!Spend(cost)) { len *= 1.35f; dmg *= .6f; kn *= .6f; } // nefessiz: ağır ve zayıf
        if (Tired) { len *= 1.1f; dmg *= .85f; } // yorgun: biraz ağır, zayıf
        len *= Tempo * Snappy; // küçük seri vurur, büyük ağır vurur
        l.Length = l.Timer = len;
        l.Damage = dmg * Power * Kit.Power * (l.Heavy ? Kit.Heavy : 1f) * (buffTimer > 0f ? 1.35f : 1f);
        l.Knock = kn * big * Mathf.Pow(Kit.Size, 1.2f); // büyük vurunca uzağa gider
        l.Buffered = -9f;
        // Hafif hamle yardımı: tam kilitlenmez, yana kaçan rakip ıskalatır
        var enemy = match.NearestEnemy(this, l.Reach + (heavy ? 1.4f : .7f));
        Vector3 dir = transform.forward;
        float push = l.Move == Move.UcanTekme ? lunge : heavy ? 1.5f : .7f;
        if (enemy != null && !l.Spin)
        {
            Vector3 d = enemy.transform.position - transform.position; d.y = 0;
            float gap = d.magnitude - 1.05f;
            if (Vector3.Dot(d.normalized, transform.forward) > (IsHuman ? .9f : .55f))
            {
                if (!IsHuman) { dir = d.normalized; Body.MoveRotation(Quaternion.Slerp(Body.rotation, Quaternion.LookRotation(dir), .3f)); }
                push = l.Move == Move.UcanTekme ? lunge : Mathf.Clamp(gap * 5f, .9f, lunge);
            }
        }
        if (l.Air && enemy != null)
        {
            // hızlı dönen tekme en yakın rakibe (yerde yatana da) atılır
            Vector3 d = enemy.transform.position - transform.position; d.y = 0;
            if (d.sqrMagnitude > .01f) { dir = d.normalized; push = Mathf.Clamp((d.magnitude - 1.1f) * 4.5f, 1.2f, 5.5f); }
        }
        Push(dir * push * .8f);
        if (l.Air) { if (Grounded()) Body.AddForce(Vector3.up * 3.2f, ForceMode.VelocityChange); Fx.Dust(transform.position + Vector3.down * .85f, 4, .7f); } // alçak sıçrayış (~30 cm)
        else if (l.Spin) { Body.AddForce(Vector3.up * 2.2f, ForceMode.VelocityChange); Fx.Dust(transform.position + Vector3.down * .85f, 4, .7f); }
        visual.Swing(i, heavy ? 1f : .45f);
        Sfx.Play(Sfx.Kind.Whoosh, transform.position);
    }

    void EndAttack(int i)
    {
        var l = Limbs[i];
        l.Timer = 0f;
        l.Cooldown = (l.Connected ? .04f : l.Heavy ? .34f * tune.missRecovery : (i < 2 ? .14f : .2f)) * Tempo; // ıskalayan açıkta kalır
        if (!l.Heavy || l.Connected || l.FullCharge < .95f) return;
        // Tam şarjı boşa harcamanın bedeli
        // vuran bayılmaz: boşa savurunca sendeler, nefesi kesilir
        Stagger(i < 2 ? .4f : .5f, i < 2 ? 25f : 30f);
        match.Popup("HOOOP!", transform.position, Color.white);
        visual.Hit(i < 2 ? transform.right : -transform.forward, .8f, 0);
        Sfx.Play(Sfx.Kind.Boing, transform.position);
    }

    /// Sendeleme: kısa süre hareket edemez (yıldız yok), nefesinden gider.
    void Stagger(float s, float breath)
    {
        if (KnockedOut) return;
        stunTimer = Mathf.Max(stunTimer, s);
        Stamina = Mathf.Max(0f, Stamina - breath); staminaWait = .6f;
    }

    /// Çok hızlı uçan biri duvarı delse bile kafesin içinde kalır.
    void KeepInside()
    {
        if (Body.isKinematic) return;
        Vector3 p = Body.position, v = Body.linearVelocity;
        float limit = match.ArenaHalf - .35f;
        bool moved = false;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            Vector3 n = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            float over = Vector3.Dot(p, n) - limit;
            if (over <= 0f) continue;
            p -= n * over; moved = true;
            float vo = Vector3.Dot(v, n);
            if (vo > 0f) v -= n * vo;
        }
        if (moved) { Body.position = p; Body.linearVelocity = v; if (!KnockedOut) impulse = Vector3.ClampMagnitude(impulse, new Vector3(v.x, 0, v.z).magnitude); }
    }

    void FixedUpdate()
    {
        if (Puppet || Staged) return;
        KeepInside();
        if (KnockedOut) return;
        if (freezeT > 0f) { Body.linearVelocity = Vector3.zero; return; }
        if (pendingUp > 0f) { Body.AddForce(Vector3.up * pendingUp, ForceMode.VelocityChange); pendingUp = 0f; }
        if (heldBy != null) { loco = impulse = Vector3.zero; FollowHolder(); return; }
        if (slamming || sig != null) { loco = impulse = Vector3.zero; return; }
        impulse *= Mathf.Exp(-(match.Grip < .5f ? tune.knockDrag * .4f : tune.knockDrag) * Time.fixedDeltaTime);
        if (dodgeTimer > 0f)
        {
            Vector3 dv = dodgeDir * tune.dodgeSpeed * Kit.Speed * Mathf.Clamp01(dodgeTimer / tune.dodgeTime + .25f);
            loco = dv * .45f; impulse = Vector3.zero;
            Body.linearVelocity = new Vector3(dv.x, Body.linearVelocity.y, dv.z);
            return;
        }
        bool helpless = Dizzy || Down || stunTimer > 0f || !match.Fighting;
        Vector3 v = Body.linearVelocity;
        float speed = tune.moveSpeed * Kit.Speed * (buffTimer > 0f ? 1.35f : whirlT > 0f ? 1.3f : giantT > 0f ? 1.15f : 1f);
        if (Tired) speed *= .85f;
        if (Ducking) speed *= .18f; else if (guardHeld[0] > 0f || guardHeld[1] > 0f) speed *= .55f;
        if (Limbs[2].Attacking || Limbs[3].Attacking || Limbs[2].Charge > .12f || Limbs[3].Charge > .12f) speed *= .45f;
        if (slowTimer > 0f) speed *= .55f;
        if (stuckTimer > 0f) speed = 0f; // yapışkan/kapan: yerinden kımıldayamaz
        Vector3 want = helpless ? Vector3.zero : Vector3.ClampMagnitude((legStick[0] + legStick[1]) * .5f, 1f) * speed;
        float acc = tune.acceleration * match.Grip * (helpless ? .5f : 1f);
        loco = Vector3.MoveTowards(loco, want, acc * Time.fixedDeltaTime);
        Body.linearVelocity = new Vector3(loco.x + impulse.x, v.y, loco.z + impulse.z);

        if (!helpless)
        {
            // korunurken yüzünü saldırana döner (arkadan gelse bile, hızla)
            // arkadan gelene dönmek zaman alır: erken çeken kurtulur, geç kalan yer
            // Arkadan gelene ancak vuruş başlamadan (ya da başlar başlamaz) korunmaya geçen döner; geç kalan yer.
            bool behind = false, turn = false; Vector3 threat = Vector3.zero;
            if (IsGuarding && ToThreat(3.6f, out threat, out _))
            {
                behind = Vector3.Angle(transform.forward, threat) > 75f;
                float held = Mathf.Max(guardHeld[0], guardHeld[1]);
                turn = !behind || Threat == null || held >= Threat.AttackAge - .1f || Time.time - backTurnAt < .5f;
            }
            if (turn)
            {
                if (behind) backTurnAt = Time.time;
                Body.MoveRotation(Quaternion.RotateTowards(Body.rotation, Quaternion.LookRotation(threat), (behind ? GuardTurn : 900f) * Time.fixedDeltaTime));
            }
            else
            {
            Vector3 look = AimDirection(want);
            if (look.sqrMagnitude > .01f)
                Body.MoveRotation(Quaternion.RotateTowards(Body.rotation, Quaternion.LookRotation(look), (AnyAttack ? 80f : 360f) * Time.fixedDeltaTime));
            }
        }
        for (int i = 0; i < 4; i++)
            if (Limbs[i].Attacking && Limbs[i].Live) Sweep(i);
    }

    /// Kolcular çubukla bakış yönünü çeker, gerisini rakibe otomatik dönüş tamamlar.
    Vector3 AimDirection(Vector3 move)
    {
        Vector3 d = armAim * .8f;
        var enemy = match.NearestEnemy(this, 4.5f);
        if (IsHuman)
        {
            // Oyuncu kendi döner: gittiği yöne bakar; rakipten geri çekilirken yüzü rakipte kalır
            Vector3 mv = move; mv.y = 0;
            if (mv.sqrMagnitude < .04f) return armAim.sqrMagnitude > .04f ? new Vector3(armAim.x, 0, armAim.z).normalized : Vector3.zero;
            mv.Normalize();
            if (enemy != null)
            {
                Vector3 to = enemy.transform.position - transform.position; to.y = 0;
                // yalnız rakip vurmaya hazırlanırken geri geri çekil; tehlike yoksa dönüp yürü
                if (to.sqrMagnitude > .01f && Vector3.Dot(mv, to.normalized) < -.3f && Vector3.Dot(transform.forward, to.normalized) > 0f && (IsGuarding || UnderThreat(3.6f))) return Vector3.zero;
            }
            return mv;
        }
        if (enemy != null)
        {
            Vector3 e = enemy.transform.position - transform.position; e.y = 0;
            d += e.normalized;
        }
        else d += move * .3f;
        d.y = 0;
        return d.sqrMagnitude > .02f ? d.normalized : Vector3.zero;
    }

    void Sweep(int i)
    {
        var l = Limbs[i];
        float r = (i < 2 ? .3f : .36f) * (match.Twist == Twist.DevEldiven ? 1.6f : 1f);
        int n;
        if (l.Spin)
        {
            // Uzvun o anki dönüş açısını süpürür
            Vector3 arm = Quaternion.Euler(0, SpinAngle(i), 0) * transform.forward;
            n = Physics.OverlapCapsuleNonAlloc(transform.position + arm * .4f, transform.position + arm * l.Reach, i < 2 ? .38f : .48f, Hits);
        }
        else if (l.Move == Move.Celme)
        {
            Vector3 low = transform.position + Vector3.down * .55f;
            n = Physics.OverlapCapsuleNonAlloc(low + transform.forward * .4f, low + transform.forward * l.Reach, .42f, Hits);
        }
        else n = Physics.OverlapCapsuleNonAlloc(transform.position + transform.forward * .35f, transform.position + transform.forward * (l.Reach * .88f), r, Hits);
        for (int k = 0; k < n; k++)
        {
            var other = Hits[k].GetComponent<Fighter>();
            if (other == null || other == this || other.KnockedOut || !l.Hit.Add(other)) continue;
            Vector3 d = other.transform.position - transform.position; d.y = 0;
            // hızlı dönen tekme yerde yatana da işler (yere düşüş başına bir kez, dokunulmazlıkta bile)
            bool otg = l.Air && other.Down && !other.groundHit && !other.Held && !other.Staged && other.sig == null && !other.SameTeam(this);
            if (!otg && other.Evades(this)) continue;
            if (l.Move == Move.Celme)
            {
                if (!other.Grounded() || other.Down) continue; // zıplayan çelmeden kurtulur
                if (other.Ducking) { other.Caught(this); l.Connected = true; l.Timer = Mathf.Min(l.Timer, .05f); return; } // alttan korunma
                l.Connected = true;
                visual.Impact(i);
                other.Tripped(this, l.Damage, d.sqrMagnitude > .001f ? d.normalized : transform.forward);
                continue;
            }
            // Eğilenin üstünden yumruk geçer; tekme ise eğilene daha ağır
            if (other.Ducking && i < 2 && l.Move != Move.Dalis)
            {
                if (Random.value < .6f) match.Popup("BOŞA!", other.transform.position + Vector3.up * .5f, Color.cyan, .7f);
                Sfx.Play(Sfx.Kind.Whoosh, other.transform.position);
                continue;
            }
            l.Connected = true;
            float dmg = l.Damage;
            if (other.Ducking) { dmg *= 1.3f; match.Popup("SURATA TEKME!", other.transform.position + Vector3.up * .4f, new Color(1f, .6f, .2f), .9f); }
            if (Time.time < punishUntil)
            {
                punishUntil = -9f;
                dmg *= tune.punishBonus;
                match.Popup("MİSİLLEME!", transform.position + Vector3.up * .8f, Color.cyan, 1.1f);
            }
            // İki farklı kişi peş peşe vurursa takım kombosu
            if (lastHitSeat != null && lastHitSeat != l.Owner && lastHitTarget == other && Time.time - lastHitTime < tune.comboWindow)
            {
                dmg *= tune.comboBonus;
                match.Popup("TAKIM İŞİ!", transform.position + Vector3.up * .5f, Color.green);
                Sfx.Play(Sfx.Kind.Ding, transform.position);
            }
            // Kombo: peş peşe isabet
            combo = Time.time - comboTime < tune.comboChain && lastHitTarget == other ? combo + 1 : 1;
            comboTime = Time.time;
            dmg *= 1f + .07f * Mathf.Min(combo - 1, 5);
            float kn = l.Knock;
            bool finisher = l.Move != Move.Yumruk && combo > 0 && combo % 5 == 0;
            if (finisher)
            {
                kn = Mathf.Max(kn * 1.8f, 9f);
                Sfx.Play(Sfx.Kind.Combo, transform.position);
                match.Popup("KOMBO x" + combo + "!", transform.position + Vector3.up * .8f, new Color(1f, .35f, .8f), 1.1f);
            }
            // Vücut hızını da yumruğa kat
            Vector3 hd = d.sqrMagnitude > .001f ? d.normalized : transform.forward;
            float closing = Mathf.Clamp01(Vector3.Dot(Body.linearVelocity - other.Body.linearVelocity, hd) / 8f);
            dmg *= 1f + .3f * closing; kn *= 1f + .3f * closing;
            lastHitSeat = l.Owner; lastHitTime = Time.time; lastHitTarget = other;
            visual.Impact(i);
            if (!l.Spin && l.Progress < l.Wind + .14f * (1f - l.Wind)) l.Timer = l.Length * (1f - l.Wind - .15f * (1f - l.Wind)); // eldiven temas anında tam uzanmış olsun
            contact = visual.EndPosition(i);
            if (combo > 1 && !finisher && (l.Move == Move.Yumruk || l.Move == Move.Tekme)) kn *= .35f; // seri vuruşta rakip menzilden kaçmasın
            other.TakeHit(this, i, dmg, kn, hd, l.Heavy || finisher, otg);
            if (!Attackable(i)) break;
        }
    }

    /// Dönen tekmede bacağın gövdeye göre açısı.
    public float SpinAngle(int i) => (i % 2 == 1 ? -1f : 1f) * Mathf.Clamp01((Limbs[i].Progress - Limbs[i].Wind) / (Limbs[i].ActiveEnd - Limbs[i].Wind)) * 400f - (i % 2 == 1 ? -20f : 20f);
    public int SpinningLimb { get { for (int i = 0; i < 4; i++) if (Limbs[i].Attacking && Limbs[i].Spin) return i; return -1; } }
    public int TrippingLeg => Limbs[2].Attacking && Limbs[2].Move == Move.Celme ? 2 : Limbs[3].Attacking && Limbs[3].Move == Move.Celme ? 3 : -1;

    /// Kaçma anındaysa vuruş boşa gider ve misilleme hakkı doğar.
    bool Evades(Fighter attacker)
    {
        if (safeTimer > 0f) return true;
        if (dodgeTimer <= 0f) return false;
        if (Time.time > punishUntil)
        {
            match.Popup("ISKALADI!", transform.position, Color.cyan, .9f);
            match.HitStop(.05f, this, attacker);
            if (IsHuman || attacker.IsHuman) match.SlowNow(.45f, .3f, this, attacker); // tam zamanında kaçtın: ağır çekim
            GainSuper(6f); Stamina = Mathf.Min(100f, Stamina + tune.staminaDodge);
            Sfx.Play(Sfx.Kind.Squeak, transform.position);
        }
        punishUntil = Time.time + tune.punishWindow;
        return true;
    }

    /// Alttan korunma tuttu: çelme atan dengesini kaybeder.
    void Caught(Fighter attacker)
    {
        match.Popup("TUTTU!", transform.position + Vector3.up * .3f, Color.yellow, 1f);
        attacker.stunTimer = Mathf.Max(attacker.stunTimer, .65f);
        attacker.Push((attacker.transform.position - transform.position).normalized * 3f);
        GainSuper(5f);
        match.HitStop(.05f, this, attacker);
        Fx.Block(transform.position + transform.forward * .6f + Vector3.down * .4f);
        Sfx.Play(Sfx.Kind.Ding, transform.position);
    }

    void Tripped(Fighter attacker, float damage, Vector3 dir)
    {
        Hp = Mathf.Max(1f, Hp - damage * Armor); // çelme nakavt etmez
        hurtTime = Time.time;
        attacker.GainSuper(damage * match.SuperRate);
        visual.SetBruise(1f - Hp / MaxHp);
        Push(dir * 2f + Vector3.up * 3f);
        Fx.Impact(transform.position + Vector3.down * .6f, dir, .3f, attacker.SideColor);
        Sfx.Play(Sfx.Kind.Kick, transform.position);
        if (Lose(.6f)) FallDown(.6f, "ÇELME!");
    }

    bool Attackable(int i) => Limbs[i].Attacking && !KnockedOut;

    void TakeHit(Fighter attacker, int limb, float damage, float knock, Vector3 dir, bool heavy, bool otg = false)
    {
        if (safeTimer > 0f && !otg) return;
        bool friend = attacker.SameTeam(this);
        if (friend)
        {
            damage *= tune.friendlyFire;
            match.Popup("BEN SENDENİM!", transform.position + Vector3.up * .4f, Color.white, .9f);
        }
        bool counter = false;
        foreach (var l in Limbs) if (l.Charge > .3f) counter = true; // koca vuruşa hazırlanırken yakalandı
        counter &= !Down;
        bool wasDown = Down;
        bool lowKick = limb >= 2 && !heavy;
        bool facing = Vector3.Dot(transform.forward, -dir) > .2f;
        int arms = (guardHeld[0] > 0f ? 1 : 0) + (guardHeld[1] > 0f ? 1 : 0);
        bool turned = Time.time - backTurnAt < .4f; // arkaya dönerek tuttu: yarım blok, karşılama yok
        if (turned) arms = Mathf.Min(arms, 1);
        bool guarded = facing && arms > 0 && !otg; // yerde yatan dönen tekmeyi tutamaz

        if (guarded)
        {
            bool parry = !turned && ((guardHeld[0] > 0f && guardHeld[0] < tune.parryWindow * Kit.Parry) || (guardHeld[1] > 0f && guardHeld[1] < tune.parryWindow * Kit.Parry));
            if (parry)
            {
                attacker.Stagger(.45f, 30f); // vuran bayılmaz: sendeler, nefesi kesilir
                attacker.Push(-dir * 6f);
                match.Popup("YEMEZLER!", transform.position, Color.yellow);
                match.HitStop(.06f, this, attacker);
                Sfx.Play(Sfx.Kind.Ding, transform.position);
                return;
            }
            var al = attacker.Limbs[limb];
            if (!friend && (al.Spin || al.Move == Move.UcanTekme)) attacker.Expose(); // özel hareket gardda kaldı: vuran açık verir
            Guard -= damage * (arms == 2 ? 1f : 1.5f);
            damage *= (arms == 2 ? .15f : .45f) + (Tired ? .15f : 0f); // yorgunun kolları düşük: gard az tutar
            knock *= arms == 2 ? .4f : .65f;
            Sfx.Play(Sfx.Kind.Block, transform.position);
            Fx.Block(transform.position + transform.forward * .6f + Vector3.up * .35f);
            if (Guard <= 0f)
            {
                Guard = MaxGuard; GoDizzy(1.4f);
                match.Popup("GARD GİTTİ!", transform.position, Color.magenta);
            }
        }
        else
        {
            string[] words = limb >= 2 ? (heavy ? HeavyKick : LowKick) : heavy ? HeavyWords : JabWords;
            if (heavy || Random.value < .12f) match.Popup(words[Random.Range(0, words.Length)], transform.position, heavy ? new Color(1f, .5f, .1f) : Color.yellow);
            if (lowKick) slowTimer = .35f;
            if (counter)
            {
                damage *= 1.4f; knock *= 1.35f; heavy = true;
                match.Popup("KONTRA!", transform.position + Vector3.up * .7f, Color.cyan, 1f);
            }
            if (wasDown) { damage *= otg ? .85f : .5f; knock *= otg ? .5f : .6f; }
            if (otg)
            {
                groundHit = true; downTimer = Mathf.Max(downTimer, .45f); // sekip yere geri düşer
                match.Popup("YERDE DE YER!", transform.position + Vector3.up * .3f, new Color(1f, .55f, .15f), 1f);
            }
        }
        hurtTime = Time.time;
        if (!guarded && !friend && attacker.HitStyle > 0) StyleHit(attacker, limb, ref damage, ref knock, dir, heavy);
        if (guarded) damage *= U(Upgrades.Up.Gard);

        damage *= Armor;
        Hp = Mathf.Max(0f, Hp - damage);
        if (Kit.Thorns > 0f && !guarded) { attacker.Hp = Mathf.Max(1f, attacker.Hp - damage * Kit.Thorns); attacker.hpLagWait = .4f; }
        if (!friend) attacker.GainSuper(damage * match.SuperRate);
        GainSuper(damage * match.SuperRate * .6f);
        knock *= Kit.Weight / Mathf.Sqrt(Kit.Size); // ağır olan az savrulur
        float lost = 1f - Hp / MaxHp;
        knock *= 1f + lost * .6f;
        if (!guarded)
        {
            // Hafif vuruş kontrolü almaz; ağır vuruş yalnızca denge varken alır
            bool drop = damage > tune.knockdownDamage && !wasDown && attacker.Limbs[limb].Heavy; // seri düz tekme yere sermez
            if (heavy && Hp > 0f && Lose(drop ? .75f : .28f))
            {
                foreach (var l in Limbs) { l.Timer = 0f; l.Charge = 0f; }
                if (drop) Knockdown(.75f); else stunTimer = Mathf.Max(stunTimer, .28f);
            }
        }
        if (!guarded && !friend)
        {
            chainN = Time.time - chainAt < 1.3f ? chainN + 1 : 1; chainAt = Time.time;
            if (chainN >= tune.chainMax && Hp > 0f && !Dizzy && !Down && !reeling)
            {
                // 3 vuruş üst üste: yiyen başında yıldızlarla sallanır, sonra yere düşer (bir vuruş daha yerse hemen)
                chainN = 0; stunTimer = 0f; reeling = true; reelDir = dir;
                foreach (var l in Limbs) { l.Timer = 0f; l.Charge = 0f; }
                dizzyTimer = Mathf.Max(dizzyTimer, tune.reelTime); Release();
                Push(dir * 2.5f);
                match.Popup("SERSEMLEDİ!", transform.position + Vector3.up * .7f, new Color(1f, .9f, .3f), 1.1f);
                Sfx.Play(Sfx.Kind.Combo, transform.position);
                match.Shake(.08f);
            }
            else if (reeling && Hp > 0f)
            {
                BeatenDown(dir, 7f); // sersemken bir daha yedi: savrulup yere düşer, seri biter
                attacker.Push(-dir * 1.5f);
            }
        }
        // Düz vuruş da hazırlanan hamleyi böler
        if (!guarded && !heavy && Time.time > freeUntil)
        {
            foreach (var l in Limbs) { if (l.Winding) l.Timer = 0f; l.Charge = 0f; }
            stunTimer = Mathf.Max(stunTimer, limb < 2 ? .1f : .14f);
        }
        if (guarded) Spend(damage * .6f);
        float power = Mathf.Clamp01(damage / 24f);
        bool mine = IsHuman || attacker.IsHuman;
        float stop = guarded ? .03f : heavy ? .1f + power * .08f : limb < 2 ? .05f : .065f;
        HitFreeze(stop); attacker.HitFreeze(stop * .85f);
        if (mine) Feel.Tap(guarded ? 0 : heavy ? 2 : IsHuman ? 1 : 0); // elde hissedilen darbe
        if (!guarded) visual.Tint(Color.white, heavy ? .16f : .09f);   // vurulan bir an bembeyaz parlar
        if (heavy && !guarded && mine) match.CameraKick(dir, .2f + power * .3f);
        hpLagWait = .45f;
        Vector3 push = dir * knock + Vector3.up * (heavy && !guarded ? Mathf.Min(knock * .34f, 4.2f) : 0f);
        Push(push);
        if (!guarded && !heavy) loco *= .3f;
        attacker.impulse *= .25f; // vuran, vurduğu yerde durur
        visual.Hit(dir, heavy ? 1.1f + power * .8f : .75f + power * .6f, limb);
        visual.SetBruise(lost);
        visual.Freeze(stop, heavy ? .12f : .055f);
        if (guarded) attacker.visual.Freeze(stop, .03f);
        if (!guarded)
        {
            Vector3 at = Vector3.Lerp(attacker.contact, transform.position - dir * .45f + Vector3.up * .2f, .35f);
            Fx.Impact(at, dir, heavy ? .5f + power * .5f : .1f + power * .6f, attacker.SideColor);
            float vol = mine ? 1f : .35f, pitch = 1f + Mathf.Min(attacker.combo - 1, 6) * .07f; // kombo sürdükçe tizleşir
            Sfx.Play(limb < 2 ? Sfx.Kind.Punch : Sfx.Kind.Kick, transform.position, vol, pitch);
            if (heavy) Sfx.Play(Sfx.Kind.Heavy, transform.position, vol);
            if (heavy && Random.value < .5f) Sfx.Play(Sfx.Kind.Squeak, transform.position, vol);
        }
        if (mine || heavy) match.Shake((heavy ? .2f + power * .25f : .07f) * (mine ? 1f : .2f));
        if (mine) match.CameraKick(dir, heavy ? .4f + power * .5f : .13f);
        if (Hp <= 0f) KnockOut(push, false);
    }

    void CountHit(Fighter o) { combo = Time.time - comboTime < 1.1f && lastHitTarget == o ? combo + 1 : 1; comboTime = Time.time; lastHitTarget = o; }
    public void TrainHeal() { Hp = MaxHp; }
    /// Süper zor dolar: maçta kişi başı ortalama 1, en çok 2 kez (bot maçlarında ölçüldü).
    public static float SuperFill = .26f; // .17 çok yavaştı
    public static float MakarnaReach = 1.7f; // düz yumruk/tekme makarna kol uzaması
    public static float GuardTurn = 600f; // arkaya dönüş hızı (derece/sn)
    public void GainSuper(float v) { if (!KnockedOut) Super = spent ? 0f : Mathf.Min(100f, Super + v * (v > 0f ? SuperFill * Kit.SuperGain * SuperMul * (V(Upgrades.Up.Super) >= 4 ? 1.3f : V(Upgrades.Up.Super) >= 2 ? 1.15f : 1f) : 1f)); }
    public float DrainSuper(float v) { float t = Mathf.Min(Super, v); Super -= t; return t; }
    void Heal(float v) { Hp = Mathf.Min(MaxHp, Hp + v); HpLag = Mathf.Max(HpLag, Hp); visual.SetBruise(1f - Hp / MaxHp); }

    void UseSuper()
    {
        bool partner = match.UnionOpenFor(this);
        if (slamming || sig != null && sigId != 100) return;
        if (SuperSpent && !partner) return;
        if (partner && Super >= tune.unionMin) { Super = 0f; SuperUses++; SuperSpent = true; match.StartUnion(this); return; }
        if (Super < 100f) return; // dolmamışken düğme özel hareket yapar (ComboDriver)
        if (sig != null) return;
        if (match.SuperBusy || match.UnionBusy) { if (Time.time > superTold && IsHuman) { superTold = Time.time + 1f; match.Popup("SIRANI BEKLE!", transform.position, Color.gray, .7f); } return; }
        if (QuickBusy) return;
        // karakterin kendi süper sahnesi; yalnız yakın çevresindeki rakipler girer
        var show = new SuperShow(match, this);
        if (!show.Pick())
        {
            if (Time.time > superTold) { superTold = Time.time + 1f; if (IsHuman || NetOwner >= 0) match.Popup("YAKININDA RAKİP YOK", transform.position, Color.gray, .8f); }
            return;
        }
        Super = 0f; SuperUses++; SuperSpent = true; match.RoundSuper = true;
        SuperRing.Make(transform, V(Upgrades.Up.Super), SideColor, .9f, match.ArenaRoot);
        Fx.Ring(transform.position + Vector3.up * .15f, Upgrades.SuperRange(V(Upgrades.Up.Super)) * 2f, SideColor); // etki alanı görünsün
        match.StartSuper(show);
    }
    float superTold;

    public void MakeDance(float s)
    {
        if (KnockedOut) return;
        danceT = s; dizzyTimer = Mathf.Max(dizzyTimer, s); poiseUntil = Mathf.Max(poiseUntil, Time.time + s + tune.poise);
        Release();
    }

    void SuperTick(float dt, bool fighting)
    {
        danceT -= dt;
        if (Kit.Regen > 0f && fighting && Hp > 0f && Hp < MaxHp) Hp = Mathf.Min(MaxHp, Hp + Kit.Regen * dt * MaxHp / 300f);
        if (giantT > 0f)
        {
            giantT -= dt;
            float k = Mathf.Clamp01(giantT * 3f) * Mathf.Clamp01((4.5f - giantT) * 5f);
            transform.localScale = Vector3.one * Kit.Size * Mathf.Lerp(1f, 1.75f, k);
            foreach (var f in match.Fighters.ToArray())
            {
                if (f == this || f.KnockedOut) continue;
                Vector3 d = f.transform.position - transform.position; d.y = 0;
                if (d.magnitude > 1.6f || bumpAt.TryGetValue(f, out float t) && Time.time < t) continue;
                bumpAt[f] = Time.time + .8f;
                f.SuperHit(this, 8f, d.normalized * 13f + Vector3.up * 4f, .2f);
                match.Popup("GÖBEEEK!", f.transform.position, Color.white, .9f);
                Sfx.Play(Sfx.Kind.Boing, transform.position);
            }
            if (giantT <= 0f) transform.localScale = Vector3.one * Kit.Size;
        }
        if (whirlT > 0f)
        {
            whirlT -= dt; whirlTick -= dt;
            if (whirlTick <= 0f) { whirlTick = .3f; AreaHit(transform.position, 1.9f, 4.5f, 6f, 1.5f, 0f); Fx.Puff(transform.position, new Color(.75f, .42f, .2f, .8f), 5, .7f, 4f); Sfx.Play(Sfx.Kind.Whoosh, transform.position, 4f); }
        }
        if (slippers > 0 && fighting)
        {
            slipperT -= dt;
            if (slipperT <= 0f)
            {
                slippers--; slipperT = .28f;
                var e = match.NearestEnemy(this, 99f);
                Vector3 d = e != null ? e.transform.position - transform.position : transform.forward; d.y = 0;
                var t = Projectile.Launch(this, match, e, Quaternion.Euler(0, slippers % 2 == 0 ? 55 : -55, 0) * d.normalized * 12f, .45f, 6f, 6f, 1.5f, .15f, 5.5f, "ŞAAAP!").Spin(1100f);
                t.Part(PrimitiveType.Cube, Vector3.zero, new Vector3(.3f, .08f, .75f), new Color(.2f, .55f, .9f));
                t.Part(PrimitiveType.Cube, new Vector3(0, .12f, .12f), new Vector3(.34f, .16f, .24f), new Color(1f, .85f, .2f));
                visual.Swing(1, .6f);
                Sfx.Play(Sfx.Kind.Whoosh, transform.position, 4f);
            }
        }
    }

    void UpdateSlam(float dt)
    {
        slamTime += dt;
        if (slamTime < .3f || (!Grounded() && slamTime < 2.2f)) { if (slamTime > .5f) Body.AddForce(Vector3.down * 25f, ForceMode.Acceleration); return; }
        slamming = false;
        match.Popup("SMAAAÇ!", transform.position, new Color(1f, .6f, .1f), 1f);
        Fx.Impact(transform.position + Vector3.down * .5f, Vector3.up, 1f, SideColor);
        Fx.Dust(transform.position + Vector3.down * .8f, 16, 1.2f);
        Sfx.Play(Sfx.Kind.Heavy, transform.position);
        match.Shake(.6f);
        AreaHit(transform.position, 2.5f, 15f, 9f, 5f, .3f);
    }

    /// Süper hareketlerin alan hasarı; gardı geçer.
    public void AreaHit(Vector3 c, float radius, float dmg, float knock, float up, float dizzy)
    {
        foreach (var f in match.Fighters.ToArray())
        {
            if (f == this || f.KnockedOut) continue;
            Vector3 d = f.transform.position - c; d.y = 0;
            if (d.magnitude > radius + .4f) continue;
            f.SuperHit(this, dmg, (d.sqrMagnitude > .01f ? d.normalized : transform.forward) * knock + Vector3.up * up, dizzy);
        }
    }

    /// Mağazadan alınan vuruş stilinin etkisi.
    void StyleHit(Fighter a, int limb, ref float damage, ref float knock, Vector3 dir, bool heavy)
    {
        Vector3 p = transform.position + Vector3.up * 1.1f - dir * .3f;
        int L = Mathf.Max(0, a.HitStyleLv - 1);
        switch (a.HitStyle)
        {
            case Shop.Ates:
                if (!heavy) break;
                damage *= 1.15f + .05f * L;
                Sfx.Play(Sfx.Kind.Fire, p, .8f);
                for (int i = 0; i < 3; i++) Fx.Puff(p, new Color(1f, .3f + Random.value * .5f, .05f, .95f), 3, .45f, 3.5f);
                break;
            case Shop.Buz:
                slowTimer = Mathf.Max(slowTimer, 1f + .3f * L);
                Fx.Puff(p, new Color(.75f, .95f, 1f, .9f), 6, .3f, 1.8f);
                break;
            case Shop.Elektrik:
                if (!heavy || Hp - damage <= 0f) break;
                stunTimer = Mathf.Max(stunTimer, .35f + .08f * L);
                Sfx.Play(Sfx.Kind.Zap, p, .8f);
                Fx.Puff(p, new Color(1f, 1f, .35f, 1f), 8, .2f, 5f);
                Fx.Ring(p, 1.2f, new Color(.6f, .9f, 1f));
                break;
            case Shop.Kasirga:
                if (limb < 2) break;
                knock *= 1.3f + .1f * L;
                Fx.Ring(transform.position + Vector3.up * .3f, 1.6f, new Color(.8f, 1f, .9f));
                break;
            case Shop.Zehir:
                poisonTimer = 2f + .5f * L;
                Fx.Puff(p, new Color(.5f, 1f, .3f, .9f), 5, .3f, 2f);
                break;
            case Shop.Yapiskan:
                knock *= .3f; damage *= 1.08f + .03f * L;
                Fx.Puff(p, new Color(1f, .6f, .9f, .9f), 4, .3f, 1.5f);
                break;
            case Shop.Firlatan:
                if (!heavy) break;
                Push(Vector3.up * (7f + L));
                Fx.Ring(transform.position + Vector3.up * .2f, 1.4f, new Color(.5f, .7f, 1f));
                break;
            case Shop.Vampir:
                a.Hp = Mathf.Min(a.MaxHp, a.Hp + damage * (.2f + .05f * L));
                Fx.Puff(a.transform.position + Vector3.up * 1.2f, new Color(1f, .25f, .35f, .9f), 3, .3f, 1.5f);
                break;
            case Shop.Sersem:
                if (!heavy || Random.value > .3f + .07f * L || Hp - damage <= 0f) break;
                GoDizzy(.9f);
                break;
            case Shop.Patlama:
                if (!heavy) break;
                Fx.Ring(p, 2.4f, new Color(1f, .7f, .2f)); Fx.Puff(p, new Color(1f, .6f, .15f, .95f), 6, .5f, 4f);
                foreach (var o in match.Fighters.ToArray())
                {
                    if (o == this || o == a || o.KnockedOut || a.SameTeam(o)) continue;
                    Vector3 d = o.transform.position - transform.position; d.y = 0;
                    if (d.magnitude > 2.6f + .2f * L) continue;
                    o.SuperHit(a, damage * (.4f + .1f * L), (d.sqrMagnitude > .01f ? d.normalized : dir) * 5f + Vector3.up * 2f, 0f);
                }
                break;
            case Shop.Kritik:
                if (Random.value > .18f + .04f * L) break;
                damage *= 1.8f; knock *= 1.2f;
                match.Popup("KRİTİK!", transform.position + Vector3.up * 1f, new Color(1f, .3f, 1f), 1f);
                break;
        }
    }

    public void SuperHit(Fighter from, float dmg, Vector3 push, float dizzy)
    {
        if (KnockedOut || Staged || !match.Fighting) return;
        if (from.SameTeam(this)) { dmg *= tune.friendlyFire; match.Popup("BEN SENDENİM!", transform.position + Vector3.up * .4f, Color.white, .9f); }
        Hp = Mathf.Max(0f, Hp - dmg * match.SuperDamage * Armor);
        hurtTime = Time.time;
        foreach (var l in Limbs) l.Timer = 0f;
        Release();
        if (Lose(Mathf.Max(.3f, dizzy * .6f)))
        {
            stunTimer = Mathf.Max(stunTimer, .3f);
            if (dizzy > 0f) dizzyTimer = Mathf.Max(dizzyTimer, dizzy * .6f);
        }
        HitFreeze(.1f); hpLagWait = .45f;
        if (IsHuman || from.IsHuman) Feel.Tap(dmg >= 6f ? 2 : 1);
        visual.Tint(Color.white, .12f);
        Push(push * Kit.Weight * Mathf.Pow(from.Kit.Size, 1.2f) / Mathf.Sqrt(Kit.Size));
        visual.Hit(push.sqrMagnitude > .01f ? push.normalized : Vector3.up, 1.6f, 0);
        visual.SetBruise(1f - Hp / MaxHp);
        visual.Freeze(.15f, .12f);
        Fx.Impact(transform.position + Vector3.up * .3f, push.normalized, .7f, from.SideColor);
        if (Hp <= 0f) KnockOut(push, false);
    }

    /// Peynire basınca kayar.
    public bool Slip()
    {
        if (Down || Time.time < slipTime || !match.Fighting || !Grounded()) return false;
        slipTime = Time.time + 2.2f;
        Hp = Mathf.Max(1f, Hp - 4f);
        if (Lose(.7f)) FallDown(.7f, "KAYDIII!");
        return true;
    }

    bool Grounded() => Physics.Raycast(transform.position, Vector3.down, HalfHeight * transform.localScale.y + .15f, ~0, QueryTriggerInteraction.Ignore);

    // Çok vuran yorulur: nefesi azalınca ter döker, kollarını düşürür, ağırlaşır; soluklanınca geçer.
    bool tired; float tiredTold = -9f;
    // Açık verme: gard alana kombo ya da özel hareket yapan sersemlemez, düşmez; yorulur (kollar iner, terler) ve bir süre korunamaz.
    float openUntil = -9f;
    public bool Exposed => Time.time < openUntil && !KnockedOut;
    public void Expose()
    {
        if (KnockedOut || Down || Exposed) return;
        openUntil = Time.time + 1.4f;
        stunTimer = Mathf.Max(stunTimer, .5f);
        Stamina = Mathf.Min(Stamina, 12f); staminaWait = .7f; tiredTold = Time.time + 5f; // yorgun düşer: kollar iner, ter (ağdakiler de nefesten görür)
        guardHeld[0] = guardHeld[1] = 0f;
        if (styleMove != 0) EndStyle();
        foreach (var l in Limbs) { l.Timer = 0f; l.Charge = 0f; }
        match.Popup("AÇIK VERDİ!", transform.position + Vector3.up * 1.1f, new Color(1f, .55f, .2f), 1.1f);
        Sfx.Play(Sfx.Kind.Boing, transform.position);
    }
    /// Bu dövüşçü şu an a'dan gelene gard tutuyor mu (yüzü ona dönük, kolları kalkık).
    public bool BlocksFrom(Fighter a)
    {
        if (KnockedOut || Down || !IsGuarding || a == null || a.SameTeam(this)) return false;
        Vector3 d = a.transform.position - transform.position; d.y = 0;
        return d.sqrMagnitude > .0001f && Vector3.Dot(transform.forward, d.normalized) > .2f;
    }
    public bool Tired { get { if (Stamina < 22f) tired = true; else if (Stamina > 55f) tired = false; return tired && !KnockedOut; } }
    // Seri dayak: 3 vuruş üst üste yiyen sallanır (başında yıldızlar); sersemken bir daha yerse yere düşer
    bool reeling; Vector3 reelDir;
    public bool Reeling => reeling && Dizzy;
    /// Seri dayağın sonu: yere düşer, başında yıldızlar döner; kalkana dek bir daha seri yemez.
    void BeatenDown(Vector3 dir, float push)
    {
        reeling = false; dizzyTimer = 0f; chainN = 0; stunTimer = 0f;
        foreach (var l in Limbs) { l.Timer = 0f; l.Charge = 0f; }
        Push(dir * push + Vector3.up * 1.5f);
        Knockdown(.9f); safeTimer = Mathf.Max(safeTimer, 1.3f);
        freeUntil = Time.time + 1.6f; poiseUntil = Mathf.Max(poiseUntil, Time.time + 1.6f);
        match.Popup("YERE!", transform.position + Vector3.up * .6f, Color.yellow, .9f);
        match.Shake(.12f);
    }

    public void GoDizzy(float s)
    {
        if (KnockedOut) return;
        s *= .6f;
        if (!Lose(s)) return;
        dizzyTimer = Mathf.Max(dizzyTimer, s);
        foreach (var l in Limbs) l.Timer = 0f;
        Release();
    }

    /// Ağır darbeyle yere serilme.
    void Knockdown(float s)
    {
        downTimer = Mathf.Max(downTimer, s);
        Release();
        Fx.Dust(transform.position + Vector3.down * .8f, 8, .9f);
    }

    public void TestFall(float s, float safe = 0f) { FallDown(s, "TEST"); safeTimer = safe; }
    /// Telefonda kaydırma hareketi gelince: isabet etmemiş düz yumruk/tekmeyi bırak, kaydırılan hareket hemen çıksın.
    public void CancelPlain()
    {
        foreach (var l in Limbs)
            if (l.Attacking && !l.Connected && (l.Move == Move.Yumruk || l.Move == Move.Tekme)) { l.Timer = 0f; l.Cooldown = 0f; l.Charge = 0f; }
    }
    /// Görüntü: hızlı dönen tekme yakında yerde yatan rakibe alçaktan savrulur.
    public bool DownFoeNear(float r)
    {
        foreach (var f in match.Fighters)
            if (f != null && f != this && f.LyingDown && !SameTeam(f) && (f.transform.position - transform.position).sqrMagnitude < r * r) return true;
        return false;
    }
    void FallDown(float s, string shout)
    {
        downTimer = Mathf.Max(downTimer, s);
        foreach (var l in Limbs) l.Timer = 0f;
        Release();
        match.Popup(shout, transform.position, Color.white, 1.1f);
        Fx.Dust(transform.position + Vector3.down * .8f, 8, .9f);
        match.Shake(.15f);
        visual.Hit(-transform.forward, .6f, 0);
        Sfx.Play(Sfx.Kind.Slide, transform.position);
    }

    void KnockOut(Vector3 push, bool ringOut)
    {
        if (IsHuman) { Feel.Tap(2); Feel.Notify(2); } else if (match.humans > 0) Feel.Tap(1);
        if (KnockedOut) return;
        giantT = whirlT = danceT = 0f; slippers = 0; transform.localScale = Vector3.one * Kit.Size;
        if (sig != null) EndSig(false);
        heldBy = null; koTime = 0f; koTurn = 1f;
        KnockedOut = true; Hp = 0f; downTimer = 0f;
        freezeT = 0f;
        foreach (var l in Limbs) l.Timer = 0f;
        Release();
        Body.constraints = RigidbodyConstraints.None; // serbest takla
        var kc = GetComponent<CapsuleCollider>(); kc.radius = Mathf.Max(.5f, Mathf.Max(Kit.Scale.x, Kit.Scale.z) * .55f); kc.height = 2f; // yatarken gövdesi kadar yer kaplasın
        if (!ringOut)
        {
            Body.linearVelocity = push * 1.1f + Vector3.up * 5f;
            Body.AddTorque(Random.onUnitSphere * 12f, ForceMode.VelocityChange);
        }
        match.OnKnockOut(this, ringOut);
    }

    void OnCollisionEnter(Collision c)
    {
        if (heldBy != null || sig != null) return;
        var fence = c.collider.GetComponent<FencePanel>();
        if (fence == null || fenceCooldown > 0f) return;
        float into = Vector3.Dot(c.relativeVelocity, fence.Inward);
        if (into < 6.5f || dodgeTimer > 0f || Time.time - hurtTime > 1f && match.FenceBounce < 1f) return; // kendi koşunla tele sekmezsin
        fenceCooldown = .3f;
        if (KnockedOut) { fence.Rattle(); return; }
        Vector3 tang = impulse - fence.Inward * Vector3.Dot(impulse, fence.Inward);
        impulse = tang + fence.Inward * Mathf.Min(into * match.FenceBounce, 18f);
        loco = Vector3.zero;
        Body.AddForce(Vector3.up * 1.5f, ForceMode.VelocityChange);
        // Yumruk yiyip tele yapışma
        if (into > 7.5f && Time.time - splatTime > 2.5f && Time.time - hurtTime < .6f && match.Fighting && !KnockedOut)
        {
            splatTime = Time.time;
            Hp = Mathf.Max(0f, Hp - 4f);
            if (Lose(.3f)) dizzyTimer = Mathf.Max(dizzyTimer, .3f);
            Sfx.Play(Sfx.Kind.Splat, transform.position);
            match.Popup("ŞLAAAP!", transform.position, new Color(.6f, 1f, 1f), 1f);
            match.Shake(IsHuman ? .3f : .08f);
            Fx.Impact(transform.position - fence.Inward * .4f, fence.Inward, .55f, Color.white);
            if (Hp <= 0f) { KnockOut(fence.Inward * 4f, false); return; }
        }
        fence.Rattle();
        visual.Hit(fence.Inward, .6f, 0);
        Sfx.Play(Sfx.Kind.Boing, transform.position);
    }

    static readonly string[] JabWords = { "PAT!", "ÇAT!", "ŞAP!", "TOK!", "PIT!" };
    static readonly string[] HeavyWords = { "GÜM!", "KÜT!", "OHA!", "BAAAM!", "ANNEM!" };
    static readonly string[] LowKick = { "BALDIRIM!", "ŞAK!", "AY DİZİM!" };
    static readonly string[] HeavyKick = { "ŞAAAK!", "UÇAN TEKME!", "ÇOTANK!" };
}

/// Kovboyun kısa süreli kement ipi.
public class Lasso : MonoBehaviour
{
    Transform a, b; float life = .6f; LineRenderer lr;
    public static void Show(Transform from, Transform to)
    {
        var l = new GameObject("Kement").AddComponent<Lasso>();
        l.a = from; l.b = to;
        l.lr = l.gameObject.AddComponent<LineRenderer>();
        l.lr.positionCount = 14; l.lr.startWidth = l.lr.endWidth = .09f; l.lr.numCapVertices = 3;
        l.lr.sharedMaterial = Fx.TrailMaterial();
        l.lr.startColor = l.lr.endColor = new Color(.85f, .65f, .3f, 1f);
    }
    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f || a == null || b == null) { Destroy(gameObject); return; }
        for (int i = 0; i < 14; i++)
        {
            float t = i / 13f;
            lr.SetPosition(i, Vector3.Lerp(a.position + Vector3.up * .4f, b.position + Vector3.up * .3f, t) + Vector3.up * Mathf.Sin(t * 12f + life * 30f) * .12f);
        }
    }
}


