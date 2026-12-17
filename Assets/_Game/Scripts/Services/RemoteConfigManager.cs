using JamOut.Core;
using UnityEngine;

namespace JamOut.Services
{
    public sealed class RemoteConfigManager
    {
        public int LivesPerLevel { get; private set; } = Constants.DefaultLivesPerLevel;
        public int InterstitialStartLevel { get; private set; } = Constants.DefaultInterstitialStartLevel;
        public int InterstitialEveryNLevels { get; private set; } = Constants.DefaultInterstitialEveryNLevels;
        public float InterstitialCooldownSec { get; private set; } = Constants.DefaultInterstitialCooldownSec;
        public bool RewardedReviveEnabled { get; private set; } = Constants.DefaultRewardedReviveEnabled;
        public bool IsFetched { get; private set; }

        public void FetchAndActivate(System.Action onComplete = null)
        {
            // Defaults are active immediately; Firebase Remote Config SDK fetch hooks in here in G11 Prompt 5.
            IsFetched = true;
            Debug.Log($"[RemoteConfig] Active defaults: lives={LivesPerLevel}, intStart={InterstitialStartLevel}, intEveryN={InterstitialEveryNLevels}, intCooldown={InterstitialCooldownSec}s, revive={RewardedReviveEnabled}");
            onComplete?.Invoke();
        }

        public void ApplyOverrides(int lives, int intStart, int intEveryN, float intCooldown, bool reviveEnabled)
        {
            LivesPerLevel = Mathf.Max(1, lives);
            InterstitialStartLevel = Mathf.Max(1, intStart);
            InterstitialEveryNLevels = Mathf.Max(1, intEveryN);
            InterstitialCooldownSec = Mathf.Max(10f, intCooldown);
            RewardedReviveEnabled = reviveEnabled;
        }
    }
}
