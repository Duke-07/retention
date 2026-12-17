using UnityEngine;

namespace JamOut.Services
{
    [CreateAssetMenu(menuName = "Jam Out/Ad Config", fileName = "AdConfig")]
    public sealed class AdConfig : ScriptableObject
    {
        [Header("Mode")]
        public bool testMode = true;
        public string[] testDeviceIds = { "TEST_DEVICE_ID" };

        [Header("AppLovin MAX Keys (Test Placeholders — never commit real keys)")]
        public string sdkKey = "YOUR_APPLOVIN_SDK_KEY_HERE";

        [Header("Android Ad Unit IDs")]
        public string androidInterstitialId = "TEST_ANDROID_INTERSTITIAL";
        public string androidRewardedId = "TEST_ANDROID_REWARDED";
        public string androidBannerId = "TEST_ANDROID_BANNER";

        [Header("iOS Ad Unit IDs")]
        public string iosInterstitialId = "TEST_IOS_INTERSTITIAL";
        public string iosRewardedId = "TEST_IOS_REWARDED";
        public string iosBannerId = "TEST_IOS_BANNER";
    }
}
