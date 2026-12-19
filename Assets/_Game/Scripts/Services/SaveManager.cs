using System;
using System.Collections.Generic;
using System.IO;
using JamOut.Core;
using UnityEngine;

namespace JamOut.Services
{
    [Serializable]
    public sealed class LevelStarRecord
    {
        public int levelId;
        public int stars;
        public float bestTimeSec;
    }

    [Serializable]
    public sealed class SaveData
    {
        public string playerName = Constants.DefaultPlayerName;
        public bool hasCompletedOnboarding = false;
        public int driverAvatarId = 0;

        public int currentLevel = 1;
        public int unlockedLevel = 1;
        public int coins = 0;

        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public bool hapticsEnabled = true;
        public int graphicsQuality = 2; // 0=Low, 1=Medium, 2=High
        public bool adsRemoved = false;

        public bool useIndianTrafficSkin = false;
        public int activeSkinId = 0;
        public int preferredCarCategory = -1; // -1 = varied traffic showcase, 0..9 = highlight category
        public List<int> unlockedSkinIds = new List<int> { 0 };
        public List<LevelStarRecord> levelStars = new List<LevelStarRecord>();

        public int dailyStreak = 0;
        public string lastDailyClaimDate = "";

        // Mid-level save/restore (stored locally on user's phone only)
        public int inProgressLevelId = 0;
        public int inProgressLives = 3;
        public int inProgressMovesLeft = -1;
        public float inProgressTimeLeft = -1f;
        public List<int> inProgressRemovedVehicleIds = new List<int>();
    }

    public sealed class SaveManager
    {
        private readonly string _savePath;
        public SaveData Data { get; private set; }

        public event Action<string> OnPlayerNameChanged;
        public event Action OnProfileUpdated;
        public event Action OnProgressReset;

        private static readonly string[] DriverRankTitles =
        {
            "Rookie Driver",
            "City Cruiser",
            "Turbo Scout",
            "Speed Star",
            "Street Ace",
            "Drift Hero",
            "Master Driver",
            "Turbo Champion",
            "Grand Legend"
        };

        public SaveManager()
        {
            _savePath = Path.Combine(Application.persistentDataPath, "turbojam_save.json");
            Load();
        }

        public string PlayerName => SanitizeName(Data.playerName);

        public void SetPlayerName(string rawName)
        {
            string clean = SanitizeName(rawName);
            Data.playerName = clean;
            Save();
            OnPlayerNameChanged?.Invoke(clean);
            OnProfileUpdated?.Invoke();
        }

        public void CompleteOnboarding(string rawName, int avatarId)
        {
            Data.hasCompletedOnboarding = true;
            Data.driverAvatarId = Mathf.Clamp(avatarId, 0, 5);
            Data.playerName = SanitizeName(rawName);
            Save();
            OnPlayerNameChanged?.Invoke(Data.playerName);
            OnProfileUpdated?.Invoke();
        }

        public void SetDriverAvatar(int avatarId)
        {
            Data.driverAvatarId = Mathf.Clamp(avatarId, 0, 5);
            Save();
            OnProfileUpdated?.Invoke();
        }

        public int GetStarsForLevel(int levelId)
        {
            if (Data.levelStars == null) return 0;
            for (int i = 0; i < Data.levelStars.Count; i++)
            {
                if (Data.levelStars[i].levelId == levelId)
                {
                    return Mathf.Clamp(Data.levelStars[i].stars, 0, 3);
                }
            }
            return 0;
        }

