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

        // G9 saturated 6-8 color palette + calm ground
        public static readonly Color GroundTileColorA = new Color(0.88f, 0.90f, 0.92f, 1f);
        public static readonly Color GroundTileColorB = new Color(0.84f, 0.86f, 0.89f, 1f);
        public static readonly Color[] VehiclePalette =
        {
            new Color(0.92f, 0.27f, 0.25f, 1f), // Crimson Red
            new Color(0.16f, 0.62f, 0.94f, 1f), // Sky Blue
            new Color(0.96f, 0.74f, 0.14f, 1f), // Taxi Yellow
            new Color(0.18f, 0.75f, 0.45f, 1f), // Mint Green
            new Color(0.95f, 0.48f, 0.16f, 1f), // Tangerine Orange
            new Color(0.58f, 0.34f, 0.88f, 1f), // Vivid Purple
            new Color(0.14f, 0.76f, 0.74f, 1f), // Teal
            new Color(0.92f, 0.32f, 0.64f, 1f), // Magenta Pink
        };
    }
}
