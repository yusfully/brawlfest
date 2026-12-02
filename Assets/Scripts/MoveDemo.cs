using System.Collections;
using UnityEngine;

/// GELİŞTİR ekranında soldaki karakter seçili hareketi kum torbasına yapar; hasar üstünde görünür.
public class MoveDemo : MonoBehaviour
{
    public static int Kit = -1, Ver; public static Upgrades.Up Move;
    static float wantAt = -9f;
    /// Hud her kare çağırır; çağırmayı bırakınca önizleme kapanır.
    public static void Want(int kit, Upgrades.Up u, int v) { Kit = kit; Move = u; Ver = v; wantAt = Time.unscaledTime; }
    public static bool Active => Time.unscaledTime - wantAt < .3f;
    public static float Total, ShownAt = -9f; public static Vector3 BagPos;
    public static readonly Vector3 FighterAt = new Vector3(-.75f, .95f, 1.2f), BagTop = new Vector3(1.05f, 2.75f, 1.2f);

    MatchManager m;
    Transform pivot, bag, root;
    float tilt, tiltVel, hop, hopVel;
    Coroutine run; string playing = "";
    bool moving; int movingVer;

    public void Setup(MatchManager mm) { m = mm; }

    Fighter F => m != null && m.Preview != null ? m.Preview.GetComponent<Fighter>() : null;

    void Update()
    {
        var f = F;
        if (!Active || f == null)
        {
            if (run != null) { StopCoroutine(run); run = null; }
            if (playing != "") { playing = ""; if (f != null) { f.VerGrow(1f); f.Body.position = new Vector3(0, .95f, 1.2f); } }
            if (root != null) root.gameObject.SetActive(false);
            return;
        }
        if (root == null) Build();
        root.gameObject.SetActive(true);
        string key = Kit + ":" + (int)Move + ":" + Ver + ":" + f.GetInstanceID();
        if (key != playing)
        {
            if (run != null) StopCoroutine(run);
            playing = key; Total = 0f; ShownAt = -9f; tilt = tiltVel = hop = hopVel = 0f;
            f.Body.position = FighterAt;
            run = StartCoroutine(Loop(f));
        }
        // karakter torbaya dönük, hafif kameraya
        f.Body.MoveRotation(Quaternion.Euler(0, 112f, 0));
        Vector3 p = f.Body.position; p.x = Mathf.MoveTowards(p.x, FighterAt.x, Time.deltaTime * 3f); p.z = Mathf.MoveTowards(p.z, FighterAt.z, Time.deltaTime * 3f);
        f.Body.position = new Vector3(p.x, p.y, p.z);
        if (moving) f.VerAura(movingVer, Time.deltaTime);
        // torba yayı
        float dt = Time.deltaTime;
        tiltVel += (-tilt * 60f - tiltVel * 4f) * dt; tilt += tiltVel * dt;
        hopVel += (-hop * 80f - hopVel * 6f) * dt; hop += hopVel * dt;
        pivot.localRotation = Quaternion.Euler(0, 0, -tilt);
        pivot.localPosition = BagTop + Vector3.up * hop;
        BagPos = bag.position;
    }

    void Build()
    {
        root = new GameObject("KumTorbasi").transform; root.SetParent(transform);
        pivot = new GameObject("Asma").transform; pivot.SetParent(root); pivot.localPosition = BagTop;
        Make.Part(PrimitiveType.Cylinder, pivot, new Vector3(0, -.25f, 0), new Vector3(.04f, .25f, .04f), Make.Mat(new Color(.25f, .22f, .2f)), "Ip");
        bag = Make.Part(PrimitiveType.Capsule, pivot, new Vector3(0, -1.3f, 0), new Vector3(.62f, .75f, .62f), Make.Mat(new Color(.78f, .16f, .14f), .5f), "Torba");
        Make.Part(PrimitiveType.Cylinder, bag, new Vector3(0, .45f, 0), new Vector3(1.04f, .06f, 1.04f), Make.Mat(new Color(.95f, .9f, .8f)), "Serit");
        Make.Part(PrimitiveType.Cylinder, bag, new Vector3(0, -.45f, 0), new Vector3(1.04f, .06f, 1.04f), Make.Mat(new Color(.95f, .9f, .8f)), "Serit");
    }

    Vector3 HitPoint => bag.position + Vector3.left * .3f;

    void Hit(float dmg, float power, int v, float fxBig)
    {
        tiltVel += power * 260f; hopVel += power * 2f;
        Fx.Impact(HitPoint, Vector3.right, Mathf.Clamp01(power), Color.white);
        Fighter.VerHitFx(v, HitPoint, fxBig);
        Sfx.Play(power > .7f ? Sfx.Kind.Heavy : Sfx.Kind.Punch, HitPoint, .8f, 1f);
        Total += dmg; ShownAt = Time.unscaledTime;
    }

