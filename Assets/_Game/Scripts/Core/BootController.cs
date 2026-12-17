using JamOut.Meta;
using JamOut.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JamOut.Core
{
    public sealed class BootController : MonoBehaviour
    {
        [SerializeField] private AdConfig adConfig = null;
        [SerializeField] private AudioClip tapClip = null;
        [SerializeField] private AudioClip exitClip = null;
        [SerializeField] private AudioClip bumpClip = null;
        [SerializeField] private AudioClip winClip = null;
        [SerializeField] private AudioClip loseClip = null;
        [SerializeField] private AudioClip buttonClip = null;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            EnsureServicesInitialized(adConfig, tapClip, exitClip, bumpClip, winClip, loseClip, buttonClip);
        }

        private void Start()
        {
            ConsentManager consent = ServiceLocator.Get<ConsentManager>();
            RemoteConfigManager remoteConfig = ServiceLocator.Get<RemoteConfigManager>();
            AdManager ads = ServiceLocator.Get<AdManager>();
            AnalyticsManager analytics = ServiceLocator.Get<AnalyticsManager>();

            consent.InitializeConsent(() =>
            {
                remoteConfig.FetchAndActivate(() =>
                {
                    ads.Initialize();
                    ads.ShowBanner();
                    analytics.LogSessionStart();
                    SceneManager.LoadScene(Constants.GameSceneName);
                });
            });
        }

        public static void EnsureServicesInitialized(
            AdConfig config = null,
            AudioClip tap = null,
            AudioClip exit = null,
            AudioClip bump = null,
            AudioClip win = null,
            AudioClip lose = null,
            AudioClip button = null)
        {
            if (ServiceLocator.TryGet<SaveManager>(out _))
            {
                return;
            }

            var save = new SaveManager();
            var remoteConfig = new RemoteConfigManager();
            var analytics = new AnalyticsManager();
            var consent = new ConsentManager();
            var ads = new AdManager(config, save, remoteConfig, analytics);
            var iap = new IapManager(save, ads);
            var coins = new CoinsManager(save);
            var skins = new SkinManager(save, coins, analytics);
            var daily = new DailyReward(save, coins);

            var audioGo = new GameObject("AudioHapticsManager");
            DontDestroyOnLoad(audioGo);
            var audio = audioGo.AddComponent<AudioHapticsManager>();
            audio.Initialize(save);
            if (tap != null || exit != null || bump != null || win != null || lose != null || button != null)
            {
                audio.SetClips(tap, exit, bump, win, lose, button);
            }

            ServiceLocator.Register(save);
            ServiceLocator.Register(remoteConfig);
            ServiceLocator.Register(analytics);
            ServiceLocator.Register(consent);
            ServiceLocator.Register(ads);
            ServiceLocator.Register(iap);
            ServiceLocator.Register(coins);
            ServiceLocator.Register(skins);
            ServiceLocator.Register(daily);
            ServiceLocator.Register(audio);
        }
    }
}
