using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Proje ilk açıldığında sahneyi oluşturur. Elle: Boks Parti > Sahneyi Kur
[InitializeOnLoad]
public static class BoksSetup
{
    const string ScenePath = "Assets/Scenes/Ring.unity";

    static BoksSetup() { EditorApplication.delayCall += () => { if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode) CreateScene(); }; }

    /// Play'e basınca silinen, sadece editörde görünen örnek ring ve boksörler.
    static void BuildPreview(MatchManager mm)
    {
        var root = new GameObject("Onizleme").transform;
        Arena.Build(5.5f, Twist.Normal).transform.SetParent(root);
        for (int i = 0; i < 8; i++)
        {
            var go = new GameObject(FighterVisual.NameOf(i));
            go.transform.SetParent(root);
            go.transform.SetPositionAndRotation(new Vector3(-3.6f + (i % 4) * 2.4f, .95f, i < 4 ? 1.2f : -1.6f), Quaternion.Euler(0, 180, 0));
            var f = go.AddComponent<Fighter>();
            f.Init(mm, i, i, Color.HSVToRGB(i / 8f, .75f, .95f), 100f);
            go.GetComponent<FighterVisual>().PoseNow();
        }
        foreach (var f in root.GetComponentsInChildren<Fighter>()) Object.DestroyImmediate(f);
        foreach (var v in root.GetComponentsInChildren<FighterVisual>()) Object.DestroyImmediate(v);
        foreach (var r in root.GetComponentsInChildren<FencePanel>()) Object.DestroyImmediate(r);
        foreach (var c in root.GetComponentsInChildren<Crowd>()) Object.DestroyImmediate(c);
        foreach (var b in root.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(b);
        MatchManager.Lights();
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.transform.SetParent(root);
        var cam = new GameObject("OnizlemeKamera").AddComponent<Camera>();
        cam.transform.SetParent(root);
        cam.transform.position = -GameCamera.View * 16f;
        cam.transform.rotation = Quaternion.LookRotation(GameCamera.View);
        cam.fieldOfView = 42f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.02f, .015f, .05f);
    }

    /// Projeyi açıp ring sahnesini yükler ve Game sekmesini öne alır.
    public static void OpenScene()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }

    [MenuItem("Boks Parti/Sahneyi Kur")]
    public static void CreateScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PlayerSettings.colorSpace = ColorSpace.Linear;
        var mm = new GameObject("Mac").AddComponent<MatchManager>();
        BuildPreview(mm);
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Dayak Festivali";
        AssetDatabase.SaveAssets();
        Debug.Log("[BOKS] Sahne hazır: " + ScenePath);
    }
}
