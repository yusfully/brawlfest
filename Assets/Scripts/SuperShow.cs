using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class Fighter
{
    /// Süper sahnesine alınır: kimse dokunamaz, sahne yönetir.
    public void Grip()
    {
        if (sig != null) EndSig(false);
        heldBy = null; ResetSig();
        giantT = whirlT = danceT = 0f; slippers = 0; slamming = false; freezeT = pendingUp = 0f;
        dizzyTimer = stunTimer = downTimer = dodgeTimer = buffTimer = 0f;
        transform.localScale = Vector3.one;
        foreach (var l in Limbs) { l.Timer = 0f; l.Charge = 0f; }
        Release();
        loco = impulse = Vector3.zero;
        Staged = true; Gesture = 0; stageVel = Vector3.zero; Pose = SigPose.Yok; safeTimer = 99f;
        if (!Body.isKinematic) Body.linearVelocity = Vector3.zero;
        Body.interpolation = RigidbodyInterpolation.None;
        Body.isKinematic = true;
        GetComponent<Collider>().enabled = false;
    }

    bool modelOff; Renderer[] allRends;
    /// Yakın planda kameranın önünü kapatan boksör görünmez olur (yalnızca bu ekranda).
    public void ShowModel(bool on)
    {
        if (modelOff == !on) return;
        modelOff = !on;
        if (!on) allRends = GetComponentsInChildren<Renderer>(true);
        foreach (var r in allRends) if (r != null) r.forceRenderingOff = !on;
    }

    public void Ungrip(float safe)
    {
        if (!Staged) return;
        DropProp();
        Pose = SigPose.Yok; flatT = danceT = 0f; transform.localScale = Vector3.one; safeTimer = safe;
        GetComponent<Collider>().enabled = true;
        Vector3 p = transform.position; Vector3 g = new Vector3(p.x, 0, p.z);
        g = Vector3.ClampMagnitude(g, match.ArenaHalf - .9f);
        At(new Vector3(g.x, Mathf.Clamp(p.y, .95f, 3f), g.z), Quaternion.Euler(0, transform.eulerAngles.y, 0));
        Unstage();
        Body.linearVelocity = Vector3.zero;
    }

    public bool SuperTarget(Fighter by) => !KnockedOut && !Staged && !Held && !(sig != null && sigId == 100) && !Evades(by);
    public void SetFlat(bool on) => flatT = on ? 9f : 0f;
    public void SetDance(bool on) => danceT = on ? 9f : 0f;
    public void SuperHeal(float v) => Heal(v);

    /// Sahne içi vuruş: can gider ama nakavt son vuruşa kalır.
    public void SceneHit(Fighter t, float dmg, Vector3 dir)
    {
        CountHit(t);
        t.Hp = Mathf.Max(1f, t.Hp - dmg * U(Upgrades.Up.Super) * t.Armor); t.hpLagWait = .45f; t.hurtTime = Time.time;
        t.visual.Hit(dir, 1.1f, Random.Range(0, 4)); if (Random.value > .3f) t.visual.NoFlash(); t.visual.SetBruise(1f - t.Hp / t.MaxHp); t.visual.Freeze(.08f, .1f);
        Fx.Impact(t.transform.position + Vector3.up * .3f, dir, .55f, SideColor);
    }
    public void SceneCount(Fighter t) => CountHit(t);
    public void SceneFinish(Fighter t, float dmg, Vector3 push)
    {
        CountHit(t);
        t.safeTimer = 0f;
        t.SuperHit(this, dmg * U(Upgrades.Up.Super), push, 0f);
        if (!t.KnockedOut && !t.SuperGuarded) t.Knockdown(1.1f);
    }
}

/// Süper sahnesi: yakın plan + karaktere özel dev olay + final.
public class SuperShow
{
    readonly MatchManager m; public readonly Fighter me; readonly List<Fighter> vs = new List<Fighter>();
    readonly Dictionary<Fighter, float> budget = new Dictionary<Fighter, float>(), dealt = new Dictionary<Fighter, float>();
    readonly List<SigProp> props = new List<SigProp>();
    Fighter main; Vector3 c; float s = 1f, cine; bool over;
    static readonly Quaternion Front = Quaternion.Euler(0, 180, 0);
    Vector3 M => c + new Vector3(s * 3f, .95f, 0);
    Quaternion ToC => Quaternion.LookRotation(Vector3.right * -s);
    bool Ok => !over && m.Fighting && me != null && !me.KnockedOut;

    public SuperShow(MatchManager match, Fighter f) { m = match; me = f; }
    /// Süperin etki alanı: karakterin çevresinde bu kadar metre.
    public const float Range = 3.2f;

    public bool Pick()
    {
        var l = new List<Fighter>();
        foreach (var f in m.Fighters) if (f != me && !f.KnockedOut && !f.SameTeam(me)) l.Add(f);
        l.Sort((a, b) => (a.transform.position - me.transform.position).sqrMagnitude.CompareTo((b.transform.position - me.transform.position).sqrMagnitude));
        foreach (var f in l)
        {
            Vector3 to = f.transform.position - me.transform.position; to.y = 0;
            float d = to.magnitude;
            if (vs.Count >= 4 || d > Upgrades.SuperRange(me.V(Upgrades.Up.Super)) + .4f) continue; // yalnız yakın çevresindekiler (her yönden)
            if (f.SuperTarget(me)) vs.Add(f);
        }
        if (vs.Count == 0) return false;
        main = vs[0];
        float up = me.U(Upgrades.Up.Super) * (me.V(Upgrades.Up.Super) >= 5 ? 1.2f : 1f);
        for (int i = 0; i < vs.Count; i++) { budget[vs[i]] = Mathf.Min(40f, (i == 0 ? (vs.Count == 1 ? 28f : 24f) : 18f) * me.Power * Mathf.Sqrt(me.Kit.Power) * up); dealt[vs[i]] = 0f; }
        c = main.transform.position; c.y = 0; c = Vector3.ClampMagnitude(c, 3.6f);
        s = me.transform.position.x >= main.transform.position.x ? 1f : -1f;
        if (Mathf.Abs(c.x + s * 3f) > 6.4f) s = -s;
        return true;
    }

    public void Abort()
    {
        if (over) return;
        over = true;
        Clear();
        if (me != null) me.Ungrip(.4f);
        foreach (var v in vs) if (v != null) v.Ungrip(.3f);
        m.SuperCamEnd();
    }

    void Clear() { foreach (var p in props) if (p != null) p.Closing = true; props.Clear(); }

    int Kit => System.Array.IndexOf(CharacterKit.All, me.Kit);
    bool Wide => Kit == 2 || Kit == 4 || Kit == 6 || Kit == 12 || Kit == 10 || Kit == 3 || Kit == 13 || Kit >= 16;

    public IEnumerator Run()
    {
        bool human = m.humans == 0 || me.IsHuman || me.NetOwner >= 0;
        foreach (var v in vs) human |= v.IsHuman || v.NetOwner >= 0;
        me.Grip();
        foreach (var v in vs) { v.Grip(); v.BeginSuperGuard(); }
        float close = .22f; // yakın plan beklemesi yok
        int mask = 1 << m.Fighters.IndexOf(me);
        foreach (var v in vs) mask |= 1 << m.Fighters.IndexOf(v);
        m.SuperCam(me, mask, c, close, Wide);
        m.Cut(me.Kit.SuperName, me.DisplayName, me.SideColor); NetGame.Cut(me.Kit.SuperName, me.DisplayName, me.SideColor);
        Crowd.Excitement = 1.5f;
        Sfx.Jingle(Kit, me.transform.position);
        Sfx.Play(Sfx.Kind.Bell, me.transform.position, 1f, .6f);
        me.Act(Gestures.Charge);
        Vector3 home = me.transform.position; home.y = .95f;
        Vector3[] from = new Vector3[vs.Count], mark = new Vector3[vs.Count];
        for (int i = 0; i < vs.Count; i++)
        {
            from[i] = vs[i].transform.position; from[i].y = .95f;
            mark[i] = c + new Vector3(((i + 1) / 2) * 1.35f * (i % 2 == 0 ? -1f : 1f), .95f, i % 2 == 0 ? .25f * i : -.35f);
        }
        Quaternion r0 = me.transform.rotation;
        float nextFx = 0f;
        for (float t = 0; t < close && Ok; t += Time.deltaTime)
        {
            me.At(home, Quaternion.Slerp(r0, Front, t * 9f));
            for (int i = 0; i < vs.Count; i++) vs[i].At(Vector3.Lerp(vs[i].transform.position, from[i], .2f), vs[i].transform.rotation);
            foreach (var v in vs) if (v.PollSuperGuard(me.transform.position)) v.Act(Gestures.Shock);
            if (t > nextFx) { nextFx = t + .09f; Fx.Puff(home + Vector3.down * .5f + Random.insideUnitSphere * .9f, me.SideColor, 1, .5f, 3.2f); Fx.Puff(home + Random.insideUnitSphere, Color.white, 1, .25f, 4f); }
            if (t > close * .42f && t - Time.deltaTime <= close * .42f) { Fx.Ring(home, 7f, me.SideColor); Fx.Ring(home, 4f, Color.white); m.Shake(.5f); Sfx.Play(Sfx.Kind.Heavy, home); foreach (var v in vs) { v.Act(Gestures.Panic); } }
            yield return null;
        }
        if (Ok)
        {
            Fx.Puff(home, Color.white, 6, 1f, 2f);
            yield return Go(.16f, u =>
            {
                me.At(Vector3.Lerp(home, M, u), ToC);
                for (int i = 0; i < vs.Count; i++) vs[i].At(Vector3.Lerp(from[i], mark[i], u), Quaternion.LookRotation(Vector3.right * s + Vector3.back * .6f));
            });
            me.Act(0);
            yield return Scene(Kit, mark);
        }
        if (over) yield break;
        if (!Ok) { Abort(); yield break; }
        Finish();
    }

