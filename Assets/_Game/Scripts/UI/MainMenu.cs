using System;
using System.Collections.Generic;
using JamOut.Core;
using JamOut.Meta;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class MainMenu : MonoBehaviour
    {
        public event Action OnSkinChanged;
        public event Action OnClosed;

        private RectTransform _root;
        private Text _titleText;
        private Text _dailyStatusText;
        private Button _dailyBtn;
        private readonly List<Text> _skinLabels = new List<Text>();

        private SaveManager _save;
        private SkinManager _skins;
        private DailyReward _daily;
        private AdManager _ads;
        private AudioHapticsManager _audio;

        public void BuildIfNeeded(Transform canvasRoot, SaveManager save, SkinManager skins, DailyReward daily, AdManager ads, AudioHapticsManager audio)
        {
            _save = save;
            _skins = skins;
            _daily = daily;
            _ads = ads;
            _audio = audio;

            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "SkinsAndDailyMenu", new Color(0.10f, 0.08f, 0.28f, 0.68f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", new Color(1.00f, 0.82f, 0.16f, 1f), new Color(0.32f, 0.18f, 0.72f, 1f),
                new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                card, "RainbowTop",
                new Vector2(0.01f, 0.975f), new Vector2(0.99f, 0.992f), Vector2.zero, Vector2.zero);

            _titleText = UiBuilderHelper.CreateText(
                card, "Title", "GARAGE & DAILY", 34, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.89f), new Vector2(0.95f, 0.97f), Vector2.zero, Vector2.zero);

            _dailyBtn = UiBuilderHelper.CreateButton(
                card, "DailyBtn", "CLAIM DAILY", new Color(1.00f, 0.60f, 0.08f, 1f), Color.white, 26,
                new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.88f), Vector2.zero, Vector2.zero,
                () =>
                {
                    int gained = _daily.TryClaim();
                    if (gained > 0)
                    {
                        _audio?.PlayCoin();
                        Refresh();
                    }
                    else
                    {
                        _audio?.PlayButton();
                    }
                });
            _dailyStatusText = _dailyBtn.GetComponentInChildren<Text>();

            _skinLabels.Clear();
            for (int i = 0; i < _skins.Skins.Count; i++)
            {
                int skinIndex = i;
                int row = i / 2;
                int col = i % 2;
                float x0 = col == 0 ? 0.06f : 0.52f;
                float x1 = col == 0 ? 0.48f : 0.94f;
                float yTop = 0.76f - row * 0.125f;
                float yBot = yTop - 0.105f;

                Color tileCol = Constants.VehiclePalette[i % Constants.VehiclePalette.Length];
                Button b = UiBuilderHelper.CreateButton(
                    card, $"Skin_{i}", _skins.Skins[i].name, tileCol, Color.white, 20,
                    new Vector2(x0, yBot), new Vector2(x1, yTop), Vector2.zero, Vector2.zero,
                    () => OnSkinClicked(skinIndex));
                _skinLabels.Add(b.GetComponentInChildren<Text>());
            }

            UiBuilderHelper.CreateButton(
                card, "CloseBtn", "BACK TO GAME ▶", new Color(0.16f, 0.84f, 0.44f, 1f), Color.white, 30,
                new Vector2(0.16f, 0.03f), new Vector2(0.84f, 0.11f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnClosed?.Invoke();
                });

            _root.gameObject.SetActive(false);
        }

        private void OnSkinClicked(int skinId)
        {
            _audio?.PlayButton();
            if (_skins.IsUnlocked(skinId))
            {
                _skins.SelectSkin(skinId);
                Refresh();
                OnSkinChanged?.Invoke();
                return;
            }

            if (_skins.TryUnlockWithCoins(skinId))
            {
                Refresh();
                OnSkinChanged?.Invoke();
                return;
            }

            _ads?.ShowRewarded($"unlock_skin_{skinId}", () =>
            {
                _skins.UnlockWithRewardedAd(skinId);
                Refresh();
                OnSkinChanged?.Invoke();
            });
        }

        public void Show()
        {
            Refresh();
            _root?.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        private void Refresh()
        {
            if (_titleText != null && _save != null)
            {
                _titleText.text = $"{_save.PlayerName.ToUpperInvariant()}'S GARAGE";
            }
            if (_daily != null && _dailyStatusText != null && _dailyBtn != null)
            {
                bool canClaim = _daily.CanClaimToday();
                _dailyStatusText.text = canClaim
                    ? $"DAY {_daily.CurrentStreakDay + 1}: CLAIM +{_daily.NextRewardAmount} COINS!"
                    : $"STREAK DAY {_daily.CurrentStreakDay}/7 CLAIMED";
                _dailyBtn.interactable = canClaim;
            }

            for (int i = 0; i < _skinLabels.Count && i < _skins.Skins.Count; i++)
            {
                SkinSetDefinition def = _skins.Skins[i];
                if (_skins.ActiveSkinId == def.id)
                {
                    _skinLabels[i].text = $"{def.name}\n[EQUIPPED ✓]";
                }
                else if (_skins.IsUnlocked(def.id))
                {
                    _skinLabels[i].text = $"{def.name}\n[SELECT]";
                }
                else
                {
                    _skinLabels[i].text = $"{def.name}\n{def.coinCost}c / AD";
                }
            }
        }
    }
}
