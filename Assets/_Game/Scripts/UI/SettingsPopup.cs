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
                canvasRoot, "SettingsPopup", new Color(0f, 0f, 0f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreatePanel(
                _root, "Card", new Color(0.14f, 0.17f, 0.24f, 1f),
                new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.84f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                card, "Title", "PLAYER & SETTINGS", 36, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.97f), Vector2.zero, Vector2.zero);

            // Local player name editor (no login required, saved on device only)
            _nameInput = UiBuilderHelper.CreateInputField(
                card, "PlayerNameInput", "Enter your name...", 26, Constants.MaxPlayerNameLength,
                new Color(0.22f, 0.26f, 0.35f, 1f), Color.white,
                new Vector2(0.10f, 0.76f), new Vector2(0.66f, 0.86f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateButton(
                card, "SaveNameBtn", "SAVE", new Color(0.18f, 0.66f, 0.92f, 1f), Color.white, 24,
                new Vector2(0.68f, 0.76f), new Vector2(0.90f, 0.86f), Vector2.zero, Vector2.zero,
                () => SaveNameFromInput(true));

            _nameStatusText = UiBuilderHelper.CreateText(
                card, "LocalSaveNote", "Saved on this phone only (no account needed)", 18,
                new Color(0.66f, 0.76f, 0.88f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.75f), Vector2.zero, Vector2.zero);

            Button soundBtn = UiBuilderHelper.CreateButton(
                card, "SoundBtn", "SOUND: ON", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 26,
                new Vector2(0.10f, 0.58f), new Vector2(0.90f, 0.68f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _save.Data.soundEnabled = !_save.Data.soundEnabled;
                    _save.Save();
                    _audio?.PlayButton();
                    RefreshLabels();
                });
            _soundBtnText = soundBtn.GetComponentInChildren<Text>();

            Button hapticsBtn = UiBuilderHelper.CreateButton(
                card, "HapticsBtn", "HAPTICS: ON", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 26,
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
                card, "ThemeBtn", "THEME: CLASSIC", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 26,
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
                card, "RemoveAdsBtn", "REMOVE ADS", new Color(0.95f, 0.62f, 0.12f, 1f), Color.white, 24,
                new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.32f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _iap?.PurchaseRemoveAds(RefreshLabels);
                });
            _adsBtnText = adsBtn.GetComponentInChildren<Text>();

            UiBuilderHelper.CreateButton(
                card, "PrivacyBtn", "PRIVACY", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 22,
                new Vector2(0.10f, 0.12f), new Vector2(0.48f, 0.20f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _consent?.ShowPrivacyOptionsForm();
                });

            UiBuilderHelper.CreateButton(
                card, "RestoreBtn", "RESTORE", new Color(0.24f, 0.30f, 0.40f, 1f), Color.white, 22,
                new Vector2(0.52f, 0.12f), new Vector2(0.90f, 0.20f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    _iap?.RestorePurchases(_ => RefreshLabels());
                });

            UiBuilderHelper.CreateButton(
                card, "CloseBtn", "CLOSE", new Color(0.18f, 0.76f, 0.44f, 1f), Color.white, 28,
                new Vector2(0.20f, 0.02f), new Vector2(0.80f, 0.10f), Vector2.zero, Vector2.zero,
                () =>
                {
                    SaveNameFromInput(false);
                    _audio?.PlayButton();
                    Hide();
                    OnCloseClicked?.Invoke();
                });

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
