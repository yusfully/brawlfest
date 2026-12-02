using System.Collections.Generic;
using UnityEngine;

/// Altın ve mağaza. Altın oynayarak kazanılır ya da gerçek parayla alınır (Store.cs).
public static class Shop
{
    public enum Tab { Guc, Stil, Sus, Karakter, Altin }
    public static readonly string[] TabNames = { "GÜÇ", "GELİŞTİR", "AKSESUAR", "KARAKTER", "ALTIN AL" };

    public class Item
    {
        public string Id, Name, Desc, Needs; public int Price; public Tab Tab; public Progress.Kind Kind; public float Value; public int Kit = -1; public int Style, Level, NeedLv;
    }

    /// Vuruş stilleri (vuran oyuncunun yumruğuna özel etki).
    public const int Ates = 1, Buz = 2, Elektrik = 3, Kasirga = 4, Zehir = 5, Yapiskan = 6, Firlatan = 7, Vampir = 8, Sersem = 9, Patlama = 10, Kritik = 11;

    public static readonly Item[] Items = WithKits(new Item[]
    {
        new Item { Id = "vurus1", Tab = Tab.Guc, Kind = Progress.Kind.Vurus, Value = .05f, Price = 600, Name = "Vuruş Gücü I", Desc = "Vuruşların +%5 sert" },
        new Item { Id = "vurus2", Tab = Tab.Guc, Kind = Progress.Kind.Vurus, Value = .10f, Price = 1500, Needs = "vurus1", Name = "Vuruş Gücü II", Desc = "Vuruşların +%10 sert" },
        new Item { Id = "vurus3", Tab = Tab.Guc, Kind = Progress.Kind.Vurus, Value = .15f, Price = 3500, Needs = "vurus2", Name = "Vuruş Gücü III", Desc = "Vuruşların +%15 sert" },
        new Item { Id = "can1", Tab = Tab.Guc, Kind = Progress.Kind.Can, Value = .05f, Price = 600, Name = "Ekstra Can I", Desc = "Canın +%5 fazla" },
        new Item { Id = "can2", Tab = Tab.Guc, Kind = Progress.Kind.Can, Value = .10f, Price = 1500, Needs = "can1", Name = "Ekstra Can II", Desc = "Canın +%10 fazla" },
        new Item { Id = "can3", Tab = Tab.Guc, Kind = Progress.Kind.Can, Value = .15f, Price = 3500, Needs = "can2", Name = "Ekstra Can III", Desc = "Canın +%15 fazla" },
        new Item { Id = "defans1", Tab = Tab.Guc, Kind = Progress.Kind.Savunma, Value = .05f, Price = 700, Name = "Defans I", Desc = "%5 az hasar alırsın" },
        new Item { Id = "defans2", Tab = Tab.Guc, Kind = Progress.Kind.Savunma, Value = .10f, Price = 1800, Needs = "defans1", Name = "Defans II", Desc = "%10 az hasar alırsın" },
        new Item { Id = "super1", Tab = Tab.Guc, Kind = Progress.Kind.SuperDolum, Value = .15f, Price = 800, Name = "Süper Dolumu I", Desc = "Süper barın %15 hızlı dolar" },
        new Item { Id = "super2", Tab = Tab.Guc, Kind = Progress.Kind.SuperDolum, Value = .30f, Price = 2000, Needs = "super1", Name = "Süper Dolumu II", Desc = "Süper barın %30 hızlı dolar" },


        new Item { Id = "sus_altin", Tab = Tab.Sus, Kind = Progress.Kind.AltinEldiven, Price = 300, Name = "Altın Eldiven", Desc = "Parlayan altın eldivenler" },
        new Item { Id = "sus_alev", Tab = Tab.Sus, Kind = Progress.Kind.AlevEldiven, Price = 600, Name = "Alev Eldiven", Desc = "Yumruklarından alev saçılır" },
        new Item { Id = "sus_buz", Tab = Tab.Sus, Kind = Progress.Kind.BuzEldiven, Price = 600, Name = "Buz Eldiven", Desc = "Yumruklarından kar taneleri saçılır" },
        new Item { Id = "sus_pelerin", Tab = Tab.Sus, Kind = Progress.Kind.Pelerin, Price = 500, Name = "Şampiyon Pelerini", Desc = "Koşarken dalgalanan pelerin" },
        new Item { Id = "sus_kemer", Tab = Tab.Sus, Kind = Progress.Kind.Kemer, Price = 400, Name = "Şampiyon Kemeri", Desc = "Belinde altın kemer" },
        new Item { Id = "sus_aura", Tab = Tab.Sus, Kind = Progress.Kind.Aura, Price = 800, Name = "Yıldız Aurası", Desc = "Etrafında parlayan yıldızlar" },
        new Item { Id = "sus_tac", Tab = Tab.Sus, Kind = Progress.Kind.Tac, Price = 1200, Name = "Altın Taç", Desc = "Kafanda yüzen altın taç" },
        new Item { Id = "sus_dans", Tab = Tab.Sus, Kind = Progress.Kind.ZaferDansi, Price = 500, Name = "Zafer Dansı", Desc = "Raundu alınca havai fişekli dans" },
        new Item { Id = "aks_gozluk", Tab = Tab.Sus, Kind = Progress.Kind.Gozluk, Price = 350, Name = "Güneş Gözlüğü", Desc = "Havalı kara gözlük" },
        new Item { Id = "aks_biyik", Tab = Tab.Sus, Kind = Progress.Kind.Biyik, Price = 250, Name = "Pala Bıyık", Desc = "Kocaman kıvrık bıyık" },
        new Item { Id = "aks_papyon", Tab = Tab.Sus, Kind = Progress.Kind.Papyon, Price = 300, Name = "Papyon", Desc = "Kırmızı şık papyon" },
        new Item { Id = "aks_kulaklik", Tab = Tab.Sus, Kind = Progress.Kind.Kulaklik, Price = 450, Name = "Kulaklık", Desc = "Kocaman DJ kulaklığı" },
        new Item { Id = "aks_kolye", Tab = Tab.Sus, Kind = Progress.Kind.Kolye, Price = 700, Name = "Altın Kolye", Desc = "Boynunda parlayan zincir" },
        new Item { Id = "aks_hale", Tab = Tab.Sus, Kind = Progress.Kind.Hale, Price = 900, Name = "Melek Halesi", Desc = "Başının üstünde parlayan hale" },
        new Item { Id = "aks_boynuz", Tab = Tab.Sus, Kind = Progress.Kind.Boynuz, Price = 900, Name = "Şeytan Boynuzu", Desc = "Kafanda kırmızı boynuzlar" },
        new Item { Id = "aks_kanat", Tab = Tab.Sus, Kind = Progress.Kind.Kanat, Price = 1500, Name = "Kanatlar", Desc = "Sırtında çırpınan kanatlar" },
        new Item { Id = "aks_sapka", Tab = Tab.Sus, Kind = Progress.Kind.ParitiSapka, Price = 300, Name = "Parti Şapkası", Desc = "Sivri renkli parti şapkası" },
        new Item { Id = "aks_cicek", Tab = Tab.Sus, Kind = Progress.Kind.CicekTac, Price = 400, Name = "Çiçek Tacı", Desc = "Başında rengarenk çiçekler" },

    });

