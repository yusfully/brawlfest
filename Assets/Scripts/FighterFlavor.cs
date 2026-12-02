using UnityEngine;

/// Her karakterin özel hareketi bitince rakibin başına kendine has komik bir şey gelir.
public partial class Fighter
{
    int flavorKind = -1; float flavorT, flavorTick;

    /// Özel tutuşun bitiş vuruşunda çağrılır: k = vuranın karakter sırası.
    public void SigFlavor(int k, Fighter v)
    {
        if (v == null || v.KnockedOut || v.SameTeam(this)) return;
        Vector3 p = v.transform.position + Vector3.up * 1.1f;
        switch (k)
        {
            case 0: v.TintBody(new Color(.6f, .45f, .3f), 2.5f); Fx.Dust(v.transform.position, 14, 1.4f); v.GoDizzy(1f); v.Flavor(0, 2.5f); break;          // kovboy: toz toprak
            case 1: for (int i = 0; i < 4; i++) Fx.Puff(p, Color.HSVToRGB(Random.value, .8f, 1f), 6, .25f, 6f); v.TintBody(new Color(1f, .5f, .8f), 1.5f); v.Flavor(1, 1.5f); break; // pinyata şekerleri
            case 2: v.TintBody(new Color(1f, .55f, .15f), 2f); v.Flavor(2, 1.6f); break;                                                        // top gibi seker
            case 3: v.TintBody(new Color(.12f, .1f, .09f), 3f); v.Flavor(3, 3f); break;                                                         // tank: is
            case 4: v.TintBody(new Color(.95f, .82f, .5f), 3f); v.slowTimer = Mathf.Max(v.slowTimer, 2.5f); Fx.Dust(v.transform.position, 12, 1.2f); v.Flavor(4, 3f); break; // kum
            case 5: v.TintBody(new Color(1f, .85f, .25f), 3f); v.slowTimer = Mathf.Max(v.slowTimer, 3f); v.Flavor(5, 3f); break;              // erimiş peynir
            case 6: v.TintBody(new Color(.75f, .85f, 1f), 2.5f); v.Flavor(6, 2.5f); break;                                                      // uzay: süzülür
            case 7: v.GoDizzy(2f); v.TintBody(new Color(.8f, .8f, .9f), 1.5f); break;                                                          // viking: yıldızlar
            case 8: Fx.Puff(p, new Color(.25f, .2f, .3f, .9f), 14, .8f, 3f); v.TintBody(new Color(.35f, .25f, .45f), 2f); v.GoDizzy(1.4f); break; // ninja dumanı
            case 9: v.TintBody(new Color(.3f, .55f, 1f), 3f); v.Flavor(9, 3f); break;                                                           // korsan: sırılsıklam
            case 10: v.danceT = Mathf.Max(v.danceT, 1.6f); v.Flavor(10, 1.6f); break;                                                           // dj: zorla dans
            case 11: v.stunTimer = Mathf.Max(v.stunTimer, .8f); v.Flavor(11, 1.6f); break;                                                      // elektroşok
            case 12: v.flatT = Mathf.Max(v.flatT, 2.2f); break;                                                                                // sumo: pide
            case 14: v.TintBody(new Color(1f, .3f, .1f), 2.5f); v.Flavor(14, 2.5f); break;                                                     // acı sos
            case 15: v.downTimer = Mathf.Max(v.downTimer, 1.4f); v.TintBody(new Color(1f, .8f, .2f), 2f); v.Flavor(15, 2f); break;             // kral: diz çök, altın
            case 16: v.GoDizzy(1.2f); v.TintBody(new Color(.6f, .3f, .9f), 1.8f); v.Flavor(16, 2f); break;                                    // rock: notalar
            case 17: v.TintBody(new Color(.3f, .7f, .25f), 3f); Fx.Dust(v.transform.position, 10, 1f); break;                                  // çim lekesi
            case 18: v.TintBody(new Color(.35f, .8f, .3f), 3.5f); v.Flavor(18, 3.5f); break;                                                   // büyücü: kurbağa gibi küçülür
            case 19: v.GoDizzy(1.2f); v.Flavor(19, 2.5f); break;                                                                                // tenis topu şişliği
            case 20: v.GoDizzy(1.4f); v.Flavor(20, 2.5f); break;                                                                                // hıçkırık
            case 22: v.Flavor(22, 2.5f); break;                                                                                                 // beğeni kalpleri
        }
    }

