using System;
using System.Collections.Generic;
using UnityEngine;

/// Alt çubuk ikonları: kodla çizilir (dükkân, hedef tahtası, kupa). Koyu kontur, üstten ışık.
public static class NavIcons
{
    static Texture2D shop, target, trophy;
    public static Texture2D Shop => shop != null ? shop : shop = Draw(ShopShapes());
    public static Texture2D Target => target != null ? target : target = Draw(TargetShapes());
    public static Texture2D Trophy => trophy != null ? trophy : trophy = Draw(TrophyShapes());

    struct Shape { public Func<Vector2, float> D; public Func<Vector2, Color> C; }
    static Shape S(Func<Vector2, float> d, Color c) => new Shape { D = d, C = _ => c };
    static Shape S(Func<Vector2, float> d, Func<Vector2, Color> c) => new Shape { D = d, C = c };
    static float Circle(Vector2 p, float cx, float cy, float r) => Vector2.Distance(p, new Vector2(cx, cy)) - r;
    static float Box(Vector2 p, float cx, float cy, float hw, float hh, float rad)
    {
        float dx = Mathf.Abs(p.x - cx) - hw + rad, dy = Mathf.Abs(p.y - cy) - hh + rad;
        return Mathf.Min(Mathf.Max(dx, dy), 0f) + new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude - rad;
    }

