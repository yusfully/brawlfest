using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class Fighter
{
    /// Ortak süperde ezilme: kısa süre pide.
    public void FlatFor(float s) { if (!KnockedOut && !Staged) { flatT = Mathf.Max(flatT, s); Knockdown(s); } }
}

/// Ortak süper: iki karakter kendi olaylarıyla aynı anda ringe dalar.
/// Biri savurur, öteki onun savurduğunu yakalar; rakipler kilitlenmez, önlerine kim çıkarsa yer.
public class UnionShow
{
    class Beat
    {
        public Fighter F; public int K; public Vector3 From, T, Dir; public float Dur, At; public bool Hit, Big; public Fighter V;
        public readonly List<SigProp> P = new List<SigProp>(); public readonly HashSet<Fighter> Done = new HashSet<Fighter>();
    }

    const float Cap = 115f;
    readonly MatchManager m; readonly Fighter a, b;
    readonly Dictionary<Fighter, float> dealt = new Dictionary<Fighter, float>();
    readonly Dictionary<Fighter, Fighter> lastVictim = new Dictionary<Fighter, Fighter>();
    bool over;
    static readonly Vector3 Up = Vector3.up;
    static readonly Quaternion Front = Quaternion.Euler(0, 180, 0);
    /// Yol boyunca çarpanlar (binek, hortum, şiş); ötekiler bir noktaya iner.
    static bool Path(int k) => k == 0 || k == 4 || k == 7 || k == 14;
    static bool Crush(int k) => k == 2 || k == 5 || k == 10 || k == 12 || k == 13 || k == 15 || k == 16;
    static readonly float[] HitAt = { 0, .45f, .7f, .62f, 0, .58f, .55f, 0, .5f, .6f, .62f, .55f, .68f, .55f, 0, .58f, .6f, .55f, .6f, .6f };
    static readonly string[] Shout = { "TEPERİM!", "YANDIN!", "SMAAAÇ!", "GÜÜÜM!", "SAVRUL!", "TOST!", "ÇEKİLDİN!", "GEMİ GEÇİYOR!", "ŞAK ŞAK!", "GÜLLE!", "DİSKO!", "İĞNE!", "GÖBEEEK!", "ŞAAAP!", "ŞİŞE!", "ÖDE!", "ROCK!", "GOOOL!", "ÇAAAT!", "AAAS!" };

    public UnionShow(MatchManager match, Fighter x, Fighter y) { m = match; a = x; b = y; }
    bool Ok => !over && m.Fighting && !a.KnockedOut && !b.KnockedOut;
    int Kit(Fighter f) => System.Array.IndexOf(CharacterKit.All, f.Kit);
    static float E(float u) => 1f - (1f - u) * (1f - u);
    Vector3 In(Vector3 p, float y) { p.y = 0; p = Vector3.ClampMagnitude(p, m.ArenaHalf - 1.2f); p.y = y; return p; }
    List<Fighter> Foes() { var l = new List<Fighter>(); foreach (var f in m.Fighters) if (!f.KnockedOut && !f.SameTeam(a) && !f.Staged) l.Add(f); return l; }

    public void Abort()
    {
        if (over) return;
        over = true;
        foreach (var x in live) End(x);
        live.Clear();
        if (a != null) a.Ungrip(.6f);
        if (b != null) b.Ungrip(.6f);
        m.SuperCamEnd();
    }

