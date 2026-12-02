using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Bir karenin duruşu: eller ve ayaklar gövdeye göre (ayak hizası 0), gövdenin kayması ve dönüşü.
public struct GesturePose { public Vector3 L, R, FL, FR, Off, Rot; public float Tall; }

/// Karakterlerin kameraya yaptığı hareket. Kimlik 1..40 = karakter (sırası+1), 41 ve sonrası ortak hareketler.
public static class Gestures
{
    public const int Roll = 41, Strut = 42, Panic = 43, Tumble = 44, Shock = 45, Blast = 46, Charge = 47, Point = 48, Last = 48;
    public const float Rate = 1.2f;
    public static readonly string[] Lines =
    {
        "Bu kafes ikimize dar, ortak.", "Acı benim göbek adım!", "Potaya değil, kafana!", "Emret komutanım!", "Altın benden, dayak senden.", "Mmmuah! Tam kıvamında dayak.",
        "İniş tamam. Dayak başlasın.", "VALHALLAAAA!", "Beni görmedin. Ama ben gördüm.", "Ganimet nerde ganimet?", "Bas bas baaas!", "Sıradaki hasta!",
        "Yer yerinden oynayacak.", "Terliğimi çıkarttırma bana!", "Acılı mı olsun, acısız mı?", "Diz çökün köftehorlar!",
        "Sesi sonuna kadar açın!", "Topu bana at, gerisi kolay.", "Sarımsak kokusu... ve şimşek!", "Servis bende, sayı da!", "Hık! Hangi biriniz... hık... dövüşecek?", "Bana yaklaşma... sonra söylemedi deme!", "Beğenmeyi ve abone olmayı unutma!",
    };

