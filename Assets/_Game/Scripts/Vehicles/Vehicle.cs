using System;
using System.Collections;
using System.Collections.Generic;
using JamOut.Grid;
using JamOut.Meta;
using UnityEngine;

namespace JamOut.Vehicles
{
    public enum VehicleCategory
    {
        Thar = 0,
        Fortuner = 1,
        Scorpio = 2,
        XUV700 = 3,
        Nexon = 4,
        Swift = 5,
        Creta = 6,
        LuxurySedan = 7,
        IndianTruck = 8,
        IndianTractor = 9,
        PickupTruck = 10,
        SportsCar = 11
    }

    [RequireComponent(typeof(BoxCollider))]
    public sealed class Vehicle : MonoBehaviour
    {
        public static readonly string[] CategoryDisplayNames =
        {
            "Thar 4x4",
            "Fortuner SUV",
            "Scorpio SUV",
            "XUV700 SUV",
            "Nexon Compact",
            "Swift Hatch",
            "Creta SUV",
            "Luxury Sedan",
            "Indian Truck",
            "Indian Tractor",
            "Pickup Truck",
            "Sports Car"
        };

        public const int CategoryCount = 12;

        public int VehicleId { get; private set; }
        public Direction Facing { get; private set; }
        public string VehicleType { get; private set; }
        public VehicleCategory Category { get; private set; }
        public bool IsBlocker { get; private set; }
        public int CellLength { get; private set; }
        public Vector3 HomeWorldPosition { get; private set; }
        public Color BodyColor => _baseColor;
        public bool IsAnimating => _animRoutine != null;

        private readonly List<Renderer> _tintedRenderers = new List<Renderer>();
        private readonly List<GameObject> _visualParts = new List<GameObject>();
        private MaterialPropertyBlock _mpb;
        private BoxCollider _collider;
        private Color _baseColor;
        private Coroutine _animRoutine;
        private bool _isHintHighlighted;
        private float _hintPhase;

        private static readonly Color GlassTintColor = new Color(0.18f, 0.44f, 0.66f, 1f);
        private static readonly Color HeadlightColor = new Color(1.00f, 0.96f, 0.46f, 1f);
        private static readonly Color DrlCyanColor = new Color(0.68f, 0.96f, 1.00f, 1f);
        private static readonly Color TaillightColor = new Color(1.00f, 0.16f, 0.22f, 1f);
        private static readonly Color TireRubberColor = new Color(0.12f, 0.13f, 0.16f, 1f);
        private static readonly Color RimSilverColor = new Color(0.86f, 0.90f, 0.95f, 1f);
        private static readonly Color ChromeTrimColor = new Color(0.92f, 0.94f, 0.98f, 1f);
        private static readonly Color AccentWhiteColor = new Color(0.98f, 0.99f, 1.00f, 1f);
        private static readonly Color GoldTrimColor = new Color(1.00f, 0.80f, 0.14f, 1f);
        private static readonly Color DarkCladdingColor = new Color(0.18f, 0.20f, 0.24f, 1f);
        private static readonly Color OrangeDecorColor = new Color(1.00f, 0.50f, 0.10f, 1f);

        private void Awake()
        {
            _collider = GetComponent<BoxCollider>();
            _mpb = new MaterialPropertyBlock();
        }

        private void OnDisable()
        {
            StopActiveAnim();
            _isHintHighlighted = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (_isHintHighlighted && _animRoutine == null)
            {
                _hintPhase += Time.deltaTime * 5.2f;
                float s = 1f + 0.08f * Mathf.Sin(_hintPhase);
                transform.localScale = new Vector3(s, s, s);
            }
        }

        public void Configure(
            GridVehicleState state,
            float cellSize,
            SkinSetDefinition skin,
            bool useIndianTheme,
            int levelId = 1,
            int preferredCategory = -1)
        {
            StopActiveAnim();
            _isHintHighlighted = false;
            transform.localScale = Vector3.one;

            VehicleId = state.Id;
            Facing = state.Direction;
            VehicleType = state.Type;
            IsBlocker = state.IsBlocker;
            CellLength = state.Cells.Length;
            Category = ResolveCategory(state, levelId, preferredCategory);

            Vector2 sum = Vector2.zero;
            for (int i = 0; i < state.Cells.Length; i++)
            {
                sum += new Vector2(state.Cells[i].x, state.Cells[i].y);
            }
            Vector2 avg = sum / state.Cells.Length;
            HomeWorldPosition = new Vector3(avg.x * cellSize, 0f, avg.y * cellSize);
            transform.position = HomeWorldPosition;
            transform.rotation = Quaternion.Euler(0f, Facing.ToYawDegrees(), 0f);

            _baseColor = VehicleSkin.ResolveVehicleColor(VehicleType, state.ColorIndex, skin, useIndianTheme);
            RebuildVisuals(cellSize, useIndianTheme);
            ApplyTint(_baseColor);
            gameObject.SetActive(true);
        }

