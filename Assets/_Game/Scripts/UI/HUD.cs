using System;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class HUD : MonoBehaviour
    {
        public event Action OnSettingsClicked;
        public event Action OnNameClicked;
        public event Action OnUndoClicked;
        public event Action OnHintClicked;
        public event Action OnRestartClicked;
        public event Action OnMenuClicked;

        private Text _levelText;
        private Text _playerNameText;
        private Text _livesText;
        private Text _coinsText;
        private Text _comboText;
        private Text _undoLabel;
        private Text _hintLabel;
        private RectTransform _onboardingHand;
        private Camera _cam;
        private Transform _handTarget;
        private float _comboTimer;
        private float _handPhase;

        public void BuildIfNeeded(Transform canvasRoot, Camera cam)
        {
            _cam = cam;
            if (_levelText != null) return;

            // Top bar container
            RectTransform topBar = UiBuilderHelper.CreatePanel(
                canvasRoot, "TopHUD", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -150f), new Vector2(-20f, -20f));
            topBar.GetComponent<Image>().raycastTarget = false;

            // Lives top-left (G9)
            RectTransform livesBg = UiBuilderHelper.CreatePanel(
                topBar, "LivesBox", new Color(0.12f, 0.14f, 0.20f, 0.88f),
                new Vector2(0f, 0.25f), new Vector2(0.30f, 0.95f),
                Vector2.zero, Vector2.zero);
            _livesText = UiBuilderHelper.CreateText(
                livesBg, "LivesText", "♥♥♥", 34, new Color(0.96f, 0.30f, 0.34f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Level number top-center (G9)
            RectTransform levelBg = UiBuilderHelper.CreatePanel(
                topBar, "LevelBox", new Color(0.12f, 0.14f, 0.20f, 0.88f),
                new Vector2(0.33f, 0.25f), new Vector2(0.67f, 0.95f),
                Vector2.zero, Vector2.zero);
            _levelText = UiBuilderHelper.CreateText(
                levelBg, "LevelText", "LV 1", 34, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Tappable local player name pill below top bar (no login required)
            Button nameBtn = UiBuilderHelper.CreateButton(
                canvasRoot, "PlayerNameBtn", "Driver ✎", new Color(0.12f, 0.14f, 0.20f, 0.72f),
                new Color(0.86f, 0.92f, 1f, 1f), 22,
                new Vector2(0.30f, 1f), new Vector2(0.70f, 1f),
                new Vector2(0f, -198f), new Vector2(0f, -156f),
                () => OnNameClicked?.Invoke());
            _playerNameText = nameBtn.GetComponentInChildren<Text>();

            // Coins & Settings top-right (G9)
            RectTransform coinsBg = UiBuilderHelper.CreatePanel(
                topBar, "CoinsBox", new Color(0.12f, 0.14f, 0.20f, 0.88f),
                new Vector2(0.70f, 0.25f), new Vector2(0.84f, 0.95f),
                Vector2.zero, Vector2.zero);
            _coinsText = UiBuilderHelper.CreateText(
                coinsBg, "CoinsText", "0", 26, new Color(0.98f, 0.82f, 0.20f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateButton(
                topBar, "SettingsBtn", "⚙", new Color(0.20f, 0.24f, 0.32f, 0.92f), Color.white, 34,
                new Vector2(0.86f, 0.25f), new Vector2(1f, 0.95f),
                Vector2.zero, Vector2.zero, () => OnSettingsClicked?.Invoke());

            // Combo indicator
            _comboText = UiBuilderHelper.CreateText(
                canvasRoot, "ComboText", "", 42, new Color(1f, 0.84f, 0.18f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.78f), new Vector2(0.75f, 0.86f),
                Vector2.zero, Vector2.zero);
            _comboText.gameObject.SetActive(false);

            // Bottom thumb-reachable action bar (G9 / G11)
            RectTransform bottomBar = UiBuilderHelper.CreatePanel(
                canvasRoot, "BottomHUD", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 36f), new Vector2(-20f, 156f));
            bottomBar.GetComponent<Image>().raycastTarget = false;

            Button undoBtn = UiBuilderHelper.CreateButton(
                bottomBar, "UndoBtn", "UNDO", new Color(0.18f, 0.56f, 0.92f, 1f), Color.white, 28,
                new Vector2(0f, 0f), new Vector2(0.23f, 1f), Vector2.zero, new Vector2(-6f, 0f),
                () => OnUndoClicked?.Invoke());
            _undoLabel = undoBtn.GetComponentInChildren<Text>();

            Button hintBtn = UiBuilderHelper.CreateButton(
                bottomBar, "HintBtn", "HINT", new Color(0.95f, 0.62f, 0.12f, 1f), Color.white, 28,
                new Vector2(0.25f, 0f), new Vector2(0.49f, 1f), new Vector2(4f, 0f), new Vector2(-4f, 0f),
                () => OnHintClicked?.Invoke());
            _hintLabel = hintBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateButton(
                bottomBar, "RestartBtn", "RETRY", new Color(0.32f, 0.36f, 0.44f, 1f), Color.white, 28,
                new Vector2(0.51f, 0f), new Vector2(0.75f, 1f), new Vector2(4f, 0f), new Vector2(-4f, 0f),
                () => OnRestartClicked?.Invoke());

            UiBuilderHelper.CreateButton(
                bottomBar, "SkinsBtn", "SKINS", new Color(0.52f, 0.34f, 0.86f, 1f), Color.white, 28,
                new Vector2(0.77f, 0f), new Vector2(1f, 1f), new Vector2(6f, 0f), Vector2.zero,
                () => OnMenuClicked?.Invoke());

            // Level 1 onboarding pointing-hand indicator (G9)
            _onboardingHand = UiBuilderHelper.CreatePanel(
                canvasRoot, "OnboardingHand", new Color(1f, 1f, 1f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-42f, -42f), new Vector2(42f, 42f));
            _onboardingHand.GetComponent<Image>().raycastTarget = false;
            UiBuilderHelper.CreateText(
                _onboardingHand, "HandGlyph", "👆", 44, new Color(0.14f, 0.16f, 0.22f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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

            if (_onboardingHand != null && _onboardingHand.gameObject.activeSelf && _handTarget != null && _cam != null)
            {
                _handPhase += Time.deltaTime * 4.5f;
                Vector3 screenPos = _cam.WorldToScreenPoint(_handTarget.position + Vector3.up * 0.5f);
                float bob = Mathf.Sin(_handPhase) * 16f;
                _onboardingHand.position = new Vector3(screenPos.x, screenPos.y - 36f + bob, 0f);
            }
        }

        public void SetLevel(int levelId, bool isBoss)
        {
            if (_levelText != null)
            {
                _levelText.text = isBoss ? $"BOSS {levelId}" : $"LV {levelId}";
            }
        }

        public void SetPlayerName(string playerName)
        {
            if (_playerNameText != null)
            {
                _playerNameText.text = $"{playerName} ✎";
            }
        }

        public void SetLives(int lives, int maxLives)
        {
            if (_livesText == null) return;
            string full = new string('♥', Mathf.Clamp(lives, 0, maxLives));
            string empty = new string('♡', Mathf.Max(0, maxLives - Mathf.Max(0, lives)));
            _livesText.text = full + empty;
        }

        public void SetCoins(int coins)
        {
            if (_coinsText != null)
            {
                _coinsText.text = coins.ToString();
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
