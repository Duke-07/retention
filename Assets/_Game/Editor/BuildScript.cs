using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JamOut.Editor
{
    public static class BuildScript
    {
        private static readonly string[] ScenePaths =
        {
            "Assets/_Game/Scenes/Boot.unity",
            "Assets/_Game/Scenes/Game.unity"
        };

        private const string BuildApkPath = "Builds/JamOut-debug.apk";
        private const string DesktopApkFileName = "TurboJam.apk";

        [MenuItem("Turbo Jam/Build/Android APK (Auto-Save to Desktop)")]
        [MenuItem("Jam Out/Build/Android Debug APK")]
        public static void BuildAndroidApk()
        {
            EnsureBuildsDirectory();
            EditorUserBuildSettings.buildAppBundle = false;
            if (Build(BuildApkPath, BuildOptions.CompressWithLz4HC))
            {
                CopyApkToDesktopLocations(BuildApkPath);
            }
        }

        [MenuItem("Turbo Jam/Build/Android Release AAB")]
        [MenuItem("Jam Out/Build/Android Release AAB")]
        public static void BuildAndroidAab()
        {
            EnsureBuildsDirectory();
            string keystorePath = Environment.GetEnvironmentVariable("KEYSTORE_PATH");
            string keystorePass = Environment.GetEnvironmentVariable("KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("KEY_PASS");

            if (string.IsNullOrEmpty(keystorePath) ||
                string.IsNullOrEmpty(keystorePass) ||
                string.IsNullOrEmpty(keyAlias) ||
                string.IsNullOrEmpty(keyPass))
            {
                Debug.LogError("[BuildScript] Missing keystore env vars (KEYSTORE_PATH, KEYSTORE_PASS, KEY_ALIAS, KEY_PASS).");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyAlias;
            PlayerSettings.Android.keyaliasPass = keyPass;

            Build("Builds/TurboJam-release.aab", BuildOptions.CompressWithLz4HC);
        }

        private static void CopyApkToDesktopLocations(string sourceApkPath)
        {
            if (!File.Exists(sourceApkPath)) return;

            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string specialDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!string.IsNullOrEmpty(specialDesktop) && Directory.Exists(specialDesktop))
            {
                targets.Add(specialDesktop);
            }

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                string localDesktop = Path.Combine(userProfile, "Desktop");
                if (Directory.Exists(localDesktop)) targets.Add(localDesktop);

                string oneDriveDesktop = Path.Combine(userProfile, "OneDrive", "Desktop");
                if (Directory.Exists(oneDriveDesktop)) targets.Add(oneDriveDesktop);
            }

            foreach (string desktopDir in targets)
            {
                try
                {
                    string destPath = Path.Combine(desktopDir, DesktopApkFileName);
                    File.Copy(sourceApkPath, destPath, true);
                    Debug.Log($"[BuildScript] Copied APK to Desktop: {destPath}");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BuildScript] Could not copy APK to {desktopDir}: {ex.Message}");
                }
            }
        }

        private static void EnsureBuildsDirectory()
        {
            if (!Directory.Exists("Builds"))
            {
                Directory.CreateDirectory("Builds");
            }
        }

        private static bool Build(string path, BuildOptions options)
        {
            var opts = new BuildPlayerOptions
            {
                scenes = ScenePaths,
                locationPathName = path,
                target = BuildTarget.Android,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BuildScript] Build failed: {report.summary.result}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                return false;
            }

            Debug.Log($"[BuildScript] Build succeeded: {path} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
            return true;
        }
    }
}
