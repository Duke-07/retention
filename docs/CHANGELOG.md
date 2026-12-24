# Turbo Jam — Changelog

All notable milestones for **Turbo Jam** (`com.zoomifystudios.turbojam`, *A Game by Zoomify Studios*).

## [2026-12-19] Indian Parking Lot Upgrade & Move-Counter Fix
- **`d0e4167`** Upgraded the game board into an elevated diagonal 3D/isometric Indian parking facility surrounded by perimeter roads, toll boom gates, sidewalks, multi-story buildings, trees, street lamps, and harbor props.
- **`d0e4167`** Expanded vehicle roster to **12 original Indian 3D models** (Thar 4x4, Fortuner SUV, Scorpio SUV, XUV700 SUV, Nexon Compact, Swift Hatch, Creta SUV, Luxury Sedan, Indian Truck, Indian Tractor, Pickup Truck, Sports Car) and molded highway barriers.
- **`d0e4167`** Fixed wrong-move deduction so every movement attempt (valid exit or blocked bump) consumes 1 move, with a `120ms` anti-double-count guard reset on `Undo` and `LoadLevel`.
- **`d0e4167`** Added coin purchases for Hints (`25c`) and Undos (`20c`), 3D metallic golden coin sprites, tactile extruded 3D buttons, floating exit callouts, and the pop-out UI text badge **`A Game by Zoomify Studios`** transitioning into unmodified `TurboJam_Logo.png`.
- **`2d2fd6e`** Logged `5/5` PlayMode test pass (`23.32s`) and verified `22.46 MB` (`23,549,099` bytes) Android APK copied to both Desktop folders.

## [2026-12-19] Turbo Jam Complete 3D Redesign
- **`b0a4b9f`** Replaced branding art with `TurboJam_Icon.png` and `TurboJam_Logo.png`; removed legacy studio image assets.
- **`ae7755e`** Added `star.wav` and `unlock.wav` audio cues (`13` total `.wav` clips).
- **`a35ead7`** Rebranded to **Turbo Jam** (`com.zoomifystudios.turbojam`), added `"Welcome, Driver!"` onboarding, separated top-left **Driver Profile** from **Settings**, added `LevelDifficulty` timer/move limits across 200 levels, 4 diorama worlds, winding Level Select path, Pause popup, 3-star celebrations, and 3D rotating Garage showroom.
- **`84f55c2`** Updated `BuildScript.BuildAndroidApk` to auto-copy `TurboJam.apk` to Desktop after every build.
- **`0619ffc`** Documented `5/5` PlayMode verification and `22.44 MB` APK build.

## [2026-12-18] Colorful Arcade Visuals, Audio & PlayMode Suite
- **`9627158`, `87f3db4`, `ca8a2a6`, `a76c9cd`** Added PlayMode integration tests, persistent URP material assets (`JamOut_BodyMat.mat`, `JamOut_ShadowMat.mat`, `JamOut_ParticleMat.mat`), `Boot` `AudioListener`, and `ParticleSystem` stop-before-duration fix.
- **`b23864b`, `ce9357e`, `a11c78d`** Introduced colorful 8-tone toy-arcade vehicle palette, sunny backdrop, sky clouds, and synced `AndroidMinSdkVersion: 26`.
- **`fb73594`, `133a37c`, `d922bc3`, `b14bd21`** Added bouncy kids-arcade SFX, combo/coin/undo/startup chimes, cheerful 8s `bgm.wav` xylophone loop, rainbow board trim, and initial Zoomify Studios boot splash.

## [2026-12-17] Core Unity 6 Setup, 200 Levels & Local Profile
- **`2aba0b6`, `61f07c0`, `29e521f`, `3f0c0e0`, `6083b9a`** Resolved Unity `6000.6.12f1` compilation/modules setup, generated 200 verified-solvable levels, added local-only editable player name (zero login), switched to single Input System handler on Android API 36, and produced the first `21.66 MB` APK.

## Initial Foundation
- **`6c8a1cc`, `96fb259`, `f0702c0`, `06ab1ad`, `2f4c65c`, `5c369ba`** Initialized repository ignore/LFS rules, design docs, Unity 6 URP packages, core grid/solver gameplay, starter 50 levels, and build scripts.
