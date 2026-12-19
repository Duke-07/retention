using System;
using JamOut.Core;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class LosePopup : MonoBehaviour
    {
        public event Action OnReviveClicked;
        public event Action OnRetryClicked;
        public event Action OnHomeClicked;

        private RectTransform _root;
        private RectTransform _card;
        private Text _titleText;
        private Text _reasonText;
        private Button _reviveBtn;

        public void BuildIfNeeded(Transform canvasRoot)
        {
            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "LosePopup", new Color(0.08f, 0.06f, 0.22f, 0.74f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            _card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", Constants.CoralPink, new Color(0.32f, 0.16f, 0.64f, 1f),
                new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.78f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                _card, "RainbowTop",
                new Vector2(0.015f, 0.974f), new Vector2(0.985f, 0.990f), Vector2.zero, Vector2.zero);

            _titleText = UiBuilderHelper.CreateText(
                _card, "Title", "OUT OF TIME!", 40, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);

            _reasonText = UiBuilderHelper.CreateText(
                _card, "ReasonText", "Cars are still on the intersection!", 22, new Color(0.94f, 0.96f, 1f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.63f), new Vector2(0.92f, 0.77f), Vector2.zero, Vector2.zero, false);

            _reviveBtn = UiBuilderHelper.CreateButton(
                _card, "ReviveBtn", "+15s & +3 MOVES (AD)", Constants.MintGreen, Color.white, 26,
                new Vector2(0.10f, 0.42f), new Vector2(0.90f, 0.59f), Vector2.zero, Vector2.zero,
                () => OnReviveClicked?.Invoke(), UiIconKind.Play);

            UiBuilderHelper.CreateButton(
                _card, "RetryBtn", "RETRY LEVEL", Constants.VibrantOrange, Color.white, 28,
                new Vector2(0.10f, 0.23f), new Vector2(0.90f, 0.39f), Vector2.zero, Vector2.zero,
                () => OnRetryClicked?.Invoke(), UiIconKind.Retry);

            UiBuilderHelper.CreateButton(
                _card, "LoseHomeBtn", "MAIN MENU", Constants.ElectricBlue, Color.white, 26,
                new Vector2(0.18f, 0.05f), new Vector2(0.82f, 0.19f), Vector2.zero, Vector2.zero,
                () => OnHomeClicked?.Invoke(), UiIconKind.Home);

            _root.gameObject.SetActive(false);
        }

        public void Show(bool outOfTime, int remainingCars, bool canRevive)
        {
            if (_titleText != null)
            {
                _titleText.text = outOfTime ? "TIME'S UP!" : "OUT OF MOVES!";
            }
            if (_reasonText != null)
            {
                string carsWord = remainingCars == 1 ? "car" : "cars";
                _reasonText.text = outOfTime
                    ? $"Countdown reached 0 with {remainingCars} {carsWord} left!"
                    : $"No moves remaining with {remainingCars} {carsWord} left!";
            }
            if (_reviveBtn != null)
            {
                _reviveBtn.gameObject.SetActive(canRevive);
            }
            _root?.gameObject.SetActive(true);
            if (_card != null) StartCoroutine(UiBuilderHelper.AnimatePopupIn(_card));
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }
    }
}