    public IEnumerator Run()
    {
        a.Grip(); b.Grip(); m.RoundSuper = true;
        foreach (var v in Foes()) v.BeginSuperGuard();
        int mask = 0; for (int i = 0; i < m.Fighters.Count; i++) mask |= 1 << i;
        Crowd.Excitement = 2f;
        // İki yakın plan üst üste
        string names = a.DisplayName + "  +  " + b.DisplayName, supers = a.Kit.SuperName + " + " + b.Kit.SuperName;
        for (int q = 0; q < 2 && Ok; q++)
        {
            var f = q == 0 ? a : b;
            string t1 = q == 0 ? "ORTAK SÜPER" : supers;
            m.SuperCam(f, mask, f.transform.position, .7f, true);
            m.Cut(t1, names, f.SideColor); NetGame.Cut(t1, names, f.SideColor);
            Sfx.Jingle(Kit(f), f.transform.position); Sfx.Play(Sfx.Kind.Bell, f.transform.position, 1f, .6f + q * .2f);
            f.Act(Gestures.Charge);
            Vector3 home = f.transform.position; home.y = .95f; Quaternion r0 = f.transform.rotation; float nx = 0f;
            for (float t = 0; t < .7f && Ok; t += Time.deltaTime)
            {
                foreach (var v in Foes()) v.FreezeFor(.1f);
                f.At(home, Quaternion.Slerp(r0, Front, t * 9f));
                if (t > nx) { nx = t + .08f; Fx.Puff(home + Random.insideUnitSphere * .9f, f.SideColor, 1, .5f, 3f); Fx.Puff(home + Random.insideUnitSphere, Color.white, 1, .25f, 4f); }
                if (t > .3f && t - Time.deltaTime <= .3f) { Fx.Ring(home, 7f, f.SideColor); m.Shake(.5f); Sfx.Play(Sfx.Kind.Heavy, home); }
                yield return null;
            }
        }
        m.SuperCamEnd();
        // Ringde estirirler: a vurur, b onun vurduğuna dalar
        float T = 0f, aNext = 0f, bNext = .5f;
        while (Ok && T < 4.3f)
        {
            float dt = Time.deltaTime; T += dt;
            aNext -= dt; bNext -= dt;
            if (aNext <= 0f && T < 3.7f) { Start(a, b, .95f, false); aNext = 1f; }
            if (bNext <= 0f && T < 3.7f) { Start(b, a, .95f, false); bNext = 1f; }
            Tick(dt);
            if (Foes().Count == 0) break;
            yield return null;
        }
        while (Ok && live.Count > 0) { Tick(Time.deltaTime); yield return null; }
        // Final: ikisi aynı anda aynı yere
        var left = Foes();
        if (Ok && left.Count > 0)
        {
            Fighter c = left[0]; float best = -1f;
            foreach (var f in left) { float n = 0; foreach (var o in left) if ((o.transform.position - f.transform.position).magnitude < 3.5f) n++; if (n > best) { best = n; c = f; } }
            // Hepsini aynı yere çek: kaçan yok, herkes yer
            Vector3 hub = In(c.transform.position, 0); hub = Vector3.ClampMagnitude(hub, 3.2f);
            var from = new Vector3[left.Count];
            for (int i = 0; i < left.Count; i++) from[i] = left[i].transform.position;
            m.SuperCam(a, mask, hub, 0f, true);
            Sfx.Play(Sfx.Kind.Whoosh, hub, 4f, .6f);
            for (float t = 0; t < .5f && Ok; t += Time.deltaTime)
            {
                float u = E(t / .5f);
                for (int i = 0; i < left.Count; i++)
                {
                    if (left[i].KnockedOut) continue;
                    float an = i * 6.283f / left.Count; Vector3 to = hub + new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * (left.Count > 1 ? .9f : 0f); to.y = .95f;
                    left[i].FreezeFor(1.6f);
                    left[i].Warp(Vector3.Lerp(from[i], to, u) + Up * Mathf.Sin(u * Mathf.PI) * .8f, hub);
                    Fx.Puff(left[i].transform.position, Color.white, 1, .4f, 1.5f);
                }
                yield return null;
            }
            m.Cut(supers, names, a.SideColor); NetGame.Cut(supers, names, a.SideColor);
            Start(a, b, 1.1f, true, c); Start(b, a, 1.1f, true, c);
            foreach (var x in live) { x.T = hub; x.V = null; }
            while (Ok && live.Count > 0)
            {
                foreach (var v in left) if (!v.KnockedOut && Dealt(v) < 1f) v.FreezeFor(.2f);
                Tick(Time.deltaTime); yield return null;
            }
            if (!over)
            {
                float sum = 0f; foreach (var d in dealt.Values) sum += d;
                m.Flash(); m.SlowNow(.3f, .4f, a, b); m.Shake(1f);
                m.SuperTotal(Mathf.RoundToInt(sum), dealt.Count);
                m.SuperCamEnd(.85f);
            }
        }
        if (over) yield break;
        over = true;
        foreach (var x in live) End(x);
        live.Clear();
        a.Ungrip(.7f); b.Ungrip(.7f);
    }

