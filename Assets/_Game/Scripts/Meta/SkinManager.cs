using System;
using System.Collections.Generic;
using JamOut.Services;
using UnityEngine;

namespace JamOut.Meta
{
    [Serializable]
    public sealed class SkinSetDefinition
    {
        public int id;
        public string name;
        public int coinCost;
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

        public SkinManager(SaveManager save, CoinsManager coins, AnalyticsManager analytics)
        {
            _save = save;
            _coins = coins;
            _analytics = analytics;

            // G10: 10 vehicle skin sets unlocked by coins or 1 rewarded ad
            Skins = new List<SkinSetDefinition>
            {
                new SkinSetDefinition { id = 0, name = "Classic Matte", coinCost = 0, isIndianTheme = false, tintMultiplier = Color.white },
                new SkinSetDefinition { id = 1, name = "Mumbai Street", coinCost = 100, isIndianTheme = true, tintMultiplier = new Color(1f, 0.96f, 0.88f, 1f) },
                new SkinSetDefinition { id = 2, name = "Neon Metro", coinCost = 150, isIndianTheme = false, tintMultiplier = new Color(0.95f, 1.05f, 1.08f, 1f) },
                new SkinSetDefinition { id = 3, name = "Haridwar Ghat", coinCost = 200, isIndianTheme = true, tintMultiplier = new Color(1.05f, 0.95f, 0.85f, 1f) },
                new SkinSetDefinition { id = 4, name = "Pastel Toybox", coinCost = 250, isIndianTheme = false, tintMultiplier = new Color(1.08f, 1.02f, 1.05f, 1f) },
                new SkinSetDefinition { id = 5, name = "Delhi Bazaar", coinCost = 300, isIndianTheme = true, tintMultiplier = new Color(1.05f, 0.92f, 0.88f, 1f) },
                new SkinSetDefinition { id = 6, name = "Sunset Rush", coinCost = 350, isIndianTheme = false, tintMultiplier = new Color(1.08f, 0.92f, 0.82f, 1f) },
                new SkinSetDefinition { id = 7, name = "Jaipur Pink", coinCost = 400, isIndianTheme = true, tintMultiplier = new Color(1.08f, 0.86f, 0.92f, 1f) },
                new SkinSetDefinition { id = 8, name = "Midnight Chrome", coinCost = 450, isIndianTheme = false, tintMultiplier = new Color(0.75f, 0.80f, 0.88f, 1f) },
                new SkinSetDefinition { id = 9, name = "Golden Rickshaw", coinCost = 500, isIndianTheme = true, tintMultiplier = new Color(1.08f, 0.98f, 0.72f, 1f) },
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
