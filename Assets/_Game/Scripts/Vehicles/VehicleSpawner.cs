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
        private readonly Queue<ParticleSystem> _dustPool = new Queue<ParticleSystem>();

        private Transform _boardRoot;
        private Transform _vehiclesRoot;
        private Transform _poolRoot;
        private ParticleSystem _confettiPs;

        public float CellSize => cellSize;
        public IReadOnlyDictionary<int, Vehicle> ActiveVehicles => _activeVehicles;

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
            // Top-down at ~55 degrees (G9)
            cam.transform.rotation = Quaternion.Euler(55f, 0f, 0f);

            float centerX = (width - 1) * 0.5f * cellSize;
            float centerZ = (height - 1) * 0.5f * cellSize;
            // Slight downward offset so board sits nicely between top HUD and bottom action buttons
            Vector3 target = new Vector3(centerX, 0f, centerZ - cellSize * 0.25f);
            cam.transform.position = target - cam.transform.forward * 22f;

            float worldW = (width + 1.5f) * cellSize;
            float worldH = (height + 2.2f) * cellSize;
            float aspect = Mathf.Max(0.45f, cam.aspect);

            float orthoForWidth = (worldW * 0.5f) / aspect;
            // Project height across 55 deg viewing angle
            float orthoForHeight = (worldH * 0.5f) * Mathf.Sin(55f * Mathf.Deg2Rad);
            cam.orthographicSize = Mathf.Max(orthoForWidth, orthoForHeight, 4.2f);
        }

        public void SpawnExitDust(Vector3 worldPos)
        {
            EnsureRoots();
            ParticleSystem ps = _dustPool.Count > 0 ? _dustPool.Dequeue() : CreateDustParticleSystem();
            ps.transform.position = worldPos + Vector3.up * 0.2f;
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
            var mpbA = new MaterialPropertyBlock();
            mpbA.SetColor("_BaseColor", Constants.GroundTileColorA);
            mpbA.SetColor("_Color", Constants.GroundTileColorA);

            var mpbB = new MaterialPropertyBlock();
            mpbB.SetColor("_BaseColor", Constants.GroundTileColorB);
            mpbB.SetColor("_Color", Constants.GroundTileColorB);

            var mpbRoad = new MaterialPropertyBlock();
            Color roadCol = new Color(0.28f, 0.31f, 0.36f, 1f);
            mpbRoad.SetColor("_BaseColor", roadCol);
            mpbRoad.SetColor("_Color", roadCol);

            // Outer calm asphalt/road surround
            GameObject surround = GameObject.CreatePrimitive(PrimitiveType.Cube);
            surround.name = "BoardSurround";
            surround.transform.SetParent(_boardRoot, false);
            surround.transform.position = new Vector3((width - 1) * 0.5f * cellSize, -0.14f, (height - 1) * 0.5f * cellSize);
            surround.transform.localScale = new Vector3((width + 0.5f) * cellSize, 0.16f, (height + 0.5f) * cellSize);
            Destroy(surround.GetComponent<Collider>());
            Renderer surroundRend = surround.GetComponent<Renderer>();
            surroundRend.sharedMaterial = mat;
            surroundRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surroundRend.SetPropertyBlock(mpbRoad);
            _boardObjects.Add(surround);

            // Checkerboard grid cells
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"Tile_{x}_{y}";
                    tile.transform.SetParent(_boardRoot, false);
                    tile.transform.position = new Vector3(x * cellSize, -0.04f, y * cellSize);
                    tile.transform.localScale = new Vector3(cellSize * 0.94f, 0.08f, cellSize * 0.94f);
                    Destroy(tile.GetComponent<Collider>());

                    Renderer r = tile.GetComponent<Renderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.SetPropertyBlock((x + y) % 2 == 0 ? mpbA : mpbB);
                    _boardObjects.Add(tile);
                }
            }
        }

        private ParticleSystem CreateDustParticleSystem()
        {
            var go = new GameObject("ExitDustVFX");
            go.transform.SetParent(_poolRoot, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 2.2f;
            main.startSize = 0.32f;
            main.startColor = new Color(0.92f, 0.92f, 0.95f, 0.85f);
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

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
            main.duration = 1.2f;
            main.loop = false;
            main.startLifetime = 1.4f;
            main.startSpeed = 6.5f;
            main.startSize = 0.22f;
            main.gravityModifier = 1.4f;
            main.playOnAwake = false;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.98f, 0.78f, 0.16f, 1f),
                new Color(0.20f, 0.75f, 0.95f, 1f));

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 45f;
            shape.radius = 0.6f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = VehicleSkin.GetSharedParticleMaterial();
            return ps;
        }
    }
}
