using System;
using JamOut.Core;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class WelcomeScreen : MonoBehaviour
    {
        public event Action<string, int> OnStartGameClicked;

        private RectTransform _root;
        private InputField _nameInput;
        private Image _previewAvatar;
        private readonly Image[] _avatarRings = new Image[6];
        private int _selectedAvatar;
        private AudioHapticsManager _audio;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void BuildIfNeeded(Transform canvasRoot, SaveManager save, AudioHapticsManager audio)
        {
            _audio = audio;
            if (_root != null) return;

            _root = UiBuilderHelper.CreateGradientBackdrop(
                canvasRoot, "WelcomeScreen",
                Constants.BrightPurple, Constants.ElectricBlue,
                Vector2.zero, Vector2.one);

            UiBuilderHelper.CreateRainbowBar(
                _root, "WelcomeRainbowTop",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -14f), Vector2.zero);

            Sprite logoSprite = Resources.Load<Sprite>("Art/TurboJam_Logo");
            if (logoSprite != null)
            {
                UiBuilderHelper.CreateSpriteImage(
                    _root, "WelcomeLogo", logoSprite,
                    new Vector2(0.18f, 0.74f), new Vector2(0.82f, 0.95f),
                    Vector2.zero, Vector2.zero);
            }

            RectTransform card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", Constants.SunshineYellow, new Color(0.14f, 0.22f, 0.62f, 0.96f),
                new Vector2(0.07f, 0.14f), new Vector2(0.93f, 0.73f), 8f);

            UiBuilderHelper.CreateText(
                card, "WelcomeTitle", "Welcome, Driver!", 46, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateText(
                card, "WelcomeSubtitle", "Pick your badge & enter your name to hit the road!", 22, new Color(0.86f, 0.95f, 1f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero, false);

            RectTransform previewHolder = UiBuilderHelper.CreateSpriteImage(
                card, "WelcomeAvatarPreview", ProceduralUiArt.GetAvatarSprite(0),
                new Vector2(0.39f, 0.54f), new Vector2(0.61f, 0.71f),
                Vector2.zero, Vector2.zero);
            _previewAvatar = previewHolder.GetComponent<Image>();

            // 6 clickable avatar choices
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                float x0 = 0.08f + i * 0.145f;
                float x1 = x0 + 0.125f;
                RectTransform ring = UiBuilderHelper.CreateRoundedPanel(
                    card, $"AvatarSlot_{i}", i == 0 ? Constants.SunshineYellow : new Color(1f, 1f, 1f, 0.25f),
                    new Vector2(x0, 0.42f), new Vector2(x1, 0.52f),
                    Vector2.zero, Vector2.zero, false, true, false);
                _avatarRings[i] = ring.GetComponent<Image>();

                Button btn = ring.gameObject.AddComponent<Button>();
                btn.targetGraphic = _avatarRings[i];
                ring.gameObject.AddComponent<ButtonBounce>();
                btn.onClick.AddListener(() => SelectAvatar(idx));

                UiBuilderHelper.CreateSpriteImage(
                    ring, "AvatarImg", ProceduralUiArt.GetAvatarSprite(i),
                    new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f),
                    Vector2.zero, Vector2.zero);
            }

            _nameInput = UiBuilderHelper.CreateInputField(
                card, "WelcomeNameInput", "Enter your driver name...", 28, Constants.MaxPlayerNameLength,
                new Color(0.09f, 0.14f, 0.42f, 1f), Color.white,
                new Vector2(0.10f, 0.25f), new Vector2(0.90f, 0.37f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateButton(
                card, "WelcomeStartBtn", "START GAME", Constants.MintGreen, Color.white, 34,
                new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.20f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    OnStartGameClicked?.Invoke(_nameInput != null ? _nameInput.text : Constants.DefaultPlayerName, _selectedAvatar);
                },
                UiIconKind.Play);

            UiBuilderHelper.CreateText(
                _root, "WelcomeStudioFooter", Constants.StudioFullCredit, 22, new Color(0.90f, 0.95f, 1f, 0.85f),
                TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.05f), new Vector2(0.90f, 0.10f), Vector2.zero, Vector2.zero);

            if (save != null)
            {
                SelectAvatar(save.Data.driverAvatarId);
                if (!string.IsNullOrEmpty(save.Data.playerName) && save.Data.playerName != Constants.DefaultPlayerName)
                {
                    _nameInput.text = save.PlayerName;
                }
            }

            _root.gameObject.SetActive(false);
        }

        private void SelectAvatar(int index)
        {
            _audio?.PlayButton();
            _selectedAvatar = Mathf.Clamp(index, 0, 5);
            if (_previewAvatar != null)
            {
                _previewAvatar.sprite = ProceduralUiArt.GetAvatarSprite(_selectedAvatar);
            }
            for (int i = 0; i < _avatarRings.Length; i++)
            {
                if (_avatarRings[i] != null)
                {
                    _avatarRings[i].color = i == _selectedAvatar
                        ? Constants.SunshineYellow
                        : new Color(1f, 1f, 1f, 0.25f);
                }
            }
        }

        public void Show(SaveManager save)
        {
            if (save != null && _nameInput != null)
            {
                _nameInput.text = save.Data.playerName == Constants.DefaultPlayerName ? "" : save.PlayerName;
                SelectAvatar(save.Data.driverAvatarId);
            }
            _root?.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }
    }
}
