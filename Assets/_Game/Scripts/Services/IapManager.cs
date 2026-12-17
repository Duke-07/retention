using System;
using UnityEngine;

namespace JamOut.Services
{
    public sealed class IapManager
    {
        public const string RemoveAdsProductId = "com.nimbic.jamout.remove_ads";

        private readonly SaveManager _save;
        private readonly AdManager _ads;

        public bool IsAdsRemoved => _save.Data.adsRemoved;

        public IapManager(SaveManager save, AdManager ads)
        {
            _save = save;
            _ads = ads;
        }

        public void PurchaseRemoveAds(Action onSuccess = null, Action onFail = null)
        {
            // Unity IAP purchase flow wires here in Prompt 5/6.
            _save.Data.adsRemoved = true;
            _save.Save();
            _ads?.HideBanner();
            Debug.Log("[IapManager] Remove Ads granted (stub).");
            onSuccess?.Invoke();
        }

        public void RestorePurchases(Action<bool> onComplete = null)
        {
            Debug.Log($"[IapManager] Restore purchases checked (adsRemoved={_save.Data.adsRemoved}).");
            onComplete?.Invoke(_save.Data.adsRemoved);
        }
    }
}
