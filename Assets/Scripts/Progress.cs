using System.Collections.Generic;
using UnityEngine;

/// Oynadıkça puan birikir; puanla yeni karakterler ve süsler açılır. Telefonda kalıcı (PlayerPrefs).
public static class Progress
{
    public enum Kind { Karakter, AltinEldiven, Kemer, Aura, Tac, Vurus, Can, Savunma, AlevEldiven, BuzEldiven, Pelerin, ZaferDansi, SuperDolum, Stil, Zincir, Gozluk, Biyik, Papyon, Kulaklik, Kolye, Hale, Boynuz, Kanat, ParitiSapka, CicekTac }

    public class Reward
    {
        public int Need, Gold, Egg; public string Name, Desc; // Egg: 1 sürpriz, 2 şampiyon
    }

    /// Yıldız yolu: yıldız topladıkça ALTIN ve YUMURTA verir (güç ve aksesuar mağazadan, ana karaktere alınır).
    public static readonly Reward[] All =
    {
        new Reward { Need = 60, Gold = 100, Name = "100 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 150, Gold = 140, Name = "140 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 260, Egg = 1, Name = "Sürpriz Yumurta", Desc = "Kırınca içinden ödül çıkar" },
        new Reward { Need = 400, Gold = 220, Name = "220 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 560, Gold = 260, Name = "260 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 750, Egg = 2, Name = "Şampiyon Yumurtası", Desc = "Kırınca içinden ödül çıkar" },
        new Reward { Need = 960, Gold = 340, Name = "340 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 1200, Gold = 380, Name = "380 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 1450, Egg = 1, Name = "Sürpriz Yumurta", Desc = "Kırınca içinden ödül çıkar" },
        new Reward { Need = 1750, Gold = 460, Name = "460 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 2100, Gold = 500, Name = "500 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 2500, Egg = 2, Name = "Şampiyon Yumurtası", Desc = "Kırınca içinden ödül çıkar" },
        new Reward { Need = 2950, Gold = 580, Name = "580 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 3450, Gold = 620, Name = "620 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 4000, Egg = 1, Name = "Sürpriz Yumurta", Desc = "Kırınca içinden ödül çıkar" },
        new Reward { Need = 4600, Gold = 700, Name = "700 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 5300, Gold = 740, Name = "740 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 6100, Egg = 2, Name = "Şampiyon Yumurtası", Desc = "Kırınca içinden ödül çıkar" },
        new Reward { Need = 7000, Gold = 820, Name = "820 Altın", Desc = "Ana karakterin için harca" },
        new Reward { Need = 8000, Gold = 860, Name = "860 Altın", Desc = "Ana karakterin için harca" },
    };

    const string Key = "boksPuan";
    static int? cache;
    public static int Points
    {
        get { if (cache == null) cache = PlayerPrefs.GetInt(Key, 0); return cache.Value; }
        private set { cache = value; PlayerPrefs.SetInt(Key, value); PlayerPrefs.Save(); }
    }

    /// Test ve sıfırlama için.
    public static void Set(int p) => Points = Mathf.Max(0, p);

    public static int NeedForKit(int kit)
    {
        return 0;
    }
    public static bool KitOpen(int kit) => Dev || Owner || kit < Shop.FreeKits || Shop.Owns("kit" + kit);
    public static bool Has(Kind k)
    {
        if (Dev) return true;
        foreach (var i in Shop.Items) if (i.Kind == k && i.Kit < 0 && Shop.Owns(i.Id)) return true;
        return false;
    }

    /// Puanla açılan seviye + mağazadan alınan seviye.
    public static float Bonus(Kind k)
    {
        float v = 0f, s = 0f;
        foreach (var i in Shop.Items) if (i.Kind == k && Shop.Owns(i.Id)) s = Mathf.Max(s, i.Value);
        return v + s;
    }
    /// Oyuncu seviyesi: her 100 puanda bir artar (en çok 30).
    /// Seviye atlamak gittikçe zorlaşır: L'ye çıkmak için toplam 150·(L-1) + 40·(L-1)·(L-2) puan.
    public static int NeedForLevel(int l) => l <= 1 ? 0 : 150 * (l - 1) + 40 * (l - 1) * (l - 2);
    public static int Level { get { if (Dev) return MaxLevel; int l = 1; while (l < MaxLevel && Points >= NeedForLevel(l + 1)) l++; return l; } }
    public const int MaxLevel = 30;
    /// Hesap seviyesinin kesri (sonraki seviyeye).
    public static float LevelFrac { get { int l = Level; if (l >= MaxLevel) return 1f; int a = NeedForLevel(l), b = NeedForLevel(l + 1); return Mathf.Clamp01((Points - a) / (float)(b - a)); } }

