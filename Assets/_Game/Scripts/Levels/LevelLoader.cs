using System;
using System.IO;
using UnityEngine;

namespace JamOut.Levels
{
    public static class LevelLoader
    {
        public static LevelData Load(int levelId)
        {
            int safeId = Mathf.Max(1, levelId);
            string resourcePath = $"Levels/level_{safeId:000}";
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    return LevelData.FromJson(asset.text);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LevelLoader] Failed to parse {resourcePath}, falling back to generator: {ex.Message}");
                }
            }

            return LevelGenerator.GenerateLevel(safeId);
        }

        public static string GetLevelFilePath(string resourcesLevelsFolder, int levelId)
        {
            return Path.Combine(resourcesLevelsFolder, $"level_{levelId:000}.json");
        }
    }
}
