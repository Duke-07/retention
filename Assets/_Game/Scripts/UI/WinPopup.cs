using System;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class WinPopup : MonoBehaviour
    {
        public event Action OnNextClicked;
        public event Action OnDoubleCoinsClicked;

        private RectTransform _root;
        private Text _titleText;
        private Text _starsText;
        private Text _coinsText;
        private Button _doubleBtn;
        private bool _doubledClaimed;

        public void BuildIfNeeded(Transform canvasRoot)
        {
            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "WinPopup", new Color(0.06f, 0.14f, 0.30f, 0.65f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", new Color(1.00f, 0.84f, 0.14f, 1f), new Color(0.16f, 0.44f, 0.94f, 1f),
                new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.74f), 8f);

            UiBuilderHelper.CreatePanel(
                card, "HeaderBanner", new Color(0.24f, 0.60f, 1.00f, 1f),
                new Vector2(0.02f, 0.76f), new Vector2(0.98f, 0.97f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateRainbowBar(
                card, "RainbowTop",
                new Vector2(0.02f, 0.945f), new Vector2(0.98f, 0.975f), Vector2.zero, Vector2.zero);

            Sprite jamLogo = Resources.Load<Sprite>("Art/JamOut_Logo");
            if (jamLogo != null)
            {
                UiBuilderHelper.CreateSpriteImage(
                    card, "WinLogoBadge", jamLogo,
                    new Vector2(0.32f, 0.97f), new Vector2(0.68f, 1.18f), Vector2.zero, Vector2.zero);
            }

            _titleText = UiBuilderHelper.CreateText(
                card, "Title", "CLEARED!", 44, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero);

            _starsText = UiBuilderHelper.CreateText(
                card, "Stars", "★★★", 68, new Color(1f, 0.86f, 0.14f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.55f), new Vector2(0.9f, 0.75f), Vector2.zero, Vector2.zero);

            _coinsText = UiBuilderHelper.CreateText(
                card, "CoinsReward", "+25 COINS", 34, new Color(0.45f, 1.00f, 0.62f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.41f), new Vector2(0.9f, 0.55f), Vector2.zero, Vector2.zero);

            _doubleBtn = UiBuilderHelper.CreateButton(
                card, "DoubleCoinsBtn", "2X COINS (AD)", new Color(1.00f, 0.58f, 0.10f, 1f), Color.white, 30,
                new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.39f), Vector2.zero, Vector2.zero,
                () =>
                {
                    if (_doubledClaimed) return;
                    OnDoubleCoinsClicked?.Invoke();
                });

            UiBuilderHelper.CreateButton(
                card, "NextBtn", "NEXT LEVEL ▶", new Color(0.16f, 0.84f, 0.44f, 1f), Color.white, 36,
                new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.22f), Vector2.zero, Vector2.zero,
                () => OnNextClicked?.Invoke());

            _root.gameObject.SetActive(false);
        }

        public void Show(int stars, int baseCoins, bool canShowRewarded, string playerName = null)
        {
            _doubledClaimed = false;
            if (_titleText != null)
            {
                _titleText.text = string.IsNullOrEmpty(playerName) ? "CLEARED!" : $"AWESOME, {playerName.ToUpperInvariant()}!";
            }
            if (_starsText != null)
            {
                string filled = new string('★', Mathf.Clamp(stars, 1, 3));
                string empty = new string('☆', Mathf.Max(0, 3 - Mathf.Clamp(stars, 1, 3)));
                _starsText.text = filled + empty;
            }
            if (_coinsText != null)
            {
                _coinsText.text = $"+{baseCoins} COINS";
            }
            if (_doubleBtn != null)
            {
                _doubleBtn.gameObject.SetActive(canShowRewarded);
                _doubleBtn.interactable = true;
            }
            _root?.gameObject.SetActive(true);
        }

        public void MarkDoubled(int totalCoins)
        {
            _doubledClaimed = true;
            if (_coinsText != null)
            {
                _coinsText.text = $"+{totalCoins} COINS (2X!)";
            }
            if (_doubleBtn != null)
            {
                _doubleBtn.interactable = false;
            }
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }
    }
}