    void Finish()
    {
        over = true;
        Clear();
        float total = 0f;
        me.Ungrip(.7f);
        foreach (var v in vs) v.Ungrip(0f);
        // ağır çekim yok: süper bitince oyun hemen akar
        m.Shake(1f);
        Sfx.Play(Sfx.Kind.Heavy, c, 1f, .7f); Sfx.Play(Sfx.Kind.Knockout, c);
        foreach (var v in vs)
        {
            Vector3 p = v.transform.position, d = p - c; d.y = 0;
            if (d.sqrMagnitude < .1f) d = Vector3.right * -s;
            Fx.Ring(p, 5f, me.SideColor); Fx.Puff(p, me.SideColor, 5, .6f, 5f); Fx.Puff(p, Color.white, 5, .5f, 6f);
            float left = Mathf.Max(3f, Budget(v) - dealt[v]);
            total += dealt[v] + left;
            m.Popup(Mathf.RoundToInt(dealt[v] + left).ToString(), p + Vector3.up * .5f, new Color(1f, .9f, .2f), 1.6f);
            me.SceneFinish(v, left, d.normalized * 11f + Vector3.up * 6f);
        }
        m.SuperTotal(Mathf.RoundToInt(total), vs.Count);
        if (main != null) me.VerExtra(me.V(Upgrades.Up.Super), main); // versiyon ekleri: ateş topu, yıldırım…
        m.SuperCamEnd(.85f);
    }

    // ---- Yardımcılar ----
    const float Pace = .55f; // süper ne çok kısa ne çok uzun: ~2-2,5 sn
    IEnumerator Go(float d, System.Action<float> a)
    {
        d *= Pace;
        for (float t = 0; t < d && Ok; t += Time.deltaTime) { a(t / d); yield return null; }
        if (Ok) a(1f);
    }
    SigProp P(string kind, Vector3 pos, float size, Quaternion rot)
    {
        var p = SigProp.Make(kind, null, Vector3.zero, m.ArenaRoot, size);
        p.transform.SetPositionAndRotation(pos, rot);
        props.Add(p);
        return p;
    }
    SigProp P(string kind, Vector3 pos, float size) => P(kind, pos, size, Quaternion.identity);
    float Budget(Fighter v) => budget[v] * (v.SuperGuarded ? .3f : 1f);
    void Tick(Fighter v, float f, Vector3 dir)
    {
        float b = Budget(v), d = Mathf.Min(b * f, Mathf.Max(0f, b * .72f - dealt[v]));
        dealt[v] += d;
        me.SceneHit(v, d, dir);
    }
    void TickAll(float f, Vector3 dir, Sfx.Kind k = Sfx.Kind.Punch, float pitch = 1f) { foreach (var v in vs) Tick(v, f, dir); Sfx.Play(k, c, 1f, pitch); m.Shake(.28f); }
    void Boom(Vector3 p, float size)
    {
        p.y = .25f;
        Fx.Ring(p, size * 2f, Color.white); Fx.Dust(p, 14, size * .5f); Fx.Impact(p + Vector3.up * .5f, Vector3.up, 1f, new Color(1f, .5f, .1f));
        Sfx.Play(Sfx.Kind.Heavy, p); m.Shake(.25f + size * .12f);
    }
    void Fire(Vector3 p, int n, float size) { Fx.Puff(p, new Color(1f, .45f, .08f, .9f), n, size, 3f); Fx.Puff(p, new Color(1f, .85f, .25f, .9f), n / 2, size * .6f, 2f); }
    void Say(string t, Vector3 p, float life = 1.1f) => m.Popup(t, p, Color.white, life);
    static float E(float u) => 1f - (1f - u) * (1f - u);
    void AllAct(int g) { foreach (var v in vs) v.Act(g); }
    void AllFlat(bool on) { foreach (var v in vs) v.SetFlat(on); }

