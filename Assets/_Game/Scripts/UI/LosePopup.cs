using System;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class LosePopup : MonoBehaviour
    {
        public event Action OnReviveClicked;
        public event Action OnRetryClicked;

        private RectTransform _root;
        private Button _reviveBtn;

        public void BuildIfNeeded(Transform canvasRoot)
        {
            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "LosePopup", new Color(0.16f, 0.08f, 0.24f, 0.65f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", new Color(1.00f, 0.42f, 0.56f, 1f), new Color(0.46f, 0.22f, 0.78f, 1f),
                new Vector2(0.12f, 0.30f), new Vector2(0.88f, 0.70f), 8f);

            UiBuilderHelper.CreatePanel(
                card, "HeaderBanner", new Color(0.98f, 0.26f, 0.42f, 1f),
                new Vector2(0.02f, 0.68f), new Vector2(0.98f, 0.97f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateRainbowBar(
                card, "RainbowTop",
                new Vector2(0.02f, 0.945f), new Vector2(0.98f, 0.975f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                card, "Title", "OOPS! TRY AGAIN!", 40, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);

            _reviveBtn = UiBuilderHelper.CreateButton(
                card, "ReviveBtn", "REVIVE +1 ♥ (AD)", new Color(0.16f, 0.84f, 0.44f, 1f), Color.white, 32,
                new Vector2(0.12f, 0.36f), new Vector2(0.88f, 0.56f), Vector2.zero, Vector2.zero,
                () => OnReviveClicked?.Invoke());

            UiBuilderHelper.CreateButton(
                card, "RetryBtn", "PLAY AGAIN ↻", new Color(1.00f, 0.62f, 0.12f, 1f), Color.white, 32,
                new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.30f), Vector2.zero, Vector2.zero,
                () => OnRetryClicked?.Invoke());

            _root.gameObject.SetActive(false);
        }

        public void Show(bool canRevive)
        {
            if (_reviveBtn != null)
            {
                _reviveBtn.gameObject.SetActive(canRevive);
            }
            _root?.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }
    }
}
