using System.Collections.Generic;
using JamOut.Core;
using JamOut.Grid;
using JamOut.Levels;
using JamOut.Meta;
using UnityEngine;

namespace JamOut.Vehicles
{
    public sealed class VehicleSpawner : MonoBehaviour
    {
        [SerializeField] private float cellSize = 1.20f;

        private readonly Queue<Vehicle> _vehiclePool = new Queue<Vehicle>();
        private readonly Dictionary<int, Vehicle> _activeVehicles = new Dictionary<int, Vehicle>();
        private readonly List<GameObject> _boardObjects = new List<GameObject>();
        private readonly List<(Transform tr, Vector3 basePos, float phase, int mode)> _animatedProps =
            new List<(Transform tr, Vector3 basePos, float phase, int mode)>();
        private readonly Queue<ParticleSystem> _dustPool = new Queue<ParticleSystem>();

        private Transform _boardRoot;
        private Transform _vehiclesRoot;
        private Transform _poolRoot;
        private ParticleSystem _confettiPs;
        private Coroutine _camGlideRoutine;
        private bool _reducedEffects;

        public float CellSize => cellSize;
        public IReadOnlyDictionary<int, Vehicle> ActiveVehicles => _activeVehicles;

        public void SetGraphicsQuality(int qualityLevel)
        {
            _reducedEffects = qualityLevel <= 0;
        }

