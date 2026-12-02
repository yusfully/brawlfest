using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// Çeviri: oyunun yazıları Türkçe yazılır, ekrana çizilirken telefonun diline çevrilir.
/// Tablo: Resources/Diller.txt — ilk sütun Türkçe, sonra en zh ja de es pt ru fr it (sekmeyle ayrılmış).
/// Sayılar '#' ile eşleşir ("SEVİYE 5" → "SEVİYE #" → "LEVEL 5").
public static class L
{
    public enum Lang { TR, EN, ZH, JA, DE, ES, PT, RU, FR, IT }
    static readonly string[] Codes = { "tr", "en", "zh", "ja", "de", "es", "pt", "ru", "fr", "it" };
    public static Lang Cur { get; private set; } = Lang.TR;
    public static bool Turkish => Cur == Lang.TR;
    public static bool Cjk => Cur == Lang.ZH || Cur == Lang.JA;

    static readonly CultureInfo Tr = new CultureInfo("tr-TR");
    static Dictionary<string, string> tab;
    static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
    static int maxWords = 1;
    static bool ready;
    public static HashSet<string> Missing; // test için: çevirisi bulunamayanlar
    static string missPath;
    public static void Dump() { if (Missing != null && missPath != null) System.IO.File.WriteAllLines(missPath, Missing); }

    static void Init()
    {
        if (ready) return; ready = true;
        Cur = Detect();
        tab = new Dictionary<string, string>();
        var args = BoksArgs.All;
        int mi = System.Array.IndexOf(args, "-boksEksik");
        if (mi >= 0 && mi + 1 < args.Length)
        {
            Missing = new HashSet<string>(); missPath = args[mi + 1];
            Application.quitting += Dump;
        }
        if (Cur == Lang.TR) return;
        var ta = Resources.Load<TextAsset>("Diller");
        if (ta == null) return;
        int col = (int)Cur;
        foreach (var raw in ta.text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#' && line.StartsWith("##")) continue;
            var c = line.Split('\t');
            if (c.Length <= col || string.IsNullOrEmpty(c[col])) continue;
            var k = Key(c[0]);
            if (k.Length == 0) continue;
            tab[k] = c[col];
            int wc = k.Split(' ').Length; if (wc > maxWords) maxWords = wc;
        }
    }

