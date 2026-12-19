using System;
using System.Collections.Generic;
using JamOut.Core;
using JamOut.Levels;
using JamOut.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class LevelSelectScreen : MonoBehaviour
    {
        public event Action<int> OnLevelSelected;
        public event Action OnBackClicked;

        private RectTransform _root;
        private Text _starsHeaderText;
        private Text _worldBannerText;
        private ScrollRect _scrollRect;
        private RectTransform _contentRoot;
        private readonly Button[] _worldTabs = new Button[4];
        private readonly List<GameObject> _spawnedNodes = new List<GameObject>();

        private SaveManager _save;
        private AudioHapticsManager _audio;
        private int _selectedWorld;
        private int _highlightUnlockedLevel;

        private static readonly (int start, int end, string title, string diff, Color color)[] Worlds =
        {
            (1, 40, "SUNNY SUBURBS", "EASY", Constants.MintGreen),
            (41, 90, "CANDY HARBOR", "MEDIUM", Constants.ElectricBlue),
            (91, 145, "TWILIGHT CITY", "HARD", Constants.BrightPurple),
            (146, 200, "ROYAL GRAND PRIX", "EXPERT", Constants.VibrantOrange),
        };

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void BuildIfNeeded(Transform canvasRoot, SaveManager save, AudioHapticsManager audio)
        {
            _save = save;
            _audio = audio;
            if (_root != null) return;

            _root = UiBuilderHelper.CreateGradientBackdrop(
                canvasRoot, "LevelSelectScreen",
                Constants.BrightPurple, Constants.ElectricBlue,
                Vector2.zero, Vector2.one);

            UiBuilderHelper.CreateRainbowBar(
                _root, "LevelSelectRainbow",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -12f), Vector2.zero);

            // Top bar
            RectTransform topBar = UiBuilderHelper.CreatePanel(
                _root, "LevelSelectTopBar", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -126f), new Vector2(-20f, -22f), false);

            UiBuilderHelper.CreateButton(
                topBar, "LevelSelectBackBtn", "BACK", Constants.CoralPink, Color.white, 22,
                new Vector2(0f, 0.10f), new Vector2(0.24f, 0.90f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnBackClicked?.Invoke();
                },
                UiIconKind.BackArrow);

            UiBuilderHelper.CreateText(
                topBar, "LevelSelectTitle", "LEVELS", 38, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.10f), new Vector2(0.68f, 0.90f), Vector2.zero, Vector2.zero);

            RectTransform starsPill = UiBuilderHelper.CreateRoundedPanel(
                topBar, "StarsTotalPill", Constants.VibrantOrange,
                new Vector2(0.69f, 0.10f), new Vector2(1f, 0.90f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);
            UiBuilderHelper.CreateSpriteImage(
                starsPill, "StarIcon", ProceduralUiArt.GetIconSprite(UiIconKind.StarFilled),
                new Vector2(0.08f, 0.20f), new Vector2(0.36f, 0.80f), Vector2.zero, Vector2.zero, Constants.SunshineYellow);
            _starsHeaderText = UiBuilderHelper.CreateText(
                starsPill, "StarsTotalText", "0", 24, Color.white,
                TextAnchor.MiddleLeft,
                new Vector2(0.38f, 0.10f), new Vector2(0.95f, 0.90f), Vector2.zero, Vector2.zero);

            // 4 World Selector Tabs
            RectTransform tabsRow = UiBuilderHelper.CreatePanel(
                _root, "WorldTabsRow", new Color(0f, 0f, 0f, 0f),
                new Vector2(0.03f, 0.84f), new Vector2(0.97f, 0.91f), Vector2.zero, Vector2.zero, false);

            for (int w = 0; w < 4; w++)
            {
                int worldIdx = w;
                float x0 = w * 0.25f + 0.008f;
                float x1 = (w + 1) * 0.25f - 0.008f;
                _worldTabs[w] = UiBuilderHelper.CreateButton(
                    tabsRow, $"WorldTab_{w}", $"WORLD {w + 1}\n{Worlds[w].diff}", Worlds[w].color, Color.white, 17,
                    new Vector2(x0, 0f), new Vector2(x1, 1f), Vector2.zero, Vector2.zero,
                    () =>
                    {
                        _audio?.PlayButton();
                        SelectWorld(worldIdx);
                    });
            }

            // World Banner Header
            RectTransform banner = UiBuilderHelper.CreateRoundedPanel(
                _root, "WorldBannerCard", new Color(0.14f, 0.20f, 0.56f, 0.95f),
                new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.83f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);
            _worldBannerText = UiBuilderHelper.CreateText(
                banner, "WorldBannerText", "WORLD 1 • SUNNY SUBURBS (LEVELS 1-40) • EASY", 22, Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero);

            // Scrollable Viewport & Content
            RectTransform scrollArea = UiBuilderHelper.CreateRoundedPanel(
                _root, "LevelScrollBox", new Color(0.08f, 0.12f, 0.36f, 0.88f),
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.755f), Vector2.zero, Vector2.zero,
                glossy: false, raycastTarget: true, addShadow: true);

            var scrollGo = new GameObject("ScrollRect", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(scrollArea, false);
            var srRt = scrollGo.GetComponent<RectTransform>();
            srRt.anchorMin = Vector2.zero;
            srRt.anchorMax = Vector2.one;
            srRt.offsetMin = new Vector2(10f, 10f);
            srRt.offsetMax = new Vector2(-10f, -10f);
            scrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _contentRoot = contentGo.GetComponent<RectTransform>();
            _contentRoot.anchorMin = new Vector2(0f, 1f);
            _contentRoot.anchorMax = new Vector2(1f, 1f);
            _contentRoot.pivot = new Vector2(0.5f, 1f);
            _contentRoot.anchoredPosition = Vector2.zero;

            _scrollRect = scrollGo.GetComponent<ScrollRect>();
            _scrollRect.viewport = srRt;
            _scrollRect.content = _contentRoot;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 35f;

            _root.gameObject.SetActive(false);
        }

        public void Show(int? focusLevel = null, int justUnlockedLevel = 0)
        {
            _highlightUnlockedLevel = justUnlockedLevel;
            int targetLv = focusLevel ?? (_save != null ? _save.Data.currentLevel : 1);
            int worldIdx = (int)LevelDifficulty.GetWorldForLevel(targetLv);
            SelectWorld(worldIdx);
            _root?.gameObject.SetActive(true);
            if (_highlightUnlockedLevel > 0)
            {
                _audio?.PlayUnlock();
            }
        }

        public void Hide()
        {
            _root?.gameObject.SetActive(false);
        }

        public void SelectWorld(int worldIndex)
        {
            _selectedWorld = Mathf.Clamp(worldIndex, 0, Worlds.Length - 1);
            for (int i = 0; i < _worldTabs.Length; i++)
            {
                if (_worldTabs[i] == null) continue;
                _worldTabs[i].transform.localScale = i == _selectedWorld ? Vector3.one * 1.06f : Vector3.one * 0.94f;
            }
            RebuildNodes();
        }

        private void RebuildNodes()
        {
            for (int i = 0; i < _spawnedNodes.Count; i++)
            {
                if (_spawnedNodes[i] != null) Destroy(_spawnedNodes[i]);
            }
            _spawnedNodes.Clear();

            var w = Worlds[_selectedWorld];
            if (_worldBannerText != null)
            {
                _worldBannerText.text = $"WORLD {_selectedWorld + 1} • {w.title} ({w.start}-{w.end}) • {w.diff}";
            }
            if (_starsHeaderText != null && _save != null)
            {
                _starsHeaderText.text = _save.GetTotalStars().ToString();
            }

            int unlockedMax = _save != null ? Mathf.Max(1, _save.Data.unlockedLevel) : 1;
            int currentLv = _save != null ? Mathf.Max(1, _save.Data.currentLevel) : 1;

            int count = w.end - w.start + 1;
            const int cols = 4;
            int rows = Mathf.CeilToInt(count / (float)cols);
            const float cellH = 190f;
            float totalH = rows * cellH + 36f;
            _contentRoot.sizeDelta = new Vector2(0f, totalH);

            for (int idx = 0; idx < count; idx++)
            {
                int levelId = w.start + idx;
                int row = idx / cols;
                int rawCol = idx % cols;
                // Winding snake path order (left-to-right even rows, right-to-left odd rows!)
                int col = (row % 2 == 0) ? rawCol : (cols - 1 - rawCol);

                bool unlocked = levelId <= unlockedMax;
                bool isCurrent = levelId == currentLv || levelId == _highlightUnlockedLevel;
                bool isBoss = levelId % 10 == 0;
                int stars = _save != null ? _save.GetStarsForLevel(levelId) : 0;

                float xMin = col * 0.25f + 0.02f;
                float xMax = (col + 1) * 0.25f - 0.02f;
                float yTop = -(row * cellH + 18f);
                float yBot = yTop - (cellH - 22f);

                Color nodeColor = !unlocked
                    ? new Color(0.24f, 0.28f, 0.44f, 0.90f)
                    : isCurrent
                    ? Constants.SunshineYellow
                    : isBoss
                    ? Constants.CoralPink
                    : w.color;

                Color textColor = isCurrent ? Constants.DeepNavyInk : Color.white;

                RectTransform nodeRt = UiBuilderHelper.CreateRoundedPanel(
                    _contentRoot, $"LevelNode_{levelId}", nodeColor,
                    new Vector2(xMin, 1f), new Vector2(xMax, 1f),
                    new Vector2(0f, yBot), new Vector2(0f, yTop),
                    glossy: true, raycastTarget: unlocked, addShadow: true);
                _spawnedNodes.Add(nodeRt.gameObject);

                Outline rim = nodeRt.gameObject.AddComponent<Outline>();
                rim.effectColor = isCurrent ? Color.white : new Color(1f, 1f, 1f, 0.65f);
                rim.effectDistance = isCurrent ? new Vector2(4f, -4f) : new Vector2(2f, -2f);

                if (unlocked)
                {
                    int capturedId = levelId;
                    Button btn = nodeRt.gameObject.AddComponent<Button>();
                    btn.targetGraphic = nodeRt.GetComponent<Image>();
                    nodeRt.gameObject.AddComponent<ButtonBounce>();
                    btn.onClick.AddListener(() =>
                    {
                        _audio?.PlayButton();
                        Hide();
                        OnLevelSelected?.Invoke(capturedId);
                    });

                    if (isBoss)
                    {
                        UiBuilderHelper.CreateText(
                            nodeRt, "BossTag", "BOSS", 15, Constants.DeepNavyInk,
                            TextAnchor.UpperCenter,
                            new Vector2(0.10f, 0.72f), new Vector2(0.90f, 0.95f), Vector2.zero, Vector2.zero, false);
                    }

                    UiBuilderHelper.CreateText(
                        nodeRt, "LvNum", levelId.ToString(), 34, textColor,
                        TextAnchor.MiddleCenter,
                        new Vector2(0.05f, 0.32f), new Vector2(0.95f, 0.84f), Vector2.zero, Vector2.zero, !isCurrent);

                    // 3 visual star slots at bottom of tile
                    for (int s = 0; s < 3; s++)
                    {
                        bool earned = s < stars;
                        float sx0 = 0.14f + s * 0.25f;
                        float sx1 = sx0 + 0.22f;
                        UiBuilderHelper.CreateSpriteImage(
                            nodeRt, $"Star_{s}",
                            ProceduralUiArt.GetIconSprite(earned ? UiIconKind.StarFilled : UiIconKind.StarOutline),
                            new Vector2(sx0, 0.08f), new Vector2(sx1, 0.34f),
                            Vector2.zero, Vector2.zero,
                            earned ? Constants.SunshineYellow : new Color(0.12f, 0.16f, 0.36f, 0.65f));
                    }

                    if (levelId == _highlightUnlockedLevel)
                    {
                        StartCoroutine(UiBuilderHelper.AnimatePopupIn(nodeRt));
                    }
                }
                else
                {
                    UiBuilderHelper.CreateText(
                        nodeRt, "LvNum", levelId.ToString(), 22, new Color(0.75f, 0.82f, 0.95f, 0.65f),
                        TextAnchor.UpperCenter,
                        new Vector2(0.10f, 0.54f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero, false);

                    UiBuilderHelper.CreateSpriteImage(
                        nodeRt, "LockIcon", ProceduralUiArt.GetIconSprite(UiIconKind.Lock),
                        new Vector2(0.30f, 0.16f), new Vector2(0.70f, 0.56f),
                        Vector2.zero, Vector2.zero, new Color(0.84f, 0.90f, 1f, 0.72f));
                }
            }

            if (_scrollRect != null)
            {
                _scrollRect.verticalNormalizedPosition = 1f;
            }
        }
    }
}
