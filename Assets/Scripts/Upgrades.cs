using UnityEngine;

/// Her karakterin her hareketi ayrı ayrı yükseltilir: altınla seviye al, hareket güçlenir.
/// Seviye n'yi almak için karakterin n. seviyede olması gerekir (o karakterle oynadıkça açılır).
public static class Upgrades
{
    public enum Up { Yumruk, Tekme, AgirYumruk, Celme, KomboYumruk, KomboTekme, Firlat, OzelTutus, Super, Gard, Kacis, Can, Tuzak }
    public const int Count = 13, Max = 5;
    /// Özel hareketler: her yükseltme yeni bir versiyon (yeni ad + yeni etki).
    public static bool Special(Up u) => u >= Up.KomboYumruk && u <= Up.Super || u == Up.Tuzak;
    public static readonly string[] Prefix = { "", "GÜÇLÜ ", "ALEVLİ ", "ŞİMŞEKLİ ", "DEV ", "EFSANE " };

    public static int Level(int kit, Up u) => Mathf.Clamp(PlayerPrefs.GetInt("boksYuk_" + kit + "_" + (int)u, 0), 0, Max);
    public static int[] Levels(int kit) { var a = new int[Count]; for (int i = 0; i < Count; i++) a[i] = Level(kit, (Up)i); return a; }
    public static int Price(Up u, int lv) => Mathf.RoundToInt((Special(u) ? 180f : 80f) * Mathf.Pow(lv + 1, 1.6f) / 10f) * 10;
    /// Özel hareketin yeni versiyonu yalnız bu karakter seviyelerinde açılır (her seviyede değil).
    public static readonly int[] SpecialAt = { 3, 7, 11, 15, 19 };
    /// Seviye n'yi almak için gereken karakter seviyesi.
    public static int NeedKitLevel(Up u, int lv) => Special(u) ? SpecialAt[Mathf.Clamp(lv, 0, Max - 1)] : lv * 2 + 1;
    /// Karakter seviyesi gelmeden almak: 3 katı altın (hemen al).
    public static bool Early(int kit, Up u) => Progress.KitLevel(kit) < NeedKitLevel(u, Level(kit, u));
    public static int Cost(int kit, Up u) => Price(u, Level(kit, u)) * (Early(kit, u) ? 3 : 1);
    public static bool CanBuy(int kit, Up u, out string why)
    {
        int lv = Level(kit, u);
        if (lv >= Max) { why = "EN ÜST"; return false; }
        if (Shop.Gold < Cost(kit, u)) { why = "Altın yetmiyor"; return false; }
        why = ""; return true;
    }
    public static bool Buy(int kit, Up u)
    {
        if (!CanBuy(kit, u, out _)) return false;
        int lv = Level(kit, u);
        Shop.Gold -= Cost(kit, u);
        PlayerPrefs.SetInt("boksYuk_" + kit + "_" + (int)u, lv + 1); PlayerPrefs.Save();
        return true;
    }

    /// Seviye başına kazanç (yüzde olarak gösterilir).
    public static float Step(Up u) => Special(u) ? .2f : u == Up.Gard || u == Up.Kacis ? .08f : u == Up.Can ? .06f : .1f;
    /// Hasar / can çarpanı (gard ve kaçışta azaltma).
    public static float Mul(int[] lv, Up u) => lv == null ? 1f : (u == Up.Gard || u == Up.Kacis ? 1f - Step(u) * lv[(int)u] : 1f + Step(u) * lv[(int)u]);

