using System;
using System.Collections.Generic;
using UnityEngine;

/// Oyuncuyu geri getiren şeyler: günlük 3 hedef, giriş serisi, 10 galibiyette Şampiyon Yumurtası,
/// 4 saatte bir bedava yumurta. Yumurta kırılınca içinden rastgele ödül çıkar.
public static class Goals
{
    public enum Kind { Mac, Galibiyet, Nakavt, Ozel, Kombo, Firlat, Zor, Sampiyon }

    public class Goal { public Kind Kind; public int Need, Gold; public string Text; }
    static readonly Goal[] Pool =
    {
        new Goal { Kind = Kind.Mac, Need = 3, Gold = 90, Text = "3 maç oyna" },
        new Goal { Kind = Kind.Galibiyet, Need = 2, Gold = 130, Text = "2 maç kazan" },
        new Goal { Kind = Kind.Nakavt, Need = 6, Gold = 120, Text = "6 nakavt yap" },
        new Goal { Kind = Kind.Ozel, Need = 4, Gold = 120, Text = "Özel tutuşla 4 kez vur" },
        new Goal { Kind = Kind.Kombo, Need = 5, Gold = 130, Text = "5 kombo bitir" },
        new Goal { Kind = Kind.Firlat, Need = 6, Gold = 100, Text = "Fırlatmayla 6 kez vur" },
        new Goal { Kind = Kind.Zor, Need = 1, Gold = 180, Text = "Zor botlara karşı kazan" },
        new Goal { Kind = Kind.Sampiyon, Need = 1, Gold = 150, Text = "Herkes Tek'te şampiyon ol" },
    };

    static int Day => (int)(DateTime.Now.Date - new DateTime(2025, 1, 1)).TotalDays;
    static int I(string k, int d = 0) => PlayerPrefs.GetInt(k, d);
    static void Set(string k, int v) { PlayerPrefs.SetInt(k, v); PlayerPrefs.Save(); }

    /// Bugünün 3 hedefi (tarihe göre seçilir, gün dönünce yenilenir).
    public static Goal[] Today
    {
        get
        {
            Fresh();
            var r = new System.Random(Day * 7919);
            var list = new List<Goal>(Pool);
            var res = new Goal[3];
            for (int i = 0; i < 3; i++) { int k = r.Next(list.Count); res[i] = list[k]; list.RemoveAt(k); }
            return res;
        }
    }
    public static int Progress(int slot) { Fresh(); return I("boksHedef" + slot); }
    public static bool Claimed(int slot) { Fresh(); return I("boksHedefAl" + slot) == 1; }
    static void Fresh()
    {
        if (I("boksHedefGun", -1) == Day) return;
        Set("boksHedefGun", Day);
        for (int i = 0; i < 3; i++) { Set("boksHedef" + i, 0); Set("boksHedefAl" + i, 0); }
        Set("boksHedefBonus", 0);
    }

    /// Yerel oyuncunun yaptığı bir şeyi say.
    public static void Count(Kind k, int n = 1)
    {
        var t = Today;
        for (int i = 0; i < 3; i++)
            if (t[i].Kind == k && !Claimed(i)) Set("boksHedef" + i, Mathf.Min(t[i].Need, Progress(i) + n));
        if (k == Kind.Galibiyet)
        {
            Set("boksToplamGalibiyet", TotalWins + n);
            int w = I("boksGalibiyet") + n;
            if (w >= 10) { w -= 10; AddEgg(true); News = "10 galibiyet: ŞAMPİYON YUMURTASI kazandın!"; NewsAt = Time.unscaledTime; }
            Set("boksGalibiyet", w);
        }
        if (k == Kind.Mac) Set("boksCatlak", I("boksCatlak") + 1);
    }
    public static int TotalWins => I("boksToplamGalibiyet");
    public static int WinsToChampion => 10 - I("boksGalibiyet");

    public static bool Done(int slot) => Progress(slot) >= Today[slot].Need;
    /// Hedef ödülünü al. Üçü de alınınca bir yumurta hediye.
    public static int Claim(int slot)
    {
        if (!Done(slot) || Claimed(slot)) return 0;
        var g = Today[slot];
        Set("boksHedefAl" + slot, 1);
        Shop.Gold += g.Gold;
        if (Claimed(0) && Claimed(1) && Claimed(2) && I("boksHedefBonus") == 0) { Set("boksHedefBonus", 1); AddEgg(false); News = "Günün tüm hedefleri: SÜRPRİZ YUMURTA!"; NewsAt = Time.unscaledTime; }
        return g.Gold;
    }

