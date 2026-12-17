# Jam Out — Progress Log

Repo: `https://github.com/Duke-07/retention`
Spec: `Antigravity_Game_Build_Guide.pdf` (Part 2: Jam Puzzle)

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
