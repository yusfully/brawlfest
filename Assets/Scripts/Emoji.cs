using System;
using UnityEngine;

/// Maçta atılan emojiler. Yazı tipine güvenmemek için kodla çizilir.
public static class Emoji
{
    public static readonly string[] Names = { "Gülme", "Kızgın", "Ağlama", "Havalı", "Şaşkın", "Kalp", "Ateş", "Dil" };
    public static int Count => Names.Length;
    static Texture2D[] tex;

    public static Texture2D Get(int i)
    {
        if (tex == null) { tex = new Texture2D[Count]; for (int k = 0; k < Count; k++) tex[k] = Draw(k); }
        return tex[Mathf.Clamp(i, 0, Count - 1)];
    }

    /// Menü simgeleri: altın para ve yıldız.
    public static Texture2D Coin => coin ?? (coin = Draw(100)); static Texture2D coin;
    public static Texture2D Star => star ?? (star = Draw(101)); static Texture2D star;
    public static Texture2D Egg => NavIcons.Egg(false, 0);
    /// Küçük düğme simgeleri: bomba, nal (binek), atılan top, özel yıldız.
    public static Texture2D Bomb => bomb ?? (bomb = Draw(110)); static Texture2D bomb;
    public static Texture2D Horseshoe => shoe ?? (shoe = Draw(111)); static Texture2D shoe;
    public static Texture2D Ball => ball ?? (ball = Draw(112)); static Texture2D ball;
    public static Texture2D Burst => burst ?? (burst = Draw(113)); static Texture2D burst;

    /// Bekleme örtüsü: saat yönünde açılır. frac = kalan oran (1 tam kapalı, 0 açık). 12 saatten başlar.
    static readonly Texture2D[] pies = new Texture2D[48];
    public static Texture2D Pie(float frac)
    {
        int k = Mathf.Clamp(Mathf.CeilToInt(frac * 47f), 0, 47);
        if (pies[k] != null) return pies[k];
        const int P = 96; var c = new Color[P * P];
        float open = 360f * (1f - k / 47f); // 0..open arası açık
        for (int y = 0; y < P; y++)
            for (int x = 0; x < P; x++)
            {
                float dx = (x + .5f) / P * 2f - 1f, dy = (y + .5f) / P * 2f - 1f, rr = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg; if (a < 0f) a += 360f; // yukarıdan saat yönünde
                float edge = Mathf.Clamp01((1f - rr) * P * .5f);
                float ang = Mathf.Clamp01((a - open) * rr * P * .5f * Mathf.Deg2Rad); // yarıçap boyunca yumuşak kenar
                c[y * P + x] = new Color(0f, 0f, 0f, edge * (k == 47 ? 1f : ang));
            }
        var t = new Texture2D(P, P, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(c); t.Apply(false);
        return pies[k] = t;
    }
    public static Texture2D GoldEgg => NavIcons.Egg(true, 0);
    /// Kırık yumurtanın üst ve alt yarısı.
    public static Texture2D EggTop(bool gold) => NavIcons.Egg(gold, 1);
    public static Texture2D EggBottom(bool gold) => NavIcons.Egg(gold, 2);

    // ---- küçük işaretli-uzaklık çizim aracı ----
    const int S = 128;
    static Color[] px; static float u, v;
    static readonly Color Yellow = new Color(1f, .82f, .2f), Dark = new Color(.3f, .17f, .05f), Ink = new Color(.22f, .12f, .05f), Mouth = new Color(.45f, .09f, .1f), Tear = new Color(.4f, .75f, 1f);

    static float Disk(float cx, float cy, float r) => Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r;
    static float Ell(float cx, float cy, float rx, float ry) { float a = (u - cx) / rx, b = (v - cy) / ry; return (Mathf.Sqrt(a * a + b * b) - 1f) * Mathf.Min(rx, ry); }
    static float Seg(float ax, float ay, float bx, float by, float t)
    {
        float px_ = u - ax, py = v - ay, dx = bx - ax, dy = by - ay;
        float h = Mathf.Clamp01((px_ * dx + py * dy) / (dx * dx + dy * dy));
        float ex = px_ - dx * h, ey = py - dy * h;
        return Mathf.Sqrt(ex * ex + ey * ey) - t;
    }
    static float Arc(float cx, float cy, float r, float a0, float a1, float t)
    {
        float ang = Mathf.Atan2(v - cy, u - cx) * Mathf.Rad2Deg; if (ang < 0) ang += 360f;
        if (ang >= a0 && ang <= a1) return Mathf.Abs(Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r) - t;
        float x0 = cx + Mathf.Cos(a0 * Mathf.Deg2Rad) * r, y0 = cy + Mathf.Sin(a0 * Mathf.Deg2Rad) * r, x1 = cx + Mathf.Cos(a1 * Mathf.Deg2Rad) * r, y1 = cy + Mathf.Sin(a1 * Mathf.Deg2Rad) * r;
        return Mathf.Min(Mathf.Sqrt((u - x0) * (u - x0) + (v - y0) * (v - y0)), Mathf.Sqrt((u - x1) * (u - x1) + (v - y1) * (v - y1))) - t;
    }
    static float Tri(float ax, float ay, float bx, float by, float cx, float cy)
    {
        // üçgen içi negatif
        float d = Mathf.Min(Seg(ax, ay, bx, by, 0), Mathf.Min(Seg(bx, by, cx, cy, 0), Seg(cx, cy, ax, ay, 0)));
        float s1 = (bx - ax) * (v - ay) - (by - ay) * (u - ax), s2 = (cx - bx) * (v - by) - (cy - by) * (u - bx), s3 = (ax - cx) * (v - cy) - (ay - cy) * (u - cx);
        bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
        return inside ? -d : d;
    }
    static float Star5(float r0, float r1)
    {
        float d = 9f;
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.PI / 2 + i * Mathf.PI * 2 / 5;
            d = Mathf.Min(d, Tri(0, 0, Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, Mathf.Cos(a + Mathf.PI / 5) * r1, Mathf.Sin(a + Mathf.PI / 5) * r1));
            d = Mathf.Min(d, Tri(0, 0, Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, Mathf.Cos(a - Mathf.PI / 5) * r1, Mathf.Sin(a - Mathf.PI / 5) * r1));
        }
        return d;
    }
    static float Heart() => Mathf.Min(Mathf.Min(Disk(-.33f, .22f, .4f), Disk(.33f, .22f, .4f)), Tri(-.7f, .1f, .7f, .1f, 0f, -.8f));
    static float Flame(float k) => Mathf.Min(Disk(0, -.35f * k - .1f * (1 - k), .52f * k), Tri(-.5f * k, -.3f * k, .5f * k, -.3f * k, .05f, .95f * k - .25f * (1 - k)));

