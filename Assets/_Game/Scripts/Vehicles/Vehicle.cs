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
        SportsCar = 0,
        Supercar = 1,
        SUV = 2,
        PickupTruck = 3,
        Hatchback = 4,
        Sedan = 5,
        RacingCar = 6,
        ElectricCar = 7,
        ClassicCar = 8,
        LuxuryCar = 9
    }

    [RequireComponent(typeof(BoxCollider))]
    public sealed class Vehicle : MonoBehaviour
    {
        public static readonly string[] CategoryDisplayNames =
        {
            "Sports Car",
            "Supercar",
            "SUV",
            "Pickup Truck",
            "Hatchback",
            "Sedan",
            "Racing Car",
            "Electric Car",
            "Classic Car",
            "Luxury Car"
        };

        public int VehicleId { get; private set; }
        public Direction Facing { get; private set; }
        public string VehicleType { get; private set; }
        public VehicleCategory Category { get; private set; }
        public bool IsBlocker { get; private set; }
        public int CellLength { get; private set; }
        public Vector3 HomeWorldPosition { get; private set; }
        public Color BodyColor => _baseColor;

        private readonly List<Renderer> _tintedRenderers = new List<Renderer>();
        private readonly List<GameObject> _visualParts = new List<GameObject>();
        private MaterialPropertyBlock _mpb;
        private BoxCollider _collider;
        private Color _baseColor;
        private Coroutine _animRoutine;
        private bool _isHintHighlighted;
        private float _hintPhase;

        private static readonly Color WindowGlassColor = new Color(0.28f, 0.86f, 1.00f, 1f);
        private static readonly Color HeadlightColor = new Color(1.00f, 0.96f, 0.42f, 1f);
        private static readonly Color TaillightColor = new Color(1.00f, 0.22f, 0.28f, 1f);
        private static readonly Color TireRubberColor = new Color(0.14f, 0.16f, 0.22f, 1f);
        private static readonly Color RimSilverColor = new Color(0.86f, 0.90f, 0.96f, 1f);
        private static readonly Color ChromeTrimColor = new Color(0.92f, 0.95f, 1.00f, 1f);
        private static readonly Color AccentWhiteColor = new Color(0.98f, 0.99f, 1.00f, 1f);
        private static readonly Color GoldTrimColor = new Color(1.00f, 0.82f, 0.16f, 1f);
        private static readonly Color BedDarkColor = new Color(0.20f, 0.22f, 0.28f, 1f);
        private static readonly Color EcoGlowColor = new Color(0.16f, 0.96f, 0.86f, 1f);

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
                _hintPhase += Time.deltaTime * 5f;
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
            CellLength = (category == VehicleCategory.SUV || category == VehicleCategory.PickupTruck || category == VehicleCategory.LuxuryCar) ? 3 : 2;
            _baseColor = bodyColor;
            RebuildVisuals(cellSize, useIndianTheme);
            if (_collider != null) _collider.enabled = false;
            ApplyTint(_baseColor);
            gameObject.SetActive(true);
        }

        public static VehicleCategory ResolveCategory(GridVehicleState state, int levelId, int preferredCategory)
        {
            if (state.IsBlocker) return VehicleCategory.ClassicCar;

            if (state.Id == 0 && preferredCategory >= 0 && preferredCategory <= 9)
            {
                return (VehicleCategory)preferredCategory;
            }

            if (string.Equals(state.Type, "bus", StringComparison.OrdinalIgnoreCase))
            {
                return (levelId + state.Id) % 2 == 0 ? VehicleCategory.LuxuryCar : VehicleCategory.SUV;
            }
            if (string.Equals(state.Type, "truck", StringComparison.OrdinalIgnoreCase))
            {
                return (levelId + state.Id) % 2 == 0 ? VehicleCategory.PickupTruck : VehicleCategory.RacingCar;
            }

            int hash = Mathf.Abs(levelId * 7 + state.Id * 3 + state.ColorIndex);
            return (VehicleCategory)(hash % 10);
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

        public void PlayTapPop()
        {
            if (IsBlocker) return;
            StopActiveAnim();
            _animRoutine = StartCoroutine(TapPopRoutine());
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
            const float half = 0.055f;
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
            _animRoutine = null;
        }

        private IEnumerator ExitRoutine(int exitSteps, float cellSize, Action onDust, Action<Vehicle> onComplete)
        {
            yield return TapPopRoutine();
            onDust?.Invoke();

            Vector3 start = HomeWorldPosition;
            float travelDist = (exitSteps + CellLength + 5.2f) * cellSize;
            Vector3 target = start + transform.forward * travelDist;
            float duration = Mathf.Clamp(0.28f + exitSteps * 0.045f, 0.30f, 0.68f);

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = u * u * (1.25f - 0.25f * u);
                transform.position = Vector3.LerpUnclamped(start, target, eased);
                if (u > 0.72f)
                {
                    float fadeScale = Mathf.Lerp(1f, 0.15f, (u - 0.72f) / 0.28f);
                    transform.localScale = Vector3.one * fadeScale;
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
            Vector3 forwardPos = start + transform.forward * (cellSize * 0.38f);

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
                if (_visualParts[i] != null)
                {
                    Destroy(_visualParts[i]);
                }
            }
            _visualParts.Clear();
            _tintedRenderers.Clear();

            Material bodyMat = VehicleSkin.GetSharedBodyMaterial();
            Material shadowMat = VehicleSkin.GetSharedBlobShadowMaterial();

            if (IsBlocker)
            {
                BuildBlockerVisual(cellSize, useIndianTheme, bodyMat, shadowMat);
                return;
            }

            _collider.enabled = true;
            float totalLen = Mathf.Max(0.82f, CellLength * 0.88f) * cellSize;
            float width = GetCategoryWidth(Category, cellSize);
            float chassisH = GetCategoryChassisHeight(Category);
            float groundClearance = (Category == VehicleCategory.SUV || Category == VehicleCategory.PickupTruck) ? 0.16f : 0.10f;

            _collider.size = new Vector3(width * 1.08f, chassisH + 0.44f, totalLen);
            _collider.center = new Vector3(0f, (chassisH + 0.30f) * 0.5f, 0f);

            // Soft feathered radial contact shadow
            CreatePart("BlobShadow", PrimitiveType.Quad, new Vector3(0f, 0.015f, 0f), new Vector3(width * 1.32f, totalLen * 1.24f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

            // Stylized tires + bright metallic rims
            bool bigWheels = Category == VehicleCategory.SUV || Category == VehicleCategory.PickupTruck;
            BuildWheels(width, totalLen, groundClearance, bigWheels, Category == VehicleCategory.ClassicCar, bodyMat);

            // Front & rear bumpers + glowing headlights & taillights
            BuildBumpersAndLights(width, totalLen, chassisH, groundClearance, bodyMat);

            // Category-specific detailed silhouette (+Z is forward)
            float arrowY;
            switch (Category)
            {
                case VehicleCategory.SportsCar:
                    arrowY = BuildSportsCar(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.Supercar:
                    arrowY = BuildSupercar(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.SUV:
                    arrowY = BuildSuv(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.PickupTruck:
                    arrowY = BuildPickupTruck(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.Hatchback:
                    arrowY = BuildHatchback(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.RacingCar:
                    arrowY = BuildRacingCar(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.ElectricCar:
                    arrowY = BuildElectricCar(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.ClassicCar:
                    arrowY = BuildClassicCar(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                case VehicleCategory.LuxuryCar:
                    arrowY = BuildLuxuryCar(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
                default:
                    arrowY = BuildSedan(width, totalLen, chassisH, groundClearance, bodyMat);
                    break;
            }

            // Crisp roof direction badge so kids always see direction cleanly
            CreatePart("DirArrowShaft", PrimitiveType.Cube, new Vector3(0f, arrowY, -0.04f), new Vector3(width * 0.16f, 0.035f, 0.22f), Quaternion.identity, bodyMat, false, GoldTrimColor);
            CreatePart("DirArrowHead", PrimitiveType.Cube, new Vector3(0f, arrowY, 0.09f), new Vector3(width * 0.28f, 0.035f, 0.13f), Quaternion.Euler(0f, 45f, 0f), bodyMat, false, GoldTrimColor);
        }

        private void BuildBlockerVisual(float cellSize, bool useIndianTheme, Material bodyMat, Material shadowMat)
        {
            _collider.enabled = false;
            _collider.size = new Vector3(cellSize * 0.7f, 0.6f, cellSize * 0.7f);
            _collider.center = new Vector3(0f, 0.3f, 0f);

            CreatePart("Shadow", PrimitiveType.Quad, new Vector3(0f, 0.015f, 0f), new Vector3(cellSize * 0.85f, cellSize * 0.85f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

            if (useIndianTheme)
            {
                CreatePart("CowBody", PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.34f, 0.60f) * cellSize, Quaternion.identity, bodyMat, true);
                CreatePart("CowHead", PrimitiveType.Cube, new Vector3(0f, 0.44f, 0.32f * cellSize), new Vector3(0.26f, 0.24f, 0.24f) * cellSize, Quaternion.identity, bodyMat, true);
                CreatePart("CowSnout", PrimitiveType.Cube, new Vector3(0f, 0.38f, 0.45f * cellSize), new Vector3(0.20f, 0.12f, 0.10f) * cellSize, Quaternion.identity, bodyMat, false, new Color(1.0f, 0.64f, 0.78f, 1f));
                CreatePart("CowSpot", PrimitiveType.Cube, new Vector3(0.08f * cellSize, 0.46f, -0.06f * cellSize), new Vector3(0.24f, 0.04f, 0.22f) * cellSize, Quaternion.identity, bodyMat, false, TireRubberColor);
                CreatePart("CowHorns", PrimitiveType.Cube, new Vector3(0f, 0.58f, 0.30f * cellSize), new Vector3(0.32f, 0.06f, 0.06f) * cellSize, Quaternion.identity, bodyMat, false, GoldTrimColor);
            }
            else
            {
                CreatePart("ConeBase", PrimitiveType.Cube, new Vector3(0f, 0.07f, 0f), new Vector3(0.68f * cellSize, 0.10f, 0.68f * cellSize), Quaternion.identity, bodyMat, false, TireRubberColor);
                CreatePart("ConeLower", PrimitiveType.Cylinder, new Vector3(0f, 0.24f, 0f), new Vector3(0.50f * cellSize, 0.14f, 0.50f * cellSize), Quaternion.identity, bodyMat, true);
                CreatePart("ConeStripe", PrimitiveType.Cylinder, new Vector3(0f, 0.40f, 0f), new Vector3(0.38f * cellSize, 0.08f, 0.38f * cellSize), Quaternion.identity, bodyMat, false, AccentWhiteColor);
                CreatePart("ConeTip", PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f), new Vector3(0.24f * cellSize, 0.10f, 0.24f * cellSize), Quaternion.identity, bodyMat, true);
            }
        }

        private static float GetCategoryWidth(VehicleCategory cat, float cellSize)
        {
            switch (cat)
            {
                case VehicleCategory.Supercar: return cellSize * 0.78f;
                case VehicleCategory.SUV: return cellSize * 0.76f;
                case VehicleCategory.PickupTruck: return cellSize * 0.76f;
                case VehicleCategory.Hatchback: return cellSize * 0.68f;
                default: return cellSize * 0.72f;
            }
        }

        private static float GetCategoryChassisHeight(VehicleCategory cat)
        {
            switch (cat)
            {
                case VehicleCategory.Supercar: return 0.24f;
                case VehicleCategory.SportsCar:
                case VehicleCategory.RacingCar: return 0.28f;
                case VehicleCategory.SUV: return 0.42f;
                case VehicleCategory.PickupTruck: return 0.38f;
                case VehicleCategory.Hatchback: return 0.32f;
                default: return 0.31f;
            }
        }

        private void BuildWheels(float width, float totalLen, float clearance, bool large, bool whiteWall, Material bodyMat)
        {
            float wheelX = width * 0.47f;
            float wheelZ = totalLen * 0.30f;
            float wheelR = large ? 0.26f : 0.21f;
            Vector3 tireScale = new Vector3(0.11f, wheelR, wheelR);
            Vector3 rimScale = new Vector3(0.12f, wheelR * 0.56f, wheelR * 0.56f);
            float y = wheelR * 0.5f;

            CreateWheel("FL", new Vector3(-wheelX, y, wheelZ), tireScale, rimScale, whiteWall, bodyMat);
            CreateWheel("FR", new Vector3(wheelX, y, wheelZ), tireScale, rimScale, whiteWall, bodyMat);
            CreateWheel("RL", new Vector3(-wheelX, y, -wheelZ), tireScale, rimScale, whiteWall, bodyMat);
            CreateWheel("RR", new Vector3(wheelX, y, -wheelZ), tireScale, rimScale, whiteWall, bodyMat);
        }

        private void CreateWheel(string tag, Vector3 pos, Vector3 tireScale, Vector3 rimScale, bool whiteWall, Material bodyMat)
        {
            CreatePart($"Tire_{tag}", PrimitiveType.Cylinder, pos, new Vector3(tireScale.y, tireScale.x * 0.5f, tireScale.z), Quaternion.Euler(0f, 0f, 90f), bodyMat, false, TireRubberColor);
            Color hubColor = whiteWall ? AccentWhiteColor : RimSilverColor;
            CreatePart($"Rim_{tag}", PrimitiveType.Cylinder, pos, new Vector3(rimScale.y, rimScale.x * 0.55f, rimScale.z), Quaternion.Euler(0f, 0f, 90f), bodyMat, false, hubColor);
        }

        private void BuildBumpersAndLights(float width, float totalLen, float chassisH, float clearance, Material bodyMat)
        {
            float bodyCenterY = clearance + chassisH * 0.5f;
            float bumperY = clearance + 0.05f;
            bool chromeBumpers = Category == VehicleCategory.ClassicCar || Category == VehicleCategory.LuxuryCar || Category == VehicleCategory.PickupTruck;
            Color bumperCol = chromeBumpers ? ChromeTrimColor : TireRubberColor;

            CreatePart("FrontBumper", PrimitiveType.Cube, new Vector3(0f, bumperY, totalLen * 0.495f), new Vector3(width * 0.94f, 0.09f, 0.08f), Quaternion.identity, bodyMat, false, bumperCol);
            CreatePart("RearBumper", PrimitiveType.Cube, new Vector3(0f, bumperY, -totalLen * 0.495f), new Vector3(width * 0.94f, 0.09f, 0.08f), Quaternion.identity, bodyMat, false, bumperCol);

            float lightX = width * 0.31f;
            float lightY = bodyCenterY + 0.04f;
            Vector3 lScale = new Vector3(width * 0.21f, 0.09f, 0.07f);
            CreatePart("HeadlightL", PrimitiveType.Cube, new Vector3(-lightX, lightY, totalLen * 0.49f), lScale, Quaternion.identity, bodyMat, false, HeadlightColor);
            CreatePart("HeadlightR", PrimitiveType.Cube, new Vector3(lightX, lightY, totalLen * 0.49f), lScale, Quaternion.identity, bodyMat, false, HeadlightColor);
            CreatePart("TaillightL", PrimitiveType.Cube, new Vector3(-lightX, lightY, -totalLen * 0.49f), lScale, Quaternion.identity, bodyMat, false, TaillightColor);
            CreatePart("TaillightR", PrimitiveType.Cube, new Vector3(lightX, lightY, -totalLen * 0.49f), lScale, Quaternion.identity, bodyMat, false, TaillightColor);

            // Side mirrors
            float mirrorY = clearance + chassisH + 0.08f;
            CreatePart("MirrorL", PrimitiveType.Cube, new Vector3(-width * 0.54f, mirrorY, totalLen * 0.16f), new Vector3(0.08f, 0.07f, 0.08f), Quaternion.identity, bodyMat, true);
            CreatePart("MirrorR", PrimitiveType.Cube, new Vector3(width * 0.54f, mirrorY, totalLen * 0.16f), new Vector3(0.08f, 0.07f, 0.08f), Quaternion.identity, bodyMat, true);
        }

        private float BuildSportsCar(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            // Twin white racing stripes
            CreatePart("StripeL", PrimitiveType.Cube, new Vector3(-w * 0.14f, baseTop + 0.01f, 0f), new Vector3(w * 0.11f, 0.02f, len * 0.96f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("StripeR", PrimitiveType.Cube, new Vector3(w * 0.14f, baseTop + 0.01f, 0f), new Vector3(w * 0.11f, 0.02f, len * 0.96f), Quaternion.identity, mat, false, AccentWhiteColor);
            // Sleek coupe cabin
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.11f, -len * 0.06f), new Vector3(w * 0.78f, 0.21f, len * 0.44f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.11f, len * 0.16f), new Vector3(w * 0.73f, 0.16f, 0.11f), Quaternion.identity, mat, false, WindowGlassColor);
            CreatePart("RearGlass", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.10f, -len * 0.27f), new Vector3(w * 0.68f, 0.14f, 0.10f), Quaternion.identity, mat, false, WindowGlassColor);
            // Rear spoiler wing + exhaust tips
            CreatePart("Spoiler", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.10f, -len * 0.44f), new Vector3(w * 0.86f, 0.05f, 0.14f), Quaternion.identity, mat, false, TireRubberColor);
            CreatePart("ExhaustL", PrimitiveType.Cylinder, new Vector3(-w * 0.22f, cl + 0.04f, -len * 0.51f), new Vector3(0.07f, 0.05f, 0.07f), Quaternion.Euler(90f, 0f, 0f), mat, false, ChromeTrimColor);
            CreatePart("ExhaustR", PrimitiveType.Cylinder, new Vector3(w * 0.22f, cl + 0.04f, -len * 0.51f), new Vector3(0.07f, 0.05f, 0.07f), Quaternion.Euler(90f, 0f, 0f), mat, false, ChromeTrimColor);
            return baseTop + 0.23f;
        }

        private float BuildSupercar(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("FrontSplitter", PrimitiveType.Cube, new Vector3(0f, cl + 0.02f, len * 0.49f), new Vector3(w * 0.98f, 0.04f, 0.12f), Quaternion.identity, mat, false, TireRubberColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.09f, len * 0.02f), new Vector3(w * 0.72f, 0.18f, len * 0.42f), Quaternion.identity, mat, false, TireRubberColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.09f, len * 0.23f), new Vector3(w * 0.68f, 0.14f, 0.12f), Quaternion.identity, mat, false, WindowGlassColor);
            // Mid-engine louver cover + elevated GT wing
            CreatePart("EngineGlass", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.03f, -len * 0.26f), new Vector3(w * 0.56f, 0.05f, len * 0.22f), Quaternion.identity, mat, false, EcoGlowColor);
            CreatePart("WingStrutL", PrimitiveType.Cube, new Vector3(-w * 0.24f, baseTop + 0.09f, -len * 0.42f), new Vector3(0.05f, 0.16f, 0.08f), Quaternion.identity, mat, false, TireRubberColor);
            CreatePart("WingStrutR", PrimitiveType.Cube, new Vector3(w * 0.24f, baseTop + 0.09f, -len * 0.42f), new Vector3(0.05f, 0.16f, 0.08f), Quaternion.identity, mat, false, TireRubberColor);
            CreatePart("GTWing", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.17f, -len * 0.43f), new Vector3(w * 0.98f, 0.045f, 0.18f), Quaternion.identity, mat, false, GoldTrimColor);
            return baseTop + 0.20f;
        }

        private float BuildSuv(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.14f, -len * 0.10f), new Vector3(w * 0.88f, 0.26f, len * 0.64f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.13f, len * 0.22f), new Vector3(w * 0.82f, 0.18f, 0.10f), Quaternion.identity, mat, false, WindowGlassColor);
            // Roof rack rails + spare tire on rear tailgate
            CreatePart("RoofRailL", PrimitiveType.Cube, new Vector3(-w * 0.34f, baseTop + 0.29f, -len * 0.10f), new Vector3(0.05f, 0.05f, len * 0.52f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("RoofRailR", PrimitiveType.Cube, new Vector3(w * 0.34f, baseTop + 0.29f, -len * 0.10f), new Vector3(0.05f, 0.05f, len * 0.52f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("SpareTire", PrimitiveType.Cylinder, new Vector3(0f, cl + ch * 0.65f, -len * 0.52f), new Vector3(0.24f, 0.07f, 0.24f), Quaternion.Euler(90f, 0f, 0f), mat, false, TireRubberColor);
            CreatePart("SpareHub", PrimitiveType.Cylinder, new Vector3(0f, cl + ch * 0.65f, -len * 0.53f), new Vector3(0.14f, 0.07f, 0.14f), Quaternion.Euler(90f, 0f, 0f), mat, false, RimSilverColor);
            return baseTop + 0.31f;
        }

        private float BuildPickupTruck(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("CrewCab", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.13f, len * 0.10f), new Vector3(w * 0.88f, 0.25f, len * 0.36f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.13f, len * 0.28f), new Vector3(w * 0.80f, 0.17f, 0.10f), Quaternion.identity, mat, false, WindowGlassColor);
            // Open dark cargo bed + rollbar
            CreatePart("BedFloor", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.01f, -len * 0.26f), new Vector3(w * 0.78f, 0.04f, len * 0.40f), Quaternion.identity, mat, false, BedDarkColor);
            CreatePart("BedRailL", PrimitiveType.Cube, new Vector3(-w * 0.44f, baseTop + 0.05f, -len * 0.26f), new Vector3(0.08f, 0.08f, len * 0.44f), Quaternion.identity, mat, true);
            CreatePart("BedRailR", PrimitiveType.Cube, new Vector3(w * 0.44f, baseTop + 0.05f, -len * 0.26f), new Vector3(0.08f, 0.08f, len * 0.44f), Quaternion.identity, mat, true);
            CreatePart("RollBar", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.16f, -len * 0.10f), new Vector3(w * 0.80f, 0.07f, 0.07f), Quaternion.identity, mat, false, ChromeTrimColor);
            return baseTop + 0.28f;
        }

        private float BuildHatchback(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.12f, -len * 0.12f), new Vector3(w * 0.84f, 0.23f, len * 0.62f), Quaternion.identity, mat, true);
            CreatePart("ContrastRoof", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.24f, -len * 0.12f), new Vector3(w * 0.78f, 0.04f, len * 0.54f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.12f, len * 0.19f), new Vector3(w * 0.78f, 0.16f, 0.10f), Quaternion.identity, mat, false, WindowGlassColor);
            CreatePart("RearHatchGlass", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.12f, -len * 0.43f), new Vector3(w * 0.72f, 0.15f, 0.08f), Quaternion.identity, mat, false, WindowGlassColor);
            return baseTop + 0.28f;
        }

        private float BuildSedan(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.11f, -len * 0.04f), new Vector3(w * 0.80f, 0.22f, len * 0.48f), Quaternion.identity, mat, true);
            CreatePart("RoofCap", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.23f, -len * 0.04f), new Vector3(w * 0.70f, 0.04f, len * 0.36f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.11f, len * 0.20f), new Vector3(w * 0.74f, 0.16f, 0.10f), Quaternion.identity, mat, false, WindowGlassColor);
            CreatePart("SideTrim", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.75f, 0f), new Vector3(w * 1.02f, 0.04f, len * 0.86f), Quaternion.identity, mat, false, ChromeTrimColor);
            return baseTop + 0.27f;
        }

        private float BuildRacingCar(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("NoseSplitter", PrimitiveType.Cube, new Vector3(0f, cl + 0.02f, len * 0.50f), new Vector3(w * 0.96f, 0.04f, 0.10f), Quaternion.identity, mat, false, GoldTrimColor);
            CreatePart("HoodNumberPad", PrimitiveType.Cylinder, new Vector3(0f, baseTop + 0.015f, len * 0.28f), new Vector3(w * 0.44f, 0.015f, w * 0.44f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.10f, -len * 0.04f), new Vector3(w * 0.74f, 0.20f, len * 0.44f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.10f, len * 0.18f), new Vector3(w * 0.70f, 0.15f, 0.10f), Quaternion.identity, mat, false, WindowGlassColor);
            CreatePart("RaceWing", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.14f, -len * 0.44f), new Vector3(w * 0.96f, 0.05f, 0.15f), Quaternion.identity, mat, false, AccentWhiteColor);
            return baseTop + 0.22f;
        }

        private float BuildElectricCar(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            // Glowing neon cyan EV front grille bar + lower eco skirt
            CreatePart("EvLightBar", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.62f, len * 0.495f), new Vector3(w * 0.86f, 0.05f, 0.06f), Quaternion.identity, mat, false, EcoGlowColor);
            CreatePart("EvSkirt", PrimitiveType.Cube, new Vector3(0f, cl + 0.04f, 0f), new Vector3(w * 1.02f, 0.05f, len * 0.80f), Quaternion.identity, mat, false, EcoGlowColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.11f, -len * 0.02f), new Vector3(w * 0.82f, 0.21f, len * 0.56f), Quaternion.identity, mat, true);
            CreatePart("GlassRoof", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.22f, -len * 0.02f), new Vector3(w * 0.76f, 0.04f, len * 0.52f), Quaternion.identity, mat, false, WindowGlassColor);
            return baseTop + 0.26f;
        }

        private float BuildClassicCar(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            // Upright vintage chrome radiator grille + twin chrome headlights
            CreatePart("ChromeGrille", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.56f, len * 0.495f), new Vector3(w * 0.36f, ch * 0.75f, 0.07f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.12f, -len * 0.08f), new Vector3(w * 0.76f, 0.22f, len * 0.42f), Quaternion.identity, mat, false, AccentWhiteColor);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.12f, len * 0.13f), new Vector3(w * 0.72f, 0.16f, 0.09f), Quaternion.identity, mat, false, WindowGlassColor);
            return baseTop + 0.25f;
        }

        private float BuildLuxuryCar(float w, float len, float ch, float cl, Material mat)
        {
            float baseTop = cl + ch;
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.5f, 0f), new Vector3(w, ch, len), Quaternion.identity, mat, true);
            CreatePart("LuxuryGrille", PrimitiveType.Cube, new Vector3(0f, cl + ch * 0.56f, len * 0.495f), new Vector3(w * 0.42f, ch * 0.65f, 0.07f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("GoldCrest", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.04f, len * 0.44f), new Vector3(0.06f, 0.07f, 0.06f), Quaternion.identity, mat, false, GoldTrimColor);
            CreatePart("SilverSill", PrimitiveType.Cube, new Vector3(0f, cl + 0.05f, 0f), new Vector3(w * 1.03f, 0.06f, len * 0.90f), Quaternion.identity, mat, false, ChromeTrimColor);
            CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.12f, -len * 0.06f), new Vector3(w * 0.84f, 0.24f, len * 0.58f), Quaternion.identity, mat, true);
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.12f, len * 0.23f), new Vector3(w * 0.78f, 0.17f, 0.10f), Quaternion.identity, mat, false, WindowGlassColor);
            CreatePart("SunRoof", PrimitiveType.Cube, new Vector3(0f, baseTop + 0.25f, -len * 0.06f), new Vector3(w * 0.66f, 0.03f, len * 0.34f), Quaternion.identity, mat, false, WindowGlassColor);
            return baseTop + 0.28f;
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
            if (col != null)
            {
                Destroy(col);
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                if (tintWithBodyColor)
                {
                    _tintedRenderers.Add(rend);
                }
                else if (fixedColor.HasValue)
                {
                    VehicleSkin.ApplyColor(rend, fixedColor.Value, _mpb);
                }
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