        public void ConfigureShowroomPreview(VehicleCategory category, Color bodyColor, float cellSize, bool useIndianTheme)
        {
            StopActiveAnim();
            _isHintHighlighted = false;
            IsBlocker = false;
            VehicleId = 0;
            VehicleType = "car";
            Category = category;
            CellLength = category == VehicleCategory.IndianTruck ? 3
                       : (category == VehicleCategory.Fortuner || category == VehicleCategory.LuxurySedan || category == VehicleCategory.PickupTruck) ? 3
                       : 2;
            _baseColor = bodyColor;
            RebuildVisuals(cellSize, useIndianTheme);
            if (_collider != null) _collider.enabled = false;
            ApplyTint(_baseColor);
            gameObject.SetActive(true);
        }

        public static VehicleCategory ResolveCategory(GridVehicleState state, int levelId, int preferredCategory)
        {
            if (state.IsBlocker) return VehicleCategory.Thar;

            if (state.Id == 0 && preferredCategory >= 0 && preferredCategory < CategoryCount)
            {
                return (VehicleCategory)preferredCategory;
            }

            if (string.Equals(state.Type, "bus", StringComparison.OrdinalIgnoreCase))
            {
                return (levelId + state.Id) % 2 == 0 ? VehicleCategory.Fortuner : VehicleCategory.LuxurySedan;
            }
            if (string.Equals(state.Type, "truck", StringComparison.OrdinalIgnoreCase))
            {
                int pick = (levelId + state.Id) % 3;
                return pick == 0 ? VehicleCategory.IndianTruck
                     : pick == 1 ? VehicleCategory.PickupTruck
                     : VehicleCategory.Scorpio;
            }

            int hash = Mathf.Abs(levelId * 7 + state.Id * 5 + state.ColorIndex);
            return (VehicleCategory)(hash % CategoryCount);
        }

        public void SetHintHighlight(bool active)
        {
            _isHintHighlighted = active;
            _hintPhase = 0f;
            if (!active && _animRoutine == null)
            {
                transform.localScale = Vector3.one;
            }
        }

        public void PlayExit(int exitSteps, float cellSize, Action onHalfwayDust, Action<Vehicle> onComplete)
        {
            StopActiveAnim();
            _isHintHighlighted = false;
            _collider.enabled = false;
            _animRoutine = StartCoroutine(ExitRoutine(exitSteps, cellSize, onHalfwayDust, onComplete));
        }

        public void PlayBump(float cellSize, Action onComplete = null)
        {
            StopActiveAnim();
            _animRoutine = StartCoroutine(BumpRoutine(cellSize, onComplete));
        }

        private void StopActiveAnim()
        {
            if (_animRoutine != null)
            {
                StopCoroutine(_animRoutine);
                _animRoutine = null;
            }
        }

