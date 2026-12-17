using System;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class SettingsPopup : MonoBehaviour
    {
        public event Action OnCloseClicked;
        public event Action OnThemeToggled;

        private RectTransform _root;
        private Text _soundBtnText;
        private Text _hapticsBtnText;
        private Text _themeBtnText;
        private Text _adsBtnText;

        private SaveManager _save;
        private ConsentManager _consent;
        private IapManager _iap;
        private AudioHapticsManager _audio;

        public void BuildIfNeeded(Transform canvasRoot, SaveManager save, ConsentManager consent, IapManager iap, AudioHapticsManager audio)
        {
            _save = save;
            _consent = consent;
            _iap = iap;
            _audio = audio;

            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "SettingsPopup", new Color(0f, 0f, 0f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreatePanel(
                _root, "Card", new Color(0.14f, 0.17f, 0.24f, 1f),
                new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.78f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                card, "Title", "SETTINGS", 40, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.84f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero);

            Button soundBtn = UiBuilderHelper.CreateButton(
                card, "SoundBtn", "SOUND: ON", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 28,
                new Vector2(0.12f, 0.68f), new Vector2(0.88f, 0.80f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.soundEnabled = !_save.Data.soundEnabled;
                    _save.Save();
                    _audio?.PlayButton();
                    RefreshLabels();
                });
            _soundBtnText = soundBtn.GetComponentInChildren<Text>();

            Button hapticsBtn = UiBuilderHelper.CreateButton(
                card, "HapticsBtn", "HAPTICS: ON", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 28,
                new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.66f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.hapticsEnabled = !_save.Data.hapticsEnabled;
                    _save.Save();
                    _audio?.PlayButton();
                    RefreshLabels();
                });
            _hapticsBtnText = hapticsBtn.GetComponentInChildren<Text>();

            Button themeBtn = UiBuilderHelper.CreateButton(
                card, "ThemeBtn", "THEME: CLASSIC", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 28,
                new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.52f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.useIndianTrafficSkin = !_save.Data.useIndianTrafficSkin;
                    _save.Save();
                    _audio?.PlayButton();
                    RefreshLabels();
                    OnThemeToggled?.Invoke();
                });
            _themeBtnText = themeBtn.GetComponentInChildren<Text>();

            Button adsBtn = UiBuilderHelper.CreateButton(
                card, "RemoveAdsBtn", "REMOVE ADS", new Color(0.95f, 0.62f, 0.12f, 1f), Color.white, 26,
                new Vector2(0.12f, 0.26f), new Vector2(0.88f, 0.38f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _iap?.PurchaseRemoveAds(RefreshLabels);
                });
            _adsBtnText = adsBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateButton(
                card, "PrivacyBtn", "PRIVACY", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 24,
                new Vector2(0.12f, 0.13f), new Vector2(0.48f, 0.23f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _consent?.ShowPrivacyOptionsForm();
                });

            UiBuilderHelper.CreateButton(
                card, "RestoreBtn", "RESTORE", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 24,
                new Vector2(0.52f, 0.13f), new Vector2(0.88f, 0.23f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _iap?.RestorePurchases(_ => RefreshLabels());
                });

            UiBuilderHelper.CreateButton(
                card, "CloseBtn", "CLOSE", new Color(0.18f, 0.76f, 0.44f, 1f), Color.white, 30,
                new Vector2(0.20f, 0.02f), new Vector2(0.80f, 0.11f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnCloseClicked?.Invoke();
                });

            _root.gameObject.SetActive(false);
        }

        public void Show()
        {
            RefreshLabels();
            _root?.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        private void RefreshLabels()
        {
            if (_save == null) return;
            if (_soundBtnText != null) _soundBtnText.text = _save.Data.soundEnabled ? "SOUND: ON" : "SOUND: OFF";
            if (_hapticsBtnText != null) _hapticsBtnText.text = _save.Data.hapticsEnabled ? "HAPTICS: ON" : "HAPTICS: OFF";
            if (_themeBtnText != null) _themeBtnText.text = _save.Data.useIndianTrafficSkin ? "SKIN: STREET (A)" : "SKIN: CLASSIC (B)";
            if (_adsBtnText != null) _adsBtnText.text = _save.Data.adsRemoved ? "ADS REMOVED ✓" : "REMOVE ADS";
        }
    }
}
