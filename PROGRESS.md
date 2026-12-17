# Jam Out — Progress Log

Repo: `https://github.com/Duke-07/retention`
Spec: `Antigravity_Game_Build_Guide.pdf` (Part 2: Jam Puzzle)

## Session 3 (2026-12-17)

### Done
- Built the complete **Jam Out** C# codebase under `Assets/_Game/Scripts/` and `Assets/_Game/Editor/` per `G5`–`G12`:
  - **Core:** `Constants`, `GameState`, `ServiceLocator`, `BootController`, `GameManager` (tap handling, lives, combo multiplier & timer, undo stack, solver-powered hint, revive, 2x coins, mid-level save/restore, back-button & pause handling).
  - **Grid & Pathing:** `Direction`, `Cell`, `GridModel`, `PathChecker` (exact exit ray check + static blocker support).
  - **Levels:** `LevelData` (self-contained JSON parser/serializer matching G7 schema), `LevelSolver` (greedy peeling solvability + `vehicleCount`, `dependencyDepth`, `initialFreeMoves`, `trapCount`), `LevelGenerator` (G8 difficulty curve + boss levels every 10th + 2 easy breather levels after each boss), `LevelLoader`.
  - **Vehicles & Input:** `VehicleSkin` (GPU-instanced shared URP/Standard material + `MaterialPropertyBlock` + Skin A Indian street traffic vs Skin B Classic), `Vehicle` (low-poly multi-primitive meshes + blob shadow, tap pop, ease-in exit, bump + bounce + red flash), `VehicleSpawner` (pooled vehicles & dust VFX, confetti, auto-fit 55° orthographic camera), `TapInput` (supports both Input System and Legacy Input).
  - **UI & Meta:** `UiBuilderHelper`, `HUD` (level top-center, lives top-left, settings top-right, thumb-reachable bottom bar, combo text, Level 1 animated pointing-hand), `WinPopup`, `LosePopup`, `SettingsPopup`, `MainMenu` (10 unlockable skins + 7-day daily reward streak), `CoinsManager`, `SkinManager`, `DailyReward`.
  - **Services (G11-ready):** `SaveManager`, `RemoteConfigManager`, `AnalyticsManager`, `ConsentManager`, `AdConfig`, `AdManager` (interstitial gate/frequency/cooldown, no interstitial after rewarded ad, offline safety, no double-grant), `IapManager`, `AudioHapticsManager`.
  - **Editor (`G12` / Prompt 3):** `BuildScript` (`BuildAndroidApk`, `BuildAndroidAab` via env vars), `LevelGeneratorEditor` (`Regenerate 50 Levels`, `Verify All Levels`), `JamOutProjectSetup` (`ApplyAll` to configure G4 settings and create `Boot.unity`, `Game.unity`, and `AdConfig.example.asset`).
- Generated and verified **50 solvable starter levels** (`Assets/_Game/Resources/Levels/level_001.json` .. `level_050.json`) via `Tools~/JamOutTool`.
- Synthesized **6 original CC0 WAV SFX** (`tap.wav`, `exit.wav`, `bump.wav`, `win.wav`, `lose.wav`, `button.wav`) via `Tools~/generate_sfx.py` and documented them in `docs/ASSETS.md`.
- Added Unity `6000.6.12f1` URP 3D `Packages/` (`manifest.json`, `packages-lock.json`), `ProjectSettings/` (including `ProjectVersion.txt`, Force Text, Visible Meta Files, `com.nimbic.jamout`, IL2CPP ARM64, Min API 24, Target API 35, Portrait, 60 FPS), and `Assets/Settings/` (URP mobile quality with shadows disabled).
- Verified all C# code:
  - `Tools~/JamOutTool` unit tests + `50/50` level JSON verification passed.
  - `Tools~/UnityCompileCheck` compiled all runtime & Editor scripts against Unity `6000.6.12f1` assemblies (`UnityEngine*.dll`, `UnityEditor*.dll`, `UnityEngine.UI.dll`, `Unity.InputSystem.dll`) across Editor, Android+InputSystem, and Android+LegacyInput with **0 errors, 0 warnings**.

### Blocked
- **Unity scenes (`Boot.unity`, `Game.unity`), `ProjectSettings/`, `Packages/`, and Android APK build** cannot execute yet because `Unity.Licensing.Client.exe --showEntitlements` still returns `No licenses were found.` and `Unity.exe` exits with code `198`.

### Next
1. Once the Unity Personal license is activated:
   - Seed `Packages/` and `ProjectSettings/` from a temp Unity `6000.6.12f1` project, open `.` in batchmode, and run `JamOut.Editor.JamOutProjectSetup.ApplyAll` to apply G4 settings and generate `Boot.unity`, `Game.unity`, and `AdConfig.example.asset`.
   - Run `JamOut.Editor.BuildScript.BuildAndroidApk` to produce `Builds/JamOut-debug.apk` and test on device via `adb install -r Builds/JamOut-debug.apk`.
2. Proceed to **Prompt 5 (G11)**: wire real Firebase SDK (Analytics, Crashlytics, Remote Config), Google UMP/ATT consent, and AppLovin MAX SDK once accounts/keys are provided.

### Human Tasks
1. **Unity Personal License (Required Now to build scenes & APK):**
   - Open **Unity Hub** from Start Menu -> sign in with Unity ID -> **Settings → Licenses → Add → Get a free personal license**.
   - If `6000.6.12f1` isn't listed, click **Locate** -> `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe`.
2. **GitHub CLI Auth (Recommended):**
   - Run `gh auth login` (fine-grained token scoped to game repos).
3. *(Later — Prompt 5/7)*: Firebase project (`google-services.json`), AppLovin MAX SDK key + ad unit IDs, Google Play Console ($25), Apple Developer ($99/yr), Meta/TikTok Ads.

---

## Session 1–2 Summary (2026-12-07 to 2026-12-13)
- Connected `d:\hyper casual game` to `https://github.com/Duke-07/retention` (`main`).
- Audited & installed G2 tooling (`git 2.56.1`, `gh 2.106.1`, `git-lfs 3.8.1`, `node v24.17.0`, `python 3.14.6`, `dotnet 10.0.400`, `VS Code 1.133.0`, `adb 37.0.1`, `scrcpy 5.0.1`, `ImageMagick 7.1.2-37`, `ffmpeg 9.1`, `Unity Hub 4.0.3`, `Unity CLI 1.3.0`, `Unity 6000.6.12f1` + Android SDK/NDK/OpenJDK).
- Created `.gitignore`, `.gitattributes`, `.env.example`, `docs/GDD.md`, `docs/TEST_LOG.md`, `docs/ASSETS.md`, `README.md`.
