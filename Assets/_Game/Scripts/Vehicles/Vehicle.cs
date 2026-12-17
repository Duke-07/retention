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

        private readonly List<Renderer> _tintedRenderers = new List<Renderer>();
        private readonly List<GameObject> _visualParts = new List<GameObject>();
        private MaterialPropertyBlock _mpb;
        private BoxCollider _collider;
        private Color _baseColor;
        private Coroutine _animRoutine;
        private bool _isHintHighlighted;
        private float _hintPhase;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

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
                float s = 1f + 0.06f * Mathf.Sin(_hintPhase);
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

            // Compute world center of occupied cells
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
                float s = Mathf.Lerp(1f, 1.1f, t / half);
                transform.localScale = new Vector3(s, s, s);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(1.1f, 1f, t / half);
                transform.localScale = new Vector3(s, s, s);
                yield return null;
            }
            transform.localScale = Vector3.one;
            _animRoutine = null;
        }

        private IEnumerator ExitRoutine(int exitSteps, float cellSize, Action onDust, Action<Vehicle> onComplete)
        {
            // Quick tap pop followed by ease-in acceleration past the grid border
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
                float eased = u * u * u; // Ease-in acceleration (G9)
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

            // Red flash on bump (G9)
            ApplyTint(new Color(1f, 0.2f, 0.2f, 1f));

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

                CreatePart("Shadow", PrimitiveType.Quad, new Vector3(0f, 0.02f, 0f), new Vector3(cellSize * 0.72f, cellSize * 0.72f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

                if (useIndianTheme)
                {
                    // Stylized low-poly street cow blocker
                    CreatePart("CowBody", PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.42f, 0.38f, 0.62f) * cellSize, Quaternion.identity, bodyMat, true);
                    CreatePart("CowHead", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.34f * cellSize), new Vector3(0.24f, 0.24f, 0.24f) * cellSize, Quaternion.identity, bodyMat, true);
                    CreatePart("CowSpot", PrimitiveType.Cube, new Vector3(0.05f * cellSize, 0.48f, -0.05f * cellSize), new Vector3(0.28f, 0.05f, 0.24f) * cellSize, Quaternion.identity, shadowMat, false);
                }
                else
                {
                    // Neutral traffic barrier / bollard
                    CreatePart("Barrier", PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.55f * cellSize, 0.32f, 0.55f * cellSize), Quaternion.identity, bodyMat, true);
                }
                return;
            }

            _collider.enabled = true;
            float totalLen = Mathf.Max(0.75f, CellLength * 0.88f) * cellSize;
            float width = cellSize * 0.72f;
            float bodyHeight = string.Equals(VehicleType, "bus", StringComparison.OrdinalIgnoreCase) ? 0.58f
                             : string.Equals(VehicleType, "truck", StringComparison.OrdinalIgnoreCase) ? 0.54f
                             : 0.38f;

            _collider.size = new Vector3(width * 1.05f, bodyHeight + 0.35f, totalLen);
            _collider.center = new Vector3(0f, (bodyHeight + 0.2f) * 0.5f, 0f);

            // Blob shadow (G9: no realtime shadows)
            CreatePart("BlobShadow", PrimitiveType.Quad, new Vector3(0f, 0.02f, 0f), new Vector3(width * 1.05f, totalLen * 1.02f, 1f), Quaternion.Euler(90f, 0f, 0f), shadowMat, false);

            // Main chassis
            CreatePart("Chassis", PrimitiveType.Cube, new Vector3(0f, bodyHeight * 0.5f + 0.06f, 0f), new Vector3(width, bodyHeight, totalLen), Quaternion.identity, bodyMat, true);

            // Cabin / roof detail
            if (string.Equals(VehicleType, "truck", StringComparison.OrdinalIgnoreCase))
            {
                // Cab at the front (+Z), cargo bed behind
                CreatePart("TruckCab", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.14f, totalLen * 0.28f), new Vector3(width * 0.86f, 0.28f, totalLen * 0.30f), Quaternion.identity, bodyMat, true);
            }
            else if (string.Equals(VehicleType, "bus", StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("BusRoof", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.09f, 0f), new Vector3(width * 0.84f, 0.10f, totalLen * 0.88f), Quaternion.identity, bodyMat, true);
            }
            else
            {
                CreatePart("Cabin", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.14f, -totalLen * 0.05f), new Vector3(width * 0.78f, 0.24f, totalLen * 0.52f), Quaternion.identity, bodyMat, true);
            }

            // Windshield & directional chevron on roof/front so facing direction is 100% readable at a glance
            GameObject windshield = CreatePart("Windshield", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.13f, totalLen * 0.22f), new Vector3(width * 0.72f, 0.16f, 0.10f), Quaternion.identity, shadowMat, false);
            windshield.name = "Windshield";

            // Bright forward directional nose marker (+Z)
            CreatePart("FrontNoseIndicator", PrimitiveType.Cube, new Vector3(0f, bodyHeight + 0.28f, totalLen * 0.14f), new Vector3(width * 0.22f, 0.04f, totalLen * 0.22f), Quaternion.identity, shadowMat, false);
        }

        private GameObject CreatePart(string partName, PrimitiveType primitive, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat, bool tintWithBodyColor)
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
            }

            _visualParts.Add(go);
            return go;
        }

        private void ApplyTint(Color col)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _mpb.SetColor(BaseColorId, col);
            _mpb.SetColor(LegacyColorId, col);

            for (int i = 0; i < _tintedRenderers.Count; i++)
            {
                if (_tintedRenderers[i] != null)
                {
                    _tintedRenderers[i].SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
