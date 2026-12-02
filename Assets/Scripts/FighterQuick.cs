using System.Collections;
using UnityEngine;

/// Kısa süper: tek hamle (dev terlik fırlat, raketle bir kere vur…). Yalnız öndekilere çarpar.
public partial class Fighter
{
    enum QKind { Firlat, Savur, Dusur }
    static readonly (string prop, QKind kind)[] Quick =
    {
        ("ip", QKind.Firlat),        // Kovboy Patates: kement
        ("alev", QKind.Firlat),      // Meksikalı Turşu: ejder nefesi
        ("top", QKind.Firlat),       // Basketçi Domates: smaç topu
        ("bomba", QKind.Dusur),      // Asker Limon: bomba
        ("hortum", QKind.Firlat),    // Çöl Beyi: kum hortumu
        ("tava", QKind.Savur),       // Aşçı Kaşar: dev tava
        ("ufo", QKind.Dusur),        // Astronot Patlıcan: ufo
        ("gemi", QKind.Firlat),      // Viking Tofu: gemi
        ("kesik", QKind.Firlat),     // Ninja Zeytin: kesik
        ("top", QKind.Firlat),       // Korsan Muz: gülle
        ("disko", QKind.Firlat),     // DJ Mantar: disko topu
        ("igne", QKind.Firlat),      // Doktor Brokoli: dev iğne
        ("eldiven", QKind.Savur),    // Sumo Karpuz: dev şaplak
        ("terlik", QKind.Firlat),    // Terlikli Teyze: tek dev terlik
        ("donersis", QKind.Savur),   // Dönerci Biber: döner şişi
        ("muhur", QKind.Dusur),      // Kral Ananas: kral mührü
        ("gitar", QKind.Savur),      // Rockçı Havuç: gitarla vur
        ("futbol", QKind.Firlat),    // Futbolcu Köfte: şut
        ("simsek", QKind.Dusur),     // Büyücü Sarımsak: şimşek
        ("raket", QKind.Savur),      // Tenisçi Turp: raketle bir kere
        ("top", QKind.Savur),        // Sersem Üzüm
        ("bomba", QKind.Dusur),      // Şişko Nohut
        ("disko", QKind.Firlat),     // Çikolata
    };
    public bool QuickBusy { get; private set; }
    /// Önizleme için: süper eşyası ve türü (0 fırlat, 1 savur, 2 düşür).
    public static (string prop, int kind) QuickOf(int kit) { var q = Quick[Mathf.Clamp(kit, 0, Quick.Length - 1)]; return (q.prop, (int)q.kind); }

    float QuickDamage => 14f * Power * Kit.Power * U(Upgrades.Up.Super) * (V(Upgrades.Up.Super) >= 5 ? 1.2f : 1f);

    bool InFront(Fighter f, float range)
    {
        if (f == null || f == this || f.KnockedOut || SameTeam(f)) return false;
        Vector3 d = f.transform.position - transform.position; d.y = 0;
        float m = d.magnitude;
        Vector3 fw = transform.forward; fw.y = 0; fw.Normalize();
        return m > .05f && m <= range && Vector3.Dot(fw, d / m) > .5f; // yalnız önündeki ~120° koni
    }

    void QuickHit(Fighter f, Vector3 from)
    {
        Vector3 d = f.transform.position - from; d.y = 0;
        if (d.sqrMagnitude < .01f) d = transform.forward;
        CountHit(f);
        f.SuperHit(this, QuickDamage, d.normalized * 8f + Vector3.up * 5f, 0f);
        if (!f.KnockedOut) f.Knockdown(.6f);
        Vector3 p = f.transform.position + Vector3.up;
        Fx.Ring(p, 3f, SideColor); Fx.Puff(p, SideColor, 6, .5f, 5f); Fx.Puff(p, Color.white, 4, .4f, 6f);
        VerHitFx(V(Upgrades.Up.Super), p, 1.3f);
        VerExtra(V(Upgrades.Up.Super), f);
        Sfx.Play(Sfx.Kind.Heavy, p);
        match.Popup(Mathf.RoundToInt(QuickDamage).ToString(), p + Vector3.up * .4f, new Color(1f, .9f, .2f), 1.2f);
    }

    /// Süper tuşu: kısa tek hamle.
    void StartQuickSuper()
    {
        Super = 0f; SuperUses++; SuperSpent = true; match.RoundSuper = true;
        StartCoroutine(QuickSuper());
    }

