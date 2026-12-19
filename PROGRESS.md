# Turbo Jam (formerly Jam Out) — Progress Log

Repo: `https://github.com/Duke-07/retention`
Spec: `Antigravity_Game_Build_Guide.pdf` (Part 2: Jam Puzzle) + Premium 3D Indian Parking Puzzle Upgrade (`A Game by Zoomify Studios`)

## Session 7 (2026-12-19)

### Done
- **Premium 3D Indian Parking Facility & Surrounding City (`d0e4167`):**
  - Replaced checkerboard tiles with a realistic **elevated diagonal 3D/isometric parking lot** (`49°, -18°` camera with smooth `0.42s` intro glide) featuring procedural concrete & hex-paver lot textures, crisp white/yellow parking bay markings, directional floor arrows, striped yellow/black curb bumpers, raised red/white toll boom gates, 4-lane charcoal asphalt perimeter roads with double yellow lines/crosswalks/chevrons, raised sidewalk city blocks, multi-story window-lit buildings, lush trees, street lamps, and harbor shipping crates/boats.
- **12 Detailed Original Indian 3D Vehicle Models (`Vehicle.cs`, `MainMenu.cs`):**
  - Implemented 12 distinct glossy 3D models (zero unauthorized logos): *Thar 4x4, Fortuner SUV, Scorpio SUV, XUV700 SUV, Nexon Compact, Swift Hatch, Creta SUV, Luxury Sedan, Indian Truck (decorated highway crown & painted cargo box), Indian Tractor (oversized rear wheels, exhaust chimney, canopy), Pickup Truck (open slatted cargo bed), and Sports Car (twin racing stripes)*.
  - Upgraded static blockers to molded red highway plastic barriers (or street cow in Street theme) and expanded the live 3D rotating Garage showroom to all **12/12** categories.
- **Move Counter Fix, Tap+Drag Controls & Coin Economy (`GameManager.cs`, `TapInput.cs`, `LevelDifficulty.cs`):**
  - Fixed the wrong-move bug: every movement attempt (both valid exits and wrong/blocked bumps) now deducts **1 move**, with an anti-double-count guard (`120ms`, reset immediately on `Undo`/`LoadLevel`), failing cleanly with `"OUT OF MOVES!"` at 0 moves.
  - Added Coin-based purchasing for **Hints (`25c`)** and **Undos (`20c`)** when free charges run out, removed real-money UI clutter from Garage/Settings, and calibrated fairer move buffers across all 200 levels.
- **Zoomify Studios Pop-Out Badge, Unmodified Logo & 3D UI Kit (`BootController.cs`, `ProceduralUiArt.cs`, `UiBuilderHelper.cs`, `HUD.cs`, `HomeScreen.cs`, `WinPopup.cs`, `SettingsPopup.cs`):**
  - Built `"A Game by Zoomify Studios"` as a 3D gold-trimmed pop-out **UI text badge** (zero studio logo image, zero Unity branding) transitioning smoothly into the **original-color `TurboJam_Logo`** (`Color.white`, zero tint/filter) over a rotating sunburst glow.
  - Added tactile extruded 3D buttons/pills/circular icon buttons (Pause, Settings), bespoke **3D metallic golden coin sprite** with star crest, flying coin-collect burst animation, and floating `"WOW!"`/`"NICE!"` exit pop badges.

### Verified
- Unity PlayMode suite (`unity test . --mode PlayMode`): **PASS `5/5`** (`0` failures, `0` skipped, `23.32s`):
  - `FirstLaunchFlow_StudioBadge_LogoColors_Welcome_Profile_And_Settings`
  - `ParkingEnvironment_12IndianVehicles_Garage_And_PauseFlow`
  - `Gameplay_WrongMoveDeducts_UndoRefunds_CoinHint_WinStars_And_NextLevel`
  - `Gameplay_OutOfMoves_And_OutOfTime_TriggerLosePopup`
  - `All200Levels_VerifySolvableBalancedLimitsAnd4Worlds`
- Android APK Build (`BuildScript.BuildAndroidApk`): **PASS (`22.46 MB` / `23,549,099` bytes; `com.zoomifystudios.turbojam`, `Turbo Jam`, `minSdkVersion='26'`, valid `apksigner` cert)**.
- Auto-saved & SHA-256 verified on both Desktops (`5E06AD8C11CA5EA43C6C77B719BB9DFCC759D5B6C97FADC2FFC4C81415F3EA3A`):
  - `C:\Users\aarya\OneDrive\Desktop\TurboJam.apk`
  - `C:\Users\aarya\Desktop\TurboJam.apk`

## Session 6 (2026-12-19)