    readonly List<Beat> live = new List<Beat>();
    void Tick(float dt)
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var x = live[i];
            x.At += dt;
            float u = Mathf.Clamp01(x.At / x.Dur);
            Step(x, u);
            if (u >= 1f) { End(x); live.RemoveAt(i); }
        }
    }

    void Start(Fighter f, Fighter mate, float dur, bool big, Fighter forced = null)
    {
        var foes = Foes();
        if (foes.Count == 0) return;
        // Önce eşinin az önce vurduğu, yoksa önündeki en yakın
        Fighter v = forced;
        if (v == null && lastVictim.TryGetValue(mate, out var lv) && foes.Contains(lv) && Dealt(lv) < 20f) v = lv;
        if (v == null)
        {
            float bs = float.MaxValue;
            foreach (var o in foes)
            {
                Vector3 d = o.transform.position - f.transform.position; d.y = 0;
                float s = d.magnitude + Dealt(o) * .22f - Vector3.Dot(d.normalized, f.transform.forward) * 1.5f;
                if (Dealt(o) > 0f) s += 6f; // önce hiç yemeyenler
                if (s < bs) { bs = s; v = o; }
            }
        }
        int k = Kit(f);
        var x = new Beat { F = f, K = k, V = v, Dur = dur, Big = big, From = In(f.transform.position, .95f), T = In(v.transform.position, 0) };
        x.Dir = x.T - x.From; x.Dir.y = 0;
        if (big) x.Dir = Vector3.right * (f == a ? -1f : 1f); // finalde karşılıklı iki yandan
        x.Dir = x.Dir.sqrMagnitude > .04f ? x.Dir.normalized : f.transform.forward;
        float z = big ? 1.5f : 1f;
        SigProp P(string kind, float size) { var p = SigProp.Make(kind, null, Vector3.zero, m.ArenaRoot, size * z); p.transform.position = x.T + Up * 9f; x.P.Add(p); return p; }
        f.Act(k + 1);
        switch (k)
        {
            case 0: f.StageProp("boga", new Vector3(0, -.9f, 0), 1.9f); f.Act(0); break;
            case 1: for (int i = 0; i < 4; i++) P("alev", .6f + i * .3f); f.Act(Gestures.Blast); break;
            case 2: P("top", 2.2f); f.Act(0); break;
            case 3: P("bomba", 2.4f); f.Act(Gestures.Point); break;
            case 4: P("hortum", .75f).Spin = 760f; f.Act(Gestures.Point); break;
            case 5: P("ekmek", 1.9f); P("ekmek", 1.9f); f.Act(Gestures.Point); break;
            case 6: P("ufo", 1.1f).Spin = 200f; P("isin", .85f).Spin = 300f; f.Act(Gestures.Point); break;
            case 7: P("gemi", 1.05f); break;
            case 9: P("namlu", 1.2f); P("bomba", 1.5f); f.Act(Gestures.Point); break;
            case 10: P("disko", 1.6f).Spin = 260f; f.SetDance(true); break;
            case 11: P("igne", 1.9f); f.Act(Gestures.Point); break;
            case 12: f.StageLook(SigPose.Dalis, Vector3.zero); break;
            case 13: P("terlik", 3.6f); break;
            case 14: P("donersis", .9f).Spin = 520f; f.Act(Gestures.Point); break;
            case 15: P("muhur", 1.3f); f.StageProp("taht", new Vector3(0, -.95f, -.15f), 1.1f); break;
            case 16: P("gitar", 2.4f); f.Act(17); break;
            case 17: P("futbol", 2.2f); f.Act(18); break;
            case 18: P("bulut", 1.4f); P("simsek", 1.3f); f.Act(19); break;
            case 19: P("tenistop", 2.4f); f.StageProp("raket", new Vector3(.6f, .9f, .35f), 1.2f); f.Act(20); break;
        }
        Sfx.Play(Sfx.Kind.Whoosh, x.From, 3f, .8f);
        live.Add(x);
    }

    void End(Beat x)
    {
        foreach (var p in x.P) if (p != null) p.Closing = true;
        if (x.F == null) return;
        x.F.StageDrop(); x.F.SetDance(false); x.F.StageLook(SigPose.Yok, Vector3.zero); x.F.transform.localScale = Vector3.one; x.F.Act(0);
        x.F.At(In(x.F.transform.position, .95f), Quaternion.Euler(0, x.F.transform.eulerAngles.y, 0));
    }

    void Set(Beat x, int i, Vector3 p) { if (i < x.P.Count && x.P[i] != null) x.P[i].transform.position = p; }
    void Set(Beat x, int i, Vector3 p, Quaternion r) { if (i < x.P.Count && x.P[i] != null) x.P[i].transform.SetPositionAndRotation(p, r); }

    void Step(Beat x, float u)
    {
        var f = x.F; int k = x.K;
        // Hedef kaçarsa geç kalana kadar izler; son anda sıyrılan kurtulur
        if (u < HitAt[k] * .6f && x.V != null && !x.V.KnockedOut && !Path(k)) x.T = Vector3.MoveTowards(x.T, In(x.V.transform.position, 0), Time.deltaTime * 9f);
        Vector3 t = x.T, d = x.Dir, side = new Vector3(-d.z, 0, d.x);
        Quaternion look = Quaternion.LookRotation(d);
        Vector3 stand = In(t - d * 3f, .95f), pos = Vector3.Lerp(x.From, stand, E(Mathf.Clamp01(u / .3f)));
        Vector3 run0 = x.Big ? In(t - d * 6f, 0) : new Vector3(x.From.x, 0, x.From.z), run1 = In(t + d * 5f, 0), run = Vector3.Lerp(run0, run1, u * u * .35f + u * .65f);
        bool crush = Crush(k);
        switch (k)
        {
            case 0:
                f.StageLook(SigPose.Binis, Vector3.zero);
                f.At(run + Up * (1.35f + Mathf.Abs(Mathf.Sin(u * 18f)) * .3f), look * Quaternion.Euler(Mathf.Sin(u * 18f) * 8f, 0, 0));
                Fx.Dust(run + Up * .1f, 2, .9f); Along(x, run, 1.8f); return;
            case 4:
                f.At(pos, look); Set(x, 0, run); Fx.Puff(run + Random.insideUnitSphere + Up, new Color(.93f, .78f, .48f, .7f), 1, 1.1f, 2f); Along(x, run, 1.9f); return;
            case 7:
                Set(x, 0, run + Up * Mathf.Abs(Mathf.Sin(u * 12f)) * .2f, look * Quaternion.Euler(Mathf.Sin(u * 14f) * 7f, 0, 0)); f.At(run + Up * 1.9f, look);
                Fx.Puff(run + side * 1.1f + Up * .3f, new Color(.55f, .8f, 1f, .85f), 1, 1f, 2.5f); Fx.Puff(run - side * 1.1f + Up * .3f, new Color(.55f, .8f, 1f, .85f), 1, 1f, 2.5f);
                Along(x, run + d * 1.2f, 1.9f); return;
            case 14:
                f.At(pos, look); Set(x, 0, run); if (Random.value < .5f) Fire(run + Up * .3f, 2, .8f); Along(x, run, 1.7f); return;
            case 1:
            {
                f.At(pos, look);
                Vector3 mouth = pos + Up * .35f + d * .6f;
                for (int i = 0; i < 4; i++)
                {
                    float q = Mathf.Repeat(u * 5f + i / 4f, 1f);
                    Vector3 p = mouth + d * q * 5.5f + side * Mathf.Sin(u * 20f) * q;
                    Set(x, i, p, Quaternion.Euler(u * 900f, i * 60f, 0)); if (Random.value < .5f) Fire(p, 2, .5f + q);
                }
                if (u > HitAt[k]) for (float q = 1f; q < 5.6f; q += 1.1f) Splash(x, mouth + d * q, 1.35f, false);
                break;
            }
            case 2:
            {
                Vector3 top = t + Up * 4.8f - d * .6f;
                if (u < .55f) { Vector3 p = Vector3.Lerp(x.From, top, E(u / .55f)); f.At(p, look * Quaternion.Euler(E(u / .55f) * 360f, 0, 0)); Set(x, 0, p + Up * 1.5f); }
                else { float q = Mathf.Clamp01((u - .55f) / .15f); f.At(Vector3.Lerp(top, t + Up * .95f - d * 1.6f, Mathf.Clamp01((u - .55f) / .4f)), look); Set(x, 0, Vector3.Lerp(top + Up * 1.5f, t + Up * .7f, q * q) + Up * (u > .7f ? Mathf.Abs(Mathf.Sin((u - .7f) * 14f)) * 1.5f : 0f)); }
                break;
            }
            case 3: f.At(pos, look); Set(x, 0, t + Up * Mathf.Lerp(10f, .6f, Mathf.Pow(Mathf.Clamp01(u / HitAt[k]), 2))); break;
            case 5:
            {
                f.At(pos, look);
                float q = Mathf.Clamp01(u / HitAt[k]), gap = Mathf.Lerp(5.5f, .6f, q * q) + (u > HitAt[k] ? (u - HitAt[k]) * 5f : 0f);
                Set(x, 0, t - side * gap + Up * 1.25f, Quaternion.LookRotation(side)); Set(x, 1, t + side * gap + Up * 1.25f, Quaternion.LookRotation(side));
                break;
            }
            case 6:
                f.At(pos, look); Set(x, 0, t + Up * (Mathf.Lerp(10f, 5f, E(Mathf.Clamp01(u * 3f))) + (u > .75f ? (u - .75f) * 16f : 0f))); Set(x, 1, u > .3f && u < .8f ? t : t + Up * 60f);
                Fx.Puff(t + Random.insideUnitSphere + Up * 1.5f, new Color(.5f, 1f, .6f), 1, .35f, 2f); break;
            case 8:
                if (u < .12f) f.At(x.From, look); else if (u < .72f) f.At(new Vector3(0, 60, 0), look); else f.At(In(t + d * 1.8f, .95f), look * Quaternion.Euler(0, 180, 0));
                if (u > .25f && u < .7f && x.P.Count < 1 + (int)((u - .25f) * 14f))
                {
                    var cut = SigProp.Make("kesik", null, Vector3.zero, m.ArenaRoot, x.Big ? 1.9f : 1.3f); cut.Life(.18f); x.P.Add(cut);
                    cut.transform.SetPositionAndRotation(t + Up * 1.1f + Random.insideUnitSphere * .5f, Quaternion.Euler(0, 0, Random.Range(0, 180)));
                    Ghost.Spawn(t + Up + d * -1.6f, d * 14f, m.ArenaRoot); Sfx.Play(Sfx.Kind.Kick, t, 1f, 1.5f);
                }
                break;
            case 9:
            {
                f.At(pos - d * .9f + side * .8f, look); Set(x, 0, In(t - d * 3f, 0) , look);
                float q = Mathf.Clamp01((u - .3f) / (HitAt[k] - .3f)); Set(x, 1, u < .3f ? stand + Up * .4f + d : u < HitAt[k] ? Vector3.Lerp(stand + d + Up * .4f, t + Up * .6f, q) + Up * Mathf.Sin(q * Mathf.PI) * 1.2f : t + Up * 60f);
                if (u >= .3f && u - Time.deltaTime / x.Dur < .3f) { Fire(stand + d * 1.3f, 10, 1.4f); Sfx.Play(Sfx.Kind.Heavy, stand, 1f, 1.2f); m.Shake(.3f); }
                break;
            }
            case 10: f.At(pos, look); Set(x, 0, t + Up * Mathf.Lerp(9f, .9f, Mathf.Pow(Mathf.Clamp01(u / HitAt[k]), 2))); Fx.Puff(t + Random.insideUnitSphere * 2f + Up, Color.HSVToRGB(Random.value, .75f, 1f), 1, .5f, 2f); break;
            case 11:
            {
                f.At(pos, look); Vector3 id = (d + Vector3.down * 1.1f).normalized; float q = Mathf.Clamp01(u / HitAt[k]);
                Set(x, 0, t + Up * .9f - id * Mathf.Lerp(8f, 2.2f, q * q * q), Quaternion.LookRotation(id)); break;
            }
            case 12:
            {
                Vector3 top = t + Up * 9f; float grow = x.Big ? 3f : 2.3f;
                if (u < .45f) { f.At(Vector3.Lerp(x.From, top, E(u / .45f)), look); f.transform.localScale = Vector3.one * Mathf.Lerp(1f, grow, u / .45f); }
                else if (u < HitAt[k]) { float q = (u - .45f) / (HitAt[k] - .45f); f.At(Vector3.Lerp(top, t + Up * 1.7f, q * q), look); }
                else { float q = (u - HitAt[k]) / (1f - HitAt[k]); f.transform.localScale = Vector3.one * Mathf.Lerp(grow, 1f, q); f.At(t + Up * Mathf.Lerp(1.7f, .95f, q), look); }
                break;
            }
            case 13:
            {
                f.At(pos, look); float q = Mathf.Clamp01(u / HitAt[k]); q *= q;
                Set(x, 0, t + Up * (.8f + 5f * (1f - q)) + side * (1f - q) * 3f, look * Quaternion.Euler(0, 0, 70f * (1f - q))); break;
            }
            case 15: f.At(pos, look); Set(x, 0, t + Up * (u < HitAt[k] ? Mathf.Lerp(8f, .15f, Mathf.Pow(u / HitAt[k], 2)) : .15f + Mathf.Max(0f, u - .8f) * 6f)); break;
            case 16: { f.At(pos, look); float q = Mathf.Clamp01(u / HitAt[k]); Set(x, 0, t + Up * Mathf.Lerp(9f, 1.2f, q * q), Quaternion.Euler(-90, 0, q * 60f)); break; }
            case 17: { f.At(pos, look); float q = Mathf.Clamp01(u / HitAt[k]); Set(x, 0, Vector3.Lerp(stand + Up * .2f, t + Up * .7f, q) + Up * Mathf.Sin(q * Mathf.PI) * 2.5f, Quaternion.Euler(q * 1080f, 0, 0)); if (u > HitAt[k]) Set(x, 0, t + Up * (.7f + (u - HitAt[k]) * 8f)); break; }
            case 19: { f.At(pos, look); float q = Mathf.Clamp01(u / HitAt[k]); Set(x, 0, u < HitAt[k] ? Vector3.Lerp(stand + Up * 1.2f + d * .5f, t + Up * .5f, q) + Up * Mathf.Sin(q * Mathf.PI) * 1.5f : t + Up * (.5f + (u - HitAt[k]) * 10f)); break; }
            case 18: { f.At(pos, look); Set(x, 0, t + Up * 4.6f); Set(x, 1, u > HitAt[k] - .06f && u < HitAt[k] + .1f ? t : t + Up * 60f); if (Random.value < .3f) Fx.Puff(t + Up * 4.3f + Random.insideUnitSphere, new Color(.3f, .3f, .38f), 1, .7f, 1f); break; }
        }
        if (k == 1 || x.Hit || u < HitAt[k]) return;
        x.Hit = true;
        Splash(x, t, (x.Big ? 3.4f : 2.3f) + (k == 12 ? .5f : 0f), crush);
        Boom(t, x.Big ? 4f : 2.2f);
        if (k == 3 || k == 9) Fire(t + Up * .5f, 14, 2f);
        if (k == 5) Fx.Puff(t + Up, new Color(1f, .8f, .15f), 12, .8f, 5f);
        if (k == 10) for (int i = 0; i < 14; i++) Fx.Puff(t + Up, Color.HSVToRGB(Random.value, .8f, 1f), 1, .4f, 7f);
        if (k == 15) Fx.Puff(t + Up * .6f, new Color(1f, .82f, .15f), 14, .35f, 8f);
        if (k == 16) Fx.Ring(t + Up * .4f, 6f, new Color(1f, .3f, .9f));
        if (k == 18) { Fx.Puff(t + Up, new Color(1f, 1f, .6f), 12, .4f, 6f); m.Flash(); }
        m.Popup(Shout[k], t + Up * 1.4f, Color.white, .9f);
    }

    /// Binek yolu: önüne çıkan havaya uçar.
    void Along(Beat x, Vector3 p, float r)
    {
        int n = x.Done.Count;
        Splash(x, p, x.Big ? r * 1.35f : r, false);
        if (x.Done.Count > n) { Boom(p, x.Big ? 3f : 1.6f); if (n == 0) m.Popup(Shout[x.K], p + Up * 1.8f, Color.white, .8f); }
    }

    float Dealt(Fighter v) => dealt.TryGetValue(v, out float d) ? d : 0f;

    void Splash(Beat x, Vector3 c, float r, bool crush)
    {
        foreach (var v in Foes())
        {
            Vector3 d = v.transform.position - c; float h = d.y; d.y = 0;
            if (!x.Big && (d.magnitude > r || h > 4.5f || v.Dodging) || x.Big && d.magnitude > Mathf.Max(r, 4.5f) && x.K != 1 && !Path(x.K) || !x.Done.Add(v)) continue;
            bool gd = x.Big ? v.PollSuperGuard(x.F.transform.position) : v.IsGuarding || v.Ducking;
            if (gd && !x.Big) { m.Popup("KORUNDU!", v.transform.position + Up * .8f, new Color(.45f, .75f, 1f), .8f); Fx.Block(v.transform.position + Up * .3f); Sfx.Play(Sfx.Kind.Block, v.transform.position); }
            float dmg = (gd ? .3f : 1f) * Mathf.Min((x.Big ? 30f : 18f) * x.F.Power, Mathf.Max(x.Big ? 10f : 3f, Cap - Dealt(v)));
            dealt[v] = Dealt(v) + dmg;
            lastVictim[x.F] = v;
            Vector3 away = d.sqrMagnitude > .05f ? d.normalized : x.Dir;
            x.F.SceneCount(v);
            if (gd) v.SuperHit(x.F, dmg, away * 2f, 0f);
            else if (crush) { v.SuperHit(x.F, dmg, away * 1f, 0f); v.FlatFor(x.Big ? 1.4f : .9f); }
            else v.SuperHit(x.F, dmg, (x.Dir * .5f + away * .5f) * (x.Big ? 9f : 4f) + Up * (x.K == 6 ? 10f : 8f), .6f);
        }
    }

    void Boom(Vector3 p, float size)
    {
        p.y = .25f;
        Fx.Ring(p, size * 2f, Color.white); Fx.Dust(p, 12, size * .5f); Fx.Impact(p + Up * .5f, Up, 1f, new Color(1f, .5f, .1f));
        Sfx.Play(Sfx.Kind.Heavy, p); m.Shake(.2f + size * .12f);
    }
    void Fire(Vector3 p, int n, float size) { Fx.Puff(p, new Color(1f, .45f, .08f, .9f), n, size, 3f); Fx.Puff(p, new Color(1f, .85f, .25f, .9f), n / 2, size * .6f, 2f); }
}
