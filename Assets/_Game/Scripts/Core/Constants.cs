using UnityEngine;

namespace JamOut.Core
{
    public static class Constants
    {
        public const string GameTitle = "Turbo Jam";
        public const string CompanyName = "Zoomify Studios";
        public const string PackageName = "com.zoomifystudios.turbojam";

        public const string StudioBannerLine = "A Game by";
        public const string StudioNameLine = "Zoomify Studios";
        public const string StudioCreditFooter = "A Game by Zoomify Studios";
        public const string StudioFullCredit = "A Game by Zoomify Studios";
        public const float BootStudioDurationSeconds = 1.60f;
        public const float BootLogoDurationSeconds = 1.25f;

        public const int HintCoinCost = 25;
        public const int UndoCoinCost = 20;

        public const string BootSceneName = "Boot";
        public const string GameSceneName = "Game";

        public const float ComboWindowSeconds = 1.3f;
        public const int StarterLevelCount = 200;
        public const string DefaultPlayerName = "Driver";
        public const int MaxPlayerNameLength = 16;
        public const int DefaultUndoLimitPerLevel = 3;
        public const int DefaultHintLimitPerLevel = 2;

        // Remote Config keys (G11)
        public const string RcLivesPerLevel = "lives_per_level";
        public const string RcInterstitialStartLevel = "interstitial_start_level";
        public const string RcInterstitialEveryNLevels = "interstitial_every_n_levels";
        public const string RcInterstitialCooldownSec = "interstitial_cooldown_sec";
        public const string RcRewardedReviveEnabled = "rewarded_revive_enabled";

        // Default Remote Config values
        public const int DefaultLivesPerLevel = 3;
        public const int DefaultInterstitialStartLevel = 4;
        public const int DefaultInterstitialEveryNLevels = 2;
        public const float DefaultInterstitialCooldownSec = 40f;
        public const bool DefaultRewardedReviveEnabled = true;

        // Kids-friendly premium UI palette (Electric blue, Bright purple, Coral pink, Sunshine yellow, Mint green, Orange, Soft cyan)
        public static readonly Color ElectricBlue = new Color(0.11f, 0.56f, 1.00f, 1f);
        public static readonly Color BrightPurple = new Color(0.56f, 0.25f, 0.96f, 1f);
        public static readonly Color CoralPink = new Color(1.00f, 0.34f, 0.52f, 1f);
        public static readonly Color SunshineYellow = new Color(1.00f, 0.82f, 0.12f, 1f);
        public static readonly Color MintGreen = new Color(0.16f, 0.86f, 0.52f, 1f);
        public static readonly Color VibrantOrange = new Color(1.00f, 0.52f, 0.12f, 1f);
        public static readonly Color SoftCyan = new Color(0.24f, 0.86f, 0.98f, 1f);
        public static readonly Color DeepNavyInk = new Color(0.09f, 0.11f, 0.28f, 1f);

        // World sky & diorama base defaults
        public static readonly Color SkyBackdropColor = new Color(0.26f, 0.74f, 1.00f, 1f);
        public static readonly Color GrassMeadowColor = new Color(0.32f, 0.82f, 0.44f, 1f);
        public static readonly Color RoadFrameColor = new Color(0.18f, 0.28f, 0.58f, 1f);
        public static readonly Color GroundTileColorA = new Color(0.96f, 0.97f, 1.00f, 1f);
        public static readonly Color GroundTileColorB = new Color(0.84f, 0.91f, 1.00f, 1f);

        public static readonly Color[] RainbowAccentColors =
        {
            new Color(1.00f, 0.34f, 0.52f, 1f), // Coral Pink
            new Color(1.00f, 0.52f, 0.12f, 1f), // Orange
            new Color(1.00f, 0.82f, 0.12f, 1f), // Sunshine Yellow
            new Color(0.16f, 0.86f, 0.52f, 1f), // Mint Green
            new Color(0.24f, 0.86f, 0.98f, 1f), // Soft Cyan
            new Color(0.11f, 0.56f, 1.00f, 1f), // Electric Blue
            new Color(0.56f, 0.25f, 0.96f, 1f), // Bright Purple
        };

        public static readonly Color[] VehiclePalette =
        {
            new Color(0.98f, 0.22f, 0.32f, 1f), // Cherry Sports Red
            new Color(0.11f, 0.56f, 1.00f, 1f), // Electric Blue
            new Color(1.00f, 0.80f, 0.10f, 1f), // Sunshine Taxi Gold
            new Color(0.16f, 0.86f, 0.52f, 1f), // Mint Emerald
            new Color(1.00f, 0.50f, 0.10f, 1f), // Tangerine Pop
            new Color(0.56f, 0.25f, 0.96f, 1f), // Bright Grape Purple
            new Color(0.12f, 0.84f, 0.92f, 1f), // Soft Cyan
            new Color(1.00f, 0.34f, 0.68f, 1f), // Coral Bubblegum Pink
        };
    }
}
