using System;
using UnityEngine;

namespace JamOut.Services
{
    public sealed class ConsentManager
    {
        public bool IsCompleted { get; private set; }
        public bool CanRequestAds { get; private set; } = true;
        public bool PersonalizedAdsAllowed { get; private set; } = true;

        public void InitializeConsent(Action onComplete)
        {
            // Google UMP (Android/EEA/UK) and iOS ATT prompt integrate here in G11 Prompt 5.
            // Offline / non-EEA defaults allow non-blocking startup into Game scene.
            IsCompleted = true;
            CanRequestAds = true;
            PersonalizedAdsAllowed = true;
            Debug.Log("[ConsentManager] Consent flow completed (dev/test mode).");
            onComplete?.Invoke();
        }

        public void ShowPrivacyOptionsForm(Action onClosed = null)
        {
            Debug.Log("[ConsentManager] Privacy options requested from Settings.");
            onClosed?.Invoke();
        }
    }
}
