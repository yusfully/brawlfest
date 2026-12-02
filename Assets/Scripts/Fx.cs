using UnityEngine;

/// Kodla üretilen çizgi roman efektleri: patlama yıldızı, ter damlası, toz, şok halkası.
public static class Fx
{
    static ParticleSystem star, drops, dust, ring;
    static Material trailMat;

    public static void Setup(Transform host)
    {
        star = Make(host, "Yildiz", Tex(0), 0f);
        drops = Make(host, "Ter", Tex(1), 1.6f);
        dust = Make(host, "Toz", Tex(2), -.03f);
        ring = Make(host, "Halka", Tex(3), 0f);
    }

    /// Menüde efektler kahraman kamerasının katmanına geçer.
    public static void SetLayer(int layer) { foreach (var p in new[] { star, drops, dust, ring }) if (p != null) p.gameObject.layer = layer; }

    public static Material TrailMaterial()
    {
        if (trailMat == null) trailMat = Mat(Tex(2));
        return trailMat;
    }

    static Material Mat(Texture2D t) => new Material(Resources.Load<Shader>("BoksParticle")) { mainTexture = t };

    static ParticleSystem Make(Transform host, string n, Texture2D t, float gravity)
    {
        var go = new GameObject("Fx" + n);
        go.transform.SetParent(host, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.playOnAwake = false; main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = n == "Yildiz" ? new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, .35f), new Keyframe(.25f, 1.1f), new Keyframe(.6f, 1f), new Keyframe(1, 0f)))
                  : n == "Ter" ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, .2f))
                  : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .25f, 1, 1f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .5f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat(t);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    static Texture2D Tex(int kind)
    {
        const int S = 128;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2f - 1f, v = (y + .5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                Color c = Color.clear;
                if (kind == 0)
                {
                    float tri = Mathf.Abs(Mathf.Asin(Mathf.Sin(a * 4.5f)) / 1.5708f);
                    float edge = .45f + .5f * tri;
                    if (r < edge) c = new Color(.08f, .04f, .05f, 1);
                    if (r < edge - .09f) c = Color.white;
                    if (r < (edge - .09f) * .55f) c = new Color(1f, 1f, .75f, 1);
                }
                else if (kind == 1) { if (r < .95f) c = r > .72f ? new Color(.25f, .4f, .55f, 1) : Color.white; }
                else if (kind == 2) c = new Color(1, 1, 1, Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) * 1.2f);
                else c = new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Abs(r - .85f) * 9f));
                t.SetPixel(x, y, c);
            }
        t.Apply(true);
        return t;
    }

    static void Emit(ParticleSystem ps, Vector3 p, Vector3 vel, float size, float life, Color c, float spin = 0f)
    {
        if (ps == null) return;
        var e = new ParticleSystem.EmitParams { position = p, velocity = vel, startSize = size, startLifetime = life, startColor = c, rotation = spin };
        ps.Emit(e, 1);
        if (!ps.isPlaying) ps.Play();
    }

    /// power 0..1
    public static void Impact(Vector3 p, Vector3 dir, float power, Color tint)
    {
        NetGame.FxImpact(p, dir, power, tint);
        Vector3 toCam = -GameCamera.View * .45f;
        Emit(star, p + toCam, Vector3.zero, Mathf.Lerp(.55f, 1.25f, power), Mathf.Lerp(.12f, .2f, power), Color.Lerp(new Color(1f, .95f, .4f), tint, .35f), Random.Range(0f, 360f));
        if (power > .35f) Emit(ring, p + toCam * .5f, Vector3.zero, Mathf.Lerp(1.4f, 3.2f, power), .28f, new Color(1, 1, 1, .8f));
        int n = Mathf.RoundToInt(Mathf.Lerp(3, 18, power));
        for (int i = 0; i < n; i++)
            Emit(drops, p, (dir * 1.4f + Random.insideUnitSphere + Vector3.up * .7f) * Mathf.Lerp(2f, 5.5f, power) * Random.Range(.4f, 1.1f), Random.Range(.06f, .16f), Random.Range(.35f, .7f), new Color(.8f, .93f, 1f));
    }

    public static void Block(Vector3 p)
    {
        NetGame.FxBlock(p);
        Emit(ring, p - GameCamera.View * .5f, Vector3.zero, 1.2f, .18f, new Color(.6f, .85f, 1f, .9f));
        for (int i = 0; i < 4; i++) Emit(drops, p, Random.onUnitSphere * 3f, .07f, .25f, new Color(1f, .95f, .6f));
    }

    public static void Puff(Vector3 p, Color c, int n, float size, float speed)
    {
        NetGame.FxPuff(p, c, n, size, speed);
        for (int i = 0; i < n; i++)
            Emit(dust, p + Random.insideUnitSphere * .3f, (Random.onUnitSphere + Vector3.up * .4f) * speed * Random.Range(.4f, 1f), size * Random.Range(.5f, 1.1f), Random.Range(.4f, .9f), c);
    }

    public static void Ring(Vector3 p, float size, Color c) { NetGame.FxRing(p, size, c); Emit(ring, p, Vector3.zero, size, .45f, c); }

    // Yalnız bu cihazda çizilir (ağa gitmez): görüntü her cihazda kendi hesaplanır
    public static void Sweat(Vector3 p, Vector3 vel) => Emit(drops, p, vel, Random.Range(.08f, .13f), Random.Range(.45f, .75f), new Color(.7f, .88f, 1f));
    public static void LocalStar(Vector3 p, Vector3 vel, float size, float life) => Emit(star, p, vel, size, life, new Color(1f, .92f, .3f), Random.Range(0f, 360f));

    public static void Dust(Vector3 p, int n, float size)
    {
        NetGame.FxDust(p, n, size);
        for (int i = 0; i < n; i++)
        {
            Vector2 d = Random.insideUnitCircle;
            Emit(dust, p + new Vector3(d.x, .05f, d.y) * .25f, new Vector3(d.x, .25f, d.y) * 1.6f, size * Random.Range(.6f, 1.2f), Random.Range(.3f, .6f), new Color(.9f, .86f, .78f, .5f));
        }
    }
}


