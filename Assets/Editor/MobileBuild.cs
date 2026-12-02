using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEngine;

/// iOS ve Android derlemeleri. Modüller Unity Hub'dan kurulu olmalı.
public static class MobileBuild
{
    static readonly string[] Scenes = { "Assets/Scenes/MmaArena.unity" };

    static void Common()
    {
        PlayerSettings.stripEngineCode = false; // SphereCollider gibi kodla eklenen parçalar kalsın
        SharpenCage();
        PlayerSettings.productName = "Dayak Festivali";
        PlayerSettings.companyName = "Dayak Festivali";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.statusBarHidden = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.boksparti.oyun");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.boksparti.oyun");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.requiresFullScreen = true;
        PlayerSettings.iOS.buildNumber = "12"; // TestFlight: her yüklemede artır
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly; // iPad'de iPhone uygulaması olarak çalışır
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ikon/ikon.png");
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
    }

    /// Kafes teli küçük çözünürlükte noktalara dönmesin.
    [MenuItem("Boks Parti/Kafes Telini Keskinleştir")]
    public static void SharpenCage()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Stil" }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m.mainTexture == null || m.GetFloat("_Cutoff") <= 0f) continue;
            if (!(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m.mainTexture)) is TextureImporter t)) continue;
            t.maxTextureSize = 2048;
            t.mipMapsPreserveCoverage = true;
            t.alphaTestReferenceValue = m.GetFloat("_Cutoff");
            t.SaveAndReimport();
            Debug.Log("[MOBIL] keskin: " + m.name);
        }
    }

    static void Run(string path, BuildTarget t, BuildOptions o)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(t), t)) { Debug.LogError("[MOBIL] " + t + " modülü kurulu değil"); if (Application.isBatchMode) EditorApplication.Exit(4); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var r = BuildPipeline.BuildPlayer(Scenes, path, t, o);
        Debug.Log("[MOBIL] " + t + " " + r.summary.result + " hata=" + r.summary.totalErrors + " boyut=" + (r.summary.totalSize / 1000000) + "MB");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 2);
    }

    [PostProcessBuild]
    static void Plist(BuildTarget t, string path)
    {
        if (t != BuildTarget.iOS) return;
        string f = Path.Combine(path, "Info.plist");
        if (!File.Exists(f)) return;
        string s = File.ReadAllText(f);
        if (s.Contains("NSLocalNetworkUsageDescription")) return;
        int i = s.LastIndexOf("</dict>");
        File.WriteAllText(f, s.Insert(i, "<key>NSLocalNetworkUsageDescription</key><string>Aynı Wi-Fi'deki arkadaşlarınla oynamak için.</string><key>ITSAppUsesNonExemptEncryption</key><false/>"));
    }

    /// Altın paketleri için StoreKit'i bağla.
    [PostProcessBuild(10)]
    static void StoreKit(BuildTarget t, string path)
    {
#if UNITY_IOS
        if (t != BuildTarget.iOS) return;
        string pp = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
        var p = new UnityEditor.iOS.Xcode.PBXProject();
        p.ReadFromFile(pp);
        p.AddFrameworkToProject(p.GetUnityFrameworkTargetGuid(), "StoreKit.framework", false);
        p.AddFrameworkToProject(p.GetUnityFrameworkTargetGuid(), "GameKit.framework", false);
        p.WriteToFile(pp);
        // Game Center izni (liderlik tablosu)
        var cap = new UnityEditor.iOS.Xcode.ProjectCapabilityManager(pp, "Unity-iPhone/boks.entitlements", null, p.GetUnityMainTargetGuid());
        cap.AddGameCenter();
        cap.WriteToFile();
        // Ana ekrandaki ad: Türkçe telefonda Dayak Festivali, diğerlerinde Brawl Fest
        p.ReadFromFile(pp);
        foreach (var (lang, name) in new[] { ("tr", "Dayak Festivali"), ("en", "Brawl Fest"), ("zh-Hans", "Brawl Fest"), ("ja", "Brawl Fest"), ("de", "Brawl Fest"), ("es", "Brawl Fest"), ("pt", "Brawl Fest"), ("ru", "Brawl Fest"), ("fr", "Brawl Fest"), ("it", "Brawl Fest") })
        {
            string dir = Path.Combine(path, lang + ".lproj");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "InfoPlist.strings"), "\"CFBundleDisplayName\" = \"" + name + "\";\n\"CFBundleName\" = \"" + name + "\";\n");
            string g = p.AddFolderReference(lang + ".lproj", lang + ".lproj");
            p.AddFileToBuild(p.GetUnityMainTargetGuid(), g);
        }
        p.WriteToFile(pp);
#endif
    }

    [MenuItem("Boks Parti/Mobil/iOS Simülatör Projesi")]
    public static void IosSimulator()
    {
        Common();
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
        PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
        // BOKS_TEMIZ=1: mağaza görüntüleri için geliştirme yazısı olmayan simülatör sürümü
        Run("Build/iOS-Sim", BuildTarget.iOS, System.Environment.GetEnvironmentVariable("BOKS_TEMIZ") == "1" ? BuildOptions.None : BuildOptions.Development);
    }

    [MenuItem("Boks Parti/Mobil/iOS Cihaz Projesi (Xcode)")]
    public static void IosDevice()
    {
        Common();
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        // BOKS_SAHIP=1: sadece sahibin telefonuna doğrudan kurulan sürümde her şey açık gelir (TestFlight'ta yok)
        bool owner = System.Environment.GetEnvironmentVariable("BOKS_SAHIP") == "1";
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.iOS, owner ? "BOKS_SAHIP" : "");
        Run("Build/iOS", BuildTarget.iOS, BuildOptions.None);
    }

    [MenuItem("Boks Parti/Mobil/Android APK")]
    public static void AndroidApk()
    {
        Common();
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        EditorUserBuildSettings.buildAppBundle = false;
        Run("Build/Android/BoksParti.apk", BuildTarget.Android, BuildOptions.None);
    }
}
