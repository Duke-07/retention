# Jam Out — Progress Log

Repo: `https://github.com/Duke-07/retention`
Spec: `Antigravity_Game_Build_Guide.pdf` (Part 2: Jam Puzzle)

## Session 5 (2026-12-18)

### Done
- **Fixed PlayMode runtime & shader stripping bugs (`a76c9cd`):**
  - Added persistent material assets in `Assets/_Game/Resources/Materials/` (`JamOut_BodyMat.mat`, `JamOut_ShadowMat.mat`, `JamOut_ParticleMat.mat`) so shaders are preserved in builds.
  - Stopped `ParticleSystem` before setting `main.duration` in `VehicleSpawner.cs`, reset `_activeExitingCount` cleanly inside `GameManager.RefreshCurrentLevelVisuals()`, and added an `AudioListener` to `Boot.unity`.
- **Colorful toy-arcade visual & UI overhaul (`b23864b`):**
  - Updated `Constants.cs`, `VehicleSkin.cs`, and `Vehicle.cs` with an 8-color candy vehicle palette, glossier material smoothness (`0.58f`), and multi-color toy details (wheels, cyan windshields, headlights/taillights, roof caps, gold arrows, and striped/toy blockers).
  - Enhanced `VehicleSpawner.cs`, `GameManager.cs`, and `JamOutProjectSetup.cs` with a sky-blue camera backdrop, sunny lawn ground plane, cobalt board surround, 4 corner toy trees, colorful exit dust VFX, and 65-particle rainbow win confetti.
  - Restyled `UiBuilderHelper.cs`, `HUD.cs`, `MainMenu.cs`, `WinPopup.cs`, `LosePopup.cs`, and `SettingsPopup.cs` with outlined arcade cards, colorful header banners, and candy-colored buttons while keeping all existing controls and PlayMode paths intact.
- **Zoomify Studios branding, colorful logo art & fun sound upgrade (`fb73594`, `133a37c`, `d922bc3`):**
  - Generated and optimized 512px PNG artwork: app icon (`Assets/_Game/Art/JamOut_Icon.png`), `ZoomifyStudios_Logo.png`, and `JamOut_Logo.png`; wired Android/default icons and Sprite/Crunch compression in `JamOutProjectSetup.cs`.
  - Built an animated `"CREATED BY ZOOMIFY STUDIOS"` boot splash screen in `BootController.cs` with bouncing studio emblem, **Jam Out!** badge, rainbow loading progress bar, and startup chime (`Constants.CompanyName = "Zoomify Studios"`).
  - Upgraded `Tools~/generate_sfx.py` and `AudioHapticsManager.cs` with multi-channel SFX/chimes/BGM: bubbly woodblock `tap.wav`, glossy `button.wav`, turbo `exit.wav`, springy cartoon `bump.wav`, `combo.wav`, `coin.wav`, `undo.wav`, `startup.wav`, marimba fanfare `win.wav`, gentle `lose.wav`, and an 8s cheerful xylophone loop `bgm.wav`.
  - Added rainbow board outer trim segments, bobbing corner toy balloons, gently swaying fluffy sky clouds, color-matched `ExitDustVFX`, rainbow UI header bars, HUD/Win logo badges, and `"Created by Zoomify Studios"` footer in `SettingsPopup.cs`.
- **Rebuilt Android Debug APK:**
  - Ran `JamOutProjectSetup.ApplyAll` (`exit code 0`) and `BuildScript.BuildAndroidApk` (`exit code 0`) in Unity `6000.6.12f1`: **`Builds/JamOut-debug.apk` = `22.51 MB`** (`23,606,559` bytes).

### Verified
- Unity PlayMode test suite (`unity test . --mode PlayMode`): **PASS `5/5`** (`0` failures, `0` skipped, `12.54s`), including `ZoomifyStudiosTitle` splash check and `ZoomifyStudios_Logo` / `JamOut_Logo` / `HudGameLogo` asset checks:
  - `All200Levels_LoadAndSpawnCleanly`
  - `BootToGameScene_LoadsLevel1AndValidMaterials`
  - `Gameplay_BumpUndoClearWinAndNextLevel_WorksEndToEnd`
  - `Gameplay_ZeroLives_OpensLosePopupAndReviveContinues`
  - `Settings_EditPlayerName_AndDailyReward_PersistLocally`
