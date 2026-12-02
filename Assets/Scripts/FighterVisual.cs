using UnityEngine;

/// Yiyecek boksör: gövde = kafa, makarna kollar ve bacaklar, jöle gibi sallanma.
public class FighterVisual : MonoBehaviour
{
    const int Points = 10;
    Transform root, face, mouth;
    readonly Transform[] noodleRoots = new Transform[4];
    readonly Transform[] ends = new Transform[4];
    readonly Mesh[] noodles = new Mesh[4];
    const int Sides = 8;
    readonly Vector3[] verts = new Vector3[Points * Sides], norms = new Vector3[Points * Sides];
    readonly Vector3[] endPos = new Vector3[4], endVel = new Vector3[4];
    readonly Vector3[] buffer = new Vector3[Points];
    readonly TrailRenderer[] trails = new TrailRenderer[4];
    readonly float[] impact = new float[4], swing = new float[4];
    float freeze, jitter;
    Transform[] stars;
    Vector3 lean, leanVel;
    float twist, twistVel;
    Vector3 recoil;
    float hurt, lastFlash = -1f;
    Transform eyes;
    Renderer[] rends;
    MaterialPropertyBlock mpb;
    float squash, squashVel, flash, phase, fall, swell, swellTarget, endScale = 1f;
    Material skin;
    Color skinColor;
    Fighter f;

    public static string NameOf(int i) => CharacterKit.Get(i).Name;

    static readonly Vector3[] Roots =
    {
        new Vector3(-.40f, 1.12f, .08f), new Vector3(.40f, 1.12f, .08f), new Vector3(-.22f, .58f, 0f), new Vector3(.22f, .58f, 0f)
    };

