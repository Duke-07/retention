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
        [SerializeField] private AudioClip starClip = null;
        [SerializeField] private AudioClip unlockClip = null;
        [SerializeField] private AudioClip bgmClip = null;

        private CanvasGroup _studioGroup;
        private CanvasGroup _logoGroup;
        private RectTransform _studioTextBlock;
        private RectTransform _studioGlowRt;
        private RectTransform _orbLeftRt;
        private RectTransform _orbRightRt;
        private RectTransform _gameLogoRt;
        private RectTransform _progressFillRt;
        private Text _studioCreatedText;
        private Text _studioNameText;
        private bool _servicesReady;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            EnsureServicesInitialized(
                adConfig,
                tapClip, exitClip, bumpClip, winClip, loseClip, buttonClip,
                startupClip, comboClip, coinClip, undoClip, bgmClip, starClip, unlockClip);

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

            // Phase 1: Cinematic Zoomify Studios typography reveal (no studio image)
            float studioDur = Constants.BootStudioDurationSeconds;
            float t = 0f;
            while (t < studioDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / studioDur);
                AnimateStudioIntro(u, t);
                yield return null;
            }

            // Smooth crossfade transition from Studio Intro into Turbo Jam 3D Game Logo
            float fadeDur = 0.28f;
            float ft = 0f;
            while (ft < fadeDur)
            {
                ft += Time.unscaledDeltaTime;
                float fu = Mathf.Clamp01(ft / fadeDur);
                if (_studioGroup != null) _studioGroup.alpha = 1f - fu;
                if (_logoGroup != null) _logoGroup.alpha = fu;
                if (_gameLogoRt != null) _gameLogoRt.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.04f, fu);
                yield return null;
            }
            if (_studioGroup != null) _studioGroup.alpha = 0f;
            if (_logoGroup != null) _logoGroup.alpha = 1f;

            // Phase 2: Branded Turbo Jam Logo & loading progress
            float logoDur = Constants.BootLogoDurationSeconds;
            float lt = 0f;
            while (lt < logoDur || !_servicesReady)
            {
                lt += Time.unscaledDeltaTime;
                float lu = Mathf.Clamp01(lt / logoDur);
                AnimateLogoScreen(lu, lt);
                if (_servicesReady && lt >= 0.45f && WasSkipTapped())
                {
                    break;
                }
                yield return null;
            }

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
                cam.backgroundColor = new Color(0.08f, 0.09f, 0.26f, 1f);
                cam.orthographic = true;
            }

            var canvasGo = new GameObject("SplashCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // Rich deep-blue/violet ambient gradient stage
            UiBuilderHelper.CreateGradientBackdrop(
                canvas.transform, "StudioBackdrop",
                Constants.BrightPurple, new Color(0.07f, 0.08f, 0.25f, 1f),
                Vector2.zero, Vector2.one);

            // Soft animated bokeh lighting orbs (geometric lighting only)
            _orbLeftRt = UiBuilderHelper.CreateSpriteImage(
                canvas.transform, "GlowOrbL", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(-0.10f, 0.58f), new Vector2(0.55f, 0.96f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.86f, 0.98f, 0.26f));
            _orbRightRt = UiBuilderHelper.CreateSpriteImage(
                canvas.transform, "GlowOrbR", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(0.45f, 0.10f), new Vector2(1.10f, 0.48f),
                Vector2.zero, Vector2.zero, new Color(1.00f, 0.34f, 0.52f, 0.22f));

            // Studio Stage (actual UI text ONLY - zero Zoomify Studios images)
            RectTransform studioRoot = UiBuilderHelper.CreatePanel(
                canvas.transform, "StudioIntroStage", new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            _studioGroup = studioRoot.gameObject.AddComponent<CanvasGroup>();

            _studioGlowRt = UiBuilderHelper.CreateSpriteImage(
                studioRoot, "StudioSpotlight", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(0.12f, 0.32f), new Vector2(0.88f, 0.72f),
                Vector2.zero, Vector2.zero, new Color(1.00f, 0.82f, 0.22f, 0.34f));

            _studioTextBlock = UiBuilderHelper.CreatePanel(
                studioRoot, "StudioTextBlock", new Color(0f, 0f, 0f, 0f),
                new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.62f),
                Vector2.zero, Vector2.zero, false);

            // Top sleek gradient accent line above studio text
            UiBuilderHelper.CreateRainbowBar(
                _studioTextBlock, "StudioAccentLine",
                new Vector2(0.30f, 0.88f), new Vector2(0.70f, 0.92f),
                Vector2.zero, Vector2.zero);

            _studioCreatedText = UiBuilderHelper.CreateText(
                _studioTextBlock, "CreatedByText", Constants.StudioBannerLine, 34, Constants.SoftCyan,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.82f),
                Vector2.zero, Vector2.zero, false);

            _studioNameText = UiBuilderHelper.CreateText(
                _studioTextBlock, "ZoomifyStudiosTitle", Constants.StudioNameLine, 60, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.12f), new Vector2(0.98f, 0.56f),
                Vector2.zero, Vector2.zero);
            _studioNameText.resizeTextForBestFit = true;
            _studioNameText.resizeTextMinSize = 32;
            _studioNameText.resizeTextMaxSize = 64;

            // Accessible semantic text for full phrase verification as well
            UiBuilderHelper.CreateText(
                studioRoot, "StudioFullTextSR", Constants.StudioFullCredit, 22, new Color(0.84f, 0.92f, 1f, 0.82f),
                TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.34f), new Vector2(0.90f, 0.39f),
                Vector2.zero, Vector2.zero, false);

            // Game Logo Stage (Turbo Jam 3D logo + loading bar)
            RectTransform logoRoot = UiBuilderHelper.CreatePanel(
                canvas.transform, "GameLogoStage", new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            _logoGroup = logoRoot.gameObject.AddComponent<CanvasGroup>();
            _logoGroup.alpha = 0f;

            UiBuilderHelper.CreateSpriteImage(
                logoRoot, "LogoAuraGlow", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.84f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.86f, 0.98f, 0.42f));

            Sprite gameLogoSprite = Resources.Load<Sprite>("Art/TurboJam_Logo");
            if (gameLogoSprite != null)
            {
                _gameLogoRt = UiBuilderHelper.CreateSpriteImage(
                    logoRoot, "TurboJamLogoSplash", gameLogoSprite,
                    new Vector2(0.10f, 0.35f), new Vector2(0.90f, 0.78f),
                    Vector2.zero, Vector2.zero);
            }
            else
            {
                _gameLogoRt = UiBuilderHelper.CreateBorderedCard(
                    logoRoot, "TurboJamLogoSplash", Color.white, Constants.ElectricBlue,
                    new Vector2(0.16f, 0.42f), new Vector2(0.84f, 0.66f), 8f);
                UiBuilderHelper.CreateText(
                    _gameLogoRt, "GameTitleFallback", "TURBO JAM", 56, Constants.SunshineYellow,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            UiBuilderHelper.CreateText(
                logoRoot, "StudioTagSmall", Constants.StudioFullCredit, 24, new Color(0.86f, 0.95f, 1f, 0.92f),
                TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.25f), new Vector2(0.90f, 0.31f),
                Vector2.zero, Vector2.zero);

            RectTransform barTrack = UiBuilderHelper.CreateRoundedPanel(
                logoRoot, "LoadingTrack", new Color(0.10f, 0.14f, 0.36f, 0.95f),
                new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.20f),
                Vector2.zero, Vector2.zero, glossy: false, raycastTarget: false, addShadow: true);
            _progressFillRt = UiBuilderHelper.CreateRoundedPanel(
                barTrack, "LoadingFill", Constants.MintGreen,
                new Vector2(0f, 0f), new Vector2(0.08f, 1f),
                new Vector2(5f, 5f), new Vector2(-5f, -5f), glossy: true, raycastTarget: false, addShadow: false);

            UiBuilderHelper.CreateText(
                logoRoot, "LoadingText", "Starting Engines...", 24, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.16f, 0.10f), new Vector2(0.84f, 0.15f),
                Vector2.zero, Vector2.zero);
        }

        private void AnimateStudioIntro(float u, float elapsed)
        {
            if (_studioGroup != null)
            {
                _studioGroup.alpha = Mathf.Clamp01(u * 3.5f);
            }
            if (_studioTextBlock != null)
            {
                float pop = Mathf.SmoothStep(0.84f, 1.0f, Mathf.Clamp01(u * 2.2f));
                _studioTextBlock.localScale = Vector3.one * pop;
            }
            if (_studioGlowRt != null)
            {
                float glowScale = 0.85f + 0.22f * Mathf.Sin(elapsed * 3.2f);
                _studioGlowRt.localScale = Vector3.one * glowScale;
            }
            if (_studioNameText != null)
            {
                _studioNameText.color = Color.Lerp(
                    Color.white,
                    Constants.SunshineYellow,
                    0.35f + 0.35f * Mathf.Sin(elapsed * 4.5f));
            }
            AnimateBackgroundOrbs(elapsed);
        }

        private void AnimateLogoScreen(float u, float elapsed)
        {
            if (_gameLogoRt != null)
            {
                float pulse = 1.0f + Mathf.Sin(elapsed * 4f) * 0.03f;
                _gameLogoRt.localScale = Vector3.one * pulse;
            }
            if (_progressFillRt != null)
            {
                _progressFillRt.anchorMax = new Vector2(Mathf.Lerp(0.08f, 1f, u), 1f);
                int idx = Mathf.FloorToInt(elapsed * 5f) % Constants.RainbowAccentColors.Length;
                int next = (idx + 1) % Constants.RainbowAccentColors.Length;
                float frac = (elapsed * 5f) - Mathf.Floor(elapsed * 5f);
                _progressFillRt.GetComponent<Image>().color = Color.Lerp(
                    Constants.RainbowAccentColors[idx],
                    Constants.RainbowAccentColors[next],
                    frac);
            }
            AnimateBackgroundOrbs(elapsed);
        }

        private void AnimateBackgroundOrbs(float elapsed)
        {
            if (_orbLeftRt != null)
            {
                _orbLeftRt.anchoredPosition = new Vector2(Mathf.Sin(elapsed * 0.8f) * 28f, Mathf.Cos(elapsed * 0.7f) * 22f);
            }
            if (_orbRightRt != null)
            {
                _orbRightRt.anchoredPosition = new Vector2(-Mathf.Sin(elapsed * 0.9f) * 26f, Mathf.Sin(elapsed * 0.6f) * 24f);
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
            AudioClip bgm = null,
            AudioClip star = null,
            AudioClip unlock = null)
        {
            if (ServiceLocator.TryGet<SaveManager>(out _))
            {
                if (ServiceLocator.TryGet<AudioHapticsManager>(out AudioHapticsManager existingAudio))
                {
                    existingAudio.SetExtraClips(startup, combo, coin, undo, bgm, star, unlock);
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
            audio.SetExtraClips(startup, combo, coin, undo, bgm, star, unlock);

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
