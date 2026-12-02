using UnityEngine;

/// Dünyanın dövüş stilleri: her karakterin kombo yumruk, kombo tekme ve fırlatma hareketi stiline göre.
public class FightStyle
{
    public enum Finish { Launch, Blast, Sweep, Slam }
    public string Name, Country, Punch, Kick, Throw;
    public Finish PunchEnd, KickEnd;
    public int PunchHits = 4, KickHits = 3;
    public PrimitiveType Shape = PrimitiveType.Sphere; public Color Color = Color.white; public Vector3 Size = Vector3.one * .4f; public bool Spin;

    static FightStyle S(string n, string c, string p, Finish pe, string k, Finish ke, string t, PrimitiveType sh, Color col, Vector3 size, bool spin = false, int ph = 4, int kh = 3)
        => new FightStyle { Name = n, Country = c, Punch = p, PunchEnd = pe, Kick = k, KickEnd = ke, Throw = t, Shape = sh, Color = col, Size = size, Spin = spin, PunchHits = ph, KickHits = kh };

    static readonly FightStyle[] all =
    {
        S("Kafes Dövüşü", "ABD", "KAFES SERİSİ", Finish.Blast, "LOW KICK YAĞMURU", Finish.Sweep, "NAL FIRLAT", PrimitiveType.Cylinder, new Color(.62f, .62f, .68f), new Vector3(.5f, .05f, .5f), true),
        S("Lucha Libre", "Meksika", "LUCHA YUMRUKLARI", Finish.Launch, "TOPE SUICIDA", Finish.Blast, "ACI BİBER", PrimitiveType.Capsule, new Color(.9f, .12f, .08f), new Vector3(.18f, .28f, .18f), true),
        S("Sokak Dövüşü", "ABD", "SOKAK SERİSİ", Finish.Blast, "SMAÇ TEKMESİ", Finish.Launch, "BASKET TOPU", PrimitiveType.Sphere, new Color(1f, .45f, .1f), Vector3.one * .45f),
        S("Judo", "Japonya", "JUDO KAVRAMA", Finish.Slam, "AYAK SÜPÜRME", Finish.Sweep, "EL BOMBASI", PrimitiveType.Sphere, new Color(.25f, .4f, .15f), Vector3.one * .3f),
        S("Tahtib", "Mısır", "SOPA SERİSİ", Finish.Blast, "KUM TEKMESİ", Finish.Sweep, "KUM TOPU", PrimitiveType.Sphere, new Color(.9f, .8f, .55f), Vector3.one * .4f),
        S("Savate", "Fransa", "FRANSIZ SERİSİ", Finish.Blast, "CHASSE TEKMESİ", Finish.Blast, "BAGET", PrimitiveType.Capsule, new Color(.85f, .6f, .3f), new Vector3(.14f, .5f, .14f), true),
        S("Taekwondo", "Kore", "HIZLI EL", Finish.Launch, "UÇAN TEKME YAĞMURU", Finish.Launch, "UZAY TAŞI", PrimitiveType.Sphere, new Color(.5f, .5f, .62f), Vector3.one * .35f, false, 4, 5),
        S("Glima", "İskandinavya", "VİKİNG YUMRUĞU", Finish.Blast, "KALKAN TEKMESİ", Finish.Blast, "BALTA", PrimitiveType.Cube, new Color(.6f, .6f, .66f), new Vector3(.36f, .36f, .06f), true),
        S("Ninjutsu", "Japonya", "GÖLGE EL", Finish.Launch, "GÖLGE TEKME", Finish.Sweep, "SHURİKEN", PrimitiveType.Cube, new Color(.3f, .3f, .36f), new Vector3(.4f, .04f, .4f), true),
        S("Silat", "Endonezya", "SİLAT DİRSEĞİ", Finish.Blast, "KORSAN SÜPÜRMESİ", Finish.Sweep, "MUZ KABUĞU", PrimitiveType.Capsule, new Color(1f, .85f, .2f), new Vector3(.2f, .34f, .12f), true),
        S("Kickboks", "Hollanda", "BAS RİTMİ", Finish.Blast, "KİCKBOKS SERİSİ", Finish.Launch, "PLAK", PrimitiveType.Cylinder, new Color(.1f, .1f, .12f), new Vector3(.5f, .03f, .5f), true, 4, 4),
        S("Kung Fu", "Çin", "ZİNCİR YUMRUK", Finish.Blast, "TURNA TEKMESİ", Finish.Launch, "HAP", PrimitiveType.Capsule, new Color(.95f, .95f, 1f), new Vector3(.16f, .22f, .16f), true, 7, 3),
        S("Sumo", "Japonya", "TSUPPARI", Finish.Blast, "SHIKO DEPREMİ", Finish.Sweep, "KARPUZ ÇEKİRDEĞİ", PrimitiveType.Sphere, new Color(.08f, .06f, .05f), new Vector3(.18f, .26f, .12f), false, 5, 2),
        S("Karate", "Okinawa", "KARATE ZİNCİRİ", Finish.Blast, "MAE GERİ", Finish.Launch, "TERLİK", PrimitiveType.Cube, new Color(.9f, .3f, .5f), new Vector3(.2f, .06f, .45f), true),
        S("Yağlı Güreş", "Türkiye", "PEHLİVAN PENÇESİ", Finish.Slam, "ÇAPRAZ ÇELME", Finish.Sweep, "DÖNER DİLİMİ", PrimitiveType.Cylinder, new Color(.55f, .3f, .12f), new Vector3(.4f, .05f, .4f), true),
        S("Muay Thai", "Tayland", "DİRSEK YAĞMURU", Finish.Blast, "DİZ SERİSİ", Finish.Launch, "ANANAS YAPRAĞI", PrimitiveType.Cube, new Color(.3f, .6f, .2f), new Vector3(.12f, .42f, .04f), true, 5, 4),
        S("Boks", "İngiltere", "BOKS KOMBOSU", Finish.Blast, "ROCK TEKMESİ", Finish.Blast, "PENA", PrimitiveType.Cylinder, new Color(1f, .35f, .15f), new Vector3(.3f, .03f, .3f), true, 6, 3),
        S("Capoeira", "Brezilya", "GİNGA SERİSİ", Finish.Launch, "MEİA LUA", Finish.Launch, "FUTBOL TOPU", PrimitiveType.Sphere, new Color(.95f, .95f, .95f), Vector3.one * .42f, false, 3, 5),
        S("Tai Chi", "Çin", "AKAN NEHİR", Finish.Blast, "TURNA DANSI", Finish.Sweep, "BÜYÜ KÜRESİ", PrimitiveType.Sphere, new Color(.6f, .4f, 1f), Vector3.one * .4f),
        S("Sambo", "Rusya", "SAMBO SERİSİ", Finish.Slam, "SAMBO SÜPÜRME", Finish.Sweep, "TENİS TOPU", PrimitiveType.Sphere, new Color(.85f, 1f, .3f), Vector3.one * .3f),
        S("Sersem Yumruk", "Çin", "SALLANAN YUMRUK", Finish.Blast, "SENDELEYEN TEKME", Finish.Sweep, "ÜZÜM SALKIMI", PrimitiveType.Sphere, new Color(.5f, .2f, .62f), Vector3.one * .3f, false, 5, 3),
        S("Göbek Güreşi", "Türkiye", "GÖBEK YUMRUĞU", Finish.Blast, "POPO TEKMESİ", Finish.Sweep, "NOHUT", PrimitiveType.Sphere, new Color(.93f, .8f, .5f), Vector3.one * .26f, false, 4, 3),
        S("TikTok Dansı", "İnternet", "TREND KOMBOSU", Finish.Launch, "VİRAL TEKME", Finish.Blast, "KADAYIF", PrimitiveType.Cube, new Color(.55f, .78f, .3f), new Vector3(.3f, .1f, .2f), true, 5, 3),
    };

