using System.Collections;
using System.Collections.Generic;
using JamOut.Grid;
using JamOut.Input;
using JamOut.Levels;
using JamOut.Meta;
using JamOut.Services;
using JamOut.UI;
using JamOut.Vehicles;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JamOut.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Scene References (auto-created if null)")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private VehicleSpawner spawner;
        [SerializeField] private TapInput tapInput;

        [Header("Optional Audio Fallback")]
        [SerializeField] private AudioClip tapClip = null;
        [SerializeField] private AudioClip exitClip = null;
        [SerializeField] private AudioClip bumpClip = null;
        [SerializeField] private AudioClip winClip = null;
        [SerializeField] private AudioClip loseClip = null;
        [SerializeField] private AudioClip buttonClip = null;
        [SerializeField] private AudioClip startupClip = null;
        [SerializeField] private AudioClip comboClip = null;
        [SerializeField] private AudioClip coinClip = null;
        [SerializeField] private AudioClip undoClip = null;
        [SerializeField] private AudioClip starClip = null;
        [SerializeField] private AudioClip unlockClip = null;
        [SerializeField] private AudioClip bgmClip = null;

        private SaveManager _save;
        private RemoteConfigManager _remoteConfig;
        private AnalyticsManager _analytics;
        private ConsentManager _consent;
        private AdManager _ads;
        private IapManager _iap;
        private CoinsManager _coins;
        private SkinManager _skins;
        private DailyReward _daily;
        private AudioHapticsManager _audio;

        private WelcomeScreen _welcomeScreen;
        private HomeScreen _homeScreen;
        private DriverProfilePopup _driverProfilePopup;
        private SettingsPopup _settingsPopup;
        private LevelSelectScreen _levelSelectScreen;
        private PausePopup _pausePopup;
        private MainMenu _mainMenu;
        private HUD _hud;
        private WinPopup _winPopup;
        private LosePopup _losePopup;

        private GameState _state = GameState.Booting;
        private LevelData _currentLevel;
        private LevelBalanceInfo _balance;
        private GridModel _grid;
        private readonly Stack<GridVehicleState> _undoStack = new Stack<GridVehicleState>();
        private readonly HashSet<int> _removedIds = new HashSet<int>();

        private int _movesRemaining;
        private int _movesUsed;
        private float _timeRemaining;
        private float _elapsedGameplayTime;
        private int _lastDisplayedTimerSecond = -1;
        private int _combo;
        private float _lastClearTime = -999f;
        private int _undosLeft;
        private int _hintsLeft;
        private int _lastLevelCoinsEarned;
        private int _activeExitingCount;
        private bool _pendingMoveFail;
        private bool _wasPlayingBeforeModal;
        private int _lastAttemptVehicleId = -1;
        private float _lastAttemptTime = -999f;
        private Vector3 _cameraRestPos;
        private Coroutine _shakeRoutine;

        public GameState State => _state;
        public LevelData CurrentLevel => _currentLevel;
        public int MovesRemaining => _movesRemaining;
        public float TimeRemaining => _timeRemaining;
        public LevelBalanceInfo CurrentBalance => _balance;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            BootController.EnsureServicesInitialized(
                null,
                tapClip, exitClip, bumpClip, winClip, loseClip, buttonClip,
                startupClip, comboClip, coinClip, undoClip, bgmClip, starClip, unlockClip);

            _save = ServiceLocator.Get<SaveManager>();
            _remoteConfig = ServiceLocator.Get<RemoteConfigManager>();
            _analytics = ServiceLocator.Get<AnalyticsManager>();
            _consent = ServiceLocator.Get<ConsentManager>();
            _ads = ServiceLocator.Get<AdManager>();
            _iap = ServiceLocator.Get<IapManager>();
            _coins = ServiceLocator.Get<CoinsManager>();
            _skins = ServiceLocator.Get<SkinManager>();
            _daily = ServiceLocator.Get<DailyReward>();
            _audio = ServiceLocator.Get<AudioHapticsManager>();

            if (!_consent.IsCompleted)
            {
                _consent.InitializeConsent(() =>
                {
                    _remoteConfig.FetchAndActivate(() =>
                    {
                        _ads.Initialize();
                        _analytics.LogSessionStart();
                    });
                });
            }

            EnsureSceneRig();
            ApplyGraphicsQuality(_save.Data.graphicsQuality);
            WireEvents();
        }

        private void Start()
        {
            _audio?.StartBgm();

            if (!_save.Data.hasCompletedOnboarding)
            {
                ShowMenuBackdropLevel();
                _hud.SetVisible(false);
                _homeScreen.Hide();
                _welcomeScreen.Show(_save);
            }
            else
            {
                ShowHomeMenu();
            }
        }

        private void Update()
        {
            if (_state != GameState.Playing) return;

            _elapsedGameplayTime += Time.deltaTime;
            _timeRemaining = Mathf.Max(0f, _timeRemaining - Time.deltaTime);

            int wholeSec = Mathf.CeilToInt(_timeRemaining);
            if (wholeSec != _lastDisplayedTimerSecond)
            {
                _lastDisplayedTimerSecond = wholeSec;
                _hud.SetTimer(_timeRemaining);
            }

            if (_timeRemaining <= 0f)
            {
                TriggerLevelFailed(outOfTime: true);
            }
        }

        private void EnsureSceneRig()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    var camGo = new GameObject("Main Camera");
                    camGo.tag = "MainCamera";
                    mainCamera = camGo.AddComponent<Camera>();
                    camGo.AddComponent<AudioListener>();
                }
            }
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = Constants.SkyBackdropColor;
            RenderSettings.ambientLight = new Color(0.72f, 0.78f, 0.86f, 1f);

            if (FindAnyObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                Light l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = new Color(1.00f, 0.97f, 0.92f, 1f);
                l.intensity = 1.28f;
                l.shadows = LightShadows.None;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            if (spawner == null)
            {
                var spawnerGo = new GameObject("VehicleSpawner");
                spawner = spawnerGo.AddComponent<VehicleSpawner>();
            }

            if (tapInput == null)
            {
                var inputGo = new GameObject("TapInput");
                tapInput = inputGo.AddComponent<TapInput>();
            }
            tapInput.SetCamera(mainCamera);

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                var canvasGo = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            _hud = canvas.gameObject.GetComponent<HUD>() ?? canvas.gameObject.AddComponent<HUD>();
            _winPopup = canvas.gameObject.GetComponent<WinPopup>() ?? canvas.gameObject.AddComponent<WinPopup>();
            _losePopup = canvas.gameObject.GetComponent<LosePopup>() ?? canvas.gameObject.AddComponent<LosePopup>();
            _pausePopup = canvas.gameObject.GetComponent<PausePopup>() ?? canvas.gameObject.AddComponent<PausePopup>();
            _driverProfilePopup = canvas.gameObject.GetComponent<DriverProfilePopup>() ?? canvas.gameObject.AddComponent<DriverProfilePopup>();
            _settingsPopup = canvas.gameObject.GetComponent<SettingsPopup>() ?? canvas.gameObject.AddComponent<SettingsPopup>();
            _mainMenu = canvas.gameObject.GetComponent<MainMenu>() ?? canvas.gameObject.AddComponent<MainMenu>();
            _levelSelectScreen = canvas.gameObject.GetComponent<LevelSelectScreen>() ?? canvas.gameObject.AddComponent<LevelSelectScreen>();
            _homeScreen = canvas.gameObject.GetComponent<HomeScreen>() ?? canvas.gameObject.AddComponent<HomeScreen>();
            _welcomeScreen = canvas.gameObject.GetComponent<WelcomeScreen>() ?? canvas.gameObject.AddComponent<WelcomeScreen>();

            // Build stacking order cleanly (bottom -> top overlay order)
            _hud.BuildIfNeeded(canvas.transform, mainCamera);
            _homeScreen.BuildIfNeeded(canvas.transform, _save, _coins, _daily, _audio);
            _levelSelectScreen.BuildIfNeeded(canvas.transform, _save, _audio);
            _mainMenu.BuildIfNeeded(canvas.transform, _save, _skins, _daily, _ads, _audio);
            _winPopup.BuildIfNeeded(canvas.transform, _audio);
            _losePopup.BuildIfNeeded(canvas.transform);
            _pausePopup.BuildIfNeeded(canvas.transform, _audio);
            _driverProfilePopup.BuildIfNeeded(canvas.transform, _save, _audio);
            _settingsPopup.BuildIfNeeded(canvas.transform, _save, _consent, _iap, _audio);
            _welcomeScreen.BuildIfNeeded(canvas.transform, _save, _audio);
        }

        private void WireEvents()
        {
            tapInput.OnVehicleTapped += HandleVehicleTapped;
            tapInput.OnBackPressed += HandleBackPressed;

            _coins.OnCoinsChanged += coins =>
            {
                _hud.SetCoins(coins);
                _homeScreen.Refresh();
            };
            _save.OnPlayerNameChanged += _ =>
            {
                _hud.SetDriverProfile(_save);
                _homeScreen.Refresh();
            };
            _save.OnProfileUpdated += () =>
            {
                _hud.SetDriverProfile(_save);
                _homeScreen.Refresh();
            };

            _welcomeScreen.OnStartGameClicked += (playerName, avatarId) =>
            {
                _save.CompleteOnboarding(playerName, avatarId);
                _welcomeScreen.Hide();
                ShowHomeMenu();
            };

            _homeScreen.OnPlayClicked += () =>
            {
                _homeScreen.Hide();
                LoadLevel(_save.Data.currentLevel, restoreMidLevel: true);
            };
            _homeScreen.OnLevelSelectClicked += () =>
            {
                _homeScreen.Hide();
                _levelSelectScreen.Show(_save.Data.currentLevel);
            };
            _homeScreen.OnGarageClicked += () =>
            {
                _wasPlayingBeforeModal = false;
                _homeScreen.Hide();
                _mainMenu.Show();
            };
            _homeScreen.OnDriverProfileClicked += () =>
            {
                _wasPlayingBeforeModal = false;
                _driverProfilePopup.Show(false);
            };
            _homeScreen.OnSettingsClicked += () =>
            {
                _wasPlayingBeforeModal = false;
                _settingsPopup.Show();
            };

            _hud.OnDriverProfileClicked += () =>
            {
                _audio.PlayButton();
                _wasPlayingBeforeModal = _state == GameState.Playing;
                if (_wasPlayingBeforeModal) _state = GameState.Paused;
                _driverProfilePopup.Show(false);
            };
            _hud.OnPauseClicked += () =>
            {
                _audio.PlayButton();
                if (_state == GameState.Playing)
                {
                    _state = GameState.Paused;
                    string wName = _currentLevel != null ? LevelDifficulty.GetWorldName(_balance.World) : "Sunny Suburbs";
                    _pausePopup.Show(_currentLevel != null ? _currentLevel.id : 1, wName, _balance.DifficultyLabel);
                }
            };
            _hud.OnSettingsClicked += () =>
            {
                _audio.PlayButton();
                _wasPlayingBeforeModal = _state == GameState.Playing;
                if (_wasPlayingBeforeModal) _state = GameState.Paused;
                _settingsPopup.Show();
            };
            _hud.OnUndoClicked += HandleUndoClicked;
            _hud.OnHintClicked += HandleHintClicked;
            _hud.OnRestartClicked += HandleRestartClicked;
            _hud.OnMenuClicked += () =>
            {
                _audio.PlayButton();
                _wasPlayingBeforeModal = _state == GameState.Playing;
                if (_wasPlayingBeforeModal) _state = GameState.Paused;
                _mainMenu.Show();
            };

            _pausePopup.OnResumeClicked += () =>
            {
                if (_state == GameState.Paused) _state = GameState.Playing;
            };
            _pausePopup.OnRetryClicked += HandleRestartClicked;
            _pausePopup.OnLevelsClicked += () =>
            {
                _hud.SetVisible(false);
                _levelSelectScreen.Show(_currentLevel != null ? _currentLevel.id : _save.Data.currentLevel);
            };
            _pausePopup.OnHomeClicked += ShowHomeMenu;

            _levelSelectScreen.OnLevelSelected += lvId =>
            {
                LoadLevel(lvId, restoreMidLevel: false);
            };
            _levelSelectScreen.OnBackClicked += ShowHomeMenu;

            _driverProfilePopup.OnClosed += () =>
            {
                _hud.SetDriverProfile(_save);
                _homeScreen.Refresh();
                if (_wasPlayingBeforeModal && _state == GameState.Paused)
                {
                    _state = GameState.Playing;
                }
                _wasPlayingBeforeModal = false;
            };

            _settingsPopup.OnCloseClicked += () =>
            {
                if (_wasPlayingBeforeModal && _state == GameState.Paused)
                {
                    _state = GameState.Playing;
                }
                _wasPlayingBeforeModal = false;
            };
            _settingsPopup.OnGraphicsQualityChanged += ApplyGraphicsQuality;
            _settingsPopup.OnProgressResetConfirmed += () =>
            {
                _settingsPopup.Hide();
                ShowHomeMenu();
            };

            _mainMenu.OnClosed += () =>
            {
                if (_wasPlayingBeforeModal && _state == GameState.Paused)
                {
                    _state = GameState.Playing;
                }
                else if (_state == GameState.Booting || !_hud.gameObject.activeInHierarchy || _currentLevel == null)
                {
                    ShowHomeMenu();
                }
                _wasPlayingBeforeModal = false;
            };
            _mainMenu.OnSkinChanged += RefreshCurrentLevelVisuals;

            _winPopup.OnNextClicked += HandleNextLevelClicked;
            _winPopup.OnDoubleCoinsClicked += HandleDoubleCoinsClicked;
            _winPopup.OnHomeClicked += ShowHomeMenu;

            _losePopup.OnReviveClicked += HandleReviveClicked;
            _losePopup.OnRetryClicked += HandleRestartClicked;
            _losePopup.OnHomeClicked += ShowHomeMenu;
        }

        private void ShowMenuBackdropLevel()
        {
            LevelData previewLv = LevelLoader.Load(Mathf.Clamp(_save.Data.currentLevel, 1, Constants.StarterLevelCount));
            GridModel previewGrid = previewLv.ToGridModel();
            spawner.SpawnLevel(previewLv, previewGrid, _skins, mainCamera);
            _cameraRestPos = spawner.FitCameraToGrid(mainCamera, previewLv.width, previewLv.height, animateIntro: false);
        }

        public void ShowHomeMenu()
        {
            _state = GameState.Booting;
            _hud.SetVisible(false);
            _winPopup.Hide();
            _losePopup.Hide();
            _pausePopup.Hide();
            _driverProfilePopup.Hide();
            _settingsPopup.Hide();
            _mainMenu.Hide();
            _levelSelectScreen.Hide();
            _welcomeScreen.Hide();

            ShowMenuBackdropLevel();
            _homeScreen.Show();
        }

        public void LoadLevel(int levelId, bool restoreMidLevel = false)
        {
            _welcomeScreen.Hide();
            _homeScreen.Hide();
            _levelSelectScreen.Hide();
            _winPopup.Hide();
            _losePopup.Hide();
            _pausePopup.Hide();
            _driverProfilePopup.Hide();
            _settingsPopup.Hide();
            _mainMenu.Hide();
            _hud.SetVisible(true);

            _currentLevel = LevelLoader.Load(levelId);
            _grid = _currentLevel.ToGridModel();
            _undoStack.Clear();
            _removedIds.Clear();
            _activeExitingCount = 0;
            _pendingMoveFail = false;
            _lastAttemptVehicleId = -1;
            _lastAttemptTime = -999f;

            LevelSolveResult solveResult = LevelSolver.Solve(_grid);
            _balance = LevelDifficulty.Calculate(_currentLevel, solveResult);

            _movesRemaining = _balance.MaxMoves;
            _movesUsed = 0;
            _timeRemaining = _balance.TimeLimitSeconds;
            _elapsedGameplayTime = 0f;
            _lastDisplayedTimerSecond = -1;

            _combo = 0;
            _lastClearTime = -999f;
            _undosLeft = Constants.DefaultUndoLimitPerLevel;
            _hintsLeft = Constants.DefaultHintLimitPerLevel;

            if (restoreMidLevel &&
                _save.Data.inProgressLevelId == _currentLevel.id &&
                _save.Data.inProgressRemovedVehicleIds.Count > 0)
            {
                foreach (int removedId in _save.Data.inProgressRemovedVehicleIds)
                {
                    if (_grid.RemoveVehicle(removedId))
                    {
                        _removedIds.Add(removedId);
                    }
                }
                if (_save.Data.inProgressMovesLeft >= 1)
                {
                    _movesRemaining = Mathf.Clamp(_save.Data.inProgressMovesLeft, 1, _balance.MaxMoves);
                }
                if (_save.Data.inProgressTimeLeft >= 6f)
                {
                    _timeRemaining = Mathf.Clamp(_save.Data.inProgressTimeLeft, 6f, _balance.TimeLimitSeconds);
                }
            }

            if (_grid.MovableVehicleCount == 0)
            {
                _grid = _currentLevel.ToGridModel();
                _removedIds.Clear();
                _movesRemaining = _balance.MaxMoves;
                _timeRemaining = _balance.TimeLimitSeconds;
            }

            spawner.SpawnLevel(_currentLevel, _grid, _skins, mainCamera);
            _cameraRestPos = spawner.FitCameraToGrid(mainCamera, _currentLevel.width, _currentLevel.height, animateIntro: true);

            _hud.SetLevelInfo(_currentLevel.id, _currentLevel.isBoss, _balance.Tier);
            _hud.SetDriverProfile(_save);
            _hud.SetCoins(_coins.Balance);
            _hud.SetTimer(_timeRemaining);
            _hud.SetMoves(_movesRemaining);
            _hud.SetPowerupCounts(_undosLeft, _hintsLeft);
            UpdateOnboardingHint();

            _state = GameState.Playing;
            _audio?.StartBgm();
            _analytics.LogLevelStart(_currentLevel.id, _skins.UseIndianTrafficTheme ? "street_a" : "classic_b");
        }

        private void RefreshCurrentLevelVisuals()
        {
            if (_currentLevel == null || _grid == null) return;
            _activeExitingCount = 0;
            spawner.SpawnLevel(_currentLevel, _grid, _skins, mainCamera);
            UpdateOnboardingHint();
        }

        private void ApplyGraphicsQuality(int quality)
        {
            int q = Mathf.Clamp(quality, 0, 2);
            Application.targetFrameRate = q == 0 ? 30 : 60;
            QualitySettings.antiAliasing = q == 2 ? 4 : (q == 1 ? 2 : 0);
            spawner?.SetGraphicsQuality(q);
        }

        public void TriggerVehicleTapForTest(Vehicle vehicle)
        {
            HandleVehicleTapped(vehicle);
        }

        public void TriggerExpireTimerForTest()
        {
            if (_state != GameState.Playing) return;
            _timeRemaining = 0f;
            _hud.SetTimer(0f);
            TriggerLevelFailed(outOfTime: true);
        }

        private void HandleVehicleTapped(Vehicle vehicle)
        {
            if (_state != GameState.Playing || vehicle == null || vehicle.IsBlocker || vehicle.IsAnimating)
            {
                return;
            }

            // Anti-double-count guard for rapid drag/tap bounces
            float now = Time.realtimeSinceStartup;
            if (vehicle.VehicleId == _lastAttemptVehicleId && now - _lastAttemptTime < 0.12f)
            {
                return;
            }
            _lastAttemptVehicleId = vehicle.VehicleId;
            _lastAttemptTime = now;

            if (!_grid.TryGetVehicle(vehicle.VehicleId, out GridVehicleState state))
            {
                return;
            }

            _audio.PlayTap();
            _hud.ShowOnboardingHand(null);

            // EVERY player movement attempt counts as 1 move (both valid exits AND wrong/blocked bumps!)
            _movesRemaining = Mathf.Max(0, _movesRemaining - 1);
            _movesUsed++;
            _hud.SetMoves(_movesRemaining);

            if (PathChecker.CanExit(_grid, vehicle.VehicleId, out _, out int exitSteps))
            {
                _grid.RemoveVehicle(vehicle.VehicleId);
                _undoStack.Push(state);
                _removedIds.Add(vehicle.VehicleId);

                _combo = (now - _lastClearTime <= Constants.ComboWindowSeconds) ? _combo + 1 : 1;
                _lastClearTime = now;

                _audio.PlayExit(_combo);
                if (_combo >= 2)
                {
                    _audio.PlayCombo(_combo);
                    _hud.ShowCombo(_combo);
                }
                else
                {
                    _hud.ShowNiceExitPopup(vehicle.HomeWorldPosition);
                }

                TriggerCameraShake(0.05f, 0.08f);
                _save.SaveMidLevelProgress(_currentLevel.id, _movesRemaining, _removedIds, _movesRemaining, _timeRemaining);

                _activeExitingCount++;
                Color dustColor = vehicle.BodyColor;
                vehicle.PlayExit(
                    exitSteps,
                    spawner.CellSize,
                    () => spawner.SpawnExitDust(vehicle.HomeWorldPosition, dustColor),
                    v =>
                    {
                        spawner.ReturnVehicle(v);
                        _activeExitingCount = Mathf.Max(0, _activeExitingCount - 1);
                        if (_grid.MovableVehicleCount == 0)
                        {
                            CheckWinCondition();
                        }
                        else if (_pendingMoveFail && _activeExitingCount == 0 && _state == GameState.Animating)
                        {
                            TriggerLevelFailed(outOfTime: false);
                        }
                    });

                if (_grid.MovableVehicleCount == 0)
                {
                    _state = GameState.Animating;
                }
                else if (_movesRemaining <= 0)
                {
                    _pendingMoveFail = true;
                    _state = GameState.Animating;
                }
            }
            else
            {
                // Wrong / blocked move attempt: ALSO consumes 1 move and fails if 0 moves remain!
                _combo = 0;
                _audio.PlayBump();
                TriggerCameraShake(0.16f, 0.14f);
                vehicle.PlayBump(spawner.CellSize);
                _hud.ShowBlockedFeedback();
                _save.SaveMidLevelProgress(_currentLevel.id, _movesRemaining, _removedIds, _movesRemaining, _timeRemaining);

                if (_movesRemaining <= 0 && _grid.MovableVehicleCount > 0)
                {
                    TriggerLevelFailed(outOfTime: false);
                }
            }
        }

        private void TriggerLevelFailed(bool outOfTime)
        {
            if (_state == GameState.Won || _state == GameState.Lost) return;
            _state = GameState.Lost;
            _pendingMoveFail = false;

            _audio.PlayLose();
            _analytics.LogLevelFail(_currentLevel.id, _grid.MovableVehicleCount);
            bool canRevive = _remoteConfig.RewardedReviveEnabled && _ads.IsRewardedAvailable();
            if (canRevive)
            {
                _analytics.LogReviveOffered(_currentLevel.id);
            }
            _losePopup.Show(outOfTime, _grid.MovableVehicleCount, canRevive);
        }

        private void CheckWinCondition()
        {
            if (_grid.MovableVehicleCount > 0 || _activeExitingCount > 0 || _state == GameState.Won)
            {
                return;
            }

            _state = GameState.Won;
            _pendingMoveFail = false;
            _save.ClearMidLevelProgress();

            int stars = _balance.ComputeStars(_movesUsed, _elapsedGameplayTime);
            int baseCoins = 20 + (_currentLevel.isBoss ? 30 : 0) + (stars * 10) + (stars == 3 ? 15 : 0) + Mathf.Min(15, _combo * 2);
            _lastLevelCoinsEarned = baseCoins;

            _coins.AddCoins(baseCoins);
            _hud.PlayCoinCollectBurst();
            _audio.PlayWin();
            _audio.PlayCoin();
            spawner.PlayWinConfetti(_currentLevel.width, _currentLevel.height);

            _analytics.LogLevelWin(_currentLevel.id, _movesRemaining, stars, _elapsedGameplayTime);
            _ads.NotifyLevelWon();

            _save.RecordLevelCompletion(_currentLevel.id, stars, _elapsedGameplayTime);
            List<SkinSetDefinition> newSkins = _skins.CheckProgressionUnlocks(_save.Data.unlockedLevel, _save.GetTotalStars());
            string unlockBanner = newSkins.Count > 0 ? $"NEW SKIN UNLOCKED: {newSkins[0].name.ToUpperInvariant()}!" : "";
            if (newSkins.Count > 0) _audio.PlayUnlock();

            _winPopup.Show(
                _currentLevel.id,
                stars,
                baseCoins,
                _elapsedGameplayTime,
                _movesRemaining,
                _ads.IsRewardedAvailable(),
                _save.PlayerName,
                unlockBanner);
        }

        private void HandleUndoClicked()
        {
            if (_state != GameState.Playing || _undoStack.Count == 0)
            {
                return;
            }
            _audio.PlayButton();

            if (_undosLeft > 0)
            {
                _undosLeft--;
                ApplyUndo();
                _hud.SetPowerupCounts(_undosLeft, _hintsLeft);
            }
            else if (_coins.TrySpendCoins(Constants.UndoCoinCost))
            {
                _audio.PlayCoin();
                ApplyUndo();
                _hud.SetPowerupCounts(_undosLeft, _hintsLeft);
            }
            else
            {
                _hud.ShowInfoToast($"NEED {Constants.UndoCoinCost} COINS!");
            }
        }

        private void ApplyUndo()
        {
            if (_undoStack.Count == 0) return;
            GridVehicleState last = _undoStack.Pop();
            if (!_grid.CanPlace(last.Cells)) return;

            _grid.AddVehicle(last);
            _removedIds.Remove(last.Id);
            _lastAttemptVehicleId = -1;
            _lastAttemptTime = -999f;
            _movesRemaining = Mathf.Min(_balance.MaxMoves, _movesRemaining + 1);
            _movesUsed = Mathf.Max(0, _movesUsed - 1);
            _hud.SetMoves(_movesRemaining);
            _audio.PlayUndo();
            _save.SaveMidLevelProgress(_currentLevel.id, _movesRemaining, _removedIds, _movesRemaining, _timeRemaining);
            RefreshCurrentLevelVisuals();
        }

        private void HandleHintClicked()
        {
            if (_state != GameState.Playing) return;
            _audio.PlayButton();

            if (_hintsLeft > 0)
            {
                _hintsLeft--;
                ShowSolverHint();
                _hud.SetPowerupCounts(_undosLeft, _hintsLeft);
            }
            else if (_coins.TrySpendCoins(Constants.HintCoinCost))
            {
                _audio.PlayCoin();
                ShowSolverHint();
                _hud.SetPowerupCounts(_undosLeft, _hintsLeft);
            }
            else
            {
                _hud.ShowInfoToast($"NEED {Constants.HintCoinCost} COINS!");
            }
        }

        private void ShowSolverHint()
        {
            LevelSolveResult solved = LevelSolver.Solve(_grid);
            if (!solved.IsSolvable || solved.SolutionOrder.Count == 0) return;

            int hintId = solved.SolutionOrder[0];
            if (spawner.ActiveVehicles.TryGetValue(hintId, out Vehicle target))
            {
                target.SetHintHighlight(true);
            }
        }

        private void HandleReviveClicked()
        {
            _audio.PlayButton();
            _ads.ShowRewarded("revive", () =>
            {
                _losePopup.Hide();
                _timeRemaining = Mathf.Max(_timeRemaining, 15f) + (_timeRemaining > 0f ? 15f : 0f);
                _movesRemaining += 3;
                _hud.SetTimer(_timeRemaining);
                _hud.SetMoves(_movesRemaining);
                _state = GameState.Playing;
                _analytics.LogReviveAccepted(_currentLevel.id);
                _save.SaveMidLevelProgress(_currentLevel.id, _movesRemaining, _removedIds, _movesRemaining, _timeRemaining);
            });
        }

        private void HandleDoubleCoinsClicked()
        {
            _audio.PlayButton();
            _ads.ShowRewarded("double_coins", () =>
            {
                _coins.AddCoins(_lastLevelCoinsEarned);
                _audio.PlayCoin();
                _winPopup.MarkDoubled(_lastLevelCoinsEarned * 2);
            });
        }

        private void HandleRestartClicked()
        {
            _audio.PlayButton();
            _save.ClearMidLevelProgress();
            LoadLevel(_currentLevel != null ? _currentLevel.id : _save.Data.currentLevel, restoreMidLevel: false);
        }

        private void HandleNextLevelClicked()
        {
            _audio.PlayButton();
            int nextLevel = _currentLevel != null ? Mathf.Min(Constants.StarterLevelCount, _currentLevel.id + 1) : _save.Data.currentLevel;
            _ads.ShowInterstitial("level_complete", _currentLevel != null ? _currentLevel.id : 1);
            LoadLevel(nextLevel, restoreMidLevel: false);
        }

        private void HandleBackPressed()
        {
            if (_driverProfilePopup.IsOpen)
            {
                _driverProfilePopup.Hide();
                if (_wasPlayingBeforeModal && _state == GameState.Paused) _state = GameState.Playing;
            }
            else if (_settingsPopup.IsOpen)
            {
                _settingsPopup.Hide();
                if (_wasPlayingBeforeModal && _state == GameState.Paused) _state = GameState.Playing;
            }
            else if (_mainMenu.IsOpen)
            {
                _mainMenu.Hide();
                if (_wasPlayingBeforeModal && _state == GameState.Paused) _state = GameState.Playing;
                else ShowHomeMenu();
            }
            else if (_pausePopup.IsOpen)
            {
                _pausePopup.Hide();
                if (_state == GameState.Paused) _state = GameState.Playing;
            }
            else if (_levelSelectScreen.IsOpen)
            {
                _levelSelectScreen.Hide();
                ShowHomeMenu();
            }
            else if (_state == GameState.Playing)
            {
                _state = GameState.Paused;
                _pausePopup.Show(_currentLevel != null ? _currentLevel.id : 1, LevelDifficulty.GetWorldName(_balance.World), _balance.DifficultyLabel);
            }
        }

        private void UpdateOnboardingHint()
        {
            if (_currentLevel == null || _currentLevel.id != 1)
            {
                _hud.ShowOnboardingHand(null);
                return;
            }

            LevelSolveResult solved = LevelSolver.Solve(_grid);
            if (solved.IsSolvable && solved.SolutionOrder.Count > 0 &&
                spawner.ActiveVehicles.TryGetValue(solved.SolutionOrder[0], out Vehicle v))
            {
                v.SetHintHighlight(true);
                _hud.ShowOnboardingHand(v.transform);
            }
            else
            {
                _hud.ShowOnboardingHand(null);
            }
        }

        private void TriggerCameraShake(float amplitude, float duration)
        {
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                mainCamera.transform.position = _cameraRestPos;
            }
            _shakeRoutine = StartCoroutine(CameraShakeRoutine(amplitude, duration));
        }

        private IEnumerator CameraShakeRoutine(float amplitude, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float decay = 1f - Mathf.Clamp01(t / duration);
                Vector3 offset = Random.insideUnitSphere * (amplitude * decay);
                offset.y = 0f;
                mainCamera.transform.position = _cameraRestPos + offset;
                yield return null;
            }
            mainCamera.transform.position = _cameraRestPos;
            _shakeRoutine = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _save != null && _currentLevel != null && _state == GameState.Playing)
            {
                _save.SaveMidLevelProgress(_currentLevel.id, _movesRemaining, _removedIds, _movesRemaining, _timeRemaining);
            }
        }

        private void OnApplicationQuit()
        {
            if (_save != null && _currentLevel != null && _state == GameState.Playing)
            {
                _save.SaveMidLevelProgress(_currentLevel.id, _movesRemaining, _removedIds, _movesRemaining, _timeRemaining);
            }
        }
    }
}
