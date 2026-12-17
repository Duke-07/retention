using System.IO;
using JamOut.Core;
using JamOut.Levels;
using UnityEditor;
using UnityEngine;

namespace JamOut.Editor
{
    public static class LevelGeneratorEditor
    {
        private const string LevelsFolder = "Assets/_Game/Resources/Levels";

        [MenuItem("Jam Out/Levels/Regenerate 50 Levels")]
        public static void Regenerate50Levels()
        {
            if (!Directory.Exists(LevelsFolder))
            {
                Directory.CreateDirectory(LevelsFolder);
            }

            for (int id = 1; id <= Constants.StarterLevelCount; id++)
            {
                LevelData level = LevelGenerator.GenerateLevel(id);
                LevelSolveResult solved = LevelSolver.Solve(level);
                if (!solved.IsSolvable)
                {
                    Debug.LogError($"[LevelGeneratorEditor] Level {id} failed verification!");
                    continue;
                }

                string path = LevelLoader.GetLevelFilePath(LevelsFolder, id);
                File.WriteAllText(path, level.ToJson(true) + "\n");
            }

            AssetDatabase.Refresh();
            Debug.Log($"[LevelGeneratorEditor] Regenerated and verified {Constants.StarterLevelCount} levels in {LevelsFolder}.");
        }

        [MenuItem("Jam Out/Levels/Verify All Levels")]
        public static void VerifyAllLevels()
        {
            if (!Directory.Exists(LevelsFolder))
            {
                Debug.LogWarning($"[LevelGeneratorEditor] Folder missing: {LevelsFolder}");
                return;
            }

            string[] files = Directory.GetFiles(LevelsFolder, "level_*.json");
            int passed = 0;
            foreach (string file in files)
            {
                LevelData data = LevelData.FromJson(File.ReadAllText(file));
                LevelSolveResult res = LevelSolver.Solve(data);
                if (!res.IsSolvable || res.InitialFreeMoves <= 0)
                {
                    Debug.LogError($"[LevelGeneratorEditor] UNSOLVABLE: {file}");
                }
                else
                {
                    passed++;
                }
            }
            Debug.Log($"[LevelGeneratorEditor] Verified {passed}/{files.Length} level JSON files solvable.");
        }
    }
}