    /// Normal dövüş tarzı: yumruk/tekme/çelme ağırlığı ve duruş.
    public enum Kind { Boksor, Tekmeci, Guresci, Ustat, Sokak }
    public enum Stance { Gard, Zipla, Gures, Ustat, Ginga, Sumo, Sokak }
    public Kind Type; public Stance Pose;
    public float PunchSpeed = 1f, PunchPow = 1f, KickSpeed = 1f, KickPow = 1f, KickReach = 1f, TripPow = 1f;
    public bool SpinKick; // normal tekme dönerek
    public string Tarz;

    static FightStyle()
    {
        Kind[] kinds = { Kind.Guresci, Kind.Guresci, Kind.Sokak, Kind.Guresci, Kind.Ustat, Kind.Tekmeci, Kind.Tekmeci, Kind.Guresci, Kind.Ustat, Kind.Ustat,
                         Kind.Tekmeci, Kind.Ustat, Kind.Guresci, Kind.Ustat, Kind.Guresci, Kind.Tekmeci, Kind.Boksor, Kind.Tekmeci, Kind.Ustat, Kind.Guresci,
                         Kind.Ustat, Kind.Guresci, Kind.Tekmeci };
        for (int i = 0; i < all.Length; i++)
        {
            var s = all[i]; s.Type = kinds[i];
            switch (s.Type)
            {
                case Kind.Boksor: s.PunchSpeed = .72f; s.PunchPow = 1.3f; s.KickSpeed = 1.25f; s.KickPow = .7f; s.Pose = Stance.Gard;
                    s.Tarz = "YUMRUKÇU: yumruklar çok hızlı ve %30 sert, tekmesi zayıf"; break;
                case Kind.Tekmeci: s.KickSpeed = .82f; s.KickPow = 1.3f; s.KickReach = 1.25f; s.PunchPow = .85f; s.Pose = Stance.Zipla;
                    s.Tarz = "TEKMECİ: tekmeleri uzun menzilli ve %30 sert, yumruğu hafif"; break;
                case Kind.Guresci: s.TripPow = 1.8f; s.PunchSpeed = 1.1f; s.PunchPow = 1.1f; s.KickSpeed = 1.1f; s.Pose = Stance.Gures;
                    s.Tarz = "GÜREŞÇİ: çelmesi çok güçlü, yakın dövüşte tehlikeli, biraz ağır"; break;
                case Kind.Ustat: s.PunchSpeed = .85f; s.KickSpeed = .85f; s.PunchPow = .95f; s.KickPow = 1.05f; s.Pose = Stance.Ustat;
                    s.Tarz = "USTA: her şeyi seri yapar, dengeli ve çevik"; break;
                default: s.PunchPow = 1.15f; s.KickPow = 1.1f; s.PunchSpeed = 1.05f; s.Pose = Stance.Sokak;
                    s.Tarz = "SOKAK DÖVÜŞÇÜSÜ: kaba ama sert vurur"; break;
            }
        }
        all[12].Pose = Stance.Sumo; all[12].Tarz = "SUMOCU: itmesi ve çelmesi korkunç, yavaş ama devirir";
        all[15].Tarz = "MUAY THAI: diz ve dirsekle sert tekme, tekmeleri en ağır"; all[15].KickPow = 1.4f; all[15].Pose = Stance.Gard;
        all[17].SpinKick = true; all[17].Pose = Stance.Ginga; all[17].Tarz = "CAPOEIRA: sallanarak dans eder, normal tekmesi dönerek atılır";
        all[6].Tarz = "TAEKWONDO: en hızlı ve en uzun tekmeler"; all[6].KickSpeed = .75f; all[6].KickReach = 1.35f;
        all[20].Pose = Stance.Ginga; all[20].Tarz = "SERSEM YUMRUK: sallanarak dövüşür, ne zaman vuracağı belli olmaz";
        all[22].Pose = Stance.Zipla; all[22].Tarz = "TİKTOK DANSI: trend hareketlerle zıplar, tekmesi viral";
        all[21].Pose = Stance.Sumo; all[21].Tarz = "GÖBEK GÜREŞİ: tombul ve ağır, göbekle iter";
    }

