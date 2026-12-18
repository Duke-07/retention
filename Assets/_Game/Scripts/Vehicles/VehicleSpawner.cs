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
        [SerializeField] private float cellSize = 1.15f;

        private readonly Queue<Vehicle> _vehiclePool = new Queue<Vehicle>();
        private readonly Dictionary<int, Vehicle> _activeVehicles = new Dictionary<int, Vehicle>();
        private readonly List<GameObject> _boardObjects = new List<GameObject>();
        private readonly List<(Transform tr, Vector3 basePos, float phase, bool isCloud)> _animatedProps =
            new List<(Transform tr, Vector3 basePos, float phase, bool isCloud)>();
        private readonly Queue<ParticleSystem> _dustPool = new Queue<ParticleSystem>();

        private Transform _boardRoot;
        private Transform _vehiclesRoot;
        private Transform _poolRoot;
        private ParticleSystem _confettiPs;

        public float CellSize => cellSize;
        public IReadOnlyDictionary<int, Vehicle> ActiveVehicles => _activeVehicles;

        private void Update()
        {
            if (_animatedProps.Count == 0) return;
            float t = Time.time;
            for (int i = 0; i < _animatedProps.Count; i++)
            {
                var item = _animatedProps[i];
                if (item.tr == null) continue;
                if (item.isCloud)
                {
                    float swayX = Mathf.Sin(t * 0.45f + item.phase) * 0.25f;
                    item.tr.position = item.basePos + new Vector3(swayX, Mathf.Sin(t * 0.8f + item.phase) * 0.08f, 0f);
                }
                else
                {
                    float bobY = Mathf.Sin(t * 2.2f + item.phase) * 0.12f;
                    item.tr.position = item.basePos + new Vector3(0f, bobY, 0f);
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

        public void SpawnLevel(LevelData level, GridModel grid, SkinManager skinManager)
        {
            EnsureRoots();
            ClearBoard();

            BuildGridBoard(level.width, level.height);

            SkinSetDefinition activeSkin = skinManager != null ? skinManager.GetActiveSkin() : null;
            bool useIndian = skinManager != null && skinManager.UseIndianTrafficTheme;

            foreach (GridVehicleState gv in grid.Vehicles.Values)
            {
                Vehicle v = RentVehicle();
                v.transform.SetParent(_vehiclesRoot, false);
                v.Configure(gv, cellSize, activeSkin, useIndian);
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
            cam.transform.rotation = Quaternion.Euler(55f, 0f, 0f);

            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;
            Vector3 target = new Vector3(centerX, 0f, centerZ - cellSize * 0.25f);
            cam.transform.position = target - cam.transform.forward * 22f;

            float worldW = (width + 2.0f) * cellSize;
            float worldH = (height + 2.6f) * cellSize;
            float aspect = Mathf.Max(0.45f, cam.aspect);

            float orthoForWidth = (worldW * 0.5f) / aspect;
            float orthoForHeight = (worldH * 0.5f) * Mathf.Sin(55f * Mathf.Deg2Rad);
            cam.orthographicSize = Mathf.Max(orthoForWidth, orthoForHeight, 4.4f);
        }

        public void SpawnExitDust(Vector3 worldPos, Color? tintColor = null)
        {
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
            _confettiPs.transform.position = new Vector3(centerX, 2.5f, centerZ);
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

        private void BuildGridBoard(int width, int height)
        {
            Material mat = VehicleSkin.GetSharedBodyMaterial();
            var mpb = new MaterialPropertyBlock();

            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;

            // Sunny emerald toy lawn beneath the intersection
            CreateBoardBlock(
                "SunnyLawn", PrimitiveType.Cube,
                new Vector3(centerX, -0.34f, centerZ),
                new Vector3((width + 18f) * cellSize, 0.16f, (height + 18f) * cellSize),
                mat, Constants.GrassMeadowColor, mpb);

            // Vibrant cobalt-indigo road surround frame
            CreateBoardBlock(
                "BoardSurround", PrimitiveType.Cube,
                new Vector3(centerX, -0.16f, centerZ),
                new Vector3((width + 0.72f) * cellSize, 0.18f, (height + 0.72f) * cellSize),
                mat, Constants.RoadFrameColor, mpb);

            // Colorful rainbow outer border trim segments around road surround
            float outerHalfW = (width + 0.80f) * 0.5f * cellSize;
            float outerHalfH = (height + 0.80f) * 0.5f * cellSize;
            for (int x = 0; x < width; x++)
            {
                Color stripeCol = Constants.RainbowAccentColors[x % Constants.RainbowAccentColors.Length];
                float wx = x * cellSize;
                CreateBoardBlock(
                    $"TrimTop_{x}", PrimitiveType.Cube,
                    new Vector3(wx, -0.05f, centerZ + outerHalfH),
                    new Vector3(cellSize * 0.72f, 0.08f, 0.12f),
                    mat, stripeCol, mpb);
                CreateBoardBlock(
                    $"TrimBot_{x}", PrimitiveType.Cube,
                    new Vector3(wx, -0.05f, centerZ - outerHalfH),
                    new Vector3(cellSize * 0.72f, 0.08f, 0.12f),
                    mat, stripeCol, mpb);
            }
            for (int y = 0; y < height; y++)
            {
                Color stripeCol = Constants.RainbowAccentColors[(y + 2) % Constants.RainbowAccentColors.Length];
                float wz = y * cellSize;
                CreateBoardBlock(
                    $"TrimLeft_{y}", PrimitiveType.Cube,
                    new Vector3(centerX - outerHalfW, -0.05f, wz),
                    new Vector3(0.12f, 0.08f, cellSize * 0.72f),
                    mat, stripeCol, mpb);
                CreateBoardBlock(
                    $"TrimRight_{y}", PrimitiveType.Cube,
                    new Vector3(centerX + outerHalfW, -0.05f, wz),
                    new Vector3(0.12f, 0.08f, cellSize * 0.72f),
                    mat, stripeCol, mpb);
            }

            // Playful candy-striped corner trees & bobbing balloons around the board
            Color[] cornerColors =
            {
                new Color(1.00f, 0.82f, 0.12f, 1f), // Sunny Gold
                new Color(1.00f, 0.34f, 0.56f, 1f), // Bubblegum Pink
                new Color(0.18f, 0.88f, 0.54f, 1f), // Mint Green
                new Color(0.24f, 0.72f, 1.00f, 1f)  // Sky Blue
            };
            float halfW = (width * 0.5f + 0.62f) * cellSize;
            float halfH = (height * 0.5f + 0.62f) * cellSize;
            Vector3[] corners =
            {
                new Vector3(centerX - halfW, 0.05f, centerZ - halfH),
                new Vector3(centerX + halfW, 0.05f, centerZ - halfH),
                new Vector3(centerX - halfW, 0.05f, centerZ + halfH),
                new Vector3(centerX + halfW, 0.05f, centerZ + halfH)
            };
            for (int c = 0; c < corners.Length; c++)
            {
                SpawnToyTree(corners[c], cornerColors[c], mat, mpb);
                SpawnCornerBalloon(corners[c] + new Vector3(c % 2 == 0 ? -0.45f : 0.45f, 0.95f, 0f), cornerColors[(c + 1) % cornerColors.Length], c * 1.4f, mat, mpb);
            }

            // Fluffy pastel sky clouds floating outside left/right meadow borders
            SpawnFluffyCloud(new Vector3(centerX - halfW - 1.9f, 1.6f, centerZ + 0.6f), 0.2f, mat, mpb);
            SpawnFluffyCloud(new Vector3(centerX + halfW + 1.9f, 1.7f, centerZ - 0.5f), 2.1f, mat, mpb);

            // Crisp bright checkerboard tiles
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Color col = (x + y) % 2 == 0 ? Constants.GroundTileColorA : Constants.GroundTileColorB;
                    CreateBoardBlock(
                        $"Tile_{x}_{y}", PrimitiveType.Cube,
                        new Vector3(x * cellSize, -0.04f, y * cellSize),
                        new Vector3(cellSize * 0.94f, 0.08f, cellSize * 0.94f),
                        mat, col, mpb);
                }
            }
        }

        private void SpawnToyTree(Vector3 pos, Color crownTint, Material mat, MaterialPropertyBlock mpb)
        {
            CreateBoardBlock(
                "TreeTrunk", PrimitiveType.Cylinder,
                pos + new Vector3(0f, 0.08f, 0f),
                new Vector3(0.24f, 0.24f, 0.24f),
                mat, new Color(0.62f, 0.36f, 0.18f, 1f), mpb);

            CreateBoardBlock(
                "TreeCrown", PrimitiveType.Sphere,
                pos + new Vector3(0f, 0.46f, 0f),
                new Vector3(0.76f, 0.76f, 0.76f),
                mat, Color.Lerp(new Color(0.22f, 0.88f, 0.42f, 1f), crownTint, 0.48f), mpb);
        }

        private void SpawnCornerBalloon(Vector3 pos, Color balloonCol, float phase, Material mat, MaterialPropertyBlock mpb)
        {
            GameObject balloon = CreateBoardBlock(
                "ToyBalloon", PrimitiveType.Sphere,
                pos,
                new Vector3(0.46f, 0.54f, 0.46f),
                mat, balloonCol, mpb);
            _animatedProps.Add((balloon.transform, pos, phase, false));
        }

        private void SpawnFluffyCloud(Vector3 pos, float phase, Material mat, MaterialPropertyBlock mpb)
        {
            var cloudRoot = new GameObject("FluffyCloud");
            cloudRoot.transform.SetParent(_boardRoot, false);
            cloudRoot.transform.position = pos;
            _boardObjects.Add(cloudRoot);

            Color cloudCol = new Color(0.98f, 0.99f, 1.00f, 1f);
            CreateChildBlock(cloudRoot.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 0f), new Vector3(1.1f, 0.75f, 0.85f), mat, cloudCol, mpb);
            CreateChildBlock(cloudRoot.transform, PrimitiveType.Sphere, new Vector3(-0.55f, -0.1f, 0f), new Vector3(0.75f, 0.55f, 0.65f), mat, cloudCol, mpb);
            CreateChildBlock(cloudRoot.transform, PrimitiveType.Sphere, new Vector3(0.55f, -0.1f, 0f), new Vector3(0.75f, 0.55f, 0.65f), mat, cloudCol, mpb);

            _animatedProps.Add((cloudRoot.transform, pos, phase, true));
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
            main.startSpeed = 2.9f;
            main.startSize = 0.38f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.94f, 0.55f, 0.95f),
                new Color(0.72f, 0.96f, 1.00f, 0.90f));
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
                    new GradientColorKey(new Color(1f, 0.24f, 0.38f), 0.0f),
                    new GradientColorKey(new Color(1f, 0.85f, 0.12f), 0.28f),
                    new GradientColorKey(new Color(0.18f, 0.90f, 0.48f), 0.56f),
                    new GradientColorKey(new Color(0.18f, 0.72f, 1.00f), 0.80f),
                    new GradientColorKey(new Color(0.72f, 0.34f, 1.00f), 1.0f),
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