    // ---- 16 sahne ----
    IEnumerator Scene(int k, Vector3[] mark)
    {
        float next = 0f; int n = vs.Count;
        Vector3 up = Vector3.up;
        switch (k)
        {
            case 0: // Kement: hepsini bağla, boğayla sürükle
            {
                foreach (var v in vs) Lasso.Show(me.transform, v.transform);
                Sfx.Play(Sfx.Kind.Whoosh, c, 4f); AllAct(Gestures.Panic);
                yield return Go(.3f, u => { for (int i = 0; i < n; i++) vs[i].At(Vector3.Lerp(mark[i], c + new Vector3((i - (n - 1) * .5f) * .55f, .95f, 0), E(u)), Front); });
                if (!Ok) yield break;
                Boom(c, 1f); TickAll(.12f, up);
                Say("YİİİHAAA!", me.transform.position);
                var rope = P("ip", c + up * .9f, 1f);
                me.StageProp("boga", new Vector3(0, -.9f, 0), 1.7f);
                float R = 2.7f, a0 = s > 0 ? 0f : Mathf.PI; Vector3 Pt(float a) => c + new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R);
                yield return Go(1.5f, u =>
                {
                    float a = a0 + E(u) * .4f * Mathf.PI + u * Mathf.PI * 2.1f; Vector3 p = Pt(a), q = Pt(a - .95f);
                    me.StageLook(SigPose.Binis, Vector3.zero); me.At(p + up * 1.35f, Quaternion.LookRotation(Pt(a + .1f) - p));
                    q.y = .95f + Mathf.Abs(Mathf.Sin(u * 26f)) * .5f;
                    for (int i = 0; i < n; i++) vs[i].At(q + new Vector3(Mathf.Sin(i * 2f) * .45f, 0, Mathf.Cos(i * 2f) * .45f), Quaternion.Euler(u * 1100f, u * 500f, 60f));
                    if (rope != null) rope.transform.SetPositionAndRotation(q, Quaternion.Euler(u * 900f, 0, 70f));
                    Fx.Dust(q + Vector3.down * .7f, 3, 1f);
                    if (u > next) { next = u + .16f; Lasso.Show(me.transform, main.transform); TickAll(.09f, up, Sfx.Kind.Kick); Say("AY!", q, .5f); }
                });
                me.StageLook(SigPose.Yok, Vector3.zero);
                if (rope != null) rope.Closing = true;
                yield return Go(.4f, u => { for (int i = 0; i < n; i++) vs[i].At(Vector3.Lerp(vs[i].transform.position, mark[i] + up * Mathf.Sin(u * Mathf.PI) * 3.5f, u), Quaternion.Euler(u * 720f, 0, 0)); });
                break;
            }
            case 1: // Acı biber: ateş püskür
            {
                var b = P("biber", M + up * 1.6f, 1.2f);
                yield return Go(.35f, u => { if (b != null) b.transform.SetPositionAndRotation(Vector3.Lerp(M + up * 2.2f, M + up * .45f, u), Quaternion.Euler(0, 0, u * 200f)); });
                if (b != null) b.Closing = true;
                Say("ACIIII!", M); Sfx.Play(Sfx.Kind.Slide, M, 1f, 1.4f); me.Act(Gestures.Blast); AllAct(Gestures.Panic);
                Vector3 mouth = M + up * .35f + Vector3.right * -s * .7f;
                var fl = new SigProp[6]; for (int i = 0; i < 6; i++) fl[i] = P("alev", mouth, .5f + i * .3f);
                yield return Go(1.7f, u =>
                {
                    float sweep = Mathf.Sin(u * 9f) * 1.2f;
                    for (int i = 0; i < 6; i++)
                    {
                        float q = Mathf.Repeat(u * 5f + i / 6f, 1f);
                        Vector3 p = mouth + new Vector3(-s * q * 6.5f, Mathf.Sin(u * 30f + i) * .25f * q, sweep * q);
                        if (fl[i] != null) { fl[i].transform.SetPositionAndRotation(p, Quaternion.Euler(u * 900f, i * 60f, 0)); }
                        if (Random.value < .5f) Fire(p, 2, .5f + q * 1.5f);
                    }
                    for (int i = 0; i < n; i++)
                    {
                        vs[i].At(mark[i] + up * Mathf.Abs(Mathf.Sin(u * 22f + i)) * 1f + Vector3.right * -s * u * .8f, Quaternion.Euler(0, u * 900f, 0));
                        if (Random.value < .25f) Fx.Puff(vs[i].transform.position + up, new Color(.15f, .12f, .12f, .8f), 1, .9f, 1.5f);
                    }
                    if (u > next) { next = u + .13f; TickAll(.09f, up, Sfx.Kind.Splat, .7f); }
                });
                for (int i = 0; i < n; i++) Fire(vs[i].transform.position, 14, 1.6f);
                break;
            }
            case 2: // Smaç: rakibi potadan geçir
            {
                var pota = P("pota", c + up * 3.6f + Vector3.right * -s * .2f, 1.5f, Quaternion.LookRotation(Vector3.right * s));
                me.Act(Gestures.Blast); Say("KALDIRIYOR!", M);
                yield return Go(.3f, u => { main.At(Vector3.Lerp(mark[0], M + new Vector3(0, 1.7f, 0), u), Quaternion.Euler(u * 500f, 0, 0)); });
                yield return Go(.6f, u =>
                {
                    Vector3 p = Vector3.Lerp(M, c + up * 6.2f + Vector3.right * s * .5f, u); p.y += Mathf.Sin(u * Mathf.PI) * 1.2f;
                    me.At(p, Quaternion.LookRotation(Vector3.right * -s) * Quaternion.Euler(u * 360f, 0, 0));
                    main.At(p + up * 1.4f, Quaternion.Euler(u * 1400f, 0, 0));
                    Fx.Puff(p, new Color(1f, .5f, .1f, .8f), 1, .9f, 1f);
                });
                Sfx.Play(Sfx.Kind.Ding, c);
                yield return Go(.28f, u => { me.At(c + up * (6.2f + u * .25f) + Vector3.right * s * .5f, ToC); main.At(c + up * (7.5f + u * .3f), Quaternion.Euler(u * 300f, 0, 0)); });
                yield return Go(.13f, u => { main.At(Vector3.Lerp(c + up * 7.7f, c + up * .5f, u), Quaternion.Euler(180f, 0, 0)); me.At(Vector3.Lerp(c + up * 6.4f, c + up * 2.6f, u) + Vector3.right * s * .5f, ToC); });
                if (!Ok) yield break;
                Say("SMAAAÇ!", c + up * 1.5f, 1.4f); Boom(c, 3.4f); main.SetFlat(true); main.At(c + up * .95f, Front); TickAll(.5f, up, Sfx.Kind.Heavy, .8f);
                yield return Go(.5f, u => { me.At(c + up * Mathf.Lerp(2.6f, .95f, u) + Vector3.right * s * (.5f + u * 1.5f), ToC); for (int i = 1; i < n; i++) vs[i].At(mark[i] + new Vector3((mark[i].x - c.x) * u, Mathf.Sin(u * Mathf.PI) * 3f, 0), Quaternion.Euler(u * 720f, 0, 0)); });
                break;
            }
            case 3: // Bomba yağmuru
            {
                me.Act(Gestures.Point); Say("HAVA DESTEĞİ!", M); Sfx.Play(Sfx.Kind.Slide, c); AllAct(Gestures.Panic);
                yield return Go(.3f, u => { });
                int count = 9;
                for (int b = 0; b < count && Ok; b++)
                {
                    int vi = b % n; Vector3 tp = vs[vi].transform.position; tp.y = .4f; tp += new Vector3(Random.Range(-.5f, .5f), 0, Random.Range(-.4f, .4f));
                    var bomb = P("bomba", tp + up * 9f, 1.5f);
                    yield return Go(.17f, u => { if (bomb != null) bomb.transform.SetPositionAndRotation(Vector3.Lerp(tp + new Vector3(s * 2f, 9f, 0), tp, u * u), Quaternion.Euler(0, 0, s * 15f)); });
                    if (!Ok) yield break;
                    if (bomb != null) bomb.Closing = true;
                    Fire(tp + up * .4f, 12, 2f); Fx.Puff(tp, new Color(.2f, .18f, .18f, .8f), 5, 1.8f, 2f); Boom(tp, 2f); Tick(vs[vi], .13f, up); vs[vi].Act(Gestures.Tumble);
                    int q = vi; Vector3 m0 = mark[q];
                    vs[q].At(m0 + up * .9f, Front);
                    if (n == 1 || b >= n) yield return Go(.05f, u => { });
                }
                var big = P("bomba", c + up * 10f, 4f);
                Say("BİR DE BÜYÜĞÜ!", c + up * 2f);
                for (int i = 0; i < n; i++) { vs[i].At(mark[i], Front); vs[i].Act(Gestures.Panic); }
                yield return Go(.55f, u => { if (big != null) big.transform.position = Vector3.Lerp(c + up * 10f, c + up * .8f, u * u); });
                for (int i = 0; i < 4; i++) Fire(c + Random.insideUnitSphere * 2f + up, 16, 2.6f);
                Boom(c, 4.5f);
                break;
            }
            case 4: // Kum hortumu
            {
                me.Act(Gestures.Point); AllAct(Gestures.Tumble); Say("KASIRGAAA!", M);
                var h = P("hortum", c, 1f); h.Spin = 760f;
                var deve = P("deve", c, .9f); float ph = 0f;
                yield return Go(2.1f, u =>
                {
                    ph += Time.deltaTime * (5f + u * 7f);
                    for (int i = 0; i < n; i++)
                    {
                        float y = 1f + Mathf.Clamp01(u * 1.6f) * (2.6f + Mathf.Sin(ph * .7f + i * 2f) * 1.2f), r = 1.1f + y * .42f, a = ph + i * Mathf.PI * 2f / n;
                        vs[i].At(c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), Quaternion.Euler(ph * 60f, ph * 90f, 0));
                    }
                    if (deve != null) { float a = ph * .8f + 2f, y = 2f + u * 3f; deve.transform.SetPositionAndRotation(c + new Vector3(Mathf.Cos(a) * 3f, y, Mathf.Sin(a) * 3f), Quaternion.Euler(0, ph * 80f, ph * 40f)); }
                    float da = Random.value * 6.3f; Fx.Puff(c + new Vector3(Mathf.Cos(da) * 2f, Random.value * 5f, Mathf.Sin(da) * 2f), new Color(.93f, .78f, .48f, .7f), 2, 1.3f, 2.4f);
                    if (u > next) { next = u + .16f; TickAll(.1f, up, Sfx.Kind.Whoosh, .7f); }
                });
                if (h != null) h.Closing = true;
                Vector3[] f0 = new Vector3[n]; for (int i = 0; i < n; i++) f0[i] = vs[i].transform.position;
                yield return Go(.22f, u => { for (int i = 0; i < n; i++) vs[i].At(Vector3.Lerp(f0[i], mark[i], u * u), Quaternion.Euler(180f, 0, 0)); if (deve != null) deve.transform.position = Vector3.Lerp(c + up * 5f, c + up * .2f, u * u); });
                for (int i = 0; i < n; i++) Boom(mark[i], 2.2f);
                break;
            }
            case 5: // Dev tost
            {
                var pud = P("peynir", c + up * .05f, 1f); me.Act(Gestures.Point); AllAct(Gestures.Panic); Say("TOST YAPIYORUM!", M);
                Sfx.Play(Sfx.Kind.Splat, c);
                yield return Go(.4f, u => { for (int i = 0; i < n; i++) { vs[i].At(Vector3.Lerp(mark[i], c + new Vector3(0, .95f, (i - (n - 1) * .5f) * .8f), u), Front); Fx.Puff(vs[i].transform.position + up, new Color(1f, .8f, .15f), 1, .6f, 2f); } });
                var l = P("ekmek", c, 2.1f); var r = P("ekmek", c, 2.1f);
                for (int hit = 0; hit < 4 && Ok; hit++)
                {
                    float gap = hit == 0 ? 6f : 2.6f;
                    yield return Go(hit == 0 ? .3f : .16f, u => { float x = Mathf.Lerp(gap, .62f, u * u); Set(l, c + new Vector3(-x, 1.25f, 0), Quaternion.Euler(0, 90, 0)); Set(r, c + new Vector3(x, 1.25f, 0), Quaternion.Euler(0, 90, 0)); });
                    if (!Ok) yield break;
                    foreach (var v in vs) v.transform.localScale = new Vector3(1f, 1f, 1f);
                    TickAll(.16f, Vector3.right, Sfx.Kind.Splat); Boom(c, 1.2f); Say(new[] { "ŞLAP!", "ŞLOP!", "ÇITIR!", "KIZARDI!" }[hit], c + up * 1.6f, .7f);
                    Fx.Puff(c + up, new Color(1f, .8f, .15f), 12, .8f, 5f); Fx.Puff(c + up, new Color(.75f, .5f, .22f), 8, .4f, 6f);
                    if (hit < 3) yield return Go(.14f, u => { float x = Mathf.Lerp(.62f, 2.6f, u); Set(l, c + new Vector3(-x, 1.25f, 0), Quaternion.Euler(0, 90, 0)); Set(r, c + new Vector3(x, 1.25f, 0), Quaternion.Euler(0, 90, 0)); });
                }
                AllFlat(true); Sfx.Play(Sfx.Kind.Ding, c, 1f, 1.5f); Say("DİNNG!", c + up * 2.4f);
                yield return Go(.55f, u => { for (int i = 0; i < n; i++) vs[i].At(c + new Vector3((i - (n - 1) * .5f) * 1.1f * u, .95f + Mathf.Sin(u * Mathf.PI) * 4.2f, 0), Quaternion.Euler(u * 540f, 0, 90f)); });
                break;
            }
            case 6: // UFO
            {
                me.Act(Gestures.Point); Say("ARKADAŞLAR GELDİ!", M); Sfx.Play(Sfx.Kind.Slide, c, 1f, .6f);
                var ufo = P("ufo", c + up * 11f, 1.5f); ufo.Spin = 160f;
                yield return Go(.5f, u => Set(ufo, c + new Vector3(Mathf.Sin(u * 8f) * (1f - u) * 2f, Mathf.Lerp(11f, 5.6f, E(u)), 0)));
                var beam = P("isin", c, 1f); beam.Spin = 300f; AllAct(Gestures.Panic);
                yield return Go(1.3f, u =>
                {
                    Set(ufo, c + up * (5.6f + Mathf.Sin(u * 20f) * .12f));
                    for (int i = 0; i < n; i++) { float a = u * 8f + i * 6.28f / n; vs[i].At(Vector3.Lerp(mark[i], c + new Vector3(Mathf.Cos(a) * .9f, 4.1f, Mathf.Sin(a) * .9f), E(u)), Quaternion.Euler(u * 300f, u * 600f, 0)); }
                    Fx.Puff(c + new Vector3(Random.Range(-1.4f, 1.4f), Random.value * 4.5f, 0), new Color(.5f, 1f, .6f), 1, .35f, 2f);
                    if (u > next) { next = u + .17f; TickAll(.1f, up, Sfx.Kind.Block, 1.8f); }
                });
                if (beam != null) beam.Closing = true;
                Say("BEĞENMEDİK!", c + up * 4f); Sfx.Play(Sfx.Kind.Boing, c);
                yield return Go(.25f, u => Set(ufo, c + up * (5.6f + u * .5f)));
                Vector3[] f0 = new Vector3[n]; for (int i = 0; i < n; i++) f0[i] = vs[i].transform.position;
                yield return Go(.16f, u => { for (int i = 0; i < n; i++) vs[i].At(Vector3.Lerp(f0[i], mark[i] + Vector3.down * .4f, u), Quaternion.Euler(180f, 0, 0)); Set(ufo, c + up * (6.1f + u * 5f)); });
                for (int i = 0; i < n; i++) Boom(mark[i], 2.4f);
                break;
            }
            case 7: // Viking gemisi
            {
                Say("GEMİYİ İNDİRİN!", M); Sfx.Play(Sfx.Kind.Heavy, c, 1f, .5f);
                float x0 = c.x + s * 7.5f, x1 = Mathf.Clamp(c.x - s * 5.5f, -6.3f, 6.3f);
                Quaternion rot = Quaternion.LookRotation(Vector3.right * -s);
                var ship = P("gemi", new Vector3(x0, 0, c.z), 1.35f, rot);
                me.Act(8); AllAct(Gestures.Panic);
                float px = c.x + s * 1.6f; bool caught = false;
                yield return Go(1.0f, u =>
                {
                    float x = Mathf.Lerp(x0, x1 + s * 2.6f, u * u * .4f + u * .6f);
                    Vector3 b = new Vector3(x, Mathf.Abs(Mathf.Sin(u * 12f)) * .25f, c.z);
                    Set(ship, b, rot * Quaternion.Euler(Mathf.Sin(u * 14f) * 7f, 0, Mathf.Sin(u * 10f) * 5f));
                    me.At(b + up * 2.35f, rot);
                    float bow = x - s * 2.6f;
                    for (int i = 0; i < n; i++)
                    {
                        float vx = s > 0 ? Mathf.Min(mark[i].x, bow) : Mathf.Max(mark[i].x, bow);
                        bool hit = Mathf.Abs(vx - mark[i].x) > .01f;
                        if (hit && !caught) { caught = true; Boom(mark[i], 2f); TickAll(.25f, Vector3.right * -s, Sfx.Kind.Heavy); Say("GÜÜÜM!", mark[i] + up); AllAct(Gestures.Tumble); }
                        vs[i].At(new Vector3(vx, .95f + (hit ? Mathf.Abs(Mathf.Sin(u * 18f + i)) * .8f : 0f), Mathf.Lerp(mark[i].z, c.z + (i - (n - 1) * .5f) * .7f, u)), Quaternion.Euler(0, 0, hit ? u * 500f : 0f));
                    }
                    for (int w = -1; w <= 1; w += 2) Fx.Puff(b + new Vector3(0, .3f, w * 1.2f), new Color(.55f, .8f, 1f, .85f), 2, 1.1f, 3f);
                    if (caught && u > next) { next = u + .14f; TickAll(.06f, up, Sfx.Kind.Kick); }
                });
                if (!Ok) yield break;
                Say("KARAYA OTURDUK!", new Vector3(x1, 2f, c.z)); for (int i = 0; i < n; i++) Boom(vs[i].transform.position, 2.4f);
                AllFlat(true); c = new Vector3(x1 - s, 0, c.z);
                yield return Go(.35f, u => me.At(Vector3.Lerp(new Vector3(x1 + s * 2.6f, 2.35f, c.z), new Vector3(x1 + s * 3.5f, .95f, c.z), u), rot));
                break;
            }
            case 8: // Gölge baskını: bin kesik
            {
                Fx.Puff(M, new Color(.15f, .13f, .2f, .95f), 14, 1.4f, 2f); Sfx.Play(Sfx.Kind.Pop, M);
                me.At(new Vector3(0, 60, 0), Front);
                yield return Go(.3f, u => { });
                for (int i = 0; i < 14 && Ok; i++)
                {
                    var v = vs[i % n]; Vector3 p = v.transform.position;
                    float ang = Random.Range(0f, 180f);
                    var cut = P("kesik", p + up * .2f + Vector3.back * .6f, 1f, Quaternion.Euler(0, 0, ang));
                    Vector3 dir = Quaternion.Euler(0, 0, ang) * Vector3.right;
                    Ghost.Spawn(p - dir * 1.6f, dir * 14f, m.ArenaRoot);
                    Tick(v, .07f * Mathf.Min(n, 2), dir); Sfx.Play(Sfx.Kind.Kick, p, 1f, 1.3f + i * .04f); Sfx.Play(Sfx.Kind.Whoosh, p, 4f, 1.6f); m.Shake(.2f);
                    v.At(mark[i % n] + up * Mathf.Min(1.6f, i * .12f) + Random.insideUnitSphere * .15f, Quaternion.Euler(0, Random.Range(0, 360), Random.Range(-30, 30)));
                    yield return Go(.085f, u => { });
                    if (cut != null) cut.Closing = true;
                }
                if (!Ok) yield break;
                Vector3 land = c + new Vector3(-s * 2.6f, .95f, -1.2f);
                me.At(land, Front); me.Act(9); Fx.Puff(land, new Color(.15f, .13f, .2f, .9f), 8, 1.1f, 1.5f);
                foreach (var v in vs) v.Act(Gestures.Shock);
                yield return Go(.5f, u => { });
                Say("...ÖLDÜN BİLE.", land + up * .6f, 1f); Sfx.Play(Sfx.Kind.Ding, land, 1f, .7f);
                yield return Go(.25f, u => { });
                for (int i = 0; i < n; i++) P("kesik", vs[i].transform.position + Vector3.back * .7f, 2f, Quaternion.Euler(0, 0, 35f + i * 60f));
                yield return Go(.12f, u => { });
                break;
            }
            case 9: // İnsan topu
            {
                var gun = P("namlu", M + Vector3.down * .95f, 1.6f, ToC);
                me.At(M + new Vector3(s * 1.7f, 0, -.8f), ToC); me.Act(Gestures.Point); Say("İÇİNE GİR!", M + up);
                Vector3 muz = M + new Vector3(-s * 1.1f, .35f, 0);
                yield return Go(.4f, u => { main.At(Vector3.Lerp(mark[0], muz, u) + up * Mathf.Sin(u * Mathf.PI) * 2f, Quaternion.Euler(u * 700f, 0, 0)); main.transform.localScale = Vector3.one * Mathf.Lerp(1f, .45f, u); });
                for (int i = 1; i < n; i++) vs[i].Act(Gestures.Panic);
                Sfx.Play(Sfx.Kind.Squeak, muz);
                yield return Go(.45f, u => { main.At(muz + Random.insideUnitSphere * .05f, Quaternion.LookRotation(Vector3.right * -s)); Fx.Puff(M + new Vector3(s * 1f, .8f, 0), new Color(1f, .8f, .2f), 1, .3f, 4f); });
                if (!Ok) yield break;
                Say("ATEEEŞ!", M + up); Fire(muz, 18, 1.8f); Fx.Puff(muz, Color.white, 14, 1.8f, 5f); Boom(muz, 3f); main.transform.localScale = Vector3.one; main.Act(Gestures.Tumble);
                Vector3 wall = new Vector3(-s * 7f, 1.3f, c.z); bool strike = false;
                yield return Go(.4f, u =>
                {
                    Vector3 p = Vector3.Lerp(muz, wall, u); main.At(p, Quaternion.Euler(u * 1400f, 0, 0)); Fire(p, 2, .9f);
                    for (int i = 1; i < n; i++)
                    {
                        bool pass = s > 0 ? p.x < mark[i].x + .5f : p.x > mark[i].x - .5f;
                        if (!pass && !strike) continue;
                        if (!strike) { strike = true; Say("STRIKE!", mark[i] + up, 1.2f); TickAll(.3f, up, Sfx.Kind.Heavy); for (int q = 1; q < n; q++) vs[q].Act(Gestures.Tumble); }
                        vs[i].At(Vector3.MoveTowards(vs[i].transform.position, mark[i] + new Vector3(-s * 1.5f, 3f, (i - 2) * .8f), Time.deltaTime * 14f), Quaternion.Euler(u * 900f, i * 90f, 0));
                    }
                });
                if (!Ok) yield break;
                main.SetFlat(true); main.Act(0); Say("ŞLAAAP!", wall, 1f); Boom(wall, 2.6f); Sfx.Play(Sfx.Kind.Splat, wall); Tick(main, .45f, up);
                yield return Go(.5f, u => { main.At(wall + up * (1f - u), Quaternion.LookRotation(Vector3.right * s) * Quaternion.Euler(90, 0, 0)); for (int i = 1; i < n; i++) vs[i].At(Vector3.Lerp(vs[i].transform.position, mark[i], u), Quaternion.Euler(u * 500f, 0, 0)); });
                c = mark[0] * .3f; c.y = 0;
                break;
            }
            case 10: // Zorla dans + disko topu
            {
                P("karo", c + up * .04f, 1f); var ball = P("disko", c + up * 8f, 2f); ball.Spin = 220f;
                foreach (var v in vs) { v.Act(0); v.SetDance(true); }
                me.SetDance(true); me.At(M + Vector3.right * s * .6f, Front); Say("HERKES PİSTE!", M + up);
                int beat = 0;
                yield return Go(1.9f, u =>
                {
                    Set(ball, c + up * Mathf.Lerp(8f, 4.6f, E(Mathf.Clamp01(u * 2f))));
                    for (int i = 0; i < n; i++) vs[i].At(mark[i] + new Vector3(Mathf.Sin(u * 14f) * .35f, 0, 0), Front);
                    Fx.Puff(c + new Vector3(Random.Range(-3f, 3f), Random.value * 3f, Random.Range(-2f, 2f)), Color.HSVToRGB(Random.value, .75f, 1f), 1, .5f, 2f);
                    if (u > next)
                    {
                        next = u + .125f; beat++;
                        Fx.Ring(c + up * .3f, 3f + beat % 3 * 2f, Color.HSVToRGB(beat * .13f % 1f, .8f, 1f));
                        TickAll(.06f, up, beat % 2 == 0 ? Sfx.Kind.Punch : Sfx.Kind.Pop, 1f + beat % 4 * .15f);
                        if (beat % 3 == 0) Say(new[] { "HOP!", "HOPPA!", "ŞIKIDIM!" }[beat / 3 % 3], mark[beat % n] + up * .5f, .6f);
                    }
                });
                foreach (var v in vs) { v.SetDance(false); v.Act(Gestures.Panic); }
                me.SetDance(false); me.Act(Gestures.Point);
                Sfx.Play(Sfx.Kind.Slide, c);
                yield return Go(.24f, u => Set(ball, c + up * Mathf.Lerp(4.6f, .9f, u * u)));
                if (!Ok) yield break;
                AllFlat(true); Boom(c, 3.6f); for (int i = 0; i < 24; i++) Fx.Puff(c + up, Color.HSVToRGB(Random.value, .8f, 1f), 1, .4f, 8f);
                yield return Go(.3f, u => { });
                break;
            }
            case 11: // Dev iğne, rakip balon olur
            {
                var ig = P("igne", c + new Vector3(s * 4f, 6f, 0), 2.2f);
                Say("AZICIK ACIYACAK!", M + up); me.Act(Gestures.Point); AllAct(Gestures.Panic);
                Vector3 hitP = mark[0] + up * .1f, d = new Vector3(-s, -1.1f, 0).normalized; Quaternion ir = Quaternion.LookRotation(d);
                yield return Go(.5f, u => Set(ig, hitP - d * Mathf.Lerp(8f, 5.2f, u), ir));
                yield return Go(.1f, u => Set(ig, hitP - d * Mathf.Lerp(5.2f, 2.4f, u), ir));
                if (!Ok) yield break;
                Tick(main, .3f, d); Boom(hitP, 1.8f); Say("AAAAH!", hitP + up, 1f); Sfx.Play(Sfx.Kind.Squeak, c, 1f, 1.4f); main.Act(Gestures.Shock);
                yield return Go(.6f, u => { main.transform.localScale = Vector3.one * Mathf.Lerp(1f, 2.2f, u); main.At(mark[0] + up * u * 1.2f + Random.insideUnitSphere * .04f, Front); Set(ig, hitP - d * 2.4f + up * u * 1f, ir); Fx.Puff(main.transform.position, new Color(.4f, 1f, .5f), 1, .5f, 2.5f); });
                if (ig != null) ig.Closing = true;
                Sfx.Play(Sfx.Kind.Slide, c, 1f, 1.6f); main.Act(Gestures.Tumble);
                var hitT = new float[n];
                yield return Go(1.2f, u =>
                {
                    Vector3 p = c + new Vector3(Mathf.Sin(u * 15f) * 3.2f, 1.6f + Mathf.Abs(Mathf.Sin(u * 11f)) * 2.2f, Mathf.Cos(u * 12f) * 1.4f);
                    main.At(Vector3.Lerp(main.transform.position, p, .35f), Quaternion.Euler(u * 1300f, u * 700f, 0)); main.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1.2f, u);
                    Fx.Puff(main.transform.position, new Color(.7f, 1f, .7f, .8f), 2, .7f, 1.5f);
                    for (int i = 1; i < n; i++) if (Time.time > hitT[i] && (vs[i].transform.position - main.transform.position).magnitude < 1.9f) { hitT[i] = Time.time + .25f; Tick(vs[i], .2f, up); Sfx.Play(Sfx.Kind.Boing, c); Say("BOİNG!", vs[i].transform.position, .6f); }
                    if (u > next) { next = u + .18f; Tick(main, .08f, up); Sfx.Play(Sfx.Kind.Boing, c, 1f, 1f + u); }
                });
                Say("PAAAT!", main.transform.position + up, 1.2f); Fx.Puff(main.transform.position, new Color(.4f, 1f, .5f), 20, 1f, 7f); main.transform.localScale = Vector3.one;
                me.SuperHeal(me.MaxHp * .2f); m.Popup("GEÇMİŞ OLSUN!", me.transform.position, new Color(.5f, 1f, .6f), 1.2f);
                break;
            }
            case 12: // Göbek bombası
            {
                Sfx.Play(Sfx.Kind.Boing, M, 1f, .6f); Boom(M, 1.6f);
                yield return Go(.35f, u => me.At(Vector3.Lerp(M, c + up * 15f, u * u), Front));
                Sfx.Play(Sfx.Kind.Slide, c, 1f, .6f);
                for (int hit = 0; hit < 2 && Ok; hit++)
                {
                    var sh = P("golge", c + up * .05f, 1f); AllAct(hit == 0 ? Gestures.Panic : 0);
                    float dly = hit == 0 ? .75f : .4f;
                    yield return Go(dly, u => { if (sh != null) sh.Size = Mathf.Lerp(.3f, 1.1f, u); });
                    me.transform.localScale = Vector3.one * 2.5f; me.StageLook(SigPose.Dalis, Vector3.zero);
                    if (hit == 0) Say("GÖBEEEK!", c + up * 3f, 1f);
                    yield return Go(.16f, u => me.At(c + up * Mathf.Lerp(hit == 0 ? 14f : 7f, 1.9f, u), Front));
                    if (!Ok) yield break;
                    AllFlat(true); TickAll(.33f, Vector3.down, Sfx.Kind.Heavy, .6f); Boom(c, 4.5f); Fx.Ring(c + up * .3f, 14f, me.SideColor); m.Shake(1f);
                    for (int i = 0; i < 10; i++) { float a = i * .628f; Fx.Dust(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.6f, 3, 1.8f); }
                    yield return Go(.22f, u => { });
                    if (sh != null) sh.Closing = true;
                    if (hit == 0) { Say("BİR DAHA!", c + up * 3f, .8f); yield return Go(.3f, u => me.At(c + up * Mathf.Lerp(1.9f, 7f, E(u)), Front)); }
                }
                yield return Go(.25f, u => { me.transform.localScale = Vector3.one * Mathf.Lerp(2.5f, 1f, u); me.At(Vector3.Lerp(c + up * 1.9f, M, u), Front); });
                me.StageLook(SigPose.Yok, Vector3.zero);
                break;
            }
            case 13: // Terlik yağmuru: dev terlikler
            {
                me.Act(14); Say("GELİN BURAYA!", M + up); AllAct(Gestures.Panic);
                yield return Go(.35f, u => { });
                string[] w = { "ŞAP!", "ŞAAP!", "ŞAAAP!", "ŞAAAAP!", "ŞRAAAAK!" };
                for (int i = 0; i < 6 && Ok; i++)
                {
                    bool last = i == 5; float sz = last ? 5.2f : 2.6f + i * .2f, sd = i % 2 == 0 ? 1f : -1f;
                    Vector3 tp = last ? c : mark[i % n]; tp.y = last ? .7f : .9f;
                    var t = P("terlik", tp, sz);
                    float h = last ? 8f : 5f;
                    yield return Go(last ? .5f : .13f, u => { float q = u * u; Set(t, tp + new Vector3(sd * (1f - q) * 3f, h * (1f - q), 0), Quaternion.Euler(0, 90f, 0) * Quaternion.Euler(sd * 70f * (1f - q), 0, 0)); });
                    if (!Ok) yield break;
                    if (last) TickAll(.3f, Vector3.down, Sfx.Kind.Heavy); else { Tick(vs[i % n], .2f, Vector3.down); Sfx.Play(Sfx.Kind.Kick, tp, 1f, .8f + i * .05f); Sfx.Play(Sfx.Kind.Splat, tp); }
                    (vs[i % n]).SetFlat(true); if (last) AllFlat(true);
                    Boom(tp, last ? 4f : 1.6f); Say(w[Mathf.Min(i, 4)], tp + up * .7f, .8f);
                    yield return Go(last ? .3f : .07f, u => { });
                    if (t != null) t.Closing = true;
                    if (!last) vs[i % n].SetFlat(false);
                }
                break;
            }
            case 14: // Dev döner
            {
                var sp = P("donersis", c, 1.25f); sp.Spin = 420f; Say("ŞİŞE GEÇİN!", M + up); AllAct(Gestures.Panic);
                Sfx.Play(Sfx.Kind.Slide, c); float ph = 0f; me.At(c + new Vector3(s * 2.5f, .95f, -.3f), ToC); me.Act(15);
                yield return Go(2.0f, u =>
                {
                    ph += Time.deltaTime * 7.3f;
                    for (int i = 0; i < n; i++) { float a = -ph + i * 6.283f / n; float y = Mathf.Lerp(mark[i].y, 1.2f + (i % 2) * 1.3f, Mathf.Clamp01(u * 5f)); vs[i].At(Vector3.Lerp(mark[i], c + new Vector3(Mathf.Cos(a) * 1.15f, y, Mathf.Sin(a) * 1.15f), Mathf.Clamp01(u * 5f)), Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))) * Quaternion.Euler(0, 0, 90f)); }
                    if (Random.value < .5f) Fire(c + new Vector3(Random.Range(-1f, 1f), .2f, Random.Range(-1f, 1f)), 2, .8f);
                    if (u > next)
                    {
                        next = u + .11f;
                        var k2 = P("kesik", c + new Vector3(s * .9f, Random.Range(.8f, 2.8f), -1f), .8f, Quaternion.Euler(0, 0, 90f + Random.Range(-25f, 25f))); k2.Life(.12f);
                        TickAll(.085f, up, Sfx.Kind.Kick, 1.2f); Fx.Puff(c + new Vector3(s * 1f, 1.8f, -.4f), new Color(.62f, .33f, .15f), 6, .45f, 5f);
                        Say(new[] { "ŞAK!", "ŞIK!", "İNCE OLSUN!", "ŞAK!" }[Random.Range(0, 4)], c + new Vector3(s, 2f, 0), .45f);
                    }
                });
                Say("SERVİS!", c + up * 2.4f, 1f); Boom(c, 2f);
                yield return Go(.3f, u => { for (int i = 0; i < n; i++) vs[i].At(Vector3.Lerp(vs[i].transform.position, mark[i] + up * 1.5f, u), Quaternion.Euler(u * 720f, 0, 0)); });
                break;
            }
            case 15: // Kral mührü
            {
                me.StageProp("taht", new Vector3(0, -.95f, -.15f), 1.2f); me.Act(16); Say("VERGİ ZAMANI!", M + up * 1.2f);
                var st = P("muhur", c + up * 9f, 1.5f); AllAct(Gestures.Panic);
                string[] w = { "ÖDE!", "FAİZİYLE!", "CEZALI!" };
                for (int i = 0; i < 3 && Ok; i++)
                {
                    float h0 = i == 0 ? 9f : 4.2f;
                    yield return Go(i == 0 ? .45f : .13f, u => Set(st, c + up * Mathf.Lerp(h0, .15f, u * u)));
                    if (!Ok) yield break;
                    AllFlat(true); TickAll(.24f, Vector3.down, Sfx.Kind.Heavy, .9f); Boom(c, 2.8f + i * .5f); Sfx.Play(Sfx.Kind.Ding, c, 1f, .8f + i * .2f); Say(w[i], c + up * 2.6f, .9f);
                    for (int q = 0; q < 5; q++) { Fx.Puff(c + up * .6f, new Color(1f, .82f, .15f), 5, .35f, 8f); Fx.Puff(Vector3.Lerp(c, M, q / 5f) + up * (1f + Mathf.Sin(q * .6f)), new Color(1f, .85f, .2f), 2, .4f, 1f); }
                    yield return Go(.12f, u => { });
                    yield return Go(.16f, u => Set(st, c + up * Mathf.Lerp(.15f, 4.2f, E(u))));
                    AllFlat(false);
                }
                foreach (var v in vs) { me.SuperHeal(v.DrainSuper(50f) * .3f); }
                me.SuperHeal(me.MaxHp * .12f);
                yield return Go(.35f, u => Set(st, c + up * (4.2f + u * 2f)));
                yield return Go(.12f, u => Set(st, c + up * Mathf.Lerp(6.2f, .15f, u)));
                AllFlat(true); Boom(c, 4.5f); Say("ÖDENDİ", c + up * 2.6f, 1.2f);
                break;
            }
            case 16: // Gitar solosu: dev hoparlörler, ses dalgaları, sahneye dev gitar
            {
                var spL = P("hoparlor", c + new Vector3(-4f, 9f, -1.2f), 1.3f, Quaternion.Euler(0, 160, 0)); var spR = P("hoparlor", c + new Vector3(4f, 9f, -1.2f), 1.3f, Quaternion.Euler(0, 200, 0));
                yield return Go(.3f, u => { Set(spL, c + new Vector3(-4f, Mathf.Lerp(9f, 0f, u * u), -1.2f)); Set(spR, c + new Vector3(4f, Mathf.Lerp(9f, 0f, u * u), -1.2f)); });
                if (!Ok) yield break;
                Boom(c + new Vector3(-4f, 0, -1.2f), 1.4f); Boom(c + new Vector3(4f, 0, -1.2f), 1.4f);
                var gt = P("gitar", M + new Vector3(-s * .3f, .1f, .5f), 1.1f, Quaternion.Euler(0, 180, -60));
                me.Act(17); Say("SESİ AÇIN!", M + up * 1.3f); AllAct(Gestures.Panic);
                int beat = 0;
                yield return Go(1.7f, u =>
                {
                    Set(gt, M + new Vector3(-s * .3f, .1f + Mathf.Sin(u * 40f) * .05f, .5f), Quaternion.Euler(0, 180, -60 + Mathf.Sin(u * 30f) * 8f));
                    for (int i = 0; i < n; i++) vs[i].At(mark[i] + up * Mathf.Abs(Mathf.Sin(u * 22f + i)) * (.3f + u * .9f), Quaternion.Euler(Mathf.Sin(u * 30f + i) * 15f, 180, 0));
                    if (u > next)
                    {
                        next = u + .14f; beat++;
                        Color col = Color.HSVToRGB(beat * .11f % 1f, .8f, 1f);
                        Fx.Ring(c + new Vector3(-4f, 1f, -1.2f), 3f + beat % 3, col); Fx.Ring(c + new Vector3(4f, 1f, -1.2f), 3f + beat % 3, col); Fx.Ring(c + up, 4f + beat % 4, col);
                        TickAll(.06f, up, Sfx.Kind.Ding, .6f + beat % 5 * .18f);
                        if (beat % 3 == 0) Say(new[] { "DIRIİİNG!", "VIIIUUV!", "ROCK!" }[beat / 3 % 3], mark[beat % n] + up * .6f, .6f);
                    }
                });
                if (gt != null) gt.Closing = true;
                me.Act(Gestures.Point); Say("FİNAL!", M + up * 1.4f);
                var big = P("gitar", c + up * 12f, 3.4f, Quaternion.Euler(-90, 0, 0));
                yield return Go(.4f, u => Set(big, c + up * Mathf.Lerp(12f, 1.2f, u * u), Quaternion.Euler(-90, 0, u * 40f)));
                if (!Ok) yield break;
                AllFlat(true); TickAll(.25f, Vector3.down, Sfx.Kind.Heavy, .7f); Boom(c, 4.5f); Fx.Ring(c + up * .3f, 12f, new Color(1f, .3f, .9f)); m.Shake(1f);
                for (int i = 0; i < 20; i++) Fx.Puff(c + up, Color.HSVToRGB(Random.value, .8f, 1f), 1, .4f, 8f);
                yield return Go(.3f, u => { });
                break;
            }
            case 17: // Röveşata: dev top sektirir, kaleye gol
            {
                var goal = P("kale", c + new Vector3(-s * 3.2f, 0, -.6f), 1.5f, Quaternion.Euler(0, s > 0 ? 90 : -90, 0));
                var ball = P("futbol", M + new Vector3(-s * .7f, -.6f, 0), 1.2f);
                Say("TOP BENDE!", M + up * 1.2f); AllAct(Gestures.Panic); Sfx.Play(Sfx.Kind.Boing, M);
                for (int i = 0; i < 5 && Ok; i++)
                {
                    Vector3 from = M + new Vector3(-s * .7f, -.5f, 0), to = mark[i % n] + up * .2f;
                    me.Act(18);
                    yield return Go(.16f, u => Set(ball, Vector3.Lerp(from, to, u) + up * Mathf.Sin(u * Mathf.PI) * 1.4f, Quaternion.Euler(u * 900f, 0, 0)));
                    if (!Ok) yield break;
                    Tick(vs[i % n], .13f, up); Sfx.Play(Sfx.Kind.Kick, to, 1f, 1f + i * .08f); Sfx.Play(Sfx.Kind.Boing, to, .6f); Fx.Ring(to, 2.5f, Color.white);
                    Say(new[] { "PAS!", "ÇALIM!", "TOPUK!", "KAFA!", "ŞIK!" }[i], to + up * .7f, .5f);
                    yield return Go(.14f, u => Set(ball, Vector3.Lerp(to, from, u) + up * Mathf.Sin(u * Mathf.PI) * 2f, Quaternion.Euler(-u * 900f, 0, 0)));
                }
                if (!Ok) yield break;
                Say("RÖVEŞATAAA!", M + up * 1.5f, 1f);
                Vector3 hi = M + up * 2.4f, top = c + up * 5f;
                yield return Go(.35f, u => { me.At(Vector3.Lerp(M, hi, E(u)), Quaternion.Euler(-u * 300f, s > 0 ? -90 : 90, 0)); Set(ball, Vector3.Lerp(M, top, u)); });
                if (!Ok) yield break;
                Sfx.Play(Sfx.Kind.Heavy, top, 1f, 1.3f); Fx.Ring(top, 4f, Color.white); m.Shake(.5f);
                yield return Go(.2f, u => Set(ball, Vector3.Lerp(top, c + up * .4f, u * u)));
                if (!Ok) yield break;
                Boom(c, 3.5f); TickAll(.22f, up, Sfx.Kind.Heavy, .8f); AllAct(Gestures.Tumble);
                Vector3 net = c + new Vector3(-s * 3.2f, 1f, -.6f);
                yield return Go(.4f, u => { for (int i = 0; i < n; i++) vs[i].At(Vector3.Lerp(mark[i], net + new Vector3(0, i * .3f, (i - (n - 1) * .5f) * .6f), E(u)) + up * Mathf.Sin(u * Mathf.PI) * 2f, Quaternion.Euler(u * 720f, 0, 0)); Set(ball, Vector3.Lerp(c + up * .4f, net, u)); me.At(Vector3.Lerp(hi, M, u), ToC); });
                Say("GOOOOOL!", net + up * 2.4f, 1.4f); Sfx.Play(Sfx.Kind.Bell, net); Crowd.Excitement = 2f;
                for (int i = 0; i < 16; i++) Fx.Puff(net + up, Color.HSVToRGB(Random.value, .7f, 1f), 1, .4f, 7f);
                yield return Go(.3f, u => { });
                if (goal != null) goal.Closing = true;
                break;
            }
            case 18: // Şimşek büyüsü: kara bulut, sarımsak kokusu, şimşek yağmuru
            {
                me.Act(19); Say("ABRA... KADABRA!", M + up * 1.3f);
                var cl = P("bulut", c + up * 9f, 2.6f);
                yield return Go(.4f, u => Set(cl, c + up * Mathf.Lerp(9f, 5.2f, E(u))));
                if (!Ok) yield break;
                AllAct(Gestures.Panic); Sfx.Play(Sfx.Kind.Slide, c, 1f, .5f);
                yield return Go(.5f, u => { for (int i = 0; i < n; i++) vs[i].At(mark[i] + Random.insideUnitSphere * .05f, Quaternion.Euler(0, 180 + Mathf.Sin(u * 20f + i) * 30f, 0)); Fx.Puff(c + new Vector3(Random.Range(-3f, 3f), Random.value * 1.5f, Random.Range(-1.5f, 1.5f)), new Color(.7f, 1f, .5f, .7f), 1, .7f, 1.2f); });
                Say("SARIMSAK KOKUSU!", c + up * 2.5f, .9f);
                for (int i = 0; i < 7 && Ok; i++)
                {
                    var v = vs[i % n]; Vector3 at = mark[i % n]; at.y = 0;
                    var b = P("simsek", at, 1.25f); b.Life(.14f);
                    Tick(v, .12f, up); v.Act(Gestures.Shock); Sfx.Play(Sfx.Kind.Heavy, at, .8f, 1.4f + i * .05f); m.Flash();
                    Fx.Puff(at + up, new Color(1f, 1f, .6f), 8, .4f, 6f); Say(new[] { "ÇAT!", "ÇITIR!", "ZAP!" }[i % 3], at + up * 1.8f, .5f);
                    yield return Go(.17f, u => Set(cl, c + up * 5.2f + Random.insideUnitSphere * .2f));
                }
                if (!Ok) yield break;
                Say("BÜYÜK FİNAL!", M + up * 1.4f); me.Act(Gestures.Point);
                yield return Go(.25f, u => Set(cl, c + up * Mathf.Lerp(5.2f, 4.2f, u)));
                for (int q = 0; q < 3; q++) { var b = P("simsek", c + new Vector3((q - 1) * 1.4f, 0, 0), 2.2f); b.Life(.3f); }
                AllFlat(true); TickAll(.25f, Vector3.down, Sfx.Kind.Heavy, .9f); Boom(c, 4.2f); m.Flash(); m.Shake(1f);
                Fx.Ring(c + up * .3f, 12f, new Color(.5f, .9f, 1f));
                yield return Go(.3f, u => { });
                if (cl != null) cl.Closing = true;
                break;
            }
            case 22: // Canlı yayın: halka ışık, trend dansı, beğeni yağmuru, dev ENGELLE tuşu
            {
                var ring = P("disko", c + up * 3.5f, 1.4f); ring.Spin = 120f;
                foreach (var v in vs) { v.Act(0); v.SetDance(true); }
                me.At(M + Vector3.right * s * .4f, Front);
                for (int i = 0; i < 6 && Ok; i++)
                {
                    yield return Go(.18f, u =>
                    {
                        for (int j = 0; j < n; j++) vs[j].At(mark[j] + new Vector3(Mathf.Sin((u + i) * 6f) * .3f, 0, 0), Front);
                        Fx.Puff(c + new Vector3(Random.Range(-2.5f, 2.5f), 3f + Random.value, Random.Range(-1.5f, 1.5f)), new Color(1f, .3f, .5f, .95f), 1, .3f, -3f); // kalp yağmuru
                    });
                    if (!Ok) yield break;
                    Fx.Ring(c + up * 1.4f, 3f, Color.white); Sfx.Play(Sfx.Kind.Bell, c, .6f, 1.6f + i * .05f);
                    TickAll(.07f, up);
                }
                foreach (var v in vs) v.SetDance(false);
                if (!Ok) yield break;
                var btn = P("karo", c + up * 8f, .5f); // dev ENGELLE tuşu
                yield return Go(.2f, u => Set(btn, c + up * Mathf.Lerp(8f, .3f, u * u)));
                if (!Ok) yield break;
                TickAll(.3f, Vector3.down, Sfx.Kind.Heavy); AllFlat(true); Boom(c, 3.5f);
                Fx.Puff(c + up, new Color(1f, .2f, .25f, 1f), 12, .5f, 5f);
                yield return Go(.25f, u => { });
                AllFlat(false);
                break;
            }
            case 21: // Gaz bombası: zıplar, ortaya oturur, dev yeşil bulut herkesi sersemletir
            {
                AllAct(Gestures.Panic);
                Vector3 p0 = M, top = c + up * 4f;
                yield return Go(.3f, u => me.At(Vector3.Lerp(p0, top, E(u)), Front));
                if (!Ok) yield break;
                yield return Go(.15f, u => me.At(Vector3.Lerp(top, c + up * .95f, u * u), Front));
                if (!Ok) yield break;
                Boom(c, 2.5f); TickAll(.12f, Vector3.down, Sfx.Kind.Heavy);
                for (int i = 0; i < 4 && Ok; i++)
                {
                    float sz = 1.4f + i * .6f;
                    Fighter.Fart(c + up * .6f, sz);
                    foreach (var v in vs) { v.TintBody(new Color(.5f, .85f, .2f), 2.5f); v.Act(Gestures.Shock); }
                    m.Shake(.25f + i * .1f);
                    if (i == 3) TickAll(.3f, Vector3.up, Sfx.Kind.Heavy); else TickAll(.08f, Vector3.up);
                    yield return Go(.22f, u => me.At(c + up * (.95f + Mathf.Sin(u * Mathf.PI) * .4f), Front));
                }
                foreach (var v in vs) v.GoDizzy(1.6f);
                break;
            }
            case 20: // Sarhoş yumruk: sendeleyerek her birine yumruk, hıçkırık, sonunda üstlerine yığılır
            {
                AllAct(Gestures.Panic);
                Vector3 pos = M;
                for (int i = 0; i < Mathf.Min(6, n * 2) && Ok; i++)
                {
                    var v = vs[i % n]; Vector3 tp = mark[i % n];
                    Vector3 dir = tp - pos; dir.y = 0; if (dir.sqrMagnitude < .01f) dir = Vector3.right * -s;
                    Vector3 from = pos, to = tp - dir.normalized * .95f; to.y = .95f;
                    Quaternion look = Quaternion.LookRotation(dir.normalized);
                    yield return Go(.2f, u => me.At(Vector3.Lerp(from, to, E(u)) + new Vector3(Mathf.Sin(u * 11f) * .3f, 0, Mathf.Cos(u * 7f) * .2f), look * Quaternion.Euler(0, 0, Mathf.Sin(u * 9f) * 28f)));
                    if (!Ok) yield break;
                    pos = to;
                    me.DemoSwing(i % 2, 1.1f);
                    Tick(v, .11f, dir.normalized);
                    Sfx.Play(i % 2 == 0 ? Sfx.Kind.Punch : Sfx.Kind.Boing, tp, 1f, .8f + i * .06f);
                    Fx.Puff(tp + up, new Color(.6f, .25f, .75f, .9f), 4, .4f, 4f);
                    Fx.Puff(me.transform.position + up * 1.8f, new Color(1f, .6f, .9f, .8f), 2, .3f, 1.5f); // hık!
                    v.Act(Gestures.Shock);
                    yield return Go(.06f, u => { });
                }
                if (!Ok) yield break;
                // dev hıçkırık: havaya zıplar, hepsinin üstüne yığılır
                Vector3 p0 = me.transform.position, top = c + up * 3.2f;
                yield return Go(.25f, u => me.At(Vector3.Lerp(p0, top, E(u)), Quaternion.Euler(0, 0, u * 200f)));
                if (!Ok) yield break;
                yield return Go(.14f, u => me.At(Vector3.Lerp(top, c + up * .9f, u * u), Quaternion.Euler(90f, 0, 0)));
                if (!Ok) yield break;
                TickAll(.25f, Vector3.down, Sfx.Kind.Heavy); AllFlat(true); Boom(c, 3.6f);
                Fx.Puff(c + up, new Color(1f, .6f, .9f, .9f), 12, .5f, 5f);
                yield return Go(.25f, u => { });
                AllFlat(false);
                break;
            }
            case 19: // As servisi: file kurulur, top yağmuru, dev top smaç
            {
                var net = P("file", c + new Vector3(s * 1.6f, 9f, 0), 1f, Quaternion.Euler(0, 90, 0));
                yield return Go(.25f, u => Set(net, c + new Vector3(s * 1.6f, Mathf.Lerp(9f, 0f, u * u), 0), Quaternion.Euler(0, 90, 0)));
                if (!Ok) yield break;
                Boom(c + new Vector3(s * 1.6f, 0, 0), 1.2f);
                me.StageProp("raket", new Vector3(.6f, .9f, .35f), 1.1f); me.Act(20); Say("SERVİS BENDE!", M + up * 1.3f); AllAct(Gestures.Panic);
                var balls = new List<SigProp>();
                for (int i = 0; i < 9 && Ok; i++)
                {
                    var v = vs[i % n]; Vector3 from = M + up * .9f, to = mark[i % n] + up * .3f;
                    var b = P("tenistop", from, .55f); balls.Add(b);
                    yield return Go(.12f, u => Set(b, Vector3.Lerp(from, to, u) + up * Mathf.Sin(u * Mathf.PI) * .8f));
                    if (!Ok) yield break;
                    Tick(v, .085f, (to - from).normalized); Sfx.Play(Sfx.Kind.Kick, to, 1f, 1.5f + i * .03f); Fx.Puff(to, new Color(.85f, 1f, .3f), 4, .3f, 4f);
                    if (i % 3 == 2) Say(new[] { "POK!", "FİLEYE DEĞMEDİ!", "15-0!" }[i / 3], to + up * .8f, .5f);
                    if (b != null) b.FallTo(to, to + new Vector3(Random.Range(-1f, 1f), -.6f, Random.Range(-1f, 1f)));
                }
                if (!Ok) yield break;
                Say("MAÇ SAYISI!", M + up * 1.4f, 1f); me.Act(Gestures.Point);
                var big = P("tenistop", c + up * 12f, 3.2f);
                yield return Go(.45f, u => Set(big, c + up * Mathf.Lerp(12f, 1.4f, u * u)));
                if (!Ok) yield break;
                AllFlat(true); TickAll(.25f, Vector3.down, Sfx.Kind.Heavy, 1.1f); Boom(c, 4.4f); Fx.Ring(c + up * .3f, 12f, new Color(.85f, 1f, .3f)); m.Shake(1f);
                yield return Go(.2f, u => Set(big, c + up * (1.4f + E(u) * 5f)));
                Say("AAAAS!", c + up * 2.8f, 1.2f); Crowd.Excitement = 2f;
                foreach (var b in balls) if (b != null) b.Closing = true;
                if (net != null) net.Closing = true;
                break;
            }
        }
    }

    static void Set(SigProp p, Vector3 pos) { if (p != null) p.transform.position = pos; }
    static void Set(SigProp p, Vector3 pos, Quaternion r) { if (p != null) p.transform.SetPositionAndRotation(pos, r); }
}