    /// Bir katmanı tüm piksellere boya.
    static void Layer(Func<float> sdf, Color c)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                u = (x + .5f) / S * 2f - 1f; v = (y + .5f) / S * 2f - 1f;
                float cov = Mathf.Clamp01(.5f - sdf() * S * .5f) * c.a;
                if (cov <= 0f) continue;
                int i = y * S + x; var d = px[i];
                px[i] = new Color(c.r * cov + d.r * (1 - cov), c.g * cov + d.g * (1 - cov), c.b * cov + d.b * (1 - cov), cov + d.a * (1 - cov));
            }
    }
    static void Face(Color skin)
    {
        Layer(() => Disk(0, 0, .97f), Dark);
        Layer(() => Disk(0, 0, .9f), skin);
        Layer(() => Ell(-.3f, .5f, .3f, .16f), new Color(1, 1, 1, .3f));
    }

    static Texture2D Draw(int k)
    {
        px = new Color[S * S];
        switch (k)
        {
            case 0: // gülme: kapalı gözler, kocaman ağız, yaşlar
                Face(Yellow);
                Layer(() => Arc(-.33f, .12f, .17f, 20, 160, .055f), Ink);
                Layer(() => Arc(.33f, .12f, .17f, 20, 160, .055f), Ink);
                Layer(() => Mathf.Max(Disk(0, -.1f, .52f), v + .1f), Mouth);
                Layer(() => Mathf.Max(Mathf.Max(Disk(0, -.1f, .48f), v + .14f), -(v + .3f)), Color.white);
                Layer(() => Ell(-.74f, -.02f, .13f, .22f), Tear);
                Layer(() => Ell(.74f, -.02f, .13f, .22f), Tear);
                break;
            case 1: // kızgın
                Face(new Color(.95f, .32f, .2f));
                Layer(() => Disk(-.32f, .02f, .1f), Ink);
                Layer(() => Disk(.32f, .02f, .1f), Ink);
                Layer(() => Seg(-.62f, .36f, -.14f, .18f, .06f), Ink);
                Layer(() => Seg(.62f, .36f, .14f, .18f, .06f), Ink);
                Layer(() => Arc(0, -.66f, .36f, 40, 140, .06f), Ink);
                break;
            case 2: // ağlama
                Face(Yellow);
                Layer(() => Arc(-.33f, .32f, .16f, 200, 340, .055f), Ink);
                Layer(() => Arc(.33f, .32f, .16f, 200, 340, .055f), Ink);
                Layer(() => Seg(-.33f, .12f, -.38f, -.86f, .1f), Tear);
                Layer(() => Seg(.33f, .12f, .38f, -.86f, .1f), Tear);
                Layer(() => Ell(0, -.42f, .28f, .17f), Mouth);
                break;
            case 3: // havalı gözlük
                Face(Yellow);
                Layer(() => Seg(-.66f, .26f, .66f, .26f, .05f), Ink);
                Layer(() => Ell(-.33f, .12f, .28f, .2f), Ink);
                Layer(() => Ell(.33f, .12f, .28f, .2f), Ink);
                Layer(() => Seg(-.45f, .2f, -.3f, .2f, .025f), new Color(1, 1, 1, .7f));
                Layer(() => Arc(0, -.1f, .45f, 215, 325, .06f), Ink);
                break;
            case 4: // şaşkın
                Face(Yellow);
                Layer(() => Disk(-.32f, .18f, .13f), Ink);
                Layer(() => Disk(.32f, .18f, .13f), Ink);
                Layer(() => Disk(-.28f, .23f, .04f), Color.white);
                Layer(() => Disk(.36f, .23f, .04f), Color.white);
                Layer(() => Arc(-.32f, .3f, .22f, 45, 135, .045f), Ink);
                Layer(() => Arc(.32f, .3f, .22f, 45, 135, .045f), Ink);
                Layer(() => Ell(0, -.42f, .16f, .22f), Mouth);
                break;
            case 5: // kalp
                Layer(() => Heart() - .07f, new Color(.45f, .02f, .08f));
                Layer(Heart, new Color(.95f, .15f, .27f));
                Layer(() => Ell(-.36f, .36f, .14f, .09f), new Color(1, 1, 1, .6f));
                break;
            case 6: // ateş
                Layer(() => Flame(1f) - .07f, new Color(.5f, .12f, .02f));
                Layer(() => Flame(1f), new Color(1f, .42f, .05f));
                Layer(() => Flame(.6f), new Color(1f, .82f, .2f));
                break;
            case 100: // altın para
                Layer(() => Disk(0, 0, .95f), new Color(.55f, .32f, .02f));
                Layer(() => Disk(0, 0, .86f), new Color(1f, .75f, .15f));
                Layer(() => Disk(0, 0, .62f) , new Color(.9f, .6f, .08f));
                Layer(() => Disk(0, 0, .55f), new Color(1f, .82f, .25f));
                Layer(() => Seg(-.18f, -.3f, .18f, .3f, .08f), new Color(.85f, .55f, .05f));
                Layer(() => Ell(-.38f, .45f, .22f, .12f), new Color(1, 1, 1, .5f));
                break;
            case 101: // yıldız
            {
                Func<float> star5 = () =>
                {
                    float d = 9f;
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Mathf.PI / 2 + i * Mathf.PI * 2 / 5, b = a + Mathf.PI * 4 / 5;
                        d = Mathf.Min(d, Tri(0, 0, Mathf.Cos(a) * .95f, Mathf.Sin(a) * .95f, Mathf.Cos(a + Mathf.PI * 2 / 5) * .38f * 0 + Mathf.Cos(a + Mathf.PI / 5) * .4f, Mathf.Sin(a + Mathf.PI / 5) * .4f));
                        d = Mathf.Min(d, Tri(0, 0, Mathf.Cos(a) * .95f, Mathf.Sin(a) * .95f, Mathf.Cos(a - Mathf.PI / 5) * .4f, Mathf.Sin(a - Mathf.PI / 5) * .4f));
                    }
                    return d;
                };
                Layer(() => star5() - .06f, new Color(.55f, .32f, .02f));
                Layer(star5, new Color(1f, .8f, .2f));
                break;
            }
            case 102: case 103: case 104: case 105: case 106: case 107:
            {
                bool gold = k % 2 == 1;
                Color shell = gold ? new Color(1f, .78f, .2f) : new Color(.98f, .95f, .88f), spot = gold ? new Color(1f, .95f, .6f) : new Color(1f, .5f, .2f), rim = gold ? new Color(.55f, .32f, .02f) : new Color(.45f, .35f, .25f);
                // yarım için zikzak kırık çizgisi
                Func<float> cut = () => { float zz = .05f + Mathf.Abs(((u + 1f) * 5f) % 2f - 1f) * .16f - .08f; return k >= 106 ? v - zz : k >= 104 ? zz - v : -1f; };
                Func<float> shellD = () => Mathf.Max(Ell(0, -.08f, .66f, .88f) + Mathf.Max(0, v) * .12f, k >= 104 ? cut() : -9f);
                Layer(() => shellD() - .05f, rim);
                Layer(shellD, shell);
                Layer(() => Mathf.Max(Disk(-.25f, .3f, .14f), shellD()), spot);
                Layer(() => Mathf.Max(Disk(.3f, -.1f, .18f), shellD()), spot);
                Layer(() => Mathf.Max(Disk(-.15f, -.5f, .12f), shellD()), spot);
                Layer(() => Mathf.Max(Ell(-.25f, .45f, .14f, .22f), shellD()), new Color(1, 1, 1, .45f));
                break;
            }
            case 110: // bomba: kara top, kapak, fitil, kıvılcım
            {
                Color body = new Color(.16f, .16f, .22f), rim = new Color(.03f, .03f, .06f);
                Layer(() => Disk(-.1f, -.18f, .66f), rim);
                Layer(() => Disk(-.1f, -.18f, .58f), body);
                Layer(() => Ell(-.32f, .05f, .16f, .1f), new Color(1, 1, 1, .45f));
                Layer(() => Seg(.2f, .3f, .36f, .48f, .15f), rim);
                Layer(() => Seg(.2f, .3f, .36f, .48f, .1f), new Color(.45f, .45f, .52f));
                Layer(() => Arc(.62f, .5f, .2f, 90, 200, .045f), new Color(.75f, .55f, .3f));
                Layer(() => Disk(.66f, .76f, .17f), new Color(1f, .45f, .05f));
                Layer(() => Disk(.66f, .76f, .09f), new Color(1f, .92f, .4f));
                Layer(() => Seg(.66f, .5f, .66f, 1f, .025f), new Color(1f, .85f, .3f));
                Layer(() => Seg(.4f, .76f, .92f, .76f, .025f), new Color(1f, .85f, .3f));
                break;
            }
            case 111: // nal: ata binme (binekli özel tutuş)
            {
                Func<float> shoe = () => Mathf.Min(Arc(0, -.02f, .56f, 0, 220, .17f), Arc(0, -.02f, .56f, 320, 360, .17f));
                Layer(() => shoe() - .06f, new Color(.25f, .2f, .15f));
                Layer(shoe, new Color(.8f, .8f, .86f));
                Layer(() => Arc(0, -.02f, .62f, 40, 140, .04f), new Color(1, 1, 1, .6f));
                foreach (float ang in new[] { 15f, 60f, 120f, 165f, 205f, 335f })
                {
                    float hx = Mathf.Cos(ang * Mathf.Deg2Rad) * .56f, hy = Mathf.Sin(ang * Mathf.Deg2Rad) * .56f - .02f;
                    Layer(() => Disk(hx, hy, .055f), new Color(.2f, .17f, .14f));
                }
                break;
            }
            case 112: // atılan top: hız çizgili
                Layer(() => Seg(-.95f, .3f, -.4f, .3f, .06f), new Color(1, 1, 1, .85f));
                Layer(() => Seg(-.98f, 0f, -.42f, 0f, .06f), new Color(1, 1, 1, .85f));
                Layer(() => Seg(-.95f, -.3f, -.4f, -.3f, .06f), new Color(1, 1, 1, .85f));
                Layer(() => Disk(.22f, 0f, .6f), new Color(.2f, .12f, .08f));
                Layer(() => Disk(.22f, 0f, .52f), new Color(.95f, .95f, .95f));
                Layer(() => Ell(.02f, .2f, .16f, .1f), new Color(1, 1, 1, .8f));
                break;
            case 113: // özel: pembe parlayan yıldız
                Layer(() => Star5(.98f, .42f) - .06f, new Color(.45f, .05f, .35f));
                Layer(() => Star5(.98f, .42f), new Color(1f, .45f, .9f));
                Layer(() => Star5(.5f, .22f), new Color(1f, .85f, 1f));
                break;
            default: // dil çıkaran, göz kırpan
                Face(Yellow);
                Layer(() => Seg(-.48f, .18f, -.18f, .18f, .05f), Ink);
                Layer(() => Disk(.33f, .2f, .12f), Ink);
                Layer(() => Arc(0, -.05f, .5f, 210, 330, .06f), Ink);
                Layer(() => Ell(.14f, -.6f, .19f, .24f), new Color(1f, .42f, .52f));
                Layer(() => Seg(.14f, -.45f, .14f, -.7f, .015f), new Color(.75f, .2f, .3f));
                break;
        }
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(px); t.Apply(true);
        return t;
    }
}
