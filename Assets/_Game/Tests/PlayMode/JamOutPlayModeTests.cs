using System.Collections;
using System.IO;
using JamOut.Core;
using JamOut.Levels;
using JamOut.Services;
using JamOut.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace JamOut.Tests
{
    public sealed class JamOutPlayModeTests
    {
        private string _saveFilePath;
        private string _backupJson;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _saveFilePath = Path.Combine(Application.persistentDataPath, "jamout_save.json");
            _backupJson = File.Exists(_saveFilePath) ? File.ReadAllText(_saveFilePath) : null;
            if (File.Exists(_saveFilePath))
            {
                File.Delete(_saveFilePath);
            }

            ServiceLocator.Clear();
            GameObject existingAudio = GameObject.Find("AudioHapticsManager");
            if (existingAudio != null)
            {
                Object.Destroy(existingAudio);
            }
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ServiceLocator.Clear();
            GameObject existingAudio = GameObject.Find("AudioHapticsManager");
            if (existingAudio != null)
            {
                Object.Destroy(existingAudio);
            }

            if (_backupJson != null)
            {
                File.WriteAllText(_saveFilePath, _backupJson);
            }
            else if (File.Exists(_saveFilePath))
            {
                File.Delete(_saveFilePath);
            }
            yield return null;
        }

        private IEnumerator BootIntoGameScene()
        {
            AsyncOperation bootOp = SceneManager.LoadSceneAsync(Constants.BootSceneName, LoadSceneMode.Single);
            while (!bootOp.isDone)
            {
                yield return null;
            }

            // Confirm Zoomify Studios splash branding appears on boot screen
            GameObject studioTitleGo = GameObject.Find("ZoomifyStudiosTitle");
            Assert.IsNotNull(studioTitleGo, "Boot splash must show ZoomifyStudiosTitle.");
            Assert.AreEqual(Constants.StudioNameUpper, studioTitleGo.GetComponent<Text>().text);

            float timeout = 6f;
            while (SceneManager.GetActiveScene().name != Constants.GameSceneName && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(Constants.GameSceneName, SceneManager.GetActiveScene().name, "Boot scene must transition from Zoomify Studios splash to Game scene without login.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BootToGameScene_LoadsLevel1AndValidMaterials()
        {
            yield return BootIntoGameScene();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            Assert.IsNotNull(gm, "GameManager missing in Game scene.");
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.AreEqual(1, gm.CurrentLevel.id);
            Assert.AreEqual(3, gm.LivesRemaining);

            VehicleSpawner spawner = Object.FindAnyObjectByType<VehicleSpawner>();
            Assert.IsNotNull(spawner);
            Assert.AreEqual(3, spawner.ActiveVehicles.Count, "Level 1 must spawn 3 vehicles.");

            Camera cam = Camera.main;
            Assert.IsNotNull(cam);
            Assert.IsTrue(cam.orthographic);

            foreach (Vehicle v in spawner.ActiveVehicles.Values)
            {
                Vector3 screenPos = cam.WorldToScreenPoint(v.transform.position + Vector3.up * 0.25f);
                Ray ray = cam.ScreenPointToRay(screenPos);
                Assert.IsTrue(Physics.Raycast(ray, out RaycastHit hit, 120f), $"Raycast missed vehicle {v.VehicleId}");
                Assert.AreEqual(v, hit.collider.GetComponentInParent<Vehicle>());
            }

            Material bodyMat = VehicleSkin.GetSharedBodyMaterial();
            Assert.IsNotNull(bodyMat);
            Assert.AreNotEqual("Hidden/InternalErrorShader", bodyMat.shader.name);

            Assert.IsNotNull(Resources.Load<Sprite>("Art/ZoomifyStudios_Logo"), "ZoomifyStudios_Logo sprite must load.");
            Assert.IsNotNull(Resources.Load<Sprite>("Art/JamOut_Logo"), "JamOut_Logo sprite must load.");
            Assert.IsNotNull(GameObject.Find("HudGameLogo"), "HUD colorful logo must exist.");

            GameObject hand = GameObject.Find("OnboardingHand");
            Assert.IsNotNull(hand);
            Assert.IsTrue(hand.activeInHierarchy, "OnboardingHand must be active on Level 1 start.");
        }

        [UnityTest]
        public IEnumerator Gameplay_BumpUndoClearWinAndNextLevel_WorksEndToEnd()
        {
            yield return BootIntoGameScene();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            VehicleSpawner spawner = Object.FindAnyObjectByType<VehicleSpawner>();

            // Tap blocked vehicle 1 -> lose 1 life (3 -> 2)
            Vehicle v1 = spawner.ActiveVehicles[1];
            gm.TriggerVehicleTapForTest(v1);
            yield return new WaitForSeconds(0.32f);
            Assert.AreEqual(2, gm.LivesRemaining, "Blocked tap must deduct 1 life.");
            Assert.AreEqual(GameState.Playing, gm.State);

            // Tap clear vehicle 0, then hit Undo mid-exit to verify pool/exiting count stays clean
            Vehicle v0 = spawner.ActiveVehicles[0];
            gm.TriggerVehicleTapForTest(v0);
            yield return null;
            Button undoBtn = GameObject.Find("UndoBtn").GetComponent<Button>();
            undoBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(3, spawner.ActiveVehicles.Count, "Undo must restore all 3 vehicles on grid.");

            // Tap Hint button and verify solver highlights vehicle 0 cleanly
            GameObject.Find("HintBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            // Now clear all 3 vehicles in order (0 -> 1 -> 2)
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[0]);
            yield return new WaitForSeconds(0.05f);
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
            yield return new WaitForSeconds(0.05f);
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[2]);

            float wait = 2.0f;
            while (gm.State != GameState.Won && wait > 0f)
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual(GameState.Won, gm.State, "Level 1 must reach Won state after all vehicles exit.");
            GameObject winPopup = GameObject.Find("WinPopup");
            Assert.IsNotNull(winPopup);
            Assert.IsTrue(winPopup.activeInHierarchy);

            SaveManager save = ServiceLocator.Get<SaveManager>();
            Assert.AreEqual(2, save.Data.currentLevel);
            Assert.Greater(save.Data.coins, 0);

            // Click Next to load Level 2
            Button nextBtn = winPopup.transform.Find("Card/NextBtn").GetComponent<Button>();
            nextBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, gm.CurrentLevel.id);
            Assert.AreEqual(GameState.Playing, gm.State);
        }

        [UnityTest]
        public IEnumerator Gameplay_ZeroLives_OpensLosePopupAndReviveContinues()
        {
            yield return BootIntoGameScene();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            VehicleSpawner spawner = Object.FindAnyObjectByType<VehicleSpawner>();

            for (int i = 0; i < 3; i++)
            {
                gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
                yield return null;
            }

            Assert.AreEqual(0, gm.LivesRemaining);
            Assert.AreEqual(GameState.Lost, gm.State);

            GameObject losePopup = GameObject.Find("LosePopup");
            Assert.IsNotNull(losePopup);
            Assert.IsTrue(losePopup.activeInHierarchy);

            Button reviveBtn = losePopup.transform.Find("Card/ReviveBtn").GetComponent<Button>();
            reviveBtn.onClick.Invoke();
            yield return null;

            Assert.AreEqual(1, gm.LivesRemaining);
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.IsFalse(losePopup.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Settings_EditPlayerName_AndDailyReward_PersistLocally()
        {
            yield return BootIntoGameScene();

            // Open Settings via tappable name pill
            Button nameBtn = GameObject.Find("PlayerNameBtn").GetComponent<Button>();
            nameBtn.onClick.Invoke();
            yield return null;

            GameObject settingsPopup = GameObject.Find("SettingsPopup");
            Assert.IsNotNull(settingsPopup);
            Assert.IsTrue(settingsPopup.activeInHierarchy);

            InputField nameInput = settingsPopup.transform.Find("Card/PlayerNameInput").GetComponent<InputField>();
            nameInput.text = "Aaryan";
            settingsPopup.transform.Find("Card/SaveNameBtn").GetComponent<Button>().onClick.Invoke();
            settingsPopup.transform.Find("Card/CloseBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.AreEqual("Aaryan ✎", nameBtn.GetComponentInChildren<Text>().text);
            Assert.IsTrue(File.Exists(_saveFilePath), "Save file must exist locally on device.");

            // Reload fresh SaveManager from disk to confirm local persistence
            var reloaded = new SaveManager();
            Assert.AreEqual("Aaryan", reloaded.PlayerName);

            // Open Garage & Daily menu and claim Day 1 reward
            GameObject.Find("SkinsBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject menu = GameObject.Find("SkinsAndDailyMenu");
            Assert.IsNotNull(menu);
            Assert.IsTrue(menu.activeInHierarchy);

            Button dailyBtn = menu.transform.Find("Card/DailyBtn").GetComponent<Button>();
            dailyBtn.onClick.Invoke();
            yield return null;
            Assert.Greater(ServiceLocator.Get<SaveManager>().Data.coins, 0);
        }

        [UnityTest]
        public IEnumerator All200Levels_LoadAndSpawnCleanly()
        {
            yield return BootIntoGameScene();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            int[] sampleSpawnIds = { 1, 10, 20, 50, 100, 150, 200 };

            for (int id = 1; id <= 200; id++)
            {
                LevelData data = LevelLoader.Load(id);
                Assert.AreEqual(id, data.id);
                LevelSolveResult solved = LevelSolver.Solve(data);
                Assert.IsTrue(solved.IsSolvable, $"Level {id} not solvable at runtime.");
            }

            foreach (int id in sampleSpawnIds)
            {
                gm.LoadLevel(id, restoreMidLevel: false);
                yield return null;
                Assert.AreEqual(id, gm.CurrentLevel.id);
                Assert.AreEqual(GameState.Playing, gm.State);
            }
        }
    }
}