    static float E(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Bump(float a, float b, float t) => t < a || t > b ? 0f : Mathf.Sin((t - a) / (b - a) * Mathf.PI);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GesturePose Eval(int id, float t)
    {
        var p = new GesturePose { L = V(-.5f, 1f, .42f), R = V(.5f, 1f, .42f), FL = V(-.24f, .14f, .04f), FR = V(.24f, .14f, .04f), Tall = 1f };
        float s;
        switch (id)
        {
            case 1: // kovboy: kement, sonra iki tabanca
                if (t < .6f) { p.R = V(.4f + Mathf.Cos(t * 22f) * .55f, 2.25f, Mathf.Sin(t * 22f) * .55f); p.L = V(-.45f, .75f, .2f); p.Rot.z = Mathf.Sin(t * 11f) * 7f; }
                else
                {
                    float k = Bump(.8f, .95f, t) + Bump(1.05f, 1.2f, t) + Bump(1.3f, 1.45f, t);
                    p.L = V(-.5f, .85f + k * .2f, 1f - k * .3f); p.R = V(.5f, .85f + k * .2f, 1f - k * .3f);
                    p.Rot.x = -12f * k; p.Off.z = -.12f * k; p.FL.x = -.42f; p.FR.x = .42f; p.Off.y = -.06f;
                }
                break;
            case 2: // marakas dansı
                s = Mathf.Sin(t * 15f);
                p.L = V(-.65f, 1.35f + s * .4f, .5f); p.R = V(.65f, 1.35f - s * .4f, .5f);
                p.Off.y = Mathf.Abs(Mathf.Sin(t * 7.5f)) * .28f; p.Rot = V(0, Mathf.Sin(t * 7.5f) * 28f, Mathf.Sin(t * 7.5f) * 12f);
                if (t > 1.2f) { p.L = V(-.8f, 2.1f, .3f); p.R = V(.8f, 2.1f, .3f); p.Rot = V(-10, 0, 0); }
                break;
            case 3: // top sektir, parmakta çevir, kameraya fırlat
                if (t < .7f) { p.R = V(.6f, .75f + .4f * Mathf.Abs(Mathf.Cos(t * 9f)), .5f); p.Off.y = -.1f; p.L = V(-.7f, .9f, .4f); p.Rot.z = -8f; }
                else if (t < 1.2f) { p.R = V(.5f, 1.95f, .4f); p.L = V(-.45f, .75f, .2f); p.Rot.z = 6f; }
                else { p.R = V(.15f, 1.5f, 1.4f); p.Rot.x = 18f; p.FR = V(.24f, .5f, -.5f); }
                break;
            case 4: // asker: topuk vur, selam, "seni seçtim"
                p.L = V(-.42f, .7f, .05f); p.R = V(.42f, .7f, .05f); p.Tall = 1.06f;
                if (t > .15f && t < .4f) p.FR = V(.24f, .65f, .35f);
                if (t > .4f && t < 1.05f) { p.R = V(.3f, 1.55f, .5f); p.Rot.x = -5f; }
                if (t >= 1.05f) { p.R = V(.5f, .95f, 1.1f); p.Rot.x = 8f; }
                break;
            case 5: // bey: zarif selam, altın saç
                s = Bump(0f, .8f, t);
                p.Rot.x = 38f * s; p.R = V(.4f - s * .6f, .85f, .75f); p.L = V(-.6f, 1f, -.3f); p.FL = V(-.3f, .14f, -.3f * s);
                if (t > .8f) { float q = Mathf.Abs(Mathf.Sin(t * 8f)); p.R = V(.75f, 1.2f + q * .9f, .6f); p.L = V(-.75f, 1.2f + (1f - q) * .9f, .6f); p.Rot.x = -6f; }
                break;
            case 6: // aşçı: tavayı hoplat, parmak öp
                if (t < .75f) { float k = Bump(.2f, .45f, t); p.R = V(.5f, .95f + k * .65f, .85f); p.L = V(-.45f, .75f, .2f); p.Off.y = k * .12f; }
                else { float k = E(.95f, 1.2f, t); p.R = V(.5f, .95f, .85f); p.L = Vector3.Lerp(V(-.06f, 1.08f, .62f), V(-.65f, 1.5f, 1.1f), k); p.Rot = V(-8f * k, 0, 5f); }
                break;
            case 7: // astronot: süzülerek takla, el salla
                p.Off.y = .2f + Mathf.Sin(t * 3.4f) * .12f; p.Rot = V(E(.35f, 1.05f, t) * 360f, 0, Mathf.Sin(t * 2.5f) * 12f);
                if (t > .35f && t < 1.05f) p.Off.y += Bump(.35f, 1.05f, t) * .55f;
                p.L = V(-.9f, 1.2f, .3f); p.R = V(.75f + Mathf.Sin(t * 13f) * .22f, 1.8f, .4f); p.FL = V(-.35f, .25f, -.2f); p.FR = V(.4f, .4f, .1f);
                break;
            case 8: // viking: göğüs döv, kükre
                if (t < .75f) { s = Mathf.Sin(t * 24f); p.L = V(-.12f, 1.05f, .5f + Mathf.Max(0, s) * .4f); p.R = V(.12f, 1.05f, .5f + Mathf.Max(0, -s) * .4f); p.Rot.z = s * 6f; p.FL.x = -.4f; p.FR.x = .4f; }
                else { p.L = V(-1.05f, 1.75f, .2f); p.R = V(1.05f, 1.75f, .2f); p.Rot = V(20f + Mathf.Sin(t * 70f) * 2f, Mathf.Sin(t * 63f) * 2f, 0); p.Off = V(Mathf.Sin(t * 80f) * .02f, 0, .3f); p.FL = V(-.5f, .14f, .2f); p.FR = V(.5f, .14f, .2f); }
                break;
            case 9: // ninja: fırıl dön, mühür yap
                p.Rot.y = E(0, .5f, t) * 720f;
                if (t < .5f) { p.L = V(-1f, 1.1f, 0); p.R = V(1f, 1.1f, 0); }
                else { p.L = V(-.07f, .78f, .62f); p.R = V(.07f, .95f, .62f); p.FL = V(-.3f, .65f, .25f); p.Rot.z = -5f; }
                if (t > 1.15f) { p.L = V(-.9f, 1.6f, -.3f); p.R = V(.6f, .9f, .9f); p.FL = V(-.6f, .14f, .5f); p.FR = V(.3f, .14f, -.5f); p.Off.y = -.22f; p.Rot.z = 0; }
                break;
            case 10: // korsan: dürbün, kanca
                if (t < .95f) { p.L = V(-.1f, 1.25f, .95f); p.R = V(.1f, 1.28f, .7f); p.Rot = V(8f, Mathf.Sin(t * 6.6f) * 34f, 0); }
                else { p.R = V(.65f, 2f, .35f); p.L = V(-.45f, .75f, .2f); p.Rot.z = 9f; p.FL = V(-.25f, .55f, .45f); p.Off.y = Mathf.Abs(Mathf.Sin(t * 9f)) * .1f; }
                break;
            case 11: // DJ: kafa üstü dönüş, disko pozu
                if (t < 1f) { p.Rot = V(0, t * 1050f, 180f * E(0, .12f, t)); p.Off.y = 2f * E(0, .12f, t); p.FL = V(-.8f, .35f, .25f); p.FR = V(.8f, .35f, -.25f); p.L = V(-.5f, 1.8f, .3f); p.R = V(.5f, 1.8f, .3f); }
                else { bool up = Mathf.Repeat(t, .5f) < .25f; p.R = up ? V(.85f, 2.1f, .3f) : V(-.4f, .6f, .6f); p.L = V(-.5f, .75f, .2f); p.Rot.z = up ? -12f : 10f; p.FL.x = -.45f; }
                break;
            case 12: // doktor: elektroşoku sürt, kendine bas
                if (t < .65f) { s = Mathf.Sin(t * 28f) * .12f; p.L = V(-.2f, 1f + s, .85f); p.R = V(.2f, 1f - s, .85f); }
                else if (t < 1.1f) { p.L = V(-.18f, 1f, .45f); p.R = V(.18f, 1f, .45f); p.Off = V(Mathf.Sin(t * 90f) * .05f, Bump(.65f, 1.1f, t) * .7f, 0); p.Rot.z = Mathf.Sin(t * 75f) * 9f; p.FL = V(-.6f, .4f, 0); p.FR = V(.6f, .4f, 0); }
                else { p.R = V(.6f, 1.1f, .85f); p.L = V(-.6f, 1.1f, .85f); p.Rot.x = 8f; }
                break;
            case 13: // sumo: iki tokat gibi ayak, çömel, avuç içi
                p.L = V(-.5f, .7f, .5f); p.R = V(.5f, .7f, .5f); p.FL.x = -.45f; p.FR.x = .45f;
                { float a = Bump(0f, .42f, t), b = Bump(.45f, .87f, t); p.FL += V(-.5f, .75f, 0) * a; p.Rot.z = -20f * a + 20f * b; p.FR += V(.5f, .75f, 0) * b; p.Off.y = -.1f + (a + b) * .12f; }
                if (t > .87f) { p.Off.y = -.2f; s = Mathf.Sin(t * 20f); p.L = V(-.55f, .85f, .75f + s * .35f); p.R = V(.55f, .85f, .75f - s * .35f); p.Rot.z = 0; p.Rot.x = 8f; }
                break;
            case 14: // teyze: parmak salla, terliği fırlat
                p.L = V(-.5f, .75f, .2f); p.Rot.z = Mathf.Sin(t * 9f) * 6f; p.R = V(.35f + Mathf.Sin(t * 18f) * .18f, 1.5f, .75f);
                if (t > .75f && t < 1.05f) { p.R = V(.65f, 1.95f, -.5f); p.Rot = V(-16f, 18f, 0); }
                if (t >= 1.05f) { p.R = V(.1f, 1.25f, 1.4f); p.Rot = V(20f, -15f, 0); p.FR = V(.24f, .4f, -.5f); }
                break;
            case 15: // dönerci: çift bıçak, buyur
                if (t < .95f) { float a = Mathf.Repeat(t * 4.2f, 1f), b = Mathf.Repeat(t * 4.2f + .5f, 1f); p.R = V(.35f, 1.8f - a * 1.2f, .85f); p.L = V(-.35f, 1.8f - b * 1.2f, .85f); p.Off.y = Mathf.Abs(Mathf.Sin(t * 13f)) * .06f; }
                else { p.R = V(.35f, 1.1f, 1.15f); p.L = V(-.45f, .85f, -.2f); p.Rot.x = 14f * E(.95f, 1.15f, t); }
                break;
            case 16: // kral: taht, asil el sallama, aşağı parmak
                p.Off = V(0, .32f, -.1f); p.FL = V(-.25f, .25f, .7f); p.FR = V(.25f, .25f, .7f); p.L = V(-.7f, .85f, .3f);
                p.R = t < 1.1f ? V(.75f + Mathf.Sin(t * 8f) * .18f, 1.75f, .4f) : V(.55f, .8f, 1f);
                p.Rot.z = t < 1.1f ? Mathf.Sin(t * 4f) * 4f : 0f;
                break;
            case 17: // rockçı: hava gitarı, sonra şeytan boynuzu
                if (t < 1.05f) { float st = Mathf.Sin(t * 22f); p.L = V(-.55f, 1.25f, .75f); p.R = V(.2f, .95f + st * .18f, .55f); p.Rot = V(-8f, 0, st * 4f); p.Off.y = Mathf.Abs(Mathf.Sin(t * 11f)) * .08f; }
                else { p.R = V(.5f, 2f, .45f); p.L = V(-.5f, 2f, .45f); p.Rot.x = -14f; }
                break;
            case 18: // futbolcu: ayakla top sektir, sonra kameraya şut
                if (t < .95f) { p.FR = V(.24f, .14f + Bump(0f, .3f, Mathf.Repeat(t, .32f)) * .45f, .3f); p.L = V(-.6f, .9f, .2f); p.R = V(.6f, .9f, .2f); }
                else { p.FR = V(.24f, .7f * E(.95f, 1.1f, t), .9f * E(.95f, 1.1f, t)); p.Rot.x = -12f; p.R = V(.75f, 1.4f, -.2f); p.L = V(-.75f, 1.4f, .3f); }
                break;
            case 19: // büyücü: asayı salla, iki el havaya, büyü
                p.R = V(.55f, 1.3f + Mathf.Sin(t * 6f) * .35f, .5f); p.L = t < 1f ? V(-.45f, 1.1f, .6f) : V(-.55f, 1.9f, .5f);
                p.Rot.z = Mathf.Sin(t * 3f) * 5f; p.Off.y = t > 1f ? Mathf.Sin((t - 1f) * 9f) * .05f + .08f : 0f;
                break;
            case 20: // tenisçi: topu havaya at, raketle servis
                if (t < .95f) { p.L = V(-.35f, 1.1f + E(.2f, .7f, t) * 1.1f, .4f); p.R = V(.7f, 1.6f, -.5f); p.Rot = V(-6f, 20f, 0); }
                else { float q = E(.95f, 1.15f, t); p.R = V(.7f - q * 1f, 1.6f - q * .7f, -.5f + q * 1.4f); p.L = V(-.6f, .9f, .1f); p.Rot = V(14f * q, -20f * q, 0); p.FR = V(.24f, .14f + q * .25f, -.3f); }
                break;
            case Roll: // top gibi yuvarlan (gövde merkezinden)
            {
                float a = t * 620f; p.Rot.x = a;
                Vector3 c = V(0, 1.0f, 0); p.Off = c * .75f - Quaternion.Euler(a, 0, 0) * c;
                p.L = V(-.3f, 1.2f, .5f); p.R = V(.3f, 1.2f, .5f); p.FL = V(-.2f, .6f, .5f); p.FR = V(.2f, .6f, .5f);
                break;
            }
            case Strut: // kasıla kasıla yürü
                s = Mathf.Sin(t * 7f);
                p.L = V(-.75f, .85f, .15f + s * .4f); p.R = V(.75f, .85f, .15f - s * .4f); p.Rot = V(-6f, s * 14f, s * 9f);
                p.FL = V(-.26f, .14f + Mathf.Max(0, s) * .35f, s * .3f); p.FR = V(.26f, .14f + Mathf.Max(0, -s) * .35f, -s * .3f); p.Off.y = Mathf.Abs(s) * .08f;
                break;
            case Panic:
                s = Mathf.Sin(t * 26f);
                p.L = V(-.6f + s * .2f, 2f, .2f + s * .25f); p.R = V(.6f + s * .2f, 2f, .2f - s * .25f); p.FL = V(-.26f, .14f + Mathf.Max(0, s) * .4f, s * .35f); p.FR = V(.26f, .14f + Mathf.Max(0, -s) * .4f, -s * .35f); p.Rot.z = s * 8f;
                break;
            case Tumble:
            {
                var q = Quaternion.Euler(t * 620f, t * 260f, 0); Vector3 c = V(0, 1f, 0);
                p.Rot = V(t * 620f, t * 260f, 0); p.Off = c - q * c;
                p.L = V(-1f, 1.5f, .1f); p.R = V(1f, 1.5f, .1f); p.FL = V(-.6f, .3f, .1f); p.FR = V(.6f, .3f, .1f);
                break;
            }
            case Shock:
                p.L = V(-1f, 1.2f + Mathf.Sin(t * 70f) * .12f, 0); p.R = V(1f, 1.2f + Mathf.Sin(t * 81f) * .12f, 0); p.Off.x = Mathf.Sin(t * 90f) * .05f; p.Rot.z = Mathf.Sin(t * 60f) * 5f; p.FL.x = -.5f; p.FR.x = .5f;
                break;
            case Blast:
                p.L = V(-.8f, 1f, -.4f); p.R = V(.8f, 1f, -.4f); p.Rot.x = 16f + Mathf.Sin(t * 60f) * 2f; p.FL = V(-.4f, .14f, .3f); p.FR = V(.4f, .14f, -.3f);
                break;
            case Charge:
            {
                float k = E(.38f, .5f, t); s = Mathf.Sin(t * 75f) * .03f;
                p.L = Vector3.Lerp(V(-.2f + s, .8f, .55f), V(-1f, 1.9f, .15f), k); p.R = Vector3.Lerp(V(.2f - s, .8f, .55f), V(1f, 1.9f, .15f), k);
                p.Off = V(s, Mathf.Lerp(-.18f, .12f, k), 0); p.Rot.x = Mathf.Lerp(16f, -12f, k); p.Tall = Mathf.Lerp(.88f, 1.1f, k); p.FL.x = -.45f; p.FR.x = .45f;
                break;
            }
            case Point:
                p.R = V(.2f, 1.35f, 1.4f); p.L = V(-.5f, .75f, .2f); p.Rot.x = 6f; p.FL = V(-.3f, .14f, .25f);
                break;
        }
        return p;
    }
}

public partial class Fighter
{
    /// Giriş sahnesinde oyuncu değil yönetmen oynatır.
    public bool Staged { get; private set; }
    public int Gesture { get; private set; }
    Vector3 stageVel;
    public Transform Hand(int i) => visual.End(i);

