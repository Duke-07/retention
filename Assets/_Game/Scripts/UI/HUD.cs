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

            // Top rainbow accent stripe
            UiBuilderHelper.CreateRainbowBar(
                canvasRoot, "HudRainbowBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -12f), Vector2.zero);

            // Compact colorful game logo badge centered at top
            Sprite jamLogo = Resources.Load<Sprite>("Art/JamOut_Logo");
            if (jamLogo != null)
            {
                UiBuilderHelper.CreateSpriteImage(
                    canvasRoot, "HudGameLogo", jamLogo,
                    new Vector2(0.32f, 1f), new Vector2(0.68f, 1f),
                    new Vector2(0f, -92f), new Vector2(0f, -16f));
            }
            else
            {
                RectTransform logoPill = UiBuilderHelper.CreateBorderedCard(
                    canvasRoot, "HudGameLogo", Color.white, new Color(1.00f, 0.56f, 0.12f, 0.96f),
                    new Vector2(0.32f, 1f), new Vector2(0.68f, 1f), 4f);
                logoPill.offsetMin = new Vector2(0f, -84f);
                logoPill.offsetMax = new Vector2(0f, -18f);
                UiBuilderHelper.CreateText(
                    logoPill, "Title", "JAM OUT!", 28, Color.white,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            // Top bar container
            RectTransform topBar = UiBuilderHelper.CreatePanel(
                canvasRoot, "TopHUD", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -210f), new Vector2(-20f, -94f));
            topBar.GetComponent<Image>().raycastTarget = false;

            // Lives top-left (bright coral-pink pill)
            RectTransform livesBg = UiBuilderHelper.CreateBorderedCard(
                topBar, "LivesBox", Color.white, new Color(0.98f, 0.28f, 0.42f, 0.96f),
                new Vector2(0f, 0.25f), new Vector2(0.30f, 0.95f), 4f);
            _livesText = UiBuilderHelper.CreateText(
                livesBg, "LivesText", "♥♥♥", 34, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Level number top-center (vibrant royal blue pill)
            RectTransform levelBg = UiBuilderHelper.CreateBorderedCard(
                topBar, "LevelBox", Color.white, new Color(0.16f, 0.48f, 0.98f, 0.96f),
                new Vector2(0.32f, 0.25f), new Vector2(0.67f, 0.95f), 4f);
            _levelText = UiBuilderHelper.CreateText(
                levelBg, "LevelText", "LV 1", 34, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Tappable local player name pill below top bar
            Button nameBtn = UiBuilderHelper.CreateButton(
                canvasRoot, "PlayerNameBtn", "Driver ✎", new Color(0.56f, 0.28f, 0.94f, 0.95f),
                Color.white, 22,
                new Vector2(0.30f, 1f), new Vector2(0.70f, 1f),
                new Vector2(0f, -258f), new Vector2(0f, -216f),
                () => OnNameClicked?.Invoke());
            _playerNameText = nameBtn.GetComponentInChildren<Text>();

            // Coins top-right (sunny gold pill)
            RectTransform coinsBg = UiBuilderHelper.CreateBorderedCard(
                topBar, "CoinsBox", Color.white, new Color(1.00f, 0.74f, 0.08f, 0.98f),
                new Vector2(0.69f, 0.25f), new Vector2(0.84f, 0.95f), 4f);
            _coinsText = UiBuilderHelper.CreateText(
                coinsBg, "CoinsText", "0", 26, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateButton(
                topBar, "SettingsBtn", "⚙", new Color(0.12f, 0.76f, 0.88f, 0.98f), Color.white, 34,
                new Vector2(0.86f, 0.25f), new Vector2(1f, 0.95f),
                Vector2.zero, Vector2.zero, () => OnSettingsClicked?.Invoke());

            // Combo indicator
            _comboText = UiBuilderHelper.CreateText(
                canvasRoot, "ComboText", "", 48, new Color(1f, 0.88f, 0.14f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.20f, 0.78f), new Vector2(0.80f, 0.86f),
                Vector2.zero, Vector2.zero);
            _comboText.gameObject.SetActive(false);

            // Bottom thumb-reachable candy action bar
            RectTransform bottomBar = UiBuilderHelper.CreatePanel(
                canvasRoot, "BottomHUD", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 36f), new Vector2(-20f, 156f));
            bottomBar.GetComponent<Image>().raycastTarget = false;

            Button undoBtn = UiBuilderHelper.CreateButton(
                bottomBar, "UndoBtn", "UNDO", new Color(0.10f, 0.68f, 0.98f, 1f), Color.white, 28,
                new Vector2(0f, 0f), new Vector2(0.23f, 1f), Vector2.zero, new Vector2(-6f, 0f),
                () => OnUndoClicked?.Invoke());
            _undoLabel = undoBtn.GetComponentInChildren<Text>();

            Button hintBtn = UiBuilderHelper.CreateButton(
                bottomBar, "HintBtn", "HINT", new Color(1.00f, 0.54f, 0.10f, 1f), Color.white, 28,
                new Vector2(0.25f, 0f), new Vector2(0.49f, 1f), new Vector2(4f, 0f), new Vector2(-4f, 0f),
                () => OnHintClicked?.Invoke());
            _hintLabel = hintBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateButton(
                bottomBar, "RestartBtn", "RETRY", new Color(0.98f, 0.30f, 0.44f, 1f), Color.white, 28,
                new Vector2(0.51f, 0f), new Vector2(0.75f, 1f), new Vector2(4f, 0f), new Vector2(-4f, 0f),
                () => OnRestartClicked?.Invoke());

            UiBuilderHelper.CreateButton(
                bottomBar, "SkinsBtn", "SKINS", new Color(0.62f, 0.30f, 0.96f, 1f), Color.white, 28,
                new Vector2(0.77f, 0f), new Vector2(1f, 1f), new Vector2(6f, 0f), Vector2.zero,
                () => OnMenuClicked?.Invoke());

            // Level 1 onboarding pointing-hand indicator
            _onboardingHand = UiBuilderHelper.CreateBorderedCard(
                canvasRoot, "OnboardingHand", new Color(1f, 0.82f, 0.12f, 1f), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 5f);
            _onboardingHand.offsetMin = new Vector2(-44f, -44f);
            _onboardingHand.offsetMax = new Vector2(44f, 44f);
            _onboardingHand.GetComponent<Image>().raycastTarget = false;
            UiBuilderHelper.CreateText(
                _onboardingHand, "HandGlyph", "👆", 44, new Color(0.14f, 0.16f, 0.22f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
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
