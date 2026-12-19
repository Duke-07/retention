using System;
using System.Collections;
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
        private RectTransform _coinsPillRt;
        private Text _coinsText;
        private Text _levelDiffText;
        private Image _levelPillImg;
        private Text _timerText;
        private Image _timerPillImg;
        private Text _movesText;
        private Image _movesPillImg;
        private RectTransform _movesPillRt;
        private Text _comboText;
        private RectTransform _blockedToast;
        private RectTransform _infoToast;
        private Text _infoToastText;
        private RectTransform _niceBadgeRt;
        private Text _niceBadgeText;
        private Text _undoLabel;
        private Text _hintLabel;
        private RectTransform _onboardingHand;

        private Camera _cam;
        private Transform _handTarget;
        private float _comboTimer;
        private float _blockedTimer;
        private float _infoTimer;
        private float _niceTimer;
        private float _handPhase;
        private bool _lowTimeWarning;

        private static readonly string[] ExitWords = { "WOW!", "NICE!", "ZOOM!", "GREAT!" };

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

            // Top Row 1: Driver Pill (left), 3D Golden Coin Pill (center), Circular Pause & Settings buttons (right)
            RectTransform row1 = UiBuilderHelper.CreatePanel(
                _hudRoot, "TopRowProfile", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -108f), new Vector2(-16f, -18f), false);

            // TOP LEFT: Driver Profile Pill -> separate DriverProfilePopup
            Button driverBtn = UiBuilderHelper.CreateButton(
                row1, "PlayerNameBtn", "", new Color(0.14f, 0.24f, 0.66f, 0.96f),
                Color.white, 20,
                new Vector2(0f, 0.04f), new Vector2(0.45f, 0.96f), Vector2.zero, Vector2.zero,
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

            // Bespoke 3D Golden Coin Pill (Color.white preserves metallic gold shading!)
            _coinsPillRt = UiBuilderHelper.CreatePillPanel(
                row1, "CoinsBox", new Color(0.10f, 0.16f, 0.36f, 0.94f),
                new Vector2(0.47f, 0.08f), new Vector2(0.715f, 0.92f), Vector2.zero, Vector2.zero, false);
            UiBuilderHelper.CreateSpriteImage(
                _coinsPillRt, "CoinIcon", ProceduralUiArt.GetGoldenCoinSprite(),
                new Vector2(0.04f, 0.08f), new Vector2(0.40f, 0.92f), Vector2.zero, Vector2.zero, Color.white);
            _coinsText = UiBuilderHelper.CreateText(
                _coinsPillRt, "CoinsText", "0", 24, Constants.SunshineYellow,
                TextAnchor.MiddleLeft,
                new Vector2(0.42f, 0.08f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);

            // Circular 3D Pause & Settings buttons (varied shape matching reference images!)
            UiBuilderHelper.CreateCircleIconButton(
                row1, "PauseBtn", Constants.CoralPink, Color.white, UiIconKind.Pause,
                new Vector2(0.735f, 0.02f), new Vector2(0.86f, 0.98f),
                () => OnPauseClicked?.Invoke());

            UiBuilderHelper.CreateCircleIconButton(
                row1, "SettingsBtn", Constants.SoftCyan, Constants.DeepNavyInk, UiIconKind.Gear,
                new Vector2(0.875f, 0.02f), new Vector2(1.00f, 0.98f),
                () => OnSettingsClicked?.Invoke());

            // Top Row 2: Level+Difficulty Pill, Timer Pill, Prominent Moves Pill
            RectTransform row2 = UiBuilderHelper.CreatePanel(
                _hudRoot, "TopRowGameplay", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -196f), new Vector2(-16f, -116f), false);

            RectTransform lvBg = UiBuilderHelper.CreatePillPanel(
                row2, "LevelBox", Constants.ElectricBlue,
                new Vector2(0f, 0.06f), new Vector2(0.34f, 0.94f), Vector2.zero, Vector2.zero, false);
            _levelPillImg = lvBg.GetComponent<Image>();
            _levelDiffText = UiBuilderHelper.CreateText(
                lvBg, "LevelText", "LV 1 • EASY", 20, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);
            _levelDiffText.resizeTextForBestFit = true;
            _levelDiffText.resizeTextMinSize = 13;
            _levelDiffText.resizeTextMaxSize = 22;

            RectTransform timerBg = UiBuilderHelper.CreatePillPanel(
                row2, "TimerBox", new Color(0.14f, 0.72f, 0.56f, 0.98f),
                new Vector2(0.355f, 0.06f), new Vector2(0.655f, 0.94f), Vector2.zero, Vector2.zero, false);
            _timerPillImg = timerBg.GetComponent<Image>();
            UiBuilderHelper.CreateSpriteImage(
                timerBg, "ClockIcon", ProceduralUiArt.GetIconSprite(UiIconKind.Clock),
                new Vector2(0.08f, 0.20f), new Vector2(0.33f, 0.80f), Vector2.zero, Vector2.zero, Color.white);
            _timerText = UiBuilderHelper.CreateText(
                timerBg, "TimerText", "0:45", 24, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.33f, 0.05f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);

            _movesPillRt = UiBuilderHelper.CreatePillPanel(
                row2, "MovesBox", Constants.BrightPurple,
                new Vector2(0.67f, 0.02f), new Vector2(1.00f, 0.98f), Vector2.zero, Vector2.zero, false);
            _movesPillImg = _movesPillRt.GetComponent<Image>();
            UiBuilderHelper.CreateSpriteImage(
                _movesPillRt, "MovesIcon", ProceduralUiArt.GetIconSprite(UiIconKind.Moves),
                new Vector2(0.07f, 0.20f), new Vector2(0.31f, 0.80f), Vector2.zero, Vector2.zero, Constants.SunshineYellow);
            _movesText = UiBuilderHelper.CreateText(
                _movesPillRt, "MovesText", "6 MOVES", 21, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.31f, 0.05f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);
            _movesText.resizeTextForBestFit = true;
            _movesText.resizeTextMinSize = 13;
            _movesText.resizeTextMaxSize = 22;

            // Floating Feedback Badges
            _comboText = UiBuilderHelper.CreateText(
                _hudRoot, "ComboText", "", 48, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.16f, 0.78f), new Vector2(0.84f, 0.86f), Vector2.zero, Vector2.zero);
            _comboText.gameObject.SetActive(false);

            _blockedToast = UiBuilderHelper.CreatePillPanel(
                _hudRoot, "BlockedToast", Constants.CoralPink,
                new Vector2(0.24f, 0.77f), new Vector2(0.76f, 0.835f), Vector2.zero, Vector2.zero, false);
            UiBuilderHelper.CreateText(
                _blockedToast, "BlockedToastTxt", "BLOCKED! -1 MOVE", 24, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _blockedToast.gameObject.SetActive(false);

            _infoToast = UiBuilderHelper.CreatePillPanel(
                _hudRoot, "InfoToast", new Color(0.14f, 0.20f, 0.56f, 0.96f),
                new Vector2(0.26f, 0.17f), new Vector2(0.74f, 0.23f), Vector2.zero, Vector2.zero, false);
            _infoToastText = UiBuilderHelper.CreateText(
                _infoToast, "InfoToastTxt", "", 22, Constants.SunshineYellow,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _infoToast.gameObject.SetActive(false);

            // Comic "WOW!" / "NICE!" pop badge near exited car
            _niceBadgeRt = UiBuilderHelper.CreatePillPanel(
                _hudRoot, "NiceExitBadge", Constants.SunshineYellow,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-78f, -32f), new Vector2(78f, 32f), false);
            _niceBadgeText = UiBuilderHelper.CreateText(
                _niceBadgeRt, "NiceTxt", "WOW!", 28, Constants.DeepNavyInk,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            _niceBadgeRt.gameObject.SetActive(false);

            // Bottom Action Dock: varied sizes & shapes by importance!
            RectTransform bottomBar = UiBuilderHelper.CreatePanel(
                _hudRoot, "BottomHUD", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(16f, 30f), new Vector2(-16f, 162f), false);

            // Compact Undo
            Button undoBtn = UiBuilderHelper.CreateButton(
                bottomBar, "UndoBtn", "UNDO (3)", Constants.ElectricBlue, Color.white, 20,
                new Vector2(0.00f, 0.04f), new Vector2(0.24f, 0.84f), Vector2.zero, new Vector2(-4f, 0f),
                () => OnUndoClicked?.Invoke(), UiIconKind.Undo);
            _undoLabel = undoBtn.GetComponentInChildren<Text>();

            // Highlighted Taller Golden Hint Button (coin-purchaseable when free hints used!)
            Button hintBtn = UiBuilderHelper.CreateButton(
                bottomBar, "HintBtn", "HINT (2)", Constants.VibrantOrange, Color.white, 22,
                new Vector2(0.255f, 0.02f), new Vector2(0.545f, 1.00f), Vector2.zero, Vector2.zero,
                () => OnHintClicked?.Invoke(), UiIconKind.Hint);
            _hintLabel = hintBtn.GetComponentInChildren<Text>();

            // Compact Retry
            UiBuilderHelper.CreateButton(
                bottomBar, "RestartBtn", "RETRY", Constants.CoralPink, Color.white, 20,
                new Vector2(0.56f, 0.04f), new Vector2(0.77f, 0.84f), Vector2.zero, Vector2.zero,
                () => OnRestartClicked?.Invoke(), UiIconKind.Retry);

            // Cars / Skins Garage
            UiBuilderHelper.CreateButton(
                bottomBar, "SkinsBtn", "CARS", Constants.BrightPurple, Color.white, 20,
                new Vector2(0.785f, 0.04f), new Vector2(1.00f, 0.84f), Vector2.zero, Vector2.zero,
                () => OnMenuClicked?.Invoke(), UiIconKind.Cars);

            // Onboarding indicator for Level 1 first clearable car
            _onboardingHand = UiBuilderHelper.CreatePanel(
                _hudRoot, "OnboardingHand", Constants.SunshineYellow,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-42f, -42f), new Vector2(42f, 42f), false);
            Image hImg = _onboardingHand.GetComponent<Image>();
            hImg.sprite = ProceduralUiArt.GetCircleSprite();
            UiBuilderHelper.CreateSpriteImage(
                _onboardingHand, "TapBadge", ProceduralUiArt.GetIconSprite(UiIconKind.Play),
                new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f),
                Vector2.zero, Vector2.zero, Constants.DeepNavyInk);
            _onboardingHand.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_comboText != null && _comboText.gameObject.activeSelf)
            {
                _comboTimer -= Time.deltaTime;
                if (_comboTimer <= 0f) _comboText.gameObject.SetActive(false);
            }

            if (_blockedToast != null && _blockedToast.gameObject.activeSelf)
            {
                _blockedTimer -= Time.deltaTime;
                if (_blockedTimer <= 0f) _blockedToast.gameObject.SetActive(false);
            }

            if (_infoToast != null && _infoToast.gameObject.activeSelf)
            {
                _infoTimer -= Time.unscaledDeltaTime;
                if (_infoTimer <= 0f) _infoToast.gameObject.SetActive(false);
            }

            if (_niceBadgeRt != null && _niceBadgeRt.gameObject.activeSelf)
            {
                _niceTimer -= Time.deltaTime;
                _niceBadgeRt.position += new Vector3(0f, 70f * Time.deltaTime, 0f);
                if (_niceTimer <= 0f) _niceBadgeRt.gameObject.SetActive(false);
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
            if (_hudRoot != null) _hudRoot.gameObject.SetActive(visible);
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
            if (_timerText != null) _timerText.text = mins > 0 ? $"{mins}:{secs:00}" : $"{secs}s";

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
            if (_movesText != null) _movesText.text = safe == 1 ? "1 MOVE" : $"{safe} MOVES";
            if (_movesPillImg != null)
            {
                _movesPillImg.color = safe <= 1 ? Constants.CoralPink
                    : safe <= 3 ? Constants.VibrantOrange
                    : Constants.BrightPurple;
            }
            if (_movesPillRt != null && gameObject.activeInHierarchy)
            {
                StartCoroutine(PulseRect(_movesPillRt, 1.15f, 0.16f));
            }
        }

        public void SetPowerupCounts(int undosLeft, int hintsLeft)
        {
            if (_undoLabel != null)
            {
                _undoLabel.text = undosLeft > 0 ? $"UNDO ({undosLeft})" : $"UNDO ({Constants.UndoCoinCost}c)";
            }
            if (_hintLabel != null)
            {
                _hintLabel.text = hintsLeft > 0 ? $"HINT ({hintsLeft})" : $"HINT ({Constants.HintCoinCost}c)";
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
            _blockedTimer = 0.80f;
        }

        public void ShowInfoToast(string msg)
        {
            if (_infoToast == null || _infoToastText == null) return;
            _infoToastText.text = msg;
            _infoToast.gameObject.SetActive(true);
            _infoTimer = 1.25f;
        }

        public void ShowNiceExitPopup(Vector3 worldPos)
        {
            if (_niceBadgeRt == null || _cam == null) return;
            Vector3 sp = _cam.WorldToScreenPoint(worldPos + Vector3.up * 0.9f);
            _niceBadgeText.text = ExitWords[UnityEngine.Random.Range(0, ExitWords.Length)];
            _niceBadgeRt.position = new Vector3(Mathf.Clamp(sp.x, 120f, Screen.width - 120f), Mathf.Clamp(sp.y, 260f, Screen.height - 260f), 0f);
            _niceBadgeRt.gameObject.SetActive(true);
            _niceTimer = 0.58f;
        }

        public void PlayCoinCollectBurst()
        {
            if (_hudRoot == null || _coinsPillRt == null || !gameObject.activeInHierarchy) return;
            StartCoroutine(CoinBurstRoutine());
        }

        private IEnumerator CoinBurstRoutine()
        {
            Vector3 targetPos = _coinsPillRt.position;
            Vector3 originPos = new Vector3(Screen.width * 0.5f, Screen.height * 0.48f, 0f);
            for (int i = 0; i < 6; i++)
            {
                RectTransform coin = UiBuilderHelper.CreateSpriteImage(
                    _hudRoot, $"FlyingCoin_{i}", ProceduralUiArt.GetGoldenCoinSprite(),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-24f, -24f), new Vector2(24f, 24f), Color.white);
                coin.position = originPos + new Vector3(UnityEngine.Random.Range(-70f, 70f), UnityEngine.Random.Range(-50f, 50f), 0f);
                StartCoroutine(FlySingleCoin(coin, targetPos, 0.45f + i * 0.06f));
            }
            yield return new WaitForSecondsRealtime(0.45f);
            yield return PulseRect(_coinsPillRt, 1.20f, 0.22f);
        }

        private static IEnumerator FlySingleCoin(RectTransform coin, Vector3 targetPos, float duration)
        {
            Vector3 start = coin.position;
            float t = 0f;
            while (t < duration && coin != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float ease = u * u;
                Vector3 arc = Vector3.up * (Mathf.Sin(u * Mathf.PI) * 90f);
                coin.position = Vector3.Lerp(start, targetPos, ease) + arc;
                coin.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.65f, u);
                yield return null;
            }
            if (coin != null) Destroy(coin.gameObject);
        }

        private static IEnumerator PulseRect(RectTransform rt, float maxScale, float dur)
        {
            float half = dur * 0.5f;
            float t = 0f;
            while (t < half && rt != null)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(1f, maxScale, t / half);
                yield return null;
            }
            t = 0f;
            while (t < half && rt != null)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(maxScale, 1f, t / half);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        public void ShowOnboardingHand(Transform worldTarget)
        {
            _handTarget = worldTarget;
            if (_onboardingHand != null) _onboardingHand.gameObject.SetActive(worldTarget != null);
        }
    }
}