    /// Hareketin bu karaktere özel adı.
    public static string Name(int kit, Up u)
    {
        var k = CharacterKit.Get(kit); var st = FightStyle.For(k);
        switch (u)
        {
            case Up.Yumruk: return "Yumruk";
            case Up.Tekme: return st.SpinKick ? "Dönerek Tekme" : "Tekme";
            case Up.AgirYumruk: return "Ağır Yumruk";
            case Up.Celme: return "Çelme";
            case Up.KomboYumruk: return st.Punch;
            case Up.KomboTekme: return st.Kick;
            case Up.Firlat: return Gear.ShotFor(k).Name;
            case Up.Tuzak: return Gear.TrapFor(k).Name;
            case Up.OzelTutus: return SigMove.For(k).Name;
            case Up.Super: return k.SuperName;
            case Up.Gard: return "Gard";
            case Up.Kacis: return "Kaçış";
            default: return "Can";
        }
    }
    /// Versiyonlu ad: "ALEVLİ BİN KESİK".
    public static string VersionName(int kit, Up u, int v) => Special(u) ? PrefixFor(kit, v) + Name(kit, u).ToUpper() : Name(kit, u);
    // ---- Karaktere özel gelişim: 2. ve 3. aşama karakterin kendi elementleriyle gelir ----
    static readonly string[] ElemAdj = { "", "ALEVLİ ", "BUZLU ", "ŞİMŞEKLİ ", "KASIRGA ", "ZEHİRLİ ", "YAPIŞKAN ", "FIRLATAN ", "VAMPİR ", "SERSEMLETEN ", "PATLAYICI ", "KESKİN " };
    static readonly string[] ElemNoun = { "", "ateş topu", "buz topu", "şimşek", "kasırga", "zehir bulutu", "yapışkan top", "fırlatan dalga", "can emen küre", "sersemleten dalga", "patlama", "keskin darbe" };
    static readonly System.Collections.Generic.Dictionary<int, int[]> elemCache = new System.Collections.Generic.Dictionary<int, int[]>();
    /// Karakterin element sırası (kendi 3 vuruş stilinden): slot 0 → 2. aşama, slot 1 → 3. aşama.
    public static int Elem(int kit, int slot)
    {
        if (!elemCache.TryGetValue(kit, out var e)) { var t = KitStyles.For(kit); e = new[] { t[0].Effect, t[1].Effect, t[2].Effect }; elemCache[kit] = e; }
        return e[Mathf.Clamp(slot, 0, 2)];
    }
    public static string PrefixFor(int kit, int v) => v == 2 ? ElemAdj[Elem(kit, 0)] : v == 3 ? ElemAdj[Elem(kit, 1)] : Prefix[Mathf.Clamp(v, 0, Max)];
    public static string ElemName(int kit, int slot) => ElemNoun[Elem(kit, slot)];
    /// Süperin etki alanı (metre): gelişince genişler.
    public static float SuperRange(int v) => 2.4f + .35f * Mathf.Clamp(v, 0, Max);

