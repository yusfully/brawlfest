using System.Collections.Generic;
using UnityEngine;

public enum Limb { SolKol = 0, SagKol = 1, SolBacak = 2, SagBacak = 3 }

public enum Move { Yumruk, KocaYumruk, Tekme, DonenTekme, Celme, UcanTekme, DonenYumruk, Dalis, Ozel, KomboYumruk, KomboTekme, Firlat, Tuzak }

public enum GameMode { TakimDovusu, HerkesTek }

/// Bir koltuğun (oyuncu/bot) o karedeki niyeti. İleride gamepad veya ağ da bunu doldurur.
public struct SeatIntent
{
    public Vector3 Stick;        // dünya düzleminde, 0..1
    public bool Held0, Held1, Held2, Held3; // uzuv sırasına göre
    public bool Special;         // kol sahibi: gard, sadece bacak sahibi: zıplama
    public bool Dodge;           // kaçma (bacak sahibi)
    public bool Duck;            // eğilme: alttan korunma
    public bool Super;           // süper hareket
    public bool HasWant;         // kombo bitirişi
    public int WantLimb;
    public Move WantMove;
    public bool Mash;            // yerden kalkma
    public bool Jump;            // zıpla (telefon)
    public bool WantAir;         // dönen tekme: alçak sıçrayışla, hızlı (telefonda TEKME → ZIPLA kaydırma)

    public bool Held(int limb) => limb == 0 ? Held0 : limb == 1 ? Held1 : limb == 2 ? Held2 : Held3;
    public void SetHeld(int limb, bool v)
    {
        if (limb == 0) Held0 = v; else if (limb == 1) Held1 = v; else if (limb == 2) Held2 = v; else Held3 = v;
    }
}

public interface ISeatInput { SeatIntent Read(Fighter body, Seat seat); }

/// Bir boksörün bir kısmını yöneten kişi. Limbs listesindeki sıra = tuş sırası.
public class Seat
{
    public string Name;
    public int HumanSlot; // 0 = bot
    public Color Color;
    public ISeatInput Input;
    public readonly List<int> Limbs = new List<int>();
    public SeatIntent Intent;
    public bool PrevSpecial;

    public bool HasArm => Limbs.Contains(0) || Limbs.Contains(1);
    public bool HasLeg => Limbs.Contains(2) || Limbs.Contains(3);
}

public static class LimbPlan
{
    public static readonly string[] Names = { "Sol Kol", "Sağ Kol", "Sol Bacak", "Sağ Bacak" };

    /// Kişi sayısına göre uzuv paylaşımı.
    public static int[][] For(int people)
    {
        switch (people)
        {
            case 1: return new[] { new[] { 0, 1, 2, 3 } };
            case 2: return new[] { new[] { 0, 2 }, new[] { 1, 3 } };             // sol yarı / sağ yarı
            case 3: return new[] { new[] { 0 }, new[] { 1 }, new[] { 2, 3 } };   // kol / kol / bacaklar
            default: return new[] { new[] { 0 }, new[] { 1 }, new[] { 2 }, new[] { 3 } };
        }
    }
}

/// Her raunt değişen sürpriz kural.
public enum Twist { Normal, DevEldiven, AyYercekimi, BuzRing, LastikIpler, MakarnaKol, UzuvKaristi }

public static class TwistInfo
{
    public static string Title(Twist t)
    {
        switch (t)
        {
            case Twist.DevEldiven: return "DEV ELDİVENLER!";
            case Twist.AyYercekimi: return "AY YERÇEKİMİ!";
            case Twist.BuzRing: return "BUZ PİSTİ!";
            case Twist.LastikIpler: return "LASTİK KAFES!";
            case Twist.MakarnaKol: return "UZUN MAKARNA!";
            case Twist.UzuvKaristi: return "UZUVLAR KARIŞTI!";
            default: return "KLASİK RAUNT";
        }
    }
}

