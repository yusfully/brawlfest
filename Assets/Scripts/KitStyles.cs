using UnityEngine;

/// Her karakterin kendine has 3 vuruş stili. Karakter seviyesi yükselince bedava açılır ya da altınla alınır.
public static class KitStyles
{
    /// Bir stil: Effect = Shop.Ates…; ilk 3'ü karaktere özel (adı ona göre), diğerleri genel.
    public class Hit { public int Kit, Effect; public bool Own; public int FreeAt; public string Name; }
    public const int MaxLv = 5;
    static readonly string[] Generic = { "", "Ateş Yumruğu", "Buz Yumruğu", "Elektrik Yumruğu", "Kasırga Tekmesi", "Zehirli Vuruş", "Yapışkan Eldiven", "Havaya Fırlatma", "Can Emici", "Sersemleten Vuruş", "Patlayan Yumruk", "Kritik Vuruş" };
    public static readonly int[] FreeLevels = { 3, 8, 14 };
    const int A = Shop.Ates, B = Shop.Buz, E = Shop.Elektrik, K = Shop.Kasirga, Z = Shop.Zehir, Y = Shop.Yapiskan, F = Shop.Firlatan, V = Shop.Vampir, S = Shop.Sersem, P = Shop.Patlama, C = Shop.Kritik;

    /// CharacterKit.All ile aynı sıra: her karaktere 3 stil (ad, etki).
    static readonly (string, int)[][] Table =
    {
        new[] { ("Altıpatlar Yumruğu", C), ("Kement Düğümü", Y), ("Rodeo Fırlatışı", F) },          // Kovboy Patates
        new[] { ("Jalapeno Yumruğu", A), ("Ekşi Salamura", Z), ("Pinyata Patlaması", P) },         // Meksikalı Turşu
        new[] { ("Ribaund Aparkatı", F), ("Üçlük Atış", C), ("Smaç Tekmesi", K) },                  // Basketçi Domates
        new[] { ("El Bombası", P), ("Şok Copu", E), ("Limon Sıkma", Z) },                           // Asker Limon
        new[] { ("Çöl Rüzgarı", K), ("Güneş Çarpması", S), ("Bataklık Kumu", Y) },                  // Çöl Beyi Yumurta
        new[] { ("Kızgın Tava", A), ("Eriyen Peynir", Y), ("Mısır Patlağı", P) },                   // Aşçı Kaşar
        new[] { ("Sıfır Yerçekimi", F), ("Lazer Yumruk", E), ("Uzay Ayazı", B) },                   // Astronot Patlıcan
        new[] { ("Kalkan Kafası", S), ("Kuzey Ayazı", B), ("Ejder Baltası", A) },                   // Viking Tofu
        new[] { ("Zehirli Shuriken", Z), ("Gölge Darbesi", C), ("Basınç Noktası", S) },             // Ninja Zeytin
        new[] { ("Hazine Yağması", V), ("Fırtınalı Deniz", K), ("Top Güllesi", P) },                // Korsan Muz
        new[] { ("Bas Düşüşü", S), ("Disko Şoku", E), ("Scratch Geri Sar", Y) },                    // DJ Mantar
        new[] { ("Kan Nakli", V), ("Yanlış Reçete", Z), ("Narkoz", B) },                            // Doktor Brokoli
        new[] { ("Göbek İtişi", F), ("Ring Sarsıntısı", S), ("Çekirdek Yağmuru", P) },              // Sumo Karpuz
        new[] { ("Uçan Terlik", C), ("Oklava Darbesi", S), ("Kulaktan Tutma", Y) },                 // Terlikli Teyze
        new[] { ("Kömür Ateşi", A), ("Döner Bıçağı", K), ("Acı Sos", Z) },                          // Dönerci Biber
        new[] { ("Vergi Tahsili", V), ("Kraliyet Asası", E), ("Taht Fırlatışı", F) },               // Kral Ananas
        new[] { ("Elektro Gitar", E), ("Amfi Patlaması", P), ("Kafa Sallama", S) },                 // Rockçı Havuç
        new[] { ("Falso Şut", K), ("Kafa Topu", F), ("Penaltı", C) },                               // Futbolcu Köfte
        new[] { ("Buz Büyüsü", B), ("Sarımsak Kokusu", Z), ("Ruh Emici", V) },                      // Büyücü Sarımsak
        new[] { ("As Vuruşu", C), ("File Önü", Y), ("Lob Atışı", F) },                              // Tenisçi Turp
        new[] { ("Sallanan Yumruk", S), ("Hıçkırık Patlaması", P), ("Sendeleyen Tekme", K) },        // Sersem Üzüm
        new[] { ("Göbek Yumruğu", F), ("Gaz Bulutu", Z), ("Nohut Yağmuru", P) },                    // Şişko Nohut
        new[] { ("Viral Yumruk", E), ("Fıstık Kreması", Y), ("Beğeni Patlaması", C) },               // Çikolata
    };

