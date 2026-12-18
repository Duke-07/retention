using System;
using System.Collections;
using System.Collections.Generic;
using JamOut.Grid;
using JamOut.Meta;
using UnityEngine;

namespace JamOut.Vehicles
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Vehicle : MonoBehaviour
    {
        public int VehicleId { get; private set; }
        public Direction Facing { get; private set; }
        public string VehicleType { get; private set; }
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

        private static readonly Color WindowGlassColor = new Color(0.55f, 0.92f, 1.00f, 1f);
        private static readonly Color HeadlightColor = new Color(1.00f, 0.95f, 0.35f, 1f);
        private static readonly Color TaillightColor = new Color(1.00f, 0.25f, 0.30f, 1f);
        private static readonly Color WheelColor = new Color(0.16f, 0.18f, 0.24f, 1f);
        private static readonly Color AccentWhiteColor = new Color(0.98f, 0.99f, 1.00f, 1f);
        private static readonly Color RoofArrowColor = new Color(1.00f, 0.92f, 0.22f, 1f);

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
                float s = 1f + 0.07f * Mathf.Sin(_hintPhase);
                transform.localScale = new Vector3(s, s, s);
            }
        }

        public void Configure(
            GridVehicleState state,
            float cellSize,
            SkinSetDefinition skin,
            bool useIndianTheme)
        {
            StopActiveAnim();
            _isHintHighlighted = false;
            transform.localScale = Vector3.one;

            VehicleId = state.Id;
            Facing = state.Direction;
            VehicleType = state.Type;
            IsBlocker = state.IsBlocker;
            CellLength = state.Cells.Length;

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
            const float half = 0.06f;
            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(1f, 1.12f, t / half);
                transform.localScale = new Vector3(s, s, s);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(1.12f, 1f, t / half);
                transform.localScale = new Vector3(s, s, s);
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
            float travelDist = (exitSteps + CellLength + 4.5f) * cellSize;
            Vector3 target = start + transform.forward * travelDist;
            float duration = Mathf.Clamp(0.26f + exitSteps * 0.045f, 0.28f, 0.65f);

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = u * u * u;
                transform.position = Vector3.LerpUnclamped(start, target, eased);
                yield return null;
            }

            _animRoutine = null;
            onComplete?.Invoke(this);
        }

        private IEnumerator BumpRoutine(float cellSize, Action onComplete)
        {
            Vector3 start = HomeWorldPosition;
            Vector3 forwardPos = start + transform.forward * (cellSize * 0.42f);

            ApplyTint(new Color(1f, 0.16f, 0.22f, 1f));

            const float forwardDur = 0.09f;
            float t = 0f;
            while (t < forwardDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / forwardDur);
                transform.position = Vector3.Lerp(start, forwardPos, u);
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
                yield return null;
            }

            transform.position = start;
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
                _collider.enabled = false;
                _collider.size = new Vector3(cellSize * 0.7f, 0.6f, cellSize * 0.7f);
                _collider.center = new Vector3(0f, 0.3f, 0f);

                CreatePart("Shadow", PrimitiveType.Quad, new Vector3(0f, 0.02f, 0f), new Vector3(cellSize * 0.76f, cellSize * 0.76f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

                if (useIndianTheme)
                {
                    // Cute stylized cartoon street cow blocker
                    CreatePart("CowBody", PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.36f, 0.62f) * cellSize, Quaternion.identity, bodyMat, true);
                    CreatePart("CowHead", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.34f * cellSize), new Vector3(0.26f, 0.24f, 0.24f) * cellSize, Quaternion.identity, bodyMat, true);
                    CreatePart("CowSnout", PrimitiveType.Cube, new Vector3(0f, 0.36f, 0.47f * cellSize), new Vector3(0.20f, 0.12f, 0.10f) * cellSize, Quaternion.identity, bodyMat, false, new Color(1.0f, 0.66f, 0.76f, 1f));
                    CreatePart("CowSpot", PrimitiveType.Cube, new Vector3(0.08f * cellSize, 0.46f, -0.08f * cellSize), new Vector3(0.24f, 0.04f, 0.22f) * cellSize, Quaternion.identity, bodyMat, false, WheelColor);
                    CreatePart("CowHorns", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0.30f * cellSize), new Vector3(0.32f, 0.06f, 0.06f) * cellSize, Quaternion.identity, bodyMat, false, HeadlightColor);
                }
                else
                {
                    // Bright striped traffic cone / toy barrier
                    CreatePart("BarrierBase", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.64f * cellSize, 0.12f, 0.64f * cellSize), Quaternion.identity, bodyMat, false, WheelColor);
                    CreatePart("ConeBody", PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(0.46f * cellSize, 0.26f, 0.46f * cellSize), Quaternion.identity, bodyMat, true);
                    CreatePart("ConeStripe", PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(0.49f * cellSize, 0.08f, 0.49f * cellSize), Quaternion.identity, bodyMat, false, AccentWhiteColor);
                }
                return;
            }

            _collider.enabled = true;
            float totalLen = Mathf.Max(0.75f, CellLength * 0.88f) * cellSize;
            float width = cellSize * 0.72f;
            float bodyHeight = string.Equals(VehicleType, "bus", StringComparison.OrdinalIgnoreCase) ? 0.56f
                             : string.Equals(VehicleType, "truck", StringComparison.OrdinalIgnoreCase) ? 0.50f
                             : 0.36f;

            _collider.size = new Vector3(width * 1.05f, bodyHeight + 0.35f, totalLen);
            _collider.center = new Vector3(0f, (bodyHeight + 0.2f) * 0.5f, 0f);

            // Blob shadow
            CreatePart("BlobShadow", PrimitiveType.Quad, new Vector3(0f, 0.02f, 0f), new Vector3(width * 1.08f, totalLen * 1.04f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

            // Cute side wheels
            float wheelX = width * 0.48f;
            float wheelZ = totalLen * 0.30f;
            Vector3 wheelScale = new Vector3(0.11f, 0.20f, 0.26f);
            CreatePart("WheelFL", PrimitiveType.Cube, new Vector3(-wheelX, 0.11f, wheelZ), wheelScale, Quaternion.identity, bodyMat, false, WheelColor);
            CreatePart("WheelFR", PrimitiveType.Cube, new Vector3(wheelX, 0.11f, wheelZ), wheelScale, Quaternion.identity, bodyMat, false, WheelColor);
            CreatePart("WheelRL", PrimitiveType.Cube, new Vector3(-wheelX, 0.11f, -wheelZ), wheelScale, Quaternion.identity, bodyMat, false, WheelColor);
            CreatePart("WheelRR", PrimitiveType.Cube, new Vector3(wheelX, 0.11f, -wheelZ), wheelScale, Quaternion.identity, bodyMat, false, WheelColor);

            // Main toy chassis
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, bodyHeight * 0.5f + 0.10f, 0f), new Vector3(width, bodyHeight, totalLen), Quaternion.identity, bodyMat, true);

            // Bright bumper & glowing headlights/taillights
            float lightX = width * 0.30f;
            float lightY = bodyHeight * 0.45f + 0.10f;
            Vector3 lightScale = new Vector3(width * 0.22f, 0.11f, 0.08f);
            CreatePart("HeadlightL", PrimitiveType.Cube, new Vector3(-lightX, lightY, totalLen * 0.49f), lightScale, Quaternion.identity, bodyMat, false, HeadlightColor);
            CreatePart("HeadlightR", PrimitiveType.Cube, new Vector3(lightX, lightY, totalLen * 0.49f), lightScale, Quaternion.identity, bodyMat, false, HeadlightColor);
            CreatePart("TaillightL", PrimitiveType.Cube, new Vector3(-lightX, lightY, -totalLen * 0.49f), lightScale, Quaternion.identity, bodyMat, false, TaillightColor);
            CreatePart("TaillightR", PrimitiveType.Cube, new Vector3(lightX, lightY, -totalLen * 0.49f), lightScale, Quaternion.identity, bodyMat, false, TaillightColor);

            // Cabin / roof detail with bright contrast
            float roofY;
            if (string.Equals(VehicleType, "truck", StringComparison.OrdinalIgnoreCase))
            {
                // Colorful cab at front + bright white toy cargo box behind
                CreatePart("TruckCab", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.18f, totalLen * 0.28f), new Vector3(width * 0.86f, 0.26f, totalLen * 0.30f), Quaternion.identity, bodyMat, true);
                CreatePart("CargoBox", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.20f, -totalLen * 0.16f), new Vector3(width * 0.90f, 0.30f, totalLen * 0.56f), Quaternion.identity, bodyMat, false, AccentWhiteColor);
                roofY = bodyHeight + 0.37f;
            }
            else if (string.Equals(VehicleType, "bus", StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("BusRoof", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.13f, 0f), new Vector3(width * 0.86f, 0.10f, totalLen * 0.90f), Quaternion.identity, bodyMat, false, AccentWhiteColor);
                roofY = bodyHeight + 0.20f;
            }
            else
            {
                CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.17f, -totalLen * 0.04f), new Vector3(width * 0.78f, 0.22f, totalLen * 0.52f), Quaternion.identity, bodyMat, true);
                CreatePart("RoofCap", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.29f, -totalLen * 0.04f), new Vector3(width * 0.66f, 0.04f, totalLen * 0.38f), Quaternion.identity, bodyMat, false, AccentWhiteColor);
                roofY = bodyHeight + 0.33f;
            }

            // Glossy cyan windshield (+Z front)
            CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.17f, totalLen * 0.21f), new Vector3(width * 0.74f, 0.16f, 0.12f), Quaternion.identity, bodyMat, false, WindowGlassColor);

            // Bright gold/yellow forward directional arrow on roof
            CreatePart("ArrowShaft", PrimitiveType.Cube, new Vector3(0f, roofY, -0.04f), new Vector3(width * 0.18f, 0.04f, 0.26f), Quaternion.identity, bodyMat, false, RoofArrowColor);
            CreatePart("ArrowHead", PrimitiveType.Cube, new Vector3(0f, roofY, 0.11f), new Vector3(width * 0.30f, 0.04f, 0.14f), Quaternion.Euler(0f, 45f, 0f), bodyMat, false, RoofArrowColor);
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
