using System;
using JamOut.Core;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class SettingsPopup : MonoBehaviour
    {
        public event Action OnCloseClicked;
        public event Action<int> OnGraphicsQualityChanged;
        public event Action OnProgressResetConfirmed;

        private RectTransform _root;
        private RectTransform _card;
        private RectTransform _privacyOverlay;
        private RectTransform _resetConfirmOverlay;
        private Text _soundBtnText;
        private Text _musicBtnText;
        private Text _hapticsBtnText;
        private Text _qualityBtnText;
        private Text _restoreStatusText;

        private SaveManager _save;
        private ConsentManager _consent;
        private IapManager _iap;
        private AudioHapticsManager _audio;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void BuildIfNeeded(
            Transform canvasRoot,
            SaveManager save,
            ConsentManager consent,
            IapManager iap,
            AudioHapticsManager audio)
        {
            _save = save;
            _consent = consent;
            _iap = iap;
            _audio = audio;

            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "SettingsPopup", new Color(0.05f, 0.08f, 0.24f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            _card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", Constants.SoftCyan, new Color(0.14f, 0.28f, 0.76f, 1f),
                new Vector2(0.07f, 0.12f), new Vector2(0.93f, 0.88f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                _card, "RainbowTop",
                new Vector2(0.015f, 0.976f), new Vector2(0.985f, 0.992f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                _card, "Title", "SETTINGS", 38, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.89f), new Vector2(0.92f, 0.97f), Vector2.zero, Vector2.zero);

            Button soundBtn = UiBuilderHelper.CreateButton(
                _card, "SoundBtn", "SOUND FX: ON", Constants.MintGreen, Color.white, 26,
                new Vector2(0.10f, 0.76f), new Vector2(0.90f, 0.86f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.soundEnabled = !_save.Data.soundEnabled;
                    _save.Save();
                    _audio?.PlayButton();
                    RefreshLabels();
                },
                UiIconKind.Sound);
            _soundBtnText = soundBtn.GetComponentInChildren<Text>();

            Button musicBtn = UiBuilderHelper.CreateButton(
                _card, "MusicBtn", "MUSIC: ON", Constants.BrightPurple, Color.white, 26,
                new Vector2(0.10f, 0.64f), new Vector2(0.90f, 0.74f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.musicEnabled = !_save.Data.musicEnabled;
                    _save.Save();
                    _audio?.RefreshAudioSettings();
                    _audio?.PlayButton();
                    RefreshLabels();
                },
                UiIconKind.Music);
            _musicBtnText = musicBtn.GetComponentInChildren<Text>();

            Button hapticsBtn = UiBuilderHelper.CreateButton(
                _card, "HapticsBtn", "HAPTICS: ON", Constants.ElectricBlue, Color.white, 26,
                new Vector2(0.10f, 0.52f), new Vector2(0.90f, 0.62f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.hapticsEnabled = !_save.Data.hapticsEnabled;
                    _save.Save();
                    _audio?.PlayButton();
                    RefreshLabels();
                });
            _hapticsBtnText = hapticsBtn.GetComponentInChildren<Text>();

            Button qualityBtn = UiBuilderHelper.CreateButton(
                _card, "QualityBtn", "GRAPHICS: HIGH", Constants.VibrantOrange, Color.white, 26,
                new Vector2(0.10f, 0.40f), new Vector2(0.90f, 0.50f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.graphicsQuality = (_save.Data.graphicsQuality + 1) % 3;
                    _save.Save();
                    _audio?.PlayButton();
                    OnGraphicsQualityChanged?.Invoke(_save.Data.graphicsQuality);
                    RefreshLabels();
                });
            _qualityBtnText = qualityBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateButton(
                _card, "PrivacyBtn", "PRIVACY POLICY", new Color(0.24f, 0.46f, 0.88f, 1f), Color.white, 22,
                new Vector2(0.10f, 0.29f), new Vector2(0.48f, 0.38f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _consent?.ShowPrivacyOptionsForm();
                    if (_privacyOverlay != null) _privacyOverlay.gameObject.SetActive(true);
                });

            Button restoreBtn = UiBuilderHelper.CreateButton(
                _card, "RestoreBtn", "RESTORE", new Color(0.24f, 0.46f, 0.88f, 1f), Color.white, 22,
                new Vector2(0.52f, 0.29f), new Vector2(0.90f, 0.38f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _iap?.RestorePurchases(ok =>
                    {
                        if (_restoreStatusText != null)
                        {
                            _restoreStatusText.text = ok ? "Purchases restored!" : "No prior purchases found on device.";
                        }
                        RefreshLabels();
                    });
                });
            _restoreStatusText = UiBuilderHelper.CreateText(
                _card, "RestoreStatusText", "", 17, Constants.SoftCyan,
                TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.285f), Vector2.zero, Vector2.zero, false);

            UiBuilderHelper.CreateButton(
                _card, "ResetProgressBtn", "RESET PROGRESS", Constants.CoralPink, Color.white, 24,
                new Vector2(0.10f, 0.145f), new Vector2(0.90f, 0.23f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    if (_resetConfirmOverlay != null) _resetConfirmOverlay.gameObject.SetActive(true);
                });

            UiBuilderHelper.CreateButton(
                _card, "CloseBtn", "CLOSE", Constants.MintGreen, Color.white, 28,
                new Vector2(0.22f, 0.05f), new Vector2(0.78f, 0.128f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnCloseClicked?.Invoke();
                });

            UiBuilderHelper.CreateText(
                _card, "StudioCreditFooter", Constants.StudioCreditFooter, 18, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.01f), new Vector2(0.92f, 0.045f), Vector2.zero, Vector2.zero, false);

            BuildPrivacyOverlay();
            BuildResetConfirmOverlay();
            _root.gameObject.SetActive(false);
        }

        private void BuildPrivacyOverlay()
        {
            _privacyOverlay = UiBuilderHelper.CreatePanel(
                _root, "PrivacyInfoOverlay", new Color(0.04f, 0.06f, 0.18f, 0.85f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            RectTransform box = UiBuilderHelper.CreateBorderedCard(
                _privacyOverlay, "PrivacyCard", Constants.SoftCyan, new Color(0.15f, 0.25f, 0.65f, 1f),
                new Vector2(0.10f, 0.26f), new Vector2(0.90f, 0.74f), 8f);

            UiBuilderHelper.CreateText(
                box, "PrivacyTitle", "PRIVACY POLICY", 32, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                box, "PrivacyBody",
                "Turbo Jam (by Zoomify Studios) stores your driver name, stars, coins, and unlocked vehicles strictly locally on this device.\n\nNo account or login is needed. Resetting progress clears local game save data only.",
                21, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.76f), Vector2.zero, Vector2.zero, false);

            UiBuilderHelper.CreateButton(
                box, "PrivacyCloseBtn", "GOT IT", Constants.MintGreen, Color.white, 26,
                new Vector2(0.24f, 0.08f), new Vector2(0.76f, 0.22f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _privacyOverlay.gameObject.SetActive(false);
                });

            _privacyOverlay.gameObject.SetActive(false);
        }

        private void BuildResetConfirmOverlay()
        {
            _resetConfirmOverlay = UiBuilderHelper.CreatePanel(
                _root, "ResetConfirmOverlay", new Color(0.04f, 0.06f, 0.18f, 0.85f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            RectTransform box = UiBuilderHelper.CreateBorderedCard(
                _resetConfirmOverlay, "ResetCard", Constants.CoralPink, new Color(0.24f, 0.16f, 0.56f, 1f),
                new Vector2(0.10f, 0.30f), new Vector2(0.90f, 0.70f), 8f);

            UiBuilderHelper.CreateText(
                box, "ResetTitle", "RESET PROGRESS?", 34, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                box, "ResetWarning", "This clears all stars, completed levels, coins, and unlocked cars back to Level 1.", 22, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.70f), Vector2.zero, Vector2.zero, false);

            UiBuilderHelper.CreateButton(
                box, "CancelResetBtn", "CANCEL", Constants.ElectricBlue, Color.white, 24,
                new Vector2(0.08f, 0.10f), new Vector2(0.46f, 0.28f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _resetConfirmOverlay.gameObject.SetActive(false);
                });

            UiBuilderHelper.CreateButton(
                box, "ConfirmResetBtn", "YES, RESET", Constants.CoralPink, Color.white, 24,
                new Vector2(0.54f, 0.10f), new Vector2(0.92f, 0.28f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _resetConfirmOverlay.gameObject.SetActive(false);
                    _save?.ResetAllProgress();
                    RefreshLabels();
                    OnProgressResetConfirmed?.Invoke();
                });

            _resetConfirmOverlay.gameObject.SetActive(false);
        }

        public void Show()
        {
            if (_privacyOverlay != null) _privacyOverlay.gameObject.SetActive(false);
            if (_resetConfirmOverlay != null) _resetConfirmOverlay.gameObject.SetActive(false);
            if (_restoreStatusText != null) _restoreStatusText.text = "";
            RefreshLabels();
            _root?.gameObject.SetActive(true);
            if (_card != null) StartCoroutine(UiBuilderHelper.AnimatePopupIn(_card));
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }

        private void RefreshLabels()
        {
            if (_save == null) return;
            if (_soundBtnText != null) _soundBtnText.text = _save.Data.soundEnabled ? "SOUND FX: ON" : "SOUND FX: OFF";
            if (_musicBtnText != null) _musicBtnText.text = _save.Data.musicEnabled ? "MUSIC: ON" : "MUSIC: OFF";
            if (_hapticsBtnText != null) _hapticsBtnText.text = _save.Data.hapticsEnabled ? "HAPTICS: ON" : "HAPTICS: OFF";
            if (_qualityBtnText != null)
            {
                string q = _save.Data.graphicsQuality == 0 ? "LOW" : (_save.Data.graphicsQuality == 1 ? "MEDIUM" : "HIGH");
                _qualityBtnText.text = $"GRAPHICS: {q}";
            }
        }
    }
}
