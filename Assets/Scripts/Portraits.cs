using UnityEngine;

/// Karakter kartları için 3D modelden çekilmiş portreler (menüde kare başına bir tane üretilir).
public class Portraits : MonoBehaviour
{
    const int Layer = 30, Size = 192;
    static readonly Color Key = new Color(.2f, .16f, .3f, 0f); // kart rengi: kenar taşmaları göze batmasın
    static Texture2D[] tex;
    static MatchManager m;
    Camera cam; RenderTexture rt;
    int next;

    public static Texture2D Get(int kit) => tex != null && kit >= 0 && kit < tex.Length ? tex[kit] : null;

    public void Setup(MatchManager mm)
    {
        m = mm;
        tex = new Texture2D[CharacterKit.Count];
        if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Layer);
    }

    Fighter cur; int curK = -1, wait;
    void Update()
    {
        if (m == null || tex == null || next >= tex.Length || m.State != MatchManager.Phase.Menu) return;
        if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Layer);
        if (cur == null) { curK = next; cur = Spawn(curK); wait = 4; return; } // uzuvlar yerine otursun diye birkaç kare bekle
        if (--wait > 0) return;
        Shoot(curK, cur); cur = null; next++;
        if (next >= tex.Length && cam != null) { Destroy(cam.gameObject); rt.Release(); }
    }

    Vector3 At(int k) => new Vector3(0, -300f, 40f + k * 6f);

    Fighter Spawn(int k)
    {
        var f = new GameObject("Portre").AddComponent<Fighter>();
        f.Init(m, 0, k, new Color(.92f, .2f, .22f), 100f);
        f.MakePuppet(100f);
        f.PuppetAt(At(k), Quaternion.Euler(0, 160, 0));
        foreach (var t in f.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
        foreach (var r in f.GetComponentsInChildren<TrailRenderer>(true)) r.enabled = false;
        return f;
    }

    void Shoot(int k, Fighter f)
    {
        foreach (var t in f.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
        Vector3 at = At(k);
        if (cam == null)
        {
            cam = new GameObject("PortreKamera").AddComponent<Camera>();
            cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Key;
            cam.cullingMask = 1 << Layer; cam.fieldOfView = 30f; cam.nearClipPlane = .1f; cam.farClipPlane = 30f;
            rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
        }
        float h = CharacterKit.Get(k).Size;
        cam.transform.position = at + new Vector3(.35f * h, .55f * h, -5.6f * h);
        cam.transform.LookAt(at + Vector3.up * .32f * h);
        cam.Render();
        var t2 = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        t2.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        var px = t2.GetPixels();
        for (int i = 0; i < px.Length; i++) // shader saydamlık yazmıyor: arka plan rengini anahtar al
        {
            var c = px[i];
            float d = Mathf.Abs(c.r - Key.r) + Mathf.Abs(c.g - Key.g) + Mathf.Abs(c.b - Key.b);
            c.a = Mathf.Clamp01((d - .02f) * 8f); px[i] = c;
        }
        t2.SetPixels(px); t2.Apply();
        RenderTexture.active = prev;
        tex[k] = t2;
        Destroy(f.gameObject);
    }
}
