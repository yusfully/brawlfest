using System.Runtime.InteropServices;
using UnityEngine;

/// Game Center liderlik tablosu köprüsü (iOS GameKit, Plugins/iOS/BoksGameCenter.m).
public class GameCenter : MonoBehaviour
{
    public const string PuanBoard = "com.boksparti.oyun.puan";
    public const string GalibiyetBoard = "com.boksparti.oyun.galibiyet";
    public static GameCenter I;
    public static bool SignedIn;
    public static string Player = "", Status = "";
    public static float StatusAt = -99f;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void BoksGC_Auth();
    [DllImport("__Internal")] static extern void BoksGC_Report(string board, int value);
    [DllImport("__Internal")] static extern void BoksGC_Show(string board);
#endif

    public static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("BoksGameCenter");
        DontDestroyOnLoad(go);
        I = go.AddComponent<GameCenter>();
#if UNITY_IOS && !UNITY_EDITOR
        BoksGC_Auth();
#endif
    }

    /// Puanı ve toplam galibiyeti gönder (en yüksek değer tutulur).
    public static void Report()
    {
#if UNITY_IOS && !UNITY_EDITOR
        if (!SignedIn) return;
        BoksGC_Report(PuanBoard, Progress.Points);
        BoksGC_Report(GalibiyetBoard, Goals.TotalWins);
#endif
    }

    public static void Show()
    {
#if UNITY_IOS && !UNITY_EDITOR
        BoksGC_Show(PuanBoard);
#else
        Say("Sıralama sadece telefonda (Game Center)");
#endif
    }

    static void Say(string s) { if (s != null && s.Contains("authenticated")) s = "Sıralama için Game Center'a giriş yap"; Status = s; StatusAt = Time.unscaledTime; }

    void OnAuth(string s)
    {
        var kv = s.Split(new[] { '|' }, 2);
        SignedIn = kv[0] == "1";
        if (SignedIn) { Player = kv.Length > 1 ? kv[1] : ""; Report(); }
        else if (kv.Length > 1) Say(kv[1]);
    }
    void OnFailed(string msg) => Say(msg);
}