    public static FightStyle For(int kit) => all[Mathf.Clamp(kit, 0, all.Length - 1)];
    public static FightStyle For(CharacterKit k) => For(System.Array.IndexOf(CharacterKit.All, k));
}

/// Fırlatılan eşya: hedefe kıvrılarak uçar.
public class Thrown : MonoBehaviour
{
    public Fighter From, Target; public float Damage; public FightStyle Style; public string Label;
    public Gear.ShotKind Kind; public Color Col;
    Vector3 vel; float age; bool done;

    public static Thrown Spawn(Fighter from, Fighter target, FightStyle st, float dmg, Transform parent, float delayUp)
    {
        var t = new GameObject("Firlatilan").AddComponent<Thrown>();
        if (parent != null) t.transform.SetParent(parent);
        var sh = Gear.ShotFor(from.Kit);
        t.From = from; t.Target = target; t.Damage = dmg * (sh.Kind == Gear.ShotKind.Bomba ? 1.2f : 1f); t.Style = st; t.Label = sh.Name; t.Kind = sh.Kind; t.Col = sh.Color;
        t.transform.position = from.transform.position + from.transform.forward * .8f + Vector3.up * (1.2f + delayUp);
        Vector3 dir = target != null ? (target.transform.position - from.transform.position).normalized : from.transform.forward;
        dir.y = 0;
        t.vel = dir.normalized * 14f + Vector3.up * 3.5f;
        if (sh.Kind == Gear.ShotKind.Bomba) // kavisli atış: hedefin olduğu yere düşer
        {
            Vector3 to = target != null ? target.transform.position : from.transform.position + from.transform.forward * 6f;
            Vector3 flat = to - t.transform.position; flat.y = 0;
            float time = Mathf.Clamp(flat.magnitude / 9f, .45f, 1.1f);
            t.vel = flat / time + Vector3.up * (9f * time * .5f + (to.y - t.transform.position.y) / time);
            Make.Part(PrimitiveType.Sphere, t.transform, Vector3.zero, Vector3.one * .42f, Make.Mat(sh.Color, .5f), "Bomba");
            Make.Part(PrimitiveType.Cylinder, t.transform, new Vector3(0, .24f, 0), new Vector3(.06f, .08f, .06f), Make.Mat(new Color(.4f, .3f, .2f)), "Fitil");
            Make.Part(PrimitiveType.Sphere, t.transform, new Vector3(0, .34f, 0), Vector3.one * .1f, Make.Glow(new Color(1f, .7f, .2f), 2f), "Kivilcim");
        }
        else if (sh.Kind == Gear.ShotKind.Mermi)
        {
            Make.Part(st.Shape, t.transform, Vector3.zero, st.Size, Make.Mat(sh.Color, .4f), "Esya");
            Make.Part(PrimitiveType.Sphere, t.transform, Vector3.zero, Vector3.one * Mathf.Max(st.Size.x, st.Size.z) * .5f, Make.Glow(sh.Color, 1.4f), "Iz");
        }
        else
        {
            Make.Part(PrimitiveType.Sphere, t.transform, Vector3.zero, Vector3.one * .38f, Make.Mat(sh.Color, .8f), "Top");
            Make.Part(PrimitiveType.Sphere, t.transform, Vector3.zero, Vector3.one * .55f, Make.Glow(sh.Color, 1.2f), "Iz");
        }
        int v = from.V(Upgrades.Up.Firlat);
        if (v >= 5) t.transform.localScale = Vector3.one * 1.7f; // altın dev eşya
        if (v >= 3) Make.Part(PrimitiveType.Sphere, t.transform, Vector3.zero, Vector3.one * Mathf.Max(st.Size.x, st.Size.z) * .8f, Make.Glow(new Color(1f, .45f, .1f), 1.6f), "Alev");
        NetProp.Attach(t.gameObject);
        return t;
    }

