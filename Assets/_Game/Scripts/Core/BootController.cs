using System.Collections;
using JamOut.Meta;
using JamOut.Services;
using JamOut.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
        [SerializeField] private AudioClip startupClip = null;
        [SerializeField] private AudioClip comboClip = null;
        [SerializeField] private AudioClip coinClip = null;
        [SerializeField] private AudioClip undoClip = null;
        [SerializeField] private AudioClip bgmClip = null;

        private RectTransform _studioEmblemRt;
        private RectTransform _gameLogoRt;
        private RectTransform _progressFillRt;
        private Text _studioTitleText;
        private bool _servicesReady;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            EnsureServicesInitialized(
                adConfig,
                tapClip, exitClip, bumpClip, winClip, loseClip, buttonClip,
                startupClip, comboClip, coinClip, undoClip, bgmClip);

            BuildSplashScreen();
        }

        private IEnumerator Start()
        {
            AudioHapticsManager audio = ServiceLocator.Get<AudioHapticsManager>();
            audio?.PlayStartup();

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
                    _servicesReady = true;
                });
            });

            float elapsed = 0f;
            float minSplash = Constants.BootSplashDurationSeconds;
            while (elapsed < minSplash || !_servicesReady)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / minSplash);
                AnimateSplash(t, elapsed);

                if (_servicesReady && elapsed >= 0.85f && WasSkipTapped())
                {
                    break;
                }
                yield return null;
            }

            AnimateSplash(1f, minSplash);
            audio?.StartBgm();
            SceneManager.LoadScene(Constants.GameSceneName);
        }

        private void BuildSplashScreen()
        {
            if (Camera.main == null)
            {
                var camGo = new GameObject("BootCamera");
                camGo.tag = "MainCamera";
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.09f, 0.08f, 0.27f, 1f);
                cam.orthographic = true;
            }

            var canvasGo = new GameObject("SplashCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // Deep cosmic violet-navy background
            UiBuilderHelper.CreatePanel(
                canvas.transform, "SplashBg", new Color(0.09f, 0.08f, 0.27f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top & bottom playful rainbow ribbons
            UiBuilderHelper.CreateRainbowBar(
                canvas.transform, "TopRainbow",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -24f), Vector2.zero);
            UiBuilderHelper.CreateRainbowBar(
                canvas.transform, "BottomRainbow",
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 24f));

            // Colorful decorative corner glow circles (UI panels)
            RectTransform topGlow = UiBuilderHelper.CreatePanel(
                canvas.transform, "TopSkyAccent", new Color(0.14f, 0.44f, 0.94f, 0.26f),
                new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.93f), Vector2.zero, Vector2.zero);
            topGlow.GetComponent<Image>().raycastTarget = false;

            // "CREATED BY" gold pill
            RectTransform creditPill = UiBuilderHelper.CreateBorderedCard(
                canvas.transform, "CreatedByPill", Color.white, new Color(1.00f, 0.46f, 0.14f, 1f),
                new Vector2(0.28f, 0.78f), new Vector2(0.72f, 0.835f), 4f);
            UiBuilderHelper.CreateText(
                creditPill, "CreatedByText", Constants.StudioBannerLine, 26, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Zoomify Studios Logo graphic
            Sprite studioSprite = Resources.Load<Sprite>("Art/ZoomifyStudios_Logo");
            if (studioSprite != null)
            {
                _studioEmblemRt = UiBuilderHelper.CreateSpriteImage(
                    canvas.transform, "ZoomifyStudiosEmblem", studioSprite,
                    new Vector2(0.15f, 0.44f), new Vector2(0.85f, 0.77f),
                    Vector2.zero, Vector2.zero);
            }
            else
            {
                _studioEmblemRt = UiBuilderHelper.CreateBorderedCard(
                    canvas.transform, "ZoomifyStudiosEmblem", new Color(1f, 0.84f, 0.14f, 1f), new Color(0.32f, 0.20f, 0.74f, 1f),
                    new Vector2(0.18f, 0.48f), new Vector2(0.82f, 0.74f), 8f);
            }

            // Bold "ZOOMIFY STUDIOS" title
            _studioTitleText = UiBuilderHelper.CreateText(
                canvas.transform, "ZoomifyStudiosTitle", Constants.StudioNameUpper, 48, new Color(1.00f, 0.88f, 0.20f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.435f), Vector2.zero, Vector2.zero);

            // Compact "JAM OUT!" game logo badge lower-center
            Sprite gameLogoSprite = Resources.Load<Sprite>("Art/JamOut_Logo");
            if (gameLogoSprite != null)
            {
                _gameLogoRt = UiBuilderHelper.CreateSpriteImage(
                    canvas.transform, "JamOutLogoSplash", gameLogoSprite,
                    new Vector2(0.24f, 0.17f), new Vector2(0.76f, 0.34f),
                    Vector2.zero, Vector2.zero);
            }
            else
            {
                _gameLogoRt = UiBuilderHelper.CreateBorderedCard(
                    canvas.transform, "JamOutLogoSplash", Color.white, new Color(0.16f, 0.62f, 1.00f, 1f),
                    new Vector2(0.24f, 0.20f), new Vector2(0.76f, 0.30f), 6f);
                UiBuilderHelper.CreateText(
                    _gameLogoRt, "GameTitleFallback", "JAM OUT!", 42, new Color(1f, 0.86f, 0.16f, 1f),
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            // Loading progress track + colorful bar
            RectTransform barTrack = UiBuilderHelper.CreateBorderedCard(
                canvas.transform, "LoadingTrack", Color.white, new Color(0.14f, 0.16f, 0.42f, 1f),
                new Vector2(0.16f, 0.105f), new Vector2(0.84f, 0.135f), 4f);
            _progressFillRt = UiBuilderHelper.CreatePanel(
                barTrack, "LoadingFill", new Color(0.20f, 0.90f, 0.50f, 1f),
                new Vector2(0f, 0f), new Vector2(0.05f, 1f),
                new Vector2(4f, 4f), new Vector2(-4f, -4f));

            UiBuilderHelper.CreateText(
                canvas.transform, "LoadingHint", "Starting colorful adventure...", 22, new Color(0.78f, 0.92f, 1f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.12f, 0.055f), new Vector2(0.88f, 0.10f), Vector2.zero, Vector2.zero);
        }

        private void AnimateSplash(float normalizedProgress, float elapsed)
        {
            if (_studioEmblemRt != null)
            {
                // Elastic overshoot bounce during first 0.55s, then gentle floating pulse
                float introT = Mathf.Clamp01(elapsed / 0.55f);
                float bounce = 1f - Mathf.Pow(1f - introT, 3f) + Mathf.Sin(introT * Mathf.PI) * 0.10f;
                float pulse = elapsed > 0.55f ? 1f + Mathf.Sin((elapsed - 0.55f) * 4f) * 0.025f : bounce;
                _studioEmblemRt.localScale = Vector3.one * pulse;
            }

            if (_gameLogoRt != null)
            {
                float popT = Mathf.Clamp01((elapsed - 0.15f) / 0.45f);
                float s = Mathf.SmoothStep(0.7f, 1f, popT);
                _gameLogoRt.localScale = Vector3.one * s;
            }

            if (_studioTitleText != null)
            {
                _studioTitleText.color = Color.Lerp(
                    new Color(1.00f, 0.88f, 0.20f, 1f),
                    new Color(0.45f, 0.96f, 1.00f, 1f),
                    0.5f + 0.5f * Mathf.Sin(elapsed * 5f));
            }

            if (_progressFillRt != null)
            {
                _progressFillRt.anchorMax = new Vector2(Mathf.Lerp(0.06f, 1f, normalizedProgress), 1f);
                int cIdx = Mathf.FloorToInt(elapsed * 4f) % Constants.RainbowAccentColors.Length;
                int cNext = (cIdx + 1) % Constants.RainbowAccentColors.Length;
                float blend = (elapsed * 4f) - Mathf.Floor(elapsed * 4f);
                _progressFillRt.GetComponent<Image>().color = Color.Lerp(
                    Constants.RainbowAccentColors[cIdx],
                    Constants.RainbowAccentColors[cNext],
                    blend);
            }
        }

        private static bool WasSkipTapped()
        {
#if ENABLE_INPUT_SYSTEM
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                return true;
            }
#endif
            return false;
        }

        public static void EnsureServicesInitialized(
            AdConfig config = null,
            AudioClip tap = null,
            AudioClip exit = null,
            AudioClip bump = null,
            AudioClip win = null,
            AudioClip lose = null,
            AudioClip button = null,
            AudioClip startup = null,
            AudioClip combo = null,
            AudioClip coin = null,
            AudioClip undo = null,
            AudioClip bgm = null)
        {
            if (ServiceLocator.TryGet<SaveManager>(out _))
            {
                if (ServiceLocator.TryGet<AudioHapticsManager>(out AudioHapticsManager existingAudio))
                {
                    existingAudio.SetExtraClips(startup, combo, coin, undo, bgm);
                }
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
            audio.SetExtraClips(startup, combo, coin, undo, bgm);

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