    /// Karakterin 11 stili: önce kendine özel 3'ü, sonra kalanlar.
    public static Hit[] For(int kit)
    {
        var t = Table[Mathf.Clamp(kit, 0, Table.Length - 1)];
        var res = new System.Collections.Generic.List<Hit>();
        for (int i = 0; i < t.Length; i++) res.Add(new Hit { Kit = kit, Name = t[i].Item1, Effect = t[i].Item2, Own = true, FreeAt = FreeLevels[i] });
        for (int e = 1; e <= 11; e++) { bool have = false; foreach (var h in res) have |= h.Effect == e; if (!have) res.Add(new Hit { Kit = kit, Name = Generic[e], Effect = e }); }
        return res.ToArray();
    }
    public static Hit Find(int kit, int effect) { foreach (var h in For(kit)) if (h.Effect == effect) return h; return null; }

    /// Stil seviyesi (0 = yok). Karaktere özel olanlar karakter seviyesiyle Sv 1 bedava gelir.
    public static int Level(Hit h)
    {
        int lv = PlayerPrefs.GetInt("boksStilSv_" + h.Kit + "_" + h.Effect, 0);
        if (lv == 0 && (Progress.Dev || h.Own && Progress.KitLevel(h.Kit) >= h.FreeAt)) lv = 1;
        return Mathf.Clamp(lv, 0, MaxLv);
    }
    public static bool Unlocked(Hit h) => Level(h) > 0;
    public static int Price(Hit h, int lv) => (h.Own ? 500 : 800) * (lv + 1);
    public static bool Buy(Hit h)
    {
        int lv = Level(h);
        if (lv >= MaxLv || Shop.Gold < Price(h, lv)) return false;
        Shop.Gold -= Price(h, lv);
        PlayerPrefs.SetInt("boksStilSv_" + h.Kit + "_" + h.Effect, lv + 1); PlayerPrefs.Save();
        if (lv == 0) Equip(h.Kit, h.Effect);
        return true;
    }

    /// Takılı stilin etkisi (Shop.Ates…), 0 yok. Hiç seçilmediyse açık olan ilk özel stil.
    public static int Equipped(int kit)
    {
        int e = PlayerPrefs.GetInt("boksStilK" + kit, -1);
        if (e == 0) return 0;
        if (e > 0) { var h = Find(kit, e); if (h != null && Unlocked(h)) return e; }
        foreach (var h in For(kit)) if (Unlocked(h)) return h.Effect;
        return 0;
    }
    public static void Equip(int kit, int effect) { PlayerPrefs.SetInt("boksStilK" + kit, effect); PlayerPrefs.Save(); }
    public static int EffectFor(int kit) => Equipped(kit);
    public static int LevelFor(int kit) { int e = Equipped(kit); return e > 0 ? Level(Find(kit, e)) : 0; }

    public static string EffectDesc(int e) => EffectDesc(e, 1);
    public static string EffectDesc(int e, int lv)
    {
        lv = Mathf.Max(1, lv); int L = lv - 1;
        switch (e)
        {
            case Shop.Ates: return "Ağır vuruş yakar: +%" + (15 + 5 * L) + " hasar";
            case Shop.Buz: return "Rakip " + (1f + .3f * L).ToString("0.#") + " sn yavaşlar";
            case Shop.Elektrik: return "Ağır vuruş " + (.35f + .08f * L).ToString("0.##") + " sn çarpar";
            case Shop.Kasirga: return "Tekmeler %" + (30 + 10 * L) + " uzağa savurur";
            case Shop.Zehir: return "Rakip " + (2f + .5f * L).ToString("0.#") + " sn zehirlenir";
            case Shop.Yapiskan: return "Rakip uçmaz, seri devam: +%" + (8 + 3 * L) + " hasar";
            case Shop.Firlatan: return "Ağır vuruş havaya fırlatır (güç " + (7 + L) + ")";
            case Shop.Vampir: return "Hasarın %" + (20 + 5 * L) + "'si canına eklenir";
            case Shop.Sersem: return "Ağır vuruşta %" + (30 + 7 * L) + " şansla baş döner";
            case Shop.Patlama: return "Ağır vuruş yanındakilere %" + (40 + 10 * L) + " patlar";
            case Shop.Kritik: return "%" + (18 + 4 * L) + " şansla KRİTİK: 1,8 kat";
        }
        return "";
    }
    public static Color EffectColor(int e)
    {
        switch (e)
        {
            case Shop.Ates: return new Color(1f, .45f, .1f);
            case Shop.Buz: return new Color(.6f, .9f, 1f);
            case Shop.Elektrik: return new Color(1f, .95f, .3f);
            case Shop.Kasirga: return new Color(.6f, 1f, .85f);
            case Shop.Zehir: return new Color(.55f, 1f, .3f);
            case Shop.Yapiskan: return new Color(1f, .6f, .9f);
            case Shop.Firlatan: return new Color(.5f, .7f, 1f);
            case Shop.Vampir: return new Color(1f, .25f, .35f);
            case Shop.Sersem: return new Color(.85f, .6f, 1f);
            case Shop.Patlama: return new Color(1f, .7f, .2f);
            default: return new Color(1f, .3f, 1f);
        }
    }

}
