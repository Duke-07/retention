using System;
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

        [MenuItem("Jam Out/Build/Android Debug APK")]
        public static void BuildAndroidApk()
        {
            EnsureBuildsDirectory();
            EditorUserBuildSettings.buildAppBundle = false;
            Build("Builds/JamOut-debug.apk", BuildOptions.CompressWithLz4HC);
        }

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

            Build("Builds/JamOut-release.aab", BuildOptions.CompressWithLz4HC);
        }

        private static void EnsureBuildsDirectory()
        {
            if (!Directory.Exists("Builds"))
            {
                Directory.CreateDirectory("Builds");
            }
        }

        private static void Build(string path, BuildOptions options)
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
            }
            else
            {
                Debug.Log($"[BuildScript] Build succeeded: {path} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
            }
        }
    }
}