    /// Gerçek parayla altın paketleri (App Store'daki ürün kimlikleri).
    public class Pack { public string Id, Name; public int Gold, Kit = -1; public string Price = ""; }
    /// İlk 6 karakter açık; diğerleri ya hesap seviyesi gelince altınla ya da hemen gerçek parayla.
    public const int FreeKits = 6;
    public static int KitNeedLevel(int kit) => kit < FreeKits ? 0 : 2 + (kit - FreeKits);
    public static int KitGold(int kit) => kit < FreeKits ? 0 : 500 + (kit - FreeKits) * 150;
    static Item[] WithKits(Item[] baseItems)
    {
        var l = new List<Item>(baseItems);
        for (int k = FreeKits; k < CharacterKit.Count; k++)
            l.Add(new Item { Id = "kit" + k, Tab = Tab.Karakter, Kind = Progress.Kind.Karakter, Kit = k, Price = KitGold(k), NeedLv = KitNeedLevel(k), Name = CharacterKit.All[k].Name, Desc = CharacterKit.All[k].SuperName + " süperi" });
        return l.ToArray();
    }
    public static readonly Pack[] KitPacks = BuildKitPacks();
    static Pack[] BuildKitPacks()
    {
        var l = new List<Pack>();
        for (int k = FreeKits; k < CharacterKit.Count; k++) l.Add(new Pack { Id = "com.boksparti.oyun.kit" + k, Name = CharacterKit.All[k].Name, Kit = k });
        return l.ToArray();
    }
    public static Pack KitPack(int kit) { foreach (var p in KitPacks) if (p.Kit == kit) return p; return null; }
    public static readonly Pack[] Packs =
    {
        new Pack { Id = "com.boksparti.oyun.altin500", Name = "Bir Kese Altın", Gold = 500 },
        new Pack { Id = "com.boksparti.oyun.altin1200", Name = "Bir Sandık Altın", Gold = 1200 },
        new Pack { Id = "com.boksparti.oyun.altin3000", Name = "Altın Hazinesi", Gold = 3000 },
    };