- `JamOutTool --verify-levels`: **PASS** (all unit tests + `200/200` levels solvable; `bossLevels=20`, `levelsWithBlockers=185`).
- Unity `6000.6.12f1` `JamOutProjectSetup.ApplyAll` & `BuildScript.BuildAndroidApk`: **PASS (`Builds/JamOut-debug.apk`, `22.51 MB`)**.

## Session 4 (2026-12-17)

### Done
- **Fixed Unity compilation & Safe Mode errors:**
  - Added `com.unity.modules.particlesystem` (`1.0.0`) and `com.unity.modules.androidjni` (`1.0.0`) to `Packages/manifest.json` (and removed unused `collab-proxy`, `ide.rider`, `vectorgraphics`).
  - Fixed `TouchPhase` ambiguity (`UnityEngine.TouchPhase`) in `Assets/_Game/Scripts/Input/TapInput.cs` and replaced deprecated `FindFirstObjectByType` with `FindAnyObjectByType` in `GameManager.cs`.
  - Set `activeInputHandler` to `1` (Input System Package) in `ProjectSettings/ProjectSettings.asset` (eliminating the Android `"Both"` input warning).
  - Installed missing Unity Android SDK sub-modules (`cmake-3.22.1`, `android-sdk-build-tools-36.0.0`, `android-sdk-platform-tools-37.0.1`, `android-sdk-platforms-36`, `android-sdk-command-line-tools-21.0`) for `6000.6.12f1`.
- **Added 150 more levels (200 total):**
  - Updated `Constants.StarterLevelCount = 200`, `LevelGeneratorEditor`, and `Tools~/JamOutTool`.
  - Generated and verified **`200/200` solvable levels** (`level_001.json` .. `level_200.json`; `bossLevels=20`, `levelsWithBlockers=185`) matching the G8 difficulty curve & breather pacing.
- **Local-only storage & editable player name (no login required):**
  - Added `playerName` (default `"Driver"`, max 16 chars, sanitized) to `SaveData` in `SaveManager.cs`, stored purely locally in `Application.persistentDataPath/jamout_save.json` with zero login/auth gates.
  - Added editable player name `InputField` + `SAVE` button in `SettingsPopup`, clickable name pill on `HUD`, and personalized headers in `MainMenu` and `WinPopup`.
- **Optimal build size & Unity scenes/APK build:**
  - Configured `ManagedStrippingLevel.High`, `stripEngineCode: 1`, `AndroidMinifyRelease: 1`, `ARM64`-only architecture, `Assets/_Game/link.xml`, Vorbis mono audio compression (`8.4 KB` total audio), and `BuildOptions.CompressWithLz4HC`.
  - Ran `JamOut.Editor.JamOutProjectSetup.ApplyAll` in Unity `6000.6.12f1` batchmode (`exit code 0`), generating `Assets/_Game/Scenes/Boot.unity`, `Game.unity`, and `Assets/_Game/Resources/AdConfig.example.asset`.
  - Built **`Builds/JamOut-debug.apk`** via `JamOut.Editor.BuildScript.BuildAndroidApk` (`exit code 0`): **final APK size = `21.66 MB`** (`3.8 MB` total user assets).

### Verified
- `JamOutTool` unit tests + `200/200` level solvability check: **PASS**
- Unity `6000.6.12f1` batchmode `JamOutProjectSetup.ApplyAll`: **PASS (0 errors)**
- Unity `6000.6.12f1` batchmode `BuildScript.BuildAndroidApk`: **PASS (`Builds/JamOut-debug.apk`, `21.66 MB`)**

### Next
1. Install and playtest `Builds/JamOut-debug.apk` on an Android phone via `adb install -r Builds/JamOut-debug.apk`.
2. Proceed to **Prompt 5 / G11** when ready to wire live Firebase & AppLovin MAX keys (optional later—game is fully playable offline with local storage and no login).

### Human Tasks
- *(Device testing)*: Connect an Android phone with USB debugging enabled and run `adb install -r Builds/JamOut-debug.apk` (or let me install it when connected).
- *(Optional, later for live monetization)*: Firebase (`google-services.json`), AppLovin MAX SDK key & ad unit IDs, Google Play Console ($25).
