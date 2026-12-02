using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Maç sonu kutlaması: şampiyon (ya da kazanan takımın oyuncusu) ötekilerin omuzlarında havaya atılır; konfeti ve havai fişek.
public class Celebration : MonoBehaviour
{
    MatchManager m; Coroutine run;
    public void Setup(MatchManager mm) { m = mm; }

    public void Begin(Fighter champ)
    {
        Sfx.Play(Sfx.Kind.Win, Vector3.zero); Sfx.Play(Sfx.Kind.Crowd, Vector3.zero, 1.2f);
        if (run != null) StopCoroutine(run);
        run = StartCoroutine(Run(champ));
    }

    IEnumerator Run(Fighter champ)
    {
        yield return new WaitForSeconds(.35f);
        if (m.State != MatchManager.Phase.MatchEnd || champ == null) yield break;
        // yıldız: kazanan takımdaki insan oyuncu, yoksa şampiyon
        Fighter star = champ;
        foreach (var f in m.Fighters) if (f != null && f.Team == champ.Team && f.IsHuman) star = f;
        // taşıyıcılar: önce takım arkadaşları, yetmezse yenilenler (komik)
        var carriers = new List<Fighter>();
        foreach (var f in m.Fighters) if (f != null && f != star && f.Team == star.Team && carriers.Count < 2) carriers.Add(f);
        foreach (var f in m.Fighters) if (f != null && f != star && f.Team != star.Team && carriers.Count < 2) carriers.Add(f);
        var all = new List<Fighter> { star }; all.AddRange(carriers);
        foreach (var f in all) { f.Grip(); f.CheerUp(); }
        Vector3 c = new Vector3(0, .95f, -2.2f); // ortada
        Quaternion face = Quaternion.Euler(0, 180, 0); // kameraya baksın
        float gap = .62f;
        // kalanlar etrafta seyreder
        int k = 0;
        foreach (var f in m.Fighters)
        {
            if (f == null || all.Contains(f)) continue;
            f.Grip(); f.CheerUp();
            float a = (k++ - 2f) * .7f;
            f.At(c + new Vector3(Mathf.Sin(a) * 3.2f, 0, Mathf.Cos(a) * 1.6f + 1.6f), Quaternion.LookRotation(c - (c + new Vector3(Mathf.Sin(a) * 3.2f, 0, Mathf.Cos(a) * 1.6f + 1.6f))));
            f.Act(f.Team == star.Team ? Gestures.Charge : Gestures.Shock);
        }
        Sfx.Play(Sfx.Kind.Combo, c); Sfx.Play(Sfx.Kind.Bell, c, 1f, .8f);
        float t = 0f, nextFx = 0f, nextBoom = .3f;
        float size = star.Kit.Size;
        while (m.State == MatchManager.Phase.MatchEnd && star != null)
        {
            t += Time.deltaTime;
            float toss = Mathf.Abs(Mathf.Sin(t * 3.4f)); // havaya atılır, omuzlara düşer
            for (int i = 0; i < carriers.Count; i++)
            {
                float side = carriers.Count == 1 ? 0f : (i == 0 ? -gap : gap);
                float bob = Mathf.Max(0f, Mathf.Sin(t * 3.4f + Mathf.PI * .5f)) * .12f;
                carriers[i].At(c + new Vector3(side, -bob, .15f), face * Quaternion.Euler(0, side < 0 ? 12f : -12f, 0));
                carriers[i].Act(Gestures.Charge);
            }
            float baseH = carriers.Count > 0 ? 1.2f * size : .2f;
            star.At(c + new Vector3(0, baseH + toss * .45f, .25f), face * Quaternion.Euler(0, Mathf.Sin(t * 1.7f) * 18f, Mathf.Sin(t * 3.4f) * 6f));
            star.SetDance(true); // kollar havada
            if (t > nextFx)
            {
                nextFx = t + .06f;
                Vector3 p = c + new Vector3(Random.Range(-4f, 4f), 5f + Random.value * 2f, Random.Range(-1.5f, 2.5f));
                Fx.Puff(p, Color.HSVToRGB(Random.value, .75f, 1f), 2, .16f, -1.5f); // konfeti yağmuru
            }
            if (t > nextBoom)
            {
                nextBoom = t + .55f + Random.value * .4f;
                Vector3 b = c + new Vector3(Random.Range(-3.5f, 3.5f), 4f + Random.value * 2f, Random.Range(0f, 3f));
                var col = Color.HSVToRGB(Random.value, .8f, 1f);
                Fx.Ring(b, 2.4f, col); Fx.Puff(b, col, 14, .22f, 6f); Fx.Puff(b, Color.white, 5, .15f, 4f); // havai fişek
                Sfx.Play(Sfx.Kind.Pop, b, .5f, .8f + Random.value * .6f);
            }
            if (Mathf.Repeat(t, 1.85f) < Time.deltaTime) Fx.Ring(star.transform.position + Vector3.up * .3f, 2.2f, new Color(1f, .85f, .2f));
            yield return null;
        }
        run = null;
    }
}