    public void Stage()
    {
        Staged = true; Gesture = 0; stageVel = Vector3.zero;
        if (!Body.isKinematic) Body.linearVelocity = Vector3.zero;
        Body.interpolation = RigidbodyInterpolation.None;
        Body.isKinematic = true;
        HideOnStage();
    }
    public void HideOnStage() { DropProp(); Pose = SigPose.Yok; Gesture = 0; stageVel = Vector3.zero; transform.localScale = Vector3.one; At(new Vector3(0, 60f + Side * 4f, 0), transform.rotation); }
    public void At(Vector3 p, Quaternion r) { transform.SetPositionAndRotation(p, r); Body.position = p; Body.rotation = r; }
    public void Act(int gesture) => Gesture = gesture;
    public void StageLook(SigPose p, Vector3 vel) { Pose = p; stageVel = vel; }
    public SigProp StageProp(string kind, Vector3 off, float size = 1f, Transform on = null)
    {
        DropProp();
        return prop = SigProp.Make(kind, on != null ? on : transform, off, match.ArenaRoot, size);
    }
    public bool HasProp => prop != null;
    public void StageDrop() => DropProp();
    public void Unstage()
    {
        if (!Staged) return;
        Staged = false; Gesture = 0; stageVel = Vector3.zero;
        Body.isKinematic = false;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
    }
}

/// Maç öncesi kısa giriş filmi. Takımda takımca, Herkes Tek'te birer birer.
public class IntroShow
{
    readonly MatchManager m;
    readonly List<Vector3> homes = new List<Vector3>(); readonly List<Quaternion> rots = new List<Quaternion>();
    readonly List<SigProp> thrown = new List<SigProp>();
    Vector3 camPos, look; float fov = 38f, roll;
    float shake;
    static readonly Quaternion Front = Quaternion.Euler(0, 180, 0);
    public IntroShow(MatchManager match) { m = match; }

