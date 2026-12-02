using UnityEngine;

/// Atış ve tuzak: karaktere özel (Gear.cs).
public partial class Fighter
{
    float cdTrap; int trapsUsed;
    /// Raunt başına tuzak hakkı: 2 (V2'de 3, V4'te 4). Dolmaz, raunt başında yenilenir.
    public int TrapMax => 2 + (V(Upgrades.Up.Tuzak) >= 2 ? 1 : 0) + (V(Upgrades.Up.Tuzak) >= 4 ? 1 : 0);
    public int TrapsLeft => Mathf.Max(0, TrapMax - trapsUsed);
    public bool TrapReady => TrapsLeft > 0 && cdTrap <= 0f;
    public void ResetTraps() { trapsUsed = 0; cdTrap = 0f; }
    public Gear.Trap TrapDef => Gear.TrapFor(Kit);
    public Gear.Shot ShotDef => Gear.ShotFor(Kit);

    void GearTick(float dt)
    {
        cdTrap -= dt; stuckTimer -= dt; smokeTimer -= dt;
        FlavorTick(dt);
        if (stuckTimer > 0f && Time.time > struggleAt) // kurtulmaya çalışır, çırpınır
        {
            struggleAt = Time.time + .22f;
            visual.Dodge(transform.right * (Random.value < .5f ? -1f : 1f));
            visual.Swing(Random.Range(0, 2), .5f);
        }
        if (smokeTimer > 0f && Random.value < dt * 10f) Fx.Puff(transform.position + Vector3.up * (1f + Random.value) + Random.insideUnitSphere * .3f, new Color(.2f, .2f, .2f, .7f), 1, .4f, 1.2f);
        if (pepperTimer > 0f)
        {
            pepperTimer -= dt;
            if (Random.value < dt * 14f) for (int s = -1; s <= 1; s += 2) Fx.Puff(transform.position + transform.right * .45f * s * Kit.Size + Vector3.up * 1.55f * Kit.Size, new Color(1f, 1f, 1f, .8f), 1, .25f, 2.5f);
            if (pepperTimer <= 0f) visual.Blush(0f);
        }
    }

    /// TUZAK: ayağının dibine kurar. Versiyonla güçlenir.
    void TryTrap()
    {
        if (KnockedOut || !match.Fighting || Held) return;
        if (TrapsLeft <= 0) { match.Popup("TUZAK HAKKIN BİTTİ", transform.position, Color.gray, .7f); return; }
        if (cdTrap > 0f) return;
        int v = V(Upgrades.Up.Tuzak);
        trapsUsed++; cdTrap = .5f;
        var d = TrapDef;
        Vector3 at = transform.position - transform.forward * .3f;
        TrapProp.Place(this, d, at, match.ArenaRoot, U(Upgrades.Up.Tuzak) * Power * Kit.Power, v >= 3 ? 1.35f : .95f, v >= 5 ? 2 : 1);
        match.Popup(Upgrades.PrefixFor(KitIdx, v) + d.Name + "!", transform.position + Vector3.up * 1.2f, d.Color, .9f);
        Fx.Puff(at + Vector3.up * .2f, d.Color, 4, .3f, 1.5f);
        Sfx.Play(Sfx.Kind.Whoosh, transform.position, .8f, .7f);
    }