    /// Süper yarıçapı: karakterin çevresindeki bu mesafedeki rakipler (her yönden).
    public const float QuickRange = 3f;
    bool Around(Fighter f) { if (f == null || f == this || f.KnockedOut || SameTeam(f)) return false; Vector3 d = f.transform.position - transform.position; d.y = 0; return d.magnitude <= QuickRange; }

    IEnumerator QuickSuper()
    {
        QuickBusy = true;
        int k = Mathf.Clamp(System.Array.IndexOf(CharacterKit.All, Kit), 0, Quick.Length - 1);
        var q = Quick[k];
        int sv = V(Upgrades.Up.Super); float big = sv >= 4 ? 1.4f : 1f;
        SuperRing.Make(transform, sv, SideColor, 1f, match.ArenaRoot);
        match.Popup(Kit.SuperName + "!", transform.position + Vector3.up * 1.6f, new Color(1f, .85f, .2f), 1.1f);
        Fx.Ring(transform.position + Vector3.up * .2f, QuickRange * 2f, SideColor);
        Sfx.Play(Sfx.Kind.Bell, transform.position, 1f, .8f);
        Fighter near = null; foreach (var f in match.Fighters) if (Around(f)) { near = f; break; }
        match.SlowNow(.45f, .25f, this, near);
        yield return new WaitForSeconds(.15f);
        if (KnockedOut) { QuickBusy = false; yield break; }
        var hit = new System.Collections.Generic.HashSet<Fighter>();
        Vector3 c = transform.position;

        if (q.kind == QKind.Dusur) // tepesinden iner, çevresine şok dalgası
        {
            var p = SigProp.Make(q.prop, null, Vector3.zero, match.ArenaRoot, 1.6f * big);
            p.Life(1.1f);
            Vector3 spot = c; spot.y = 0;
            p.FallTo(spot + Vector3.up * 8f, spot + Vector3.up * 2.6f);
            for (float t = 0; t < .5f && !p.Landed; t += Time.deltaTime) yield return null;
            Fx.Ring(spot + Vector3.up * .1f, QuickRange * 2f, SideColor); Fx.Puff(spot + Vector3.up * .4f, Color.white, 10, .8f, 6f); Fx.Dust(spot, 12, 1.4f); match.Shake(.7f);
            foreach (var f in match.Fighters.ToArray()) if (Around(f)) { hit.Add(f); QuickHit(f, transform.position); }
            p.Closing = true;
        }
        else // eşya karakterin çevresinde bir tur döner, değdiği herkese vurur
        {
            bool ship = q.prop == "gemi";
            float rad = q.kind == QKind.Savur ? 1.4f : 1.9f, y = ship ? -.85f : 1.1f;
            var p = SigProp.Make(q.prop, null, Vector3.zero, match.ArenaRoot, (q.kind == QKind.Savur ? 1.3f : 1.2f) * big);
            p.Life(.9f);
            float a0 = Mathf.Atan2(transform.forward.z, transform.forward.x);
            const float spin = .45f;
            for (float t = 0; t < spin; t += Time.deltaTime)
            {
                float a = a0 + t / spin * Mathf.PI * 2f;
                Vector3 o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 at = transform.position + o * rad + Vector3.up * y;
                p.transform.position = at;
                p.transform.rotation = Quaternion.LookRotation(new Vector3(-o.z, 0, o.x)); // dönüş yönüne baksın
                Body.MoveRotation(Quaternion.LookRotation(o)); // karakter de döner
                if (Random.value < .6f) Fx.Puff(at, SideColor, 1, .35f, 1f);
                foreach (var f in match.Fighters.ToArray())
                {
                    if (hit.Contains(f) || !Around(f)) continue;
                    Vector3 d = f.transform.position - at; d.y = 0;
                    if (d.magnitude < 1.8f) { hit.Add(f); QuickHit(f, transform.position); }
                }
                yield return null;
            }
            // turun sonunda çevrede kalan herkes de nasibini alır
            foreach (var f in match.Fighters.ToArray()) if (!hit.Contains(f) && Around(f)) { hit.Add(f); QuickHit(f, transform.position); }
            Fx.Ring(transform.position + Vector3.up * .3f, QuickRange * 2f, SideColor); match.Shake(.5f);
            p.Closing = true;
        }
        if (hit.Count == 0) match.Popup("ISKA!", transform.position + Vector3.up * 1.2f, Color.gray, .8f);
        yield return new WaitForSeconds(.15f);
        QuickBusy = false;
    }
}
