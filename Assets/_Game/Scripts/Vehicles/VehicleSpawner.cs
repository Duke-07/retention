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
        [SerializeField] private float cellSize = 1.18f;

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
                if (item.mode == 1) // Gentle drifting cloud
                {
                    float swayX = Mathf.Sin(t * 0.42f + item.phase) * 0.28f;
                    item.tr.position = item.basePos + new Vector3(swayX, Mathf.Sin(t * 0.75f + item.phase) * 0.08f, 0f);
                }
                else if (item.mode == 2) // Toy boat / flag gently rocking
                {
                    item.tr.position = item.basePos + new Vector3(0f, Mathf.Sin(t * 1.5f + item.phase) * 0.08f, 0f);
                    item.tr.rotation = Quaternion.Euler(Mathf.Sin(t * 1.4f + item.phase) * 3f, item.phase * 15f, 0f);
                }
                else // Bobbing balloon
                {
                    item.tr.position = item.basePos + new Vector3(0f, Mathf.Sin(t * 2.1f + item.phase) * 0.14f, 0f);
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
                if (_boardObjects[i] != null)
                {
                    Destroy(_boardObjects[i]);
                }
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
            BuildThemedDioramaBoard(level.width, level.height, world);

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

        public void FitCameraToGrid(Camera cam, int width, int height)
        {
            if (cam == null) return;

            cam.orthographic = true;
            // Rich Clash-inspired 3D isometric tilt angle
            cam.transform.rotation = Quaternion.Euler(52f, 0f, 0f);

            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;
            Vector3 target = new Vector3(centerX, 0f, centerZ - cellSize * 0.25f);
            cam.transform.position = target - cam.transform.forward * 24f;

            float worldW = (width + 2.2f) * cellSize;
            float worldH = (height + 3.0f) * cellSize;
            float aspect = Mathf.Max(0.45f, cam.aspect);

            float orthoForWidth = (worldW * 0.5f) / aspect;
            float orthoForHeight = (worldH * 0.5f) * Mathf.Sin(52f * Mathf.Deg2Rad);
            cam.orthographicSize = Mathf.Max(orthoForWidth, orthoForHeight, 4.6f);
        }

        public void SpawnExitDust(Vector3 worldPos, Color? tintColor = null)
        {
            if (_reducedEffects) return;
            EnsureRoots();
            ParticleSystem ps = _dustPool.Count > 0 ? _dustPool.Dequeue() : CreateDustParticleSystem();
            ps.transform.position = worldPos + Vector3.up * 0.25f;

            var main = ps.main;
            Color primary = tintColor ?? new Color(1.00f, 0.88f, 0.22f, 1f);
            main.startColor = new ParticleSystem.MinMaxGradient(primary, Color.white);

            ps.gameObject.SetActive(true);
            ps.Play();
            StartCoroutine(RecycleDustLater(ps, 0.8f));
        }

        public void PlayWinConfetti(int width, int height)
        {
            EnsureRoots();
            if (_confettiPs == null)
            {
                _confettiPs = CreateConfettiSystem();
            }
            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;
            _confettiPs.transform.position = new Vector3(centerX, 2.6f, centerZ);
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
            if (_vehiclePool.Count > 0)
            {
                return _vehiclePool.Dequeue();
            }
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
                    sky = new Color(0.18f, 0.80f, 0.96f, 1f);
                    ambient = new Color(0.72f, 0.82f, 0.90f, 1f);
                    break;
                case WorldTheme.TwilightCity:
                    sky = new Color(0.24f, 0.19f, 0.56f, 1f);
                    ambient = new Color(0.66f, 0.64f, 0.88f, 1f);
                    break;
                case WorldTheme.RoyalGrandPrix:
                    sky = new Color(0.98f, 0.52f, 0.28f, 1f);
                    ambient = new Color(0.84f, 0.72f, 0.68f, 1f);
                    break;
                default: // Sunny Suburbs
                    sky = Constants.SkyBackdropColor;
                    ambient = new Color(0.72f, 0.78f, 0.86f, 1f);
                    break;
            }

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = sky;
            }
            RenderSettings.ambientLight = ambient;
        }

        private void BuildThemedDioramaBoard(int width, int height, WorldTheme world)
        {
            Material bodyMat = VehicleSkin.GetSharedBodyMaterial();
            Material tileMat = VehicleSkin.GetSharedTileMaterial();
            var mpb = new MaterialPropertyBlock();

            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;

            ResolveWorldPalette(
                world,
                out Color outerFloor,
                out Color islandCliff,
                out Color curbColor,
                out Color roadBed,
                out Color tileA,
                out Color tileB);

            // Outer horizon floor
            CreateBoardBlock(
                "OuterMeadowFloor", PrimitiveType.Cube,
                new Vector3(centerX, -0.78f, centerZ),
                new Vector3((width + 24f) * cellSize, 0.20f, (height + 24f) * cellSize),
                bodyMat, outerFloor, mpb);

            // Raised Clash-style diorama island base underneath puzzle arena
            float islandW = (width + 2.2f) * cellSize;
            float islandH = (height + 2.2f) * cellSize;
            CreateBoardBlock(
                "DioramaIslandCliff", PrimitiveType.Cube,
                new Vector3(centerX, -0.52f, centerZ),
                new Vector3(islandW, 0.36f, islandH),
                bodyMat, islandCliff, mpb);

            CreateBoardBlock(
                "DioramaCurbPlatform", PrimitiveType.Cube,
                new Vector3(centerX, -0.28f, centerZ),
                new Vector3((width + 1.45f) * cellSize, 0.16f, (height + 1.45f) * cellSize),
                tileMat, curbColor, mpb);

            // Dark recessed asphalt puzzle bed
            CreateBoardBlock(
                "RoadGroutBed", PrimitiveType.Cube,
                new Vector3(centerX, -0.14f, centerZ),
                new Vector3((width + 0.36f) * cellSize, 0.14f, (height + 0.36f) * cellSize),
                bodyMat, roadBed, mpb);

            // 3D bevelled paver tiles sitting proudly above the road bed
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Color col = (x + y) % 2 == 0 ? tileA : tileB;
                    CreateBoardBlock(
                        $"Tile_{x}_{y}", PrimitiveType.Cube,
                        new Vector3(x * cellSize, -0.04f, y * cellSize),
                        new Vector3(cellSize * 0.90f, 0.11f, cellSize * 0.90f),
                        tileMat, col, mpb);
                }
            }

            // Colorful trim curb markers & exit arrows along perimeter
            float outerTrimX = (width + 0.62f) * 0.5f * cellSize;
            float outerTrimZ = (height + 0.62f) * 0.5f * cellSize;
            for (int x = 0; x < width; x++)
            {
                Color accent = Constants.RainbowAccentColors[x % Constants.RainbowAccentColors.Length];
                float wx = x * cellSize;
                CreateBoardBlock($"ExitStripN_{x}", PrimitiveType.Cube, new Vector3(wx, -0.14f, centerZ + outerTrimZ), new Vector3(cellSize * 0.55f, 0.05f, 0.14f), bodyMat, accent, mpb);
                CreateBoardBlock($"ExitStripS_{x}", PrimitiveType.Cube, new Vector3(wx, -0.14f, centerZ - outerTrimZ), new Vector3(cellSize * 0.55f, 0.05f, 0.14f), bodyMat, accent, mpb);
            }
            for (int y = 0; y < height; y++)
            {
                Color accent = Constants.RainbowAccentColors[(y + 3) % Constants.RainbowAccentColors.Length];
                float wz = y * cellSize;
                CreateBoardBlock($"ExitStripW_{y}", PrimitiveType.Cube, new Vector3(centerX - outerTrimX, -0.14f, wz), new Vector3(0.14f, 0.05f, cellSize * 0.55f), bodyMat, accent, mpb);
                CreateBoardBlock($"ExitStripE_{y}", PrimitiveType.Cube, new Vector3(centerX + outerTrimX, -0.14f, wz), new Vector3(0.14f, 0.05f, cellSize * 0.55f), bodyMat, accent, mpb);
            }

            // Corner pillars + themed environment props around island
            BuildCornerDecorations(width, height, centerX, centerZ, world, bodyMat, mpb);
        }

        private static void ResolveWorldPalette(
            WorldTheme world,
            out Color outerFloor,
            out Color islandCliff,
            out Color curbColor,
            out Color roadBed,
            out Color tileA,
            out Color tileB)
        {
            switch (world)
            {
                case WorldTheme.CandyHarbor:
                    outerFloor = new Color(0.14f, 0.76f, 0.96f, 1f); // Lagoon ocean
                    islandCliff = new Color(0.96f, 0.80f, 0.54f, 1f); // Sandy beach
                    curbColor = new Color(1.00f, 0.56f, 0.64f, 1f); // Coral boardwalk
                    roadBed = new Color(0.16f, 0.24f, 0.44f, 1f);
                    tileA = new Color(0.96f, 0.98f, 1.00f, 1f);
                    tileB = new Color(0.76f, 0.94f, 1.00f, 1f);
                    break;
                case WorldTheme.TwilightCity:
                    outerFloor = new Color(0.22f, 0.16f, 0.48f, 1f); // Evening city bay
                    islandCliff = new Color(0.32f, 0.22f, 0.62f, 1f); // Purple plaza stone
                    curbColor = new Color(0.24f, 0.78f, 0.98f, 1f); // Electric cyan trim
                    roadBed = new Color(0.12f, 0.14f, 0.30f, 1f);
                    tileA = new Color(0.90f, 0.88f, 1.00f, 1f);
                    tileB = new Color(0.76f, 0.74f, 0.98f, 1f);
                    break;
                case WorldTheme.RoyalGrandPrix:
                    outerFloor = new Color(0.28f, 0.64f, 0.34f, 1f); // Stadium turf
                    islandCliff = new Color(0.86f, 0.30f, 0.36f, 1f); // Red circuit base
                    curbColor = new Color(1.00f, 0.82f, 0.16f, 1f); // Golden racing rim
                    roadBed = new Color(0.14f, 0.16f, 0.24f, 1f);
                    tileA = new Color(0.98f, 0.95f, 0.86f, 1f);
                    tileB = new Color(0.92f, 0.86f, 0.74f, 1f);
                    break;
                default: // Sunny Suburbs
                    outerFloor = Constants.GrassMeadowColor;
                    islandCliff = new Color(0.48f, 0.86f, 0.50f, 1f);
                    curbColor = new Color(0.98f, 0.84f, 0.38f, 1f);
                    roadBed = Constants.RoadFrameColor;
                    tileA = Constants.GroundTileColorA;
                    tileB = Constants.GroundTileColorB;
                    break;
            }
        }

        private void BuildCornerDecorations(
            int width,
            int height,
            float centerX,
            float centerZ,
            WorldTheme world,
            Material mat,
            MaterialPropertyBlock mpb)
        {
            float halfW = (width * 0.5f + 0.92f) * cellSize;
            float halfH = (height * 0.5f + 0.92f) * cellSize;
            Vector3[] corners =
            {
                new Vector3(centerX - halfW, 0.0f, centerZ - halfH),
                new Vector3(centerX + halfW, 0.0f, centerZ - halfH),
                new Vector3(centerX - halfW, 0.0f, centerZ + halfH),
                new Vector3(centerX + halfW, 0.0f, centerZ + halfH)
            };

            Color[] foliageColors = world == WorldTheme.TwilightCity
                ? new[] { new Color(1.00f, 0.50f, 0.78f, 1f), new Color(0.68f, 0.44f, 1.00f, 1f), new Color(0.32f, 0.86f, 1.00f, 1f), new Color(1.00f, 0.72f, 0.24f, 1f) }
                : world == WorldTheme.CandyHarbor
                ? new[] { new Color(0.22f, 0.86f, 0.46f, 1f), new Color(1.00f, 0.44f, 0.58f, 1f), new Color(1.00f, 0.82f, 0.16f, 1f), new Color(0.20f, 0.82f, 0.96f, 1f) }
                : new[] { new Color(0.22f, 0.86f, 0.42f, 1f), new Color(0.34f, 0.90f, 0.48f, 1f), new Color(1.00f, 0.78f, 0.18f, 1f), new Color(0.22f, 0.76f, 1.00f, 1f) };

            for (int i = 0; i < corners.Length; i++)
            {
                SpawnToyTree(corners[i], foliageColors[i], mat, mpb);
                if (i % 2 == 0)
                {
                    SpawnBalloon(corners[i] + new Vector3(i == 0 ? -0.65f : 0.65f, 1.15f, 0f), Constants.RainbowAccentColors[i * 2], i * 1.1f, mat, mpb);
                }
            }

            // World-specific signature miniature landmarks flanking left/right sides safely outside exit lanes
            float sideOffset = halfW + 1.45f;
            if (world == WorldTheme.SunnySuburbs)
            {
                SpawnMiniCottage(new Vector3(centerX - sideOffset, -0.58f, centerZ + 1.6f), new Color(1.00f, 0.42f, 0.48f, 1f), mat, mpb);
                SpawnMiniCottage(new Vector3(centerX + sideOffset, -0.58f, centerZ - 1.6f), new Color(0.24f, 0.74f, 1.00f, 1f), mat, mpb);
            }
            else if (world == WorldTheme.CandyHarbor)
            {
                SpawnMiniBoat(new Vector3(centerX - sideOffset - 0.5f, -0.55f, centerZ + 1.2f), 0.3f, mat, mpb);
                SpawnMiniBoat(new Vector3(centerX + sideOffset + 0.5f, -0.55f, centerZ - 1.2f), 2.1f, mat, mpb);
            }
            else if (world == WorldTheme.TwilightCity)
            {
                SpawnCityTower(new Vector3(centerX - sideOffset, -0.58f, centerZ + 1.5f), new Color(0.45f, 0.34f, 0.96f, 1f), mat, mpb);
                SpawnCityTower(new Vector3(centerX + sideOffset, -0.58f, centerZ - 1.5f), new Color(0.22f, 0.72f, 0.98f, 1f), mat, mpb);
            }
            else
            {
                SpawnGrandPrixStand(new Vector3(centerX - sideOffset, -0.58f, centerZ), mat, mpb);
                SpawnGrandPrixStand(new Vector3(centerX + sideOffset, -0.58f, centerZ), mat, mpb);
            }

            // Fluffy sky clouds floating serenely outside left/right frame
            SpawnFluffyCloud(new Vector3(centerX - halfW - 2.1f, 2.0f, centerZ + 0.4f), 0.4f, mat, mpb);
            SpawnFluffyCloud(new Vector3(centerX + halfW + 2.1f, 2.1f, centerZ - 0.5f), 2.2f, mat, mpb);
        }

        private void SpawnToyTree(Vector3 pos, Color crownTint, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock("TreeTrunk", PrimitiveType.Cylinder, pos + new Vector3(0f, 0.14f, 0f), new Vector3(0.22f, 0.30f, 0.22f), mat, new Color(0.58f, 0.34f, 0.18f, 1f), mpb);
            CreateBoardBlock("TreeCrownLow", PrimitiveType.Sphere, pos + new Vector3(0f, 0.52f, 0f), new Vector3(0.84f, 0.66f, 0.84f), mat, crownTint, mpb);
            CreateBoardBlock("TreeCrownTop", PrimitiveType.Sphere, pos + new Vector3(0f, 0.78f, 0f), new Vector3(0.58f, 0.52f, 0.58f), mat, Color.Lerp(crownTint, Color.white, 0.22f), mpb);
        }

        private void SpawnBalloon(Vector3 pos, Color balloonCol, float phase, Material mat, MaterialPropertyBlock mpb)
        {
            GameObject balloon = CreateBoardBlock("ToyBalloon", PrimitiveType.Sphere, pos, new Vector3(0.46f, 0.54f, 0.46f), mat, balloonCol, mpb);
            _animatedProps.Add((balloon.transform, pos, phase, 0));
        }

        private void SpawnMiniCottage(Vector3 pos, Color roofColor, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock("HouseWall", PrimitiveType.Cube, pos + new Vector3(0f, 0.36f, 0f), new Vector3(0.95f, 0.72f, 0.85f), mat, new Color(1.00f, 0.96f, 0.86f, 1f), mpb);
            CreateBoardBlock("HouseRoof", PrimitiveType.Cube, pos + new Vector3(0f, 0.82f, 0f), new Vector3(1.12f, 0.28f, 1.00f), mat, roofColor, mpb);
            CreateBoardBlock("HouseDoor", PrimitiveType.Cube, pos + new Vector3(0f, 0.22f, -0.44f), new Vector3(0.28f, 0.40f, 0.06f), mat, new Color(0.54f, 0.30f, 0.16f, 1f), mpb);
        }

        private void SpawnMiniBoat(Vector3 pos, float phase, Material mat, MaterialPropertyBlock mpb)
        {
            var boatRoot = new GameObject("Sailboat");
            boatRoot.transform.SetParent(_boardRoot, false);
            boatRoot.transform.position = pos;
            _boardObjects.Add(boatRoot);

            CreateChildBlock(boatRoot.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.0f, 0.25f, 0.52f), mat, new Color(1.00f, 0.46f, 0.24f, 1f), mpb);
            CreateChildBlock(boatRoot.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.06f, 0.42f, 0.06f), mat, new Color(0.56f, 0.34f, 0.18f, 1f), mpb);
            CreateChildBlock(boatRoot.transform, PrimitiveType.Cube, new Vector3(0.18f, 0.52f, 0f), new Vector3(0.45f, 0.46f, 0.05f), mat, Color.white, mpb);
            _animatedProps.Add((boatRoot.transform, pos, phase, 2));
        }

        private void SpawnCityTower(Vector3 pos, Color towerColor, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock("CityTower", PrimitiveType.Cube, pos + new Vector3(0f, 0.65f, 0f), new Vector3(0.85f, 1.30f, 0.85f), mat, towerColor, mpb);
            CreateBoardBlock("TowerGlowBand", PrimitiveType.Cube, pos + new Vector3(0f, 1.15f, 0f), new Vector3(0.90f, 0.12f, 0.90f), mat, Constants.SoftCyan, mpb);
        }

        private void SpawnGrandPrixStand(Vector3 pos, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock("StandBase", PrimitiveType.Cube, pos + new Vector3(0f, 0.30f, 0f), new Vector3(0.75f, 0.60f, 2.2f), mat, Color.white, mpb);
            CreateBoardBlock("StandBanner", PrimitiveType.Cube, pos + new Vector3(0f, 0.66f, 0f), new Vector3(0.80f, 0.16f, 2.25f), mat, Constants.SunshineYellow, mpb);
        }

        private void SpawnFluffyCloud(Vector3 pos, float phase, Material mat, MaterialPropertyBlock mpb)
        {
            var cloudRoot = new GameObject("FluffyCloud");
            cloudRoot.transform.SetParent(_boardRoot, false);
            cloudRoot.transform.position = pos;
            _boardObjects.Add(cloudRoot);

            Color cloudCol = new Color(0.98f, 0.99f, 1.00f, 1f);
            CreateChildBlock(cloudRoot.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(1.1f, 0.72f, 0.85f), mat, cloudCol, mpb);
            CreateChildBlock(cloudRoot.transform, PrimitiveType.Sphere, new Vector3(-0.55f, -0.1f, 0f), new Vector3(0.75f, 0.52f, 0.65f), mat, cloudCol, mpb);
            CreateChildBlock(cloudRoot.transform, PrimitiveType.Sphere, new Vector3(0.55f, -0.1f, 0f), new Vector3(0.75f, 0.52f, 0.65f), mat, cloudCol, mpb);

            _animatedProps.Add((cloudRoot.transform, pos, phase, 1));
        }

        private static void CreateChildBlock(
            Transform parent,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 scale,
            Material mat,
            Color color,
            MaterialPropertyBlock mpb)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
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
            if (col != null)
            {
                Destroy(col);
            }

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
            main.duration = 0.48f;
            main.loop = false;
            main.startLifetime = 0.42f;
            main.startSpeed = 3.0f;
            main.startSize = 0.38f;
            main.startColor = new ParticleSystem.MinMaxGradient(Constants.SunshineYellow, Color.white);
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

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
            main.startLifetime = 1.8f;
            main.startSpeed = 7.6f;
            main.startSize = 0.30f;
            main.gravityModifier = 1.25f;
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
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 80) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 55f;
            shape.radius = 0.70f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = VehicleSkin.GetSharedParticleMaterial();
            return ps;
        }
    }
}
