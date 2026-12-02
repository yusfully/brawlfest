using UnityEngine;

/// Menüdeki seçili karakteri saydam zeminli ayrı bir görüntüye çizer; arayüz onu altıgen çerçevenin ÜSTÜNE koyar (kahraman).
public class HeroView : MonoBehaviour
{
    public const int Layer = 29;
    public static RenderTexture Tex;
    MatchManager m; Camera cam; int fxLayer; float camX;

    public void Setup(MatchManager mm) { m = mm; }

    void LateUpdate()
    {
        bool on = m != null && m.State == MatchManager.Phase.Menu && m.Preview != null;
        if (!on) { if (cam != null) cam.enabled = false; SetFx(0); return; }
        if (cam == null)
        {
            cam = new GameObject("KahramanKamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.cullingMask = 1 << Layer; cam.fieldOfView = 26f; cam.nearClipPlane = .3f; cam.farClipPlane = 40f;
            cam.allowHDR = false; cam.allowMSAA = true;
            Tex = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Kahraman" };
            cam.targetTexture = Tex;
        }
        cam.enabled = true; SetFx(Layer);
        Paint(m.Preview);
        var demo = transform.Find("KumTorbasi"); if (demo != null) Paint(demo);
        camX = Mathf.MoveTowards(camX, MoveDemo.Active ? .15f : 0f, Time.unscaledDeltaTime * 2f);
        cam.transform.SetPositionAndRotation(new Vector3(camX, 1.45f, 1.2f - 8.2f), Quaternion.identity);
    }

    static void Paint(Transform root) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.gameObject.layer != Layer) t.gameObject.layer = Layer; }
    void SetFx(int layer) { if (fxLayer == layer) return; fxLayer = layer; Fx.SetLayer(layer); }
}
