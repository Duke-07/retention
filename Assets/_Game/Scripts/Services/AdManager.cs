using System;
using UnityEngine;

namespace JamOut.Services
{
    public sealed class AdManager
    {
        private readonly AdConfig _config;
        private readonly SaveManager _save;
        private readonly RemoteConfigManager _remoteConfig;
        private readonly AnalyticsManager _analytics;

        private bool _initialized;
        private float _lastInterstitialTime = -999f;
        private float _lastRewardedTime = -999f;
        private int _levelsCompletedSinceInterstitial;
        private bool _isShowingRewarded;
        private bool _bannerVisible;

        public bool IsOffline => Application.internetReachability == NetworkReachability.NotReachable;

        public AdManager(AdConfig config, SaveManager save, RemoteConfigManager remoteConfig, AnalyticsManager analytics)
        {
            _config = config;
            _save = save;
            _remoteConfig = remoteConfig;
            _analytics = analytics;
        }

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            bool testMode = _config == null || _config.testMode;
            Debug.Log($"[AdManager] Initialized (testMode={testMode}, offline={IsOffline}).");
        }

        public bool CanShowInterstitial(int currentLevel)
        {
            if (!_initialized || _save.Data.adsRemoved || IsOffline)
            {
                return false;
            }
            if (currentLevel < _remoteConfig.InterstitialStartLevel)
            {
                return false;
            }
            if (_levelsCompletedSinceInterstitial < _remoteConfig.InterstitialEveryNLevels)
            {
                return false;
            }
            float now = Time.realtimeSinceStartup;
            if (now - _lastInterstitialTime < _remoteConfig.InterstitialCooldownSec)
            {
                return false;
            }
            // Rule (G10/G11): never right after a rewarded ad
            if (now - _lastRewardedTime < _remoteConfig.InterstitialCooldownSec)
            {
                return false;
            }
            return true;
        }

        public void NotifyLevelWon()
        {
            _levelsCompletedSinceInterstitial++;
        }

        public bool ShowInterstitial(string placement, int currentLevel)
        {
            if (!CanShowInterstitial(currentLevel))
            {
                return false;
            }

            _lastInterstitialTime = Time.realtimeSinceStartup;
            _levelsCompletedSinceInterstitial = 0;

            Debug.Log($"[AdManager] Showing TEST interstitial (placement={placement}, level={currentLevel}).");
            _analytics?.LogAdImpression("interstitial", "applovin_test", 0.005);
            return true;
        }

        public bool IsRewardedAvailable()
        {
            return _initialized && !IsOffline && !_isShowingRewarded;
        }

        public void ShowRewarded(string placement, Action onComplete, Action onFail = null)
        {
            if (!IsInitializedOrReady(onFail))
            {
                return;
            }

            _analytics?.LogRewardedOfferShown(placement);

            if (IsOffline)
            {
                Debug.LogWarning($"[AdManager] Offline: rewarded ad unavailable for {placement}.");
                onFail?.Invoke();
                return;
            }

            if (_isShowingRewarded)
            {
                Debug.LogWarning("[AdManager] Rewarded ad already in progress; preventing double-grant.");
                onFail?.Invoke();
                return;
            }

            _isShowingRewarded = true;
            try
            {
                // AppLovin MAX rewarded callback replaces this simulated test payout in Prompt 5.
                bool granted = false;
                Debug.Log($"[AdManager] Showing TEST rewarded ad (placement={placement}).");
                if (!granted)
                {
                    granted = true;
                    _lastRewardedTime = Time.realtimeSinceStartup;
                    _analytics?.LogAdImpression("rewarded", "applovin_test", 0.02);
                    _analytics?.LogRewardedCompleted(placement);
                    onComplete?.Invoke();
                }
            }
            finally
            {
                _isShowingRewarded = false;
            }
        }

        public void ShowBanner()
        {
            if (!_initialized || _save.Data.adsRemoved || IsOffline || _bannerVisible)
            {
                return;
            }
            _bannerVisible = true;
            Debug.Log("[AdManager] Banner shown (bottom, test mode).");
        }

        public void HideBanner()
        {
            if (!_bannerVisible) return;
            _bannerVisible = false;
            Debug.Log("[AdManager] Banner hidden.");
        }

        private bool IsInitializedOrReady(Action onFail)
        {
            if (_initialized) return true;
            onFail?.Invoke();
            return false;
        }
    }
}
