using System;
using JamOut.Core;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class DriverProfilePopup : MonoBehaviour
    {
        public event Action OnClosed;

        private RectTransform _root;
        private RectTransform _card;
        private Image _avatarPreview;
        private readonly Image[] _avatarRings = new Image[6];
        private InputField _nameInput;
        private Text _rankHeaderText;
        private Text _starsStatText;
        private Text _levelsStatText;
        private Text _progressStatText;
        private Text _coinsStatText;
        private Text _saveConfirmText;
        private RectTransform _xpFillRt;

        private SaveManager _save;
        private AudioHapticsManager _audio;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void BuildIfNeeded(Transform canvasRoot, SaveManager save, AudioHapticsManager audio)
        {
            _save = save;
            _audio = audio;
            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "DriverProfilePopup", new Color(0.05f, 0.08f, 0.24f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            _card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", Constants.SoftCyan, new Color(0.16f, 0.24f, 0.68f, 1f),
                new Vector2(0.06f, 0.11f), new Vector2(0.94f, 0.89f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                _card, "RainbowTop",
                new Vector2(0.015f, 0.976f), new Vector2(0.985f, 0.992f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                _card, "Title", "DRIVER PROFILE", 36, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.90f), new Vector2(0.92f, 0.97f), Vector2.zero, Vector2.zero);

            // Avatar Preview + Driver Level & XP progress bar
            RectTransform avRt = UiBuilderHelper.CreateSpriteImage(
                _card, "ProfileAvatarPreview", ProceduralUiArt.GetAvatarSprite(0),
                new Vector2(0.08f, 0.76f), new Vector2(0.28f, 0.89f), Vector2.zero, Vector2.zero);
            _avatarPreview = avRt.GetComponent<Image>();

            _rankHeaderText = UiBuilderHelper.CreateText(
                _card, "DriverRankText", "Driver Level 1 • Rookie Driver", 24, Color.white,
                TextAnchor.LowerLeft,
                new Vector2(0.31f, 0.82f), new Vector2(0.93f, 0.89f), Vector2.zero, Vector2.zero);

            RectTransform xpTrack = UiBuilderHelper.CreateRoundedPanel(
                _card, "XpTrack", new Color(0.09f, 0.14f, 0.38f, 1f),
                new Vector2(0.31f, 0.775f), new Vector2(0.92f, 0.810f), Vector2.zero, Vector2.zero, false);
            _xpFillRt = UiBuilderHelper.CreateRoundedPanel(
                xpTrack, "XpFill", Constants.MintGreen,
                Vector2.zero, new Vector2(0.15f, 1f), new Vector2(3f, 3f), new Vector2(-3f, -3f), true, false, false);

            // Selectable avatar badges
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                float x0 = 0.08f + i * 0.145f;
                float x1 = x0 + 0.125f;
                RectTransform ring = UiBuilderHelper.CreateRoundedPanel(
                    _card, $"ProfileAvatar_{i}", new Color(1f, 1f, 1f, 0.22f),
                    new Vector2(x0, 0.65f), new Vector2(x1, 0.74f), Vector2.zero, Vector2.zero, false, true, false);
                _avatarRings[i] = ring.GetComponent<Image>();

                Button btn = ring.gameObject.AddComponent<Button>();
                btn.targetGraphic = _avatarRings[i];
                ring.gameObject.AddComponent<ButtonBounce>();
                btn.onClick.AddListener(() =>
                {
                    _audio?.PlayButton();
                    _save?.SetDriverAvatar(idx);
                    Refresh();
                });

                UiBuilderHelper.CreateSpriteImage(
                    ring, "AvatarImg", ProceduralUiArt.GetAvatarSprite(i),
                    new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);
            }

            // Name editor
            _nameInput = UiBuilderHelper.CreateInputField(
                _card, "ProfileNameInput", "Enter driver name...", 26, Constants.MaxPlayerNameLength,
                new Color(0.10f, 0.16f, 0.48f, 1f), Color.white,
                new Vector2(0.08f, 0.53f), new Vector2(0.65f, 0.62f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateButton(
                _card, "ProfileSaveNameBtn", "SAVE", Constants.MintGreen, Color.white, 24,
                new Vector2(0.67f, 0.53f), new Vector2(0.92f, 0.62f), Vector2.zero, Vector2.zero,
                () => SaveName(true));

            _saveConfirmText = UiBuilderHelper.CreateText(
                _card, "ProfileSaveNote", "Saved locally on this device", 18, Constants.SoftCyan,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.52f), Vector2.zero, Vector2.zero, false);

            // 4 colorful Stats cards
            _starsStatText = CreateStatTile(_card, "StarsTile", Constants.VibrantOrange, UiIconKind.StarFilled, "TOTAL STARS", new Vector2(0.08f, 0.30f), new Vector2(0.48f, 0.45f));
            _levelsStatText = CreateStatTile(_card, "LevelsTile", Constants.ElectricBlue, UiIconKind.Trophy, "COMPLETED", new Vector2(0.52f, 0.30f), new Vector2(0.92f, 0.45f));
            _progressStatText = CreateStatTile(_card, "ProgressTile", Constants.BrightPurple, UiIconKind.Play, "GAME PROGRESS", new Vector2(0.08f, 0.13f), new Vector2(0.48f, 0.28f));
            _coinsStatText = CreateStatTile(_card, "CoinsTile", Constants.CoralPink, UiIconKind.Coin, "COINS", new Vector2(0.52f, 0.13f), new Vector2(0.92f, 0.28f));

            UiBuilderHelper.CreateButton(
                _card, "ProfileCloseBtn", "CLOSE", Constants.MintGreen, Color.white, 28,
                new Vector2(0.22f, 0.03f), new Vector2(0.78f, 0.11f), Vector2.zero, Vector2.zero,
                () =>
                {
                    SaveName(false);
                    _audio?.PlayButton();
                    Hide();
                    OnClosed?.Invoke();
                });

            _root.gameObject.SetActive(false);
        }

        private static Text CreateStatTile(
            Transform parent,
            string name,
            Color bgCol,
            UiIconKind iconKind,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            RectTransform tile = UiBuilderHelper.CreateRoundedPanel(
                parent, name, bgCol, anchorMin, anchorMax, Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);

            UiBuilderHelper.CreateSpriteImage(
                tile, "Icon", ProceduralUiArt.GetIconSprite(iconKind),
                new Vector2(0.08f, 0.25f), new Vector2(0.32f, 0.78f), Vector2.zero, Vector2.zero, Color.white);

            UiBuilderHelper.CreateText(
                tile, "Caption", label, 15, new Color(1f, 1f, 1f, 0.90f),
                TextAnchor.UpperLeft,
                new Vector2(0.35f, 0.56f), new Vector2(0.95f, 0.88f), Vector2.zero, Vector2.zero, false);

            return UiBuilderHelper.CreateText(
                tile, "Value", "0", 24, Color.white,
                TextAnchor.LowerLeft,
                new Vector2(0.35f, 0.14f), new Vector2(0.95f, 0.56f), Vector2.zero, Vector2.zero);
        }

        private void SaveName(bool playSound)
        {
            if (_save == null || _nameInput == null) return;
            _save.SetPlayerName(_nameInput.text);
            _nameInput.text = _save.PlayerName;
            if (_saveConfirmText != null)
            {
                _saveConfirmText.text = $"Saved locally as \"{_save.PlayerName}\"";
            }
            if (playSound)
            {
                _audio?.PlayButton();
            }
            Refresh();
        }

        public void Show(bool focusNameField = false)
        {
            Refresh();
            _root?.gameObject.SetActive(true);
            if (_card != null) StartCoroutine(UiBuilderHelper.AnimatePopupIn(_card));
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

        public void Refresh()
        {
            if (_save == null) return;

            int av = _save.Data.driverAvatarId;
            if (_avatarPreview != null) _avatarPreview.sprite = ProceduralUiArt.GetAvatarSprite(av);
            for (int i = 0; i < _avatarRings.Length; i++)
            {
                if (_avatarRings[i] != null)
                {
                    _avatarRings[i].color = i == av ? Constants.SunshineYellow : new Color(1f, 1f, 1f, 0.22f);
                }
            }

            if (_nameInput != null && !_nameInput.isFocused)
            {
                _nameInput.text = _save.PlayerName;
            }

            int dlv = _save.GetDriverLevel();
            if (_rankHeaderText != null)
            {
                _rankHeaderText.text = $"Lv.{dlv} • {_save.GetDriverRankTitle()}";
            }
            if (_xpFillRt != null)
            {
                _xpFillRt.anchorMax = new Vector2(Mathf.Lerp(0.10f, 1f, _save.GetDriverLevelProgress01()), 1f);
            }

            int totalStars = _save.GetTotalStars();
            int completed = _save.GetCompletedLevelCount();
            int pct = Mathf.RoundToInt((completed / (float)Constants.StarterLevelCount) * 100f);

            if (_starsStatText != null) _starsStatText.text = $"{totalStars} / {Constants.StarterLevelCount * 3}";
            if (_levelsStatText != null) _levelsStatText.text = $"{completed} / {Constants.StarterLevelCount}";
            if (_progressStatText != null) _progressStatText.text = $"{pct}%";
            if (_coinsStatText != null) _coinsStatText.text = _save.Data.coins.ToString();
        }
    }
}
