using UnityEngine;

/// Parlama, köşe karartma ve doygunluk.
public class PostFx : MonoBehaviour
{
    Material mat;

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null)
        {
            var sh = Resources.Load<Shader>("BoksPost");
            if (sh == null) { Graphics.Blit(src, dst); return; }
            mat = new Material(sh);
        }
        int w = Mathf.Max(1, src.width / 4), h = Mathf.Max(1, src.height / 4);
        var a = RenderTexture.GetTemporary(w, h, 0, src.format);
        var b = RenderTexture.GetTemporary(w, h, 0, src.format);
        Graphics.Blit(src, a, mat, 0);
        for (int i = 0; i < 3; i++)
        {
            mat.SetVector("_Dir", new Vector2(1 + i, 0)); Graphics.Blit(a, b, mat, 1);
            mat.SetVector("_Dir", new Vector2(0, 1 + i)); Graphics.Blit(b, a, mat, 1);
        }
        mat.SetTexture("_Bloom", a);
        Graphics.Blit(src, dst, mat, 2);
        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
    }
}