    public void Build(Fighter owner, Color sideColor, int look)
    {
        f = owner; phase = look * 1.7f;
        var l = CharacterKit.Get(look); builtKit = l;
        root = new GameObject("Gorsel").transform;
        root.SetParent(transform, false);
        skinColor = l.Skin;
        skin = Make.Mat(skinColor, .35f);
        var side = Make.Mat(sideColor);
        var white = Make.Mat(Color.white);
        var dark = Make.Mat(new Color(.08f, .08f, .1f));

        Make.Part(l.Shape, root, new Vector3(0, 1.1f, 0), l.Scale, skin, "Govde");
        // Muay Thai şortu takım renginde
        Make.Part(PrimitiveType.Sphere, root, new Vector3(0, .68f, 0), new Vector3(l.Scale.x * .98f, .5f, l.Scale.z * 1.02f), side, "Sort");
        Costume.Dress(look, root, l, sideColor);

        face = new GameObject("Yuz").transform;
        face.SetParent(root, false);
        float front = l.Scale.z * .5f;
        eyes = new GameObject("Gozler").transform;
        eyes.SetParent(face, false);
        eyes.localPosition = new Vector3(0, 1.28f, 0);
        for (int s = -1; s <= 1; s += 2)
        {
            float eye = s < 0 ? .28f : .2f; // şaşı bakış
            Make.Part(PrimitiveType.Sphere, eyes, new Vector3(.15f * s, 0f, front * .88f), Vector3.one * eye, white, "Goz");
            Make.Part(PrimitiveType.Sphere, eyes, new Vector3(.11f * s, -.01f + .03f * s, front * .88f + eye * .42f), Vector3.one * .1f, dark, "Bebek");
            Make.Part(PrimitiveType.Cube, face, new Vector3(.16f * s, 1.44f, front * .95f), new Vector3(.2f, .05f, .06f), dark, "Kas").localRotation = Quaternion.Euler(0, 0, 18 * s);
        }
        mouth = Make.Part(PrimitiveType.Sphere, face, new Vector3(0, 1.02f, front * .95f), new Vector3(.24f, .07f, .08f), dark, "Agiz");
        Make.Part(PrimitiveType.Cube, face, new Vector3(.04f, 1.04f, front * .95f + .035f), new Vector3(.06f, .06f, .03f), white, "Dis");

        // Nakavt yüzü: X gözler ve sarkan dil
        foreach (Transform c in eyes) liveEyes.Add(c);
        deadFace = new GameObject("NakavtYuzu").transform;
        deadFace.SetParent(face, false);
        for (int s = -1; s <= 1; s += 2)
            for (int k = -1; k <= 1; k += 2)
                Make.Part(PrimitiveType.Cube, deadFace, new Vector3(.15f * s, 1.28f, front * .98f + .04f), new Vector3(.27f, .065f, .07f), dark, "X").localRotation = Quaternion.Euler(0, 0, 45 * k);
        tongue = new GameObject("Dil").transform;
        tongue.SetParent(deadFace, false);
        tongue.localPosition = new Vector3(.06f, 1.0f, front * .98f + .03f);
        tongue.localRotation = Quaternion.Euler(-12, 0, -14);
        var pink = Make.Mat(new Color(1f, .42f, .5f));
        Make.Part(PrimitiveType.Capsule, tongue, new Vector3(0, -.13f, .03f), new Vector3(.15f, .15f, .06f), pink, "DilParca");
        Make.Part(PrimitiveType.Cube, tongue, new Vector3(0, -.11f, .065f), new Vector3(.015f, .2f, .01f), Make.Mat(new Color(.8f, .25f, .35f), 0f, 0f), "DilCizgi");
        deadFace.gameObject.SetActive(false);

        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("Makarna" + i);
            go.transform.SetParent(transform, false);
            noodles[i] = new Mesh { name = "Makarna" };
            noodles[i].MarkDynamic();
            noodles[i].vertices = verts;
            noodles[i].triangles = TubeTriangles();
            go.AddComponent<MeshFilter>().sharedMesh = noodles[i];
            go.AddComponent<MeshRenderer>().sharedMaterial = skin;
            noodleRoots[i] = go.transform;
            ends[i] = Make.Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * .4f, Make.Mat(Color.white, .6f), LimbPlan.Names[i]);
            // gerçek boks eldiveni ve ayakkabı: başparmak, bilek bandı, bağcık / taban, burun
            {
                var em = ends[i].GetComponent<MeshRenderer>().sharedMaterial;
                var trim = Make.Mat(new Color(.96f, .96f, .98f), .5f); var ink2 = Make.Mat(new Color(.12f, .1f, .14f), .3f);
                if (i < 2)
                {
                    float sx = i == 0 ? 1f : -1f; // başparmak içe bakar
                    Make.Part(PrimitiveType.Sphere, ends[i], new Vector3(.36f * sx, .06f, .14f), new Vector3(.46f, .5f, .62f), em, "Basparmak");
                    Make.Part(PrimitiveType.Cylinder, ends[i], new Vector3(0, 0, -.5f), new Vector3(.84f, .15f, .84f), trim, "Bilek").localRotation = Quaternion.Euler(90, 0, 0);
                    Make.Part(PrimitiveType.Cube, ends[i], new Vector3(0, .3f, -.22f), new Vector3(.28f, .1f, .34f), trim, "Bagcik");
                }
                else
                {
                    Make.Part(PrimitiveType.Cube, ends[i], new Vector3(0, -.4f, .02f), new Vector3(1.04f, .22f, 1.04f), trim, "Taban");
                    Make.Part(PrimitiveType.Sphere, ends[i], new Vector3(0, -.08f, .34f), new Vector3(.86f, .7f, .5f), trim, "Burun");
                    Make.Part(PrimitiveType.Cube, ends[i], new Vector3(0, .34f, -.05f), new Vector3(.3f, .08f, .5f), ink2, "Bagcik");
                }
            }
            var tr = ends[i].gameObject.AddComponent<TrailRenderer>();
            tr.time = .16f; tr.startWidth = .42f; tr.endWidth = 0f; tr.minVertexDistance = .05f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (Application.isPlaying) tr.sharedMaterial = Fx.TrailMaterial();
            trails[i] = tr;
        }

        stars = new Transform[4];
        var starMat = Make.Mat(new Color(1f, .9f, .2f));
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = Make.Part(PrimitiveType.Cube, root, Vector3.zero, Vector3.one * .16f, starMat, "Yildiz");
            stars[i].gameObject.SetActive(false);
        }
    }

    float posePitch, flat, ride, deadT = -1f;
    float tiredK, sweatT, starT; bool wasDizzy;

    float duck;
    Transform deadFace, tongue;
    readonly System.Collections.Generic.List<Transform> liveEyes = new System.Collections.Generic.List<Transform>();
    /// Canlandırma saati: nakavtta kısa süre sonra durur.
    float T
    {
        get
        {
            if (f == null || !f.KnockedOut) { deadT = -1f; return Time.time; }
            if (deadT < 0f) deadT = Time.time + .5f;
            return Mathf.Min(Time.time, deadT);
        }
    }
    Transform teamRing;
    MeshRenderer[] bodyRends;
    float lift;

    /// Yatan gövde mindere gömülmesin: en alçak parça zeminin üstüne çıkana dek kaldır.
    void KeepAboveFloor(float dt)
    {
        float need = 0f;
        if ((fall > .05f || f.KnockedOut) && transform.position.y > -.5f)
        {
            if (bodyRends == null) bodyRends = root.GetComponentsInChildren<MeshRenderer>(true);
            float low = float.MaxValue;
            foreach (var r in bodyRends)
            {
                if (r == null || !r.gameObject.activeInHierarchy || r.name == "Yildiz") continue;
                var b = r.bounds;
                low = Mathf.Min(low, b.center.y - b.extents.y * .86f);
            }
            if (low < float.MaxValue) need = Mathf.Max(0f, .03f - low);
        }
        lift = need > lift ? need : Mathf.MoveTowards(lift, need, dt * 3f);
        if (lift > 0f) root.position += Vector3.up * lift;
    }

    /// Ayak altında takım renginde halka, tepede ok.
    public void ShowTeam(Color c)
    {
        if (teamRing != null) Destroy(teamRing.gameObject);
        teamRing = new GameObject("TakimHalkasi").transform;
        teamRing.SetParent(transform, false);
        Make.Part(PrimitiveType.Cylinder, teamRing, new Vector3(0, 0, 0), new Vector3(1.5f, .008f, 1.5f), Make.Glow(c, 1.15f), "Dis");
        Make.Part(PrimitiveType.Cylinder, teamRing, new Vector3(0, .006f, 0), new Vector3(1.22f, .008f, 1.22f), Make.Mat(Color.Lerp(c, Color.black, .65f), 0f, 0f), "Ic");
        foreach (var r in teamRing.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rends = null;
    }

    /// Her uzvun ucu, onu yöneten kişinin rengini alır.
    public void SetLimbColor(int limb, Color c)
    {
        if (goldHands && limb < 2) c = GloveColors[glove];
        ends[limb].GetComponent<MeshRenderer>().sharedMaterial.color = c;
        trails[limb].startColor = new Color(c.r, c.g, c.b, .85f);
        trails[limb].endColor = new Color(1, 1, 1, 0);
    }

    // ---- Oynadıkça açılan süsler (Progress.cs) ----
    static readonly Color GoldColor = new Color(1f, .78f, .18f);
    CharacterKit builtKit;
    bool goldHands, aura; Transform crown, cape; float auraNext, crownY, gloveNext; int glove;
    static readonly Color[] GloveColors = { Color.white, new Color(1f, .78f, .18f), new Color(1f, .32f, .08f), new Color(.55f, .9f, 1f) };
    public void Wear(int gloveKind, bool belt, bool auraOn, bool crownOn, bool capeOn)
    {
        if (root == null) return;
        glove = gloveKind; goldHands = glove > 0;
        if (glove > 0) for (int i = 0; i < 2; i++)
        {
            var gmat = Make.Mat(GloveColors[glove], .95f, .05f);
            ends[i].GetComponent<MeshRenderer>().sharedMaterial = gmat;
            foreach (Transform ch in ends[i]) if (ch.name == "Basparmak") ch.GetComponent<MeshRenderer>().sharedMaterial = gmat;
            SetLimbColor(i, GloveColors[glove]);
        }
        if (capeOn)
        {
            var k = builtKit; float back = k.Scale.z * .5f + .08f, shoulder = 1.1f + (k.Shape == PrimitiveType.Capsule ? k.Scale.y * .55f : k.Scale.y * .3f);
            cape = new GameObject("Pelerin").transform; cape.SetParent(root, false); cape.localPosition = new Vector3(0, shoulder, -back);
            Make.Part(PrimitiveType.Cube, cape, new Vector3(0, -.55f, 0), new Vector3(k.Scale.x * .9f, 1.05f, .05f), Make.Mat(new Color(.72f, .06f, .12f), .5f), "Kumas");
            Make.Part(PrimitiveType.Cube, cape, new Vector3(0, -1.08f, 0), new Vector3(k.Scale.x * .92f, .07f, .06f), Make.Mat(GoldColor, .95f), "Kenar");
            Make.Part(PrimitiveType.Cylinder, cape, new Vector3(0, 0, 0), new Vector3(k.Scale.x * .9f, .04f, .14f), Make.Mat(GoldColor, .95f), "Yaka");
        }
        var l = builtKit; var gm = Make.Mat(GoldColor, .95f, .05f);
        if (belt)
        {
            Make.Part(PrimitiveType.Cylinder, root, new Vector3(0, .86f, 0), new Vector3(l.Scale.x * 1.06f, .06f, l.Scale.z * 1.08f), gm, "Kemer");
            Make.Part(PrimitiveType.Cube, root, new Vector3(0, .86f, l.Scale.z * .55f), new Vector3(.34f, .2f, .05f), gm, "Toka");
            Make.Part(PrimitiveType.Sphere, root, new Vector3(0, .86f, l.Scale.z * .57f), new Vector3(.12f, .12f, .05f), Make.Mat(new Color(.9f, .1f, .15f), .9f), "Tas");
        }
        if (crownOn)
        {
            crownY = 1.1f + (l.Shape == PrimitiveType.Capsule ? l.Scale.y : l.Scale.y * .5f) + .5f;
            crown = new GameObject("Tac").transform; crown.SetParent(root, false); crown.localPosition = new Vector3(0, crownY, 0);
            Make.Part(PrimitiveType.Cylinder, crown, Vector3.zero, new Vector3(.5f, .08f, .5f), gm, "Halka");
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; Make.Part(PrimitiveType.Cube, crown, new Vector3(Mathf.Sin(a) * .22f, .1f, Mathf.Cos(a) * .22f), new Vector3(.08f, .16f, .08f), gm, "Dis").localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 45); }
            Make.Part(PrimitiveType.Sphere, crown, new Vector3(0, .05f, .25f), Vector3.one * .08f, Make.Mat(new Color(.2f, .4f, 1f), .9f), "Tas");
        }
        aura = auraOn;
    }
    Transform wingL, wingR, halo;
    /// Yeni aksesuarlar: bit sırası Fighter.Accs ile aynı.
    public void WearMore(int mask)
    {
        if (root == null || mask == 0) return;
        var l = builtKit;
        float front = l.Scale.z * .5f;
        foreach (Transform ch in eyes) { front = Mathf.Max(front, ch.localPosition.z / .88f); break; }
        float top = 1.1f + (l.Shape == PrimitiveType.Capsule ? l.Scale.y : l.Scale.y * .5f);
        float side = l.Scale.x * .5f;
        var dark = Make.Mat(new Color(.06f, .06f, .08f), .9f); var gold = Make.Mat(GoldColor, .95f, .05f);
        bool On(int b) => (mask & (1 << b)) != 0;
        if (On(0)) // gözlük
        {
            for (int s = -1; s <= 1; s += 2) Make.Part(PrimitiveType.Cube, face, new Vector3(.16f * s, 1.29f, front * .97f), new Vector3(.27f, .17f, .05f), dark, "Gozluk");
            Make.Part(PrimitiveType.Cube, face, new Vector3(0, 1.31f, front * .97f), new Vector3(.12f, .04f, .04f), dark, "Kopru");
        }
        if (On(1)) for (int s = -1; s <= 1; s += 2) // bıyık
            Make.Part(PrimitiveType.Capsule, face, new Vector3(.11f * s, 1.13f, front * .99f), new Vector3(.07f, .14f, .07f), Make.Mat(new Color(.2f, .12f, .06f), .3f), "Biyik").localRotation = Quaternion.Euler(0, 0, 70f * s);
        if (On(2)) // papyon
        {
            var red = Make.Mat(new Color(.85f, .08f, .12f), .6f);
            for (int s = -1; s <= 1; s += 2) Make.Part(PrimitiveType.Cube, face, new Vector3(.1f * s, .9f, front * .96f), new Vector3(.16f, .14f, .06f), red, "Papyon").localRotation = Quaternion.Euler(0, 0, 20f * s);
            Make.Part(PrimitiveType.Sphere, face, new Vector3(0, .9f, front * .99f), Vector3.one * .08f, red, "Dugum");
        }
        if (On(3)) // kulaklık
        {
            Make.Part(PrimitiveType.Cylinder, root, new Vector3(0, top - .02f, 0), new Vector3(side * 2.1f, .04f, .1f), dark, "Band").localRotation = Quaternion.Euler(0, 0, 90);
            for (int s = -1; s <= 1; s += 2) Make.Part(PrimitiveType.Cylinder, root, new Vector3((side + .05f) * s, 1.3f, 0), new Vector3(.32f, .06f, .32f), Make.Mat(new Color(.1f, .8f, .9f), .8f), "Kulak").localRotation = Quaternion.Euler(0, 0, 90);
        }
        if (On(4)) for (int i = 0; i < 9; i++) // altın kolye
        { float a = (i / 8f - .5f) * 2.2f; Make.Part(PrimitiveType.Sphere, root, new Vector3(Mathf.Sin(a) * side * .8f, .98f - Mathf.Cos(a) * .12f, Mathf.Cos(a) * front * 1.02f), Vector3.one * .09f, gold, "Kolye"); }
        if (On(5)) // hale
        {
            halo = Make.Part(PrimitiveType.Cylinder, root, new Vector3(0, top + .35f, 0), new Vector3(.6f, .02f, .6f), Make.Glow(new Color(1f, .95f, .5f), 2f), "Hale");
            Make.Part(PrimitiveType.Cylinder, halo, Vector3.zero, new Vector3(.75f, 1.2f, .75f), Make.Mat(new Color(1f, .9f, .4f), .9f, 0f), "HaleIc").gameObject.SetActive(false);
        }
        if (On(6)) for (int s = -1; s <= 1; s += 2) // boynuz
        {
            var h = new GameObject("Boynuz").transform; h.SetParent(root, false); h.localPosition = new Vector3(.22f * s, top - .08f, front * .2f); h.localRotation = Quaternion.Euler(0, 0, -25f * s);
            var mf = h.gameObject.AddComponent<MeshFilter>(); mf.sharedMesh = Make.ConeMesh(.09f, 0f, .32f);
            h.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Make.Mat(new Color(.85f, .1f, .1f), .7f);
        }
        if (On(7)) // kanatlar
        {
            var w = Make.Mat(new Color(.97f, .97f, 1f), .5f);
            wingL = new GameObject("KanatL").transform; wingL.SetParent(root, false); wingL.localPosition = new Vector3(-.18f, 1.25f, -front - .05f);
            wingR = new GameObject("KanatR").transform; wingR.SetParent(root, false); wingR.localPosition = new Vector3(.18f, 1.25f, -front - .05f);
            Make.Part(PrimitiveType.Sphere, wingL, new Vector3(-.45f, .1f, 0), new Vector3(.9f, .45f, .08f), w, "Tuy");
            Make.Part(PrimitiveType.Sphere, wingR, new Vector3(.45f, .1f, 0), new Vector3(.9f, .45f, .08f), w, "Tuy");
        }
        if (On(8)) // parti şapkası
        {
            var h = new GameObject("PartiSapka").transform; h.SetParent(root, false); h.localPosition = new Vector3(.1f, top - .05f, 0); h.localRotation = Quaternion.Euler(0, 0, -12f);
            var mf = h.gameObject.AddComponent<MeshFilter>(); mf.sharedMesh = Make.ConeMesh(.24f, 0f, .55f);
            h.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Make.Mat(new Color(.3f, .6f, 1f), .5f);
            Make.Part(PrimitiveType.Sphere, h, new Vector3(0, .56f, 0), Vector3.one * .12f, Make.Mat(new Color(1f, .85f, .2f), .5f), "Ponpon");
        }
        if (On(9)) for (int i = 0; i < 8; i++) // çiçek tacı
        { float a = i * Mathf.PI / 4f; var c = Color.HSVToRGB(i * .13f % 1f, .6f, 1f); Make.Part(PrimitiveType.Sphere, root, new Vector3(Mathf.Sin(a) * side * .85f, top - .05f, Mathf.Cos(a) * front * .85f), Vector3.one * .15f, Make.Mat(c, .4f), "Cicek"); }
    }

    void Trinkets(float dt)
    {
        if (wingL != null) { float fl = Mathf.Sin(Time.time * (f.VisualVelocity.sqrMagnitude > 1f ? 16f : 6f)) * 25f; wingL.localRotation = Quaternion.Euler(0, 25f + fl, 0); wingR.localRotation = Quaternion.Euler(0, -25f - fl, 0); }
        if (halo != null) halo.localRotation = Quaternion.Euler(0, Time.time * 40f, 0);
        if (cape != null)
        {
            Vector3 v = transform.InverseTransformDirection(f.VisualVelocity);
            float sway = Mathf.Clamp(Mathf.Max(0f, v.z) * 7f, 0f, 55f) + Mathf.Sin(Time.time * 3f) * 4f;
            cape.localRotation = Quaternion.Slerp(cape.localRotation, Quaternion.Euler(-sway, 0, Mathf.Clamp(-v.x * 4f, -15f, 15f)), dt * 6f);
        }
        if (glove >= 2 && Time.time > gloveNext && !f.KnockedOut)
            for (int i = 0; i < 2; i++)
                if (trails[i].emitting)
                {
                    gloveNext = Time.time + .03f;
                    Fx.Puff(ends[i].position, glove == 2 ? new Color(1f, .45f + Random.value * .4f, .08f, .9f) : new Color(.8f, .95f, 1f, .9f), 1, glove == 2 ? .35f : .25f, glove == 2 ? 2.5f : 1.2f);
                }
        if (crown != null) { crown.localPosition = new Vector3(0, crownY + Mathf.Sin(Time.time * 2.5f) * .06f, 0); crown.localRotation = Quaternion.Euler(0, Time.time * 60f, 0); crown.gameObject.SetActive(!f.KnockedOut); }
        if (aura && !f.KnockedOut && Time.time > auraNext && !f.Staged)
        {
            auraNext = Time.time + .16f;
            Fx.Puff(transform.position + Vector3.up * 1.1f + Random.insideUnitSphere * .9f, Color.HSVToRGB(.12f + Random.value * .06f, .5f, 1f), 1, .18f, 1.2f);
        }
    }

    public void NoFlash() => flash = Mathf.Min(flash, .6f);
    public Transform End(int i) => ends[i];
    /// Geçici renk: tuzakta kararır, yapışkana bulanır, biberle kızarır…
    float tintT, tintDur; Color tintCol; bool tinted; MaterialPropertyBlock tpb;
    public void Tint(Color c, float secs) { tintCol = c; tintT = tintDur = secs; }
    void TintTick(float dt)
    {
        if (tintT <= 0f && !tinted) return;
        tintT -= dt;
        if (bodyRends == null) bodyRends = root.GetComponentsInChildren<MeshRenderer>(true);
        if (tpb == null) tpb = new MaterialPropertyBlock();
        float a = tintT > 0f ? Mathf.Clamp01(tintT / Mathf.Min(.4f, tintDur * .6f)) * Mathf.Clamp01((tintDur - tintT) / Mathf.Min(.12f, tintDur * .25f) + .35f) * .72f : 0f;
        foreach (var r in bodyRends)
        {
            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_Color")) continue;
            r.GetPropertyBlock(tpb);
            tpb.SetColor("_Color", Color.Lerp(r.sharedMaterial.color, tintCol, a));
            r.SetPropertyBlock(tpb);
        }
        tinted = tintT > 0f;
    }

    /// Biber yiyince surat kızarır: kocaman kırmızı yanaklar ve kızaran yüz.
    Transform blush; float blushWant, blushNow;
    public void Blush(float a)
    {
        blushWant = a;
        if (blush == null && a > 0f)
        {
            blush = new GameObject("Kizarma").transform; blush.SetParent(face, false);
            var red = Make.Mat(new Color(1f, .12f, .08f), .3f, 0f);
            float fr = Mathf.Max(.3f, eyes.localPosition.z) ;
            foreach (Transform ch in eyes) { fr = Mathf.Max(fr, ch.localPosition.z); break; }
            for (int s = -1; s <= 1; s += 2) Make.Part(PrimitiveType.Sphere, blush, new Vector3(.3f * s, 1.12f, fr * .98f), new Vector3(.26f, .16f, .08f), red, "Yanak");
            Make.Part(PrimitiveType.Sphere, blush, new Vector3(0, 1.22f, fr * .9f), new Vector3(.75f, .5f, .1f), Make.Mat(new Color(1f, .2f, .15f, .6f), .2f, 0f), "KirmiziYuz");
        }
    }
    /// Özel hareket versiyonu: yumruk/ayak büyüklüğü (1 = normal).
    public float HandScale = 1f; float handNow = 1f;
    int gest, gestShown; float gestT0, gestW; GesturePose gp;

    /// Vuran uzvun ucu ezilir.
    public void Impact(int limb) => impact[limb] = 1f;

    /// Vuruş başlarken gövde de savrulur.
    public void Swing(int limb, float power)
    {
        int s = limb % 2 == 0 ? -1 : 1;
        leanVel += new Vector3(power * 330f, 0, (limb < 2 ? s : -s) * power * 120f);
        twistVel += -s * power * 800f;
        squashVel += power * 1.6f;
        swing[limb] = 1f;
    }

    /// Kaçarken gövde yana yatar ve ezilir.
    public void Dodge(Vector3 worldDir)
    {
        Vector3 l = transform.InverseTransformDirection(worldDir);
        leanVel += new Vector3(l.z, 0, -l.x) * 620f;
        squashVel -= 3.5f;
    }

    /// Vurulan karakter donma anında titrer.
    public void Freeze(float seconds, float amount) { freeze = Mathf.Max(freeze, seconds); jitter = amount; }

    public void ResetFor(Twist t)
    {
        endScale = t == Twist.DevEldiven ? 2f : 1f;
        lean = leanVel = recoil = Vector3.zero; hurt = 0f; twist = twistVel = freeze = 0f; squash = squashVel = flash = fall = 0f;
        for (int i = 0; i < 4; i++) { endPos[i] = transform.TransformPoint(Roots[i] - Vector3.up * f.HalfHeight); endVel[i] = Vector3.zero; }
        SetBruise(0f);
    }

    public Vector3 EndPosition(int limb) => endPos[limb];

    public void Hit(Vector3 worldDir, float power, int limb)
    {
        NetGame.Hit(f, worldDir, power, limb);
        Vector3 l = transform.InverseTransformDirection(worldDir);
        // Gövde darbe yönünde anında kırılır, sonra yayla döner
        lean += new Vector3(l.z, 0, -l.x) * Mathf.Min(power * 20f, 34f);
        leanVel += new Vector3(l.z, 0, -l.x) * power * 420f;
        twist += (limb % 2 == 0 ? 1f : -1f) * Mathf.Min(power * 20f, 32f);
        recoil += worldDir * Mathf.Min(power * .2f, .34f);
        squash = Mathf.Clamp(squash - power * .16f, -.38f, .4f);
        squashVel -= power * 4f;
        flash = 1f; hurt = Mathf.Max(hurt, Mathf.Clamp01(.45f + power * .4f));
        for (int i = 0; i < 4; i++) endVel[i] += (worldDir + Random.insideUnitSphere) * power * 6f;
    }

    public void SetBruise(float lost)
    {
        swellTarget = lost * .35f;
        skin.color = Color.Lerp(skinColor, new Color(.75f, .3f, .6f), lost * .5f);
    }

    void LateUpdate()
    {
        if (root == null) return;
        float dt = Mathf.Min(Time.deltaTime, .033f);
        if (dt <= 0f) return;

        Trinkets(dt);
        bool dead = f.KnockedOut;
        if (deadFace.gameObject.activeSelf != dead)
        {
            deadFace.gameObject.SetActive(dead);
            foreach (var e in liveEyes) e.gameObject.SetActive(!dead);
        }
        Vector3 vel = dead ? Vector3.zero : transform.InverseTransformDirection(f.VisualVelocity);
        Vector3 target = new Vector3(vel.z, 0, -vel.x) * 1.8f;
        if (f.Dizzy) target += new Vector3(Mathf.Sin(T * 6f), 0, Mathf.Cos(T * 5f)) * 24f; // sersem: sallanır
        target.z += f.LegDisagree * Mathf.Sin(T * 25f) * 12f;
        leanVel += ((target - lean) * 130f - leanVel * 13f) * dt;
        lean = Vector3.ClampMagnitude(lean + leanVel * dt, 60f);
        squashVel += (-squash * 160f - squashVel * 12f) * dt;
        squash = Mathf.Clamp(squash + squashVel * dt, -.45f, .45f);
        twistVel += (-twist * 190f - twistVel * 13f) * dt;
        twist = Mathf.Clamp(twist + twistVel * dt, -50f, 50f);
        for (int i = 0; i < 4; i++) { impact[i] = Mathf.MoveTowards(impact[i], 0f, dt * 9f); swing[i] = Mathf.MoveTowards(swing[i], 0f, dt * 5f); }
        freeze -= Time.unscaledDeltaTime;
        fall = Mathf.MoveTowards(fall, f.LyingDown ? 1f : 0f, dt * 6f);
        flash = Mathf.MoveTowards(flash, 0f, dt * 4f);
        swell = Mathf.Lerp(swell, swellTarget, dt * 6f);

        float speed = new Vector2(vel.x, vel.z).magnitude;
        float walk = Mathf.Clamp01(speed / 3.5f);
        float step = T * 9.5f + phase;
        float bob = Mathf.Abs(Mathf.Sin(step)) * .12f * walk + Mathf.Sin(T * 4f + phase) * .025f;
        var pose = f.Style.Pose; float idle = 1f - walk;
        if (pose == FightStyle.Stance.Zipla) bob += Mathf.Abs(Mathf.Sin(T * 7f)) * .1f * idle;       // kickboksçu zıplar
        else if (pose == FightStyle.Stance.Sumo || pose == FightStyle.Stance.Gures) bob -= .12f * idle; // alçak duruş
        else if (pose == FightStyle.Stance.Ustat) bob -= .08f * idle;
        else if (pose == FightStyle.Stance.Ginga) bob += (Mathf.Sin(T * 6.4f) * .08f - .05f) * idle;
        root.localPosition = new Vector3(0, -f.HalfHeight + bob - fall * .25f, -fall * .3f);
        if (freeze > 0f) root.localPosition += Random.insideUnitSphere * jitter;
        root.localRotation = Quaternion.Euler(lean.x - fall * 82f, twist + (f.SpinningLimb >= 0 ? f.SpinAngle(f.SpinningLimb) : f.Whirling ? T * 1500f : f.Dancing ? Mathf.Sin(T * 7f) * 90f : 0f), lean.z);
        // Özel vuruş duruşları: dalışta öne uzan, uçuşta kol bacak açık
        flat = Mathf.MoveTowards(flat, f.Flat ? 1f : 0f, dt * (f.Flat ? 14f : 4f));
        ride = Mathf.MoveTowards(ride, f.Pose == SigPose.Binis ? .72f : 0f, dt * 5f);
        root.localPosition += Vector3.up * (ride + (f.Pose == SigPose.Binis ? Mathf.Abs(Mathf.Sin(T * 9f)) * .22f : 0f));
        float pw = f.Pose == SigPose.Dalis ? 62f : f.Pose == SigPose.Yumrukla ? 26f : f.Pose == SigPose.Ucus ? 48f : 0f;
        posePitch = Mathf.MoveTowards(posePitch, pw, dt * 620f);
        if (posePitch > .5f) root.localRotation *= Quaternion.Euler(posePitch, 0, 0);
        if (f.Dancing) root.localPosition += Vector3.up * Mathf.Abs(Mathf.Sin(T * 11f)) * .45f;
        if (f.TrippingLeg >= 0) root.localPosition += Vector3.down * .28f;
        duck = Mathf.MoveTowards(duck, f.Ducking ? 1f : 0f, dt * 16f);
        root.localRotation *= Quaternion.Euler(duck * 14f, 0, 0);
        bool tipsy = builtKit != null && builtKit.Super == SuperMove.SarhosYumruk && !f.KnockedOut;
        if (tipsy || f.Dizzy) // sarhoş hep sallanır; sersemleyen de sallanır
        {
            float k = tipsy && !f.Dizzy ? 1f : 1.6f;
            root.localRotation *= Quaternion.Euler(Mathf.Sin(T * 1.7f) * 6f * k, 0, Mathf.Sin(T * 2.3f) * 10f * k);
            if (tipsy && Random.value < dt * .8f) Fx.Puff(transform.position + Vector3.up * 1.9f, new Color(1f, .6f, .9f, .8f), 2, .22f, 1.2f); // hık!
        }
        // yorgun: öne eğilir, hızlı hızlı solur, ter döker
        tiredK = Mathf.MoveTowards(tiredK, f.Tired && !f.Dizzy && !f.LyingDown ? 1f : 0f, dt * 3f);
        if (tiredK > .01f)
        {
            float pant = Mathf.Abs(Mathf.Sin(T * 7f));
            root.localRotation *= Quaternion.Euler(tiredK * (10f + pant * 4f), 0, 0);
            root.localPosition += Vector3.down * tiredK * (.04f + pant * .04f);
            sweatT -= dt;
            if (sweatT <= 0f && tiredK > .5f && Application.isPlaying)
            {
                sweatT = Random.Range(.07f, .14f);
                Vector2 r2 = Random.insideUnitCircle;
                Fx.Sweat(transform.TransformPoint(new Vector3(r2.x * .25f, .72f, .1f + r2.y * .1f)), new Vector3(r2.x * 2f, 2.2f, r2.y * 2f));
            }
        }
        float w = 1f + swell - squash * .5f;
        root.localScale = new Vector3(w, 1f + squash, w);
        if (flat > .01f) root.localScale = Vector3.Scale(root.localScale, new Vector3(1f + flat * .65f, 1f - flat * .74f, 1f + flat * .65f)); // pide
        if (duck > .01f) root.localScale = Vector3.Scale(root.localScale, new Vector3(1f + duck * .14f, 1f - duck * .38f, 1f + duck * .14f)); // eğilme
        // Giriş sahnesi hareketi
        if (f.Gesture != gest) { gest = f.Gesture; if (gest > 0) { gestShown = gest; gestT0 = Time.time; } }
        gestW = Mathf.MoveTowards(gestW, gest > 0 ? 1f : 0f, dt * 8f);
        if (gestW > .001f)
        {
            gp = Gestures.Eval(gestShown, (Time.time - gestT0) * Gestures.Rate);
            root.localPosition += gp.Off * gestW;
            root.localRotation *= Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(gp.Rot), gestW);
            root.localScale = Vector3.Scale(root.localScale, new Vector3(1f, Mathf.Lerp(1f, gp.Tall, gestW), 1f));
        }
        recoil *= Mathf.Exp(-9f * dt);
        root.position += recoil;
        hurt = Mathf.MoveTowards(hurt, 0f, dt * 2.2f);
        TintTick(dt);
        if (blush != null) { blushNow = Mathf.MoveTowards(blushNow, blushWant, dt * 3f); blush.localScale = Vector3.one * blushNow; blush.gameObject.SetActive(blushNow > .02f); }
        eyes.localScale = new Vector3(1f + hurt * .15f, Mathf.Lerp(1f, .16f, hurt), 1f); // gözler sımsıkı kapanır
        float fl = flash > .72f ? .75f : 0f;
        if (fl != lastFlash)
        {
            lastFlash = fl;
            if (rends == null) { rends = GetComponentsInChildren<MeshRenderer>(true); mpb = new MaterialPropertyBlock(); }
            mpb.SetFloat("_Flash", fl);
            foreach (var re in rends) if (re != null) re.SetPropertyBlock(mpb);
        }
        face.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(T * 30f) * flash * 14f);
        mouth.localScale = dead ? new Vector3(.3f, .2f, .08f) : new Vector3(.24f + hurt * .06f, .07f + hurt * .3f + (f.AnyCharge ? .08f : 0f), .08f);

        if (teamRing != null)
        {
            teamRing.gameObject.SetActive(!f.KnockedOut && transform.position.y < 20f);
            teamRing.position = new Vector3(transform.position.x, .03f, transform.position.z);
            teamRing.rotation = Quaternion.identity;
        }
        KeepAboveFloor(dt);
        for (int i = 0; i < 4; i++) UpdateLimb(i, dt, walk, step);

        bool dz = f.Dizzy && !f.KnockedOut;
        for (int i = 0; i < stars.Length; i++)
        {
            bool on = dz || f.Down && !f.KnockedOut;
            if (stars[i].gameObject.activeSelf != on) stars[i].gameObject.SetActive(on);
            float a = T * (dz ? 6.5f : 5f) + i * Mathf.PI * 2f / stars.Length;
            stars[i].localPosition = new Vector3(Mathf.Cos(a) * .6f, 2.05f + Mathf.Sin(T * 9f + i * 1.7f) * .07f, Mathf.Sin(a) * .6f);
            stars[i].localRotation = Quaternion.Euler(T * 200f, 45f, T * 140f);
        }
        // sersem ya da yerde: başının çevresinde yıldızlar uçuşur
        if ((dz || f.LyingDown && !f.KnockedOut) && Application.isPlaying)
        {
            Vector3 head = transform.TransformPoint(new Vector3(0, .95f, 0));
            if (dz && !wasDizzy) for (int k = 0; k < 8; k++) Fx.LocalStar(head, Random.onUnitSphere * 2.4f + Vector3.up * 1.2f, .4f, .5f);
            starT -= dt;
            if (starT <= 0f) { starT = .07f; foreach (var s in stars) Fx.LocalStar(s.position, Vector3.up * .35f, .3f, .3f); }
        }
        wasDizzy = dz;
    }

    /// Editör önizlemesi için uzuvları yerine oturtur.
    public void PoseNow()
    {
        ResetFor(Twist.Normal);
        root.localPosition = new Vector3(0, -f.HalfHeight, 0);
        for (int n = 0; n < 60; n++)
            for (int i = 0; i < 4; i++) UpdateLimb(i, .02f, 0f, 0f);
    }

    void UpdateLimb(int i, float dt, float walk, float step)
    {
        bool arm = i < 2;
        int s = i % 2 == 0 ? -1 : 1;
        var st = f.Limbs[i];
        float size = (arm ? .4f : .34f) * endScale;

        Vector3 rest;
        if (arm)
        {
            rest = new Vector3(.5f * s, 1.02f + Mathf.Sin(T * 5f + s + phase) * .06f, .42f);
            float still = 1f - walk;
            switch (f.Style.Pose) // stile göre duruş
            {
                case FightStyle.Stance.Gard: rest = Vector3.Lerp(rest, new Vector3(.24f * s, 1.32f + Mathf.Sin(T * 6f + s) * .05f, .5f + (s > 0 ? .12f : 0f)), .8f); break;
                case FightStyle.Stance.Zipla: rest = new Vector3(.34f * s, 1.2f + Mathf.Abs(Mathf.Sin(T * 7f)) * .1f, .45f + (s < 0 ? .15f : 0f)); break;
                case FightStyle.Stance.Gures: rest = new Vector3(.6f * s, .85f, .7f + Mathf.Sin(T * 3f + s) * .05f); break;
                case FightStyle.Stance.Ustat: rest = s < 0 ? new Vector3(.12f, 1.15f, .85f) : new Vector3(.4f, .9f, .2f); break;
                case FightStyle.Stance.Ginga: rest = new Vector3(.55f * s, 1.05f + Mathf.Sin(T * 3.2f + s * 1.5f) * .35f, .25f + Mathf.Sin(T * 3.2f) * .2f * s); break;
                case FightStyle.Stance.Sumo: rest = new Vector3(.62f * s, .7f, .55f); break;
                case FightStyle.Stance.Sokak: rest = new Vector3(.4f * s, 1.12f, .4f + (s < 0 ? .1f : 0f)); break;
            }
            rest = Vector3.Lerp(new Vector3(.5f * s, 1.02f, .3f), rest, Mathf.Max(still, .45f));
            if (f.GuardArm(i)) rest = new Vector3(.16f * s, 1.35f, .62f);
            else if (f.Ducking) rest = new Vector3(.22f * s, .5f, .66f);
        }
        else
        {
            float k = Mathf.Sin(step + (s > 0 ? Mathf.PI : 0f));
            rest = new Vector3(.24f * s, .14f + Mathf.Max(0f, k) * .3f * walk, .04f + Mathf.Cos(step + (s > 0 ? Mathf.PI : 0f)) * .28f * walk);
            rest += f.LegStick(i) * .18f;
            var pz = f.Style.Pose;
            float wide = pz == FightStyle.Stance.Sumo ? .2f : pz == FightStyle.Stance.Ustat || pz == FightStyle.Stance.Gures ? .12f : pz == FightStyle.Stance.Ginga ? .14f : 0f;
            rest.x += wide * s * (1f - walk);
            if (pz == FightStyle.Stance.Ginga) rest.z += Mathf.Sin(T * 3.2f) * .3f * s * (1f - walk); // ginga: ayaklar ileri geri
            if (pz == FightStyle.Stance.Zipla) rest.y += Mathf.Abs(Mathf.Sin(T * 7f)) * .08f * (1f - walk);
            rest.x += s * f.LegDisagree * .35f;
        }
        if (f.Pose == SigPose.Binis) rest = arm ? new Vector3(.3f * s, 1.75f + (s > 0 ? Mathf.Sin(T * 14f) * .35f + .4f : 0f), .55f) : new Vector3(.62f * s, .75f, .1f);
        else if (f.Pose == SigPose.Otur) rest = arm ? new Vector3(.75f * s, 1.05f, .25f) : new Vector3(.25f * s, .35f, .75f);
        else if (f.Pose == SigPose.Dalis && arm) rest = new Vector3(.3f * s, .75f, 1.25f);
        else if (f.Pose == SigPose.Yumrukla && arm) rest = new Vector3(.2f * s, .45f + .65f * Mathf.Abs(Mathf.Sin(T * 13f + s * .8f)), .95f);
        else if (f.Pose == SigPose.Tut && arm) rest = new Vector3(.22f * s, 1.1f, 1.05f);
        else if (f.Pose == SigPose.Ucus) rest = arm ? new Vector3(1.1f * s, 1.3f, .35f) : new Vector3(.6f * s, .4f, -.45f);
        else if (f.Dancing && arm) rest = new Vector3(.55f * s, 1.3f + Mathf.Sin(T * 11f + s * 1.6f) * .55f, .2f);
        else if (f.Whirling && arm) rest = new Vector3(1.35f * s, 1.05f, 0f);
        else if (f.Dizzy || f.KnockedOut || f.Down) rest = arm ? new Vector3(.75f * s, .35f, -.1f) : new Vector3(.35f * s, .25f, .45f);
        if (arm && tiredK > .01f && !f.IsGuarding && f.Pose == SigPose.Yok && !f.Dancing && !f.Whirling)
            rest = Vector3.Lerp(rest, new Vector3(.62f * s, .5f + Mathf.Abs(Mathf.Sin(T * 7f)) * .05f, .3f), tiredK * .85f); // yorgun: kollar aşağı sarkar

        if (st.Charge > 0f)
        {
            rest = arm ? new Vector3(.7f * s, 1.15f, -.5f) : new Vector3(.55f * s, .45f, -.55f);
            rest += Random.insideUnitSphere * .1f * st.Charge * st.Charge;
            size *= 1f + st.Charge * .6f;
        }

        Vector3 want = transform.TransformPoint(rest - Vector3.up * f.HalfHeight);
        if (gestW > .01f) want = Vector3.Lerp(want, root.TransformPoint(i == 0 ? gp.L : i == 1 ? gp.R : i == 2 ? gp.FL : gp.FR), gestW);
        if (st.Attacking)
        {
            float e = st.Extend;
            float h = arm ? 1.15f : st.Heavy ? 1.25f : .45f;
            Vector3 hit = new Vector3(.1f * s + (arm ? 0f : s * (1f - e) * .9f), h, st.Reach);
            if (st.Spin) hit = Quaternion.Euler(0, f.SpinAngle(i), 0) * new Vector3(0, arm ? 1.2f : st.Air && f.DownFoeNear(2.8f) ? .35f : 1.05f, st.Reach); // yerdekine alçaktan
            else if (st.Move == Move.Celme) hit = Quaternion.Euler(0, Mathf.Lerp(-75f, 75f, Mathf.Clamp01((st.Progress - st.Wind) / (st.ActiveEnd - st.Wind))) * -s, 0) * new Vector3(0, .14f, st.Reach);
            else if (st.Move == Move.Tekme) hit.y = .85f;
            want = Vector3.LerpUnclamped(want, transform.TransformPoint(hit - Vector3.up * f.HalfHeight), e);
            size *= 1f + Mathf.Max(0f, e) * (st.Heavy ? .95f : .42f); // yumruk yaklaştıkça büyür
            endPos[i] = want; endVel[i] = Vector3.zero;
        }
        else
        {
            endVel[i] += ((want - endPos[i]) * 260f - endVel[i] * 15f) * dt;
            endPos[i] += endVel[i] * dt;
            if ((endPos[i] - want).sqrMagnitude > 9f) { endPos[i] = want; endVel[i] = Vector3.zero; }
        }
        bool onRing = transform.position.y > -.5f;
        if (onRing && endPos[i].y < size * .4f) endPos[i].y = size * .4f; // eldiven ve ayak minderin altına inmesin
        Vector3 shoulder = root.TransformPoint(Roots[i]);
        ends[i].position = endPos[i];
        Vector3 aim = endPos[i] - shoulder;
        if (arm) ends[i].rotation = st.Attacking && aim.sqrMagnitude > .01f ? Quaternion.LookRotation(aim, transform.up) : transform.rotation;
        else
        {
            // ayak: dururken gövdeyle aynı yöne bakar (burun hafif dışa); tekmede taban hedefe, burun yukarı
            Quaternion want2 = transform.rotation * Quaternion.Euler(0, i == 2 ? -10f : 10f, 0);
            if (st.Attacking && aim.sqrMagnitude > .01f)
            {
                Vector3 an = aim.normalized, toe = Vector3.ProjectOnPlane(transform.up + transform.forward * .3f, an);
                if (toe.sqrMagnitude > .001f) want2 = Quaternion.LookRotation(toe.normalized, -an);
            }
            ends[i].rotation = Quaternion.Slerp(ends[i].rotation, want2, Mathf.Clamp01(dt * 22f));
        }
        float q0 = impact[i];
        Vector3 sc = arm ? Vector3.one * size : new Vector3(size * .85f, size * .7f, size * 1.25f);
        sc *= handNow = Mathf.MoveTowards(handNow, HandScale, dt * 4f);
        float stretch = st.Attacking ? (st.Live ? .4f : 0f) : 0f;
        if (!arm) stretch = 0f; // ayakkabı tekmede uzamaz (taban hedefe bakıyor)
        ends[i].localScale = Vector3.Scale(sc, new Vector3(1f + q0 * .45f - stretch * .25f, 1f + q0 * .45f - stretch * .25f, 1f - q0 * .5f + stretch));
        trails[i].emitting = st.Live;
        trails[i].startWidth = size * (st.Heavy ? 1.25f : 1f);

        // Sarkan makarna eğrisi
        Vector3 a = shoulder;
        Vector3 b = endPos[i];
        float slack = Mathf.Clamp(1.1f - (b - a).magnitude, 0f, .6f);
        Vector3 mid = (a + b) * .5f + (arm ? Vector3.down * slack * .7f : transform.forward * slack * .35f)
                      + transform.right * (s * .18f);
        for (int p = 0; p < Points; p++)
        {
            float t = p / (Points - 1f);
            Vector3 q = Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, b, t), t);
            q += transform.up * (Mathf.Sin(t * Mathf.PI * 2f + T * 9f + i) * .03f * Mathf.Sin(t * Mathf.PI));
            if (onRing && q.y < .09f) q.y = .09f;
            buffer[p] = q;
        }
        float thin = Mathf.Clamp(1.25f / Mathf.Max(.6f, (b - a).magnitude), .55f, 1.15f); // uzadıkça incelir
        BuildTube(i, (arm ? .085f : .11f) * thin, (arm ? .065f : .085f) * thin);
    }

    static int[] TubeTriangles()
    {
        var t = new int[(Points - 1) * Sides * 6];
        int k = 0;
        for (int p = 0; p < Points - 1; p++)
            for (int s = 0; s < Sides; s++)
            {
                int a = p * Sides + s, b = p * Sides + (s + 1) % Sides, c = a + Sides, d = b + Sides;
                t[k++] = a; t[k++] = b; t[k++] = c; t[k++] = b; t[k++] = d; t[k++] = c;
            }
        return t;
    }

    void BuildTube(int i, float r0, float r1)
    {
        // Nesne uzayında yaz: kök, boksörle birlikte döner
        Transform tr = noodleRoots[i];
        Vector3 up = Vector3.up;
        for (int p = 0; p < Points; p++) buffer[p] = tr.InverseTransformPoint(buffer[p]);
        for (int p = 0; p < Points; p++)
        {
            Vector3 dir = (buffer[Mathf.Min(p + 1, Points - 1)] - buffer[Mathf.Max(p - 1, 0)]).normalized;
            if (dir.sqrMagnitude < .5f) dir = Vector3.forward;
            Vector3 x = Vector3.Cross(Mathf.Abs(dir.y) > .95f ? Vector3.right : up, dir).normalized;
            Vector3 y = Vector3.Cross(dir, x);
            float r = Mathf.Lerp(r0, r1, p / (Points - 1f));
            for (int s = 0; s < Sides; s++)
            {
                float a = s * Mathf.PI * 2f / Sides;
                Vector3 n = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                norms[p * Sides + s] = n;
                verts[p * Sides + s] = buffer[p] + n * r;
            }
        }
        noodles[i].vertices = verts;
        noodles[i].normals = norms;
        noodles[i].RecalculateBounds();
    }
}


