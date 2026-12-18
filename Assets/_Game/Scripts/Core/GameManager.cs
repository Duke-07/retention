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

        private HUD _hud;
        private WinPopup _winPopup;
        private LosePopup _losePopup;
        private SettingsPopup _settingsPopup;
        private MainMenu _mainMenu;

        private GameState _state = GameState.Booting;
        private LevelData _currentLevel;
        private GridModel _grid;
        private readonly Stack<GridVehicleState> _undoStack = new Stack<GridVehicleState>();
        private readonly HashSet<int> _removedIds = new HashSet<int>();

        private int _lives;
        private int _maxLives;
        private int _combo;
        private float _lastClearTime = -999f;
        private float _levelStartTime;
        private int _undosLeft;
        private int _hintsLeft;
        private int _lastLevelCoinsEarned;
        private int _activeExitingCount;
        private Vector3 _cameraRestPos;
        private Coroutine _shakeRoutine;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            BootController.EnsureServicesInitialized(
                null,
                tapClip, exitClip, bumpClip, winClip, loseClip, buttonClip,
                startupClip, comboClip, coinClip, undoClip, bgmClip);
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
            WireEvents();
        }

        private void Start()
        {
            LoadLevel(_save.Data.currentLevel, restoreMidLevel: true);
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
            RenderSettings.ambientLight = new Color(0.68f, 0.74f, 0.82f, 1f);

            if (FindAnyObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                Light l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = new Color(1.00f, 0.97f, 0.90f, 1f);
                l.intensity = 1.25f;
                l.shadows = LightShadows.None; // G9: no realtime shadows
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
            _settingsPopup = canvas.gameObject.GetComponent<SettingsPopup>() ?? canvas.gameObject.AddComponent<SettingsPopup>();
            _mainMenu = canvas.gameObject.GetComponent<MainMenu>() ?? canvas.gameObject.AddComponent<MainMenu>();

            _hud.BuildIfNeeded(canvas.transform, mainCamera);
            _winPopup.BuildIfNeeded(canvas.transform);
            _losePopup.BuildIfNeeded(canvas.transform);
            _settingsPopup.BuildIfNeeded(canvas.transform, _save, _consent, _iap, _audio);
            _mainMenu.BuildIfNeeded(canvas.transform, _save, _skins, _daily, _ads, _audio);
        }

        private void WireEvents()
        {
            tapInput.OnVehicleTapped += HandleVehicleTapped;
            tapInput.OnBackPressed += HandleBackPressed;

            _coins.OnCoinsChanged += coins => _hud.SetCoins(coins);
            _save.OnPlayerNameChanged += name => _hud.SetPlayerName(name);

            _hud.OnUndoClicked += HandleUndoClicked;
            _hud.OnHintClicked += HandleHintClicked;
            _hud.OnRestartClicked += HandleRestartClicked;
            _hud.OnSettingsClicked += () =>
            {
                _audio.PlayButton();
                _state = GameState.Paused;
                _settingsPopup.Show(false);
            };
            _hud.OnNameClicked += () =>
            {
                _audio.PlayButton();
                _state = GameState.Paused;
                _settingsPopup.Show(true);
            };
            _hud.OnMenuClicked += () =>
            {
                _audio.PlayButton();
                _state = GameState.Paused;
                _mainMenu.Show();
            };

            _winPopup.OnNextClicked += HandleNextLevelClicked;
            _winPopup.OnDoubleCoinsClicked += HandleDoubleCoinsClicked;
            _losePopup.OnReviveClicked += HandleReviveClicked;
            _losePopup.OnRetryClicked += HandleRestartClicked;

            _settingsPopup.OnCloseClicked += RestorePlayingStateIfIdle;
            _settingsPopup.OnThemeToggled += RefreshCurrentLevelVisuals;
            _mainMenu.OnClosed += RestorePlayingStateIfIdle;
            _mainMenu.OnSkinChanged += RefreshCurrentLevelVisuals;
        }

        public void LoadLevel(int levelId, bool restoreMidLevel = false)
        {
            _winPopup.Hide();
            _losePopup.Hide();
            _settingsPopup.Hide();
            _mainMenu.Hide();

            _currentLevel = LevelLoader.Load(levelId);
            _grid = _currentLevel.ToGridModel();
            _undoStack.Clear();
            _removedIds.Clear();
            _activeExitingCount = 0;

            _maxLives = _remoteConfig.LivesPerLevel > 0 ? _remoteConfig.LivesPerLevel : _currentLevel.lives;
            _lives = _maxLives;
            _combo = 0;
            _lastClearTime = -999f;
            _levelStartTime = Time.realtimeSinceStartup;
            _undosLeft = Constants.DefaultUndoLimitPerLevel;
            _hintsLeft = Constants.DefaultHintLimitPerLevel;

            if (restoreMidLevel &&
                _save.Data.inProgressLevelId == _currentLevel.id &&
                _save.Data.inProgressLives > 0 &&
                _save.Data.inProgressRemovedVehicleIds.Count > 0)
            {
                foreach (int removedId in _save.Data.inProgressRemovedVehicleIds)
                {
                    if (_grid.RemoveVehicle(removedId))
                    {
                        _removedIds.Add(removedId);
                    }
                }
                _lives = Mathf.Clamp(_save.Data.inProgressLives, 1, _maxLives);
            }

            if (_grid.MovableVehicleCount == 0)
            {
                _grid = _currentLevel.ToGridModel();
                _removedIds.Clear();
                _lives = _maxLives;
            }

            spawner.SpawnLevel(_currentLevel, _grid, _skins);
            spawner.FitCameraToGrid(mainCamera, _currentLevel.width, _currentLevel.height);
            _cameraRestPos = mainCamera.transform.position;

            _hud.SetLevel(_currentLevel.id, _currentLevel.isBoss);
            _hud.SetPlayerName(_save.PlayerName);
            _hud.SetLives(_lives, _maxLives);
            _hud.SetCoins(_coins.Balance);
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
            spawner.SpawnLevel(_currentLevel, _grid, _skins);
            UpdateOnboardingHint();
        }

        public GameState State => _state;
        public LevelData CurrentLevel => _currentLevel;
        public int LivesRemaining => _lives;

        public void TriggerVehicleTapForTest(Vehicle vehicle)
        {
            HandleVehicleTapped(vehicle);
        }

        private void HandleVehicleTapped(Vehicle vehicle)
        {
            if (_state != GameState.Playing || vehicle == null || vehicle.IsBlocker)
            {
                return;
            }

            if (!_grid.TryGetVehicle(vehicle.VehicleId, out GridVehicleState state))
            {
                return;
            }

            _audio.PlayTap();
            _hud.ShowOnboardingHand(null);

            if (PathChecker.CanExit(_grid, vehicle.VehicleId, out _, out int exitSteps))
            {
                _grid.RemoveVehicle(vehicle.VehicleId);
                _undoStack.Push(state);
                _removedIds.Add(vehicle.VehicleId);

                float now = Time.realtimeSinceStartup;
                _combo = (now - _lastClearTime <= Constants.ComboWindowSeconds) ? _combo + 1 : 1;
                _lastClearTime = now;

                _audio.PlayExit(_combo);
                if (_combo >= 2)
                {
                    _audio.PlayCombo(_combo);
                    _hud.ShowCombo(_combo);
                }

                TriggerCameraShake(0.06f, 0.08f);
                _save.SaveMidLevelProgress(_currentLevel.id, _lives, _removedIds);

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
                        CheckWinCondition();
                    });

                if (_grid.MovableVehicleCount == 0)
                {
                    _state = GameState.Animating;
                }
            }
            else
            {
                // Blocked path: bump, shake, horn, strong haptic, lose 1 life (G6/G9)
                _combo = 0;
                _audio.PlayBump();
                TriggerCameraShake(0.18f, 0.16f);
                vehicle.PlayBump(spawner.CellSize);

                _lives = Mathf.Max(0, _lives - 1);
                _hud.SetLives(_lives, _maxLives);
                _analytics.LogLifeLost(_currentLevel.id, _lives);
                _save.SaveMidLevelProgress(_currentLevel.id, _lives, _removedIds);

                if (_lives <= 0)
                {
                    _state = GameState.Lost;
                    _audio.PlayLose();
                    _analytics.LogLevelFail(_currentLevel.id, _grid.MovableVehicleCount);
                    bool canRevive = _remoteConfig.RewardedReviveEnabled && _ads.IsRewardedAvailable();
                    if (canRevive)
                    {
                        _analytics.LogReviveOffered(_currentLevel.id);
                    }
                    _losePopup.Show(canRevive);
                }
            }
        }

        private void CheckWinCondition()
        {
            if (_grid.MovableVehicleCount > 0 || _activeExitingCount > 0 || _state == GameState.Won)
            {
                return;
            }

            _state = GameState.Won;
            _save.ClearMidLevelProgress();

            int stars = _lives >= _maxLives ? 3 : (_lives == 2 ? 2 : 1);
            int baseCoins = 15 + (_currentLevel.isBoss ? 25 : 0) + Mathf.Min(15, _combo * 2);
            _lastLevelCoinsEarned = baseCoins;

            _coins.AddCoins(baseCoins);
            _audio.PlayWin();
            _audio.PlayCoin();
            spawner.PlayWinConfetti(_currentLevel.width, _currentLevel.height);

            float duration = Time.realtimeSinceStartup - _levelStartTime;
            _analytics.LogLevelWin(_currentLevel.id, _lives, stars, duration);
            _ads.NotifyLevelWon();

            _save.Data.currentLevel = _currentLevel.id + 1;
            _save.Save();

            _winPopup.Show(stars, baseCoins, _ads.IsRewardedAvailable(), _save.PlayerName);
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
            else
            {
                _ads.ShowRewarded("undo", ApplyUndo);
            }
        }

        private void ApplyUndo()
        {
            if (_undoStack.Count == 0) return;
            GridVehicleState last = _undoStack.Pop();
            if (!_grid.CanPlace(last.Cells)) return;

            _grid.AddVehicle(last);
            _removedIds.Remove(last.Id);
            _audio.PlayUndo();
            _save.SaveMidLevelProgress(_currentLevel.id, _lives, _removedIds);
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
            else
            {
                _ads.ShowRewarded("hint", ShowSolverHint);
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
                _lives = 1;
                _hud.SetLives(_lives, _maxLives);
                _state = GameState.Playing;
                _analytics.LogReviveAccepted(_currentLevel.id);
                _save.SaveMidLevelProgress(_currentLevel.id, _lives, _removedIds);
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
            int nextLevel = _currentLevel != null ? _currentLevel.id + 1 : _save.Data.currentLevel;
            _ads.ShowInterstitial("level_complete", _currentLevel != null ? _currentLevel.id : 1);
            LoadLevel(nextLevel, restoreMidLevel: false);
        }

        private void HandleBackPressed()
        {
            if (_settingsPopup.IsOpen)
            {
                _settingsPopup.Hide();
                RestorePlayingStateIfIdle();
            }
            else if (_mainMenu.IsOpen)
            {
                _mainMenu.Hide();
                RestorePlayingStateIfIdle();
            }
            else if (_state == GameState.Playing)
            {
                _state = GameState.Paused;
                _settingsPopup.Show();
            }
        }

        private void RestorePlayingStateIfIdle()
        {
            if (_state == GameState.Paused)
            {
                _state = GameState.Playing;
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
                _save.SaveMidLevelProgress(_currentLevel.id, _lives, _removedIds);
            }
        }

        private void OnApplicationQuit()
        {
            if (_save != null && _currentLevel != null && _state == GameState.Playing)
            {
                _save.SaveMidLevelProgress(_currentLevel.id, _lives, _removedIds);
            }
        }
    }
}
