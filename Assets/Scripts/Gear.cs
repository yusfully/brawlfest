using System.Collections.Generic;
using UnityEngine;

/// Her karakterin kendine has ATIŞI (bomba, mermi, yapışkan…) ve TUZAĞI (mayın, kapan, kaktüs…).
public static class Gear
{
    public enum ShotKind { Mermi, Bomba, Yapiskan, Buz, Zehir }
    public enum TrapKind { Mayin, Kapan, Yapiskan, Diken, Kaygan }
    public class Shot { public string Name; public ShotKind Kind; public Color Color; }
    public class Trap { public string Name; public TrapKind Kind; public Color Color; }

    static Shot S(string n, ShotKind k, float r, float g, float b) => new Shot { Name = n, Kind = k, Color = new Color(r, g, b) };
    static Trap T(string n, TrapKind k, float r, float g, float b) => new Trap { Name = n, Kind = k, Color = new Color(r, g, b) };

    /// CharacterKit.All sırası.
    static readonly Shot[] Shots =
    {
        S("ALTIPATLAR", ShotKind.Mermi, .85f, .7f, .3f),          // Kovboy Patates
        S("ACI BİBER BOMBASI", ShotKind.Bomba, 1f, .2f, .1f),     // Meksikalı Turşu
        S("BASKET TOPU", ShotKind.Mermi, 1f, .5f, .1f),           // Basketçi Domates
        S("EL BOMBASI", ShotKind.Bomba, .3f, .45f, .2f),          // Asker Limon
        S("KUM TOPU", ShotKind.Yapiskan, .9f, .75f, .45f),        // Çöl Beyi Yumurta
        S("ERİMİŞ PEYNİR", ShotKind.Yapiskan, 1f, .8f, .2f),      // Aşçı Kaşar
        S("LAZER", ShotKind.Buz, .4f, 1f, .9f),                   // Astronot Patlıcan
        S("FIRLATMA BALTASI", ShotKind.Mermi, .7f, .7f, .75f),    // Viking Tofu
        S("ZEHİRLİ SHURİKEN", ShotKind.Zehir, .5f, 1f, .3f),      // Ninja Zeytin
        S("TOP GÜLLESİ", ShotKind.Bomba, .15f, .15f, .18f),       // Korsan Muz
        S("SPOR BULUTU", ShotKind.Zehir, .7f, .5f, 1f),           // DJ Mantar
        S("AŞI ŞIRINGASI", ShotKind.Zehir, .4f, .9f, .5f),        // Doktor Brokoli
        S("KOCA KARPUZ", ShotKind.Bomba, .2f, .6f, .2f),          // Sumo Karpuz
        S("UÇAN TERLİK", ShotKind.Mermi, .9f, .3f, .5f),          // Terlikli Teyze
        S("ŞİŞ", ShotKind.Mermi, .8f, .8f, .85f),                 // Dönerci Biber
        S("BUZ ŞERBETİ", ShotKind.Buz, .7f, .95f, 1f),            // Kral Ananas
        S("AMFİ BOMBASI", ShotKind.Bomba, .25f, .25f, .3f),       // Rockçı Havuç
        S("ŞUT", ShotKind.Mermi, 1f, 1f, 1f),                     // Futbolcu Köfte
        S("BUZ BÜYÜSÜ", ShotKind.Buz, .5f, .8f, 1f),              // Büyücü Sarımsak
        S("TENİS TOPU", ShotKind.Mermi, .85f, 1f, .2f),           // Tenisçi Turp
        S("ÜZÜM SALKIMI", ShotKind.Bomba, .5f, .2f, .62f),        // Sersem Üzüm
        S("NOHUT MERMİSİ", ShotKind.Mermi, .93f, .8f, .5f),       // Şişko Nohut
        S("KADAYIF BOMBASI", ShotKind.Bomba, .55f, .78f, .3f),    // Çikolata
    };
    static readonly Trap[] Traps =
    {
        T("AYI KAPANI", TrapKind.Kapan, .6f, .6f, .65f),          // Kovboy Patates
        T("KAKTÜS", TrapKind.Diken, .25f, .65f, .25f),            // Meksikalı Turşu
        T("DOMATES SUYU", TrapKind.Kaygan, .9f, .2f, .15f),       // Basketçi Domates
        T("MAYIN", TrapKind.Mayin, .3f, .35f, .2f),               // Asker Limon
        T("BATAK KUM", TrapKind.Yapiskan, .8f, .65f, .35f),       // Çöl Beyi Yumurta
        T("YAĞ BİRİKİNTİSİ", TrapKind.Kaygan, 1f, .85f, .3f),     // Aşçı Kaşar
        T("UZAY MAYINI", TrapKind.Mayin, .5f, .3f, .7f),          // Astronot Patlıcan
        T("KALKAN DİKENİ", TrapKind.Diken, .6f, .45f, .3f),       // Viking Tofu
        T("ÇELİK DİKEN", TrapKind.Diken, .5f, .5f, .55f),         // Ninja Zeytin
        T("MUZ KABUĞU", TrapKind.Kaygan, 1f, .85f, .2f),          // Korsan Muz
        T("YAPIŞKAN PİST", TrapKind.Yapiskan, 1f, .4f, .9f),      // DJ Mantar
        T("ALÇI", TrapKind.Yapiskan, .95f, .95f, .95f),           // Doktor Brokoli
        T("KARPUZ KABUĞU", TrapKind.Kaygan, .3f, .7f, .3f),       // Sumo Karpuz
        T("FARE KAPANI", TrapKind.Kapan, .75f, .55f, .3f),        // Terlikli Teyze
        T("MANGAL KÖMÜRÜ", TrapKind.Diken, .25f, .2f, .2f),       // Dönerci Biber
        T("DİKENLİ TAÇ", TrapKind.Diken, 1f, .8f, .2f),           // Kral Ananas
        T("PEDAL MAYINI", TrapKind.Mayin, .9f, .2f, .2f),         // Rockçı Havuç
        T("ÇİM ÇAMURU", TrapKind.Kaygan, .4f, .3f, .15f),         // Futbolcu Köfte
        T("BÜYÜ ÇEMBERİ", TrapKind.Kapan, .6f, .3f, 1f),          // Büyücü Sarımsak
        T("FİLE", TrapKind.Yapiskan, .95f, .95f, .85f),           // Tenisçi Turp
        T("ÜZÜM KABUĞU", TrapKind.Kaygan, .55f, .2f, .65f),       // Sersem Üzüm
        T("GAZ BULUTU", TrapKind.Diken, .55f, .85f, .2f),         // Şişko Nohut: sersemletir
        T("FISTIK KREMASI", TrapKind.Yapiskan, .55f, .78f, .3f),  // Çikolata: yapıştırır
    };
    static int Idx(CharacterKit k) => Mathf.Clamp(System.Array.IndexOf(CharacterKit.All, k), 0, Shots.Length - 1);
    public static Shot ShotFor(CharacterKit k) => Shots[Idx(k)];
    public static Trap TrapFor(CharacterKit k) => Traps[Idx(k)];
    public static Shot ShotFor(int kit) => Shots[Mathf.Clamp(kit, 0, Shots.Length - 1)];
    public static Trap TrapFor(int kit) => Traps[Mathf.Clamp(kit, 0, Traps.Length - 1)];

