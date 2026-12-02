using System.Collections.Generic;
using UnityEngine;

/// Sahneye yerleştirilmiş hazır arena. Gerçekçi dokuları çalışırken animasyon filmi renklerine çevirir.
public class CustomArena : MonoBehaviour
{
    public float half = 8.2f;       // merkezden tele uzaklık
    public int maxCrowd = 190;
    public string seatPrefix = "Chair";
    [Header("Görünüm")]
    public bool stylize = true;
    public Color cage = new Color(1f, .56f, .16f);
    public Color platform = new Color(.42f, .26f, .72f);
    public Color walls = new Color(.36f, .24f, .66f);
    public Color seats = new Color(.95f, .33f, .42f);
    public Color seatsAlt = new Color(.16f, .66f, .74f);
    public Color steel = new Color(.98f, .78f, .34f);
    public Color ground = new Color(.23f, .15f, .46f);

    readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    Transform[] beams;
    MatchManager mm;

    public void Stylize()
    {
        if (!stylize) return;
        var sh = Resources.Load<Shader>("BoksSoft");
        int i = 0;
        foreach (var r in GetComponentsInChildren<MeshRenderer>())
        {
            var src = r.sharedMaterials;
            bool alt = r.name.StartsWith(seatPrefix) && (i++ / 6) % 2 == 1;
            for (int k = 0; k < src.Length; k++) if (src[k] != null && src[k].shader != sh) src[k] = Convert(sh, src[k], alt); // editörde pişirilmişse dokunma
            r.sharedMaterials = src;
        }
        Beams();
    }

    public Material Convert(Shader sh, Material m, bool alt)
    {
        string key = m.name + alt;
        if (cache.TryGetValue(key, out var done)) return done;
        string n = m.name;
        var o = new Material(sh) { enableInstancing = true };
        o.mainTexture = m.mainTexture;
        o.mainTextureScale = m.mainTextureScale;
        o.mainTextureOffset = m.mainTextureOffset;
        bool cut = m.HasProperty("_Mode") && m.GetFloat("_Mode") > .5f;
        if (cut) { o.SetFloat("_Cutoff", Mathf.Max(.1f, m.GetFloat("_Cutoff"))); o.SetFloat("_Cull", 0f); }
        Color c = walls; float emit = 0f, detail = .22f;
        if (n.StartsWith("Cage") || n.StartsWith("Door")) { c = cage; detail = .3f; }
        else if (n.StartsWith("Chair") || n.StartsWith("PlaneSeat")) c = alt ? seatsAlt : seats;
        else if (n.StartsWith("Truss") || n.StartsWith("CeilingFrame") || n.StartsWith("Pillar")) c = steel;
        else if (n.StartsWith("Ground") || n.StartsWith("Floor")) c = ground;
        else if (n.StartsWith("Stairs") || n.StartsWith("SeatEntrance") || n.StartsWith("EntranceField")) c = platform;
        else if (n.StartsWith("AdBoard") || n.StartsWith("SecondFloorBarricade") || n.StartsWith("LongWallBarricade")) c = seatsAlt;
        else if (n.StartsWith("LightScreen") || n.StartsWith("SmalLamp") || n.StartsWith("ExitSign")) { c = new Color(1f, .9f, .6f); emit = 1.3f; detail = 0f; }
        else if (n.StartsWith("ScoreBoard") || n.StartsWith("TopFloorScreen")) { c = new Color(.95f, .4f, .75f); emit = .15f; }
        else if (n.StartsWith("Windows")) { c = new Color(.5f, .8f, 1f); emit = .25f; }
        o.color = c;
        o.SetFloat("_Emit", emit);
        o.SetFloat("_Detail", detail);
        if (n.StartsWith("Cage") || n.StartsWith("Door")) o.SetFloat("_FrontZ", -half * .55f);
        cache[key] = o;
        return o;
    }

    /// Tavandan süzülen renkli spot huzmeleri.
    void Beams()
    {
        var sh = Resources.Load<Shader>("BoksBeam");
        var mesh = Cone();
        beams = new Transform[Application.isMobilePlatform ? 4 : 6];
        for (int i = 0; i < beams.Length; i++)
        {
            float a = (i + .5f) * 2f * Mathf.PI / beams.Length;
            var g = new GameObject("Huzme").transform;
            g.position = new Vector3(Mathf.Sin(a) * 1.8f * half, 16f, Mathf.Cos(a) * 1.8f * half);
            g.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(sh) { color = Color.HSVToRGB(Mathf.Repeat(.82f + i * .17f, 1f), .55f, 1f) };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beams[i] = g;
        }
    }

    void Update()
    {
        if (beams == null) return;
        for (int i = 0; i < beams.Length; i++)
        {
            if (mm == null) mm = FindFirstObjectByType<MatchManager>();
            if (mm != null && mm.State == MatchManager.Phase.Intro && mm.IntroCard != 30) { Vector3 st = new Vector3((i - 2.5f) * .5f, 0, .6f); beams[i].rotation = Quaternion.Slerp(beams[i].rotation, Quaternion.FromToRotation(Vector3.down, (st - beams[i].position).normalized), Time.deltaTime * 3f); continue; }
            Vector3 t = new Vector3(Mathf.Sin(Time.time * .5f + i * 1.1f) * 7f, 0f, Mathf.Cos(Time.time * .4f + i * 1.9f) * 7f + 3f);
            beams[i].rotation = Quaternion.FromToRotation(Vector3.down, (t - beams[i].position).normalized);
        }
    }

    static Mesh Cone()
    {
        const int N = 24;
        var v = new Vector3[N * 2]; var n = new Vector3[N * 2]; var uv = new Vector2[N * 2]; var t = new int[N * 6];
        for (int i = 0; i < N; i++)
        {
            float a = i * Mathf.PI * 2f / N;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            v[i] = d * .25f; v[i + N] = d * 2.6f + Vector3.down * 17f;
            n[i] = n[i + N] = (d + Vector3.up * .13f).normalized;
            uv[i] = Vector2.up; uv[i + N] = Vector2.zero;
            int j = (i + 1) % N, k = i * 6;
            t[k] = i; t[k + 1] = j; t[k + 2] = i + N; t[k + 3] = j; t[k + 4] = j + N; t[k + 5] = i + N;
        }
        var m = new Mesh { name = "Huzme", vertices = v, normals = n, uv = uv, triangles = t };
        m.RecalculateBounds();
        return m;
    }

    public void SpawnCrowd()
    {
        var pos = new List<Vector3>();
        foreach (var r in GetComponentsInChildren<MeshRenderer>())
            if (r.name.StartsWith(seatPrefix) || r.name.StartsWith("PlaneSeat")) pos.Add(r.bounds.center);
        pos.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
        var chosen = new List<Vector3>();
        for (int i = 0; i < pos.Count && chosen.Count < (Application.isMobilePlatform ? maxCrowd / 2 : maxCrowd); i++)
            if (pos[i].z > -half - 4f) chosen.Add(pos[i]); // kamera tarafı boş
        new GameObject("Seyirciler").AddComponent<Crowd>().BuildAt(chosen);
    }
}


