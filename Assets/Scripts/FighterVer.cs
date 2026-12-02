using UnityEngine;

/// Özel hareket versiyonlarının görüntüsü: her versiyon farklı görünür (beyaz şok, ateş, şimşek, dev yumruk, altın).
public partial class Fighter
{
    public static Color VerColor(int v) => v switch
    {
        1 => new Color(.95f, .97f, 1f),
        2 => new Color(1f, .45f, .08f),
        3 => new Color(.35f, .85f, 1f),
        4 => new Color(.75f, .35f, 1f),
        5 => new Color(1f, .82f, .18f),
        _ => new Color(1f, 1f, 1f, .6f),
    };

    /// Vuruş anında versiyona göre efekt (oyunda ve önizlemede aynı).
    public static void VerHitFx(int v, Vector3 p, float big = 1f)
    {
        if (v <= 0) return;
        Color c = VerColor(v);
        switch (v)
        {
            case 1: Fx.Ring(p, 1.2f * big, c); Fx.Puff(p, c, 4, .3f, 4f); break;
            case 2: for (int i = 0; i < 3; i++) Fx.Puff(p + Random.insideUnitSphere * .2f, new Color(1f, .25f + Random.value * .5f, .05f, .95f), 3, .45f * big, 3.5f); break;
            case 3: Fx.Ring(p, 1.5f * big, c); Fx.Puff(p, new Color(1f, 1f, .4f, 1f), 7, .18f, 6f); Fx.Puff(p, c, 4, .3f, 5f); break;
            case 4: Fx.Ring(p, 2.2f * big, c); Fx.Puff(p, c, 7, .6f * big, 4f); break;
            default:
                Fx.Ring(p, 2.6f * big, c); Fx.Ring(p, 1.4f * big, Color.white);
                Fx.Puff(p, c, 9, .5f * big, 5f); Fx.Puff(p, new Color(1f, .5f, .1f, .95f), 4, .4f, 3.5f); break;
        }
    }

    /// Hareket sürerken ellerden versiyon rengi saçılır.
    public void VerAura(int v, float dt)
    {
        if (v <= 0 || Random.value > dt * (8f + v * 4f)) return;
        Color c = VerColor(v);
        for (int i = 0; i < 2; i++)
        {
            var e = visual.End(i); if (e == null) continue;
            Fx.Puff(e.position + Random.insideUnitSphere * .12f, v == 2 ? new Color(1f, .3f + Random.value * .5f, .05f, .9f) : c, 1, v >= 4 ? .32f : .22f, 1.5f);
        }
        if (v >= 5 && Random.value < .4f) Fx.Puff(transform.position + Vector3.up * (.3f + Random.value * 1.4f) + Random.insideUnitSphere * .5f, c, 1, .25f, .8f);
    }

    /// DEV ve EFSANE versiyonda yumruklar büyür; s=1 eski boyut.
    public void VerGrow(float s) => visual.HandScale = s;
    public static float VerSize(int v) => v >= 5 ? 1.55f : v >= 4 ? 1.7f : 1f;

