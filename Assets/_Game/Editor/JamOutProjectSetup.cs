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
            OptimizeArtImports();
            ApplyAppIcons();
            OptimizeAudioImports();
            EnsureSharedMaterials();
            AdConfig adConfig = EnsureExampleAdConfig();
            CreateBootScene(adConfig);
            CreateGameScene();
            AssignBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[JamOutProjectSetup] Applied G4 settings, icons/art, audio imports, and generated Boot & Game scenes.");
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
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.09f, 0.08f, 0.27f, 1f);

            // G4: Portrait only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // G4 & Optimal APK Size: Android IL2CPP, ARM64, High Stripping
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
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

        private static void OptimizeArtImports()
        {
            ConfigureTexture("Assets/_Game/Art/JamOut_Icon.png", TextureImporterType.Default, 512, 75, false);
            ConfigureTexture("Assets/_Game/Resources/Art/ZoomifyStudios_Logo.png", TextureImporterType.Sprite, 512, 75, true);
            ConfigureTexture("Assets/_Game/Resources/Art/JamOut_Logo.png", TextureImporterType.Sprite, 512, 75, true);
            AssetDatabase.ImportAsset("Assets/_Game/Art/JamOut_Icon.png", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/_Game/Resources/Art/ZoomifyStudios_Logo.png", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/_Game/Resources/Art/JamOut_Logo.png", ImportAssetOptions.ForceUpdate);
        }

        private static void ConfigureTexture(string assetPath, TextureImporterType type, int maxSize, int crunchQuality, bool isSprite)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = type;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = maxSize;
            importer.crunchedCompression = true;
            importer.compressionQuality = crunchQuality;
            importer.textureCompression = TextureImporterCompression.Compressed;
            if (isSprite)
            {
                importer.spritePixelsPerUnit = 100f;
            }
            importer.SaveAndReimport();
        }

        private static void ApplyAppIcons()
        {
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/JamOut_Icon.png");
            if (iconTex == null) return;

            SetIconsForTarget(NamedBuildTarget.Unknown, IconKind.Application, iconTex);
            SetIconsForTarget(NamedBuildTarget.Android, IconKind.Any, iconTex);
        }

        private static void SetIconsForTarget(NamedBuildTarget target, IconKind kind, Texture2D iconTex)
        {
            int[] sizes = PlayerSettings.GetIconSizes(target, kind);
            if (sizes == null || sizes.Length == 0) return;
            Texture2D[] icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i] = iconTex;
            }
            PlayerSettings.SetIcons(target, icons, kind);
        }

        private static void OptimizeAudioImports()
        {
            string[] sfxFiles =
            {
                "Assets/_Game/Audio/tap.wav",
                "Assets/_Game/Audio/exit.wav",
                "Assets/_Game/Audio/bump.wav",
                "Assets/_Game/Audio/win.wav",
                "Assets/_Game/Audio/lose.wav",
                "Assets/_Game/Audio/button.wav",
                "Assets/_Game/Audio/startup.wav",
                "Assets/_Game/Audio/combo.wav",
                "Assets/_Game/Audio/coin.wav",
                "Assets/_Game/Audio/undo.wav",
            };
            foreach (string path in sfxFiles)
            {
                ConfigureAudioClip(path, AudioClipLoadType.DecompressOnLoad, 0.58f);
            }
            ConfigureAudioClip("Assets/_Game/Audio/bgm.wav", AudioClipLoadType.CompressedInMemory, 0.45f);
        }

        private static void ConfigureAudioClip(string path, AudioClipLoadType loadType, float quality)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = loadType;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = quality;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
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

            var camGo = new GameObject("BootCamera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.08f, 0.27f, 1f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            var bootGo = new GameObject("BootController");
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
            SetClip(so, "startupClip", "Assets/_Game/Audio/startup.wav");
            SetClip(so, "comboClip", "Assets/_Game/Audio/combo.wav");
            SetClip(so, "coinClip", "Assets/_Game/Audio/coin.wav");
            SetClip(so, "undoClip", "Assets/_Game/Audio/undo.wav");
            SetClip(so, "bgmClip", "Assets/_Game/Audio/bgm.wav");
        }

        private static void SetClip(SerializedObject so, string propName, string assetPath)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) return;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip != null)
            {
                prop.objectReferenceValue = clip;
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
