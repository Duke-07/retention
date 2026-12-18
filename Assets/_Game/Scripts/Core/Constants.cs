using UnityEngine;

namespace JamOut.Core
{
    public static class Constants
    {
        public const string GameTitle = "Jam Out";
        public const string CompanyName = "Nimbic";
        public const string PackageName = "com.nimbic.jamout";

        public const string BootSceneName = "Boot";
        public const string GameSceneName = "Game";

        public const int DefaultLivesPerLevel = 3;
        public const float ComboWindowSeconds = 1.2f;
        public const int StarterLevelCount = 200;
        public const string DefaultPlayerName = "Driver";
        public const int MaxPlayerNameLength = 16;
        public const int DefaultUndoLimitPerLevel = 2;
        public const int DefaultHintLimitPerLevel = 2;

        // Remote Config keys (G11)
        public const string RcLivesPerLevel = "lives_per_level";
        public const string RcInterstitialStartLevel = "interstitial_start_level";
        public const string RcInterstitialEveryNLevels = "interstitial_every_n_levels";
        public const string RcInterstitialCooldownSec = "interstitial_cooldown_sec";
        public const string RcRewardedReviveEnabled = "rewarded_revive_enabled";

        // Default Remote Config values
        public const int DefaultInterstitialStartLevel = 4;
        public const int DefaultInterstitialEveryNLevels = 2;
        public const float DefaultInterstitialCooldownSec = 40f;
        public const bool DefaultRewardedReviveEnabled = true;

        // Vibrant playful kid-friendly toy palette
        public static readonly Color SkyBackdropColor = new Color(0.32f, 0.78f, 0.99f, 1f);
        public static readonly Color GrassMeadowColor = new Color(0.38f, 0.85f, 0.45f, 1f);
        public static readonly Color RoadFrameColor = new Color(0.18f, 0.28f, 0.56f, 1f);
        public static readonly Color GroundTileColorA = new Color(0.97f, 0.98f, 1.00f, 1f);
        public static readonly Color GroundTileColorB = new Color(0.86f, 0.94f, 1.00f, 1f);

        public static readonly Color[] VehiclePalette =
        {
            new Color(1.00f, 0.24f, 0.28f, 1f), // Candy Cherry Red
            new Color(0.12f, 0.68f, 1.00f, 1f), // Electric Sky Blue
            new Color(1.00f, 0.80f, 0.10f, 1f), // Sunny Taxi Gold
            new Color(0.18f, 0.86f, 0.44f, 1f), // Apple Mint Green
            new Color(1.00f, 0.52f, 0.12f, 1f), // Tangerine Pop
            new Color(0.66f, 0.32f, 0.98f, 1f), // Grape Toy Purple
            new Color(0.08f, 0.84f, 0.80f, 1f), // Tropical Turquoise
            new Color(1.00f, 0.34f, 0.72f, 1f), // Bubblegum Pink
        };
    }
}
