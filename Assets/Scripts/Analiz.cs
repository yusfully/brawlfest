using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// Oyun analizi: GameAnalytics REST API (SDK yok, reklam kimliği yok, ATT gerekmez).
/// Kişiyi tanımlayan hiçbir şey gönderilmez: rastgele bir cihaz numarası, oturum süresi ve oyun içi olaylar.
/// Ayarlardan kapatılabilir (boksAnalizKapali).
public class Analiz : MonoBehaviour
{
    // GameAnalytics hesabından alınan anahtarlar. Boşsa hiçbir şey gönderilmez.
    const string GameKey = "";
    const string SecretKey = "";
    // Test: -boksAnalizKum ile GameAnalytics'in herkese açık deneme (sandbox) anahtarları kullanılır.
    const string SandKey = "5c6bcb5402204249437fb5a7a80a4959", SandSecret = "16813a12f718bc5c620f56944e1abc3ea13ccbac";

    static Analiz I;
    static readonly List<string> queue = new List<string>();
    string key, secret, host;
    string userId, sessionId;
    int sessionNum, txNum;
    float sessionStart, lastFlush;
    bool ready, sending;
    long tsOffset;
    public static bool Ready => I != null && I.ready;
    public static int Sent, Failed; public static string LastError = ""; // test için

    public static bool Off
    {
        get => PlayerPrefs.GetInt("boksAnalizKapali", 0) == 1;
        set { PlayerPrefs.SetInt("boksAnalizKapali", value ? 1 : 0); PlayerPrefs.Save(); if (value) queue.Clear(); }
    }

