using UnityEditor;
using UnityEngine;

public static class BoksBuild
{
    /// Sahnede kayıtlı eski ayarları koddaki varsayılanlarla değiştirir.
    [MenuItem("Boks Parti/Ayarları Koddan Yenile")]
    public static void RefreshTuning()
    {
        var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        foreach (var sc in EditorBuildSettings.scenes)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(sc.path);
            foreach (var go in scene.GetRootGameObjects())
            {
                var m = go.GetComponent<MatchManager>();
                if (m == null) continue;
                m.tuning = new Tuning();
                EditorUtility.SetDirty(m);
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }
        if (!string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active);
        Debug.Log("[BOKS] Ayarlar yenilendi");
    }

    /// Kurulabilir sürüm (geliştirme yazısı yok).
    [MenuItem("Boks Parti/Mac Sürümü Derle")]
    public static void MacRelease()
    {
        MobileBuild.SharpenCage();
        PlayerSettings.productName = "Dayak Festivali";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.boksparti.oyun");
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ikon/ikon.png");
        if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        var r = BuildPipeline.BuildPlayer(System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path), "Build/Mac-1.0/Boks Parti.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        Debug.Log("[BOKS] Mac sürümü: " + r.summary.result + " hata=" + r.summary.totalErrors);
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 2);
    }

    [MenuItem("Boks Parti/Mac Test Sürümü Derle")]
    public static void MacTest()
    {
        var r = BuildPipeline.BuildPlayer(System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path), "Build/Yeni/BoksParti.app", BuildTarget.StandaloneOSX, BuildOptions.Development);
        Debug.Log("[BOKS] Derleme: " + r.summary.result + " hata=" + r.summary.totalErrors);
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.totalErrors == 0 && r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 2);
    }
}
