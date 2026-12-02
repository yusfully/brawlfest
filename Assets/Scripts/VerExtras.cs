using System;
using System.Collections;
using UnityEngine;

/// Versiyon ekleri: ALEVLİ ateş topu, ŞİMŞEKLİ yıldırım, DEV yer sarsıntısı, EFSANE altın patlama. Süperde karakterin etrafında halka.
public static class VerExtras
{
    public static float FireDmg = 3f, BoltDmg = 4f, QuakeDmg = 3f, GoldDmg = 5f;

    /// Tek hedefe eklerin toplam tahmini hasarı (önizleme için).
    public static float Bonus(int v) => (v >= 2 ? FireDmg : 0f) + (v >= 3 ? BoltDmg : 0f) + (v >= 4 ? QuakeDmg : 0f) + (v >= 5 ? GoldDmg : 0f);
    public static string Names(int v) => v >= 5 ? "ateş topu + yıldırım + sarsıntı + altın patlama" : v >= 4 ? "ateş topu + yıldırım + sarsıntı" : v >= 3 ? "ateş topu + yıldırım" : v >= 2 ? "ateş topu" : "";

    /// from: atanın eli; at(): hedefin anlık yeri; hit(tür, hasar): hasarı uygula (0 ateş, 1 yıldırım, 2 sarsıntı, 3 altın).
    public static IEnumerator Run(MonoBehaviour host, int v, Color c2, Color c3, Func<Vector3> from, Func<Vector3> at, Action<int, float> hit, Transform parent)
    {
        if (v < 2) yield break;
        yield return new WaitForSeconds(.08f);
        // ALEVLİ: öbür elden ateş topu
        var ball = Make.Part(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * .38f, Make.Mat(c2, .2f, 0f), "ElementTopu");
        Vector3 a = from();
        for (float t = 0; t < .28f; t += Time.deltaTime)
        {
            if (ball == null) break;
            float k = t / .28f;
            ball.position = Vector3.Lerp(a, at(), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .6f;
            ball.localScale = Vector3.one * (.38f + Mathf.Sin(Time.time * 40f) * .05f);
            Fx.Puff(ball.position, new Color(c2.r, c2.g, c2.b, .9f), 1, .3f, 1f);
            yield return null;
        }
        if (ball != null) UnityEngine.Object.Destroy(ball.gameObject);
        Vector3 p = at();
        for (int i = 0; i < 3; i++) Fx.Puff(p, new Color(c2.r, c2.g, c2.b, .95f), 4, .5f, 4f);
        Fx.Ring(p, 1.6f, c2);
        Sfx.Play(Sfx.Kind.Heavy, p, .7f, 1.3f); Sfx.Play(Sfx.Kind.Fire, p);
        hit(0, FireDmg);
        if (v < 3) yield break;
        // ŞİMŞEKLİ: gökten yıldırım
        yield return new WaitForSeconds(.12f);
        p = at();
        Bolt(p, parent, c3);
        hit(1, BoltDmg);
        if (v < 4) yield break;
        // DEV: yer sarsıntısı
        yield return new WaitForSeconds(.12f);
        p = at(); Vector3 g = new Vector3(p.x, .05f, p.z);
        Fx.Ring(g, 3.2f, new Color(.75f, .35f, 1f)); Fx.Dust(g, 10, 1.2f); Fx.Puff(g, new Color(.75f, .35f, 1f, .9f), 6, .7f, 3f);
        hit(2, QuakeDmg);
        if (v < 5) yield break;
        // EFSANE: altın patlama
        yield return new WaitForSeconds(.12f);
        p = at();
        Fx.Ring(p, 3.6f, new Color(1f, .82f, .18f)); Fx.Ring(p, 2f, Color.white);
        Fx.Puff(p, new Color(1f, .82f, .18f, 1f), 12, .6f, 6f); Fx.Puff(p, new Color(1f, .5f, .1f, .95f), 6, .5f, 4f);
        Sfx.Play(Sfx.Kind.Heavy, p, 1f, .8f);
        hit(3, GoldDmg);
    }

    /// Zikzak yıldırım (ince parçalar), kısa süre görünür.
    public static void Bolt(Vector3 p, Transform parent, Color col)
    {
        Sfx.Play(Sfx.Kind.Zap, p);
        var root = new GameObject("Yildirim").transform; root.SetParent(parent, true);
        var mat = Make.Mat(Color.Lerp(col, Color.white, .45f), .9f, 0f);
        Vector3 prev = p + Vector3.up * 7f;
        for (int i = 1; i <= 6; i++)
        {
            Vector3 next = i == 6 ? p : Vector3.Lerp(p + Vector3.up * 7f, p, i / 6f) + new Vector3(UnityEngine.Random.Range(-.45f, .45f), 0, UnityEngine.Random.Range(-.3f, .3f));
            Vector3 d = next - prev;
            var s = Make.Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(.12f, d.magnitude * .5f, .12f), mat, "Parca");
            s.position = (prev + next) * .5f; s.rotation = Quaternion.FromToRotation(Vector3.up, d);
            prev = next;
        }
        UnityEngine.Object.Destroy(root.gameObject, .22f);
        Fx.Ring(p, 1.8f, col); Fx.Puff(p, new Color(col.r, col.g, col.b, 1f), 8, .25f, 6f);
        Sfx.Play(Sfx.Kind.Bell, p, .8f, 1.6f);
    }
}

/// Süper sırasında karakterin etrafında dönen ışık halkası.
public class SuperRing : MonoBehaviour
{
    Transform follow; float life, age; Transform[] dots; int rings; Color col;
    public static void Make(Transform follow, int v, Color side, float life, Transform parent)
    {
        var r = new GameObject("SuperHalka").AddComponent<SuperRing>();
        r.transform.SetParent(parent, true);
        r.follow = follow; r.life = life; r.rings = v >= 3 ? 2 : 1;
        r.col = v > 0 ? Fighter.VerColor(v) : new Color(1f, .85f, .25f);
        int n = 12 + v * 2;
        r.dots = new Transform[n * r.rings];
        var mat = global::Make.Mat(r.col, .9f, 0f);
        for (int i = 0; i < r.dots.Length; i++) r.dots[i] = global::Make.Part(PrimitiveType.Sphere, r.transform, Vector3.zero, Vector3.one * (v >= 4 ? .2f : .15f), mat, "Isik");
        Fx.Ring(follow.position + Vector3.up * .2f, 3.2f, r.col);
    }
    void Update()
    {
        age += Time.deltaTime;
        if (follow == null || age > life) { Destroy(gameObject); return; }
        transform.position = follow.position;
        float grow = Mathf.Clamp01(age * 6f) * (1f - Mathf.Clamp01((age - life + .2f) * 5f));
        int per = dots.Length / rings;
        for (int k = 0; k < rings; k++)
            for (int i = 0; i < per; i++)
            {
                float a = (i / (float)per) * Mathf.PI * 2f + age * (k == 0 ? 7f : -5f);
                float rad = 1.15f * grow + (k == 1 ? .25f : 0f);
                Vector3 o = new Vector3(Mathf.Cos(a) * rad, .9f + (k == 1 ? Mathf.Sin(a * 2f) * .35f : Mathf.Sin(a * 3f + age * 8f) * .08f), Mathf.Sin(a) * rad);
                dots[k * per + i].localPosition = o;
            }
        if (UnityEngine.Random.value < Time.deltaTime * 30f) Fx.Puff(transform.position + Vector3.up * .9f + UnityEngine.Random.onUnitSphere * 1.1f, col, 1, .2f, .6f);
    }
}