    public static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("Analiz"); DontDestroyOnLoad(go);
        I = go.AddComponent<Analiz>();
    }

    void Start()
    {
        bool sand = System.Array.IndexOf(BoksArgs.All, "-boksAnalizKum") >= 0;
        key = sand ? SandKey : GameKey; secret = sand ? SandSecret : SecretKey;
        host = sand ? "https://sandbox-api.gameanalytics.com" : "https://api.gameanalytics.com";
        if (string.IsNullOrEmpty(key) || Off) return;
        userId = PlayerPrefs.GetString("boksAnalizId", "");
        if (userId == "") { userId = System.Guid.NewGuid().ToString(); PlayerPrefs.SetString("boksAnalizId", userId); }
        sessionNum = PlayerPrefs.GetInt("boksAnalizOturum", 0) + 1; PlayerPrefs.SetInt("boksAnalizOturum", sessionNum);
        txNum = PlayerPrefs.GetInt("boksAnalizSatis", 0);
        PlayerPrefs.Save();
        Application.logMessageReceived += OnLog;
        StartCoroutine(Init());
    }

    IEnumerator Init()
    {
        string body = "{\"platform\":\"" + Platform + "\",\"os_version\":\"" + OsVersion + "\",\"sdk_version\":\"rest api v2\"}";
        string resp = null;
        yield return Post("/v2/" + key + "/init", body, r => resp = r);
        if (resp == null) yield break;
        var m = System.Text.RegularExpressions.Regex.Match(resp, "\"server_ts\"\\s*:\\s*(\\d+)");
        if (m.Success) tsOffset = long.Parse(m.Groups[1].Value) - Now();
        if (resp.Contains("\"enabled\":false")) yield break;
        BeginSession();
        ready = true;
    }

    void BeginSession()
    {
        sessionId = System.Guid.NewGuid().ToString();
        sessionStart = Time.realtimeSinceStartup;
        Add("user", "");
    }

    void OnApplicationPause(bool paused)
    {
        if (!ready) return;
        if (paused) { EndSession(); Flush(); }
        else { BeginSession(); }
    }
    void OnApplicationQuit() { if (ready) { EndSession(); Flush(); } }
    void EndSession()
    {
        int len = Mathf.Max(1, Mathf.RoundToInt(Time.realtimeSinceStartup - sessionStart));
        Add("session_end", ",\"length\":" + len);
    }

    void Update()
    {
        if (ready && !sending && queue.Count > 0 && Time.realtimeSinceStartup - lastFlush > 20f) Flush();
    }

    // ---- Olaylar ----
    /// Tasarım olayı: "mac:bitti:kazandi" gibi en çok 5 parçalı kimlik.
    public static void Olay(string id, float? value = null)
    {
        if (I == null || Off) return;
        I.Add("design", ",\"event_id\":\"" + Clean(id) + "\"" + (value.HasValue ? ",\"value\":" + value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : ""));
    }
    /// Gerçek parayla satın alma (sent cinsinden, USD).
    public static void Satis(string itemType, string itemId, int cents)
    {
        if (I == null || Off) return;
        I.txNum++; PlayerPrefs.SetInt("boksAnalizSatis", I.txNum);
        I.Add("business", ",\"event_id\":\"" + Clean(itemType) + ":" + Clean(itemId) + "\",\"amount\":" + cents + ",\"currency\":\"USD\",\"transaction_num\":" + I.txNum);
    }
    /// İlerleme: Start / Complete / Fail ("Start:antrenman:adim3").
    public static void Ilerleme(string status, string p1, string p2 = null)
    {
        if (I == null || Off) return;
        I.Add("progression", ",\"event_id\":\"" + status + ":" + Clean(p1) + (p2 != null ? ":" + Clean(p2) : "") + "\"");
    }

    // Maç içinde hangi özel hareketler kullanıldı: sayılır, maç sonunda tek seferde gider
    static readonly Dictionary<string, int> moves = new Dictionary<string, int>();
    public static void Say(string move) { if (I == null || Off) return; moves.TryGetValue(move, out int n); moves[move] = n + 1; }
    public static void HareketGonder() { foreach (var kv in moves) Olay("hareket:" + kv.Key, kv.Value); moves.Clear(); }

    float lastErr;
    void OnLog(string msg, string stack, LogType t)
    {
        if (t != LogType.Exception || Time.realtimeSinceStartup - lastErr < 10f) return; // hataları seyrek gönder
        lastErr = Time.realtimeSinceStartup;
        string m = (msg + " " + stack).Replace("\\", "/").Replace("\"", "'").Replace("\n", " ");
        if (m.Length > 400) m = m.Substring(0, 400);
        Add("error", ",\"severity\":\"error\",\"message\":\"" + m + "\"");
    }

    static string Clean(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s.ToLowerInvariant())
        {
            char d = c == 'ç' ? 'c' : c == 'ğ' ? 'g' : c == 'ı' ? 'i' : c == 'ö' ? 'o' : c == 'ş' ? 's' : c == 'ü' ? 'u' : c;
            if (d >= 'a' && d <= 'z' || d >= '0' && d <= '9' || d == ':' || d == '_' || d == '-' || d == '.') sb.Append(d);
            else if (d == ' ') sb.Append('_');
        }
        return sb.Length > 0 ? sb.ToString() : "bos";
    }

    void Add(string category, string extra)
    {
        if (string.IsNullOrEmpty(key) || sessionId == null && category != "user") return;
        if (queue.Count > 300) return;
        var sb = new StringBuilder("{");
        sb.Append("\"category\":\"").Append(category).Append("\"");
        sb.Append(",\"v\":2,\"user_id\":\"").Append(userId).Append("\"");
        sb.Append(",\"client_ts\":").Append(Now() + tsOffset);
        sb.Append(",\"sdk_version\":\"rest api v2\",\"os_version\":\"").Append(OsVersion).Append("\"");
        sb.Append(",\"manufacturer\":\"").Append(Application.platform == RuntimePlatform.IPhonePlayer ? "apple" : "unknown").Append("\"");
        sb.Append(",\"device\":\"").Append(Clean(SystemInfo.deviceModel)).Append("\"");
        sb.Append(",\"platform\":\"").Append(Platform).Append("\"");
        sb.Append(",\"session_id\":\"").Append(sessionId).Append("\",\"session_num\":").Append(sessionNum);
        sb.Append(",\"build\":\"").Append(Application.version).Append("\"");
        sb.Append(",\"custom_01\":\"").Append(L.Cur.ToString().ToLowerInvariant()).Append("\"");
        sb.Append(extra).Append("}");
        queue.Add(sb.ToString());
    }

    public static void Flush() { if (I != null && I.ready && !I.sending && I.queue_Count > 0) I.StartCoroutine(I.Send()); }
    int queue_Count => queue.Count;

    IEnumerator Send()
    {
        sending = true; lastFlush = Time.realtimeSinceStartup;
        var batch = new List<string>(queue); queue.Clear();
        string body = "[" + string.Join(",", batch) + "]";
        string resp = null;
        yield return Post("/v2/" + key + "/events", body, r => resp = r);
        if (resp == null && batch.Count < 200) queue.InsertRange(0, batch); // ağ yoksa sonra dene
        else Sent += batch.Count;
        sending = false;
    }

    IEnumerator Post(string path, string body, System.Action<string> done)
    {
        byte[] data = Encoding.UTF8.GetBytes(body);
        string auth;
        using (var h = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes(secret))) auth = System.Convert.ToBase64String(h.ComputeHash(data));
        using (var rq = new UnityWebRequest(host + path, "POST"))
        {
            rq.uploadHandler = new UploadHandlerRaw(data);
            rq.downloadHandler = new DownloadHandlerBuffer();
            rq.SetRequestHeader("Content-Type", "application/json");
            rq.SetRequestHeader("Authorization", auth);
            rq.timeout = 15;
            yield return rq.SendWebRequest();
            if (rq.result == UnityWebRequest.Result.Success) done(rq.downloadHandler.text);
            else { Failed++; LastError = rq.responseCode + " " + rq.error + " " + rq.downloadHandler?.text; done(null); }
        }
    }

    static long Now() => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    static string Platform => Application.platform == RuntimePlatform.IPhonePlayer ? "ios" : Application.platform == RuntimePlatform.Android ? "android" : "mac_osx";
    static string OsVersion
    {
        get
        {
            var m = System.Text.RegularExpressions.Regex.Match(SystemInfo.operatingSystem, "(\\d+)(\\.\\d+)?(\\.\\d+)?");
            string v = m.Success ? m.Value : "1.0";
            if (!v.Contains(".")) v += ".0";
            return Platform + " " + v;
        }
    }
}
