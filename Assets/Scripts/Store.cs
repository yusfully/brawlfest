using System.Runtime.InteropServices;
using UnityEngine;

/// Gerçek parayla altın paketi alma köprüsü (iOS StoreKit, Plugins/iOS/BoksStore.m).
public class Store : MonoBehaviour
{
    public static Store I;
    public static bool Ready;          // fiyatlar App Store'dan geldi mi
    public static string Status = "";  // kullanıcıya gösterilen son durum
    public static bool Busy;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void BoksStore_Load(string csv);
    [DllImport("__Internal")] static extern void BoksStore_Buy(string id);
    [DllImport("__Internal")] static extern void BoksStore_Restore();
#endif

    public static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("BoksStore");
        DontDestroyOnLoad(go);
        I = go.AddComponent<Store>();
        Load();
    }

    public static void Load()
    {
#if UNITY_IOS && !UNITY_EDITOR
        Status = "Fiyatlar yükleniyor…";
        BoksStore_Load(string.Join(",", System.Array.ConvertAll(Shop.Packs, p => p.Id)) + "," + string.Join(",", System.Array.ConvertAll(Shop.KitPacks, p => p.Id)));
#else
        Status = "Gerçek para ile alma sadece telefonda";
#endif
    }

    /// Gerçek parayla alınmış karakterleri geri yükle (App Store kuralı).
    public static void Restore()
    {
#if UNITY_IOS && !UNITY_EDITOR
        Status = "Satın alımlar geri yükleniyor…";
        BoksStore_Restore();
#else
        Status = "Geri yükleme sadece telefonda";
#endif
    }

    public static void Buy(Shop.Pack p)
    {
        if (Busy) return;
#if UNITY_IOS && !UNITY_EDITOR
        if (!Ready) { Load(); return; }
        Busy = true; Status = "App Store bekleniyor…";
        BoksStore_Buy(p.Id);
#else
        Status = "Gerçek para ile alma sadece telefonda";
#endif
    }

    // ---- Yerel koddan gelen haberler ----
    void OnProducts(string s)
    {
        int n = 0;
        foreach (var part in s.Split(';'))
        {
            var kv = part.Split('|');
            if (kv.Length < 2) continue;
            foreach (var p in Shop.Packs) if (p.Id == kv[0]) { p.Price = kv[1]; n++; }
            foreach (var p in Shop.KitPacks) if (p.Id == kv[0]) { p.Price = kv[1]; n++; }
        }
        Ready = n > 0;
        Status = Ready ? "" : "Paketler henüz App Store'da hazır değil";
    }
    void OnBought(string id) { Analiz.Satis(id.Contains("altin") ? "altin" : "karakter", id.Replace("com.boksparti.oyun.", ""), id.EndsWith("altin3000") ? 499 : id.EndsWith("altin1200") ? 199 : 99); Busy = false; Shop.Granted(id); Status = ""; Sfx.Play(Sfx.Kind.Ding, Vector3.zero); }
    void OnFailed(string msg) { Busy = false; Status = msg; }
}