[System.Serializable]
public class Tuning
{
    [Header("Hareket")]
    public float moveSpeed = 5f;
    public float acceleration = 44f;
    public float jumpSpeed = 8.5f;
    public float splitTime = 0.7f;      // bacaklar ters yöne çekerse kaç sn sonra spagat
    [Header("Vuruş (kol / bacak)")]
    public float punchDamage = 8f;
    public float kickDamage = 11f;
    public float punchKnock = 2f;
    public float kickKnock = 2.8f;
    public float heavyPunchMax = 24f;
    public float heavyKickMax = 28f;
    public float heavyKnockMax = 8f;
    public float chargeTime = 1f;
    public float inputBuffer = 0.3f;
    public float comboChain = 1.1f;
    public float knockdownDamage = 17f;
    public float comboWindow = 0.6f;
    public float comboBonus = 1.4f;
    public int chainMax = 3;            // arka arkaya bu kadar vuruş yiyen sallanır (yıldızlar); bir daha yerse yere düşer
    public float reelTime = .7f;        // seri dayak yiyen bu kadar yıldızlarla sallanır, sonra yere düşer
    public float celmeDamage = 7f;
    public float missRecovery = 1f;     // ıskalayınca açıkta kalma çarpanı
    [Header("Kaçma")]
    public float dodgeSpeed = 11f;
    public float dodgeTime = 0.3f;
    public float dodgeCooldown = 0.8f;
    public float punishWindow = 1.1f;   // kaçtıktan sonra misilleme süresi
    public float punishBonus = 1.5f;
    public float knockDrag = 5.2f;      // savrulma ne kadar çabuk söner
    [Header("Savunma")]
    public float teamHp = 480f;
    public float soloHp = 300f;
    public float maxGuard = 60f;
    public float poise = 1.1f;          // kontrolü geri alınca bu kadar süre tekrar kaybetmezsin
    public float parryWindow = 0.18f;
    [Header("Nefes")]
    public float staminaRegen = 24f;
    public float staminaPunch = 3f, staminaKick = 5f, staminaTrip = 10f, staminaHeavy = 14f, staminaDodge = 18f;
    public float staminaSpecial = 25f, staminaCombo = 30f; // dönen/uçan hareket, kombo serisi: art arda yapan yorulur
    [Header("Zor mod")]
    public float hardHp = 1.1f;
    public float hardPower = 1.05f;
    [Header("Takım")]
    public float unionWindow = 1.4f;    // ortak süper için eşe tanınan süre
    public float unionMin = 60f;        // eşin en az bu kadar süperi olmalı
    public float friendlyFire = 0.5f;   // takım arkadaşına vurma hasarı
    [Header("Maç")]
    public int winsNeeded = 3;
    public float roundSeconds = 90f;
    public float koY = -3f;
}

public static class Make
{
    static Shader toon, fence, glow;
    static Texture2D wire;

    /// Çizgi film materyali; outline = siyah kontur kalınlığı (metre).
    public static Material Mat(Color c, float gloss = 0.25f, float outline = 0.028f)
    {
        if (toon == null) toon = Resources.Load<Shader>("BoksToon");
        var m = new Material(toon) { color = c };
        m.SetFloat("_Gloss", gloss);
        m.SetFloat("_Outline", outline);
        return m;
    }

    public static Material Glow(Color c, float power)
    {
        if (glow == null) glow = Resources.Load<Shader>("BoksGlow");
        var m = new Material(glow) { color = c };
        m.SetFloat("_Power", power);
        return m;
    }