    // ---- Kalıcı veri ----
    static int? gold;
    public static int Gold
    {
        get { if (gold == null) gold = PlayerPrefs.GetInt("boksAltin", 0); return gold.Value; }
        set { gold = Mathf.Max(0, value); PlayerPrefs.SetInt("boksAltin", gold.Value); PlayerPrefs.Save(); }
    }
    static readonly Dictionary<string, bool> owned = new Dictionary<string, bool>();
    /// Güç ve aksesuar karaktere özeldir: hangi karakter için alındıysa yalnız ona işler.
    public static int Kit = 0;
    static bool PerKit(string id) { var i = Find(id); return i != null && (i.Tab == Tab.Guc || i.Tab == Tab.Sus); }
    static string Key(string id) => PerKit(id) ? id + "_k" + Kit : id;
    public static bool Owns(string id)
    {
        if (Progress.Dev) return true;
        string k = Key(id);
        if (!owned.TryGetValue(k, out bool o)) owned[k] = o = PlayerPrefs.GetInt("boksSahip_" + k, 0) == 1;
        return o;
    }
    public static void GiveId(string id) => Give(id);
    static void Give(string id) { string k = Key(id); owned[k] = true; PlayerPrefs.SetInt("boksSahip_" + k, 1); PlayerPrefs.Save(); }

    /// Maç başına az altın (maç puanının dörtte biri): güç eşyaları emek ister.
    public static int GoldFor(int points) => Mathf.Max(15, Mathf.RoundToInt(points * .6f));

    /// Takılı vuruş stili (0 yok).
    public static int Style
    {
        get
        {
            int s = PlayerPrefs.GetInt("boksStil", -1), best = 0;
            foreach (var i in Items) if (i.Style > 0 && Unlocked(i)) { if (i.Style == s) return s; best = i.Style; }
            return s < 0 ? best : 0; // hiç seçmediyse açık olan en iyisi takılı
        }
        set { PlayerPrefs.SetInt("boksStil", value); PlayerPrefs.Save(); }
    }
    public static string StyleName(int s) { foreach (var i in Items) if (i.Style == s && s > 0) return i.Name; return "Yok"; }

    /// Zaten açık mı (puanla ya da satın alınarak)?
    public static bool Unlocked(Item i)
    {
        if (Owns(i.Id)) return true;
        if (i.Kit >= 0) return Progress.KitOpen(i.Kit);
        if (i.Level > 0 && Progress.Level >= i.Level) return true; // seviye atlayınca bedava
        if (i.Tab == Tab.Sus) return Progress.Has(i.Kind);
        return false;
    }
    public static bool Ready(Item i) => string.IsNullOrEmpty(i.Needs) || Owns(i.Needs);
    public static Item Find(string id) { foreach (var i in Items) if (i.Id == id) return i; return null; }

    /// Altınla satın al. Başarılıysa true.
    public static bool Buy(Item i)
    {
        if (Unlocked(i) || !Ready(i) || Gold < i.Price || Progress.Level < i.NeedLv) return false;
        Gold -= i.Price;
        Give(i.Id);
        if (i.Style > 0) Style = i.Style; // alınan stil hemen takılır
        return true;
    }

    /// Yumurtadan çıkan eşyayı bedava ver.
    public static void Grant(Item i) { Give(i.Id); if (i.Style > 0 && Style == 0) Style = i.Style; }

    /// Gerçek para ödemesi onaylandı.
    public static void Granted(string productId)
    {
        foreach (var p in Packs) if (p.Id == productId) { Gold += p.Gold; LastPack = p; PackAt = Time.unscaledTime; }
        foreach (var p in KitPacks) if (p.Id == productId) { Give("kit" + p.Kit); LastPack = p; PackAt = Time.unscaledTime; }
    }
    public static Pack LastPack; public static float PackAt = -99f;
}