        private IEnumerator TapPopRoutine()
        {
            const float half = 0.05f;
            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / half);
                transform.localScale = new Vector3(1f + 0.08f * u, 1f - 0.06f * u, 1f + 0.10f * u);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / half);
                transform.localScale = Vector3.Lerp(new Vector3(1.08f, 0.94f, 1.10f), Vector3.one, u);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        private IEnumerator ExitRoutine(int exitSteps, float cellSize, Action onDust, Action<Vehicle> onComplete)
        {
            yield return TapPopRoutine();
            onDust?.Invoke();

            Vector3 start = HomeWorldPosition;
            float travelDist = (exitSteps + CellLength + 6.0f) * cellSize;
            Vector3 target = start + transform.forward * travelDist;
            float duration = Mathf.Clamp(0.28f + exitSteps * 0.045f, 0.30f, 0.72f);

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = u * u * (1.28f - 0.28f * u);
                transform.position = Vector3.LerpUnclamped(start, target, eased);
                if (u > 0.74f)
                {
                    transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.12f, (u - 0.74f) / 0.26f);
                }
                yield return null;
            }

            transform.localScale = Vector3.one;
            _animRoutine = null;
            onComplete?.Invoke(this);
        }

        private IEnumerator BumpRoutine(float cellSize, Action onComplete)
        {
            Vector3 start = HomeWorldPosition;
            Vector3 forwardPos = start + transform.forward * (cellSize * 0.36f);

            ApplyTint(new Color(1f, 0.16f, 0.22f, 1f));

            const float forwardDur = 0.085f;
            float t = 0f;
            while (t < forwardDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / forwardDur);
                transform.position = Vector3.Lerp(start, forwardPos, u);
                transform.localScale = new Vector3(1.06f, 0.92f, 0.92f);
                yield return null;
            }

            const float backDur = 0.16f;
            t = 0f;
            while (t < backDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / backDur);
                float bounce = Mathf.Sin(u * Mathf.PI) * 0.05f;
                transform.position = Vector3.Lerp(forwardPos, start, u) - transform.forward * bounce;
                transform.localScale = Vector3.Lerp(new Vector3(1.06f, 0.92f, 0.92f), Vector3.one, u);
                yield return null;
            }

            transform.position = start;
            transform.localScale = Vector3.one;
            ApplyTint(_baseColor);
            _animRoutine = null;
            onComplete?.Invoke();
        }

        private void RebuildVisuals(float cellSize, bool useIndianTheme)
        {
            for (int i = 0; i < _visualParts.Count; i++)
            {
                if (_visualParts[i] != null) Destroy(_visualParts[i]);
            }
            _visualParts.Clear();
            _tintedRenderers.Clear();

            Material bodyMat = VehicleSkin.GetSharedBodyMaterial();
            Material glassMat = VehicleSkin.GetSharedGlassMaterial();
            Material shadowMat = VehicleSkin.GetSharedBlobShadowMaterial();

            if (IsBlocker)
            {
                BuildBlockerVisual(cellSize, useIndianTheme, bodyMat, shadowMat);
                return;
            }

            _collider.enabled = true;
            float totalLen = Mathf.Max(0.84f, CellLength * 0.88f) * cellSize;
            float width = GetCategoryWidth(Category, cellSize);
            float chassisH = GetCategoryChassisHeight(Category);
            float cl = IsHighClearance(Category) ? 0.17f : 0.11f;

            _collider.size = new Vector3(width * 1.08f, chassisH + 0.50f, totalLen);
            _collider.center = new Vector3(0f, (chassisH + 0.34f) * 0.5f, 0f);

            // Soft feathered contact shadow grounded beneath chassis
            CreatePart("BlobShadow", PrimitiveType.Quad, new Vector3(0f, 0.015f, 0f), new Vector3(width * 1.38f, totalLen * 1.26f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

            if (Category == VehicleCategory.IndianTractor)
            {
                BuildIndianTractor(width, totalLen, bodyMat, glassMat);
                return;
            }

            // Standard 4-wheel rig (with larger SUV/Truck tires!)
            bool bigWheels = IsHighClearance(Category);
            BuildWheels(width, totalLen, bigWheels, bodyMat);
            BuildBumpersMirrorsLights(width, totalLen, chassisH, cl, bodyMat);

            float arrowY;
            switch (Category)
            {
                case VehicleCategory.Thar: arrowY = BuildThar(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.Fortuner: arrowY = BuildFortuner(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.Scorpio: arrowY = BuildScorpio(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.XUV700: arrowY = BuildXuv700(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.Nexon: arrowY = BuildNexon(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.Swift: arrowY = BuildSwift(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.Creta: arrowY = BuildCreta(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.LuxurySedan: arrowY = BuildLuxurySedan(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.IndianTruck: arrowY = BuildIndianTruck(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                case VehicleCategory.PickupTruck: arrowY = BuildPickupTruck(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
                default: arrowY = BuildSportsCar(width, totalLen, chassisH, cl, bodyMat, glassMat); break;
            }

            // Crisp clean white/gold forward indicator arrow on top roof
            CreatePart("DirArrowShaft", PrimitiveType.Cube, new Vector3(0f, arrowY, -0.04f), new Vector3(width * 0.14f, 0.025f, 0.20f), Quaternion.identity, bodyMat, false, GoldTrimColor);
            CreatePart("DirArrowHead", PrimitiveType.Cube, new Vector3(0f, arrowY, 0.08f), new Vector3(width * 0.25f, 0.025f, 0.12f), Quaternion.Euler(0f, 45f, 0f), bodyMat, false, GoldTrimColor);
        }

        private static bool IsHighClearance(VehicleCategory cat)
        {
            return cat == VehicleCategory.Thar || cat == VehicleCategory.Fortuner ||
                   cat == VehicleCategory.Scorpio || cat == VehicleCategory.XUV700 ||
                   cat == VehicleCategory.IndianTruck || cat == VehicleCategory.PickupTruck ||
                   cat == VehicleCategory.Creta;
        }

        private static float GetCategoryWidth(VehicleCategory cat, float cellSize)
        {
            switch (cat)
            {
                case VehicleCategory.IndianTruck: return cellSize * 0.78f;
                case VehicleCategory.Fortuner:
                case VehicleCategory.Scorpio:
                case VehicleCategory.XUV700:
                case VehicleCategory.SportsCar: return cellSize * 0.76f;
                case VehicleCategory.Swift: return cellSize * 0.68f;
                default: return cellSize * 0.72f;
            }
        }

        private static float GetCategoryChassisHeight(VehicleCategory cat)
        {
            switch (cat)
            {
                case VehicleCategory.IndianTruck: return 0.44f;
                case VehicleCategory.Fortuner:
                case VehicleCategory.Scorpio:
                case VehicleCategory.Thar: return 0.40f;
                case VehicleCategory.XUV700:
                case VehicleCategory.Creta:
                case VehicleCategory.PickupTruck: return 0.36f;
                case VehicleCategory.SportsCar: return 0.24f;
                default: return 0.30f;
            }
        }

        private void BuildBlockerVisual(float cellSize, bool useIndianTheme, Material bodyMat, Material shadowMat)
        {
            _collider.enabled = false;
            _collider.size = new Vector3(cellSize * 0.75f, 0.6f, cellSize * 0.75f);
            _collider.center = new Vector3(0f, 0.3f, 0f);

            CreatePart("Shadow", PrimitiveType.Quad, new Vector3(0f, 0.015f, 0f), new Vector3(cellSize * 0.90f, cellSize * 0.60f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

            if (useIndianTheme)
            {
                CreatePart("CowBody", PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.36f, 0.60f) * cellSize, Quaternion.identity, bodyMat, true);
                CreatePart("CowHead", PrimitiveType.Cube, new Vector3(0f, 0.44f, 0.34f * cellSize), new Vector3(0.26f, 0.24f, 0.24f) * cellSize, Quaternion.identity, bodyMat, true);
                CreatePart("CowSnout", PrimitiveType.Cube, new Vector3(0f, 0.38f, 0.46f * cellSize), new Vector3(0.20f, 0.12f, 0.10f) * cellSize, Quaternion.identity, bodyMat, false, new Color(1.0f, 0.64f, 0.78f, 1f));
                CreatePart("CowSpot", PrimitiveType.Cube, new Vector3(0.08f * cellSize, 0.47f, -0.06f * cellSize), new Vector3(0.24f, 0.04f, 0.22f) * cellSize, Quaternion.identity, bodyMat, false, TireRubberColor);
                CreatePart("CowHorns", PrimitiveType.Cube, new Vector3(0f, 0.58f, 0.30f * cellSize), new Vector3(0.32f, 0.06f, 0.06f) * cellSize, Quaternion.identity, bodyMat, false, GoldTrimColor);
            }
            else
            {
                // Realistic red plastic molded highway barrier (matches all 3 reference images!)
                CreatePart("BarrierFootL", PrimitiveType.Cube, new Vector3(-0.24f * cellSize, 0.08f, 0f), new Vector3(0.18f * cellSize, 0.12f, 0.36f * cellSize), Quaternion.identity, bodyMat, false, DarkCladdingColor);
                CreatePart("BarrierFootR", PrimitiveType.Cube, new Vector3(0.24f * cellSize, 0.08f, 0f), new Vector3(0.18f * cellSize, 0.12f, 0.36f * cellSize), Quaternion.identity, bodyMat, false, DarkCladdingColor);
                CreatePart("BarrierWall", PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), new Vector3(0.84f * cellSize, 0.44f, 0.26f * cellSize), Quaternion.identity, bodyMat, true);
                CreatePart("BarrierReflectL", PrimitiveType.Cube, new Vector3(-0.22f * cellSize, 0.42f, 0.14f * cellSize), new Vector3(0.20f * cellSize, 0.08f, 0.04f), Quaternion.identity, bodyMat, false, AccentWhiteColor);
                CreatePart("BarrierReflectR", PrimitiveType.Cube, new Vector3(0.22f * cellSize, 0.42f, 0.14f * cellSize), new Vector3(0.20f * cellSize, 0.08f, 0.04f), Quaternion.identity, bodyMat, false, AccentWhiteColor);
                CreatePart("BarrierCap", PrimitiveType.Cube, new Vector3(0f, 0.58f, 0f), new Vector3(0.80f * cellSize, 0.06f, 0.20f * cellSize), Quaternion.identity, bodyMat, false, AccentWhiteColor);
            }
        }

        private void BuildWheels(float width, float totalLen, bool large, Material bodyMat)
        {
            float wheelX = width * 0.48f;
            float wheelZ = totalLen * 0.30f;
            float r = large ? 0.29f : 0.23f;
            float w = large ? 0.13f : 0.11f;
            float y = r * 0.5f;

            CreateWheel("FL", new Vector3(-wheelX, y, wheelZ), r, w, bodyMat);
            CreateWheel("FR", new Vector3(wheelX, y, wheelZ), r, w, bodyMat);
            CreateWheel("RL", new Vector3(-wheelX, y, -wheelZ), r, w, bodyMat);
            CreateWheel("RR", new Vector3(wheelX, y, -wheelZ), r, w, bodyMat);
        }

        private void CreateWheel(string tag, Vector3 pos, float r, float w, Material bodyMat)
        {
            CreatePart($"Tire_{tag}", PrimitiveType.Cylinder, pos, new Vector3(r, w * 0.5f, r), Quaternion.Euler(0f, 0f, 90f), bodyMat, false, TireRubberColor);
            CreatePart($"Rim_{tag}", PrimitiveType.Cylinder, pos, new Vector3(r * 0.58f, w * 0.56f, r * 0.58f), Quaternion.Euler(0f, 0f, 90f), bodyMat, false, RimSilverColor);
        }

        private void BuildBumpersMirrorsLights(float w, float len, float ch, float cl, Material bodyMat)
        {
            float bumpY = cl + 0.06f;
            CreatePart("FrontBumper", PrimitiveType.Cube, new Vector3(0f, bumpY, len * 0.495f), new Vector3(w * 0.96f, 0.09f, 0.08f), Quaternion.identity, bodyMat, false, DarkCladdingColor);
            CreatePart("RearBumper", PrimitiveType.Cube, new Vector3(0f, bumpY, -len * 0.495f), new Vector3(w * 0.96f, 0.09f, 0.08f), Quaternion.identity, bodyMat, false, DarkCladdingColor);

            float lx = w * 0.32f;
            float ly = cl + ch * 0.56f;
            Vector3 lScale = new Vector3(w * 0.21f, 0.09f, 0.07f);
            CreatePart("HeadlightL", PrimitiveType.Cube, new Vector3(-lx, ly, len * 0.495f), lScale, Quaternion.identity, bodyMat, false, HeadlightColor);
            CreatePart("HeadlightR", PrimitiveType.Cube, new Vector3(lx, ly, len * 0.495f), lScale, Quaternion.identity, bodyMat, false, HeadlightColor);
            CreatePart("TaillightL", PrimitiveType.Cube, new Vector3(-lx, ly, -len * 0.495f), lScale, Quaternion.identity, bodyMat, false, TaillightColor);
            CreatePart("TaillightR", PrimitiveType.Cube, new Vector3(lx, ly, -len * 0.495f), lScale, Quaternion.identity, bodyMat, false, TaillightColor);

            float my = cl + ch + 0.08f;
            CreatePart("MirrorL", PrimitiveType.Cube, new Vector3(-w * 0.55f, my, len * 0.16f), new Vector3(0.09f, 0.08f, 0.08f), Quaternion.identity, bodyMat, true);
            CreatePart("MirrorR", PrimitiveType.Cube, new Vector3(w * 0.55f, my, len * 0.16f), new Vector3(0.09f, 0.08f, 0.08f), Quaternion.identity, bodyMat, true);
        }

        // 1. Mahindra Thar-inspired boxy 4x4 off-roader
        private float BuildThar(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w * 0.94f, ch, len), Quaternion.identity, mat, true);
            CreatePart("FenderCladL", PrimitiveType.Cube, new Vector3(-w * 0.49f, cl + 0.08f, 0f), new Vector3(0.08f, 0.14f, len * 0.92f), Quaternion.identity, mat, false, DarkCladdingColor);
            CreatePart("FenderCladR", PrimitiveType.Cube, new Vector3(w * 0.49f, cl + 0.08f, 0f), new Vector3(0.08f, 0.14f, len * 0.92f), Quaternion.identity, mat, false, DarkCladdingColor);
            // Iconic vertical 7-slot grille look
            for (int s = -2; s <= 2; s++)
            {
                CreatePart($"Slot_{s}", PrimitiveType.Cube, new Vector3(s * w * 0.10f, cl + ch * 0.58f, len * 0.50f), new Vector3(0.035f, ch * 0.55f, 0.04f), Quaternion.identity, mat, false, TireRubberColor);
            }
            // Boxy black hardtop cabin + upright windshield + rear spare wheel
            CreatePart("Hardtop", PrimitiveType.Cube, new Vector3(0f, top + 0.16f, -len * 0.12f), new Vector3(w * 0.86f, 0.30f, len * 0.58f), Quaternion.identity, mat, false, DarkCladdingColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.15f, len * 0.18f), new Vector3(w * 0.78f, 0.22f, 0.08f), Quaternion.identity, glass, false, GlassTintColor);
            CreatePart("SpareTire", PrimitiveType.Cylinder, new Vector3(0f, cl + ch * 0.65f, -len * 0.52f), new Vector3(0.28f, 0.08f, 0.28f), Quaternion.Euler(90f, 0f, 0f), mat, false, TireRubberColor);
            return top + 0.33f;
        }

        // 2. Toyota Fortuner-inspired commanding full-size SUV
        private float BuildFortuner(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("ChromeGrille", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.56f, len * 0.50f), new Vector3(w * 0.54f, ch * 0.58f, 0.05f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, top + 0.15f, -len * 0.08f), new Vector3(w * 0.90f, 0.29f, len * 0.68f), Quaternion.identity, mat, true);
            CreatePart("GlassBand", PrimitiveType.Cube, new Vector3(0f, top + 0.14f, -len * 0.06f), new Vector3(w * 0.92f, 0.17f, len * 0.60f), Quaternion.identity, glass, false, GlassTintColor);
            CreatePart("RoofRailL", PrimitiveType.Cube, new Vector3(-w * 0.35f, top + 0.31f, -len * 0.08f), new Vector3(0.05f, 0.05f, len * 0.54f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("RoofRailR", PrimitiveType.Cube, new Vector3(w * 0.35f, top + 0.31f, -len * 0.08f), new Vector3(0.05f, 0.05f, len * 0.54f), Quaternion.identity, mat, false, ChromeTrimColor);
            return top + 0.32f;
        }

        // 3. Mahindra Scorpio-inspired tall boxy rugged SUV
        private float BuildScorpio(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w * 0.96f, ch, len), Quaternion.identity, mat, true);
            CreatePart("HoodScoop", PrimitiveType.Cube, new Vector3(0f, top + 0.025f, len * 0.26f), new Vector3(w * 0.42f, 0.05f, len * 0.24f), Quaternion.identity, mat, false, DarkCladdingColor);
            CreatePart("GrilleChrome", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.60f, len * 0.50f), new Vector3(w * 0.48f, ch * 0.46f, 0.05f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, top + 0.16f, -len * 0.10f), new Vector3(w * 0.88f, 0.30f, len * 0.64f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.16f, len * 0.22f), new Vector3(w * 0.82f, 0.20f, 0.09f), Quaternion.identity, glass, false, GlassTintColor);
            CreatePart("TailSpoiler", PrimitiveType.Cube, new Vector3(0f, top + 0.32f, -len * 0.42f), new Vector3(w * 0.78f, 0.05f, 0.10f), Quaternion.identity, mat, false, DarkCladdingColor);
            return top + 0.34f;
        }

        // 4. Mahindra XUV700-inspired wide modern flagship SUV
        private float BuildXuv700(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("DrlLeft", PrimitiveType.Cube, new Vector3(-w * 0.32f, cl + ch * 0.34f, len * 0.50f), new Vector3(0.06f, 0.16f, 0.04f), Quaternion.identity, mat, false, DrlCyanColor);
            CreatePart("DrlRight", PrimitiveType.Cube, new Vector3(w * 0.32f, cl + ch * 0.34f, len * 0.50f), new Vector3(0.06f, 0.16f, 0.04f), Quaternion.identity, mat, false, DrlCyanColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, -len * 0.06f), new Vector3(w * 0.86f, 0.24f, len * 0.62f), Quaternion.identity, mat, true);
            CreatePart("PanoramicRoof", PrimitiveType.Cube, new Vector3(0f, top + 0.26f, -len * 0.06f), new Vector3(w * 0.76f, 0.03f, len * 0.52f), Quaternion.identity, glass, false, GlassTintColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, len * 0.25f), new Vector3(w * 0.80f, 0.17f, 0.10f), Quaternion.identity, glass, false, GlassTintColor);
            return top + 0.30f;
        }

        // 5. Tata Nexon-inspired compact crossover coupe-SUV
        private float BuildNexon(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w * 0.96f, ch, len), Quaternion.identity, mat, true);
            CreatePart("BeltArch", PrimitiveType.Cube, new Vector3(0f, top + 0.02f, -len * 0.08f), new Vector3(w * 0.99f, 0.05f, len * 0.66f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, -len * 0.10f), new Vector3(w * 0.82f, 0.22f, len * 0.56f), Quaternion.identity, mat, true);
            CreatePart("GlassRoof", PrimitiveType.Cube, new Vector3(0f, top + 0.25f, -len * 0.10f), new Vector3(w * 0.76f, 0.03f, len * 0.48f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.12f, len * 0.19f), new Vector3(w * 0.76f, 0.16f, 0.10f), Quaternion.identity, glass, false, GlassTintColor);
            return top + 0.29f;
        }

        // 6. Maruti Suzuki Swift-inspired playful floating-roof hatchback
        private float BuildSwift(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w * 0.96f, ch, len), Quaternion.identity, mat, true);
            CreatePart("FloatingPillars", PrimitiveType.Cube, new Vector3(0f, top + 0.11f, -len * 0.10f), new Vector3(w * 0.85f, 0.18f, len * 0.60f), Quaternion.identity, glass, false, TireRubberColor);
            CreatePart("RoofCap", PrimitiveType.Cube, new Vector3(0f, top + 0.22f, -len * 0.11f), new Vector3(w * 0.82f, 0.055f, len * 0.56f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.11f, len * 0.20f), new Vector3(w * 0.78f, 0.15f, 0.09f), Quaternion.identity, glass, false, GlassTintColor);
            return top + 0.27f;
        }

        // 7. Hyundai Creta-inspired boxy modern SUV with split lights & skid plates
        private float BuildCreta(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("SkidFront", PrimitiveType.Cube, new Vector3(0f, cl + 0.03f, len * 0.50f), new Vector3(w * 0.60f, 0.08f, 0.08f), Quaternion.identity, mat, false, RimSilverColor);
            CreatePart("LightBar", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.72f, len * 0.50f), new Vector3(w * 0.86f, 0.045f, 0.05f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, -len * 0.08f), new Vector3(w * 0.86f, 0.24f, len * 0.62f), Quaternion.identity, mat, true);
            CreatePart("ContrastArch", PrimitiveType.Cube, new Vector3(0f, top + 0.26f, -len * 0.08f), new Vector3(w * 0.82f, 0.035f, len * 0.58f), Quaternion.identity, mat, false, RimSilverColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, len * 0.23f), new Vector3(w * 0.78f, 0.16f, 0.10f), Quaternion.identity, glass, false, GlassTintColor);
            return top + 0.30f;
        }

        // 8. Executive Luxury Sedan
        private float BuildLuxurySedan(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("LuxuryGrille", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.54f, len * 0.50f), new Vector3(w * 0.42f, ch * 0.64f, 0.05f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("HoodCrest", PrimitiveType.Cube, new Vector3(0f, top + 0.04f, len * 0.44f), new Vector3(0.055f, 0.07f, 0.055f), Quaternion.identity, mat, false, GoldTrimColor);
            CreatePart("ChromeSill", PrimitiveType.Cube, new Vector3(0f, cl + 0.05f, 0f), new Vector3(w * 1.02f, 0.05f, len * 0.88f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, top + 0.12f, -len * 0.05f), new Vector3(w * 0.80f, 0.22f, len * 0.54f), Quaternion.identity, mat, true);
            CreatePart("SunRoof", PrimitiveType.Cube, new Vector3(0f, top + 0.235f, -len * 0.05f), new Vector3(w * 0.68f, 0.03f, len * 0.34f), Quaternion.identity, glass, false, GlassTintColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.12f, len * 0.22f), new Vector3(w * 0.74f, 0.16f, 0.10f), Quaternion.identity, glass, false, GlassTintColor);
            return top + 0.27f;
        }

        // 9. Iconic Colorful Indian Heavy Highway Cargo Truck
        private float BuildIndianTruck(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.45f, 0f), new Vector3(w * 0.96f, ch * 0.85f, len), Quaternion.identity, mat, true);
            // Decorated bright orange/gold cab + iconic forehead crown fairing
            CreatePart("TruckCab", PrimitiveType.Cube, new Vector3(0f, top + 0.16f, len * 0.30f), new Vector3(w * 0.92f, 0.34f, len * 0.30f), Quaternion.identity, mat, true);
            CreatePart("CrownBand", PrimitiveType.Cube, new Vector3(0f, top + 0.38f, len * 0.36f), new Vector3(w * 0.94f, 0.14f, len * 0.18f), Quaternion.identity, mat, false, OrangeDecorColor);
            CreatePart("CrownGold", PrimitiveType.Cube, new Vector3(0f, top + 0.46f, len * 0.36f), new Vector3(w * 0.72f, 0.06f, len * 0.12f), Quaternion.identity, mat, false, GoldTrimColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.18f, len * 0.455f), new Vector3(w * 0.82f, 0.18f, 0.07f), Quaternion.identity, glass, false, GlassTintColor);
            // Tall colorful cargo box with bright decorative bands
            CreatePart("CargoBox", PrimitiveType.Cube, new Vector3(0f, top + 0.26f, -len * 0.18f), new Vector3(w * 0.96f, 0.54f, len * 0.60f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("CargoStripe1", PrimitiveType.Cube, new Vector3(0f, top + 0.18f, -len * 0.18f), new Vector3(w * 0.99f, 0.10f, len * 0.58f), Quaternion.identity, mat, false, OrangeDecorColor);
            CreatePart("CargoStripe2", PrimitiveType.Cube, new Vector3(0f, top + 0.36f, -len * 0.18f), new Vector3(w * 0.99f, 0.08f, len * 0.58f), Quaternion.identity, mat, false, GoldTrimColor);
            return top + 0.55f;
        }

        // 10. Iconic Indian Tractor (huge rear wheels + slim engine hood + chrome chimney + canopy!)
        private void BuildIndianTractor(float w, float len, Material bodyMat, Material glassMat)
        {
            // Huge oversized thick treaded rear tires + smaller front steering tires
            CreateWheel("RL", new Vector3(-w * 0.46f, 0.23f, -len * 0.24f), 0.42f, 0.22f, bodyMat);
            CreateWheel("RR", new Vector3(w * 0.46f, 0.23f, -len * 0.24f), 0.42f, 0.22f, bodyMat);
            CreateWheel("FL", new Vector3(-w * 0.36f, 0.14f, len * 0.34f), 0.24f, 0.14f, bodyMat);
            CreateWheel("FR", new Vector3(w * 0.36f, 0.14f, len * 0.34f), 0.24f, 0.14f, bodyMat);

            // Narrow sculpted colored engine bonnet + radiator grille
            CreatePart("EngineHood", PrimitiveType.Cube, new Vector3(0f, 0.34f, len * 0.14f), new Vector3(w * 0.48f, 0.32f, len * 0.54f), Quaternion.identity, bodyMat, true);
            CreatePart("TractorGrille", PrimitiveType.Cube, new Vector3(0f, 0.33f, len * 0.42f), new Vector3(w * 0.42f, 0.24f, 0.06f), Quaternion.identity, bodyMat, false, DarkCladdingColor);
            // Round tractor side headlights
            CreatePart("HeadlightL", PrimitiveType.Sphere, new Vector3(-w * 0.32f, 0.34f, len * 0.38f), new Vector3(0.11f, 0.11f, 0.09f), Quaternion.identity, bodyMat, false, HeadlightColor);
            CreatePart("HeadlightR", PrimitiveType.Sphere, new Vector3(w * 0.32f, 0.34f, len * 0.38f), new Vector3(0.11f, 0.11f, 0.09f), Quaternion.identity, bodyMat, false, HeadlightColor);
            // Tall upright chrome exhaust pipe chimney
            CreatePart("ExhaustPipe", PrimitiveType.Cylinder, new Vector3(w * 0.18f, 0.62f, len * 0.22f), new Vector3(0.06f, 0.26f, 0.06f), Quaternion.identity, bodyMat, false, ChromeTrimColor);
            // Driver seat + rear mudguards
            CreatePart("MudguardL", PrimitiveType.Cube, new Vector3(-w * 0.42f, 0.46f, -len * 0.24f), new Vector3(0.20f, 0.08f, len * 0.42f), Quaternion.identity, bodyMat, true);
            CreatePart("MudguardR", PrimitiveType.Cube, new Vector3(w * 0.42f, 0.46f, -len * 0.24f), new Vector3(0.20f, 0.08f, len * 0.42f), Quaternion.identity, bodyMat, true);
            CreatePart("DriverSeat", PrimitiveType.Cube, new Vector3(0f, 0.44f, -len * 0.26f), new Vector3(w * 0.36f, 0.14f, 0.26f), Quaternion.identity, bodyMat, false, DarkCladdingColor);
            // Canopy sunshade frame
            CreatePart("PillarL", PrimitiveType.Cylinder, new Vector3(-w * 0.34f, 0.66f, -len * 0.32f), new Vector3(0.045f, 0.24f, 0.045f), Quaternion.identity, bodyMat, false, ChromeTrimColor);
            CreatePart("PillarR", PrimitiveType.Cylinder, new Vector3(w * 0.34f, 0.66f, -len * 0.32f), new Vector3(0.045f, 0.24f, 0.045f), Quaternion.identity, bodyMat, false, ChromeTrimColor);
            CreatePart("CanopyRoof", PrimitiveType.Cube, new Vector3(0f, 0.90f, -len * 0.22f), new Vector3(w * 0.78f, 0.06f, len * 0.44f), Quaternion.identity, bodyMat, false, AccentWhiteColor);
            // Crisp roof direction arrow
            CreatePart("DirArrowShaft", PrimitiveType.Cube, new Vector3(0f, 0.95f, -len * 0.24f), new Vector3(w * 0.15f, 0.025f, 0.18f), Quaternion.identity, bodyMat, false, GoldTrimColor);
            CreatePart("DirArrowHead", PrimitiveType.Cube, new Vector3(0f, 0.95f, -len * 0.12f), new Vector3(w * 0.26f, 0.025f, 0.11f), Quaternion.Euler(0f, 45f, 0f), bodyMat, false, GoldTrimColor);
        }

        // 11. Tough Utility Pickup Truck (matches ref image 1 ribbed cargo bed!)
        private float BuildPickupTruck(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("CrewCab", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, len * 0.12f), new Vector3(w * 0.88f, 0.25f, len * 0.36f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, len * 0.30f), new Vector3(w * 0.80f, 0.17f, 0.10f), Quaternion.identity, glass, false, GlassTintColor);
            // Open cargo bed with orange/amber ribbed bed slats!
            CreatePart("BedFloor", PrimitiveType.Cube, new Vector3(0f, top + 0.01f, -len * 0.26f), new Vector3(w * 0.78f, 0.04f, len * 0.40f), Quaternion.identity, mat, false, DarkCladdingColor);
            CreatePart("BedSlat1", PrimitiveType.Cube, new Vector3(-w * 0.18f, top + 0.03f, -len * 0.26f), new Vector3(0.06f, 0.03f, len * 0.38f), Quaternion.identity, mat, false, OrangeDecorColor);
            CreatePart("BedSlat2", PrimitiveType.Cube, new Vector3(0f, top + 0.03f, -len * 0.26f), new Vector3(0.06f, 0.03f, len * 0.38f), Quaternion.identity, mat, false, OrangeDecorColor);
            CreatePart("BedSlat3", PrimitiveType.Cube, new Vector3(w * 0.18f, top + 0.03f, -len * 0.26f), new Vector3(0.06f, 0.03f, len * 0.38f), Quaternion.identity, mat, false, OrangeDecorColor);
            CreatePart("RollBar", PrimitiveType.Cube, new Vector3(0f, top + 0.18f, -len * 0.09f), new Vector3(w * 0.82f, 0.07f, 0.07f), Quaternion.identity, mat, false, ChromeTrimColor);
            return top + 0.28f;
        }

        // 12. Twin-Stripe Sports / Muscle Car (matches ref images 1 & 2!)
        private float BuildSportsCar(float w, float len, float ch, float cl, Material mat, Material glass)
        {
            float top = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("StripeL", PrimitiveType.Cube, new Vector3(-w * 0.14f, top + 0.01f, 0f), new Vector3(w * 0.11f, 0.02f, len * 0.96f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("StripeR", PrimitiveType.Cube, new Vector3(w * 0.14f, top + 0.01f, 0f), new Vector3(w * 0.11f, 0.02f, len * 0.96f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, top + 0.10f, -len * 0.05f), new Vector3(w * 0.76f, 0.19f, len * 0.44f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, top + 0.10f, len * 0.17f), new Vector3(w * 0.72f, 0.15f, 0.11f), Quaternion.identity, glass, false, GlassTintColor);
            CreatePart("GTWing", PrimitiveType.Cube, new Vector3(0f, top + 0.13f, -len * 0.43f), new Vector3(w * 0.94f, 0.05f, 0.15f), Quaternion.identity, mat, false, DarkCladdingColor);
            return top + 0.22f;
        }

        private GameObject CreatePart(
            string partName,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material mat,
            bool tintWithBodyColor,
            Color? fixedColor = null)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = partName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                if (tintWithBodyColor) _tintedRenderers.Add(rend);
                else if (fixedColor.HasValue) VehicleSkin.ApplyColor(rend, fixedColor.Value, _mpb);
            }

            _visualParts.Add(go);
            return go;
        }

        private void ApplyTint(Color col)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < _tintedRenderers.Count; i++)
            {
                VehicleSkin.ApplyColor(_tintedRenderers[i], col, _mpb);
            }
        }
    }
}
