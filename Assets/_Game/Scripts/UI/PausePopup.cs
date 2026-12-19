using System;
using JamOut.Core;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class PausePopup : MonoBehaviour
    {
        public event Action OnResumeClicked;
        public event Action OnRetryClicked;
        public event Action OnLevelsClicked;
        public event Action OnHomeClicked;

        private RectTransform _root;
        private RectTransform _card;
        private Text _levelSummaryText;
        private AudioHapticsManager _audio;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void BuildIfNeeded(Transform canvasRoot, AudioHapticsManager audio)
        {
            _audio = audio;
            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "PausePopup", new Color(0.05f, 0.08f, 0.24f, 0.74f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            _card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", Constants.SunshineYellow, new Color(0.16f, 0.28f, 0.76f, 1f),
                new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.78f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                _card, "RainbowTop",
                new Vector2(0.015f, 0.972f), new Vector2(0.985f, 0.990f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                _card, "Title", "GAME PAUSED", 40, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.95f), Vector2.zero, Vector2.zero);

            _levelSummaryText = UiBuilderHelper.CreateText(
                _card, "PauseSummary", "LEVEL 1 • EASY", 22, Constants.SoftCyan,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero, false);

            UiBuilderHelper.CreateButton(
                _card, "ResumeBtn", "RESUME GAME", Constants.MintGreen, Color.white, 30,
                new Vector2(0.12f, 0.52f), new Vector2(0.88f, 0.67f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnResumeClicked?.Invoke();
                },
                UiIconKind.Play);

            UiBuilderHelper.CreateButton(
                _card, "PauseRetryBtn", "RETRY LEVEL", Constants.VibrantOrange, Color.white, 28,
                new Vector2(0.12f, 0.36f), new Vector2(0.88f, 0.50f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnRetryClicked?.Invoke();
                },
                UiIconKind.Retry);

            UiBuilderHelper.CreateButton(
                _card, "PauseLevelsBtn", "LEVEL SELECT", Constants.ElectricBlue, Color.white, 26,
                new Vector2(0.12f, 0.20f), new Vector2(0.88f, 0.34f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnLevelsClicked?.Invoke();
                },
                UiIconKind.Trophy);

            UiBuilderHelper.CreateButton(
                _card, "PauseHomeBtn", "MAIN MENU", Constants.BrightPurple, Color.white, 26,
                new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.18f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnHomeClicked?.Invoke();
                },
                UiIconKind.Home);

            _root.gameObject.SetActive(false);
        }

        public void Show(int levelId, string worldName, string diffLabel)
        {
            if (_levelSummaryText != null)
            {
                _levelSummaryText.text = $"LEVEL {levelId} • {worldName.ToUpperInvariant()} • {diffLabel}";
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
