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
        public event Action OnThemeToggled;

        private RectTransform _root;
        private InputField _nameInput;
        private Text _nameStatusText;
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
                canvasRoot, "SettingsPopup", new Color(0.06f, 0.16f, 0.34f, 0.65f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", new Color(0.32f, 0.88f, 1.00f, 1f), new Color(0.18f, 0.36f, 0.84f, 1f),
                new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.86f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                card, "RainbowTop",
                new Vector2(0.015f, 0.975f), new Vector2(0.985f, 0.990f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                card, "Title", "PLAYER & SETTINGS", 36, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.89f), new Vector2(0.92f, 0.97f), Vector2.zero, Vector2.zero);

            _nameInput = UiBuilderHelper.CreateInputField(
                card, "PlayerNameInput", "Enter your name...", 26, Constants.MaxPlayerNameLength,
                new Color(0.12f, 0.24f, 0.60f, 1f), Color.white,
                new Vector2(0.10f, 0.76f), new Vector2(0.66f, 0.86f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateButton(
                card, "SaveNameBtn", "SAVE", new Color(0.14f, 0.82f, 0.46f, 1f), Color.white, 24,
                new Vector2(0.68f, 0.76f), new Vector2(0.90f, 0.86f), Vector2.zero, Vector2.zero,
                () => SaveNameFromInput(true));

            _nameStatusText = UiBuilderHelper.CreateText(
                card, "LocalSaveNote", "Saved on this phone only (no account needed)", 18,
                new Color(0.84f, 0.96f, 1.00f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.75f), Vector2.zero, Vector2.zero, false);

            Button soundBtn = UiBuilderHelper.CreateButton(
                card, "SoundBtn", "SOUND: ON", new Color(0.10f, 0.66f, 0.96f, 1f), Color.white, 26,
                new Vector2(0.10f, 0.58f), new Vector2(0.90f, 0.68f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.soundEnabled = !_save.Data.soundEnabled;
                    _save.Save();
                    _audio?.RefreshSoundState();
                    _audio?.PlayButton();
                    RefreshLabels();
                });
            _soundBtnText = soundBtn.GetComponentInChildren<Text>();

            Button hapticsBtn = UiBuilderHelper.CreateButton(
                card, "HapticsBtn", "HAPTICS: ON", new Color(0.56f, 0.30f, 0.94f, 1f), Color.white, 26,
                new Vector2(0.10f, 0.46f), new Vector2(0.90f, 0.56f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.hapticsEnabled = !_save.Data.hapticsEnabled;
                    _save.Save();
                    _audio?.PlayButton();
                    RefreshLabels();
                });
            _hapticsBtnText = hapticsBtn.GetComponentInChildren<Text>();

            Button themeBtn = UiBuilderHelper.CreateButton(
                card, "ThemeBtn", "THEME: CLASSIC", new Color(0.98f, 0.32f, 0.58f, 1f), Color.white, 26,
                new Vector2(0.10f, 0.34f), new Vector2(0.90f, 0.44f), Vector2.zero, Vector2.zero,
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
                card, "RemoveAdsBtn", "REMOVE ADS", new Color(1.00f, 0.62f, 0.10f, 1f), Color.white, 24,
                new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.32f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _iap?.PurchaseRemoveAds(RefreshLabels);
                });
            _adsBtnText = adsBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateButton(
                card, "PrivacyBtn", "PRIVACY", new Color(0.24f, 0.46f, 0.88f, 1f), Color.white, 22,
                new Vector2(0.10f, 0.12f), new Vector2(0.48f, 0.20f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _consent?.ShowPrivacyOptionsForm();
                });

            UiBuilderHelper.CreateButton(
                card, "RestoreBtn", "RESTORE", new Color(0.24f, 0.46f, 0.88f, 1f), Color.white, 22,
                new Vector2(0.52f, 0.12f), new Vector2(0.90f, 0.20f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _iap?.RestorePurchases(_ => RefreshLabels());
                });

            UiBuilderHelper.CreateButton(
                card, "CloseBtn", "DONE ✓", new Color(0.16f, 0.84f, 0.44f, 1f), Color.white, 28,
                new Vector2(0.20f, 0.045f), new Vector2(0.80f, 0.115f), Vector2.zero, Vector2.zero,
                () =>
                {
                    SaveNameFromInput(false);
                    _audio?.PlayButton();
                    Hide();
                    OnCloseClicked?.Invoke();
                });

            UiBuilderHelper.CreateText(
                card, "StudioCreditFooter", Constants.StudioCreditFooter, 18, new Color(1.00f, 0.90f, 0.45f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.008f), new Vector2(0.92f, 0.042f), Vector2.zero, Vector2.zero, false);

            _root.gameObject.SetActive(false);
        }

        private void SaveNameFromInput(bool playSound)
        {
            if (_save == null || _nameInput == null) return;
            _save.SetPlayerName(_nameInput.text);
            _nameInput.text = _save.PlayerName;
            if (_nameStatusText != null)
            {
                _nameStatusText.text = $"Saved locally as \"{_save.PlayerName}\"";
            }
            if (playSound)
            {
                _audio?.PlayButton();
            }
        }

        public void Show(bool focusNameField = false)
        {
            RefreshLabels();
            _root?.gameObject.SetActive(true);
            if (focusNameField && _nameInput != null)
            {
                _nameInput.Select();
                _nameInput.ActivateInputField();
            }
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        private void RefreshLabels()
        {
            if (_save == null) return;
            if (_nameInput != null) _nameInput.text = _save.PlayerName;
            if (_soundBtnText != null) _soundBtnText.text = _save.Data.soundEnabled ? "SOUND: ON" : "SOUND: OFF";
            if (_hapticsBtnText != null) _hapticsBtnText.text = _save.Data.hapticsEnabled ? "HAPTICS: ON" : "HAPTICS: OFF";
            if (_themeBtnText != null) _themeBtnText.text = _save.Data.useIndianTrafficSkin ? "SKIN: STREET (A)" : "SKIN: CLASSIC (B)";
            if (_adsBtnText != null) _adsBtnText.text = _save.Data.adsRemoved ? "ADS REMOVED ✓" : "REMOVE ADS";
        }
    }
}
