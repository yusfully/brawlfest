using System.Runtime.InteropServices;
using UnityEngine;

/// Vuruş hissi: telefonda dokunsal darbe (hafif/orta/sert). Çok sık tetiklenmesin diye aralık korunur.
public static class Feel
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void BoksHaptic_Impact(int level);
    [DllImport("__Internal")] static extern void BoksHaptic_Notify(int kind);
#endif
    static float last = -9f; static int lastLevel;

    /// 0 hafif, 1 orta, 2 sert.
    public static void Tap(int level)
    {
        float gap = level >= 2 ? .05f : .07f;
        if (Time.unscaledTime - last < gap && level <= lastLevel) return;
        last = Time.unscaledTime; lastLevel = level;
#if UNITY_IOS && !UNITY_EDITOR
        BoksHaptic_Impact(level);
#endif
    }
    /// 0 başarı, 1 uyarı, 2 hata.
    public static void Notify(int kind)
    {
#if UNITY_IOS && !UNITY_EDITOR
        BoksHaptic_Notify(kind);
#endif
    }
}