    static Lang Detect()
    {
        var a = BoksArgs.All;
        int i = System.Array.IndexOf(a, "-boksDil");
        string force = i >= 0 && i + 1 < a.Length ? a[i + 1] : PlayerPrefs.GetString("boksDilSecim", "");
        if (!string.IsNullOrEmpty(force)) { int j = System.Array.IndexOf(Codes, force); if (j >= 0) return (Lang)j; }
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Turkish: return Lang.TR;
            case SystemLanguage.Chinese: case SystemLanguage.ChineseSimplified: case SystemLanguage.ChineseTraditional: return Lang.ZH;
            case SystemLanguage.Japanese: return Lang.JA;
            case SystemLanguage.German: return Lang.DE;
            case SystemLanguage.Spanish: return Lang.ES;
            case SystemLanguage.Portuguese: return Lang.PT;
            case SystemLanguage.Russian: case SystemLanguage.Ukrainian: case SystemLanguage.Belarusian: return Lang.RU;
            case SystemLanguage.French: return Lang.FR;
            case SystemLanguage.Italian: return Lang.IT;
            default: return Lang.EN;
        }
    }

    static readonly Regex Num = new Regex(@"[+\-]?\d+(?:[.,]\d+)?");
    static string Key(string s) => Num.Replace(s.Trim().ToLower(Tr), "#");

    /// Yazıyı çevir (Türkçede aynen döner).
    public static string T(string s)
    {
        Init();
        if (Cur == Lang.TR || string.IsNullOrEmpty(s)) return s;
        if (cache.TryGetValue(s, out var r)) return r;
        r = Whole(s) ?? Pieces(s);
        if (cache.Count > 4000) cache.Clear();
        cache[s] = r;
        return r;
    }

    /// Tam eşleşme (sayılar yerine konur, büyük/küçük harf korunur).
    static string Whole(string s)
    {
        var t = s.Trim();
        if (t.Length == 0) return s;
        if (!tab.TryGetValue(Key(t), out var v)) return null;
        var nums = Num.Matches(t);
        if (nums.Count > 0)
        {
            var sb = new StringBuilder(); int n = 0;
            foreach (char ch in v)
            {
                if (ch == '#' && n < nums.Count) sb.Append(nums[n++].Value);
                else sb.Append(ch);
            }
            v = sb.ToString();
        }
        v = Case(t, v);
        int lead = s.Length - s.TrimStart().Length, trail = s.Length - s.TrimEnd().Length;
        return s.Substring(0, lead) + v + s.Substring(s.Length - trail);
    }

    // Ayraçlar güçlüden zayıfa: önce satır ve "·", sonra ":" ve ",", en son "+" ve "→".
    static readonly Regex[] Splits =
    {
        new Regex(@"(\n|\s+·\s+|\s+\|\s+)"),
        new Regex(@"(:\s+|,\s+|\s+—\s+|\s+-\s+|\s+/\s+)"),
        new Regex(@"(\(|\)|!|\?)"),
        new Regex(@"(\s+\+\s+|\s+→\s+|\s+×\s+|\s+=\s+)"),
    };

    /// Parça parça çeviri: önce güçlü ayraçlarda böl, tutmayan parçayı daha ince böl, en sonda kelime grubu ara.
    static string Pieces(string s, int level = 0)
    {
        for (int lv = level; lv < Splits.Length; lv++)
        {
            var parts = Splits[lv].Split(s);
            if (parts.Length <= 1) continue;
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                if (i % 2 == 1 || p.Trim().Length == 0) { sb.Append(p); continue; }
                sb.Append(Whole(p) ?? Colon(p) ?? Pieces(p, lv + 1));
            }
            return sb.ToString();
        }
        return Words(s);
    }

    /// "ANA KARAKTERİN: X" bölününce "ANA KARAKTERİN" kalır; tabloda iki noktalı hali varsa onu kullan.
    static string Colon(string p)
    {
        var v = Whole(p.TrimEnd() + ":");
        if (v == null) return null;
        v = v.TrimEnd();
        if (v.EndsWith(":") || v.EndsWith("：")) v = v.Substring(0, v.Length - 1).TrimEnd();
        return v + p.Substring(p.TrimEnd().Length);
    }

    static string Words(string s)
    {
        var w = s.Split(' ');
        var sb = new StringBuilder(); bool any = false;
        for (int i = 0; i < w.Length;)
        {
            int got = 0; string val = null;
            for (int n = Mathf.Min(maxWords, w.Length - i); n >= 1; n--)
            {
                var seg = string.Join(" ", w, i, n);
                if (seg.Trim().Length == 0) break;
                val = Whole(seg);
                if (val != null) { got = n; break; }
            }
            if (sb.Length > 0) sb.Append(Cjk ? "" : " ");
            if (got > 0) { sb.Append(val); i += got; any = true; }
            else { sb.Append(w[i]); i++; }
        }
        if (!any && Missing != null && Regex.IsMatch(s, "[a-zA-ZçğıöşüÇĞİÖŞÜ]{3,}")) Missing.Add(s.Trim());
        return any ? sb.ToString() : s;
    }

    /// Kaynak tümü büyük harfse çeviri de büyük; baş harf büyükse baş harf büyük.
    static string Case(string src, string v)
    {
        bool hasLetter = false, allUp = true;
        foreach (char ch in src) if (char.IsLetter(ch)) { hasLetter = true; if (char.IsLower(ch)) { allUp = false; break; } }
        if (hasLetter && allUp && src.Length > 1) return v.ToUpperInvariant();
        if (hasLetter && char.IsUpper(src.TrimStart()[0]) && v.Length > 0 && char.IsLower(v[0])) return char.ToUpperInvariant(v[0]) + v.Substring(1);
        return v;
    }

    // ---- Çizim sarmalayıcıları: Hud içindeki GUI.Label/GUI.Button çağrıları buradan geçer ----
    public static void Label(Rect r, string t) => GUI.Label(r, T(t));
    public static void Label(Rect r, string t, GUIStyle st) => GUI.Label(r, T(t), st);
    public static void Label(Rect r, GUIContent c) => GUI.Label(r, C(c));
    public static void Label(Rect r, GUIContent c, GUIStyle st) => GUI.Label(r, C(c), st);
    public static void Label(Rect r, Texture t) => GUI.Label(r, t);
    public static void Label(Rect r, Texture t, GUIStyle st) => GUI.Label(r, t, st);
    public static bool Button(Rect r, string t) => GUI.Button(r, T(t));
    public static bool Button(Rect r, string t, GUIStyle st) => GUI.Button(r, T(t), st);
    public static bool Button(Rect r, GUIContent c) => GUI.Button(r, C(c));
    public static bool Button(Rect r, GUIContent c, GUIStyle st) => GUI.Button(r, C(c), st);
    public static bool Button(Rect r, Texture t) => GUI.Button(r, t);
    public static bool Button(Rect r, Texture t, GUIStyle st) => GUI.Button(r, t, st);
    static GUIContent C(GUIContent c) { if (c != null && !Turkish && !string.IsNullOrEmpty(c.text)) return new GUIContent(T(c.text), c.image, T(c.tooltip)); return c; }
    /// Ölçüm için çevrilmiş içerik (CalcSize'da çizilenle aynı genişlik).
    public static GUIContent G(string t) => new GUIContent(T(t));
}
