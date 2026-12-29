using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace OMX.EditorTools
{
    /// <summary>One-click configuration and builds. Safe to run repeatedly.</summary>
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string UiDir = "Assets/Omnivex/Resources/UI";

        [MenuItem("Omnivex/Setup Project")]
        public static void Run()
        {
            Directory.CreateDirectory(UiDir);
            string tss = UiDir + "/OMX_Theme.tss";
            if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss);
            string psPath = UiDir + "/OMX_PanelSettings.asset";
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(psPath);
            if (ps == null) { ps = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(ps, psPath); }
            ps.themeStyleSheet = theme;
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(720, 720);
            ps.match = 1;
            EditorUtility.SetDirty(ps);

            // Forward rendering; drop SSAO (its resources go missing in player builds and our look doesn't use it).
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null) continue;
                data.renderingMode = RenderingMode.Forward;
                var mapField = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var map = mapField?.GetValue(data) as System.Collections.Generic.List<long>;
                for (int i = data.rendererFeatures.Count - 1; i >= 0; i--)
                {
                    var f = data.rendererFeatures[i];
                    if (f != null && f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                    data.rendererFeatures.RemoveAt(i);
                    if (map != null && i < map.Count) map.RemoveAt(i);
                    if (f != null) { AssetDatabase.RemoveObjectFromAsset(f); Object.DestroyImmediate(f, true); }
                }
                data.SetDirty();
                EditorUtility.SetDirty(data);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (a == null) continue;
                a.supportsHDR = true;                 // bloom thresholds above 1 need HDR
                a.shadowDistance = 60;
                a.renderScale = 1;                    // SmoothFrames lowers it on devices that need it
                a.supportsCameraDepthTexture = false; a.supportsCameraOpaqueTexture = false;   // nothing reads them
                using (var so = new SerializedObject(a))
                {
                    // the game lights itself (Look): no per-object lights, no shadows from them
                    var mode = so.FindProperty("m_AdditionalLightsRenderingMode"); if (mode != null) mode.intValue = 0;
                    var sh = so.FindProperty("m_AdditionalLightShadowsSupported"); if (sh != null) sh.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(a);
            }

            PlayerSettings.companyName = "Brink Software Solutions";
            PlayerSettings.productName = "Omnivex";
            PlayerSettings.bundleVersion = AppVersion;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AndroidPackage);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, AndroidPackage);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.runInBackground = false;
            // straight into the game: no engine logo; a phone shows our own picture until the first frame is ready
            PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = new Color32(0x43, 0x22, 0xB8, 0xFF);
            StartupPicture("Assets/Omnivex/Branding/splash.png");

            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Omnivex").AddComponent<OMX.Game.Bootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[OMX] Project setup complete.");
        }

        /// <summary>What Android shows while the game loads (made by tools/art/storeart.py; every screen cuts off a different edge of it).</summary>
        static void StartupPicture(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) { Debug.LogWarning("[OMX] No start-up picture at " + path); return; }
            if (imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.npotScale != TextureImporterNPOTScale.None)
            { imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.npotScale = TextureImporterNPOTScale.None; imp.SaveAndReimport(); }
            using (var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]))
            {
                var p = so.FindProperty("androidSplashScreen"); if (p != null) { p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(path); so.ApplyModifiedPropertiesWithoutUndo(); }
            }
            PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFill;
        }

        [MenuItem("Omnivex/Build Web")]
        public static void BuildWeb()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            Run();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:Omnivex";
            // content-hashed file names: a new deploy can never be mixed with a visitor's cached data from an older build
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            SetWebGLProp("initialMemorySize", 256);
            SetWebGLProp("maximumMemorySize", 2048);
            SetWebGLProp("memoryGrowthMode", "Geometric");
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            var ubs = System.Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            var prop = ubs?.GetProperty("codeOptimization", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (prop != null) prop.SetValue(null, System.Enum.Parse(prop.PropertyType, "BuildTimes"));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Builds/Web", target = BuildTarget.WebGL });
            Debug.Log("[OMX] Web build: " + report.summary.result + " " + report.summary.totalSize / (1024 * 1024) + " MB");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        // ------------------------------------------------------------------ Android / Google Play

        /// <summary>Permanent once the first build is uploaded to Google Play.</summary>
        public const string AndroidPackage = "com.brinksoftware.omnivex";
        /// <summary>The upload key lives OUTSIDE the repo (never commit it). See that folder's README.txt.</summary>
        const string SigningDir = "../omnivex-signing";
        const string JdkPath = @"C:\Users\brink\Tools\jdk-17.0.21.1+2";

        /// <summary>Sideload/test build: a release-signed APK for the phone (adb install).</summary>
        [MenuItem("Omnivex/Build Android (APK, test)")]
        public static void BuildAndroid() => BuildAndroidPlayer(false);

        /// <summary>Google Play upload: a signed Android App Bundle with a fresh version code.</summary>
        [MenuItem("Omnivex/Build Android (AAB, Play)")]
        public static void BuildAndroidBundle() => BuildAndroidPlayer(true);

        static void BuildAndroidPlayer(bool bundle)
        {
            if (Directory.Exists(JdkPath)) UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = JdkPath;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Run();
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AndroidPackage);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;   // Android 8.0+: ~97% of active Play devices
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;               // Google Play's current target-API requirement
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            // the store version also runs on old 32-bit phones; the one to try out is for today's phones only, which halves the time and the memory it takes to build
            PlayerSettings.Android.targetArchitectures = bundle ? AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7 : AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(android, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;   // the UI handles the safe area itself
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.Android.forceInternetPermission = true;   // ads and purchases
            PlayerSettings.bundleVersion = AppVersion;
            // the version code only goes up: Play rejects an upload that doesn't beat the last one
            int code = System.Math.Max(PlayerSettings.Android.bundleVersionCode, VersionCodeFloor);
            if (bundle) code++;
            PlayerSettings.Android.bundleVersionCode = code;

            IconMaker.Generate();
            ApplySigning();
            if (bundle)
            {
                var mon = File.Exists("Assets/Omnivex/Resources/OmnivexMonetization.json") ? File.ReadAllText("Assets/Omnivex/Resources/OmnivexMonetization.json") : "";
                if (!System.Text.RegularExpressions.Regex.IsMatch(mon, "\"realBillingOnAndroid\"\\s*:\\s*true"))
                    Debug.LogWarning("[OMX] WARNING: realBillingOnAndroid is false. This bundle uses the TEST store (free purchases). Fine for internal testing, NEVER for production.");
                if (!System.Text.RegularExpressions.Regex.IsMatch(mon, "\"levelPlayAppKeyAndroid\"\\s*:\\s*\"[^\"]+\""))
                    Debug.LogWarning("[OMX] WARNING: no LevelPlay app key. This bundle shows SIMULATED test ads (rewards for free, no revenue). Add the key before production.");
            }
            EditorUserBuildSettings.buildAppBundle = bundle;
            EditorUserBuildSettings.androidCreateSymbols = bundle ? AndroidCreateSymbols.Public : AndroidCreateSymbols.Disabled;   // Play crash reports
            Directory.CreateDirectory("Builds/Android");
            string path = bundle ? $"Builds/Android/Omnivex-{AppVersion}-{code}.aab" : "Builds/Android/Omnivex.apk";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = BuildTarget.Android });
            bool signed = PlayerSettings.Android.useCustomKeystore;
            ClearSigning();   // keep the local keystore path out of ProjectSettings (and the public repo); ApplySigning sets it again next build
            AssetDatabase.SaveAssets();
            Debug.Log($"[OMX] Android build: {report.summary.result} {(System.IO.File.Exists(path) ? new System.IO.FileInfo(path).Length / (1024 * 1024) : 0)} MB  {path}  versionCode {code}  signed={signed}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        public const string AppVersion = "1.0.0";
        const int VersionCodeFloor = 1;

        /// <summary>Reads ../omnivex-signing/signing.properties (keystore, alias, password). Without it the build is debug-signed.</summary>
        static void ApplySigning()
        {
            string props = Path.Combine(SigningDir, "signing.properties");
            if (!File.Exists(props)) { PlayerSettings.Android.useCustomKeystore = false; Debug.LogWarning("[OMX] No signing.properties: debug-signed build (not uploadable to Play)."); return; }
            var kv = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(props)) { int i = line.IndexOf('='); if (i > 0) kv[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim(); }
            PlayerSettings.Android.useCustomKeystore = true;
            string ks = kv["keystore"];
            if (System.Text.RegularExpressions.Regex.IsMatch(ks, "^/[a-zA-Z]/")) ks = ks[1] + ":" + ks.Substring(2);   // Git-Bash style /c/... path
            if (!Path.IsPathRooted(ks)) ks = Path.GetFullPath(Path.Combine(SigningDir, ks));
            if (!File.Exists(ks)) throw new FileNotFoundException("[OMX] Upload keystore not found: " + ks);
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = kv["password"];
            PlayerSettings.Android.keyaliasName = kv["alias"];
            PlayerSettings.Android.keyaliasPass = kv["password"];
        }

        static void ClearSigning()
        {
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keystorePass = ""; PlayerSettings.Android.keyaliasPass = "";
        }

        [MenuItem("Omnivex/Build Windows")]
        public static void BuildWindows()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Run();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Builds/Windows/Omnivex.exe", target = BuildTarget.StandaloneWindows64 });
            Debug.Log("[OMX] Windows build: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        static void SetWebGLProp(string name, object value)
        {
            var p = typeof(PlayerSettings.WebGL).GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (p == null) { Debug.LogWarning("[OMX] PlayerSettings.WebGL." + name + " not found"); return; }
            var v = p.PropertyType.IsEnum ? System.Enum.Parse(p.PropertyType, value.ToString()) : System.Convert.ChangeType(value, p.PropertyType);
            p.SetValue(null, v);
        }
    }
}