    IEnumerator Loop(Fighter f)
    {
        yield return new WaitForSeconds(.35f);
        while (true)
        {
            Total = 0f;
            int v = Ver; float dmg = Upgrades.DemoDamage(Kit, Move, v, out _);
            float kp = CharacterKit.Get(Kit).Power * (1f + Progress.KitPower(Kit));
            float bonus = Move == Upgrades.Up.Tuzak ? 0f : VerExtras.Bonus(v) * kp;
            dmg -= bonus;
            moving = true; movingVer = v;
            switch (Move)
            {
                case Upgrades.Up.KomboYumruk: case Upgrades.Up.KomboTekme: yield return Combo(f, v, dmg); break;
                case Upgrades.Up.Firlat: yield return Throw(f, v, dmg); break;
                case Upgrades.Up.OzelTutus: yield return Grab(f, v, dmg); break;
                case Upgrades.Up.Super: yield return SuperDemo(f, v, dmg); break;
                case Upgrades.Up.Tuzak: yield return TrapDemo(f, v, dmg); break;
                default: yield return Basic(f); break;
            }
            if (bonus > 0f)
            {
                var ff = f;
                yield return VerExtras.Run(this, v, KitStyles.EffectColor(Upgrades.Elem(Kit, 0)), KitStyles.EffectColor(Upgrades.Elem(Kit, 1)), () => ff != null ? ff.Hand(0).position : HitPoint, () => HitPoint,
                    (kind, d) => { Hit(d * kp, kind >= 2 ? 1.2f : .8f, 0, .5f); if (kind == 2) hopVel += 6f; }, root);
                yield return new WaitForSeconds(.2f);
            }
            moving = false; f.VerGrow(1f);
            yield return new WaitForSeconds(1.6f);
        }
    }

    IEnumerator Combo(Fighter f, int v, float dmg)
    {
        bool kickFirst = Move == Upgrades.Up.KomboTekme; // VUR→TEKME: yumruklar sonra tekmeler; TEKME→VUR: tersi
        var st = FightStyle.For(Kit);
        int hits = 2 + v;
        float sum = 8f * (v >= 2 ? 1.1f : 1f);
        for (int i = 0; i < hits; i++) sum += Fighter.ComboKickAt(kickFirst, i, hits) ? 2.6f : 2.1f;
        float spent = 0f;
        for (int i = 0; i < hits; i++)
        {
            bool kick = Fighter.ComboKickAt(kickFirst, i, hits);
            float gap = kick ? .17f : .12f, each = (kick ? 2.6f : 2.1f) / sum * dmg;
            int limb = kick ? 2 + i % 2 : i % 2;
            if (v >= 5 && i == hits - 1) f.DemoAttack(kick ? 3 : 1, kick ? global::Move.DonenTekme : global::Move.KocaYumruk, .3f);
            else f.DemoAttack(limb, kick ? global::Move.Tekme : global::Move.Yumruk, gap * 1.5f);
            yield return new WaitForSeconds(gap * .5f);
            Hit(each, .35f, v, .5f); spent += each;
            yield return new WaitForSeconds(gap * .5f);
        }
        bool finKick = !kickFirst;
        var fin = finKick ? (v >= 3 ? global::Move.UcanTekme : v >= 2 ? global::Move.DonenTekme : st.KickEnd == FightStyle.Finish.Launch ? global::Move.UcanTekme : global::Move.Tekme) : global::Move.KocaYumruk;
        f.DemoAttack(finKick ? 3 : 1, fin, .34f);
        if (!finKick && v >= 2) f.DemoAttack(0, global::Move.KocaYumruk, .34f);
        yield return new WaitForSeconds(.12f);
        Hit(dmg - spent, v >= 4 ? 1.5f : 1f, v, 1f);
        yield return new WaitForSeconds(.4f);
    }

    IEnumerator Throw(Fighter f, int v, float dmg)
    {
        int n = 1 + (v >= 2 ? 1 : 0) + (v >= 4 ? 1 : 0);
        var shot = Gear.ShotFor(Kit);
        for (int i = 0; i < n; i++)
        {
            f.DemoAttack(i % 2, global::Move.KocaYumruk, .3f);
            Vector3 a = f.Hand(i % 2).position;
            Fighter.VerHitFx(v, a, .4f);
            float s = v >= 5 ? .55f : v >= 4 ? .42f : .3f;
            var b = Make.Part(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * s, Make.Mat(v >= 5 ? Fighter.VerColor(5) : shot.Color, .6f), "Atis");
            StartCoroutine(Fly(b, a, v, dmg / n));
            yield return new WaitForSeconds(.22f);
        }
        yield return new WaitForSeconds(.5f);
    }