    public static string ShotDesc(ShotKind k)
    {
        switch (k)
        {
            case ShotKind.Bomba: return "Kavisle atılır, düştüğü yerde PATLAR";
            case ShotKind.Yapiskan: return "Yapışır: rakip 2 sn çok yavaşlar";
            case ShotKind.Buz: return "Dondurur: rakip 1,5 sn yavaşlar";
            case ShotKind.Zehir: return "Zehirler: canı 3 sn erir";
            default: return "Hızlı, rakibi kovalar";
        }
    }
    public static string TrapDesc(TrapKind k)
    {
        switch (k)
        {
            case TrapKind.Mayin: return "Basan havaya uçar";
            case TrapKind.Kapan: return "Basanı yakalar, 1,3 sn kıpırdayamaz";
            case TrapKind.Yapiskan: return "Basan yapışır, 3 sn sürünür";
            case TrapKind.Diken: return "Basana batar, geri savurur";
            default: return "Basan kayıp yere yapışır";
        }
    }
}

/// Yere konan tuzak: rakip basınca çalışır.
public class TrapProp : MonoBehaviour
{
    public Fighter Owner; public Gear.Trap Def; public float Power = 1f, Radius = .95f; public int Uses = 1;
    float age; bool done;
    static readonly List<TrapProp> live = new List<TrapProp>();
    public static int CountFor(Fighter f) { int n = 0; foreach (var t in live) if (t != null && t.Owner == f && !t.done) n++; return n; }
    public static void OldestOf(Fighter f) { foreach (var t in live) if (t != null && t.Owner == f && !t.done) { t.Finish(); return; } }
    public static void ClearAll() { foreach (var t in live.ToArray()) if (t != null) t.Finish(); live.Clear(); }

    public static TrapProp Place(Fighter owner, Gear.Trap def, Vector3 at, Transform parent, float power, float radius, int uses)
    {
        var t = new GameObject("Tuzak").AddComponent<TrapProp>();
        if (parent != null) t.transform.SetParent(parent);
        t.Owner = owner; t.Def = def; t.Power = power; t.Radius = radius; t.Uses = uses;
        at.y = .02f; t.transform.position = at;
        t.transform.localScale = Vector3.one * (radius / .95f);
        Build(def, t.transform);
        NetProp.Attach(t.gameObject);
        live.Add(t);
        return t;
    }

