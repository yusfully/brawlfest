using System.Collections.Generic;
using UnityEngine;

public enum SigPose { Yok, Dalis, Yumrukla, Tut, Ucus, Binis, Otur }

/// Karakterin kendine has özel vuruşu. Sahneler FighterSig.cs'te.
public class SigMove
{
    public string Name, Shout; public float Damage;
    static SigMove M(string n, float d, string shout) => new SigMove { Name = n, Damage = d, Shout = shout };
    /// CharacterKit.All ile aynı sıra.
    public static readonly SigMove[] All =
    {
        M("RODEO", 18, "YİİHAAA!"), M("PİNYATA", 18, "ŞEKERLEER!"), M("TOP GİBİ SEKTİR", 18, "SMAAAÇ!"), M("TANK", 18, "EZİLDİN!"),
        M("DEVEYE BİN", 17, "DEH DEH!"), M("TAVADA PİDE", 17, "TONNNG!"), M("UZAYA ÇIKAR", 19, "3... 2... 1..."), M("BOYNUZA TAK", 19, "VALHALLAA!"),
        M("YEDİ GÖLGE", 19, "YEDİİİ!"), M("KANCAYLA ÇEK", 17, "GEL BAKALIM!"), M("BREAKDANS", 17, "DÖNDÜR!"), M("ELEKTROŞOK", 18, "ÇEKİLİİİN!"),
        M("DUVARA YAPIŞTIR", 20, "DOSUKOİ!"), M("KULAKTAN ÇEK", 16, "AY KULAĞIM!"), M("ŞİŞE GEÇİR", 18, "ACILI MI?"), M("TAHT İNDİR", 19, "DİZ ÇÖK!"),
        M("GİTARLA VUR", 18, "ROCK'N ROLL!"), M("KAYARAK DALIŞ", 17, "GOOOL!"), M("ŞİMŞEK ÇAĞIR", 18, "ABRA KADABRA!"), M("ÜÇLÜ SERVİS", 18, "AS!"),
        M("SERSEM KUCAKLAMA", 18, "SENİ ÇOK SEVİYOM BE!"), M("KAFADAN GAZ", 18, "PIIIRT!"), M("SELFİE FLAŞI", 18, "GÜLÜMSE!"),
    };
    public static readonly SigMove Dive = M("TUTMA", 13, "YERE YATIRDI!"); // YUMRUK + TEKME aynı anda
    public static SigMove For(CharacterKit k) => All[Mathf.Clamp(System.Array.IndexOf(CharacterKit.All, k), 0, All.Length - 1)];
}

/// Özel vuruşlarda ortaya çıkan komik eşyalar.
public class SigProp : MonoBehaviour
{
    Transform follow; Vector3 off; float age, size = 1f; public float Spin, Bob; public Quaternion Turn = Quaternion.identity; public bool Closing; Vector3 fall; bool falling;

    public static SigProp Make(string kind, Transform follow, Vector3 off, Transform parent, float size = 1f)
    {
        var p = new GameObject("Esya").AddComponent<SigProp>();
        if (parent != null) p.transform.SetParent(parent);
        p.follow = follow; p.off = off; p.size = size;
        Build(kind, p.transform);
        p.Place();
        p.transform.localScale = Vector3.one * .05f;
        NetProp.Attach(p.gameObject);
        return p;
    }

    public void FallTo(Vector3 from, Vector3 to) { falling = true; transform.position = from; fall = to; follow = null; }
    public bool Landed => falling && (transform.position - fall).sqrMagnitude < .01f;
    public float Size { get => size; set => size = value; }
    float lifeLeft = 99f; public void Life(float t) => lifeLeft = t;
    public void Detach() { follow = null; }