    /// Rakibin tuzağına bastı: her tuzağın işi belli olur (patlar, yapıştırır, düşürür, sersemletir, yakalar).
    public void Trapped(Fighter by, TrapProp t, Vector3 d)
    {
        if (Staged || Held) return;
        Vector3 g = t.transform.position; g.y = .03f;
        Vector3 p = g + Vector3.up * .4f;
        float pw = t.Power;
        if (d.sqrMagnitude < .01f) d = -transform.forward;
        d.Normalize();
        string big, small; Color c = t.Def.Color;
        switch (t.Def.Kind)
        {
            case Gear.TrapKind.Mayin: // PATLAR: havaya uçurur
                SuperHit(by, 11f * pw, d * 4f + Vector3.up * 13f, 0f);
                Fx.Ring(p, 4.2f, new Color(1f, .6f, .15f)); Fx.Ring(p, 2.4f, Color.white);
                Fx.Puff(p, new Color(1f, .55f, .1f, .95f), 14, .8f, 6f); Fx.Puff(p + Vector3.up, new Color(1f, .9f, .3f, .95f), 8, .5f, 7f); Fx.Puff(p, new Color(.25f, .25f, .25f, .85f), 10, .9f, 3f); Fx.Dust(g, 14, 1.4f);
                match.Shake(.6f); Sfx.Play(Sfx.Kind.Boom, p);
                visual.Tint(new Color(.12f, .1f, .09f), 2.5f); smokeTimer = 2.5f; // isten kapkara
                big = "BUM!"; small = "MAYINA BASTIN!"; c = new Color(1f, .55f, .1f);
                break;
            case Gear.TrapKind.Kapan: // YAKALAR: kımıldayamaz
                SuperHit(by, 7f * pw, Vector3.zero, 0f);
                stunTimer = Mathf.Max(stunTimer, 1.6f); stuckTimer = Mathf.Max(stuckTimer, 1.6f); Body.linearVelocity = Vector3.zero;
                Jaws(g, c, 1.6f); visual.Tint(new Color(.85f, .88f, 1f), 1.6f); // korkudan bembeyaz
                Fx.Ring(p, 1.6f, c); Sfx.Play(Sfx.Kind.Heavy, p, .9f, 1.7f);
                big = "YAKALANDI!"; small = "KAPANA KISILDIN!";
                break;
            case Gear.TrapKind.Yapiskan: // YAPIŞTIRIR: ayakları yere yapışır
                SuperHit(by, 3f * pw, Vector3.zero, 0f);
                stuckTimer = Mathf.Max(stuckTimer, 2.4f); slowTimer = Mathf.Max(slowTimer, 4f); Body.linearVelocity = Vector3.zero;
                Goo(g, c, 2.4f); visual.Tint(c, 2.4f); // yapışkana bulandı
                Fx.Puff(p, c, 10, .45f, 2f); Sfx.Play(Sfx.Kind.Splat, p, 1f, .7f); Sfx.Play(Sfx.Kind.Boing, p, .8f, .5f);
                big = "YAPIŞTI!"; small = "AYAKLARIN YAPIŞTI!";
                break;
            case Gear.TrapKind.Diken: // SERSEMLETİR: batar, başı döner
                SuperHit(by, 8f * pw, d * 6f + Vector3.up * 4f, 0f);
                dizzyTimer = Mathf.Max(dizzyTimer, 1.8f);
                if (t.Def.Name == "GAZ BULUTU") { Fart(g + Vector3.up * .6f, 1.3f); visual.Tint(new Color(.5f, .85f, .2f), 2f); }
                else { Spikes(g, c, .9f); visual.Tint(new Color(.65f, .35f, 1f), 1.8f); } // başı dönüyor: mosmor
                Fx.Puff(p, new Color(1f, 1f, .85f, .9f), 8, .3f, 4f); Sfx.Play(Sfx.Kind.Punch, p, 1f, 1.4f);
                big = "SERSEMLEDİ!"; small = "DİKENE BASTIN, BAŞIN DÖNÜYOR!";
                break;
            default: // DÜŞÜRÜR: kayıp yere kapaklanır
                SuperHit(by, 5f * pw, transform.forward * 4f + Vector3.up * 3f, 0f);
                if (!KnockedOut) Knockdown(1.5f);
                Goo(g, c, 1.2f); visual.Tint(c, 1.5f);
                Fx.Puff(p, c, 8, .4f, 2.5f); Sfx.Play(Sfx.Kind.Boing, p, 1f, .7f); Sfx.Play(Sfx.Kind.Whoosh, p, 1f, .6f);
                big = "KAYDI!"; small = "KAYIP DÜŞTÜN!";
                break;
        }
        // tuzağa basan herkesin kafası güzel olur: kısa sersemlik, sallanır
        if (!KnockedOut) dizzyTimer = Mathf.Max(dizzyTimer, .9f);
        if (IsHuman || NetOwner >= 0) // basan oyuncu anlasın: telefon titrer, ekran sarsılır
        {
            match.Shake(.45f);
            Feel.Tap(2); Feel.Notify(1);
        }
        if (by.Mine) Goals.Count(Goals.Kind.Firlat);
    }

    float stuckTimer, pepperTimer, smokeTimer, struggleAt;
    public bool Stuck => stuckTimer > 0f;

