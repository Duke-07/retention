using System.Collections;
using System.IO;
using JamOut.Core;
using JamOut.Levels;
using JamOut.Meta;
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
            _saveFilePath = Path.Combine(Application.persistentDataPath, "turbojam_save.json");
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

        private IEnumerator BootIntoGameSceneAndVerifyStudioSplash()
        {
            AsyncOperation bootOp = SceneManager.LoadSceneAsync(Constants.BootSceneName, LoadSceneMode.Single);
            while (!bootOp.isDone)
            {
                yield return null;
            }

            // Confirm Zoomify Studios text intro exists as actual UI Text (zero studio logo sprite!)
            GameObject createdByGo = GameObject.Find("CreatedByText");
            GameObject studioNameGo = GameObject.Find("ZoomifyStudiosTitle");
            Assert.IsNotNull(createdByGo, "CreatedByText must appear as UI text on Boot splash.");
            Assert.IsNotNull(studioNameGo, "ZoomifyStudiosTitle must appear as UI text on Boot splash.");
            Assert.AreEqual(Constants.StudioBannerLine, createdByGo.GetComponent<Text>().text);
            Assert.AreEqual(Constants.StudioNameLine, studioNameGo.GetComponent<Text>().text);
            Assert.IsNull(Resources.Load<Sprite>("Art/ZoomifyStudios_Logo"), "Zoomify Studios image must NOT exist.");
            Assert.IsNotNull(Resources.Load<Sprite>("Art/TurboJam_Logo"), "TurboJam_Logo 3D logo sprite must exist.");

            float timeout = 7f;
            while (SceneManager.GetActiveScene().name != Constants.GameSceneName && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(Constants.GameSceneName, SceneManager.GetActiveScene().name, "Boot scene must transition into Game scene.");
            yield return null;
        }

        private IEnumerator CompleteFirstLaunchWelcomeAndPlayLevel1()
        {
            // First launch shows WelcomeScreen -> enter name -> START GAME -> HomeScreen -> PLAY
            GameObject welcomeTitle = GameObject.Find("WelcomeTitle");
            Assert.IsNotNull(welcomeTitle, "First launch must show WelcomeScreen.");
            Assert.AreEqual("Welcome, Driver!", welcomeTitle.GetComponent<Text>().text);

            InputField welcomeInput = GameObject.Find("WelcomeNameInput").GetComponent<InputField>();
            welcomeInput.text = "Aaryan";
            GameObject.Find("WelcomeStartBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            // Now on HomeScreen with Top-Left Driver Profile showing "Aaryan"
            Assert.IsNotNull(GameObject.Find("HomeScreen"), "START GAME must open Main Home menu.");
            Assert.AreEqual("Aaryan", GameObject.Find("HomeDriverBtn/DriverNameText").GetComponent<Text>().text);

            GameObject.Find("PlayNowBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstLaunchFlow_StudioText_Welcome_Home_Profile_And_Settings_Separate()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();

            // Verify Welcome onboarding & local persistence
            InputField welcomeInput = GameObject.Find("WelcomeNameInput").GetComponent<InputField>();
            welcomeInput.text = "Zoya";
            GameObject.Find("WelcomeStartBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.IsTrue(File.Exists(_saveFilePath), "Save file must persist locally.");
            var reloaded = new SaveManager();
            Assert.IsTrue(reloaded.Data.hasCompletedOnboarding, "Onboarding flag must persist.");
            Assert.AreEqual("Zoya", reloaded.PlayerName);

            // Top-Left Driver Profile opens DriverProfilePopup ONLY (not Settings!)
            GameObject.Find("HomeDriverBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject profilePopup = GameObject.Find("DriverProfilePopup");
            Assert.IsNotNull(profilePopup);
            Assert.IsTrue(profilePopup.activeInHierarchy, "Clicking Top-Left Driver badge must open DriverProfilePopup.");
            Assert.IsNull(GameObject.Find("SettingsPopup"), "SettingsPopup must stay closed when DriverProfilePopup is open.");

            InputField profileInput = GameObject.Find("ProfileNameInput").GetComponent<InputField>();
            profileInput.text = "Kabir";
            GameObject.Find("ProfileSaveNameBtn").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("ProfileCloseBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual("Kabir", GameObject.Find("HomeDriverBtn/DriverNameText").GetComponent<Text>().text);

            // Top-Right Settings Gear opens SettingsPopup separately
            GameObject.Find("HomeSettingsBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject settingsPopup = GameObject.Find("SettingsPopup");
            Assert.IsNotNull(settingsPopup);
            Assert.IsTrue(settingsPopup.activeInHierarchy, "Clicking Settings must open dedicated SettingsPopup.");
            Assert.IsNull(GameObject.Find("DriverProfilePopup"), "DriverProfilePopup must be closed.");

            // Test independent Music & Sound & Quality toggles
            GameObject.Find("MusicBtn").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("SoundBtn").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("QualityBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            SaveManager save = ServiceLocator.Get<SaveManager>();
            Assert.IsFalse(save.Data.musicEnabled);
            Assert.IsFalse(save.Data.soundEnabled);
            Assert.AreEqual(0, save.Data.graphicsQuality);

            GameObject.Find("SettingsPopup/Card/CloseBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }

        [UnityTest]
        public IEnumerator LevelSelect_Pause_And_3DGarageShowcase_WorkEndToEnd()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();
            yield return CompleteFirstLaunchWelcomeAndPlayLevel1();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            Assert.AreEqual(GameState.Playing, gm.State);
            float tBeforePause = gm.TimeRemaining;

            // Pause menu freezes countdown timer
            GameObject.Find("PauseBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsNotNull(GameObject.Find("PausePopup"));
            Assert.AreEqual(GameState.Paused, gm.State);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.AreEqual(tBeforePause, gm.TimeRemaining, 0.05f, "Timer must freeze while PausePopup is open.");

            GameObject.Find("PauseLevelsBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsNotNull(GameObject.Find("LevelSelectScreen"));
            Assert.IsTrue(GameObject.Find("LevelNode_1").GetComponent<Button>().interactable);
            Assert.IsNull(GameObject.Find("LevelNode_2")?.GetComponent<Button>(), "Level 2 must be locked before clearing Level 1.");

            GameObject.Find("LevelSelectBackBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            // Open Garage Showcase and browse real-world 3D vehicle categories + claim daily reward
            GameObject.Find("HomeGarageBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsNotNull(GameObject.Find("SkinsAndDailyMenu"));
            string cat0 = GameObject.Find("CategoryNameText").GetComponent<Text>().text;
            GameObject.Find("NextCategoryBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            string cat1 = GameObject.Find("CategoryNameText").GetComponent<Text>().text;
            Assert.AreNotEqual(cat0, cat1, "Garage category carousel must step across all 10 3D car categories.");

            GameObject.Find("DailyBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.Greater(ServiceLocator.Get<SaveManager>().Data.coins, 0);
        }

        [UnityTest]
        public IEnumerator Gameplay_Timer_Moves_Bump_Undo_WinStars_And_NextLevel()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();
            yield return CompleteFirstLaunchWelcomeAndPlayLevel1();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            VehicleSpawner spawner = Object.FindAnyObjectByType<VehicleSpawner>();

            Assert.AreEqual(1, gm.CurrentLevel.id);
            Assert.AreEqual(3, spawner.ActiveVehicles.Count);
            Assert.IsNotNull(GameObject.Find("TimerText"));
            Assert.IsNotNull(GameObject.Find("MovesText"));
            Assert.IsNotNull(GameObject.Find("OnboardingHand"));

            Material bodyMat = VehicleSkin.GetSharedBodyMaterial();
            Assert.AreNotEqual("Hidden/InternalErrorShader", bodyMat.shader.name);

            int initialMoves = gm.MovesRemaining;
            Assert.GreaterOrEqual(initialMoves, 4);

            // Raycast hit check across vehicles
            Camera cam = Camera.main;
            foreach (Vehicle v in spawner.ActiveVehicles.Values)
            {
                Vector3 screenPos = cam.WorldToScreenPoint(v.transform.position + Vector3.up * 0.25f);
                Ray ray = cam.ScreenPointToRay(screenPos);
                Assert.IsTrue(Physics.Raycast(ray, out RaycastHit hit, 120f), $"Raycast missed vehicle {v.VehicleId}");
                Assert.AreEqual(v, hit.collider.GetComponentInParent<Vehicle>());
            }

            // Blocked tap shows BlockedToast without losing a valid move
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(initialMoves, gm.MovesRemaining, "Blocked tap must not burn valid movement count.");
            Assert.IsNotNull(GameObject.Find("BlockedToast"));

            // Clear vehicle 0 (moves -1), then Undo (moves +1 & 3 vehicles restored)
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[0]);
            yield return null;
            Assert.AreEqual(initialMoves - 1, gm.MovesRemaining);
            GameObject.Find("UndoBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(initialMoves, gm.MovesRemaining, "Undo must refund 1 move.");
            Assert.AreEqual(3, spawner.ActiveVehicles.Count);

            // Solve Level 1 cleanly (0 -> 1 -> 2)
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[0]);
            yield return new WaitForSeconds(0.05f);
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
            yield return new WaitForSeconds(0.05f);
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[2]);

            float wait = 2.5f;
            while (gm.State != GameState.Won && wait > 0f)
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual(GameState.Won, gm.State);
            GameObject winPopup = GameObject.Find("WinPopup");
            Assert.IsNotNull(winPopup);
            Assert.IsTrue(winPopup.activeInHierarchy);

            // Wait for 1-by-1 star animation to populate stars
            yield return new WaitForSecondsRealtime(1.1f);
            SaveManager save = ServiceLocator.Get<SaveManager>();
            Assert.GreaterOrEqual(save.GetStarsForLevel(1), 2);
            Assert.AreEqual(2, save.Data.unlockedLevel);

            GameObject.Find("WinPopup/Card/NextBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, gm.CurrentLevel.id);
            Assert.AreEqual(GameState.Playing, gm.State);
        }

        [UnityTest]
        public IEnumerator Gameplay_TimerExpires_OpensLosePopupAndReviveContinues()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();
            yield return CompleteFirstLaunchWelcomeAndPlayLevel1();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            gm.TriggerExpireTimerForTest();
            yield return null;

            Assert.AreEqual(GameState.Lost, gm.State);
            GameObject losePopup = GameObject.Find("LosePopup");
            Assert.IsNotNull(losePopup);
            Assert.IsTrue(losePopup.activeInHierarchy);
            Assert.AreEqual("TIME'S UP!", GameObject.Find("LosePopup/Card/Title").GetComponent<Text>().text);

            GameObject.Find("LosePopup/Card/ReviveBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.GreaterOrEqual(gm.TimeRemaining, 14f);
            Assert.IsFalse(losePopup.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator All200Levels_VerifySolvableBalancedLimitsAnd4Worlds()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();
            yield return CompleteFirstLaunchWelcomeAndPlayLevel1();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            for (int id = 1; id <= 200; id++)
            {
                LevelData data = LevelLoader.Load(id);
                LevelSolveResult solved = LevelSolver.Solve(data);
                Assert.IsTrue(solved.IsSolvable, $"Level {id} must be solvable.");
                LevelBalanceInfo bal = LevelDifficulty.Calculate(data, solved);
                Assert.Greater(bal.MaxMoves, bal.MinRequiredMoves, $"Level {id} must have >= min+1 moves.");
                Assert.GreaterOrEqual(bal.TimeLimitSeconds, 35f, $"Level {id} timer must be >= 35s.");
            }

            // Spawn one level from each of the 4 themed worlds cleanly
            int[] worldSamples = { 1, 41, 91, 146, 200 };
            foreach (int id in worldSamples)
            {
                gm.LoadLevel(id, restoreMidLevel: false);
                yield return null;
                Assert.AreEqual(id, gm.CurrentLevel.id);
                Assert.AreEqual(GameState.Playing, gm.State);
            }
        }
    }
}
