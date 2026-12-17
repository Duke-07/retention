using System;
using System.Collections.Generic;
using System.IO;
using JamOut.Core;
using UnityEngine;

namespace JamOut.Services
{
    [Serializable]
    public sealed class SaveData
    {
        public string playerName = Constants.DefaultPlayerName;
        public int currentLevel = 1;
        public int coins = 0;
        public bool soundEnabled = true;
        public bool hapticsEnabled = true;
        public bool adsRemoved = false;
        public bool useIndianTrafficSkin = false; // Skin B default, Skin A toggle for CPI testing
        public int activeSkinId = 0;
        public List<int> unlockedSkinIds = new List<int> { 0 };

        public int dailyStreak = 0;
        public string lastDailyClaimDate = "";

        // Mid-level save/restore (stored locally on user's phone only)
        public int inProgressLevelId = 0;
        public int inProgressLives = 3;
        public List<int> inProgressRemovedVehicleIds = new List<int>();
    }

    public sealed class SaveManager
    {
        private readonly string _savePath;
        public SaveData Data { get; private set; }

        public event Action<string> OnPlayerNameChanged;

        public SaveManager()
        {
            _savePath = Path.Combine(Application.persistentDataPath, "jamout_save.json");
            Load();
        }

        public string PlayerName => SanitizeName(Data.playerName);

        public void SetPlayerName(string rawName)
        {
            string clean = SanitizeName(rawName);
            if (string.Equals(Data.playerName, clean, StringComparison.Ordinal))
            {
                return;
            }
            Data.playerName = clean;
            Save();
            OnPlayerNameChanged?.Invoke(clean);
        }

        public static string SanitizeName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return Constants.DefaultPlayerName;
            }
            string trimmed = rawName.Trim();
            if (trimmed.Length > Constants.MaxPlayerNameLength)
            {
                trimmed = trimmed.Substring(0, Constants.MaxPlayerNameLength);
            }
            return trimmed;
        }

        public void Load()
        {
            try
            {
                if (File.Exists(_savePath))
                {
                    string json = File.ReadAllText(_savePath);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                        if (loaded != null)
                        {
                            Data = loaded;
                            Data.playerName = SanitizeName(Data.playerName);
                            if (Data.unlockedSkinIds == null)
                            {
                                Data.unlockedSkinIds = new List<int> { 0 };
                            }
                            if (!Data.unlockedSkinIds.Contains(0))
                            {
                                Data.unlockedSkinIds.Add(0);
                            }
                            if (Data.inProgressRemovedVehicleIds == null)
                            {
                                Data.inProgressRemovedVehicleIds = new List<int>();
                            }
                            if (Data.currentLevel < 1)
                            {
                                Data.currentLevel = 1;
                            }
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to load save, resetting to defaults: {ex.Message}");
            }

            Data = new SaveData();
            Save();
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(_savePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(_savePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Save failed: {ex.Message}");
            }
        }

        public void SaveMidLevelProgress(int levelId, int livesRemaining, IEnumerable<int> removedVehicleIds)
        {
            Data.inProgressLevelId = levelId;
            Data.inProgressLives = livesRemaining;
            Data.inProgressRemovedVehicleIds.Clear();
            if (removedVehicleIds != null)
            {
                Data.inProgressRemovedVehicleIds.AddRange(removedVehicleIds);
            }
            Save();
        }

        public void ClearMidLevelProgress()
        {
            Data.inProgressLevelId = 0;
            Data.inProgressLives = 0;
            Data.inProgressRemovedVehicleIds.Clear();
            Save();
        }
    }
}