    static void Temp(Transform tr, float life) { if (tr != null) Object.Destroy(tr.gameObject, life); }
    void Jaws(Vector3 g, Color c, float life)
    {
        var root = new GameObject("Kapan").transform; root.SetParent(match.ArenaRoot, true); root.position = g;
        var m = Make.Mat(new Color(.55f, .55f, .6f), .8f);
        for (int s = -1; s <= 1; s += 2)
        {
            var j = Make.Part(PrimitiveType.Cube, root, new Vector3(.35f * s, .25f, 0), new Vector3(.08f, .45f, .9f), m, "Cene");
            j.localRotation = Quaternion.Euler(0, 0, -25f * s);
            for (int k = -2; k <= 2; k++) Make.Part(PrimitiveType.Cube, j, new Vector3(-.6f * s, .4f, k * .2f), new Vector3(.8f, .25f, .08f), m, "Dis");
        }
        Make.Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(1f, .03f, 1f), Make.Mat(c, .4f), "Taban");
        Temp(root, life);
    }
    void Goo(Vector3 g, Color c, float life)
    {
        var root = new GameObject("Yapiskan").transform; root.SetParent(match.ArenaRoot, true); root.position = g;
        var m = Make.Mat(c, .9f);
        Make.Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(1.5f, .04f, 1.5f), m, "Gol");
        for (int i = 0; i < 6; i++) { float a = i * 1.05f; Make.Part(PrimitiveType.Sphere, root, new Vector3(Mathf.Cos(a) * .55f, .05f, Mathf.Sin(a) * .55f), new Vector3(.35f, .18f, .35f), m, "Damla"); }
        for (int s = -1; s <= 1; s += 2) Make.Part(PrimitiveType.Capsule, root, new Vector3(.18f * s, .3f, 0), new Vector3(.12f, .3f, .12f), m, "Ip"); // ayağa yapışan iplik
        Temp(root, life);
    }
    void Spikes(Vector3 g, Color c, float life)
    {
        var root = new GameObject("Dikenler").transform; root.SetParent(match.ArenaRoot, true); root.position = g;
        var m = Make.Mat(new Color(.75f, .75f, .8f), .9f);
        for (int i = 0; i < 9; i++) { float a = i * .7f, r = i == 0 ? 0f : .45f; var sp = Make.Part(PrimitiveType.Cylinder, root, new Vector3(Mathf.Cos(a) * r, .3f, Mathf.Sin(a) * r), new Vector3(.07f, .3f, .07f), m, "Diken"); sp.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), 0, Random.Range(-12f, 12f)); }
        Temp(root, life);
    }

    /// Nohut gazı: yeşil bulut, pırt sesi.
    public static void Fart(Vector3 p, float size)
    {
        for (int i = 0; i < 3; i++) Fx.Puff(p + Random.insideUnitSphere * .3f * size, new Color(.55f, .8f, .2f, .85f), 5, .6f * size, 1.6f * size);
        Fx.Puff(p, new Color(.75f, .9f, .35f, .7f), 6, .9f * size, .8f);
        Fx.Ring(p, 1.6f * size, new Color(.55f, .85f, .2f));
        Sfx.Play(Sfx.Kind.Boing, p, 1f, .35f); Sfx.Play(Sfx.Kind.Whoosh, p, .8f, .5f);
    }

    /// Teyzenin biberi: suratı kızarır, kulaklarından buhar çıkar.
    public void Pepper(float secs)
    {
        pepperTimer = Mathf.Max(pepperTimer, secs);
        visual.Blush(1f); visual.Tint(new Color(1f, .15f, .1f), secs);
        Sfx.Play(Sfx.Kind.Whoosh, transform.position, 1f, 1.8f);
    }

    /// Atış isabet etti: türüne göre ek etki.
    public void ShotEffect(Gear.ShotKind k)
    {
        Vector3 p = transform.position + Vector3.up * 1.1f;
        switch (k)
        {
            case Gear.ShotKind.Yapiskan: slowTimer = Mathf.Max(slowTimer, 2f); Fx.Puff(p, new Color(1f, .85f, .3f, .9f), 5, .3f, 1.5f); break;
            case Gear.ShotKind.Buz: slowTimer = Mathf.Max(slowTimer, 1.5f); Fx.Puff(p, new Color(.75f, .95f, 1f, .9f), 6, .3f, 1.8f); break;
            case Gear.ShotKind.Zehir: poisonTimer = Mathf.Max(poisonTimer, 3f); Fx.Puff(p, new Color(.5f, 1f, .3f, .9f), 5, .3f, 2f); break;
        }
    }
}
