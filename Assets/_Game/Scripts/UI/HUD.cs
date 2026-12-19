using System;
using JamOut.Core;
using JamOut.Levels;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class HUD : MonoBehaviour
    {
        public event Action OnDriverProfileClicked;
        public event Action OnPauseClicked;
        public event Action OnSettingsClicked;
        public event Action OnUndoClicked;
        public event Action OnHintClicked;
        public event Action OnRestartClicked;
        public event Action OnMenuClicked;

        private RectTransform _hudRoot;
        private Image _avatarImg;
        private Text _playerNameText;
        private Text _driverLevelText;
        private Text _coinsText;
        private Text _levelDiffText;
        private Image _levelPillImg;
        private Text _timerText;
        private Image _timerPillImg;
        private Text _movesText;
        private Image _movesPillImg;
        private Text _comboText;
        private RectTransform _blockedToast;
        private Text _undoLabel;
        private Text _hintLabel;
        private RectTransform _onboardingHand;

        private Camera _cam;
        private Transform _handTarget;
        private float _comboTimer;
        private float _blockedTimer;
        private float _handPhase;
        private bool _lowTimeWarning;

        public void BuildIfNeeded(Transform canvasRoot, Camera cam)
        {
            _cam = cam;
            if (_hudRoot != null) return;

            _hudRoot = UiBuilderHelper.CreatePanel(
                canvasRoot, "GameplayHUD", new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            UiBuilderHelper.CreateRainbowBar(
                _hudRoot, "HudRainbowBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -10f), Vector2.zero);

            // Top Row 1: Driver Profile (TOP LEFT), Coins, Pause, Settings
            RectTransform row1 = UiBuilderHelper.CreatePanel(
                _hudRoot, "TopRowProfile", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(18f, -106f), new Vector2(-18f, -18f), false);

            // TOP LEFT: Driver Profile Pill -> opens separate DriverProfilePopup
            Button driverBtn = UiBuilderHelper.CreateButton(
                row1, "PlayerNameBtn", "", new Color(0.14f, 0.24f, 0.66f, 0.96f),
                Color.white, 20,
                new Vector2(0f, 0.05f), new Vector2(0.45f, 0.95f), Vector2.zero, Vector2.zero,
                () => OnDriverProfileClicked?.Invoke());
            Transform emptyLbl = driverBtn.transform.Find("Label");
            if (emptyLbl != null) Destroy(emptyLbl.gameObject);

            RectTransform avRt = UiBuilderHelper.CreateSpriteImage(
                driverBtn.transform, "HudAvatarImg", ProceduralUiArt.GetAvatarSprite(0),
                new Vector2(0.05f, 0.14f), new Vector2(0.28f, 0.86f), Vector2.zero, Vector2.zero);
            _avatarImg = avRt.GetComponent<Image>();

            _playerNameText = UiBuilderHelper.CreateText(
                driverBtn.transform, "PlayerNameText", "Driver", 22, Color.white,
                TextAnchor.LowerLeft,
                new Vector2(0.31f, 0.46f), new Vector2(0.95f, 0.90f), Vector2.zero, Vector2.zero);
            _driverLevelText = UiBuilderHelper.CreateText(
                driverBtn.transform, "HudDriverLvText", "Lv.1 • Rookie", 15, Constants.SoftCyan,
                TextAnchor.UpperLeft,
                new Vector2(0.31f, 0.10f), new Vector2(0.95f, 0.46f), Vector2.zero, Vector2.zero, false);

            // Coins Pill with Coin Icon (never a bare number!)
            RectTransform coinsBg = UiBuilderHelper.CreateRoundedPanel(
                row1, "CoinsBox", Constants.VibrantOrange,
                new Vector2(0.47f, 0.08f), new Vector2(0.71f, 0.92f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);
            UiBuilderHelper.CreateSpriteImage(
                coinsBg, "CoinIcon", ProceduralUiArt.GetIconSprite(UiIconKind.Coin),
                new Vector2(0.08f, 0.20f), new Vector2(0.38f, 0.80f), Vector2.zero, Vector2.zero, Constants.SunshineYellow);
            _coinsText = UiBuilderHelper.CreateText(
                coinsBg, "CoinsText", "0", 22, Color.white,
                TextAnchor.MiddleLeft,
                new Vector2(0.40f, 0.08f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);

            // Pause button
            UiBuilderHelper.CreateButton(
                row1, "PauseBtn", "", Constants.BrightPurple, Color.white, 24,
                new Vector2(0.73f, 0.08f), new Vector2(0.855f, 0.92f), Vector2.zero, Vector2.zero,
                () => OnPauseClicked?.Invoke(), UiIconKind.Pause);

            // Settings button (separate from Driver!)
            UiBuilderHelper.CreateButton(
                row1, "SettingsBtn", "", Constants.SoftCyan, Constants.DeepNavyInk, 24,
                new Vector2(0.875f, 0.08f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero,
                () => OnSettingsClicked?.Invoke(), UiIconKind.Gear);

            // Top Row 2: Level+Difficulty Pill, Timer Pill, Moves Pill
            RectTransform row2 = UiBuilderHelper.CreatePanel(
                _hudRoot, "TopRowGameplay", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(18f, -196f), new Vector2(-18f, -116f), false);

            // Level & Difficulty
            RectTransform lvBg = UiBuilderHelper.CreateRoundedPanel(
                row2, "LevelBox", Constants.ElectricBlue,
                new Vector2(0f, 0.05f), new Vector2(0.34f, 0.95f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);
            _levelPillImg = lvBg.GetComponent<Image>();
            _levelDiffText = UiBuilderHelper.CreateText(
                lvBg, "LevelText", "LV 1 • EASY", 21, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
            _levelDiffText.resizeTextForBestFit = true;
            _levelDiffText.resizeTextMinSize = 13;
            _levelDiffText.resizeTextMaxSize = 22;

            // Countdown Timer Pill
            RectTransform timerBg = UiBuilderHelper.CreateRoundedPanel(
                row2, "TimerBox", new Color(0.14f, 0.72f, 0.56f, 0.98f),
                new Vector2(0.36f, 0.05f), new Vector2(0.66f, 0.95f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);
            _timerPillImg = timerBg.GetComponent<Image>();
            UiBuilderHelper.CreateSpriteImage(
                timerBg, "ClockIcon", ProceduralUiArt.GetIconSprite(UiIconKind.Clock),
                new Vector2(0.08f, 0.20f), new Vector2(0.34f, 0.80f), Vector2.zero, Vector2.zero, Color.white);
            _timerText = UiBuilderHelper.CreateText(
                timerBg, "TimerText", "0:45", 24, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.34f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);

            // Remaining Moves Pill
            RectTransform movesBg = UiBuilderHelper.CreateRoundedPanel(
                row2, "MovesBox", Constants.BrightPurple,
                new Vector2(0.68f, 0.05f), new Vector2(1f, 0.95f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);
            _movesPillImg = movesBg.GetComponent<Image>();
            UiBuilderHelper.CreateSpriteImage(
                movesBg, "MovesIcon", ProceduralUiArt.GetIconSprite(UiIconKind.Moves),
                new Vector2(0.07f, 0.20f), new Vector2(0.32f, 0.80f), Vector2.zero, Vector2.zero, Constants.SunshineYellow);
            _movesText = UiBuilderHelper.CreateText(
                movesBg, "MovesText", "6 MOVES", 20, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.32f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
            _movesText.resizeTextForBestFit = true;
            _movesText.resizeTextMinSize = 13;
            _movesText.resizeTextMaxSize = 21;

            // Combo indicator
            _comboText = UiBuilderHelper.CreateText(
                _hudRoot, "ComboText", "", 48, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.78f), new Vector2(0.82f, 0.86f), Vector2.zero, Vector2.zero);
            _comboText.gameObject.SetActive(false);

            // Blocked bump notification pill
            _blockedToast = UiBuilderHelper.CreateRoundedPanel(
                _hudRoot, "BlockedToast", Constants.CoralPink,
                new Vector2(0.28f, 0.78f), new Vector2(0.72f, 0.84f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);
            UiBuilderHelper.CreateText(
                _blockedToast, "BlockedToastTxt", "PATH BLOCKED!", 24, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _blockedToast.gameObject.SetActive(false);

            // Bottom Action Bar (Undo, Hint, Retry, Cars/Skins)
            RectTransform bottomBar = UiBuilderHelper.CreatePanel(
                _hudRoot, "BottomHUD", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(18f, 34f), new Vector2(-18f, 154f), false);

            Button undoBtn = UiBuilderHelper.CreateButton(
                bottomBar, "UndoBtn", "UNDO (3)", Constants.ElectricBlue, Color.white, 21,
                new Vector2(0f, 0f), new Vector2(0.24f, 1f), Vector2.zero, new Vector2(-6f, 0f),
                () => OnUndoClicked?.Invoke(), UiIconKind.Undo);
            _undoLabel = undoBtn.GetComponentInChildren<Text>();

            Button hintBtn = UiBuilderHelper.CreateButton(
                bottomBar, "HintBtn", "HINT (2)", Constants.VibrantOrange, Color.white, 21,
                new Vector2(0.255f, 0f), new Vector2(0.495f, 1f), new Vector2(4f, 0f), new Vector2(-4f, 0f),
                () => OnHintClicked?.Invoke(), UiIconKind.Hint);
            _hintLabel = hintBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateButton(
                bottomBar, "RestartBtn", "RETRY", Constants.CoralPink, Color.white, 21,
                new Vector2(0.505f, 0f), new Vector2(0.745f, 1f), new Vector2(4f, 0f), new Vector2(-4f, 0f),
                () => OnRestartClicked?.Invoke(), UiIconKind.Retry);

            UiBuilderHelper.CreateButton(
                bottomBar, "SkinsBtn", "CARS", Constants.BrightPurple, Color.white, 21,
                new Vector2(0.76f, 0f), new Vector2(1f, 1f), new Vector2(6f, 0f), Vector2.zero,
                () => OnMenuClicked?.Invoke(), UiIconKind.Cars);

            // Onboarding indicator for Level 1 first clearable car
            _onboardingHand = UiBuilderHelper.CreateRoundedPanel(
                _hudRoot, "OnboardingHand", Constants.SunshineYellow,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-42f, -42f), new Vector2(42f, 42f),
                glossy: true, raycastTarget: false, addShadow: true);
            Outline handRim = _onboardingHand.gameObject.AddComponent<Outline>();
            handRim.effectColor = Color.white;
            handRim.effectDistance = new Vector2(3f, -3f);
            UiBuilderHelper.CreateSpriteImage(
                _onboardingHand, "TapBadge", ProceduralUiArt.GetIconSprite(UiIconKind.Play),
                new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f),
                Vector2.zero, Vector2.zero, Constants.DeepNavyInk);
            _onboardingHand.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_comboText != null && _comboText.gameObject.activeSelf)
            {
                _comboTimer -= Time.deltaTime;
                if (_comboTimer <= 0f)
                {
                    _comboText.gameObject.SetActive(false);
                }
            }

            if (_blockedToast != null && _blockedToast.gameObject.activeSelf)
            {
                _blockedTimer -= Time.deltaTime;
                if (_blockedTimer <= 0f)
                {
                    _blockedToast.gameObject.SetActive(false);
                }
            }

            if (_lowTimeWarning && _timerPillImg != null)
            {
                float flash = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
                _timerPillImg.color = Color.Lerp(Constants.CoralPink, Constants.VibrantOrange, flash);
            }

            if (_onboardingHand != null && _onboardingHand.gameObject.activeSelf && _handTarget != null && _cam != null)
            {
                _handPhase += Time.deltaTime * 4.8f;
                Vector3 screenPos = _cam.WorldToScreenPoint(_handTarget.position + Vector3.up * 0.55f);
                float bob = Mathf.Sin(_handPhase) * 16f;
                _onboardingHand.position = new Vector3(screenPos.x, screenPos.y - 34f + bob, 0f);
            }
        }

        public void SetVisible(bool visible)
        {
            if (_hudRoot != null)
            {
                _hudRoot.gameObject.SetActive(visible);
            }
        }

        public void SetLevelInfo(int levelId, bool isBoss, DifficultyTier tier)
        {
            if (_levelDiffText != null)
            {
                string diff = LevelDifficulty.GetDifficultyLabel(tier);
                _levelDiffText.text = isBoss ? $"BOSS {levelId} • {diff}" : $"LV {levelId} • {diff}";
            }
            if (_levelPillImg != null)
            {
                _levelPillImg.color = isBoss ? Constants.CoralPink
                    : tier == DifficultyTier.Easy ? Constants.MintGreen
                    : tier == DifficultyTier.Medium ? Constants.ElectricBlue
                    : tier == DifficultyTier.Hard ? Constants.BrightPurple
                    : Constants.VibrantOrange;
            }
        }

        public void SetDriverProfile(SaveManager save)
        {
            if (save == null) return;
            if (_avatarImg != null) _avatarImg.sprite = ProceduralUiArt.GetAvatarSprite(save.Data.driverAvatarId);
            if (_playerNameText != null) _playerNameText.text = save.PlayerName;
            if (_driverLevelText != null) _driverLevelText.text = $"Lv.{save.GetDriverLevel()} • {save.GetDriverRankTitle()}";
        }

        public void SetCoins(int coins)
        {
            if (_coinsText != null) _coinsText.text = coins.ToString();
        }

        public void SetTimer(float secondsLeft)
        {
            float clamped = Mathf.Max(0f, secondsLeft);
            int totalSec = Mathf.CeilToInt(clamped);
            int mins = totalSec / 60;
            int secs = totalSec % 60;

            if (_timerText != null)
            {
                _timerText.text = mins > 0 ? $"{mins}:{secs:00}" : $"{secs}s";
            }

            _lowTimeWarning = clamped > 0f && clamped <= 10f;
            if (!_lowTimeWarning && _timerPillImg != null)
            {
                _timerPillImg.color = clamped <= 18f
                    ? Constants.VibrantOrange
                    : new Color(0.14f, 0.72f, 0.56f, 0.98f);
            }
        }

        public void SetMoves(int movesRemaining)
        {
            int safe = Mathf.Max(0, movesRemaining);
            if (_movesText != null)
            {
                _movesText.text = safe == 1 ? "1 MOVE" : $"{safe} MOVES";
            }
            if (_movesPillImg != null)
            {
                _movesPillImg.color = safe <= 1
                    ? Constants.CoralPink
                    : safe <= 2
                    ? Constants.VibrantOrange
                    : Constants.BrightPurple;
            }
        }

        public void SetPowerupCounts(int undosLeft, int hintsLeft)
        {
            if (_undoLabel != null)
            {
                _undoLabel.text = undosLeft > 0 ? $"UNDO ({undosLeft})" : "UNDO (AD)";
            }
            if (_hintLabel != null)
            {
                _hintLabel.text = hintsLeft > 0 ? $"HINT ({hintsLeft})" : "HINT (AD)";
            }
        }

        public void ShowCombo(int combo)
        {
            if (_comboText == null || combo < 2) return;
            _comboText.text = $"COMBO x{combo}!";
            _comboText.gameObject.SetActive(true);
            _comboTimer = 1.0f;
        }

        public void ShowBlockedFeedback()
        {
            if (_blockedToast == null) return;
            _blockedToast.gameObject.SetActive(true);
            _blockedTimer = 0.75f;
        }

        public void ShowOnboardingHand(Transform worldTarget)
        {
            _handTarget = worldTarget;
            if (_onboardingHand != null)
            {
                _onboardingHand.gameObject.SetActive(worldTarget != null);
            }
        }
    }
}
