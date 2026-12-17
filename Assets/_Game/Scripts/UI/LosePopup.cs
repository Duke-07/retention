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
                canvasRoot, "LosePopup", new Color(0f, 0f, 0f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreatePanel(
                _root, "Card", new Color(0.16f, 0.14f, 0.20f, 1f),
                new Vector2(0.12f, 0.30f), new Vector2(0.88f, 0.70f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                card, "Title", "OUT OF LIVES!", 44, new Color(0.98f, 0.34f, 0.36f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.90f), Vector2.zero, Vector2.zero);

            _reviveBtn = UiBuilderHelper.CreateButton(
                card, "ReviveBtn", "REVIVE +1 ♥ (AD)", new Color(0.18f, 0.76f, 0.44f, 1f), Color.white, 32,
                new Vector2(0.12f, 0.36f), new Vector2(0.88f, 0.56f), Vector2.zero, Vector2.zero,
                () => OnReviveClicked?.Invoke());

            UiBuilderHelper.CreateButton(
                card, "RetryBtn", "RETRY", new Color(0.34f, 0.38f, 0.46f, 1f), Color.white, 32,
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