    // ---- Her karakterin kendi seviyesi: o karakterle oynadıkça artar ----
    public const int KitMax = 20, KitStep = 80;
    public static int KitXp(int kit) => PlayerPrefs.GetInt("boksKitXp_" + kit, 0);
    /// Karakter seviyesi de yavaşlar: n'den n+1'e 120 + 60·(n-1) XP.
    public static int KitNeed(int n) => n <= 1 ? 0 : 120 * (n - 1) + 30 * (n - 1) * (n - 2);
    public static int KitLevel(int kit) { if (Dev) return KitMax; int x = KitXp(kit), l = 1; while (l < KitMax && x >= KitNeed(l + 1)) l++; return l; }
    public static float KitFrac(int kit) { int l = KitLevel(kit); if (l >= KitMax) return 1f; int a = KitNeed(l), b = KitNeed(l + 1); return Mathf.Clamp01((KitXp(kit) - a) / (float)(b - a)); }
    /// Özel hareket kademesi: 1 (başta), 2 (Sv 5), 3 (Sv 12).
    public static int Tier(int kit) { int l = KitLevel(kit); return l >= 12 ? 3 : l >= 5 ? 2 : 1; }
    /// Karakter seviyesi başına vuruş %1 sertleşir.
    public static float KitPower(int kit) => (KitLevel(kit) - 1) * .01f;
    public static int KitUp = -1, KitUpLevel;
    public static void AddKitXp(int kit, int xp)
    {
        if (kit < 0 || xp <= 0) return;
        int before = KitLevel(kit);
        PlayerPrefs.SetInt("boksKitXp_" + kit, KitXp(kit) + xp); PlayerPrefs.Save();
        if (KitLevel(kit) > before) { KitUp = kit; KitUpLevel = KitLevel(kit); } else KitUp = -1;
    }

    public static float PowerMul => 1f + Bonus(Kind.Vurus);
    public static float PowerFor(int kit) => PowerMul + KitPower(kit);
    public static float HpMul => 1f + Bonus(Kind.Can);
    public static float ArmorMul => 1f - Mathf.Min(.4f, Bonus(Kind.Savunma));
    public static float SuperMul => 1f + Bonus(Kind.SuperDolum);
    /// Özel vuruş kaç kişiye gider: karakter kademesi kadar (ya da mağazadan alınan zincir).
    public static int SigTargets(int kit) => Mathf.Max(Tier(kit), 1 + Mathf.RoundToInt(Bonus(Kind.Zincir)));

    /// Gizli geliştirici modu: menüde başlığa 5 kez dokununca her şey açılır (yalnız bu telefonda).
#if BOKS_SAHIP || UNITY_EDITOR || DEVELOPMENT_BUILD
    public const bool DevAllowed = true;
#else
    public const bool DevAllowed = false; // App Store sürümünde gizli mod yok
#endif
    public static bool Dev { get { if (!DevAllowed) return false; if (dev == null) dev = PlayerPrefs.GetInt("boksHepsi", 0) == 1; return dev.Value; } set { dev = value; PlayerPrefs.SetInt("boksHepsi", value ? 1 : 0); PlayerPrefs.Save(); } }
    /// Sahibin telefonu: bütün karakterler açık, ama seviye/puan/altın/vuruşlar sıfırdan.
    public static bool Owner => PlayerPrefs.GetInt("boksKarakterAcik", 0) == 1;
    /// Oyun açılırken en başta çağrılır.
    public static void OwnerSetup()
    {
#if BOKS_SAHIP
        if (PlayerPrefs.GetInt("boksSahip2", 0) == 0)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt("boksSahip", 1); PlayerPrefs.SetInt("boksSahip2", 1); PlayerPrefs.SetInt("boksKarakterAcik", 1);
            PlayerPrefs.Save(); cache = null; dev = null;
        }
        // test edenlere bir kez 1.000.000 altın (hiçbir şey alınmış gelmez, istediğini kendisi alır)
        if (PlayerPrefs.GetInt("boksMilyonAltin", 0) == 0)
        {
            PlayerPrefs.SetInt("boksMilyonAltin", 1);
            PlayerPrefs.SetInt("boksAltin", 1000000);
            PlayerPrefs.Save();
        }
#endif
    }
    static bool? dev;
    /// Giyilen eldiven: açılanların en yenisi (0 yok, 1 altın, 2 alev, 3 buz).
    public static int Glove => Has(Kind.BuzEldiven) ? 3 : Has(Kind.AlevEldiven) ? 2 : Has(Kind.AltinEldiven) ? 1 : 0;

    public static Reward Next { get { foreach (var r in All) if (Points < r.Need) return r; return null; } }
    public static Reward Prev { get { Reward p = null; foreach (var r in All) if (Points >= r.Need) p = r; return p; } }

    // Son maçın haberi (Hud gösterir)
    public static int LastGain, LastGold, LevelUp;
    public static readonly List<Reward> LastOpened = new List<Reward>();
    public static float NewsAt = -99f;

    public static void Add(int pts)
    {
        if (pts <= 0) return;
        Shop.Gold += LastGold = Shop.GoldFor(pts);
        int before = Points, lvBefore = Level;
        Points = before + pts;
        LevelUp = Level > lvBefore ? Level : 0;
        LastGain = pts; LastOpened.Clear(); NewsAt = Time.unscaledTime;
        foreach (var r in All) if (before < r.Need && Points >= r.Need)
        {
            LastOpened.Add(r);
            if (r.Gold > 0) Shop.Gold += r.Gold;
            if (r.Egg > 0) Goals.Gift(r.Egg == 2);
        }
    }

    /// Maç sonu: katılım + kazanılan raunt + şampiyonluk + nakavtlar.
    public static int MatchPoints(bool champion, int roundsWon, int knockouts, int people)
        => 25 + roundsWon * 12 + knockouts * 6 + (champion ? 40 + Mathf.Max(0, people - 2) * 5 : 0);
}
