using UnityEngine;

/// Sarsılan tel panel. Inward: kafesin içine bakan yön.
public class FencePanel : MonoBehaviour
{
    public Vector3 Inward;
    public Transform Net;
    float amp, t;

    public void Rattle() { amp = .3f; t = 0f; }

    void Update()
    {
        if (amp <= .001f || Net == null) return;
        t += Time.deltaTime;
        amp = Mathf.MoveTowards(amp, 0f, Time.deltaTime * .55f);
        Net.localPosition = Vector3.back * (Mathf.Cos(t * 34f) * amp);
    }
}

/// Sekizgen dövüş kafesi, platform, tribün ve ışıklar. half = merkezden panele uzaklık.
public static class Arena
{
    public const float FenceHeight = 2.1f;
    static readonly Color Red = new Color(.9f, .12f, .15f), Blue = new Color(.12f, .35f, .95f), Coal = new Color(.07f, .07f, .09f);

    public static GameObject Build(float half, Twist twist)
    {
        var root = new GameObject("Kafes");
        bool ice = twist == Twist.BuzRing;
        Floor(root.transform, half, ice);

        float side = 2f * half * Mathf.Tan(Mathf.PI / 8f);
        var netMat = Make.Fence(new Color(.62f, .66f, .74f, .8f), new Vector2(side * 1.7f, FenceHeight * 1.7f));
        var pad = Make.Mat(Coal, .5f);
        var redPad = Make.Mat(Red, .5f);
        var bluePad = Make.Mat(Blue, .5f);

        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            Vector3 n = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); // dışa bakan yön
            var p = new GameObject("Panel" + i);
            p.transform.SetParent(root.transform, false);
            p.transform.localPosition = n * half;
            p.transform.localRotation = Quaternion.LookRotation(-n);
            var col = p.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 6f, -.5f);
            col.size = new Vector3(side + 1f, 12f, 1f);
            var fp = p.AddComponent<FencePanel>();
            fp.Inward = -n;

            var net = new GameObject("Tel");
            net.transform.SetParent(p.transform, false);
            net.AddComponent<MeshFilter>().sharedMesh = Quad(side, FenceHeight);
            net.AddComponent<MeshRenderer>().sharedMaterial = netMat;
            fp.Net = net.transform;

            // Üst ve alt yastıklar
            var railMat = n.x < -.5f ? redPad : n.x > .5f ? bluePad : pad;
            Make.Part(PrimitiveType.Capsule, p.transform, new Vector3(0, FenceHeight, 0), new Vector3(.24f, side * .5f, .24f), railMat, "UstYastik").localRotation = Quaternion.Euler(0, 0, 90);
            Make.Part(PrimitiveType.Capsule, p.transform, new Vector3(0, .1f, 0), new Vector3(.2f, side * .5f, .2f), pad, "AltYastik").localRotation = Quaternion.Euler(0, 0, 90);

            // Köşe direği
            float c = a + Mathf.PI / 8f;
            Vector3 corner = new Vector3(Mathf.Sin(c), 0, Mathf.Cos(c)) * (half / Mathf.Cos(Mathf.PI / 8f));
            var post = corner.x < 0 ? redPad : bluePad;
            Make.Part(PrimitiveType.Capsule, root.transform, corner + Vector3.up * 1.15f, new Vector3(.36f, 1.2f, .36f), post, "Direk");
            Make.Part(PrimitiveType.Sphere, root.transform, corner + Vector3.up * 2.45f, Vector3.one * .3f, Make.Glow(Color.Lerp(corner.x < 0 ? Red : Blue, Color.white, .25f), 1.7f), "Lamba");

            // Platform kenarında ışık şeridi
            float r = half + 1.35f;
            float s2 = 2f * r * Mathf.Tan(Mathf.PI / 8f);
            var led = Make.Part(PrimitiveType.Cube, root.transform, n * r + Vector3.down * .25f, new Vector3(s2, .12f, .06f), Make.Glow(i % 2 == 0 ? new Color(1f, .55f, .1f) : new Color(.6f, .25f, 1f), 1.6f), "Led");
            led.localRotation = Quaternion.LookRotation(n);
        }
        Stage(root.transform, half);
        root.AddComponent<Crowd>().Build(half + 4.6f);
        return root;
    }

    /// Hazır arenada yalnızca görünmez duvarlar, zemin ve (gerekirse) buz katmanı.
    public static GameObject BuildInvisible(float half, Twist twist)
    {
        var root = new GameObject("KafesCarpisma");
        float side = 2f * half * Mathf.Tan(Mathf.PI / 8f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            Vector3 n = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            var p = new GameObject("Panel" + i);
            p.transform.SetParent(root.transform, false);
            p.transform.localPosition = n * half;
            p.transform.localRotation = Quaternion.LookRotation(-n);
            var col = p.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 6f, -.5f);
            col.size = new Vector3(side + 1f, 12f, 1f);
            p.AddComponent<FencePanel>().Inward = -n;
        }
        var floor = new GameObject("ZeminCarpisma");
        floor.transform.SetParent(root.transform, false);
        var bc = floor.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, -.5f, 0);
        bc.size = new Vector3(half * 2f + 4f, 1f, half * 2f + 4f);
        {
            var ice = new GameObject("MinderLogo");
            ice.transform.SetParent(root.transform, false);
            ice.transform.localPosition = Vector3.up * .015f;
            ice.AddComponent<MeshFilter>().sharedMesh = Octagon(half - .05f, 0f);
            bool frozen = twist == Twist.BuzRing;
            var m = Make.Mat(Color.white, frozen ? .8f : .05f, 0f);
            m.SetFloat("_Rim", 0f);
            m.mainTexture = Canvas(frozen);
            ice.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
        return root;
    }

    static void Floor(Transform root, float half, bool ice)
    {
        var floor = new GameObject("Zemin");
        floor.transform.SetParent(root, false);
        floor.AddComponent<MeshFilter>().sharedMesh = Octagon(half + .25f, 0f);
        var m = Make.Mat(Color.white, ice ? .8f : .05f, 0f);
        m.mainTexture = Canvas(ice);
        m.SetFloat("_Rim", 0f);
        floor.AddComponent<MeshRenderer>().sharedMaterial = m;
        var bc = floor.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, -.5f, 0);
        bc.size = new Vector3(half * 2f + 4f, 1f, half * 2f + 4f);

        var apron = new GameObject("Platform");
        apron.transform.SetParent(root, false);
        apron.AddComponent<MeshFilter>().sharedMesh = Octagon(half + 1.35f, 1.5f);
        apron.transform.localPosition = new Vector3(0, -.03f, 0);
        apron.AddComponent<MeshRenderer>().sharedMaterial = Make.Mat(new Color(.10f, .09f, .14f), .2f, 0f);

        var hall = Make.Part(PrimitiveType.Cylinder, root, new Vector3(0, -1.6f, 0), new Vector3(90, .05f, 90), Make.Mat(new Color(.045f, .035f, .075f), 0f, 0f), "SalonZemini");
        hall.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Rim", 0f);
    }

    static void Stage(Transform root, float half)
    {
        // Arkada dev ışıklı panolar ve spot huzmeleri
        float z = half + 12f;
        for (int i = -3; i <= 3; i++)
        {
            float x = i * 4.6f;
            float h = 5.2f - Mathf.Abs(i) * .55f;
            Make.Part(PrimitiveType.Cube, root, new Vector3(x, h * .5f + .6f, z), new Vector3(4.2f, h, .3f), Make.Mat(new Color(.08f, .06f, .14f), .3f, 0f), "Pano");
            Color c = Color.HSVToRGB(Mathf.Repeat(.75f + i * .06f, 1f), .75f, 1f);
            for (int k = 0; k < 4; k++)
                Make.Part(PrimitiveType.Cube, root, new Vector3(x, 1.2f + k * (h - 1f) / 4f, z - .2f), new Vector3(3.6f - k * .7f, .16f, .05f), Make.Glow(c, 1.25f), "Serit");
        }
    }

    static Mesh Quad(float w, float h)
    {
        var m = new Mesh { name = "Tel" };
        float x = w * .5f;
        m.vertices = new[] { new Vector3(-x, 0, 0), new Vector3(x, 0, 0), new Vector3(x, h, 0), new Vector3(-x, h, 0) };
        m.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// Üst yüzü y=0'da sekizgen; depth > 0 ise yan duvarlı.
    static Mesh Octagon(float apothem, float depth)
    {
        float r = apothem / Mathf.Cos(Mathf.PI / 8f);
        var v = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var t = new System.Collections.Generic.List<int>();
        v.Add(Vector3.zero); uv.Add(new Vector2(.5f, .5f));
        for (int i = 0; i < 8; i++)
        {
            float a = (i + .5f) * Mathf.PI / 4f;
            var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
            v.Add(p); uv.Add(new Vector2(p.x / (2f * apothem) + .5f, p.z / (2f * apothem) + .5f));
        }
        for (int i = 0; i < 8; i++) { t.Add(0); t.Add(1 + i); t.Add(1 + (i + 1) % 8); }
        if (depth > 0f)
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = v[1 + i], b = v[1 + (i + 1) % 8], d = Vector3.down * depth;
                int k = v.Count;
                v.AddRange(new[] { a, b, b + d, a + d });
                for (int q = 0; q < 4; q++) uv.Add(Vector2.zero);
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
        var m = new Mesh { name = "Sekizgen" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// Minder dokusu: bej branda, koyu kenar, çizgi roman patlaması ve birkaç şüpheli leke.
    static Texture2D Canvas(bool ice)
    {
        const int S = 1024;
        var tex = new Texture2D(S, S, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
        var px = new Color[S * S];
        Color bas = ice ? new Color(.62f, .82f, .95f) : new Color(.66f, .62f, .55f);
        Color edge = ice ? new Color(.25f, .45f, .7f) : new Color(.15f, .14f, .18f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2f - 1f, w = (y + .5f) / S * 2f - 1f;
                float d = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    d = Mathf.Max(d, Mathf.Abs(u * Mathf.Sin(a) + w * Mathf.Cos(a)));
                }
                float rad = Mathf.Sqrt(u * u + w * w), ang = Mathf.Atan2(w, u);
                float n = Mathf.PerlinNoise(x * .018f, y * .018f) * .6f + Mathf.PerlinNoise(x * .11f, y * .11f) * .4f;
                Color c = bas * (.9f + n * .18f);
                if (ice && Mathf.Abs(Mathf.PerlinNoise(x * .012f + 40f, y * .012f) - .5f) < .012f) c = Color.white;
                if (d > .86f) c = edge * (.9f + n * .2f);
                else if (d > .835f) c = u < 0 ? Red : Blue;
                // Ortadaki patlama
                float spike = .34f + .075f * Mathf.Sign(Mathf.Sin(ang * 11f)) * Mathf.Abs(Mathf.Asin(Mathf.Sin(ang * 11f)) / 1.5708f);
                if (rad < spike + .025f) c = edge;
                if (rad < spike) c = new Color(1f, .62f, .08f) * (.94f + n * .1f);
                if (rad < spike * .78f) c = new Color(.92f, .16f, .14f) * (.94f + n * .1f);
                // Başlangıç çizgileri
                if (Mathf.Abs(w) < .12f && Mathf.Abs(Mathf.Abs(u) - .58f) < .012f) c = u < 0 ? Red : Blue;
                if (!ice && Mathf.PerlinNoise(x * .009f + 91f, y * .009f + 17f) > .79f) c = Color.Lerp(c, new Color(.45f, .2f, .15f), .35f);
                px[y * S + x] = c;
            }
        tex.SetPixels(px);
        tex.Apply(true);
        return tex;
    }
}

/// Karanlık tribünde zıplayan, meşale sallayan yiyecek seyirciler.
public class Crowd : MonoBehaviour
{
    Transform[] people;
    Vector3[] home;
    public static float Excitement;

    public void Build(float radius)
    {
        Prepare();
        var stand = Make.Mat(new Color(.07f, .055f, .11f), 0f, 0f);
        var list = new System.Collections.Generic.List<Transform>();
        for (int row = 0; row < 4; row++)
        {
            float r = radius + row * 1.5f, y = -1.2f + row * .75f;
            int count = 26 + row * 4;
            for (int i = 0; i < count; i++)
            {
                // Kameranın olduğu ön taraf boş
                float a = Mathf.Lerp(-125f, 125f, i / (count - 1f)) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                var g = Person(p, i, row);
                list.Add(g);
            }
            for (int k = 0; k < 24; k++)
            {
                float a = Mathf.Lerp(-130f, 130f, k / 23f);
                var b = Make.Part(PrimitiveType.Cube, transform, Quaternion.Euler(0, a, 0) * new Vector3(0, y - .5f, r + .1f), new Vector3(r * .2f + .4f, .9f, 1.5f), stand, "Basamak");
                b.localRotation = Quaternion.Euler(0, a, 0);
            }
        }
        Finish(list);
    }

    Material[] mats;
    Material eye;

    void Prepare()
    {
        mats = new Material[7];
        for (int i = 0; i < mats.Length; i++) mats[i] = Make.Mat(Color.HSVToRGB(i / 7f, .55f, .55f), .1f, 0f);
        eye = Make.Mat(new Color(.75f, .75f, .8f), 0f, 0f);
    }

    /// Hazır arenanın koltuklarına oturtur.
    public void BuildAt(System.Collections.Generic.List<Vector3> seats)
    {
        Prepare();
        var list = new System.Collections.Generic.List<Transform>();
        for (int i = 0; i < seats.Count; i++) list.Add(Person(seats[i], i, i / 13));
        Finish(list);
    }

    Transform Person(Vector3 p, int i, int row)
    {
        var g = new GameObject("Seyirci").transform;
        g.SetParent(transform, false);
        g.localPosition = p;
        g.localRotation = Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z));
        float fat = .75f + Mathf.Repeat(i * .37f + row * .21f, 1f) * .35f;
        Make.Part(i % 3 == 0 ? PrimitiveType.Capsule : PrimitiveType.Sphere, g, new Vector3(0, .55f, 0), new Vector3(fat, i % 3 == 0 ? .75f : 1.25f, fat), mats[(i * 3 + row * 2) % mats.Length], "Govde");
        for (int s = -1; s <= 1; s += 2)
            Make.Part(PrimitiveType.Sphere, g, new Vector3(.14f * s, .8f, fat * .42f), Vector3.one * .17f, eye, "Goz");
        if ((i * 7 + row * 5) % 9 == 0)
            Make.Part(PrimitiveType.Cube, g, new Vector3(.45f, 1.3f, .1f), new Vector3(.07f, .5f, .07f), Make.Glow(Color.HSVToRGB(Mathf.Repeat(i * .13f, 1f), .8f, 1f), 1.6f), "IsikCubugu").localRotation = Quaternion.Euler(0, 0, -20);
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    void Finish(System.Collections.Generic.List<Transform> list)
    {
        people = list.ToArray();
        home = new Vector3[people.Length];
        for (int i = 0; i < people.Length; i++) home[i] = people[i].localPosition;
    }

    void Update()
    {
        if (people == null) return;
        Excitement = Mathf.MoveTowards(Excitement, .1f, Time.deltaTime * .5f);
        for (int i = 0; i < people.Length; i++)
            people[i].localPosition = home[i] + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * (5.5f + i % 4) + i * 1.3f)) * Excitement);
    }
}