### Done
- **Complete Rebrand & Studio Intro (`b0a4b9f`, `ae7755e`, `a35ead7`):**
  - Renamed game to **`Turbo Jam`** (`com.zoomifystudios.turbojam`, `Zoomify Studios`).
  - Generated 3D glossy logo [TurboJam_Logo.png](file:///d:/hyper%20casual%20game/Assets/_Game/Resources/Art/TurboJam_Logo.png) & diorama icon [TurboJam_Icon.png](file:///d:/hyper%20casual%20game/Assets/_Game/Art/TurboJam_Icon.png); removed all Zoomify Studios image assets per requirement.
  - Built text-only cinematic **"Created by Zoomify Studios"** intro (`BootController.cs`) with gradient sky lighting, bokeh glow orbs, and smooth crossfade into the **Turbo Jam** 3D logo screen.
- **First-Launch Onboarding, Top-Left Driver Profile, & Separate Settings:**
  - Added `"Welcome, Driver!"` (`WelcomeScreen.cs`) on first launch with avatar badge picker, player name input, and `"START GAME"` CTA, saved locally in `turbojam_save.json` (skipped cleanly on subsequent launches).
  - Separated **Top-Left Driver Profile** (`DriverProfilePopup.cs`: avatar picker, name editor, computed Driver Level/rank progress, Total Stars, Completed Levels, Progress %, Coins) from **Settings** (`SettingsPopup.cs`: independent Sound FX ON/OFF, Music ON/OFF, Haptics ON/OFF, Graphics Quality HIGH/MEDIUM/LOW, in-app Privacy Policy dialog, Restore Purchases feedback, and Two-Step Reset Progress confirmation).
- **Modern Glossy UI, Main Menu Hub, Progression Path & Pause:**
  - Created `ProceduralUiArt.cs` (9-sliced glossy rounded cards, vertical gradients, soft radial glows, and custom vector icons replacing plain squares/emojis) and `ButtonBounce.cs`.
  - Built `HomeScreen.cs` (hero Play card, Levels, Cars & Skins Garage, Daily Gift), `LevelSelectScreen.cs` (4 World tabs, winding path, locked padlocks, 3-star indicators, boss markers), and `PausePopup.cs` (timer freeze, Resume, Retry, Level Select, Main Menu).
- **Difficulty-Balanced Countdown Timer, Move Limit & Animated 3-Star Victory:**
  - Added `LevelDifficulty.cs` calibrating Easy / Medium / Hard / Expert move limits and timer durations from actual `LevelSolver` complexity across all 200 levels (every level guarantees `MaxMoves >= MinRequiredMoves + 1` and `TimeLimitSeconds >= 35s`).
  - Redesigned `HUD.cs` (Top-Left Driver Profile, Coin icon badge, Pause, Settings, Level+Difficulty, Timer with 10s warning flash, Remaining Moves counter) and `WinPopup.cs` / `LosePopup.cs` (animated 1-by-1 star awards with rising `star.wav` chimes, Time/Moves stats, Home/Next, and Time's Up vs Out of Moves lose messaging).
- **10 Real-World 3D Car Categories, 4 Themed Diorama Worlds & 3D Garage Showcase:**
  - Built 10 unique compound 3D toy vehicle models in `Vehicle.cs`: *Sports Car, Supercar, SUV, Pickup Truck, Hatchback, Sedan, Racing Car, Electric Car, Classic Car, Luxury Car* plus `MainMenu.cs` live 3D rotating category turntable (`RenderTexture`) and progression-unlocked rare/epic/legendary skins.
  - Upgraded `VehicleSpawner.cs` + `ProceduralWorldTextures.cs` with bevelled 3D paver tiles, soft radial contact shadows, and 4 themed worlds: *Sunny Suburbs*, *Candy Harbor*, *Twilight City*, and *Royal Grand Prix*.
  - Added `star.wav` & `unlock.wav` (`13` total clips) and independent Sound FX / Music controls in `AudioHapticsManager.cs`.

### Verified
- Unity PlayMode test suite (`unity test . --mode PlayMode`): **PASS `5/5`** (`0` failures, `0` skipped, `21.20s`):
  - `FirstLaunchFlow_StudioText_Welcome_Home_Profile_And_Settings_Separate`
  - `LevelSelect_Pause_And_3DGarageShowcase_WorkEndToEnd`
  - `Gameplay_Timer_Moves_Bump_Undo_WinStars_And_NextLevel`
  - `Gameplay_TimerExpires_OpensLosePopupAndReviveContinues`
  - `All200Levels_VerifySolvableBalancedLimitsAnd4Worlds`
- `JamOutTool --verify-levels`: **PASS** (`200/200` levels solvable + unit tests).
- Android APK Build (`JamOut.Editor.BuildScript.BuildAndroidApk`): **PASS (`Builds/JamOut-debug.apk` = `22.44 MB` / `23,530,383` bytes; `package='com.zoomifystudios.turbojam'`, `label='Turbo Jam'`, `minSdkVersion='26'`, valid `apksigner` cert)**.
- Saved copy to Desktop: `C:\Users\aarya\OneDrive\Desktop\TurboJam.apk`.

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