    void Update()
    {
        if (done) return;
        float dt = Time.deltaTime; age += dt;
        if (Kind == Gear.ShotKind.Bomba)
        {
            vel.y -= 9f * dt;
            transform.position += vel * dt;
            transform.Rotate(300f * dt, 0, 0);
            bool near = false;
            foreach (var f in From.match.Fighters) if (f != null && f != From && !f.KnockedOut && !f.SameTeam(From) && (f.transform.position + Vector3.up - transform.position).magnitude < .8f) near = true;
            if (transform.position.y < .25f || near) Explode();
            else if (age > 2.5f) Finish();
            return;
        }
        if (Target != null && !Target.KnockedOut)
        {
            Vector3 want = (Target.transform.position + Vector3.up * 1f - transform.position);
            Vector3 flat = new Vector3(want.x, 0, want.z).normalized * 14f;
            vel = Vector3.Lerp(vel, new Vector3(flat.x, vel.y, flat.z), dt * 4f);
            vel.y += (want.y * 3f - vel.y) * dt * 2f;
            if (want.magnitude < 1f)
            {
                Vector3 d = new Vector3(vel.x, 0, vel.z).normalized;
                Target.SuperHit(From, Damage, d * 7f + Vector3.up * 3f, .35f);
                Target.ShotEffect(Kind);
                if (From.V(Upgrades.Up.Firlat) >= 3) for (int i = 0; i < 3; i++) Fx.Puff(transform.position, new Color(1f, .3f + Random.value * .5f, .05f, .95f), 3, .45f, 3.5f);
                Fx.Puff(transform.position, Col, 8, .4f, 4f);
                Sfx.Play(Sfx.Kind.Heavy, transform.position);
                From.match.Popup(Label + "!", Target.transform.position + Vector3.up * .5f, new Color(1f, .9f, .4f), .9f);
                From.ThrowLanded(Target);
                Finish(); return;
            }
        }
        else vel.y -= 9f * dt;
        transform.position += vel * dt;
        if (Style.Spin) transform.Rotate(0, 900f * dt, 0, Space.Self); else transform.Rotate(400f * dt, 0, 0);
        if (age > 1.8f || transform.position.y < -1f) Finish();
    }
    void Explode()
    {
        Vector3 c = transform.position; c.y = Mathf.Max(c.y, .3f);
        float r = 2.3f * transform.localScale.x;
        Fx.Ring(c, r * 1.6f, new Color(1f, .6f, .15f)); Fx.Puff(c, new Color(1f, .55f, .1f, .95f), 10, .7f, 5f); Fx.Puff(c, new Color(.3f, .3f, .3f, .8f), 6, .8f, 3f);
        From.match.Shake(.35f); Sfx.Play(Sfx.Kind.Heavy, c, 1f, .7f);
        bool any = false;
        foreach (var f in From.match.Fighters.ToArray())
        {
            if (f == null || f == From || f.KnockedOut || f.SameTeam(From)) continue;
            Vector3 d = f.transform.position - c; d.y = 0;
            if (d.magnitude > r) continue;
            f.SuperHit(From, Damage * Mathf.Lerp(1f, .55f, d.magnitude / r), (d.sqrMagnitude > .01f ? d.normalized : Vector3.forward) * 7f + Vector3.up * 6f, .35f);
            if (!any) { From.ThrowLanded(f); any = true; }
        }
        From.match.Popup(Label + "!", c + Vector3.up, new Color(1f, .6f, .1f), .9f);
        Finish();
    }
    void Finish() { done = true; Destroy(gameObject, .02f); }
}
