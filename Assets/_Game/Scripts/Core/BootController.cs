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
        private RectTransform _studioBadgeRt;
        private RectTransform _studioGlowRt;
        private RectTransform _orbLeftRt;
        private RectTransform _orbRightRt;
        private RectTransform _sunburstRt;
        private RectTransform _gameLogoRt;
        private RectTransform _progressFillRt;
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

            // Phase 1: "Made with Unity"-inspired pop-out 3D badge for "A Game by Zoomify Studios" (actual UI text only!)
            float studioDur = Constants.BootStudioDurationSeconds;
            float t = 0f;
            while (t < studioDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / studioDur);
                AnimateStudioBadge(u, t);
                yield return null;
            }

            // Smooth pop-exit / crossfade into original-color Turbo Jam 3D Logo
            float fadeDur = 0.28f;
            float ft = 0f;
            while (ft < fadeDur)
            {
                ft += Time.unscaledDeltaTime;
                float fu = Mathf.Clamp01(ft / fadeDur);
                if (_studioGroup != null) _studioGroup.alpha = 1f - fu;
                if (_studioBadgeRt != null) _studioBadgeRt.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.16f, fu);
                if (_logoGroup != null) _logoGroup.alpha = fu;
                if (_gameLogoRt != null)
                {
                    float pop = Mathf.SmoothStep(0.55f, 1.06f, fu);
                    _gameLogoRt.localScale = Vector3.one * pop;
                }
                yield return null;
            }
            if (_studioGroup != null) _studioGroup.alpha = 0f;
            if (_logoGroup != null) _logoGroup.alpha = 1f;

            // Phase 2: Original unmodified Turbo Jam 3D logo with rotating sunburst lighting & loading pill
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

            UiBuilderHelper.CreateGradientBackdrop(
                canvas.transform, "StudioBackdrop",
                new Color(0.24f, 0.14f, 0.56f, 1f), new Color(0.07f, 0.09f, 0.25f, 1f),
                Vector2.zero, Vector2.one);

            _orbLeftRt = UiBuilderHelper.CreateSpriteImage(
                canvas.transform, "GlowOrbL", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(-0.12f, 0.58f), new Vector2(0.55f, 0.96f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.86f, 0.98f, 0.24f));
            _orbRightRt = UiBuilderHelper.CreateSpriteImage(
                canvas.transform, "GlowOrbR", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(0.45f, 0.08f), new Vector2(1.12f, 0.46f),
                Vector2.zero, Vector2.zero, new Color(1.00f, 0.36f, 0.54f, 0.20f));

            // Phase 1: Premium 3D Pop-out UI Badge ("A Game by Zoomify Studios" - pure UI text, ZERO studio images)
            RectTransform studioRoot = UiBuilderHelper.CreatePanel(
                canvas.transform, "StudioIntroStage", new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            _studioGroup = studioRoot.gameObject.AddComponent<CanvasGroup>();

            _studioGlowRt = UiBuilderHelper.CreateSpriteImage(
                studioRoot, "StudioSpotlight", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.68f),
                Vector2.zero, Vector2.zero, new Color(1.00f, 0.82f, 0.20f, 0.35f));

            // 3D beveled gold-trimmed dark obsidian badge
            _studioBadgeRt = UiBuilderHelper.CreateBorderedCard(
                studioRoot, "StudioBadge3D", Constants.SunshineYellow, new Color(0.09f, 0.11f, 0.28f, 0.98f),
                new Vector2(0.11f, 0.41f), new Vector2(0.89f, 0.59f), 10f);

            UiBuilderHelper.CreateRainbowBar(
                _studioBadgeRt, "BadgeAccentBar",
                new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.925f),
                Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                _studioBadgeRt, "CreatedByText", Constants.StudioBannerLine, 28, Constants.SoftCyan,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.84f),
                Vector2.zero, Vector2.zero, false);

            _studioNameText = UiBuilderHelper.CreateText(
                _studioBadgeRt, "ZoomifyStudiosTitle", Constants.StudioNameLine, 54, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.56f),
                Vector2.zero, Vector2.zero);
            _studioNameText.resizeTextForBestFit = true;
            _studioNameText.resizeTextMinSize = 30;
            _studioNameText.resizeTextMaxSize = 58;

            // Phase 2: Unmodified Original-Color Turbo Jam Logo with animated sunburst behind (zero tint/filter on logo!)
            RectTransform logoRoot = UiBuilderHelper.CreatePanel(
                canvas.transform, "GameLogoStage", new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            _logoGroup = logoRoot.gameObject.AddComponent<CanvasGroup>();
            _logoGroup.alpha = 0f;

            _sunburstRt = UiBuilderHelper.CreateSpriteImage(
                logoRoot, "LogoSunburst", ProceduralUiArt.GetSunburstSprite(),
                new Vector2(-0.08f, 0.25f), new Vector2(1.08f, 0.87f),
                Vector2.zero, Vector2.zero, new Color(1.00f, 0.90f, 0.40f, 0.36f));

            Sprite gameLogoSprite = Resources.Load<Sprite>("Art/TurboJam_Logo");
            if (gameLogoSprite != null)
            {
                // Color.white preserves 100% EXACT original TurboJam_Logo colours!
                _gameLogoRt = UiBuilderHelper.CreateSpriteImage(
                    logoRoot, "TurboJamLogoSplash", gameLogoSprite,
                    new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.78f),
                    Vector2.zero, Vector2.zero, Color.white);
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
                logoRoot, "StudioTagSmall", Constants.StudioFullCredit, 22, new Color(0.88f, 0.95f, 1f, 0.92f),
                TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.245f), new Vector2(0.90f, 0.305f),
                Vector2.zero, Vector2.zero);

            RectTransform barTrack = UiBuilderHelper.CreatePillPanel(
                logoRoot, "LoadingTrack", new Color(0.09f, 0.13f, 0.34f, 0.96f),
                new Vector2(0.15f, 0.16f), new Vector2(0.85f, 0.205f),
                Vector2.zero, Vector2.zero, false);
            _progressFillRt = UiBuilderHelper.CreatePillPanel(
                barTrack, "LoadingFill", Constants.MintGreen,
                new Vector2(0f, 0f), new Vector2(0.10f, 1f),
                new Vector2(6f, 5f), new Vector2(-6f, -5f), false);

            UiBuilderHelper.CreateText(
                logoRoot, "LoadingText", "Warming up engines...", 24, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.095f), new Vector2(0.85f, 0.15f),
                Vector2.zero, Vector2.zero);
        }

        private void AnimateStudioBadge(float u, float elapsed)
        {
            if (_studioGroup != null)
            {
                _studioGroup.alpha = Mathf.Clamp01(u * 4.0f);
            }
            if (_studioBadgeRt != null)
            {
                // Pop-out elastic overshoot entrance (0 -> 0.45s) then gentle floating hold
                float intro = Mathf.Clamp01(elapsed / 0.45f);
                float overshoot = 1f - Mathf.Pow(1f - intro, 3f) + Mathf.Sin(intro * Mathf.PI) * 0.12f;
                float hold = elapsed > 0.45f ? 1f + Mathf.Sin((elapsed - 0.45f) * 3.5f) * 0.015f : overshoot;
                _studioBadgeRt.localScale = Vector3.one * hold;
            }
            if (_studioGlowRt != null)
            {
                _studioGlowRt.localScale = Vector3.one * (0.90f + 0.18f * Mathf.Sin(elapsed * 3.8f));
            }
            if (_studioNameText != null)
            {
                _studioNameText.color = Color.Lerp(
                    Color.white,
                    Constants.SunshineYellow,
                    0.25f + 0.25f * Mathf.Sin(elapsed * 4.2f));
            }
            AnimateBackgroundOrbs(elapsed);
        }

        private void AnimateLogoScreen(float u, float elapsed)
        {
            if (_sunburstRt != null)
            {
                _sunburstRt.Rotate(0f, 0f, -Time.unscaledDeltaTime * 22f);
            }
            if (_gameLogoRt != null)
            {
                float settle = Mathf.Lerp(1.06f, 1.0f, Mathf.Clamp01(elapsed / 0.22f));
                float pulse = settle + Mathf.Sin(elapsed * 4.0f) * 0.024f;
                _gameLogoRt.localScale = Vector3.one * pulse;
            }
            if (_progressFillRt != null)
            {
                _progressFillRt.anchorMax = new Vector2(Mathf.Lerp(0.10f, 1f, u), 1f);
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