        private void Update()
        {
            if (_animatedProps.Count == 0 || _reducedEffects) return;
            float t = Time.time;
            for (int i = 0; i < _animatedProps.Count; i++)
            {
                var item = _animatedProps[i];
                if (item.tr == null) continue;
                if (item.mode == 1) // Gentle swaying cloud
                {
                    item.tr.position = item.basePos + new Vector3(Mathf.Sin(t * 0.35f + item.phase) * 0.25f, 0f, 0f);
                }
                else if (item.mode == 2) // Bobbing boat in harbor
                {
                    item.tr.position = item.basePos + new Vector3(0f, Mathf.Sin(t * 1.4f + item.phase) * 0.08f, 0f);
                    item.tr.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f + item.phase) * 3f, item.phase * 12f, 0f);
                }
                else // Subtle toll gate breathing/beacon
                {
                    float s = 1f + Mathf.Sin(t * 3.5f + item.phase) * 0.08f;
                    item.tr.localScale = new Vector3(s, s, s);
                }
            }
        }

        private void EnsureRoots()
        {
            if (_boardRoot == null)
            {
                _boardRoot = new GameObject("BoardRoot").transform;
                _boardRoot.SetParent(transform, false);
            }
            if (_vehiclesRoot == null)
            {
                _vehiclesRoot = new GameObject("VehiclesRoot").transform;
                _vehiclesRoot.SetParent(transform, false);
            }
            if (_poolRoot == null)
            {
                _poolRoot = new GameObject("PoolRoot").transform;
                _poolRoot.SetParent(transform, false);
                _poolRoot.gameObject.SetActive(false);
            }
        }

        public void ClearBoard()
        {
            foreach (Vehicle v in _activeVehicles.Values)
            {
                if (v != null)
                {
                    v.gameObject.SetActive(false);
                    v.transform.SetParent(_poolRoot, false);
                    _vehiclePool.Enqueue(v);
                }
            }
            _activeVehicles.Clear();

            for (int i = 0; i < _boardObjects.Count; i++)
            {
                if (_boardObjects[i] != null) Destroy(_boardObjects[i]);
            }
            _boardObjects.Clear();
            _animatedProps.Clear();
        }

        public void SpawnLevel(LevelData level, GridModel grid, SkinManager skinManager, Camera cam = null)
        {
            EnsureRoots();
            ClearBoard();

            WorldTheme world = LevelDifficulty.GetWorldForLevel(level.id);
            ApplyWorldLightingAndSky(world, cam);
            BuildRealisticParkingFacility(level.width, level.height, grid, world);

            SkinSetDefinition activeSkin = skinManager != null ? skinManager.GetActiveSkin() : null;
            bool useIndian = skinManager != null && skinManager.UseIndianTrafficTheme;
            int preferredCategory = skinManager != null ? skinManager.PreferredCarCategory : -1;

            foreach (GridVehicleState gv in grid.Vehicles.Values)
            {
                Vehicle v = RentVehicle();
                v.transform.SetParent(_vehiclesRoot, false);
                v.Configure(gv, cellSize, activeSkin, useIndian, level.id, preferredCategory);
                _activeVehicles[gv.Id] = v;
            }
        }

        public void ReturnVehicle(Vehicle v)
        {
            if (v == null) return;
            _activeVehicles.Remove(v.VehicleId);
            v.gameObject.SetActive(false);
            v.transform.SetParent(_poolRoot, false);
            _vehiclePool.Enqueue(v);
        }

        public Vector3 FitCameraToGrid(Camera cam, int width, int height, bool animateIntro = false)
        {
            if (cam == null) return Vector3.zero;

            cam.orthographic = true;
            // Elevated diagonal isometric parking-lot camera (inspired by reference images 2 & 3!)
            cam.transform.rotation = Quaternion.Euler(49f, -18f, 0f);

            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;
            Vector3 target = new Vector3(centerX, 0f, centerZ - cellSize * 0.15f);
            Vector3 finalPos = target - cam.transform.forward * 26f;

            float worldW = (width + 3.8f) * cellSize;
            float worldH = (height + 4.4f) * cellSize;
            float aspect = Mathf.Max(0.45f, cam.aspect);

            float orthoForWidth = (worldW * 0.5f) / aspect;
            float orthoForHeight = (worldH * 0.5f) * Mathf.Sin(49f * Mathf.Deg2Rad);
            float finalSize = Mathf.Max(orthoForWidth, orthoForHeight, 5.2f);

            if (_camGlideRoutine != null)
            {
                StopCoroutine(_camGlideRoutine);
                _camGlideRoutine = null;
            }

            if (animateIntro && !_reducedEffects)
            {
                cam.transform.position = finalPos;
                _camGlideRoutine = StartCoroutine(CameraZoomInRoutine(cam, finalSize * 1.12f, finalSize, 0.42f));
            }
            else
            {
                cam.transform.position = finalPos;
                cam.orthographicSize = finalSize;
            }
            return finalPos;
        }

        private System.Collections.IEnumerator CameraZoomInRoutine(Camera cam, float startSize, float targetSize, float duration)
        {
            float t = 0f;
            while (t < duration && cam != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                cam.orthographicSize = Mathf.Lerp(startSize, targetSize, eased);
                yield return null;
            }
            if (cam != null) cam.orthographicSize = targetSize;
            _camGlideRoutine = null;
        }

        public void SpawnExitDust(Vector3 worldPos, Color? tintColor = null)
        {
            if (_reducedEffects) return;
            EnsureRoots();
            ParticleSystem ps = _dustPool.Count > 0 ? _dustPool.Dequeue() : CreateDustParticleSystem();
            ps.transform.position = worldPos + Vector3.up * 0.25f;

            var main = ps.main;
            Color primary = Color.white;
            Color secondary = tintColor ?? new Color(0.95f, 0.95f, 0.98f, 0.85f);
            main.startColor = new ParticleSystem.MinMaxGradient(primary, Color.Lerp(primary, secondary, 0.35f));

            ps.gameObject.SetActive(true);
            ps.Play();
            StartCoroutine(RecycleDustLater(ps, 0.85f));
        }

        public void PlayWinConfetti(int width, int height)
        {
            EnsureRoots();
            if (_confettiPs == null) _confettiPs = CreateConfettiSystem();
            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;
            _confettiPs.transform.position = new Vector3(centerX, 2.8f, centerZ);
            _confettiPs.Play();
        }

        private System.Collections.IEnumerator RecycleDustLater(ParticleSystem ps, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
                _dustPool.Enqueue(ps);
            }
        }

        private Vehicle RentVehicle()
        {
            if (_vehiclePool.Count > 0) return _vehiclePool.Dequeue();
            var go = new GameObject("Vehicle");
            go.AddComponent<BoxCollider>();
            return go.AddComponent<Vehicle>();
        }

        private static void ApplyWorldLightingAndSky(WorldTheme world, Camera cam)
        {
            Color sky;
            Color ambient;
            switch (world)
            {
                case WorldTheme.CandyHarbor:
                    sky = new Color(0.24f, 0.78f, 0.94f, 1f);
                    ambient = new Color(0.76f, 0.84f, 0.90f, 1f);
                    break;
                case WorldTheme.TwilightCity:
                    sky = new Color(0.22f, 0.20f, 0.48f, 1f);
                    ambient = new Color(0.70f, 0.68f, 0.88f, 1f);
                    break;
                case WorldTheme.RoyalGrandPrix:
                    sky = new Color(0.95f, 0.62f, 0.36f, 1f);
                    ambient = new Color(0.86f, 0.78f, 0.70f, 1f);
                    break;
                default: // Sunny Indian City Parking
                    sky = new Color(0.32f, 0.74f, 0.98f, 1f);
                    ambient = new Color(0.78f, 0.80f, 0.82f, 1f);
                    break;
            }

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = sky;
            }
            RenderSettings.ambientLight = ambient;
        }

        private void BuildRealisticParkingFacility(int width, int height, GridModel grid, WorldTheme world)
        {
            Material bodyMat = VehicleSkin.GetSharedBodyMaterial();
            Material concreteMat = world == WorldTheme.CandyHarbor
                ? VehicleSkin.GetSharedHexPaverMaterial()
                : VehicleSkin.GetSharedConcreteMaterial();
            Material asphaltMat = VehicleSkin.GetSharedAsphaltMaterial();
            Material hazardMat = VehicleSkin.GetSharedHazardStripeMaterial();
            var mpb = new MaterialPropertyBlock();

            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;
            float lotW = width * cellSize + 0.55f;
            float lotH = height * cellSize + 0.55f;
            float roadWidth = 2.65f * cellSize;

            ResolveParkingColors(
                world,
                out Color groundMatColor,
                out Color asphaltColor,
                out Color lotSlabColor,
                out Color stripeColor,
                out Color sidewalkColor,
                out Color curbAccentColor);

            // 1. Wide distant ground plane (grass/city lawn or harbor water)
            CreateBoardBlock(
                "OuterGroundPlane", PrimitiveType.Cube,
                new Vector3(centerX, -0.30f, centerZ),
                new Vector3((width + 26f) * cellSize, 0.14f, (height + 26f) * cellSize),
                bodyMat, groundMatColor, mpb);

            // 2. Surrounding 4-lane dark asphalt road loop around the parking facility
            float outerRoadW = lotW + roadWidth * 2f;
            float outerRoadH = lotH + roadWidth * 2f;
            CreateBoardBlock(
                "PerimeterAsphaltRoad", PrimitiveType.Cube,
                new Vector3(centerX, -0.17f, centerZ),
                new Vector3(outerRoadW, 0.14f, outerRoadH),
                asphaltMat, asphaltColor, mpb);

            // 3. Elevated Concrete / Interlocking Paver Parking Lot Slab (NO checkerboard squares!)
            CreateBoardBlock(
                "ParkingLotSlab", PrimitiveType.Cube,
                new Vector3(centerX, -0.055f, centerZ),
                new Vector3(lotW, 0.12f, lotH),
                concreteMat, lotSlabColor, mpb);

            // 4. Painted White & Yellow Parking Stall Markings (crisp bay lines matching reference images)
            BuildParkingMarkings(width, height, centerX, centerZ, grid, stripeColor, bodyMat, mpb);

            // 5. Road Lane Markings: Double yellow center lines, crosswalk zebra stripes & white directional arrows
            BuildPerimeterRoadMarkings(centerX, centerZ, lotW, lotH, roadWidth, bodyMat, mpb);

            // 6. Yellow/Black Striped Parking Curb Bumpers + Red/White Toll Boom Gates at exit corners
            BuildCurbsAndTollGates(centerX, centerZ, lotW, lotH, hazardMat, bodyMat, curbAccentColor, mpb);

            // 7. Surrounding City Blocks: Raised sidewalk islands, multi-story buildings with windows, lush trees & decor!
            BuildCitySurroundings(width, height, centerX, centerZ, lotW, lotH, roadWidth, world, bodyMat, asphaltMat, sidewalkColor, curbAccentColor, mpb);
        }

        private static void ResolveParkingColors(
            WorldTheme world,
            out Color groundMatColor,
            out Color asphaltColor,
            out Color lotSlabColor,
            out Color stripeColor,
            out Color sidewalkColor,
            out Color curbAccentColor)
        {
            switch (world)
            {
                case WorldTheme.CandyHarbor:
                    groundMatColor = new Color(0.16f, 0.78f, 0.94f, 1f); // Harbor sea water
                    asphaltColor = new Color(0.28f, 0.30f, 0.34f, 1f);
                    lotSlabColor = new Color(0.76f, 0.76f, 0.78f, 1f);   // Harbor hex paver gray
                    stripeColor = new Color(0.98f, 0.98f, 0.96f, 1f);
                    sidewalkColor = new Color(0.92f, 0.86f, 0.74f, 1f);
                    curbAccentColor = new Color(0.98f, 0.30f, 0.32f, 1f);
                    break;
                case WorldTheme.TwilightCity:
                    groundMatColor = new Color(0.18f, 0.20f, 0.34f, 1f);
                    asphaltColor = new Color(0.22f, 0.24f, 0.30f, 1f);
                    lotSlabColor = new Color(0.46f, 0.48f, 0.56f, 1f);   // Sleek slate deck
                    stripeColor = new Color(0.98f, 0.86f, 0.24f, 1f);    // Illuminated yellow stall stripes
                    sidewalkColor = new Color(0.72f, 0.70f, 0.80f, 1f);
                    curbAccentColor = new Color(0.24f, 0.86f, 0.98f, 1f);
                    break;
                case WorldTheme.RoyalGrandPrix:
                    groundMatColor = new Color(0.26f, 0.68f, 0.36f, 1f);
                    asphaltColor = new Color(0.26f, 0.28f, 0.32f, 1f);
                    lotSlabColor = new Color(0.68f, 0.66f, 0.62f, 1f);   // Warm paddock concrete
                    stripeColor = new Color(1.00f, 0.92f, 0.36f, 1f);
                    sidewalkColor = new Color(0.94f, 0.90f, 0.82f, 1f);
                    curbAccentColor = new Color(0.95f, 0.24f, 0.24f, 1f);
                    break;
                default: // Sunny Suburbs / Indian City Parking (matches Reference Image 2!)
                    groundMatColor = new Color(0.56f, 0.82f, 0.62f, 1f); // Soft park mint-grass around sidewalks
                    asphaltColor = new Color(0.29f, 0.31f, 0.35f, 1f);   // Realistic charcoal asphalt
                    lotSlabColor = new Color(0.66f, 0.62f, 0.57f, 1f);   // Warm concrete parking slab
                    stripeColor = new Color(0.98f, 0.97f, 0.94f, 1f);    // Crisp white bay lines
                    sidewalkColor = new Color(0.93f, 0.89f, 0.80f, 1f);  // Cream stone sidewalk
                    curbAccentColor = new Color(0.88f, 0.24f, 0.26f, 1f);// Red city sidewalk curb
                    break;
            }
        }

        private void BuildParkingMarkings(
            int width,
            int height,
            float centerX,
            float centerZ,
            GridModel grid,
            Color stripeColor,
            Material mat,
            MaterialPropertyBlock mpb)
        {
            const float y = 0.009f;
            float lineW = 0.065f;
            Color yellowMark = new Color(0.98f, 0.82f, 0.16f, 1f);

            // Subtle bay guide lines dividing cells (crisp painted T / | lines rather than solid checkerboard boxes)
            for (int x = 0; x <= width; x++)
            {
                float wx = (x - 0.5f) * cellSize;
                bool isOuter = (x == 0 || x == width);
                CreateBoardBlock(
                    $"BayLineV_{x}", PrimitiveType.Cube,
                    new Vector3(wx, y, centerZ),
                    new Vector3(isOuter ? lineW * 1.4f : lineW, 0.008f, height * cellSize - 0.12f),
                    mat, isOuter ? yellowMark : stripeColor, mpb);
            }

            // Horizontal dashed tick separators so stalls feel realistic and readable without clutter
            for (int yIdx = 0; yIdx <= height; yIdx++)
            {
                float wz = (yIdx - 0.5f) * cellSize;
                bool isOuter = (yIdx == 0 || yIdx == height);
                if (isOuter)
                {
                    CreateBoardBlock(
                        $"BayLineH_{yIdx}", PrimitiveType.Cube,
                        new Vector3(centerX, y, wz),
                        new Vector3(width * cellSize - 0.12f, 0.008f, lineW * 1.4f),
                        mat, yellowMark, mpb);
                }
                else
                {
                    for (int x = 0; x < width; x++)
                    {
                        float wx = x * cellSize;
                        CreateBoardBlock(
                            $"BayTick_{x}_{yIdx}", PrimitiveType.Cube,
                            new Vector3(wx, y, wz),
                            new Vector3(cellSize * 0.42f, 0.008f, lineW * 0.78f),
                            mat, new Color(stripeColor.r, stripeColor.g, stripeColor.b, 0.82f), mpb);
                    }
                }
            }

            // Painted directional lane arrows on the parking lot exit spots underneath vehicles (subtle white chevrons)
            if (grid != null)
            {
                foreach (GridVehicleState v in grid.Vehicles.Values)
                {
                    if (v.IsBlocker) continue;
                    Vector2Int front = v.FrontCell;
                    Vector2Int d = v.Direction.ToVector();
                    Vector3 arrowPos = new Vector3((front.x + d.x * 0.2f) * cellSize, y + 0.002f, (front.y + d.y * 0.2f) * cellSize);
                    float yaw = v.Direction.ToYawDegrees();
                    GameObject arrow = CreateBoardBlock(
                        $"FloorArrow_{v.Id}", PrimitiveType.Cube,
                        arrowPos, new Vector3(0.14f, 0.006f, 0.24f),
                        mat, yellowMark, mpb);
                    arrow.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                }
            }
        }

        private void BuildPerimeterRoadMarkings(
            float centerX,
            float centerZ,
            float lotW,
            float lotH,
            float roadWidth,
            Material mat,
            MaterialPropertyBlock mpb)
        {
            const float ry = -0.095f;
            Color whiteLine = new Color(0.96f, 0.96f, 0.95f, 1f);
            Color yellowLine = new Color(0.98f, 0.80f, 0.14f, 1f);

            float roadMidX = lotW * 0.5f + roadWidth * 0.50f;
            float roadMidZ = lotH * 0.5f + roadWidth * 0.50f;
            float spanX = lotW + roadWidth * 0.6f;
            float spanZ = lotH + roadWidth * 0.6f;

            // Double yellow highway stripes along North/South/East/West perimeter roads
            for (int side = -1; side <= 1; side += 2)
            {
                // North & South double yellow stripes
                CreateBoardBlock($"RoadY_NS_A_{side}", PrimitiveType.Cube, new Vector3(centerX, ry, centerZ + side * (roadMidZ - 0.12f)), new Vector3(spanX, 0.008f, 0.09f), mat, yellowLine, mpb);
                CreateBoardBlock($"RoadY_NS_B_{side}", PrimitiveType.Cube, new Vector3(centerX, ry, centerZ + side * (roadMidZ + 0.12f)), new Vector3(spanX, 0.008f, 0.09f), mat, yellowLine, mpb);
                // East & West double yellow stripes
                CreateBoardBlock($"RoadY_EW_A_{side}", PrimitiveType.Cube, new Vector3(centerX + side * (roadMidX - 0.12f), ry, centerZ), new Vector3(0.09f, 0.008f, spanZ), mat, yellowLine, mpb);
                CreateBoardBlock($"RoadY_EW_B_{side}", PrimitiveType.Cube, new Vector3(centerX + side * (roadMidX + 0.12f), ry, centerZ), new Vector3(0.09f, 0.008f, spanZ), mat, yellowLine, mpb);

                // Painted white road directional arrows (>>)
                SpawnRoadChevron(new Vector3(centerX - 1.2f, ry + 0.003f, centerZ + side * (roadMidZ + 0.58f)), side > 0 ? 90f : -90f, whiteLine, mat, mpb);
                SpawnRoadChevron(new Vector3(centerX + 1.2f, ry + 0.003f, centerZ + side * (roadMidZ - 0.58f)), side > 0 ? -90f : 90f, whiteLine, mat, mpb);
                SpawnRoadChevron(new Vector3(centerX + side * (roadMidX + 0.58f), ry + 0.003f, centerZ), side > 0 ? 0f : 180f, whiteLine, mat, mpb);
            }

            // Zebra crosswalk bars near parking exits
            for (int c = -2; c <= 2; c++)
            {
                float off = c * 0.42f;
                CreateBoardBlock($"ZebraN_{c}", PrimitiveType.Cube, new Vector3(centerX + lotW * 0.5f + roadWidth * 0.46f, ry + 0.002f, centerZ + lotH * 0.5f + 0.45f + off), new Vector3(0.95f, 0.008f, 0.19f), mat, whiteLine, mpb);
                CreateBoardBlock($"ZebraS_{c}", PrimitiveType.Cube, new Vector3(centerX - lotW * 0.5f - roadWidth * 0.46f, ry + 0.002f, centerZ - lotH * 0.5f - 0.45f + off), new Vector3(0.95f, 0.008f, 0.19f), mat, whiteLine, mpb);
            }
        }

        private void SpawnRoadChevron(Vector3 pos, float yawDeg, Color color, Material mat, MaterialPropertyBlock mpb)
        {
            var root = new GameObject("RoadChevron");
            root.transform.SetParent(_boardRoot, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            _boardObjects.Add(root);

            CreateChildBlock(root.transform, PrimitiveType.Cube, new Vector3(-0.22f, 0f, -0.08f), new Vector3(0.16f, 0.01f, 0.56f), mat, color, mpb, Quaternion.Euler(0f, 38f, 0f));
            CreateChildBlock(root.transform, PrimitiveType.Cube, new Vector3(0.22f, 0f, -0.08f), new Vector3(0.16f, 0.01f, 0.56f), mat, color, mpb, Quaternion.Euler(0f, -38f, 0f));
        }

        private void BuildCurbsAndTollGates(
            float centerX,
            float centerZ,
            float lotW,
            float lotH,
            Material hazardMat,
            Material bodyMat,
            Color accentColor,
            MaterialPropertyBlock mpb)
        {
            // Striped yellow-black corner curb bumpers framing the parking slab
            float hw = lotW * 0.5f + 0.06f;
            float hh = lotH * 0.5f + 0.06f;
            Color hazardTint = new Color(1.00f, 0.84f, 0.14f, 1f);
            Color whiteRedGate = new Color(1.00f, 0.30f, 0.28f, 1f);

            Vector3[] cornerPositions =
            {
                new Vector3(centerX - hw, 0.02f, centerZ - hh),
                new Vector3(centerX + hw, 0.02f, centerZ - hh),
                new Vector3(centerX - hw, 0.02f, centerZ + hh),
                new Vector3(centerX + hw, 0.02f, centerZ + hh)
            };

            for (int i = 0; i < cornerPositions.Length; i++)
            {
                CreateBoardBlock($"CurbBumperX_{i}", PrimitiveType.Cube, cornerPositions[i] + new Vector3(i % 2 == 0 ? 0.45f : -0.45f, 0f, 0f), new Vector3(0.90f, 0.15f, 0.18f), hazardMat, hazardTint, mpb);
                CreateBoardBlock($"CurbBumperZ_{i}", PrimitiveType.Cube, cornerPositions[i] + new Vector3(0f, 0f, i < 2 ? 0.45f : -0.45f), new Vector3(0.18f, 0.15f, 0.90f), hazardMat, hazardTint, mpb);
            }

            // Iconic Toll Booth Post + Open Red/White Boom-Gate Arm at exit corners (raised vertically at 35° so never blocks cars!)
            SpawnTollGate(new Vector3(centerX - hw - 0.18f, 0f, centerZ + hh - 0.25f), 0f, bodyMat, hazardMat, whiteRedGate, mpb);
            SpawnTollGate(new Vector3(centerX + hw + 0.18f, 0f, centerZ - hh + 0.25f), 180f, bodyMat, hazardMat, whiteRedGate, mpb);

            // Corner red highway plastic guard barriers cleanly hugging outer corners
            CreateBoardBlock("GuardBarrier1", PrimitiveType.Cube, new Vector3(centerX - hw + 1.0f, 0.18f, centerZ + hh + 0.10f), new Vector3(0.90f, 0.36f, 0.16f), bodyMat, accentColor, mpb);
            CreateBoardBlock("GuardBarrier2", PrimitiveType.Cube, new Vector3(centerX + hw - 1.0f, 0.18f, centerZ - hh - 0.10f), new Vector3(0.90f, 0.36f, 0.16f), bodyMat, accentColor, mpb);
        }

        private void SpawnTollGate(Vector3 pos, float yaw, Material bodyMat, Material hazardMat, Color gateCol, MaterialPropertyBlock mpb)
        {
            var root = new GameObject("TollGate");
            root.transform.SetParent(_boardRoot, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _boardObjects.Add(root);

            CreateChildBlock(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(0.28f, 0.72f, 0.28f), bodyMat, Constants.SunshineYellow, mpb);
            GameObject arm = CreateChildBlock(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.96f, 0.65f), new Vector3(0.09f, 0.10f, 1.45f), hazardMat, gateCol, mpb);
            arm.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f); // Raised clear boom bar

            GameObject beacon = CreateChildBlock(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.78f, 0f), new Vector3(0.16f, 0.16f, 0.16f), bodyMat, Constants.CoralPink, mpb);
            _animatedProps.Add((beacon.transform, beacon.transform.position, yaw * 0.01f, 0));
        }

        private void BuildCitySurroundings(
            int width,
            int height,
            float centerX,
            float centerZ,
            float lotW,
            float lotH,
            float roadWidth,
            WorldTheme world,
            Material bodyMat,
            Material asphaltMat,
            Color sidewalkColor,
            Color curbAccent,
            MaterialPropertyBlock mpb)
        {
            float blockDistX = lotW * 0.5f + roadWidth + 2.35f;
            float blockDistZ = lotH * 0.5f + roadWidth + 2.35f;

            // 4 Sidewalk Corner City Blocks framed by vibrant red/colored curbs (inspired by Ref Image 2!)
            Vector3[] blockCenters =
            {
                new Vector3(centerX - blockDistX, -0.10f, centerZ + blockDistZ * 0.68f),
                new Vector3(centerX + blockDistX, -0.10f, centerZ + blockDistZ * 0.68f),
                new Vector3(centerX - blockDistX, -0.10f, centerZ - blockDistZ * 0.68f),
                new Vector3(centerX + blockDistX, -0.10f, centerZ - blockDistZ * 0.68f),
            };

            Color[] buildingColors = world == WorldTheme.TwilightCity
                ? new[] { new Color(0.54f, 0.42f, 0.92f, 1f), new Color(0.28f, 0.62f, 0.92f, 1f), new Color(0.86f, 0.42f, 0.72f, 1f), new Color(0.46f, 0.50f, 0.78f, 1f) }
                : world == WorldTheme.CandyHarbor
                ? new[] { new Color(0.98f, 0.88f, 0.72f, 1f), new Color(0.48f, 0.82f, 0.92f, 1f), new Color(0.96f, 0.56f, 0.56f, 1f), new Color(0.92f, 0.94f, 0.96f, 1f) }
                : new[] { new Color(0.94f, 0.90f, 0.82f, 1f), new Color(0.96f, 0.76f, 0.54f, 1f), new Color(0.76f, 0.88f, 0.96f, 1f), new Color(0.98f, 0.84f, 0.78f, 1f) };

            for (int i = 0; i < blockCenters.Length; i++)
            {
                Vector3 bc = blockCenters[i];
                // Sidewalk slab + red/accent curb rim
                CreateBoardBlock($"SidewalkCurb_{i}", PrimitiveType.Cube, bc + new Vector3(0f, -0.02f, 0f), new Vector3(4.1f, 0.16f, 4.3f), bodyMat, curbAccent, mpb);
                CreateBoardBlock($"SidewalkTop_{i}", PrimitiveType.Cube, bc + new Vector3(0f, 0.02f, 0f), new Vector3(3.8f, 0.14f, 4.0f), bodyMat, sidewalkColor, mpb);

                if (world == WorldTheme.CandyHarbor && i % 2 == 0)
                {
                    SpawnHarborContainers(bc + new Vector3(0f, 0.12f, 0f), bodyMat, mpb);
                    SpawnMiniBoat(bc + new Vector3(i == 0 ? -3.0f : 3.0f, -0.06f, 0f), i * 1.3f, bodyMat, mpb);
                }
                else
                {
                    float bHeight = (i == 0 || i == 3) ? 2.6f : 1.75f;
                    SpawnCityBuilding(bc + new Vector3(i % 2 == 0 ? -0.45f : 0.45f, 0.09f, 0.35f), buildingColors[i], bHeight, bodyMat, mpb);
                }

                // Lush miniature trees & lamp post on sidewalk corners
                SpawnLushTree(bc + new Vector3(i % 2 == 0 ? 1.15f : -1.15f, 0.10f, -1.15f), world == WorldTheme.TwilightCity ? Constants.CoralPink : new Color(0.20f, 0.76f, 0.34f, 1f), bodyMat, mpb);
                SpawnLushTree(bc + new Vector3(i % 2 == 0 ? -1.25f : 1.25f, 0.10f, -1.35f), new Color(0.32f, 0.84f, 0.42f, 1f), bodyMat, mpb);
                SpawnStreetLamp(bc + new Vector3(i % 2 == 0 ? 1.55f : -1.55f, 0.10f, 1.30f), bodyMat, mpb);
            }
        }

        private void SpawnCityBuilding(Vector3 pos, Color facadeCol, float height, Material mat, MaterialPropertyBlock mpb)
        {
            var bRoot = new GameObject("CityBuilding");
            bRoot.transform.SetParent(_boardRoot, false);
            bRoot.transform.position = pos;
            _boardObjects.Add(bRoot);

            float bw = 1.95f;
            float bd = 1.75f;
            CreateChildBlock(bRoot.transform, PrimitiveType.Cube, new Vector3(0f, height * 0.5f, 0f), new Vector3(bw, height, bd), mat, facadeCol, mpb);
            // Roof parapet rim & AC unit
            CreateChildBlock(bRoot.transform, PrimitiveType.Cube, new Vector3(0f, height + 0.08f, 0f), new Vector3(bw + 0.14f, 0.16f, bd + 0.14f), mat, Color.Lerp(facadeCol, new Color(0.35f, 0.36f, 0.42f, 1f), 0.35f), mpb);
            CreateChildBlock(bRoot.transform, PrimitiveType.Cube, new Vector3(0.35f, height + 0.28f, 0.25f), new Vector3(0.45f, 0.24f, 0.38f), mat, new Color(0.84f, 0.86f, 0.90f, 1f), mpb);

            // Stylized colorful shop awning at ground floor
            CreateChildBlock(bRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.55f, -bd * 0.54f), new Vector3(bw * 0.85f, 0.14f, 0.28f), mat, Constants.CoralPink, mpb);

            // Crisp glowing window grid on front & sides
            Color winCol = new Color(0.28f, 0.72f, 0.96f, 1f);
            int floors = height > 2.2f ? 3 : 2;
            for (int f = 0; f < floors; f++)
            {
                float wy = 0.85f + f * 0.68f;
                if (wy > height - 0.28f) continue;
                for (int wx = -1; wx <= 1; wx++)
                {
                    CreateChildBlock(bRoot.transform, PrimitiveType.Cube, new Vector3(wx * 0.52f, wy, -bd * 0.51f), new Vector3(0.30f, 0.34f, 0.06f), mat, winCol, mpb);
                    CreateChildBlock(bRoot.transform, PrimitiveType.Cube, new Vector3(bw * 0.51f, wy, wx * 0.48f), new Vector3(0.06f, 0.34f, 0.30f), mat, winCol, mpb);
                    CreateChildBlock(bRoot.transform, PrimitiveType.Cube, new Vector3(-bw * 0.51f, wy, wx * 0.48f), new Vector3(0.06f, 0.34f, 0.30f), mat, winCol, mpb);
                }
            }
        }

        private void SpawnHarborContainers(Vector3 pos, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock("ContainerA", PrimitiveType.Cube, pos + new Vector3(-0.35f, 0.42f, 0.3f), new Vector3(1.1f, 0.82f, 2.0f), mat, new Color(0.16f, 0.78f, 0.66f, 1f), mpb);
            CreateBoardBlock("ContainerB", PrimitiveType.Cube, pos + new Vector3(0.55f, 0.42f, -0.2f), new Vector3(0.95f, 0.82f, 1.8f), mat, Constants.VibrantOrange, mpb);
            CreateBoardBlock("ContainerC", PrimitiveType.Cube, pos + new Vector3(-0.35f, 1.24f, 0.3f), new Vector3(1.1f, 0.82f, 2.0f), mat, Constants.ElectricBlue, mpb);
        }

        private void SpawnMiniBoat(Vector3 pos, float phase, Material mat, MaterialPropertyBlock mpb)
        {
            var boat = new GameObject("HarborBoat");
            boat.transform.SetParent(_boardRoot, false);
            boat.transform.position = pos;
            _boardObjects.Add(boat);
            CreateChildBlock(boat.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.2f, 0.30f, 0.65f), mat, Constants.CoralPink, mpb);
            CreateChildBlock(boat.transform, PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(0.6f, 0.36f, 0.42f), mat, Color.white, mpb);
            _animatedProps.Add((boat.transform, pos, phase, 2));
        }

        private void SpawnLushTree(Vector3 pos, Color leafColor, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock("TreeTrunk", PrimitiveType.Cylinder, pos + new Vector3(0f, 0.24f, 0f), new Vector3(0.18f, 0.28f, 0.18f), mat, new Color(0.52f, 0.32f, 0.18f, 1f), mpb);
            CreateBoardBlock("TreeLeafA", PrimitiveType.Sphere, pos + new Vector3(0f, 0.62f, 0f), new Vector3(0.76f, 0.58f, 0.76f), mat, leafColor, mpb);
            CreateBoardBlock("TreeLeafB", PrimitiveType.Sphere, pos + new Vector3(0.16f, 0.80f, 0.12f), new Vector3(0.50f, 0.44f, 0.50f), mat, Color.Lerp(leafColor, Color.white, 0.20f), mpb);
        }

        private void SpawnStreetLamp(Vector3 pos, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock("LampPole", PrimitiveType.Cylinder, pos + new Vector3(0f, 0.68f, 0f), new Vector3(0.08f, 0.70f, 0.08f), mat, new Color(0.32f, 0.36f, 0.42f, 1f), mpb);
            CreateBoardBlock("LampBulb", PrimitiveType.Sphere, pos + new Vector3(0f, 1.38f, 0f), new Vector3(0.24f, 0.24f, 0.24f), mat, new Color(1.00f, 0.94f, 0.58f, 1f), mpb);
        }

        private static GameObject CreateChildBlock(
            Transform parent,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 scale,
            Material mat,
            Color color,
            MaterialPropertyBlock mpb,
            Quaternion? localRot = null)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                VehicleSkin.ApplyColor(r, color, mpb);
            }
            return go;
        }

        private GameObject CreateBoardBlock(
            string blockName,
            PrimitiveType primitive,
            Vector3 pos,
            Vector3 scale,
            Material mat,
            Color color,
            MaterialPropertyBlock mpb)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = blockName;
            go.transform.SetParent(_boardRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                VehicleSkin.ApplyColor(r, color, mpb);
            }
            _boardObjects.Add(go);
            return go;
        }

        private ParticleSystem CreateDustParticleSystem()
        {
            var go = new GameObject("ExitDustVFX");
            go.transform.SetParent(_poolRoot, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.50f;
            main.loop = false;
            main.startLifetime = 0.48f;
            main.startSpeed = 2.8f;
            main.startSize = 0.42f;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.92f, 0.94f, 0.98f, 0.85f));
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = VehicleSkin.GetSharedParticleMaterial();
            return ps;
        }

        private ParticleSystem CreateConfettiSystem()
        {
            var go = new GameObject("WinConfettiVFX");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1.6f;
            main.loop = false;
            main.startLifetime = 1.9f;
            main.startSpeed = 8.0f;
            main.startSize = 0.32f;
            main.gravityModifier = 1.2f;
            main.playOnAwake = false;

            var rainbow = new Gradient();
            rainbow.SetKeys(
                new[]
                {
                    new GradientColorKey(Constants.CoralPink, 0.0f),
                    new GradientColorKey(Constants.SunshineYellow, 0.28f),
                    new GradientColorKey(Constants.MintGreen, 0.56f),
                    new GradientColorKey(Constants.ElectricBlue, 0.80f),
                    new GradientColorKey(Constants.BrightPurple, 1.0f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(rainbow);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 85) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.72f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = VehicleSkin.GetSharedParticleMaterial();
            return ps;
        }
    }
}