    void Place()
    {
        if (follow == null) return;
        transform.position = follow.TransformPoint(off) + Vector3.up * (Bob > 0f ? Mathf.Abs(Mathf.Sin(age * 9f)) * Bob : 0f);
        transform.rotation = follow.rotation * Turn;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        age += dt; lifeLeft -= dt; if (lifeLeft < 0f) Closing = true;
        float target = Closing ? 0f : size * (1f + .18f * Mathf.Exp(-age * 7f) * Mathf.Sin(age * 26f));
        transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, target, dt * size * 9f);
        if (Closing && transform.localScale.x < .02f) { Destroy(gameObject); return; }
        if (falling) transform.position = Vector3.MoveTowards(transform.position, fall, dt * 24f);
        Place();
        if (Spin != 0f) transform.rotation = (follow != null ? follow.rotation : Quaternion.identity) * Quaternion.Euler(0, age * Spin, 0);
        if (age > 8f) Closing = true;
    }

    static Transform r;
    static void P(PrimitiveType t, float x, float y, float z, float sx, float sy, float sz, float cr, float cg, float cb, float rx = 0, float ry = 0, float rz = 0)
        => global::Make.Part(t, r, new Vector3(x, y, z), new Vector3(sx, sy, sz), global::Make.Mat(new Color(cr, cg, cb), .4f, .025f), "P").localRotation = Quaternion.Euler(rx, ry, rz);
    const PrimitiveType Sp = PrimitiveType.Sphere, Cu = PrimitiveType.Cube, Cy = PrimitiveType.Cylinder, Ca = PrimitiveType.Capsule;

    static void Build(string k, Transform root)
    {
        r = root;
        switch (k)
        {
            case "boga":
                P(Sp, 0, .55f, 0, .95f, .85f, 1.6f, .38f, .2f, .12f); P(Sp, 0, .72f, .85f, .6f, .6f, .6f, .42f, .22f, .13f); P(Sp, 0, .6f, 1.12f, .4f, .32f, .3f, .85f, .65f, .55f);
                for (int s = -1; s <= 1; s += 2) { P(Ca, .36f * s, 1f, .85f, .12f, .26f, .12f, .95f, .92f, .8f, 0, 0, -40 * s); P(Sp, .16f * s, .85f, 1.06f, .16f, .16f, .16f, 1, 1, 1); P(Ca, .28f * s, .18f, .5f, .2f, .22f, .2f, .3f, .15f, .1f); P(Ca, .28f * s, .18f, -.5f, .2f, .22f, .2f, .3f, .15f, .1f); }
                P(Cy, 0, .56f, 1.26f, .16f, .02f, .16f, 1f, .8f, .2f, 90); P(Ca, 0, .75f, -.85f, .06f, .3f, .06f, .3f, .15f, .1f, 30);
                break;
            case "deve":
                P(Sp, 0, .8f, 0, .8f, .75f, 1.5f, .85f, .66f, .38f); P(Sp, 0, 1.2f, -.1f, .5f, .55f, .55f, .82f, .62f, .34f);
                P(Ca, 0, 1.15f, .85f, .22f, .5f, .22f, .85f, .66f, .38f, 25); P(Sp, 0, 1.65f, 1.15f, .34f, .32f, .55f, .88f, .7f, .42f);
                for (int s = -1; s <= 1; s += 2) { P(Sp, .13f * s, 1.76f, 1.2f, .13f, .13f, .13f, 1, 1, 1); P(Ca, .24f * s, .28f, .45f, .16f, .34f, .16f, .78f, .58f, .32f); P(Ca, .24f * s, .28f, -.45f, .16f, .34f, .16f, .78f, .58f, .32f); }
                P(Cu, 0, 1.05f, .3f, .86f, .08f, .5f, .8f, .15f, .2f); P(Cu, 0, 1.0f, .3f, .9f, .05f, .3f, 1f, .8f, .2f);
                break;
            case "tank":
                P(Cu, 0, .5f, 0, 1.3f, .5f, 1.8f, .32f, .4f, .2f); P(Sp, 0, .85f, 0, .95f, .6f, .95f, .28f, .36f, .18f); P(Cy, 0, .9f, .95f, .22f, .6f, .22f, .22f, .28f, .15f, 90); P(Cy, 0, .9f, 1.55f, .32f, .1f, .32f, .15f, .18f, .1f, 90);
                for (int s = -1; s <= 1; s += 2) { P(Ca, .68f * s, .3f, 0, .5f, .95f, .34f, .12f, .12f, .12f, 90); for (int i = -1; i <= 1; i++) P(Cy, .82f * s, .3f, i * .5f, .34f, .04f, .34f, .5f, .5f, .5f, 0, 0, 90); }
                P(Sp, .35f, .6f, .9f, .16f, .16f, .1f, 1f, .95f, .5f); P(Sp, -.35f, .6f, .9f, .16f, .16f, .1f, 1f, .95f, .5f);
                break;
            case "tava":
                P(Cy, 0, 0, 0, 1.7f, .07f, 1.7f, .18f, .18f, .2f); P(Cy, 0, .06f, 0, 1.45f, .03f, 1.45f, .3f, .3f, .33f); P(Ca, 0, 0, -1.35f, .16f, .65f, .16f, .45f, .25f, .12f, 90);
                break;
            case "eldiven":
                for (int s = -1; s <= 1; s += 2) { P(Sp, .55f * s, 0, 0, 1f, 1.1f, .45f, .96f, .8f, .66f); for (int i = 0; i < 4; i++) P(Ca, (.25f + i * .2f) * s, .62f, 0, .17f, .26f, .2f, .96f, .8f, .66f); P(Ca, .05f * s, .1f, 0, .18f, .25f, .2f, .96f, .8f, .66f, 0, 0, 50 * s); }
                break;
            case "taht":
                P(Cu, 0, .45f, 0, 1.3f, .35f, 1.2f, .75f, .1f, .15f); P(Cu, 0, 1.2f, -.55f, 1.3f, 1.7f, .2f, 1f, .78f, .2f); P(Cu, 0, 1.2f, -.43f, 1f, 1.3f, .1f, .75f, .1f, .15f);
                for (int s = -1; s <= 1; s += 2) { P(Cu, .68f * s, .75f, 0, .18f, .35f, 1.2f, 1f, .78f, .2f); P(Sp, .68f * s, 1f, .5f, .26f, .26f, .26f, .9f, .1f, .2f); P(Sp, .6f * s, 2.15f, -.55f, .28f, .28f, .28f, 1f, .78f, .2f); }
                P(Sp, 0, 2.25f, -.55f, .4f, .4f, .3f, .2f, .4f, 1f); P(Cu, 0, .14f, 0, 1.4f, .28f, 1.3f, 1f, .78f, .2f);
                break;
            case "sis":
                P(Ca, 0, 0, 0, .07f, 1.7f, .07f, .75f, .78f, .82f, 0, 0, 90); P(Ca, 1.75f, 0, 0, .05f, .2f, .05f, .75f, .78f, .82f, 0, 0, 90); P(Sp, -1.75f, 0, 0, .22f, .22f, .22f, .45f, .25f, .12f);
                for (int i = 0; i < 2; i++) { P(Sp, -1.1f + i * .3f, 0, 0, .3f, .34f, .34f, .35f + i * .4f, .65f - i * .5f, .2f); P(Sp, 1.1f + i * .22f, 0, 0, .28f, .32f, .32f, .85f, .2f, .15f); }
                break;
            case "disko":
                P(Sp, 0, 0, 0, .9f, .9f, .9f, .8f, .85f, .95f); for (int i = 0; i < 18; i++) { float a = i * 1.1f, y = Mathf.Sin(i * .9f) * .36f, q = Mathf.Sqrt(Mathf.Max(0, .2f - y * y)); var c = Color.HSVToRGB(i / 18f, .6f, 1f); P(Cu, Mathf.Sin(a) * q, y, Mathf.Cos(a) * q, .16f, .16f, .16f, c.r, c.g, c.b, 0, a * 57f); }
                P(Cy, 0, .8f, 0, .05f, .4f, .05f, .6f, .6f, .6f);
                break;
            case "sok":
                for (int s = -1; s <= 1; s += 2) { P(Cu, .42f * s, 0, 0, .42f, .5f, .14f, .9f, .9f, .92f); P(Cu, .42f * s, 0, .08f, .3f, .38f, .05f, .95f, .75f, .1f); P(Ca, .42f * s, 0, -.2f, .12f, .2f, .12f, .2f, .2f, .22f); }
                break;
            case "sopa":
                P(Ca, 0, 0, 0, .12f, .9f, .12f, .6f, .38f, .18f, 90); for (int i = 0; i < 4; i++) P(Cy, 0, 0, -.2f + i * .3f, .15f, .05f, .15f, i % 2 == 0 ? 1f : .2f, .3f + i * .15f, .4f, 90);
                break;
            case "kanca":
                P(Cy, 0, 0, -.2f, .24f, .18f, .24f, .5f, .52f, .56f, 90); for (int i = 0; i < 6; i++) { float a = i * .6f; P(Ca, Mathf.Sin(a) * .34f, 0, .1f + (1 - Mathf.Cos(a)) * .34f, .14f, .16f, .14f, .78f, .8f, .85f, 90, -a * 57f); }
                break;
            case "boynuz":
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) P(Ca, (.35f + i * .13f) * s, i * i * .05f, .35f + i * .28f, .4f - i * .07f, .26f, .4f - i * .07f, .95f, .9f, .75f, 80, 12 * s);
                break;
            case "ip":
                for (int i = 0; i < 4; i++) P(Cy, 0, -.35f + i * .22f, 0, 1.9f, .05f, 1.9f, .85f, .62f, .28f, 0, 0, i % 2 == 0 ? 6 : -6);
                break;
            case "biber":
                P(Ca, 0, 0, 0, .36f, .42f, .36f, .95f, .08f, .05f, 0, 0, 12); P(Ca, .14f, -.42f, 0, .22f, .28f, .22f, .9f, .06f, .05f, 0, 0, 30); P(Cy, -.08f, .42f, 0, .22f, .05f, .22f, .2f, .6f, .15f); P(Ca, -.1f, .56f, 0, .08f, .14f, .08f, .25f, .7f, .2f, 0, 0, 20);
                break;
            case "alev":
                P(Sp, 0, 0, 0, .9f, .9f, .9f, 1f, .35f, .05f); P(Sp, .25f, .2f, 0, .6f, .6f, .6f, 1f, .6f, .1f); P(Sp, -.2f, -.15f, .2f, .6f, .6f, .6f, 1f, .75f, .15f); P(Sp, 0, .35f, -.15f, .4f, .5f, .4f, 1f, .95f, .4f);
                break;
            case "pota":
                P(Cu, 0, .75f, -.75f, 2.2f, 1.5f, .08f, .97f, .97f, 1f); P(Cu, 0, .5f, -.7f, .9f, .7f, .06f, .95f, .25f, .1f); P(Cu, 0, .5f, -.68f, .74f, .56f, .06f, .97f, .97f, 1f);
                for (int i = 0; i < 12; i++) { float a = i * .5236f; P(Ca, Mathf.Sin(a) * .62f, 0, Mathf.Cos(a) * .62f, .09f, .18f, .09f, 1f, .35f, .05f, 0, a * 57.3f, 90); }
                break;
            case "bomba":
                P(Sp, 0, 0, 0, .55f, .95f, .55f, .2f, .25f, .18f); P(Sp, 0, -.38f, 0, .35f, .35f, .35f, .9f, .2f, .1f); for (int i = 0; i < 4; i++) P(Cu, 0, .52f, 0, .5f, .3f, .05f, .75f, .72f, .2f, 0, i * 45); P(Cy, 0, .1f, 0, .57f, .04f, .57f, .95f, .85f, .2f);
                break;
            case "hortum":
                for (int i = 0; i < 12; i++) { float q = i / 11f, rr = .7f + q * q * 3.4f; P(Cy, Mathf.Sin(i * 1.3f) * .25f, .15f + i * .5f, Mathf.Cos(i * 1.3f) * .25f, rr, .1f, rr, .95f - q * .12f, .76f - q * .1f, .42f, 5 * Mathf.Sin(i), 0, 5 * Mathf.Cos(i)); }
                break;
            case "peynir":
                P(Cy, 0, 0, 0, 4.4f, .03f, 3.4f, 1f, .78f, .15f); for (int i = 0; i < 7; i++) { float a = i * .9f; P(Cy, Mathf.Sin(a) * 2f, 0, Mathf.Cos(a) * 1.5f, 1.5f, .028f, 1.2f, 1f, .78f, .15f); }
                break;
            case "ekmek":
                P(Cu, 0, 0, 0, 1.2f, 1.1f, .22f, .95f, .78f, .48f); P(Sp, 0, .5f, 0, 1.3f, .6f, .24f, .95f, .78f, .48f); P(Cu, 0, 0, -.03f, 1.32f, 1.2f, .18f, .62f, .36f, .14f); P(Sp, 0, .5f, -.03f, 1.42f, .7f, .2f, .62f, .36f, .14f);
                for (int i = -1; i <= 1; i++) P(Cu, i * .3f, .05f, 0, .07f, .9f, .25f, .5f, .28f, .1f, 0, 0, 20);
                break;
            case "ufo":
                P(Sp, 0, 0, 0, 3f, .7f, 3f, .62f, .66f, .75f); P(Sp, 0, .35f, 0, 1.4f, 1.1f, 1.4f, .45f, .95f, .75f); P(Cy, 0, -.22f, 0, 1.9f, .08f, 1.9f, .4f, .42f, .5f); P(Sp, 0, .45f, 0, .5f, .6f, .5f, .4f, .8f, .25f);
                for (int i = 0; i < 8; i++) { float a = i * .785f; var lc = Color.HSVToRGB(i / 8f, .7f, 1f); P(Sp, Mathf.Sin(a) * 1.3f, -.06f, Mathf.Cos(a) * 1.3f, .28f, .28f, .28f, lc.r, lc.g, lc.b); }
                break;
            case "isin":
                for (int i = 0; i < 14; i++) { float a = i * .4488f; P(Cy, Mathf.Sin(a) * 1.35f, 2.6f, Mathf.Cos(a) * 1.35f, .07f, 2.7f, .07f, .6f, 1f, .65f, Mathf.Cos(a) * -8f, 0, Mathf.Sin(a) * 8f); }
                P(Cy, 0, .04f, 0, 3.3f, .015f, 3.3f, .6f, 1f, .65f);
                break;
            case "gemi":
                P(Ca, 0, .75f, 0, 1.7f, 2.3f, 1.3f, .5f, .28f, .12f, 90); P(Cu, 0, 1.2f, 0, 1.5f, .12f, 3.4f, .62f, .38f, .18f); P(Ca, 0, 1.5f, 2.35f, .4f, .9f, .4f, .5f, .28f, .12f, 25); P(Sp, 0, 2.4f, 2.8f, .55f, .55f, .75f, .75f, .15f, .1f); P(Ca, 0, 1.4f, -2.3f, .35f, .7f, .35f, .5f, .28f, .12f, -25);
                P(Cy, 0, 2.4f, -.5f, .14f, 1.3f, .14f, .45f, .26f, .12f); P(Cu, 0, 2.9f, -.45f, 2.2f, 1.5f, .08f, .95f, .93f, .88f); P(Cu, .55f, 2.9f, -.44f, .4f, 1.5f, .1f, .8f, .12f, .1f); P(Cu, -.55f, 2.9f, -.44f, .4f, 1.5f, .1f, .8f, .12f, .1f);
                for (int i = -1; i <= 1; i++) for (int d = -1; d <= 1; d += 2) P(Cy, .86f * d, 1f, i * .9f, .65f, .06f, .65f, i == 0 ? .2f : .9f, i == 0 ? .4f : .7f, i == 0 ? .9f : .15f, 0, 0, 90);
                break;
            case "kesik":
                P(Cu, 0, 0, 0, 4.2f, .05f, .05f, 1f, 1f, 1f); P(Cu, 0, 0, .02f, 3.2f, .12f, .03f, .6f, .95f, 1f); P(Cu, 0, 0, .04f, 2f, .2f, .02f, .35f, .8f, 1f);
                break;
            case "namlu":
                P(Cy, 0, .85f, .3f, .95f, .95f, .95f, .16f, .16f, .19f, 90); P(Cy, 0, .85f, 1.2f, 1.12f, .12f, 1.12f, .3f, .28f, .2f, 90); P(Cy, 0, .85f, 1.3f, .8f, .06f, .8f, .02f, .02f, .02f, 90); P(Sp, 0, .85f, -.65f, .95f, .95f, .8f, .16f, .16f, .19f); P(Sp, 0, .85f, -1.15f, .25f, .25f, .25f, .3f, .28f, .2f); P(Cu, 0, .4f, -.1f, .8f, .3f, 1.4f, .5f, .3f, .14f);
                for (int d = -1; d <= 1; d += 2) { P(Cy, .62f * d, .45f, .1f, .9f, .08f, .9f, .55f, .34f, .16f, 0, 0, 90); P(Cy, .65f * d, .45f, .1f, .3f, .09f, .3f, .85f, .7f, .25f, 0, 0, 90); }
                P(Ca, .05f, 1.4f, -.5f, .05f, .16f, .05f, .9f, .8f, .5f, 0, 0, 15);
                break;
            case "karo":
                for (int i = 0; i < 16; i++) { var kc = Color.HSVToRGB(i * .618f % 1f, .75f, 1f); P(Cu, (i % 4 - 1.5f) * 1.7f, 0, (i / 4 - 1.5f) * 1.2f, 1.6f, .05f, 1.12f, kc.r, kc.g, kc.b); }
                break;
            case "igne":
                P(Cy, 0, 0, 0, .62f, .75f, .62f, .8f, .94f, 1f, 90); P(Cy, 0, 0, -.12f, .64f, .45f, .64f, .25f, .9f, .4f, 90); P(Cy, 0, 0, .82f, .3f, .12f, .3f, .75f, .78f, .82f, 90); P(Cy, 0, 0, 1.3f, .06f, .45f, .06f, .85f, .87f, .9f, 90); P(Cy, 0, 0, -1f, .16f, .35f, .16f, .85f, .85f, .9f, 90); P(Cy, 0, 0, -1.35f, .6f, .05f, .6f, 1f, 1f, 1f, 90); P(Cy, 0, 0, -.76f, .8f, .05f, .8f, 1f, 1f, 1f, 90);
                break;
            case "golge":
                P(Cy, 0, 0, 0, 5f, .012f, 5f, .06f, .03f, .08f);
                break;
            case "donersis":
                P(Cy, 0, 1.9f, 0, .12f, 2.1f, .12f, .75f, .78f, .82f); P(Cy, 0, .12f, 0, 1.9f, .12f, 1.9f, .6f, .62f, .66f);
                for (int i = 0; i < 9; i++) { float w = .85f + i * .1f; P(Cy, Mathf.Sin(i * 2f) * .06f, .5f + i * .32f, Mathf.Cos(i * 2f) * .06f, w, .17f, w, .5f + (i % 2) * .12f, .26f + (i % 2) * .08f, .12f, 3 * Mathf.Sin(i * 2), 0, 3 * Mathf.Cos(i * 3)); }
                P(Sp, 0, 3.75f, 0, .5f, .45f, .5f, .9f, .2f, .12f);
                break;
            case "muhur":
                P(Cy, 0, .3f, 0, 2.6f, .3f, 2.6f, .75f, .1f, .14f); P(Cy, 0, .06f, 0, 2.7f, .08f, 2.7f, 1f, .78f, .2f); P(Cy, 0, .66f, 0, 1.6f, .1f, 1.6f, 1f, .78f, .2f); P(Ca, 0, 1.4f, 0, .6f, .75f, .6f, .5f, .28f, .12f); P(Sp, 0, 2.2f, 0, .8f, .7f, .8f, 1f, .78f, .2f);
                for (int i = 0; i < 5; i++) { float a = i * 1.257f; P(Ca, Mathf.Sin(a) * .36f, 2.65f, Mathf.Cos(a) * .36f, .18f, .22f, .18f, 1f, .85f, .3f); }
                break;
            case "top":
                P(Sp, 0, 0, 0, .75f, .75f, .75f, 1f, .5f, .12f); P(Cy, 0, 0, 0, .765f, .012f, .765f, .12f, .08f, .06f); P(Cy, 0, 0, 0, .765f, .012f, .765f, .12f, .08f, .06f, 90); P(Cy, 0, 0, 0, .765f, .012f, .765f, .12f, .08f, .06f, 0, 0, 90);
                break;
            case "marakas":
                P(Ca, 0, -.12f, 0, .09f, .22f, .09f, .6f, .38f, .18f); P(Sp, 0, .28f, 0, .4f, .48f, .4f, .95f, .25f, .2f); P(Cy, 0, .28f, 0, .41f, .04f, .41f, 1f, .85f, .2f); P(Cy, 0, .38f, 0, .36f, .025f, .36f, .2f, .75f, .35f);
                break;
            case "durbun":
                P(Cy, 0, 0, -.2f, .16f, .2f, .16f, .5f, .3f, .12f, 90); P(Cy, 0, 0, .15f, .22f, .2f, .22f, .8f, .6f, .2f, 90); P(Cy, 0, 0, .36f, .28f, .04f, .28f, .95f, .8f, .3f, 90); P(Cy, 0, 0, .4f, .23f, .015f, .23f, .5f, .85f, 1f, 90);
                break;
            case "bicak":
                P(Ca, 0, -.1f, 0, .1f, .16f, .1f, .25f, .14f, .08f); P(Cu, 0, .4f, .04f, .03f, .8f, .18f, .85f, .88f, .92f); P(Sp, 0, .8f, .02f, .035f, .16f, .16f, .85f, .88f, .92f);
                break;
            case "gitar":
                P(Sp, 0, -.45f, 0, .62f, .5f, .14f, .85f, .1f, .14f); P(Sp, 0, -.05f, 0, .46f, .38f, .13f, .85f, .1f, .14f); P(Cy, 0, -.3f, .07f, .14f, .01f, .14f, .1f, .08f, .1f, 90);
                P(Cu, 0, .5f, .02f, .09f, .85f, .05f, .32f, .18f, .08f); P(Cu, 0, .98f, .02f, .15f, .18f, .06f, .1f, .08f, .1f);
                for (int i = 0; i < 3; i++) P(Cu, 0, -.4f + i * .12f, .08f, .2f, .025f, .02f, .85f, .85f, .9f);
                break;
            case "hoparlor":
                P(Cu, 0, 1f, 0, 1.3f, 2f, 1f, .1f, .1f, .12f); P(Cy, 0, .6f, .5f, .9f, .04f, .9f, .25f, .25f, .28f, 90); P(Cy, 0, .6f, .52f, .35f, .04f, .35f, .5f, .5f, .55f, 90);
                P(Cy, 0, 1.5f, .5f, .5f, .04f, .5f, .25f, .25f, .28f, 90); P(Cy, 0, 1.5f, .52f, .2f, .04f, .2f, .5f, .5f, .55f, 90); P(Cu, 0, 1.92f, .5f, .9f, .08f, .04f, .95f, .75f, .1f);
                break;
            case "futbol":
                P(Sp, 0, 0, 0, .75f, .75f, .75f, .97f, .97f, .97f);
                foreach (var d in new[] { new Vector3(0, 0, .34f), new Vector3(0, .34f, 0), new Vector3(.3f, -.1f, -.12f), new Vector3(-.3f, -.1f, -.12f), new Vector3(0, -.3f, .15f), new Vector3(0, .05f, -.34f) }) P(Sp, d.x, d.y, d.z, .22f, .22f, .22f, .08f, .08f, .1f);
                break;
            case "kale":
                P(Cu, -1.6f, 1f, 0, .12f, 2f, .12f, 1f, 1f, 1f); P(Cu, 1.6f, 1f, 0, .12f, 2f, .12f, 1f, 1f, 1f); P(Cu, 0, 2f, 0, 3.32f, .12f, .12f, 1f, 1f, 1f);
                for (int i = 0; i < 5; i++) P(Cu, -1.2f + i * .6f, 1f, -.7f, .02f, 2f, .02f, .85f, .85f, .85f); for (int i = 0; i < 3; i++) P(Cu, 0, .4f + i * .6f, -.7f, 3.2f, .02f, .02f, .85f, .85f, .85f);
                P(Cu, 0, 2f, -.35f, 3.2f, .02f, .7f, .85f, .85f, .85f);
                break;
            case "asa":
                P(Ca, 0, 0, 0, .08f, .9f, .08f, .45f, .26f, .12f); P(Sp, 0, .95f, 0, .3f, .3f, .3f, .4f, .9f, 1f); for (int i = 0; i < 3; i++) P(Ca, Mathf.Sin(i * 2.1f) * .14f, .8f, Mathf.Cos(i * 2.1f) * .14f, .05f, .14f, .05f, .45f, .26f, .12f, Mathf.Cos(i * 2.1f) * 30, 0, -Mathf.Sin(i * 2.1f) * 30);
                break;
            case "bulut":
                for (int i = 0; i < 7; i++) { float a = i * .9f; P(Sp, Mathf.Sin(a) * (.4f + i * .1f), Mathf.Cos(i * 1.7f) * .15f, Mathf.Cos(a) * .4f, .9f + (i % 3) * .2f, .6f, .8f, .28f, .26f, .34f); }
                P(Sp, 0, -.15f, 0, 1.6f, .5f, 1.2f, .22f, .2f, .27f);
                break;
            case "simsek":
                P(Cu, 0, 2.6f, 0, .14f, 1.4f, .14f, 1f, .97f, .5f, 0, 0, 18); P(Cu, .2f, 1.6f, 0, .14f, 1.2f, .14f, 1f, .97f, .5f, 0, 0, -22); P(Cu, 0, .6f, 0, .14f, 1.3f, .14f, 1f, .97f, .5f, 0, 0, 15);
                P(Cu, 0, 2.6f, 0, .3f, 1.4f, .06f, .6f, .85f, 1f, 0, 0, 18); P(Cu, .2f, 1.6f, 0, .3f, 1.2f, .06f, .6f, .85f, 1f, 0, 0, -22); P(Cu, 0, .6f, 0, .3f, 1.3f, .06f, .6f, .85f, 1f, 0, 0, 15);
                break;
            case "raket":
                P(Ca, 0, -.55f, 0, .1f, .42f, .1f, .12f, .1f, .12f); P(Cy, 0, .3f, 0, .7f, .04f, .9f, .9f, .35f, .1f, 90); P(Cy, 0, .3f, .01f, .6f, .02f, .8f, .95f, .95f, .85f, 90);
                for (int i = -2; i <= 2; i++) { P(Cu, i * .1f, .3f, .03f, .015f, .75f, .01f, .7f, .7f, .65f); P(Cu, 0, .3f + i * .13f, .03f, .55f, .015f, .01f, .7f, .7f, .65f); }
                break;
            case "tenistop":
                P(Sp, 0, 0, 0, .6f, .6f, .6f, .85f, 1f, .2f); P(Cy, 0, 0, 0, .61f, .015f, .61f, .97f, .97f, .97f, 30, 0, 0); P(Cy, 0, 0, 0, .61f, .015f, .61f, .97f, .97f, .97f, -30, 0, 0);
                break;
            case "file":
                for (int s = -1; s <= 1; s += 2) P(Cy, 3f * s, .55f, 0, .1f, .55f, .1f, .3f, .3f, .32f);
                P(Cu, 0, 1.08f, 0, 6f, .08f, .05f, .97f, .97f, .97f);
                for (int i = 0; i < 6; i++) P(Cu, 0, .2f + i * .16f, 0, 6f, .015f, .015f, .2f, .2f, .22f);
                for (int i = 0; i < 9; i++) P(Cu, -2.8f + i * .7f, .6f, 0, .015f, 1f, .015f, .2f, .2f, .22f);
                break;
            case "terlik":
                P(Cu, 0, 0, 0, .55f, .14f, 1.4f, .2f, .55f, .95f); P(Cu, 0, .22f, .25f, .62f, .3f, .45f, 1f, .85f, .2f); P(Sp, 0, .4f, .25f, .22f, .14f, .22f, 1f, .4f, .6f);
                break;
        }
    }
}