    static List<Shape> ShopShapes()
    {
        Color cream = new Color(1f, .93f, .78f), red = new Color(.95f, .22f, .25f), white = new Color(1f, .98f, .95f), door = new Color(.25f, .6f, 1f), wood = new Color(.75f, .45f, .2f);
        var l = new List<Shape>
        {
            S(p => Box(p, .5f, .36f, .33f, .22f, .03f), cream),                                   // gövde
            S(p => Box(p, .5f, .27f, .1f, .13f, .02f), door),                                    // kapı
            S(p => Box(p, .26f, .4f, .07f, .07f, .02f), new Color(.55f, .85f, 1f)),              // cam
            S(p => Box(p, .74f, .4f, .07f, .07f, .02f), new Color(.55f, .85f, 1f)),
            S(p => Box(p, .5f, .13f, .38f, .03f, .02f), wood),                                   // zemin
        };
        // tente: şeritli, altı dalgalı
        Func<Vector2, Color> stripe = p => Mathf.FloorToInt((p.x - .1f) / .16f) % 2 == 0 ? red : white;
        l.Add(S(p => Box(p, .5f, .7f, .4f, .11f, .03f), stripe));
        for (int i = 0; i < 5; i++) { float cx = .18f + i * .16f; l.Add(S(p => Circle(p, cx, .59f, .08f), stripe)); }
        return l;
    }
    static List<Shape> TargetShapes()
    {
        Color red = new Color(.95f, .2f, .25f), white = new Color(1f, .98f, .95f);
        var l = new List<Shape>();
        float[] r = { .42f, .32f, .22f, .12f, .05f };
        for (int i = 0; i < r.Length; i++) { float rr = r[i]; l.Add(S(p => Circle(p, .5f, .5f, rr), i % 2 == 0 ? red : white)); }
        // ok
        l.Add(S(p => { Vector2 a = new Vector2(.5f, .5f), b = new Vector2(.86f, .86f), pa = p - a, ba = b - a; float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba)); return (pa - ba * h).magnitude - .03f; }, new Color(.35f, .22f, .12f)));
        l.Add(S(p => Box(p, .86f, .86f, .07f, .07f, .03f), new Color(1f, .8f, .2f)));
        return l;
    }
    static List<Shape> TrophyShapes()
    {
        Color gold = new Color(1f, .78f, .15f), deep = new Color(.9f, .55f, .08f), baseC = new Color(.45f, .28f, .6f);
        Func<Vector2, Color> shine = p => p.x < .42f && p.x > .36f && p.y > .5f ? new Color(1f, .95f, .6f) : gold;
        return new List<Shape>
        {
            S(p => Mathf.Abs(Circle(p, .24f, .68f, .13f)) - .04f, deep),                          // kulplar
            S(p => Mathf.Abs(Circle(p, .76f, .68f, .13f)) - .04f, deep),
            S(p => Box(p, .5f, .38f, .05f, .1f, .01f), deep),                                    // sap
            S(p => Mathf.Max(Box(p, .5f, .7f, .24f, .24f, .02f), Circle(p, .5f, .82f, .37f)), shine), // kupa gövdesi (altı yuvarlak)
            S(p => Box(p, .5f, .9f, .27f, .04f, .03f), gold),                                    // ağız
            S(p => Box(p, .5f, .24f, .17f, .05f, .02f), gold),                                   // ayak
            S(p => Box(p, .5f, .14f, .24f, .06f, .02f), baseC),                                  // kaide
        };
    }

    static Texture2D Draw(List<Shape> shapes)
    {
        const int N = 112;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[N * N];
        float aa = 1.2f / N, edge = .035f;
        Color ink = new Color(.07f, .04f, .16f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var p = new Vector2((x + .5f) / N, (y + .5f) / N);
                float min = 9f; Color fill = Color.clear; bool inside = false;
                foreach (var s in shapes)
                {
                    float d = s.D(p);
                    if (d < min) min = d;
                    if (d < 0f) { fill = s.C(p); inside = true; }
                }
                Color c;
                if (inside)
                {
                    fill *= 1f + (p.y - .5f) * .28f; fill.a = 1f;               // üstten ışık
                    float inner = 9f; foreach (var s in shapes) { float d = s.D(p); if (d < 0f) inner = Mathf.Min(inner, -d); }
                    c = fill;
                }
                else c = new Color(ink.r, ink.g, ink.b, Mathf.Clamp01((edge - min) / aa));
                px[y * N + x] = c;
            }
        t.SetPixels(px); t.Apply();
        return t;
    }

    // ---- Yumurtalar: zikzak kuşaklı, benekli, parlak; part 0 bütün, 1 üst kabuk, 2 alt kabuk ----
    static readonly Texture2D[] eggs = new Texture2D[6];
    public static Texture2D Egg(bool gold, int part) { int k = (gold ? 3 : 0) + part; return eggs[k] != null ? eggs[k] : eggs[k] = DrawEgg(gold, part); }
    static float Zig(float x) => .5f + Mathf.Abs(Mathf.Repeat(x * 7f, 1f) - .5f) * .16f - .04f;
    static Texture2D DrawEgg(bool gold, int part)
    {
        const int N = 192;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[N * N];
        Color ink = new Color(.07f, .04f, .16f);
        Color baseC = gold ? new Color(1f, .78f, .16f) : new Color(.25f, .78f, .95f), band = gold ? new Color(1f, .97f, .8f) : new Color(1f, 1f, 1f), dot = gold ? new Color(1f, .5f, .12f) : new Color(1f, .82f, .2f), low = gold ? new Color(.92f, .5f, .08f) : new Color(.2f, .45f, .95f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var p = new Vector2((x + .5f) / N, (y + .5f) / N);
                float qx = p.x - .5f, qy = p.y - .46f;
                float k = 1f + qy * .62f;                                   // üstte dar
                float d = (Mathf.Sqrt(qx * k / .33f * (qx * k / .33f) + qy / .42f * (qy / .42f)) - 1f) * .33f;
                float crack = Zig(p.x);
                bool top = p.y > crack;
                float gap = Mathf.Abs(p.y - crack);
                Color c = Color.clear;
                bool show = part == 0 || part == 1 && top || part == 2 && !top;
                if (d < 0f && show)
                {
                    c = Color.Lerp(low, baseC, Mathf.Clamp01((p.y - .1f) / .5f));
                    float bz = Mathf.Abs(p.y - (.5f + Mathf.Abs(Mathf.Repeat(p.x * 5f + .25f, 1f) - .5f) * .14f));
                    if (bz < .045f && part == 0) c = band;                  // zikzak kuşak (bütün yumurtada)
                    foreach (var o in new[] { new Vector2(.38f, .72f), new Vector2(.6f, .78f), new Vector2(.5f, .26f), new Vector2(.33f, .3f), new Vector2(.67f, .3f), new Vector2(.5f, .66f) })
                        if (Vector2.Distance(p, o) < .042f) c = dot;       // benekler
                    float hl = Vector2.Distance(new Vector2(p.x * 1.3f, p.y), new Vector2(.38f * 1.3f, .74f));
                    if (hl < .09f) c = Color.Lerp(c, Color.white, .75f * (1f - hl / .09f)); // parlama
                    c *= 1f + (p.y - .5f) * .2f; c.a = 1f;
                    if (d > -.022f) c = ink;                                // kontur
                    if (part != 0 && gap < .018f) c = ink;                  // kırık kenar
                }
                else if (d < .012f && show) c = new Color(ink.r, ink.g, ink.b, Mathf.Clamp01((.012f - d) / .008f));
                px[y * N + x] = c;
            }
        t.SetPixels(px); t.Apply();
        return t;
    }
}