        public bool RecordLevelCompletion(int levelId, int stars, float completionTimeSec)
        {
            int clampedStars = Mathf.Clamp(stars, 1, 3);
            if (Data.levelStars == null)
            {
                Data.levelStars = new List<LevelStarRecord>();
            }

            LevelStarRecord existing = null;
            for (int i = 0; i < Data.levelStars.Count; i++)
            {
                if (Data.levelStars[i].levelId == levelId)
                {
                    existing = Data.levelStars[i];
                    break;
                }
            }

            if (existing == null)
            {
                Data.levelStars.Add(new LevelStarRecord
                {
                    levelId = levelId,
                    stars = clampedStars,
                    bestTimeSec = completionTimeSec
                });
            }
            else
            {
                if (clampedStars > existing.stars) existing.stars = clampedStars;
                if (existing.bestTimeSec <= 0f || completionTimeSec < existing.bestTimeSec)
                {
                    existing.bestTimeSec = completionTimeSec;
                }
            }

            bool unlockedNewLevel = false;
            int nextLevel = Mathf.Min(Constants.StarterLevelCount, levelId + 1);
            if (nextLevel > Data.unlockedLevel)
            {
                Data.unlockedLevel = nextLevel;
                unlockedNewLevel = true;
            }
            Data.currentLevel = Mathf.Clamp(levelId + 1, 1, Constants.StarterLevelCount);
            Save();
            OnProfileUpdated?.Invoke();
            return unlockedNewLevel;
        }

        public int GetTotalStars()
        {
            if (Data.levelStars == null) return 0;
            int total = 0;
            for (int i = 0; i < Data.levelStars.Count; i++)
            {
                total += Mathf.Clamp(Data.levelStars[i].stars, 0, 3);
            }
            return total;
        }

        public int GetCompletedLevelCount()
        {
            return Data.levelStars == null ? 0 : Data.levelStars.Count;
        }

        public int GetDriverLevel()
        {
            return 1 + (GetTotalStars() / 6);
        }

        public float GetDriverLevelProgress01()
        {
            return (GetTotalStars() % 6) / 6f;
        }

        public string GetDriverRankTitle()
        {
            int idx = Mathf.Clamp(GetDriverLevel() - 1, 0, DriverRankTitles.Length - 1);
            return DriverRankTitles[idx];
        }

        public void ResetAllProgress()
        {
            string savedName = Data.playerName;
            bool hadOnboard = Data.hasCompletedOnboarding;
            bool sound = Data.soundEnabled;
            bool music = Data.musicEnabled;
            bool haptics = Data.hapticsEnabled;
            int gfx = Data.graphicsQuality;
            bool ads = Data.adsRemoved;

            Data = new SaveData
            {
                playerName = savedName,
                hasCompletedOnboarding = hadOnboard,
                soundEnabled = sound,
                musicEnabled = music,
                hapticsEnabled = haptics,
                graphicsQuality = gfx,
                adsRemoved = ads,
            };
            Save();
            OnPlayerNameChanged?.Invoke(Data.playerName);
            OnProfileUpdated?.Invoke();
            OnProgressReset?.Invoke();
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
                            Data.driverAvatarId = Mathf.Clamp(Data.driverAvatarId, 0, 5);
                            Data.graphicsQuality = Mathf.Clamp(Data.graphicsQuality, 0, 2);
                            if (Data.unlockedSkinIds == null)
                            {
                                Data.unlockedSkinIds = new List<int> { 0 };
                            }
                            if (!Data.unlockedSkinIds.Contains(0))
                            {
                                Data.unlockedSkinIds.Add(0);
                            }
                            if (Data.levelStars == null)
                            {
                                Data.levelStars = new List<LevelStarRecord>();
                            }
                            if (Data.inProgressRemovedVehicleIds == null)
                            {
                                Data.inProgressRemovedVehicleIds = new List<int>();
                            }
                            if (Data.currentLevel < 1)
                            {
                                Data.currentLevel = 1;
                            }
                            if (Data.unlockedLevel < Data.currentLevel)
                            {
                                Data.unlockedLevel = Mathf.Clamp(Data.currentLevel, 1, Constants.StarterLevelCount);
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

        public void SaveMidLevelProgress(
            int levelId,
            int livesRemaining,
            IEnumerable<int> removedVehicleIds,
            int movesLeft = -1,
            float timeLeft = -1f)
        {
            Data.inProgressLevelId = levelId;
            Data.inProgressLives = livesRemaining;
            Data.inProgressMovesLeft = movesLeft;
            Data.inProgressTimeLeft = timeLeft;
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
            Data.inProgressMovesLeft = -1;
            Data.inProgressTimeLeft = -1f;
            Data.inProgressRemovedVehicleIds.Clear();
            Save();
        }
    }
}
