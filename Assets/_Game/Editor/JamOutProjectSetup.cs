using System.IO;
using JamOut.Core;
using JamOut.Input;
using JamOut.Services;
using JamOut.Vehicles;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JamOut.Editor
{
    public static class JamOutProjectSetup
    {
        [MenuItem("Jam Out/Setup/Apply G4 Settings & Build Scenes")]
        public static void ApplyAll()
        {
            ApplyProjectSettings();
            OptimizeAudioImports();
            EnsureSharedMaterials();
            AdConfig adConfig = EnsureExampleAdConfig();
            CreateBootScene(adConfig);
            CreateGameScene();
            AssignBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[JamOutProjectSetup] Applied G4 settings and generated Boot & Game scenes.");
        }

        private static void ApplyProjectSettings()
        {
            // G4: Force Text & Visible Meta Files
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";

            // G4: Company, Product, Package
            PlayerSettings.companyName = Constants.CompanyName;
            PlayerSettings.productName = Constants.GameTitle;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Constants.PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Constants.PackageName);

            // G4: Portrait only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // G4 & Optimal APK Size: Android IL2CPP, ARM64, Min API 24, Target API 35, High Stripping
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.Android.minifyRelease = true;

            // G4: Disable realtime shadows for mobile hyper-casual performance
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.vSyncCount = 0;
            }
        }

        private static void OptimizeAudioImports()
        {
            string[] audioFiles =
            {
                "Assets/_Game/Audio/tap.wav",
                "Assets/_Game/Audio/exit.wav",
                "Assets/_Game/Audio/bump.wav",
                "Assets/_Game/Audio/win.wav",
                "Assets/_Game/Audio/lose.wav",
                "Assets/_Game/Audio/button.wav"
            };
            foreach (string path in audioFiles)
            {
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureSharedMaterials()
        {
            const string matDir = "Assets/_Game/Resources/Materials";
            EnsureDir(matDir);

            CreateOrUpdateMaterial(
                matDir + "/JamOut_BodyMat.mat",
                Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"),
                mat =>
                {
                    mat.enableInstancing = true;
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.58f);
                });

            CreateOrUpdateMaterial(
                matDir + "/JamOut_ShadowMat.mat",
                Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"),
                mat =>
                {
                    mat.enableInstancing = true;
                    Color shadowCol = new Color(0.08f, 0.10f, 0.14f, 0.28f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", shadowCol);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", shadowCol);
                });

            CreateOrUpdateMaterial(
                matDir + "/JamOut_ParticleMat.mat",
                Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit"),
                mat => { });
        }

        private static void CreateOrUpdateMaterial(string path, Shader shader, System.Action<Material> configure)
        {
            if (shader == null) return;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                configure?.Invoke(mat);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                configure?.Invoke(mat);
                EditorUtility.SetDirty(mat);
            }
        }

        private static AdConfig EnsureExampleAdConfig()
        {
            const string dir = "Assets/_Game/Resources";
            const string path = dir + "/AdConfig.example.asset";
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            AdConfig cfg = AssetDatabase.LoadAssetAtPath<AdConfig>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<AdConfig>();
                cfg.testMode = true;
                AssetDatabase.CreateAsset(cfg, path);
            }
            return cfg;
        }

        private static void CreateBootScene(AdConfig adConfig)
        {
            EnsureDir("Assets/_Game/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bootGo = new GameObject("BootController");
            bootGo.AddComponent<AudioListener>();
            BootController controller = bootGo.AddComponent<BootController>();
            AssignBootReferences(controller, adConfig);

            EditorSceneManager.SaveScene(scene, "Assets/_Game/Scenes/Boot.unity");
        }

        private static void CreateGameScene()
        {
            EnsureDir("Assets/_Game/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Constants.SkyBackdropColor;
            camGo.AddComponent<AudioListener>();

            var lightGo = new GameObject("Directional Light");
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1.00f, 0.97f, 0.90f, 1f);
            l.intensity = 1.25f;
            l.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var spawnerGo = new GameObject("VehicleSpawner");
            VehicleSpawner spawner = spawnerGo.AddComponent<VehicleSpawner>();

            var inputGo = new GameObject("TapInput");
            TapInput input = inputGo.AddComponent<TapInput>();

            var gmGo = new GameObject("GameManager");
            GameManager gm = gmGo.AddComponent<GameManager>();
            AssignGameManagerReferences(gm, cam, spawner, input);

            EditorSceneManager.SaveScene(scene, "Assets/_Game/Scenes/Game.unity");
        }

        private static void AssignBootReferences(BootController controller, AdConfig adConfig)
        {
            var so = new SerializedObject(controller);
            so.FindProperty("adConfig").objectReferenceValue = adConfig;
            AssignAudioClips(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignGameManagerReferences(GameManager gm, Camera cam, VehicleSpawner spawner, TapInput input)
        {
            var so = new SerializedObject(gm);
            so.FindProperty("mainCamera").objectReferenceValue = cam;
            so.FindProperty("spawner").objectReferenceValue = spawner;
            so.FindProperty("tapInput").objectReferenceValue = input;
            AssignAudioClips(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignAudioClips(SerializedObject so)
        {
            SetClip(so, "tapClip", "Assets/_Game/Audio/tap.wav");
            SetClip(so, "exitClip", "Assets/_Game/Audio/exit.wav");
            SetClip(so, "bumpClip", "Assets/_Game/Audio/bump.wav");
            SetClip(so, "winClip", "Assets/_Game/Audio/win.wav");
            SetClip(so, "loseClip", "Assets/_Game/Audio/lose.wav");
            SetClip(so, "buttonClip", "Assets/_Game/Audio/button.wav");
        }

        private static void SetClip(SerializedObject so, string propName, string assetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip != null)
            {
                so.FindProperty(propName).objectReferenceValue = clip;
            }
        }

        private static void AssignBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Game/Scenes/Boot.unity", true),
                new EditorBuildSettingsScene("Assets/_Game/Scenes/Game.unity", true)
            };
        }

        private static void EnsureDir(string dir)
        {
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }
}
