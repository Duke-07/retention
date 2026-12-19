using System;
using System.Collections.Generic;
using JamOut.Services;
using UnityEngine;

namespace JamOut.Meta
{
    public enum SkinRarity
    {
        Standard = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3
    }

    [Serializable]
    public sealed class SkinSetDefinition
    {
        public int id;
        public string name;
        public int coinCost;
        public int requiredLevel;
        public int requiredStars;
        public SkinRarity rarity;
        public bool isIndianTheme;
        public Color tintMultiplier;
    }

    public sealed class SkinManager
    {
        private readonly SaveManager _save;
        private readonly CoinsManager _coins;
        private readonly AnalyticsManager _analytics;

        public IReadOnlyList<SkinSetDefinition> Skins { get; }

        public bool UseIndianTrafficTheme
        {
            get => _save.Data.useIndianTrafficSkin;
            set
            {
                _save.Data.useIndianTrafficSkin = value;
                _save.Save();
            }
        }

        public int ActiveSkinId => _save.Data.activeSkinId;
        public int PreferredCarCategory => _save.Data.preferredCarCategory;

        public SkinManager(SaveManager save, CoinsManager coins, AnalyticsManager analytics)
        {
            _save = save;
            _coins = coins;
            _analytics = analytics;

            // Playful skins + special rare/epic/legendary progression designs
            Skins = new List<SkinSetDefinition>
            {
                new SkinSetDefinition { id = 0, name = "Candy Factory", coinCost = 0, rarity = SkinRarity.Standard, isIndianTheme = false, tintMultiplier = Color.white },
                new SkinSetDefinition { id = 1, name = "Neon Pop", coinCost = 80, rarity = SkinRarity.Standard, isIndianTheme = false, tintMultiplier = new Color(0.95f, 1.08f, 1.10f, 1f) },
                new SkinSetDefinition { id = 2, name = "Pastel Dream", coinCost = 120, rarity = SkinRarity.Standard, isIndianTheme = false, tintMultiplier = new Color(1.08f, 1.02f, 1.08f, 1f) },
                new SkinSetDefinition { id = 3, name = "Sunset Glow", coinCost = 160, rarity = SkinRarity.Standard, isIndianTheme = false, tintMultiplier = new Color(1.10f, 0.92f, 0.80f, 1f) },
                new SkinSetDefinition { id = 4, name = "Street Breeze", coinCost = 200, rarity = SkinRarity.Rare, isIndianTheme = true, tintMultiplier = new Color(1.05f, 0.98f, 0.88f, 1f) },
                new SkinSetDefinition { id = 5, name = "Midnight Chrome", coinCost = 280, rarity = SkinRarity.Rare, isIndianTheme = false, tintMultiplier = new Color(0.76f, 0.84f, 0.96f, 1f) },
                new SkinSetDefinition { id = 6, name = "Golden Crown", coinCost = 350, requiredLevel = 10, requiredStars = 20, rarity = SkinRarity.Rare, isIndianTheme = false, tintMultiplier = new Color(1.12f, 0.98f, 0.68f, 1f) },
                new SkinSetDefinition { id = 7, name = "Harbor Fizz", coinCost = 420, requiredLevel = 41, requiredStars = 60, rarity = SkinRarity.Epic, isIndianTheme = true, tintMultiplier = new Color(0.88f, 1.08f, 1.06f, 1f) },
                new SkinSetDefinition { id = 8, name = "Twilight Prism", coinCost = 500, requiredLevel = 91, requiredStars = 120, rarity = SkinRarity.Epic, isIndianTheme = false, tintMultiplier = new Color(1.08f, 0.84f, 1.12f, 1f) },
                new SkinSetDefinition { id = 9, name = "Grand Prix Gold", coinCost = 650, requiredLevel = 146, requiredStars = 200, rarity = SkinRarity.Legendary, isIndianTheme = true, tintMultiplier = new Color(1.15f, 1.00f, 0.72f, 1f) },
            };
        }

        public bool IsUnlocked(int skinId)
        {
            return _save.Data.unlockedSkinIds.Contains(skinId);
        }

        public SkinSetDefinition GetActiveSkin()
        {
            foreach (SkinSetDefinition s in Skins)
            {
                if (s.id == _save.Data.activeSkinId) return s;
            }
            return Skins[0];
        }

        public void SetPreferredCarCategory(int categoryIndex)
        {
            _save.Data.preferredCarCategory = Mathf.Clamp(categoryIndex, -1, 11);
            _save.Save();
        }

        public List<SkinSetDefinition> CheckProgressionUnlocks(int unlockedLevel, int totalStars)
        {
            var newlyUnlocked = new List<SkinSetDefinition>();
            for (int i = 0; i < Skins.Count; i++)
            {
                SkinSetDefinition def = Skins[i];
                if (IsUnlocked(def.id)) continue;
                bool meetsLevel = def.requiredLevel > 0 && unlockedLevel >= def.requiredLevel;
                bool meetsStars = def.requiredStars > 0 && totalStars >= def.requiredStars;
                if (meetsLevel || meetsStars)
                {
                    _save.Data.unlockedSkinIds.Add(def.id);
                    _analytics?.LogSkinUnlocked(def.id, "progression_reward");
                    newlyUnlocked.Add(def);
                }
            }
            if (newlyUnlocked.Count > 0)
            {
                _save.Save();
            }
            return newlyUnlocked;
        }

        public bool SelectSkin(int skinId)
        {
            if (!IsUnlocked(skinId)) return false;
            _save.Data.activeSkinId = skinId;
            SkinSetDefinition def = GetActiveSkin();
            _save.Data.useIndianTrafficSkin = def.isIndianTheme;
            _save.Save();
            return true;
        }

        public bool TryUnlockWithCoins(int skinId)
        {
            if (IsUnlocked(skinId)) return SelectSkin(skinId);
            SkinSetDefinition def = FindSkin(skinId);
            if (def == null || !_coins.TrySpendCoins(def.coinCost)) return false;

            UnlockAndEquip(def, "coins");
            return true;
        }

        public void UnlockWithRewardedAd(int skinId)
        {
            SkinSetDefinition def = FindSkin(skinId);
            if (def == null) return;
            UnlockAndEquip(def, "rewarded_ad");
        }

        private void UnlockAndEquip(SkinSetDefinition def, string method)
        {
            if (!_save.Data.unlockedSkinIds.Contains(def.id))
            {
                _save.Data.unlockedSkinIds.Add(def.id);
                _analytics?.LogSkinUnlocked(def.id, method);
            }
            _save.Data.activeSkinId = def.id;
            _save.Data.useIndianTrafficSkin = def.isIndianTheme;
            _save.Save();
        }

        private SkinSetDefinition FindSkin(int skinId)
        {
            foreach (SkinSetDefinition s in Skins)
            {
                if (s.id == skinId) return s;
            }
            return null;
        }
    }
}
