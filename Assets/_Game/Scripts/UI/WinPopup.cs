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
                canvasRoot, "WinPopup", new Color(0f, 0f, 0f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreatePanel(
                _root, "Card", new Color(0.14f, 0.17f, 0.24f, 1f),
                new Vector2(0.1f, 0.28f), new Vector2(0.9f, 0.74f), Vector2.zero, Vector2.zero);

            _titleText = UiBuilderHelper.CreateText(
                card, "Title", "CLEARED!", 44, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);

            _starsText = UiBuilderHelper.CreateText(
                card, "Stars", "★★★", 64, new Color(1f, 0.82f, 0.16f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.56f), new Vector2(0.9f, 0.76f), Vector2.zero, Vector2.zero);

            _coinsText = UiBuilderHelper.CreateText(
                card, "CoinsReward", "+25 COINS", 34, new Color(0.32f, 0.92f, 0.54f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.56f), Vector2.zero, Vector2.zero);

            _doubleBtn = UiBuilderHelper.CreateButton(
                card, "DoubleCoinsBtn", "2X COINS (AD)", new Color(0.95f, 0.62f, 0.12f, 1f), Color.white, 30,
                new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.39f), Vector2.zero, Vector2.zero,
                () =>
                {
                    if (_doubledClaimed) return;
                    OnDoubleCoinsClicked?.Invoke();
                });

            // Big thumb-reachable Next button (G9)
            UiBuilderHelper.CreateButton(
                card, "NextBtn", "NEXT", new Color(0.18f, 0.76f, 0.44f, 1f), Color.white, 38,
                new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.22f), Vector2.zero, Vector2.zero,
                () => OnNextClicked?.Invoke());

            _root.gameObject.SetActive(false);
        }

        public void Show(int stars, int baseCoins, bool canShowRewarded, string playerName = null)
        {
            _doubledClaimed = false;
            if (_titleText != null)
            {
                _titleText.text = string.IsNullOrEmpty(playerName) ? "CLEARED!" : $"NICE, {playerName.ToUpperInvariant()}!";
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