    public static Material Fence(Color c, Vector2 tiling)
    {
        if (fence == null) fence = Resources.Load<Shader>("BoksFence");
        if (wire == null)
        {
            const int S = 128;
            wire = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // Baklava desenli tel
                    float u = x / (float)S, v = y / (float)S;
                    float d1 = Mathf.Abs(Mathf.Repeat(u + v, 1f) - .5f), d2 = Mathf.Abs(Mathf.Repeat(u - v, 1f) - .5f);
                    float al = Mathf.Clamp01((.075f - Mathf.Min(d1, d2)) * 40f);
                    wire.SetPixel(x, y, new Color(1, 1, 1, al));
                }
            wire.Apply(true);
        }
        return new Material(fence) { color = c, mainTexture = wire, mainTextureScale = tiling };
    }

    /// Kesik koni; taban y=0.
    public static Mesh ConeMesh(float r0, float r1, float h)
    {
        const int N = 20;
        var v = new System.Collections.Generic.List<Vector3>(); var n = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
        float slope = (r0 - r1) / Mathf.Max(.01f, h);
        for (int i = 0; i <= N; i++)
        {
            float a = i * Mathf.PI * 2f / N; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            var nn = (d + Vector3.up * slope).normalized;
            v.Add(d * r0); v.Add(d * r1 + Vector3.up * h); n.Add(nn); n.Add(nn);
        }
        for (int i = 0; i < N; i++) { int k = i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
        for (int c = 0; c < 2; c++)
        {
            int b = v.Count; float r = c == 0 ? r0 : r1; var up = c == 0 ? Vector3.down : Vector3.up;
            v.Add(Vector3.up * (c == 0 ? 0 : h)); n.Add(up);
            for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; v.Add(new Vector3(Mathf.Sin(a) * r, c == 0 ? 0 : h, Mathf.Cos(a) * r)); n.Add(up); }
            for (int i = 1; i <= N; i++) t.AddRange(c == 0 ? new[] { b, b + i + 1, b + i } : new[] { b, b + i, b + i + 1 });
        }
        var m = new Mesh { name = "Koni" };
        m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
        return m;
    }

    // ---- Low-poly sanat tarzı: küre, kapsül ve silindir köşeli (yontulmuş) ağlarla çizilir ----
    public static bool LowPoly = true;
    static Mesh lowSphere, lowCapsule, lowCylinder;
    public static Mesh Low(PrimitiveType t)
    {
        if (t == PrimitiveType.Sphere) return lowSphere != null ? lowSphere : lowSphere = Facet(Ico(), "Sphere Low");
        if (t == PrimitiveType.Capsule) return lowCapsule != null ? lowCapsule : lowCapsule = Facet(Lathe(new[] { new Vector2(0, -1f), new Vector2(.36f, -.86f), new Vector2(.5f, -.5f), new Vector2(.5f, .5f), new Vector2(.36f, .86f), new Vector2(0, 1f) }, 8), "Capsule Low");
        if (t == PrimitiveType.Cylinder) return lowCylinder != null ? lowCylinder : lowCylinder = Facet(Lathe(new[] { new Vector2(0, -1f), new Vector2(.5f, -1f), new Vector2(.5f, 1f), new Vector2(0, 1f) }, 10), "Cylinder Low");
        return null;
    }
    /// Bir kez bölünmüş ikosahedron (80 yüz), yarıçap .5
    static (System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<int> t) Ico()
    {
        float p = (1f + Mathf.Sqrt(5f)) * .5f;
        var v = new System.Collections.Generic.List<Vector3> { new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0), new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p), new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1) };
        int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized * .5f;
        var t = new System.Collections.Generic.List<int>();
        var mid = new System.Collections.Generic.Dictionary<long, int>();
        int Mid(int a, int b)
        {
            long key = a < b ? ((long)a << 20) + b : ((long)b << 20) + a;
            if (mid.TryGetValue(key, out int k)) return k;
            v.Add(((v[a] + v[b]) * .5f).normalized * .5f); mid[key] = v.Count - 1; return v.Count - 1;
        }
        for (int i = 0; i < f.Length; i += 3)
        {
            int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            t.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        return (v, t);
    }
    /// Profili (yarıçap, y) Y ekseni çevresinde döndürür.
    static (System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<int> t) Lathe(Vector2[] prof, int n)
    {
        var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
        var ring = new int[prof.Length][];
        for (int k = 0; k < prof.Length; k++)
        {
            if (prof[k].x < .001f) { ring[k] = new[] { v.Count }; v.Add(new Vector3(0, prof[k].y, 0)); continue; }
            ring[k] = new int[n];
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; ring[k][i] = v.Count; v.Add(new Vector3(Mathf.Sin(a) * prof[k].x, prof[k].y, Mathf.Cos(a) * prof[k].x)); }
        }
        for (int k = 0; k < prof.Length - 1; k++)
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int a = ring[k][ring[k].Length == 1 ? 0 : i], b = ring[k][ring[k].Length == 1 ? 0 : j], c = ring[k + 1][ring[k + 1].Length == 1 ? 0 : i], d = ring[k + 1][ring[k + 1].Length == 1 ? 0 : j];
                if (ring[k].Length == 1) t.AddRange(new[] { a, d, c });
                else if (ring[k + 1].Length == 1) t.AddRange(new[] { a, b, c });
                else t.AddRange(new[] { a, b, c, b, d, c });
            }
        return (v, t);
    }
    /// Düz gölgeli (yüz başına normal) ağ; yumuşak normal kontur için uv4'e yazılır.
    static Mesh Facet((System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<int> t) src, string name)
    {
        var smooth = new Vector3[src.v.Count];
        for (int i = 0; i < src.t.Count; i += 3)
        {
            Vector3 a = src.v[src.t[i]], b = src.v[src.t[i + 1]], c = src.v[src.t[i + 2]];
            Vector3 fn = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(fn, a + b + c) < 0f) { int tmp = src.t[i + 1]; src.t[i + 1] = src.t[i + 2]; src.t[i + 2] = tmp; fn = -fn; } // dışa baksın
            for (int k = 0; k < 3; k++) smooth[src.t[i + k]] += fn.normalized;
        }
        var v = new System.Collections.Generic.List<Vector3>(); var nn = new System.Collections.Generic.List<Vector3>(); var uv4 = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var t = new System.Collections.Generic.List<int>();
        for (int i = 0; i < src.t.Count; i += 3)
        {
            Vector3 a = src.v[src.t[i]], b = src.v[src.t[i + 1]], c = src.v[src.t[i + 2]];
            Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
            for (int k = 0; k < 3; k++) { var p = src.v[src.t[i + k]]; v.Add(p); nn.Add(fn); uv4.Add(smooth[src.t[i + k]].normalized); uv.Add(new Vector2(p.x + .5f, p.y * .5f + .5f)); t.Add(v.Count - 1); }
        }
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, uv); m.SetUVs(3, uv4); m.SetTriangles(t, 0); m.RecalculateBounds();
        return m;
    }

    /// Çarpışmasız görsel parça.
    public static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, string name)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (LowPoly) { var lm = Low(type); if (lm != null) go.GetComponent<MeshFilter>().sharedMesh = lm; }
        var col = go.GetComponent<Collider>();
        col.enabled = false;
        if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }
}