    /// Özel hareketin v. aşamasının getirdiği yenilik (karaktere göre).
    public static string VersionAdds(int kit, Up u, int v)
    {
        string e0 = ElemName(kit, 0), e1 = ElemName(kit, 1);
        switch (u)
        {
            case Up.KomboYumruk:
                return new[] { "2 vuruş + bitiriş", "3 vuruş · %20 sert", "4 vuruş · dönen tekme bitirişi · + " + e0, "5 vuruş · röveşata bitirişi · + " + e1, "6 vuruş · dev yumruklar · + yer sarsıntısı", "7 vuruş · çift bitiriş · + altın patlama" }[v];
            case Up.KomboTekme:
                return new[] { "2 vuruş + bitiriş", "3 vuruş · %20 sert", "4 vuruş · çift yumruk bitirişi · + " + e0, "5 vuruş · uçuran aparkat bitirişi · + " + e1, "6 vuruş · dev yumruklar · + yer sarsıntısı", "7 vuruş · çift bitiriş · + altın patlama" }[v];
            case Up.Firlat:
                return new[] { "1 atış", "%20 sert", "2 atış birden · + " + e0, "+ " + e1, "3 atış birden · + yer sarsıntısı", "Dev atış · + altın patlama" }[v];
            case Up.Tuzak:
                return new[] { "Raunt başına 2 tuzak", "%20 sert", "Raunt başına 3 tuzak · %40 sert", "Daha geniş tuzak", "Raunt başına 4 tuzak", "Altın tuzak 2 kez çalışır · 2 kat sert" }[v];
            case Up.OzelTutus:
                return new[] { "Tek rakibe", "%20 sert", "+ " + e0, "2 kişiye zincir · + " + e1, "Çok uzağa atar · + yer sarsıntısı", "3 kişiye zincir · + altın patlama" }[v];
            case Up.Super:
                return new[] { "Dar alan: " + SuperRange(0).ToString("0.0") + " m", "Alan " + SuperRange(1).ToString("0.0") + " m · %20 sert", "Alan " + SuperRange(2).ToString("0.0") + " m · + " + e0, "Alan " + SuperRange(3).ToString("0.0") + " m · + " + e1, "Alan " + SuperRange(4).ToString("0.0") + " m · + yer sarsıntısı", "Alan " + SuperRange(5).ToString("0.0") + " m · + altın patlama" }[v];
        }
        return "";
    }
    public static string What(Up u, int lv)
    {
        if (Special(u)) return "";
        int p = Mathf.RoundToInt(Step(u) * lv * 100);
        switch (u)
        {
            case Up.Gard: return "Gardda %" + p + " az hasar";
            case Up.Kacis: return "Kaçış %" + p + " çabuk dolar";
            case Up.Can: return "Can +%" + p;
            default: return "Hasar +%" + p;
        }
    }

    /// Önizleme için tek rakibe tahmini toplam hasar (oyundaki formüllerle aynı).
    public static float DemoDamage(int kit, Up u, int v, out string how)
    {
        var k = CharacterKit.Get(kit); var st = FightStyle.For(kit);
        float kp = k.Power * (1f + Progress.KitPower(kit)), U = 1f + Step(u) * v;
        how = "";
        float ex = VerExtras.Bonus(v) * kp; // ateş topu, yıldırım, sarsıntı, altın patlama
        switch (u)
        {
            case Up.KomboYumruk: case Up.KomboTekme:
            {
                bool kickFirst = u == Up.KomboTekme;
                int hits = 2 + v; // ilk halinde 2 vuruş; her gelişim +1
                float d = 8f * kp * U * (v >= 2 ? 1.1f : 1f);
                for (int i = 0; i < hits; i++) d += (Fighter.ComboKickAt(kickFirst, i, hits) ? 2.6f : 2.1f) * kp * U;
                how = (hits + 1) + " vuruş"; return d + ex;
            }
            case Up.Firlat:
            {
                int n = 1 + (v >= 2 ? 1 : 0) + (v >= 4 ? 1 : 0);
                how = n + " atış"; return n * 7f * kp * U * (v >= 5 ? 1.6f : 1f) + ex;
            }
            case Up.OzelTutus: how = v >= 5 ? "3 kişiye zincir" : v >= 3 ? "2 kişiye zincir" : "tek rakip"; return 14f * kp * U * (v >= 2 ? 1.08f : 1f) + ex;
            case Up.Super: how = "tek hamle"; return 14f * kp * U * (v >= 5 ? 1.2f : 1f) + ex;
            case Up.Tuzak:
            {
                var t = Gear.TrapFor(kit);
                float b = t.Kind == Gear.TrapKind.Mayin ? 10f : t.Kind == Gear.TrapKind.Diken ? 8f : t.Kind == Gear.TrapKind.Kapan ? 6f : t.Kind == Gear.TrapKind.Kaygan ? 4f : 2f;
                int n = 2 + (v >= 2 ? 1 : 0) + (v >= 4 ? 1 : 0);
                how = n + " tuzak hakkı"; return b * kp * U * (v >= 5 ? 2f : 1f);
            }
        }
        how = ""; return 0f;
    }
}