    public void Begin()
    {
        foreach (var f in m.Fighters) { homes.Add(f.transform.position); rots.Add(f.transform.rotation); f.Stage(); }
        Cam(new Vector3(0, 1.6f, -6f), new Vector3(0, 1.2f, 3f), 46f);
        m.IntroCard = -1;
    }

    public void End()
    {
        Clear();
        for (int i = 0; i < m.Fighters.Count; i++)
        {
            var f = m.Fighters[i];
            if (f == null) continue;
            f.Unstage();
            f.ResetFor(homes[i], rots[i], m.Twist);
        }
        m.IntroCard = -1;
    }

    void Cam(Vector3 p, Vector3 l, float fv, float rl = 0f)
    {
        camPos = p; look = l; fov = fv; roll = rl;
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.6f);
        m.IntroPos = p + Random.insideUnitSphere * shake * .22f; m.IntroLook = l; m.IntroFov = fv;
        m.IntroRot = Quaternion.LookRotation(l - p) * Quaternion.Euler(0, 0, rl);
    }
    void Boom(float a) => shake = Mathf.Max(shake, a);

    static float Ease(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u); }

    // ---- Film ----
    public IEnumerator Run()
    {
        Crowd.Excitement = 1.2f;
        if (m.TeamMode) { yield return Team(0); yield return Team(1); }
        else
        {
            float gest = m.Fighters.Count > 5 ? 1.4f : 1.7f;
            foreach (var f in m.Fighters) yield return Solo(f, gest);
        }
        yield return FaceOff();
    }

    IEnumerator Solo(Fighter f, float gest)
    {
        Clear(); m.IntroCard = -1;
        foreach (var o in m.Fighters) o.HideOnStage();
        int k = KitOf(f);
        Vector3 from = new Vector3(0, .95f, m.ArenaHalf - 1.7f), to = new Vector3(0, .95f, -.6f);
        Smoke(from, f.SideColor);
        float dur = .85f, sd = (f.Side % 2 == 0 ? 1f : -1f);
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            float u = t / dur;
            Enter(f, k, from, to, u, dur);
            Cam(Vector3.Lerp(new Vector3(sd * 2.4f, .5f, -5.6f), new Vector3(sd * 1.1f, .8f, -4.9f), u), new Vector3(0, 1.15f, Mathf.Lerp(3f, -.6f, Ease(u))), 44f, sd * 5f);
            yield return null;
        }
        yield return Show(f, k, to, gest, sd, m.Fighters.IndexOf(f));
    }

    /// Kameraya hareket: yakın plan, isim kartı, ezgi.
    IEnumerator Show(Fighter f, int k, Vector3 at, float secs, float sd, int card)
    {
        Clear();
        Arrive(f, k, at);
        m.IntroCard = card;
        Sfx.Jingle(k, at);
        Crowd.Excitement = 1.3f;
        f.Act(k + 1);
        SetProps(f, k);
        float prev = 0f;
        for (float t = 0; t < secs; t += Time.deltaTime)
        {
            float g = t * Gestures.Rate;
            Cue(f, k, at, prev, g); prev = g;
            float u = t / secs;
            Vector3 c = new Vector3(at.x, 0, at.z);
            Cam(c + Vector3.Lerp(new Vector3(sd * .9f - .55f, 1.3f, -5f), new Vector3(sd * -.35f - .55f, 1.1f, -4.3f), Ease(u)), c + new Vector3(-.55f, .95f, 0), 38f, Mathf.Lerp(sd * 4f, 0, Ease(u * 2f)));
            yield return null;
        }
    }

    IEnumerator Team(int team)
    {
        var list = new List<Fighter>();
        foreach (var o in m.Fighters) { o.HideOnStage(); if (o.Team == team) list.Add(o); }
        int n = list.Count;
        if (n == 0) yield break;
        Color col = MatchManager.TeamColors[team];
        var to = new Vector3[n];
        for (int i = 0; i < n; i++) to[i] = new Vector3((i - (n - 1) * .5f) * 1.9f, .95f, -.4f - (i % 2) * .35f);
        Smoke(new Vector3(0, .95f, m.ArenaHalf - 1.7f), col);
        Sfx.Play(Sfx.Kind.Bell, Vector3.zero);
        m.IntroCard = 20 + team;
        float dur = 1.7f;
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Clamp01((t - i * .09f) / (dur - .4f));
                Enter(list[i], KitOf(list[i]), new Vector3(to[i].x * .45f, .95f, m.ArenaHalf - 1.7f), to[i], u, dur - .4f);
            }
            float q = t / dur;
            Cam(Vector3.Lerp(new Vector3(team == 0 ? -2.2f : 2.2f, .45f, -5.3f), new Vector3(0, .75f, -6.2f), Ease(q)), new Vector3(0, 1.4f, Mathf.Lerp(2.5f, -.4f, Ease(q))), 47f, (team == 0 ? -4f : 4f) * (1f - q));
            yield return null;
        }
        for (int i = 0; i < n; i++) Arrive(list[i], KitOf(list[i]), to[i]);
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++) if (j != i) { list[j].Act(0); list[j].StageDrop(); }
            yield return Show(list[i], KitOf(list[i]), to[i], 1.35f, i % 2 == 0 ? 1f : -1f, m.Fighters.IndexOf(list[i]));
        }
        // Hep birlikte poz
        Clear();
        m.IntroCard = 20 + team;
        Sfx.Play(Sfx.Kind.Heavy, Vector3.zero); Boom(.8f); Crowd.Excitement = 2f;
        for (int i = 0; i < n; i++) { list[i].Act(0); list[i].StageDrop(); }
        yield return null;
        for (int i = 0; i < n; i++) { list[i].Act(KitOf(list[i]) + 1); SetProps(list[i], KitOf(list[i])); Fx.Ring(to[i] + Vector3.down * .8f, 3f, col); for (int c = 0; c < 6; c++) Fx.Puff(to[i] + Vector3.up * 1.2f + Random.insideUnitSphere, c % 2 == 0 ? col : Color.white, 1, .35f, 4f); }
        for (float t = 0; t < 1.1f; t += Time.deltaTime)
        {
            float u = t / 1.1f;
            Cam(Vector3.Lerp(new Vector3(0, .6f, -5.6f), new Vector3(0, .8f, -6.4f), Ease(u)), new Vector3(0, 1.4f, -.4f), 47f);
            yield return null;
        }
    }

    /// Herkes yerini alır, kamera önlerinden süzülür.
    IEnumerator FaceOff()
    {
        Clear();
        m.IntroCard = 30;
        for (int i = 0; i < m.Fighters.Count; i++) { var f = m.Fighters[i]; f.HideOnStage(); f.At(homes[i], rots[i]); Fx.Dust(homes[i] + Vector3.down * .8f, 5, .8f); f.Act(0); }
        Sfx.Play(Sfx.Kind.Heavy, Vector3.zero); Boom(.7f); Crowd.Excitement = 2f;
        for (float t = 0; t < 1.5f; t += Time.deltaTime)
        {
            float u = t / 1.5f;
            Cam(Vector3.Lerp(m.TeamMode ? new Vector3(-3.2f, 1.5f, -6.8f) : new Vector3(-3.6f, 6.2f, -9.5f), m.TeamMode ? new Vector3(3.2f, 2.6f, -7.2f) : new Vector3(3.6f, 5.2f, -9.5f), u), new Vector3(0, m.TeamMode ? .9f : .2f, 0), m.TeamMode ? 52f : 50f, Mathf.Lerp(-4f, 4f, u));
            yield return null;
        }
    }

    static int KitOf(Fighter f) => System.Array.IndexOf(CharacterKit.All, f.Kit);

    void Smoke(Vector3 p, Color c)
    {
        Sfx.Play(Sfx.Kind.Whoosh, p, 1f, .6f);
        Fx.Puff(p, new Color(1, 1, 1, .8f), 14, 2.2f, 2.2f); Fx.Puff(p, c, 10, 1.6f, 3f);
    }

    /// Her karakterin sahneye geliş biçimi; u 0..1.
    void Enter(Fighter f, int k, Vector3 a, Vector3 b, float u, float dur)
    {
        Vector3 p = Vector3.Lerp(a, b, u), vel = u < 1f && u > 0f ? (b - a) / dur : Vector3.zero;
        Quaternion r = Front; var pose = SigPose.Yok;
        if (u <= 0f) { f.HideOnStage(); return; }
        switch (k)
        {
            case 0: case 3: case 4:
                pose = SigPose.Binis;
                if (!f.HasProp) { var sp = f.StageProp(k == 0 ? "boga" : k == 3 ? "tank" : "deve", new Vector3(0, -.9f, 0), 1.05f); if (k == 4) sp.Bob = .35f; }
                if (Random.value < .5f) Fx.Dust(p + Vector3.down * .85f, 2, .8f);
                break;
            case 6: p.y += (1f - Ease(u)) * 4.5f; pose = SigPose.Ucus; if (Random.value < .6f) Fx.Puff(p + Vector3.down * .9f, new Color(.6f, .9f, 1f, .8f), 1, .7f, 1.5f); break;
            case 7: case 9: // çatıdan atlama / halatla savrulma
                p = Vector3.Lerp(new Vector3(k == 9 ? b.x - 5f : b.x, b.y, b.z + (k == 9 ? 1f : 4f)), b, u);
                p.y += k == 9 ? Mathf.Cos(u * Mathf.PI * .5f) * 3f : Mathf.Sin(Mathf.Lerp(.35f, 1f, u) * Mathf.PI) * 4f;
                pose = SigPose.Ucus; vel = Vector3.zero;
                break;
            case 8: // ninja: dumandan dumana
            {
                int hop = Mathf.Min(3, (int)(u * 3.2f)); float[] xs = { -1.8f, 1.8f, -.9f, 0f };
                Vector3 q = Vector3.Lerp(a, b, hop / 3f) + Vector3.right * xs[hop]; q.y = b.y;
                if ((q - f.transform.position).sqrMagnitude > .5f) { Fx.Puff(q, new Color(.25f, .25f, .35f, .9f), 8, 1.3f, 1.6f); Sfx.Play(Sfx.Kind.Pop, q); }
                p = q; vel = Vector3.zero; pose = SigPose.Tut;
                break;
            }
            case 10: r = Quaternion.identity; f.Act(0); break; // ay yürüyüşü: sırtı dönük kayar
            case 12: f.Act(Gestures.Roll); vel = Vector3.zero; if (Random.value < .5f) Fx.Dust(p + Vector3.down * .85f, 2, .9f); break;
            case 15: // taht gökten iner
                p = b + Vector3.up * (1f - u * u) * 7f; pose = SigPose.Otur; vel = Vector3.zero;
                if (!f.HasProp) f.StageProp("taht", new Vector3(0, -.95f, -.15f), 1f);
                break;
            case 2: p.y += Mathf.Abs(Mathf.Sin(u * 9f)) * .5f; break;
            default: f.Act(Gestures.Strut); vel = Vector3.zero; break;
        }
        f.StageLook(pose, vel);
        f.At(p, r);
    }

    void Arrive(Fighter f, int k, Vector3 at)
    {
        if (k != 15) f.StageDrop();
        f.StageLook(SigPose.Yok, Vector3.zero);
        if ((f.transform.position - at).sqrMagnitude > .001f || f.Gesture == 0 || f.Gesture > CharacterKit.Count) f.At(at, Front);
        if (k == 7 || k == 15 || k == 12) { Boom(.7f); Fx.Ring(at + Vector3.down * .8f, 4f, f.SideColor); Fx.Dust(at + Vector3.down * .85f, 12, 1.2f); Sfx.Play(Sfx.Kind.Heavy, at); }
        else Fx.Dust(at + Vector3.down * .85f, 5, .8f);
    }

    void SetProps(Fighter f, int k)
    {
        switch (k)
        {
            case 1: f.StageProp("marakas", new Vector3(0, .4f, .1f), .9f, f.Hand(1)); Extra("marakas", f.Hand(0), new Vector3(0, .4f, .1f), .9f); break;
            case 2: f.StageProp("top", new Vector3(0, -.8f, 0), .75f, f.Hand(1)); break;
            case 5: f.StageProp("tava", new Vector3(1.5f, .1f, .2f), .5f, f.Hand(1)).Turn = Quaternion.Euler(-40, 0, 0) * Quaternion.Euler(0, 90, 0); break;
            case 9: f.StageProp("durbun", new Vector3(0, .1f, .2f), 1f, f.Hand(0)); break;
            case 10: f.StageProp("disko", new Vector3(0, 2.1f, .3f), .8f).Spin = 200f; break;
            case 11: f.StageProp("sok", new Vector3(0, .1f, .95f), .8f); break;
            case 13: f.StageProp("terlik", new Vector3(0, .3f, .2f), .6f, f.Hand(1)); break;
            case 14: f.StageProp("bicak", new Vector3(0, .3f, .2f), .9f, f.Hand(1)).Turn = Quaternion.Euler(25, 90, 0); Extra("bicak", f.Hand(0), new Vector3(0, .3f, .2f), .9f).Turn = Quaternion.Euler(25, 90, 0); break;
            case 15: if (!f.HasProp) f.StageProp("taht", new Vector3(0, -.95f, -.15f), 1f); break;
            case 16: f.StageProp("gitar", new Vector3(0, .1f, .3f), .8f, f.Hand(1)).Turn = Quaternion.Euler(0, 0, -60); break;
            case 17: f.StageProp("futbol", new Vector3(0, -.6f, .2f), .55f, f.Hand(1)); break;
            case 18: f.StageProp("asa", new Vector3(0, .2f, .15f), .9f, f.Hand(1)); break;
            case 19: f.StageProp("raket", new Vector3(0, .5f, .1f), .8f, f.Hand(1)); break;
        }
    }
    SigProp Extra(string kind, Transform on, Vector3 off, float size) { var p = SigProp.Make(kind, on, off, m.ArenaRoot, size); thrown.Add(p); return p; }
    void Clear() { foreach (var p in thrown) if (p != null) p.Closing = true; thrown.Clear(); }

    /// Harekete denk gelen efekt, ses ve sarsıntılar.
    void Cue(Fighter f, int k, Vector3 at, float a, float b)
    {
        bool On(float t) => a < t && b >= t;
        bool Every(float s, float from, float to) => b >= from && b <= to && Mathf.FloorToInt(a / s) != Mathf.FloorToInt(b / s);
        Vector3 R = f.Hand(1).position, L = f.Hand(0).position, body = at + Vector3.up * .2f;
        Vector3 lens = camPos + (look - camPos).normalized * .9f;
        switch (k)
        {
            case 0: if (On(.85f) || On(1.1f) || On(1.35f)) { Sfx.Play(Sfx.Kind.Pop, R, 1f, .8f); Fx.Puff(R, new Color(1f, .8f, .3f), 4, .5f, 1.6f); Fx.Puff(L, Color.white, 4, .5f, 1.6f); Boom(.25f); } break;
            case 1: if (Every(.16f, 0, 1.9f)) { Sfx.Play(Sfx.Kind.Squeak, R, .5f, 1.5f); Fx.Puff(body + Vector3.up, Color.HSVToRGB(Random.value, .8f, 1f), 3, .3f, 4f); } break;
            case 2:
                if (Every(.35f, 0, .7f)) { Sfx.Play(Sfx.Kind.Boing, R); Fx.Dust(at + Vector3.down * .85f, 3, .5f); }
                if (On(.75f)) { f.StageProp("top", new Vector3(0, 1.1f, 0), .75f, f.Hand(1)).Spin = 900f; Sfx.Play(Sfx.Kind.Ding, R); }
                if (On(1.25f)) Throw(f, "top", R, lens, .75f);
                if (On(1.42f)) Splat();
                break;
            case 3: if (On(.42f)) { Boom(.4f); Sfx.Play(Sfx.Kind.Kick, at); Fx.Dust(at + Vector3.down * .85f, 8, .9f); } if (On(1.08f)) { Sfx.Play(Sfx.Kind.Whoosh, at); Boom(.2f); } break;
            case 4: if (Every(.12f, .8f, 1.9f)) { Sfx.Play(Sfx.Kind.Ding, R, .4f, 1.2f + Random.value * .4f); Fx.Puff(R, new Color(1f, .82f, .15f), 4, .28f, 4.5f); Fx.Puff(L, new Color(1f, .9f, .4f), 3, .22f, 4.5f); } break;
            case 5:
                if (On(.25f)) { Sfx.Play(Sfx.Kind.Boing, R); Fx.Puff(R + Vector3.up * .4f, new Color(1f, .55f, .1f), 8, .8f, 2.5f); }
                if (On(1f)) { Sfx.Play(Sfx.Kind.Pop, L); for (int i = 0; i < 4; i++) Fx.Puff(L, new Color(1f, .35f, .55f), 2, .35f, 2.2f); }
                break;
            case 6: if (Every(.1f, 0, 1.9f)) Fx.Puff(f.transform.position + Vector3.down * .4f, new Color(.6f, .9f, 1f, .8f), 1, .6f, 1.3f); break;
            case 7: if (Every(.13f, 0, .7f)) Sfx.Play(Sfx.Kind.Punch, at, .6f, .7f); if (On(.78f)) { Boom(1f); Sfx.Play(Sfx.Kind.Heavy, at, 1f, .6f); Fx.Ring(body + Vector3.up * .6f, 5f, Color.white); } if (Every(.2f, .9f, 1.9f)) Boom(.45f); break;
            case 8:
                if (On(.05f)) Sfx.Play(Sfx.Kind.Whoosh, at, 1f, 1.5f);
                if (On(1.12f)) { Fx.Puff(body, new Color(.25f, .25f, .35f, .95f), 14, 1.6f, 2f); Sfx.Play(Sfx.Kind.Pop, at); f.At(at + new Vector3(0, 0, -.85f), Front); Fx.Puff(at + new Vector3(0, .1f, -.85f), new Color(.2f, .2f, .3f, .9f), 6, 1f, 1.5f); }
                break;
            case 9: if (On(.95f)) { f.StageDrop(); Sfx.Play(Sfx.Kind.Ding, R); f.StageProp("kanca", new Vector3(0, .6f, 0), .7f, f.Hand(1)); Boom(.2f); } break;
            case 10: if (Every(.12f, 0, 1.9f)) Fx.Puff(body + Vector3.up * .8f, Color.HSVToRGB(Random.value, .7f, 1f), 2, .4f, 3f); if (On(1f)) { Boom(.3f); Sfx.Play(Sfx.Kind.Combo, at); } break;
            case 11: if (Every(.1f, 0, .6f)) Fx.Puff(body + new Vector3(0, .1f, -.9f), new Color(.5f, .95f, 1f), 1, .25f, 2f); if (On(.66f)) { Boom(.6f); Sfx.Play(Sfx.Kind.Splat, at, 1f, 1.4f); Fx.Ring(body, 3.5f, new Color(.4f, .9f, 1f)); } if (Every(.06f, .66f, 1.1f)) Fx.Puff(body + Random.insideUnitSphere * .6f, new Color(1f, 1f, .4f), 2, .3f, 3.5f); break;
            case 12: if (On(.42f) || On(.87f)) { Boom(.9f); Sfx.Play(Sfx.Kind.Heavy, at, 1f, .7f); Fx.Dust(at + Vector3.down * .85f, 16, 1.4f); Fx.Ring(at + Vector3.down * .8f, 4f, f.SideColor); } break;
            case 13: if (Every(.2f, 0, .7f)) Sfx.Play(Sfx.Kind.Squeak, at, .5f, 1.3f); if (On(1.06f)) Throw(f, "terlik", R, lens, .7f); if (On(1.24f)) Splat(); break;
            case 14: if (Every(.12f, 0, .95f)) { Sfx.Play(Sfx.Kind.Whoosh, R, 1f, 1.6f); Fx.Puff(R, new Color(.75f, .35f, .15f), 2, .25f, 3f); Fx.Puff(L, new Color(.95f, .3f, .15f), 1, .25f, 3f); } if (On(.98f)) { Sfx.Play(Sfx.Kind.Ding, R); Fx.Puff(R, new Color(1f, .4f, .1f), 6, .5f, 2f); } break;
            case 15: if (On(.3f) || On(.8f)) { Sfx.Play(Sfx.Kind.Ding, at, .6f); Fx.Puff(body + Vector3.up * 1.3f, new Color(1f, .85f, .25f), 8, .3f, 3f); } if (On(1.12f)) { Boom(.5f); Sfx.Play(Sfx.Kind.Heavy, at, .7f, .8f); } break;
            case 16: if (Every(.09f, 0, 1.05f)) { Sfx.Play(Sfx.Kind.Ding, R, .35f, .8f + Random.value * .8f); Fx.Puff(R, Color.HSVToRGB(Random.value, .7f, 1f), 2, .25f, 3f); } if (On(1.1f)) { Boom(.6f); Sfx.Play(Sfx.Kind.Heavy, at, 1f, 1.2f); Fx.Ring(body + Vector3.up * .8f, 5f, new Color(1f, .3f, .9f)); } break;
            case 17: if (Every(.32f, 0, .95f)) Sfx.Play(Sfx.Kind.Boing, at, .5f, 1.3f); if (On(1.05f)) { Throw(f, "futbol", at + Vector3.up * .2f, lens, .5f); Sfx.Play(Sfx.Kind.Kick, at); } if (On(1.23f)) Splat(); break;
            case 19: if (On(.3f)) Sfx.Play(Sfx.Kind.Pop, L, .6f, 1.5f); if (On(1.05f)) { Throw(f, "tenistop", R, lens, .4f); Sfx.Play(Sfx.Kind.Kick, R, 1f, 1.7f); Boom(.3f); } if (On(1.2f)) Splat(); break;
            case 18: if (Every(.15f, 0, 1.9f)) Fx.Puff(R + Vector3.up * .5f, new Color(.5f, .9f, 1f), 2, .3f, 2.5f); if (On(1.05f)) { Boom(.7f); Sfx.Play(Sfx.Kind.Heavy, at, 1f, 1.5f); Fx.Puff(body + Vector3.up * 2f, new Color(1f, 1f, .6f), 14, .5f, 6f); Fx.Ring(body, 4f, new Color(.5f, .9f, 1f)); } break;
        }
    }

    void Throw(Fighter f, string kind, Vector3 from, Vector3 to, float size)
    {
        f.StageDrop();
        Sfx.Play(Sfx.Kind.Whoosh, from);
        var p = SigProp.Make(kind, null, Vector3.zero, m.ArenaRoot, size);
        p.transform.localScale = Vector3.one * size;
        p.FallTo(from, to); p.Spin = 900f;
        thrown.Add(p);
    }
    void Splat()
    {
        Boom(1f); Sfx.Play(Sfx.Kind.Splat, camPos); Sfx.Play(Sfx.Kind.Punch, camPos);
        foreach (var p in thrown) if (p != null) p.Closing = true;
    }
}
