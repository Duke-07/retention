using System;
using System.Collections.Generic;
using JamOut.Core;
using JamOut.Meta;
using JamOut.Services;
using JamOut.Vehicles;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public sealed class MainMenu : MonoBehaviour
    {
        public event Action OnSkinChanged;
        public event Action OnClosed;

        private RectTransform _root;
        private RectTransform _card;
        private Text _titleText;
        private Text _categoryLabelText;
        private Text _equipCategoryBtnText;
        private Text _dailyStatusText;
        private Button _dailyBtn;
        private RawImage _previewRawImg;
        private readonly List<Text> _skinLabels = new List<Text>();

        private SaveManager _save;
        private SkinManager _skins;
        private DailyReward _daily;
        private AdManager _ads;
        private AudioHapticsManager _audio;

        private int _previewCategoryIndex;
        private RenderTexture _previewRt;
        private Camera _previewCam;
        private GameObject _showroomStage;
        private Vehicle _showroomVehicle;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public void BuildIfNeeded(
            Transform canvasRoot,
            SaveManager save,
            SkinManager skins,
            DailyReward daily,
            AdManager ads,
            AudioHapticsManager audio)
        {
            _save = save;
            _skins = skins;
            _daily = daily;
            _ads = ads;
            _audio = audio;

            if (_root != null) return;

            _root = UiBuilderHelper.CreatePanel(
                canvasRoot, "SkinsAndDailyMenu", new Color(0.06f, 0.08f, 0.28f, 0.80f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            _card = UiBuilderHelper.CreateBorderedCard(
                _root, "Card", Constants.SunshineYellow, new Color(0.18f, 0.16f, 0.56f, 1f),
                new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f), 8f);

            UiBuilderHelper.CreateRainbowBar(
                _card, "RainbowTop",
                new Vector2(0.015f, 0.978f), new Vector2(0.985f, 0.992f), Vector2.zero, Vector2.zero);

            _titleText = UiBuilderHelper.CreateText(
                _card, "Title", "GARAGE & 3D CARS", 34, Constants.SunshineYellow,
                TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.91f), new Vector2(0.94f, 0.975f), Vector2.zero, Vector2.zero);

            // Live 3D Vehicle Turntable Display
            RectTransform stageFrame = UiBuilderHelper.CreateRoundedPanel(
                _card, "ShowroomBox", new Color(0.10f, 0.18f, 0.48f, 1f),
                new Vector2(0.08f, 0.65f), new Vector2(0.92f, 0.90f), Vector2.zero, Vector2.zero,
                glossy: true, raycastTarget: false, addShadow: true);

            var rawGo = new GameObject("PreviewRawImage", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(stageFrame, false);
            var rawRt = rawGo.GetComponent<RectTransform>();
            rawRt.anchorMin = new Vector2(0.06f, 0.22f);
            rawRt.anchorMax = new Vector2(0.94f, 0.96f);
            rawRt.offsetMin = Vector2.zero;
            rawRt.offsetMax = Vector2.zero;
            _previewRawImg = rawGo.GetComponent<RawImage>();
            _previewRawImg.raycastTarget = false;

            UiBuilderHelper.CreateButton(
                stageFrame, "PrevCategoryBtn", "<", Constants.ElectricBlue, Color.white, 28,
                new Vector2(0.03f, 0.36f), new Vector2(0.16f, 0.72f), Vector2.zero, Vector2.zero,
                () => CycleCategory(-1));

            UiBuilderHelper.CreateButton(
                stageFrame, "NextCategoryBtn", ">", Constants.ElectricBlue, Color.white, 28,
                new Vector2(0.84f, 0.36f), new Vector2(0.97f, 0.72f), Vector2.zero, Vector2.zero,
                () => CycleCategory(1));

            _categoryLabelText = UiBuilderHelper.CreateText(
                stageFrame, "CategoryNameText", "Sports Car (1/10)", 22, Color.white,
                TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.03f), new Vector2(0.56f, 0.23f), Vector2.zero, Vector2.zero);

            Button equipBtn = UiBuilderHelper.CreateButton(
                stageFrame, "EquipCategoryBtn", "SET FAVORITE", Constants.MintGreen, Color.white, 17,
                new Vector2(0.58f, 0.03f), new Vector2(0.96f, 0.22f), Vector2.zero, Vector2.zero,
                ToggleFavoriteCategory);
            _equipCategoryBtnText = equipBtn.GetComponentInChildren<Text>();

            // Daily Bonus Gift Row
            _dailyBtn = UiBuilderHelper.CreateButton(
                _card, "DailyBtn", "CLAIM DAILY", Constants.CoralPink, Color.white, 22,
                new Vector2(0.08f, 0.565f), new Vector2(0.92f, 0.635f), Vector2.zero, Vector2.zero,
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
                },
                UiIconKind.Coin);
            _dailyStatusText = _dailyBtn.GetComponentInChildren<Text>();

            // 10 Skins & Milestone Special Designs Grid (2 cols x 5 rows)
            _skinLabels.Clear();
            for (int i = 0; i < _skins.Skins.Count; i++)
            {
                int skinIndex = i;
                int row = i / 2;
                int col = i % 2;
                float x0 = col == 0 ? 0.06f : 0.515f;
                float x1 = col == 0 ? 0.485f : 0.94f;
                float yTop = 0.545f - row * 0.086f;
                float yBot = yTop - 0.076f;

                Color tileCol = Constants.VehiclePalette[i % Constants.VehiclePalette.Length];
                Button b = UiBuilderHelper.CreateButton(
                    _card, $"Skin_{i}", _skins.Skins[i].name, tileCol, Color.white, 17,
                    new Vector2(x0, yBot), new Vector2(x1, yTop), Vector2.zero, Vector2.zero,
                    () => OnSkinClicked(skinIndex));
                _skinLabels.Add(b.GetComponentInChildren<Text>());
            }

            UiBuilderHelper.CreateButton(
                _card, "CloseBtn", "BACK", Constants.MintGreen, Color.white, 28,
                new Vector2(0.20f, 0.025f), new Vector2(0.80f, 0.095f), Vector2.zero, Vector2.zero,
                () =>
                {
                    _audio?.PlayButton();
                    Hide();
                    OnClosed?.Invoke();
                },
                UiIconKind.BackArrow);

            _root.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (IsOpen && _showroomVehicle != null)
            {
                _showroomVehicle.transform.Rotate(Vector3.up, Time.unscaledDeltaTime * 36f, Space.World);
            }
        }

        private void CycleCategory(int delta)
        {
            _audio?.PlayButton();
            _previewCategoryIndex = (_previewCategoryIndex + delta + Vehicle.CategoryCount) % Vehicle.CategoryCount;
            UpdateShowroomVehicle();
            Refresh();
        }

        private void ToggleFavoriteCategory()
        {
            _audio?.PlayButton();
            if (_skins == null) return;
            int next = _skins.PreferredCarCategory == _previewCategoryIndex ? -1 : _previewCategoryIndex;
            _skins.SetPreferredCarCategory(next);
            OnSkinChanged?.Invoke();
            Refresh();
        }

        private void OnSkinClicked(int skinId)
        {
            _audio?.PlayButton();
            if (_skins.IsUnlocked(skinId))
            {
                _skins.SelectSkin(skinId);
                UpdateShowroomVehicle();
                Refresh();
                OnSkinChanged?.Invoke();
                return;
            }

            if (_skins.TryUnlockWithCoins(skinId))
            {
                _audio?.PlayUnlock();
                UpdateShowroomVehicle();
                Refresh();
                OnSkinChanged?.Invoke();
                return;
            }

            _ads?.ShowRewarded($"unlock_skin_{skinId}", () =>
            {
                _skins.UnlockWithRewardedAd(skinId);
                _audio?.PlayUnlock();
                UpdateShowroomVehicle();
                Refresh();
                OnSkinChanged?.Invoke();
            });
        }

        public void Show()
        {
            if (_skins != null && _skins.PreferredCarCategory >= 0)
            {
                _previewCategoryIndex = _skins.PreferredCarCategory;
            }
            EnsureShowroomStage();
            UpdateShowroomVehicle();
            Refresh();
            _root?.gameObject.SetActive(true);
            if (_card != null) StartCoroutine(UiBuilderHelper.AnimatePopupIn(_card));
        }

        public void Hide()
        {
            if (_showroomStage != null) _showroomStage.SetActive(false);
            _root?.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_previewRt != null)
            {
                _previewRt.Release();
                Destroy(_previewRt);
                _previewRt = null;
            }
            if (_showroomStage != null)
            {
                Destroy(_showroomStage);
                _showroomStage = null;
            }
        }

        private void EnsureShowroomStage()
        {
            if (_showroomStage != null)
            {
                _showroomStage.SetActive(true);
                return;
            }

            _showroomStage = new GameObject("GarageShowroomStage");
            _showroomStage.transform.position = new Vector3(-600f, -50f, -600f);

            var camGo = new GameObject("ShowroomCam");
            camGo.transform.SetParent(_showroomStage.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 3.2f, -4.4f);
            camGo.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = new Color(0.10f, 0.18f, 0.48f, 1f);
            _previewCam.orthographic = true;
            _previewCam.orthographicSize = 1.95f;

            _previewRt = new RenderTexture(360, 220, 16, RenderTextureFormat.ARGB32)
            {
                name = "GaragePreviewRT"
            };
            _previewCam.targetTexture = _previewRt;
            if (_previewRawImg != null)
            {
                _previewRawImg.texture = _previewRt;
            }

            // Turntable disc
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.transform.SetParent(_showroomStage.transform, false);
            disc.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            disc.transform.localScale = new Vector3(3.6f, 0.12f, 3.6f);
            Collider discCol = disc.GetComponent<Collider>();
            if (discCol != null) Destroy(discCol);
            Renderer discR = disc.GetComponent<Renderer>();
            if (discR != null)
            {
                discR.sharedMaterial = VehicleSkin.GetSharedBodyMaterial();
                VehicleSkin.ApplyColor(discR, new Color(0.24f, 0.56f, 0.96f, 1f));
            }

            var vGo = new GameObject("ShowroomVehicle");
            vGo.transform.SetParent(_showroomStage.transform, false);
            vGo.transform.localPosition = Vector3.zero;
            vGo.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            vGo.AddComponent<BoxCollider>();
            _showroomVehicle = vGo.AddComponent<Vehicle>();
        }

        private void UpdateShowroomVehicle()
        {
            if (_showroomVehicle == null) return;
            VehicleCategory cat = (VehicleCategory)Mathf.Clamp(_previewCategoryIndex, 0, Vehicle.CategoryCount - 1);
            SkinSetDefinition activeSkin = _skins != null ? _skins.GetActiveSkin() : null;
            Color col = VehicleSkin.ResolveVehicleColor("car", _previewCategoryIndex, activeSkin, _skins != null && _skins.UseIndianTrafficTheme);
            _showroomVehicle.ConfigureShowroomPreview(cat, col, 1.0f, _skins != null && _skins.UseIndianTrafficTheme);
        }

        private void Refresh()
        {
            if (_titleText != null && _save != null)
            {
                _titleText.text = $"{_save.PlayerName.ToUpperInvariant()}'S GARAGE";
            }

            if (_categoryLabelText != null)
            {
                string catName = Vehicle.CategoryDisplayNames[_previewCategoryIndex];
                _categoryLabelText.text = $"{catName} ({_previewCategoryIndex + 1}/{Vehicle.CategoryCount})";
            }

            if (_equipCategoryBtnText != null && _skins != null)
            {
                bool isFav = _skins.PreferredCarCategory == _previewCategoryIndex;
                _equipCategoryBtnText.text = isFav ? "FAVORITE ✓" : "SET LEAD CAR";
            }

            if (_daily != null && _dailyStatusText != null && _dailyBtn != null)
            {
                bool canClaim = _daily.CanClaimToday();
                _dailyStatusText.text = canClaim
                    ? $"DAY {_daily.CurrentStreakDay + 1} GIFT: +{_daily.NextRewardAmount} COINS!"
                    : $"DAILY GIFT CLAIMED ({_daily.CurrentStreakDay}/7)";
                _dailyBtn.interactable = canClaim;
            }

            for (int i = 0; i < _skinLabels.Count && i < _skins.Skins.Count; i++)
            {
                SkinSetDefinition def = _skins.Skins[i];
                string badge = def.rarity == SkinRarity.Standard ? "" : $" [{def.rarity.ToString().ToUpperInvariant()}]";
                if (_skins.ActiveSkinId == def.id)
                {
                    _skinLabels[i].text = $"{def.name}{badge}\nEQUIPPED ✓";
                }
                else if (_skins.IsUnlocked(def.id))
                {
                    _skinLabels[i].text = $"{def.name}{badge}\nSELECT";
                }
                else if (def.requiredLevel > 0)
                {
                    _skinLabels[i].text = $"{def.name}{badge}\nLV{def.requiredLevel} OR {def.coinCost}c";
                }
                else
                {
                    _skinLabels[i].text = $"{def.name}\n{def.coinCost} COINS";
                }
            }
        }
    }
}