    static void Build(Gear.Trap d, Transform r)
    {
        Color c = d.Color; var m = Make.Mat(c, .4f, .02f);
        switch (d.Kind)
        {
            case Gear.TrapKind.Mayin:
                Make.Part(PrimitiveType.Cylinder, r, new Vector3(0, .05f, 0), new Vector3(.6f, .05f, .6f), m, "M");
                Make.Part(PrimitiveType.Sphere, r, new Vector3(0, .12f, 0), new Vector3(.18f, .12f, .18f), Make.Glow(new Color(1f, .15f, .1f), 2f), "Isik");
                break;
            case Gear.TrapKind.Kapan:
                Make.Part(PrimitiveType.Cylinder, r, new Vector3(0, .03f, 0), new Vector3(.9f, .02f, .9f), m, "K");
                for (int i = 0; i < 10; i++) { float a = i * 36f * Mathf.Deg2Rad; Make.Part(PrimitiveType.Cube, r, new Vector3(Mathf.Sin(a) * .38f, .1f, Mathf.Cos(a) * .38f), new Vector3(.06f, .16f, .06f), Make.Mat(new Color(.85f, .85f, .9f), .6f, .01f), "Dis").localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0); }
                break;
            case Gear.TrapKind.Yapiskan:
                Make.Part(PrimitiveType.Cylinder, r, new Vector3(0, .01f, 0), new Vector3(1.6f, .01f, 1.4f), Make.Mat(new Color(c.r, c.g, c.b), .8f, 0f), "Y");
                for (int i = 0; i < 4; i++) Make.Part(PrimitiveType.Sphere, r, new Vector3(Random.Range(-.5f, .5f), .03f, Random.Range(-.4f, .4f)), new Vector3(.2f, .06f, .2f), Make.Mat(c * 1.1f, .9f, 0f), "Kabarcik");
                break;
            case Gear.TrapKind.Diken:
                Make.Part(PrimitiveType.Capsule, r, new Vector3(0, .35f, 0), new Vector3(.3f, .35f, .3f), m, "Govde");
                for (int i = 0; i < 8; i++) { float a = i * 45f; Make.Part(PrimitiveType.Cube, r, Quaternion.Euler(0, a, 0) * new Vector3(0, .1f + (i % 3) * .2f, .17f), new Vector3(.03f, .03f, .16f), Make.Mat(new Color(.95f, .95f, .8f), .3f, 0f), "Diken").localRotation = Quaternion.Euler(0, a, 0); }
                for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; Make.Part(PrimitiveType.Cube, r, new Vector3(Mathf.Sin(a) * .45f, .06f, Mathf.Cos(a) * .45f), new Vector3(.05f, .12f, .05f), Make.Mat(new Color(.9f, .9f, .85f), .4f, 0f), "Yer").localRotation = Quaternion.Euler(20, a * Mathf.Rad2Deg, 0); }
                break;
            default: // kaygan
                Make.Part(PrimitiveType.Cylinder, r, new Vector3(0, .01f, 0), new Vector3(1.3f, .01f, 1.3f), Make.Mat(new Color(c.r, c.g, c.b, 1f), .95f, 0f), "Kaygan");
                Make.Part(PrimitiveType.Capsule, r, new Vector3(.15f, .06f, 0), new Vector3(.12f, .25f, .12f), m, "Kabuk").localRotation = Quaternion.Euler(0, 30, 90);
                break;
        }
    }

    void Update()
    {
        if (done) return;
        age += Time.deltaTime;
        if (Owner == null || Owner.match == null || age > 16f) { Finish(); return; }
        if (!Owner.match.Fighting) return;
        if (age < .6f) return; // kurulurken
        if (Def.Kind == Gear.TrapKind.Mayin) { var l = transform.Find("Isik"); if (l != null) l.gameObject.SetActive(Mathf.Repeat(age, .8f) < .4f); }
        foreach (var f in Owner.match.Fighters)
        {
            if (f == null || f == Owner || f.KnockedOut || f.SameTeam(Owner)) continue;
            Vector3 d = f.transform.position - transform.position; d.y = 0;
            if (d.magnitude > Radius || f.transform.position.y > 1.6f) continue;
            f.Trapped(Owner, this, d);
            if (--Uses <= 0) { Finish(); return; }
            age = .1f; // bir sonraki için kısa ara
            return;
        }
    }
    void Finish() { if (done) return; done = true; live.Remove(this); Destroy(gameObject, .02f); }
}
