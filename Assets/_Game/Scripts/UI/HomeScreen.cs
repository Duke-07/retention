using System;
using JamOut.Core;
using JamOut.Levels;
using JamOut.Meta;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class HomeScreen : MonoBehaviour
    {
        public event Action OnPlayClicked;
        public event Action OnLevelSelectClicked;
        public event Action OnGarageClicked;
        public event Action OnDriverProfileClicked;
        public event Action OnSettingsClicked;
        public event Action OnDailyClaimed;

        private RectTransform _root;
        private Image _avatarImg;
        private Text _driverNameText;
        private Text _driverLevelText;
        private Text _coinsText;
        private Text _starsTotalText;
        private Text _worldBannerText;
        private Text _playBtnLabel;
        private Text _dailyBtnLabel;
        private Button _dailyBtn;
        private RectTransform _logoRt;

        private SaveManager _save;
        private CoinsManager _coins;
        private DailyReward _daily;
        private AudioHapticsManager _audio;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void BuildIfNeeded(
            Transform canvasRoot,
            SaveManager save,
            CoinsManager coins,
            DailyReward daily,
            AudioHapticsManager audio)
        {
            _save = save;
            _coins = coins;
            _daily = daily;
            _audio = audio;

            if (_root != null) return;

            _root = UiBuilderHelper.CreateGradientBackdrop(
                canvasRoot, "HomeScreen",
                Constants.BrightPurple, Constants.ElectricBlue,
                Vector2.zero, Vector2.one);

            UiBuilderHelper.CreateRainbowBar(
                _root, "HomeRainbowTop",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -12f), Vector2.zero);

            // Top bar container
            RectTransform topBar = UiBuilderHelper.CreatePanel(
                _root, "HomeTopBar", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -138f), new Vector2(-20f, -22f), false);

            // TOP LEFT: Driver Profile Pill (separate from Settings!)
            Button driverBtn = UiBuilderHelper.CreateButton(
                topBar, "HomeDriverBtn", "", new Color(0.14f, 0.24f, 0.64f, 0.96f),
                Color.white, 22,
                new Vector2(0f, 0.05f), new Vector2(0.49f, 0.95f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    OnDriverProfileClicked?.Invoke();
                });
            // Remove empty centered label from Driver button
            Transform oldLabel = driverBtn.transform.Find("Label");
            if (oldLabel != null) Destroy(oldLabel.gameObject);

            RectTransform avRt = UiBuilderHelper.CreateSpriteImage(
                driverBtn.transform, "DriverAvatarIcon", ProceduralUiArt.GetAvatarSprite(0),
                new Vector2(0.04f, 0.14f), new Vector2(0.28f, 0.86f), Vector2.zero, Vector2.zero);
            _avatarImg = avRt.GetComponent<Image>();

            _driverNameText = UiBuilderHelper.CreateText(
                driverBtn.transform, "DriverNameText", "Driver", 24, Color.white,
                TextAnchor.LowerLeft,
                new Vector2(0.30f, 0.48f), new Vector2(0.95f, 0.90f), Vector2.zero, Vector2.zero);
            _driverLevelText = UiBuilderHelper.CreateText(
                driverBtn.transform, "DriverLevelText", "Lv.1 • Rookie", 17, Constants.SoftCyan,
                TextAnchor.UpperLeft,
                new Vector2(0.30f, 0.10f), new Vector2(0.95f, 0.48f), Vector2.zero, Vector2.zero, false);

            // Coin badge (top-center-right) using bespoke 3D Golden Coin (Color.white preserves metallic gold!)
            RectTransform coinsPill = UiBuilderHelper.CreatePillPanel(
                topBar, "HomeCoinsPill", new Color(0.10f, 0.16f, 0.36f, 0.94f),
                new Vector2(0.51f, 0.08f), new Vector2(0.81f, 0.92f), Vector2.zero, Vector2.zero, false);
            UiBuilderHelper.CreateSpriteImage(
                coinsPill, "CoinIcon", ProceduralUiArt.GetGoldenCoinSprite(),
                new Vector2(0.05f, 0.08f), new Vector2(0.40f, 0.92f), Vector2.zero, Vector2.zero, Color.white);
            _coinsText = UiBuilderHelper.CreateText(
                coinsPill, "HomeCoinsText", "0", 24, Constants.SunshineYellow,
                TextAnchor.MiddleLeft,
                new Vector2(0.42f, 0.10f), new Vector2(0.94f, 0.90f), Vector2.zero, Vector2.zero);

            // TOP RIGHT: Circular 3D Settings Gear button (separate!)
            UiBuilderHelper.CreateCircleIconButton(
                topBar, "HomeSettingsBtn", Constants.SoftCyan, Constants.DeepNavyInk, UiIconKind.Gear,
                new Vector2(0.83f, 0.02f), new Vector2(1.00f, 0.98f),
                () =>
                {
                    _audio?.PlayButton();
                    OnSettingsClicked?.Invoke();
                });

            // Center hero unmodified original-color Turbo Jam 3D logo + subtle sunburst
            UiBuilderHelper.CreateSpriteImage(
                _root, "HomeLogoGlow", ProceduralUiArt.GetSunburstSprite(),
                new Vector2(0.00f, 0.52f), new Vector2(1.00f, 0.93f),
                Vector2.zero, Vector2.zero, new Color(1f, 0.90f, 0.42f, 0.28f));

            Sprite logoSprite = Resources.Load<Sprite>("Art/TurboJam_Logo");
            if (logoSprite != null)
            {
                _logoRt = UiBuilderHelper.CreateSpriteImage(
                    _root, "HomeGameLogo", logoSprite,
                    new Vector2(0.10f, 0.56f), new Vector2(0.90f, 0.87f),
                    Vector2.zero, Vector2.zero, Color.white);
            }
            else
            {
                _logoRt = UiBuilderHelper.CreateBorderedCard(
                    _root, "HomeGameLogo", Color.white, Constants.BrightPurple,
                    new Vector2(0.16f, 0.62f), new Vector2(0.84f, 0.80f), 8f);
                UiBuilderHelper.CreateText(
                    _logoRt, "HomeTitleText", "TURBO JAM", 56, Constants.SunshineYellow,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            // World & Progress Card
            RectTransform stageCard = UiBuilderHelper.CreateBorderedCard(
                _root, "HomeStageCard", Color.white, new Color(0.16f, 0.25f, 0.64f, 0.95f),
                new Vector2(0.08f, 0.39f), new Vector2(0.92f, 0.54f), 6f);

            UiBuilderHelper.CreateSpriteImage(
                stageCard, "StarIcon", ProceduralUiArt.GetIconSprite(UiIconKind.StarFilled),
                new Vector2(0.05f, 0.52f), new Vector2(0.16f, 0.88f), Vector2.zero, Vector2.zero, Constants.SunshineYellow);

            _starsTotalText = UiBuilderHelper.CreateText(
                stageCard, "HomeStarsText", "0 / 600 Stars", 26, Constants.SunshineYellow,
                TextAnchor.MiddleLeft,
                new Vector2(0.17f, 0.52f), new Vector2(0.94f, 0.88f), Vector2.zero, Vector2.zero);

            _worldBannerText = UiBuilderHelper.CreateText(
                stageCard, "HomeWorldBanner", "WORLD 1 • SUNNY SUBURBS • EASY", 22, new Color(0.88f, 0.96f, 1f, 1f),
                TextAnchor.MiddleLeft,
                new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.50f), Vector2.zero, Vector2.zero, false);

            // Giant Bouncy PLAY button
            Button playBtn = UiBuilderHelper.CreateButton(
                _root, "PlayNowBtn", "PLAY LEVEL 1", Constants.MintGreen, Color.white, 38,
                new Vector2(0.10f, 0.25f), new Vector2(0.90f, 0.36f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    OnPlayClicked?.Invoke();
                },
                UiIconKind.Play);
            _playBtnLabel = playBtn.GetComponentInChildren<Text>();

            // Row of Levels & Garage buttons
            UiBuilderHelper.CreateButton(
                _root, "HomeLevelsBtn", "LEVELS", Constants.ElectricBlue, Color.white, 28,
                new Vector2(0.08f, 0.14f), new Vector2(0.48f, 0.23f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    OnLevelSelectClicked?.Invoke();
                },
                UiIconKind.Trophy);

            UiBuilderHelper.CreateButton(
                _root, "HomeGarageBtn", "CARS & SKINS", Constants.BrightPurple, Color.white, 26,
                new Vector2(0.52f, 0.14f), new Vector2(0.92f, 0.23f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    OnGarageClicked?.Invoke();
                },
                UiIconKind.Cars);

            // Daily reward pill bar
            _dailyBtn = UiBuilderHelper.CreateButton(
                _root, "HomeDailyBtn", "CLAIM DAILY GIFT!", Constants.CoralPink, Color.white, 24,
                new Vector2(0.14f, 0.055f), new Vector2(0.86f, 0.12f), Vector2.zero, Vector2.zero,
                () =>
                {
                    int gained = _daily != null ? _daily.TryClaim() : 0;
                    if (gained > 0)
                    {
                        _audio?.PlayCoin();
                        Refresh();
                        OnDailyClaimed?.Invoke();
                    }
                    else
                    {
                        _audio?.PlayButton();
                    }
                },
                UiIconKind.Coin);
            _dailyBtnLabel = _dailyBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateText(
                _root, "HomeStudioFooter", Constants.StudioFullCredit, 19, new Color(0.88f, 0.94f, 1f, 0.78f),
                TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.01f), new Vector2(0.90f, 0.048f), Vector2.zero, Vector2.zero, false);

            _root.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && _logoRt != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 2.5f) * 0.025f;
                _logoRt.localScale = Vector3.one * s;
            }
        }

        public void Show()
        {
            Refresh();
            _root?.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (_save == null) return;

            if (_avatarImg != null) _avatarImg.sprite = ProceduralUiArt.GetAvatarSprite(_save.Data.driverAvatarId);
            if (_driverNameText != null) _driverNameText.text = _save.PlayerName;
            if (_driverLevelText != null) _driverLevelText.text = $"Lv.{_save.GetDriverLevel()} • {_save.GetDriverRankTitle()}";
            if (_coinsText != null && _coins != null) _coinsText.text = _coins.Balance.ToString();

            int totalStars = _save.GetTotalStars();
            int lv = Mathf.Clamp(_save.Data.currentLevel, 1, Constants.StarterLevelCount);
            if (_starsTotalText != null) _starsTotalText.text = $"{totalStars} / {Constants.StarterLevelCount * 3} Stars";

            WorldTheme w = LevelDifficulty.GetWorldForLevel(lv);
            DifficultyTier tier = LevelDifficulty.GetDifficultyTier(lv, lv % 10 == 0);
            if (_worldBannerText != null)
            {
                _worldBannerText.text = $"WORLD {(int)w + 1} • {LevelDifficulty.GetWorldName(w).ToUpperInvariant()} • {LevelDifficulty.GetDifficultyLabel(tier)}";
            }
            if (_playBtnLabel != null) _playBtnLabel.text = $"PLAY LEVEL {lv}";

            if (_daily != null && _dailyBtnLabel != null && _dailyBtn != null)
            {
                bool canClaim = _daily.CanClaimToday();
                _dailyBtnLabel.text = canClaim
                    ? $"DAY {_daily.CurrentStreakDay + 1} GIFT: +{_daily.NextRewardAmount} COINS!"
                    : $"DAILY GIFT CLAIMED (DAY {_daily.CurrentStreakDay}/7)";
                _dailyBtn.interactable = canClaim;
            }
        }
    }
}
