using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Asset Store'dan inen MMA Arena paketini oyuna bağlar.
public static class MmaArenaSetup
{
    const string Demo = "Assets/MarpaStudio/Scene/DemoScene.unity";

    [MenuItem("Boks Parti/MMA Arena Paketini Al")]
    public static void Import()
    {
        string p = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
            "Library/Unity/Asset Store-5.x/Marpa Studio/3D ModelsEnvironments/MMA Arena.unitypackage");
        Debug.Log("[MMA] İçe aktarılıyor, dosya var=" + System.IO.File.Exists(p));
        AssetDatabase.ImportPackage(p, false);
    }

    [MenuItem("Boks Parti/MMA Arena İncele")]
    public static void Inspect()
    {
        EditorSceneManager.OpenScene(Demo);
        var sb = new StringBuilder("[MMA] İNCELEME\n");
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            sb.AppendLine("KÖK " + go.name + " poz=" + go.transform.position + " ölçek=" + go.transform.lossyScale + " çocuk=" + go.transform.childCount);
            foreach (Transform c in go.transform) if (go.transform.childCount < 40) sb.AppendLine("   - " + c.name + " " + c.position);
        }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.name.Contains("Octagon") || r.name.Contains("Floor")) sb.AppendLine("REND " + r.name + " c=" + r.bounds.center.ToString("F2") + " s=" + r.bounds.size.ToString("F2"));
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            sb.AppendLine("IŞIK " + l.name + " " + l.type + " " + l.lightmapBakeType + " i=" + l.intensity + " r=" + l.range + " p=" + l.transform.position);
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            sb.AppendLine("KAMERA " + c.name + " " + c.transform.position + " " + c.transform.eulerAngles);
        int tris = 0, n = 0;
        foreach (var m in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (m.sharedMesh != null) { tris += (int)(m.sharedMesh.GetIndexCount(0) / 3); n++; }
        sb.AppendLine("MESH " + n + " ÜÇGEN " + tris + " lightmap=" + LightmapSettings.lightmaps.Length);
        Debug.Log(sb.ToString());
        System.IO.File.WriteAllText("Logs/mma.txt", sb.ToString());
    }

    const string GameScene = "Assets/Scenes/MmaArena.unity";
    const float Scale = 1.8f, ScaleY = 1.25f; // geniş saha

    /// Stil malzemelerini dosyaya yazar: kullanılmayan normal/metal/AO dokuları sürüme girmez, boyut küçülür.
    static void Bake(GameObject building, CustomArena arena)
    {
        System.IO.Directory.CreateDirectory("Assets/Stil");
        AssetDatabase.Refresh();
        var sh = Resources.Load<Shader>("BoksSoft");
        var done = new System.Collections.Generic.Dictionary<string, Material>();
        int i = 0;
        foreach (var r in building.GetComponentsInChildren<MeshRenderer>())
        {
            var src = r.sharedMaterials;
            bool alt = r.name.StartsWith(arena.seatPrefix) && (i++ / 6) % 2 == 1;
            for (int k = 0; k < src.Length; k++)
            {
                if (src[k] == null) continue;
                string key = src[k].name + (alt ? "_2" : "");
                if (!done.TryGetValue(key, out var m))
                {
                    var tex = src[k].mainTexture;
                    if (tex != null && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) is TextureImporter ti && ti.maxTextureSize > 512)
                    {
                        ti.maxTextureSize = 512;
                        ti.SaveAndReimport();
                    }
                    m = Object.Instantiate(arena.Convert(sh, src[k], alt));
                    string path = "Assets/Stil/" + key + ".mat";
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(m, path);
                    done[key] = m;
                }
                src[k] = m;
            }
            r.sharedMaterials = src;
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Boks Parti/MMA Arena Sahnesini Kur")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(Demo);
        EditorSceneManager.SaveScene(scene, GameScene);
        GameObject building = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go.name == "Building") building = go;
            else Object.DestroyImmediate(go); // demo kamerası ve 30 gerçek zamanlı spot: ışığı oyun kuruyor
        }
        // Minder üstü y=0'a gelsin
        float top = 0f;
        foreach (var r in building.GetComponentsInChildren<Renderer>()) if (r.name == "OctagonFloor") top = r.bounds.max.y;
        foreach (var r in building.GetComponentsInChildren<Renderer>())
            if (!r.name.StartsWith("Octagon")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        building.transform.localScale = new Vector3(Scale, ScaleY, Scale);
        building.transform.position = new Vector3(0, -top * ScaleY, 0);
        foreach (var r in building.GetComponentsInChildren<Renderer>())
            if (r.name.StartsWith("Truss") && r.bounds.center.z < -1f) r.enabled = false; // kameranın önünü kapatmasın
        Lightmapping.Cancel();
        Bake(building, building.AddComponent<CustomArena>());
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/MarpaStudio/Built-In/Materials" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }
        new GameObject("Mac").AddComponent<MatchManager>();
        var view = new GameObject("Onizleme").transform;
        MatchManager.Lights(true, 8.2f);
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.transform.SetParent(view);
        var cam = new GameObject("OnizlemeKamera").AddComponent<Camera>();
        cam.transform.SetParent(view);
        cam.transform.position = -GameCamera.View * 22f;
        cam.transform.rotation = Quaternion.LookRotation(GameCamera.View);
        cam.fieldOfView = 42f;
        RenderSettings.skybox = null;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), GameScene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameScene, true) };
        AssetDatabase.SaveAssets();
        var sb = new StringBuilder("[MMA] KURULDU top=" + top + "\n");
        foreach (var r in building.GetComponentsInChildren<Renderer>())
            if (r.name.Contains("Score") || r.name.Contains("Truss") || r.name.Contains("LightScreen") || r.name.Contains("CeilingFrame"))
                sb.AppendLine(r.name + " c=" + r.bounds.center.ToString("F1") + " s=" + r.bounds.size.ToString("F1"));
        System.IO.File.WriteAllText("Logs/mma2.txt", sb.ToString());
        Debug.Log(sb.ToString());
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
}