    public void Flavor(int kind, float secs)
    {
        flavorKind = kind; flavorT = secs; flavorTick = 0f;
        if (kind == 18) transform.localScale = Vector3.one * Kit.Size * .6f;
        if (kind == 19) lump = Make.Part(PrimitiveType.Sphere, transform, new Vector3(.1f, 2.05f * Kit.Size, 0), Vector3.one * .3f, Make.Mat(new Color(1f, .55f, .55f), .4f), "Sislik");
    }
    Transform lump;

    void FlavorTick(float dt)
    {
        if (flavorKind < 0) return;
        flavorT -= dt; flavorTick -= dt;
        Vector3 head = transform.position + Vector3.up * 1.9f * Kit.Size;
        bool emit = flavorTick <= 0f;
        if (emit) flavorTick = .12f;
        switch (flavorKind)
        {
            case 0: if (emit) Fx.Puff(transform.position + Random.insideUnitSphere * .5f + Vector3.up * .5f, new Color(.7f, .55f, .35f, .7f), 1, .35f, .8f); break;
            case 1: if (emit) Fx.Puff(head, Color.HSVToRGB(Random.value, .8f, 1f), 1, .15f, 2f); break;
            case 2: if (Grounded() && !KnockedOut && Body.linearVelocity.y < 1f && flavorT > .3f) { Body.AddForce(Vector3.up * 7f, ForceMode.VelocityChange); Sfx.Play(Sfx.Kind.Boing, transform.position, .7f, 1.2f); } break;
            case 3: if (emit) Fx.Puff(head, new Color(.2f, .2f, .2f, .7f), 1, .4f, 1.2f); break;
            case 4: if (emit) Fx.Puff(transform.position + Vector3.up * .3f, new Color(.95f, .82f, .5f, .7f), 1, .3f, .6f); break;
            case 5: if (emit) Fx.Puff(transform.position + Random.insideUnitSphere * .4f + Vector3.up * .6f, new Color(1f, .85f, .25f, .9f), 1, .22f, .3f); break;
            case 6: if (!Grounded()) Body.AddForce(Vector3.up * 12f, ForceMode.Acceleration); if (emit) Fx.Puff(head + Random.insideUnitSphere * .5f, new Color(1f, 1f, .7f, 1f), 1, .12f, .5f); break;
            case 9: if (emit) Fx.Puff(head + Random.insideUnitSphere * .3f, new Color(.4f, .7f, 1f, .9f), 1, .14f, -1.5f); break;
            case 10: if (emit) { TintBody(Color.HSVToRGB(Random.value, .7f, 1f), .25f); Fx.Puff(head, Color.HSVToRGB(Random.value, .8f, 1f), 1, .2f, 1.5f); } break;
            case 11: if (emit) { TintBody(Random.value < .5f ? new Color(.5f, .95f, 1f) : Color.white, .15f); Fx.Puff(head - Vector3.up * .6f + Random.insideUnitSphere * .5f, new Color(1f, 1f, .5f, 1f), 1, .1f, 3f); visual.Freeze(.1f, .5f); } break;
            case 14: if (emit) Fx.Puff(head + Random.insideUnitSphere * .3f, new Color(1f, .4f + Random.value * .4f, .05f, .9f), 1, .3f, 1.5f); break;
            case 15: if (emit) Fx.Puff(head + Random.insideUnitSphere * .5f, new Color(1f, .85f, .2f, 1f), 1, .14f, .8f); break;
            case 16: if (emit) Fx.Puff(head + new Vector3(Mathf.Cos(Time.time * 6f), 0, Mathf.Sin(Time.time * 6f)) * .5f, new Color(.7f, .4f, 1f, 1f), 1, .18f, .6f); break;
            case 18: if (emit) Fx.Puff(head * 1f - Vector3.up * .6f, new Color(.4f, .9f, .4f, .8f), 1, .2f, .8f); break;
            case 22: if (emit) Fx.Puff(head + Random.insideUnitSphere * .4f, new Color(1f, .3f, .5f, .9f), 1, .2f, 1.2f); break;
            case 20: if (emit && Random.value < .4f) Fx.Puff(head, new Color(1f, .6f, .9f, .8f), 2, .22f, 1.2f); break;
        }
        if (flavorT <= 0f)
        {
            if (flavorKind == 18) transform.localScale = Vector3.one * Kit.Size;
            if (lump != null) Destroy(lump.gameObject);
            flavorKind = -1;
        }
    }
}