    float extraAt = -9f;
    /// Versiyon ekleri (ateş topu, yıldırım, sarsıntı, altın patlama) hedefe; aynı hareket içinde bir kez.
    public void VerExtra(int v, Fighter t)
    {
        if (v < 2 || t == null || Time.time < extraAt) return;
        extraAt = Time.time + .9f;
        float kp = Power * Kit.Power;
        int e2 = Upgrades.Elem(KitIdx, 0), e3 = Upgrades.Elem(KitIdx, 1);
        StartCoroutine(VerExtras.Run(this, v, KitStyles.EffectColor(e2), KitStyles.EffectColor(e3),
            () => visual.End(0).position,
            () => t != null ? t.transform.position + Vector3.up : transform.position + transform.forward * 2f + Vector3.up,
            (kind, d) =>
            {
                if (t == null || KnockedOut) return;
                Vector3 dir = t.transform.position - transform.position; dir.y = 0;
                dir = dir.sqrMagnitude > .01f ? dir.normalized : transform.forward;
                if (kind == 0 && !t.KnockedOut && !SameTeam(t)) { t.SuperHit(this, d * kp, dir * 3f + Vector3.up * 2f, 0f); ElemStatus(t, e2); }
                else if (kind == 1)
                {
                    if (!t.KnockedOut && !SameTeam(t)) { t.SuperHit(this, d * kp, Vector3.up * 2f, 0f); t.stunTimer = Mathf.Max(t.stunTimer, .3f); ElemStatus(t, e3); }
                    foreach (var o in match.Fighters.ToArray()) // yıldırım yandakine sıçrar
                        if (o != null && o != t && o != this && !o.KnockedOut && !SameTeam(o) && (o.transform.position - t.transform.position).magnitude < 3f)
                        { VerExtras.Bolt(o.transform.position + Vector3.up, match.ArenaRoot, KitStyles.EffectColor(e3)); o.SuperHit(this, d * .5f * kp, Vector3.up * 2f, 0f); break; }
                }
                else if (kind >= 2)
                {
                    float r = kind == 2 ? 2.2f : 3f;
                    foreach (var o in match.Fighters.ToArray())
                    {
                        if (o == null || o == this || o.KnockedOut || SameTeam(o)) continue;
                        Vector3 e = o.transform.position - t.transform.position; e.y = 0;
                        if (e.magnitude < r) o.SuperHit(this, d * kp, (e.sqrMagnitude > .01f ? e.normalized : dir) * (kind == 2 ? 4f : 7f) + Vector3.up * (kind == 2 ? 6f : 5f), 0f);
                    }
                    match.Shake(kind == 2 ? .3f : .5f);
                }
            }, match.ArenaRoot));
    }

    public void TintBody(Color c, float secs) => visual.Tint(c, secs);
    /// Kutlamada nakavt yüzü kalksın: X gözler yerine normal gözler (sahnede, oynanışı etkilemez).
    public void CheerUp() { if (KnockedOut) { KnockedOut = false; Hp = Mathf.Max(Hp, 1f); HpLag = Mathf.Max(HpLag, Hp); } visual.SetBruise(0f); }
    int kitIdx = -1;
    public int KitIdx => kitIdx >= 0 ? kitIdx : kitIdx = Mathf.Max(0, System.Array.IndexOf(CharacterKit.All, Kit));
    /// Kukla (portre) sabit bir yerde dursun.
    public void PuppetAt(Vector3 p, Quaternion r) { netPos = p; netRot = r; netVel = Vector3.zero; transform.SetPositionAndRotation(p, r); }

    /// Elementin rakibe bıraktığı iz: buz yavaşlatır, zehir zehirler, şimşek çarpar…
    void ElemStatus(Fighter t, int e)
    {
        if (t == null || t.KnockedOut) return;
        t.TintBody(KitStyles.EffectColor(e), 1.2f);
        switch (e)
        {
            case Shop.Buz: t.slowTimer = Mathf.Max(t.slowTimer, 2.2f); break;
            case Shop.Elektrik: t.stunTimer = Mathf.Max(t.stunTimer, .7f); break;
            case Shop.Kasirga: t.Push(Vector3.up * 7f); break;
            case Shop.Zehir: t.poisonTimer = Mathf.Max(t.poisonTimer, 3f); break;
            case Shop.Yapiskan: t.slowTimer = Mathf.Max(t.slowTimer, 3f); break;
            case Shop.Firlatan: t.Push((t.transform.position - transform.position).normalized * 6f + Vector3.up * 5f); break;
            case Shop.Vampir: Heal(3f); break;
            case Shop.Sersem: t.GoDizzy(1f); break;
            case Shop.Patlama: Fx.Ring(t.transform.position + Vector3.up, 2.4f, KitStyles.EffectColor(e)); break;
        }
    }

    // önizleme yardımcıları
    public void DemoSwing(int limb, float power) => visual.Swing(limb, power);
    public void DemoAttack(int limb, Move mv, float len)
    {
        if (Limbs[limb].Timer > 0f) EndAttack(limb);
        StartAttack(limb, mv == Move.KocaYumruk || mv == Move.DonenTekme ? 1f : 0f, false, mv);
        var l = Limbs[limb];
        l.Length = l.Timer = len;
        visual.Swing(limb, mv == Move.Yumruk || mv == Move.Tekme ? .5f : .9f);
    }
}
