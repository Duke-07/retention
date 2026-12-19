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

            // Confirm "A Game by Zoomify Studios" pop-out badge uses actual UI text (ZERO studio logo image!)
            GameObject createdByGo = GameObject.Find("CreatedByText");
            GameObject studioNameGo = GameObject.Find("ZoomifyStudiosTitle");
            Assert.IsNotNull(createdByGo, "CreatedByText must appear on Boot splash.");
            Assert.IsNotNull(studioNameGo, "ZoomifyStudiosTitle must appear on Boot splash.");
            Assert.AreEqual("A Game by", createdByGo.GetComponent<Text>().text);
            Assert.AreEqual("Zoomify Studios", studioNameGo.GetComponent<Text>().text);
            Assert.IsNull(Resources.Load<Sprite>("Art/ZoomifyStudios_Logo"), "Zoomify Studios image must NOT exist.");

            // Confirm TurboJam_Logo uses original unmodified colors (Color.white tint = no color filter)
            Assert.IsNotNull(Resources.Load<Sprite>("Art/TurboJam_Logo"), "TurboJam_Logo sprite must exist.");
            GameObject splashLogo = GameObject.Find("TurboJamLogoSplash");
            Assert.IsNotNull(splashLogo);
            Assert.AreEqual(Color.white, splashLogo.GetComponent<Image>().color, "TurboJam_Logo must preserve original colors.");

            float timeout = 7f;
            while (SceneManager.GetActiveScene().name != Constants.GameSceneName && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(Constants.GameSceneName, SceneManager.GetActiveScene().name);
            yield return null;
        }

        private IEnumerator CompleteFirstLaunchWelcomeAndPlayLevel1()
        {
            GameObject welcomeTitle = GameObject.Find("WelcomeTitle");
            Assert.IsNotNull(welcomeTitle);
            Assert.AreEqual("Welcome, Driver!", welcomeTitle.GetComponent<Text>().text);

            GameObject.Find("WelcomeNameInput").GetComponent<InputField>().text = "Aaryan";
            GameObject.Find("WelcomeStartBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.IsNotNull(GameObject.Find("HomeScreen"));
            Assert.AreEqual("Aaryan", GameObject.Find("HomeDriverBtn/DriverNameText").GetComponent<Text>().text);

            GameObject.Find("PlayNowBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstLaunchFlow_StudioBadge_LogoColors_Welcome_Profile_And_Settings()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();

            GameObject.Find("WelcomeNameInput").GetComponent<InputField>().text = "Zoya";
            GameObject.Find("WelcomeStartBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.IsTrue(File.Exists(_saveFilePath));
            var reloaded = new SaveManager();
            Assert.IsTrue(reloaded.Data.hasCompletedOnboarding);
            Assert.AreEqual("Zoya", reloaded.PlayerName);

            // Top-Left Driver Profile opens DriverProfilePopup ONLY
            GameObject.Find("HomeDriverBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(GameObject.Find("DriverProfilePopup").activeInHierarchy);
            Assert.IsNull(GameObject.Find("SettingsPopup"));

            GameObject.Find("ProfileNameInput").GetComponent<InputField>().text = "Kabir";
            GameObject.Find("ProfileSaveNameBtn").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("ProfileCloseBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual("Kabir", GameObject.Find("HomeDriverBtn/DriverNameText").GetComponent<Text>().text);

            // Settings Gear opens SettingsPopup separately
            GameObject.Find("HomeSettingsBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(GameObject.Find("SettingsPopup").activeInHierarchy);
            Assert.IsNull(GameObject.Find("DriverProfilePopup"));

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
        public IEnumerator ParkingEnvironment_12IndianVehicles_Garage_And_PauseFlow()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();
            yield return CompleteFirstLaunchWelcomeAndPlayLevel1();

            // Verify real 3D parking lot environment replaced basic checkerboard tiles
            Assert.IsNotNull(GameObject.Find("ParkingLotSlab"), "Concrete parking lot slab must exist.");
            Assert.IsNotNull(GameObject.Find("PerimeterAsphaltRoad"), "Asphalt perimeter road must exist.");
            Assert.IsNotNull(GameObject.Find("TollGate"), "Toll boom gate must exist.");
            Assert.IsNull(GameObject.Find("Tile_0_0"), "Basic white/blue checkerboard tile grid must be removed.");
            Assert.AreEqual(12, Vehicle.CategoryCount, "Must include all 12 Indian vehicle categories.");

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            float tBeforePause = gm.TimeRemaining;

            GameObject.Find("PauseBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(GameState.Paused, gm.State);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.AreEqual(tBeforePause, gm.TimeRemaining, 0.05f, "Timer must freeze while paused.");

            GameObject.Find("PauseLevelsBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(GameObject.Find("LevelNode_1").GetComponent<Button>().interactable);
            Assert.IsNull(GameObject.Find("LevelNode_2")?.GetComponent<Button>());
            GameObject.Find("LevelSelectBackBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;

            // Browse all 12 Indian vehicles inside live 3D Garage turntable + claim daily coins
            GameObject.Find("HomeGarageBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            string cat0 = GameObject.Find("CategoryNameText").GetComponent<Text>().text;
            Assert.IsTrue(cat0.Contains("/12"), $"Garage must show 12 categories, got '{cat0}'.");
            GameObject.Find("NextCategoryBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            string cat1 = GameObject.Find("CategoryNameText").GetComponent<Text>().text;
            Assert.AreNotEqual(cat0, cat1);

            GameObject.Find("DailyBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.Greater(ServiceLocator.Get<SaveManager>().Data.coins, 0);
        }

        [UnityTest]
        public IEnumerator Gameplay_WrongMoveDeducts_UndoRefunds_CoinHint_WinStars_And_NextLevel()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();
            yield return CompleteFirstLaunchWelcomeAndPlayLevel1();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            VehicleSpawner spawner = Object.FindAnyObjectByType<VehicleSpawner>();

            int initialMoves = gm.MovesRemaining;

            // Raycast check from diagonal isometric camera
            Camera cam = Camera.main;
            foreach (Vehicle v in spawner.ActiveVehicles.Values)
            {
                Vector3 screenPos = cam.WorldToScreenPoint(v.transform.position + Vector3.up * 0.25f);
                Ray ray = cam.ScreenPointToRay(screenPos);
                Assert.IsTrue(Physics.Raycast(ray, out RaycastHit hit, 140f), $"Raycast missed vehicle {v.VehicleId}");
                Assert.AreEqual(v, hit.collider.GetComponentInParent<Vehicle>());
            }

            // CRITICAL FIX TEST: Wrong/blocked move MUST decrement MovesRemaining by 1!
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
            yield return null;
            Assert.AreEqual(initialMoves - 1, gm.MovesRemaining, "Wrong/blocked move attempt MUST decrease available moves by 1.");
            Assert.IsNotNull(GameObject.Find("BlockedToast"));

            // Anti-double-count check: immediate rapid second tap within 120ms ignored
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
            Assert.AreEqual(initialMoves - 1, gm.MovesRemaining, "Rapid duplicate tap on same vehicle must NOT count twice.");
            yield return new WaitForSeconds(0.32f);

            // Clear vehicle 0 (moves -1), then Undo (moves +1 & 3 vehicles restored)
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[0]);
            yield return null;
            Assert.AreEqual(initialMoves - 2, gm.MovesRemaining);
            GameObject.Find("UndoBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(initialMoves - 1, gm.MovesRemaining, "Undo must restore move count.");
            Assert.AreEqual(3, spawner.ActiveVehicles.Count);

            // Test purchasing Hint with coins after using free hints
            CoinsManager coins = ServiceLocator.Get<CoinsManager>();
            coins.AddCoins(50);
            Button hintBtn = GameObject.Find("HintBtn").GetComponent<Button>();
            hintBtn.onClick.Invoke(); // free 1
            hintBtn.onClick.Invoke(); // free 2
            int coinsBeforeBuy = coins.Balance;
            hintBtn.onClick.Invoke(); // paid with 25 coins!
            yield return null;
            Assert.AreEqual(coinsBeforeBuy - Constants.HintCoinCost, coins.Balance, "Hint must spend 25 coins cleanly.");

            // Solve Level 1 cleanly (0 -> 1 -> 2)
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[0]);
            yield return new WaitForSeconds(0.05f);
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
            yield return new WaitForSeconds(0.05f);
            gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[2]);

            float wait = 2.6f;
            while (gm.State != GameState.Won && wait > 0f)
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual(GameState.Won, gm.State);
            Assert.IsTrue(GameObject.Find("WinPopup").activeInHierarchy);
            yield return new WaitForSecondsRealtime(1.0f);

            SaveManager save = ServiceLocator.Get<SaveManager>();
            Assert.GreaterOrEqual(save.GetStarsForLevel(1), 2);
            Assert.Greater(save.Data.coins, coinsBeforeBuy - Constants.HintCoinCost);
            Assert.AreEqual(2, save.Data.unlockedLevel);

            GameObject.Find("WinPopup/Card/NextBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, gm.CurrentLevel.id);
        }

        [UnityTest]
        public IEnumerator Gameplay_OutOfMoves_And_OutOfTime_TriggerLosePopup()
        {
            yield return BootIntoGameSceneAndVerifyStudioSplash();
            yield return CompleteFirstLaunchWelcomeAndPlayLevel1();

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            VehicleSpawner spawner = Object.FindAnyObjectByType<VehicleSpawner>();

            // Burn remaining moves via repeated blocked taps (spaced >0.15s) until 0 moves -> OUT OF MOVES!
            int safety = 20;
            while (gm.State == GameState.Playing && gm.MovesRemaining > 0 && safety-- > 0)
            {
                gm.TriggerVehicleTapForTest(spawner.ActiveVehicles[1]);
                yield return new WaitForSeconds(0.16f);
            }
            Assert.AreEqual(GameState.Lost, gm.State, "Reaching 0 moves without finishing must trigger Lost.");
            Assert.AreEqual("OUT OF MOVES!", GameObject.Find("LosePopup/Card/Title").GetComponent<Text>().text);

            // Revive & also test Timer expiration -> TIME'S UP!
            GameObject.Find("LosePopup/Card/ReviveBtn").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(GameState.Playing, gm.State);

            gm.TriggerExpireTimerForTest();
            yield return null;
            Assert.AreEqual(GameState.Lost, gm.State);
            Assert.AreEqual("TIME'S UP!", GameObject.Find("LosePopup/Card/Title").GetComponent<Text>().text);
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
                Assert.GreaterOrEqual(bal.TimeLimitSeconds, 35f);
            }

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
