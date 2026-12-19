using System;
using System.Collections;
using JamOut.Core;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class WinPopup : MonoBehaviour
    {
        public event Action OnNextClicked;
        public event Action OnDoubleCoinsClicked;
        public event Action OnHomeClicked;

        private RectTransform _root;
        private RectTransform _card;
        private Text _titleText;
        private Text _subStatsText;
        private Text _coinsText;
        private Text _unlockNoteText;
        private Button _doubleBtn;
        private readonly Image[] _starImages = new Image[3];
        private bool _doubledClaimed;
        private AudioHapticsManager _audio;

        public void BuildIfNeeded(Transform canvasRoot, AudioHapticsManager audio = null)
        {
            _audio = audio;
            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "WinPopup", new Color(0.05f, 0.08f, 0.24f, 0.74f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            _card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", Constants.SunshineYellow, new Color(0.14f, 0.34f, 0.84f, 1f),
                new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.84f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                _card, "RainbowTop",
                new Vector2(0.015f, 0.976f), new Vector2(0.985f, 0.992f), Vector2.zero, Vector2.zero);

            UiBuilderHelper.CreateSpriteImage(
                _card, "StarGlow", ProceduralUiArt.GetSoftGlowSprite(),
                new Vector2(0.15f, 0.56f), new Vector2(0.85f, 0.90f),
                Vector2.zero, Vector2.zero, new Color(1f, 0.86f, 0.18f, 0.34f));

            _titleText = UiBuilderHelper.CreateText(
                _card, "Title", "LEVEL 1 CLEARED!", 38, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.96f), Vector2.zero, Vector2.zero);

            // 3 Animated Star Icons
            for (int i = 0; i < 3; i++)
            {
                float x0 = 0.17f + i * 0.22f;
                float x1 = x0 + 0.20f;
                float yBot = i == 1 ? 0.65f : 0.62f;
                float yTop = yBot + 0.18f;
                RectTransform st = UiBuilderHelper.CreateSpriteImage(
                    _card, $"WinStar_{i}", ProceduralUiArt.GetIconSprite(UiIconKind.StarOutline),
                    new Vector2(x0, yBot), new Vector2(x1, yTop),
                    Vector2.zero, Vector2.zero, new Color(0.24f, 0.30f, 0.56f, 0.75f));
                _starImages[i] = st.GetComponent<Image>();
            }

            // Completion summary (Time + Remaining Moves + Stars earned)
            RectTransform statBar = UiBuilderHelper.CreateRoundedPanel(
                _card, "WinStatsBox", new Color(0.09f, 0.18f, 0.52f, 0.95f),
                new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.59f), Vector2.zero, Vector2.zero,
                glossy: false, raycastTarget: false, addShadow: false);
            _subStatsText = UiBuilderHelper.CreateText(
                statBar, "WinStatsText", "Time: 10.5s  •  Moves Left: 4  •  3/3 Stars", 21, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero, false);

            RectTransform coinRewardRow = UiBuilderHelper.CreatePillPanel(
                _card, "CoinRewardPill", new Color(0.10f, 0.16f, 0.36f, 0.96f),
                new Vector2(0.24f, 0.37f), new Vector2(0.76f, 0.465f), Vector2.zero, Vector2.zero, false);
            UiBuilderHelper.CreateSpriteImage(
                coinRewardRow, "CoinRewardIcon", ProceduralUiArt.GetGoldenCoinSprite(),
                new Vector2(0.08f, 0.08f), new Vector2(0.30f, 0.92f), Vector2.zero, Vector2.zero, Color.white);
            _coinsText = UiBuilderHelper.CreateText(
                coinRewardRow, "CoinsReward", "+25 COINS", 28, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.30f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);

            _unlockNoteText = UiBuilderHelper.CreateText(
                _card, "UnlockNote", "", 20, Constants.SoftCyan,
                TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.31f), new Vector2(0.92f, 0.37f), Vector2.zero, Vector2.zero, false);

            _doubleBtn = UiBuilderHelper.CreateButton(
                _card, "DoubleCoinsBtn", "2X COINS (AD)", Constants.VibrantOrange, Color.white, 26,
                new Vector2(0.12f, 0.19f), new Vector2(0.88f, 0.30f), Vector2.zero, Vector2.zero,
                () =>
                {
                    if (_doubledClaimed) return;
                    OnDoubleCoinsClicked?.Invoke();
                },
                UiIconKind.Coin);

            UiBuilderHelper.CreateButton(
                _card, "WinHomeBtn", "HOME", Constants.BrightPurple, Color.white, 26,
                new Vector2(0.08f, 0.045f), new Vector2(0.38f, 0.165f), Vector2.zero, Vector2.zero,
                () => OnHomeClicked?.Invoke(), UiIconKind.Home);

            UiBuilderHelper.CreateButton(
                _card, "NextBtn", "NEXT LEVEL", Constants.MintGreen, Color.white, 30,
                new Vector2(0.41f, 0.045f), new Vector2(0.92f, 0.165f), Vector2.zero, Vector2.zero,
                () => OnNextClicked?.Invoke(), UiIconKind.Play);

            _root.gameObject.SetActive(false);
        }

        public void Show(
            int levelId,
            int stars,
            int baseCoins,
            float completionSec,
            int movesRemaining,
            bool canShowRewarded,
            string playerName = null,
            string unlockBanner = null)
        {
            _doubledClaimed = false;
            int clampedStars = Mathf.Clamp(stars, 1, 3);

            if (_titleText != null)
            {
                _titleText.text = string.IsNullOrEmpty(playerName)
                    ? $"LEVEL {levelId} CLEARED!"
                    : $"LEVEL {levelId} CLEARED, {playerName.ToUpperInvariant()}!";
            }
            if (_subStatsText != null)
            {
                _subStatsText.text = $"Time: {completionSec:F1}s  •  Moves Left: {movesRemaining}  •  {clampedStars}/3 Stars";
            }
            if (_coinsText != null)
            {
                _coinsText.text = $"+{baseCoins} COINS";
            }
            if (_unlockNoteText != null)
            {
                _unlockNoteText.text = unlockBanner ?? "";
            }
            if (_doubleBtn != null)
            {
                _doubleBtn.gameObject.SetActive(canShowRewarded);
                _doubleBtn.interactable = true;
            }

            // Reset stars before animated sequence
            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] != null)
                {
                    _starImages[i].sprite = ProceduralUiArt.GetIconSprite(UiIconKind.StarOutline);
                    _starImages[i].color = new Color(0.24f, 0.30f, 0.56f, 0.75f);
                    _starImages[i].transform.localScale = Vector3.one * 0.85f;
                }
            }

            _root?.gameObject.SetActive(true);
            if (_card != null) StartCoroutine(UiBuilderHelper.AnimatePopupIn(_card));
            StartCoroutine(AnimateStarsOneByOne(clampedStars));
        }

        private IEnumerator AnimateStarsOneByOne(int earnedCount)
        {
            yield return new WaitForSecondsRealtime(0.18f);
            for (int i = 0; i < earnedCount && i < _starImages.Length; i++)
            {
                Image starImg = _starImages[i];
                if (starImg != null)
                {
                    starImg.sprite = ProceduralUiArt.GetIconSprite(UiIconKind.StarFilled);
                    starImg.color = Constants.SunshineYellow;
                    _audio?.PlayStar(i);

                    float dur = 0.22f;
                    float t = 0f;
                    while (t < dur)
                    {
                        t += Time.unscaledDeltaTime;
                        float u = Mathf.Clamp01(t / dur);
                        float scale = u < 0.65f
                            ? Mathf.Lerp(0.3f, 1.30f, u / 0.65f)
                            : Mathf.Lerp(1.30f, 1.0f, (u - 0.65f) / 0.35f);
                        starImg.transform.localScale = Vector3.one * scale;
                        yield return null;
                    }
                    starImg.transform.localScale = Vector3.one;
                }
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }

        public void MarkDoubled(int totalCoins)
        {
            _doubledClaimed = true;
            if (_coinsText != null) _coinsText.text = $"+{totalCoins} COINS (2X!)";
            if (_doubleBtn != null) _doubleBtn.interactable = false;
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }
    }
}