    IEnumerator Fly(Transform b, Vector3 a, int v, float dmg)
    {
        for (float t = 0; t < .32f; t += Time.deltaTime)
        {
            b.position = Vector3.Lerp(a, HitPoint, t / .32f) + Vector3.up * Mathf.Sin(t / .32f * Mathf.PI) * .5f;
            if (v > 0 && Random.value < .6f) Fx.Puff(b.position, v == 2 ? new Color(1f, .4f, .1f, .9f) : Fighter.VerColor(v), 1, .18f, .5f);
            yield return null;
        }
        Destroy(b.gameObject);
        Hit(dmg, .8f, v, .8f);
    }

    IEnumerator Grab(Fighter f, int v, float dmg)
    {
        f.VerGrow(Fighter.VerSize(v));
        f.DemoAttack(0, global::Move.KocaYumruk, .35f); f.DemoAttack(1, global::Move.KocaYumruk, .35f);
        yield return new WaitForSeconds(.15f);
        for (int i = 0; i < 3; i++) { hopVel += 4f; Hit(dmg * .15f, .3f, v, .5f); yield return new WaitForSeconds(.18f); }
        f.DemoAttack(1, global::Move.KocaYumruk, .35f);
        yield return new WaitForSeconds(.12f);
        Hit(dmg * .55f, v >= 4 ? 1.6f : 1.1f, v, 1.1f);
        yield return new WaitForSeconds(.4f);
    }

    IEnumerator SuperDemo(Fighter f, int v, float dmg)
    {
        var q = Fighter.QuickOf(Kit); float big = v >= 4 ? 1.4f : 1f;
        SuperRing.Make(f.transform, v, Color.white, 1.1f, root);
        Fx.Ring(f.transform.position + Vector3.up * .2f, Upgrades.SuperRange(v) * 2f, Fighter.VerColor(Mathf.Max(1, v)));
        yield return new WaitForSeconds(.15f);
        if (q.kind == 2) // tepesine iner, çevresine şok dalgası
        {
            var p = SigProp.Make(q.prop, null, Vector3.zero, root, 1.6f * big);
            p.Life(1.1f);
            Vector3 spot = f.transform.position; spot.y = 0;
            p.FallTo(spot + Vector3.up * 8f, spot + Vector3.up * 2.6f);
            for (float t = 0; t < .5f && !p.Landed; t += Time.deltaTime) yield return null;
            Fx.Ring(spot + Vector3.up * .1f, Fighter.QuickRange * 2f, Fighter.VerColor(Mathf.Max(1, v)));
            hopVel += 6f; Hit(dmg, 1.6f, v, 1.3f); p.Closing = true;
        }
        else // çevresinde bir tur döner
        {
            bool ship = q.prop == "gemi";
            float rad = q.kind == 1 ? 1.4f : 1.8f, y = ship ? -.85f : 1.1f;
            var p = SigProp.Make(q.prop, null, Vector3.zero, root, (q.kind == 1 ? 1.3f : 1.2f) * big);
            p.Life(.9f);
            bool done = false;
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                float a = Mathf.PI + t / .45f * Mathf.PI * 2f; // arkadan başlar, torbaya yarıda değer
                Vector3 o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 at = f.transform.position + o * rad + Vector3.up * y;
                p.transform.position = at; p.transform.rotation = Quaternion.LookRotation(new Vector3(-o.z, 0, o.x));
                if (!done && Mathf.Cos(a) > .9f) { done = true; Hit(dmg, 1.6f, v, 1.3f); }
                yield return null;
            }
            if (!done) Hit(dmg, 1.6f, v, 1.3f);
            p.Closing = true;
        }
        yield return new WaitForSeconds(.5f);
    }

    IEnumerator TrapDemo(Fighter f, int v, float dmg)
    {
        var tr = Gear.TrapFor(Kit);
        Vector3 at = new Vector3(bag.position.x, .03f, 1.2f);
        float r = v >= 3 ? 1.35f : .95f;
        var disk = Make.Part(PrimitiveType.Cylinder, root, at, new Vector3(r, .03f, r), Make.Mat(v >= 5 ? Fighter.VerColor(5) : tr.Color, .4f), "Tuzak");
        f.DemoAttack(2, global::Move.Tekme, .25f);
        yield return new WaitForSeconds(.7f);
        int uses = v >= 5 ? 2 : 1;
        for (int i = 0; i < uses; i++)
        {
            Fx.Ring(at + Vector3.up * .2f, 2.2f, tr.Color);
            hopVel += 10f; Hit(dmg / uses, 1f, v, 1f);
            yield return new WaitForSeconds(.45f);
        }
        Destroy(disk.gameObject);
        yield return new WaitForSeconds(.2f);
    }

    IEnumerator Basic(Fighter f)
    {
        for (int i = 0; i < 2; i++) { f.DemoAttack(i, global::Move.Yumruk, .2f); yield return new WaitForSeconds(.1f); Hit(0f, .4f, 0, .5f); yield return new WaitForSeconds(.2f); }
    }
}