    // ---- Giriş serisi ----
    public static readonly int[] StreakGold = { 40, 60, 80, 100, 120, 160, 0 }; // 7. gün: Şampiyon Yumurtası
    public static int Streak => I("boksSeri", 0);
    /// Bugün ödül alınabilir mi?
    public static bool StreakReady => I("boksSeriGun", -9) != Day;
    public static string ClaimStreak()
    {
        if (!StreakReady) return "";
        int last = I("boksSeriGun", -9), s = last == Day - 1 ? Streak % 7 + 1 : 1;
        Set("boksSeri", s); Set("boksSeriGun", Day);
        if (s == 7) { AddEgg(true); return "7. gün: ŞAMPİYON YUMURTASI!"; }
        Shop.Gold += StreakGold[s - 1];
        return s + ". gün: +" + StreakGold[s - 1] + " altın";
    }

    // ---- Yumurtalar ----
    public const int MaxEggs = 4;
    public static int Eggs => I("boksYumurta");
    public static int GoldEggs => I("boksAltinYumurta");
    public static void Gift(bool gold) => AddEgg(gold);
    static void AddEgg(bool gold)
    {
        if (Eggs + GoldEggs >= MaxEggs) { Shop.Gold += gold ? 350 : 120; return; } // yuva dolu: altın ver
        if (gold) Set("boksAltinYumurta", GoldEggs + 1); else Set("boksYumurta", Eggs + 1);
    }
    /// Bedava yumurta: 4 saatte bir (bekleyen tek).
    const int FreeEvery = 4 * 3600;
    static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static long FreeLeft { get { long at = long.Parse(PlayerPrefs.GetString("boksBedava", "0")); return Math.Max(0, at + FreeEvery - Now); } }
    public static bool FreeReady => FreeLeft <= 0;
    public static bool TakeFree() { if (!FreeReady) return false; PlayerPrefs.SetString("boksBedava", Now.ToString()); AddEgg(false); return true; }
    /// 4 maçta bir yumurta çatlar.
    public static int Cracks => I("boksCatlak") % 4;
    public static void CheckCracks() { int c = I("boksCatlak"); if (c >= 4) { Set("boksCatlak", c - 4); AddEgg(false); News = "4 maç oynadın: SÜRPRİZ YUMURTA!"; NewsAt = Time.unscaledTime; } }

    public static string News = ""; public static float NewsAt = -99f;

    public class Prize { public string Title, Sub; public Color Color; public int Rarity; }
    /// Yumurtayı kır: rastgele ödül. Altın yumurtada şans daha yüksek.
    public static Prize Open(bool gold, int pick)
    {
        if (gold) { if (GoldEggs <= 0) return null; Set("boksAltinYumurta", GoldEggs - 1); }
        else { if (Eggs <= 0) return null; Set("boksYumurta", Eggs - 1); }
        float r = UnityEngine.Random.value * (gold ? .55f : 1f); // altın yumurta enderlere kayar
        if (r < .05f) { var k = Locked(Shop.Tab.Karakter); if (k != null) return Give(k, "YENİ KARAKTER!", 3); }
        if (r < .12f) { var k = Locked(Shop.Tab.Stil); if (k != null) return Give(k, "VURUŞ STİLİ!", 2); }
        if (r < .28f) { var k = Locked(Shop.Tab.Sus); if (k != null) return Give(k, "YENİ SÜS!", 2); }
        if (r < .5f)
        {
            int xp = gold ? 160 : 80; global::Progress.AddKitXp(pick, xp);
            return new Prize { Title = "+" + xp + " KARAKTER XP", Sub = CharacterKit.Get(pick).Name + " güçleniyor", Color = new Color(.4f, 1f, .6f), Rarity = 1 };
        }
        int g = gold ? UnityEngine.Random.Range(300, 700) : UnityEngine.Random.Range(100, 300);
        Shop.Gold += g;
        return new Prize { Title = "+" + g + " ALTIN", Sub = "Mağazada harca", Color = new Color(1f, .82f, .25f), Rarity = 0 };
    }
    static Shop.Item Locked(Shop.Tab tab)
    {
        var l = new List<Shop.Item>();
        foreach (var i in Shop.Items) if (i.Tab == tab && !Shop.Unlocked(i)) l.Add(i);
        return l.Count == 0 ? null : l[UnityEngine.Random.Range(0, l.Count)];
    }
    static Prize Give(Shop.Item i, string title, int rarity)
    {
        Shop.Grant(i);
        return new Prize { Title = title, Sub = i.Name, Color = rarity == 3 ? new Color(1f, .45f, 1f) : new Color(.45f, .8f, 1f), Rarity = rarity };
    }
}
