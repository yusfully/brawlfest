using System.Collections.Generic;
using UnityEngine;

/// Online kupa puanı (Elo gibi): kazanınca artar, kaybedince düşer; rakibin puanına göre hesaplanır.
public static class Rating
{
    public const int Start = 1000, K = 32;
    public static int Mine
    {
        get => PlayerPrefs.GetInt("boksKupa", Start);
        set { PlayerPrefs.SetInt("boksKupa", Mathf.Clamp(value, 0, 9999)); PlayerPrefs.Save(); }
    }
    public static int LastDelta; public static float LastAt = -99f;

    /// Beklenen skor: 0..1 (rakip güçlüyse düşük).
    public static float Expected(int me, int other) => 1f / (1f + Mathf.Pow(10f, (other - me) / 400f));

    /// result: 1 kazandı, .5 berabere, 0 kaybetti. Rakiplerin ortalamasına göre.
    public static int Delta(int me, IList<int> opponents, float result)
    {
        if (opponents == null || opponents.Count == 0) return 0;
        float e = 0f; foreach (var o in opponents) e += Expected(me, o); e /= opponents.Count;
        int d = Mathf.RoundToInt(K * (result - e));
        if (result >= 1f) d = Mathf.Max(d, 3);        // kazanan en az biraz alır
        if (result <= 0f) d = Mathf.Min(d, -2);       // kaybeden en az biraz düşer
        return d;
    }

    public static void Apply(IList<int> opponents, float result)
    {
        int d = Delta(Mine, opponents, result);
        Mine = Mine + d; LastDelta = d; LastAt = Time.unscaledTime;
    }

    /// Lig adı.
    public static string League(int r) => r >= 1600 ? "EFSANE" : r >= 1400 ? "ELMAS" : r >= 1250 ? "ALTIN" : r >= 1100 ? "GÜMÜŞ" : r >= 950 ? "BRONZ" : "ÇAYLAK";
    public static Color LeagueColor(int r) => r >= 1600 ? new Color(1f, .4f, .9f) : r >= 1400 ? new Color(.5f, .9f, 1f) : r >= 1250 ? new Color(1f, .82f, .2f) : r >= 1100 ? new Color(.85f, .88f, .95f) : r >= 950 ? new Color(.85f, .55f, .3f) : new Color(.6f, .8f, .6f);

    /// Puana göre bot becerisi 0..1 (700 → kolay, 1100 → orta, 1500+ → zor).
    public static float BotSkill(float r) => Mathf.Clamp01((r - 700f) / 800f);
}
