# Jam Out — Progress Log

Repo: `https://github.com/Duke-07/retention`
Spec: `Antigravity_Game_Build_Guide.pdf` (Part 2: Jam Puzzle)

## Session 1–2 (2026-12-07 to 2026-12-13)

### Done
- Connected local workspace `d:\hyper casual game` to `https://github.com/Duke-07/retention` (`main` tracking `origin/main`).
- Audited machine environment (G2, OS: Windows 11 `10.0.26300`) and installed missing tools:
  - `git`: `git version 2.56.1.windows.2`
  - `gh`: `gh version 2.106.1 (2026-12-04)`
  - `git-lfs`: `git-lfs/3.8.1`
  - `node`: `v24.17.0`
  - `python`: `Python 3.14.6`
  - `dotnet`: `10.0.400`
  - `VS Code`: `1.133.0`
  - `adb`: `Android Debug Bridge version 1.0.41` (`Version 37.0.0-14910828`, at `C:\Users\aarya\AppData\Local\Android\Sdk\platform-tools\adb.exe`)
  - `scrcpy`: `5.0.1`
  - `magick`: `ImageMagick 7.1.2-37 Q16-HDRI x64` (at `C:\Users\aarya\AppData\Local\Programs\ImageMagick\magick.exe`)
  - `ffmpeg`: `ffmpeg version 9.1-full_build-www.gyan.dev`
  - `Unity Hub`: `4.0.3.65535` (`unityhub.exe`, WindowsApps MSIX)
  - `Unity CLI`: `1.3.0` (`%LOCALAPPDATA%\Unity\bin\unity.exe`)
  - `Unity Editor`: `6000.6.12f1` (`x86_64`) at `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe` with modules:
    - `Android Build Support` (`android`)
    - `Android SDK & NDK Tools` (`android-sdk-ndk-tools`, `android-ndk-r27c`)
    - `OpenJDK` (`17.0.21.1+2`)
  - *Not installed (optional)*: `Google.AndroidStudio` (timed out earlier; Android SDK + NDK + `adb` and Unity's Android SDK/NDK/OpenJDK are already installed).
- Initialized local Git LFS hooks (`git lfs install --local`).
- Created `.gitignore`, `.gitattributes`, `.env.example`, and `PROGRESS.md` per G4.
- Tested Unity project creation (`Unity.exe -batchmode -nographics -quit -createProject . -logFile create.log`); exited with code `198` (`No valid Unity Editor license found. Please activate your license.`).
- Created project documentation: `docs/GDD.md`, `docs/TEST_LOG.md`, `docs/ASSETS.md`, and `README.md`.

### Blocked
- Unity project creation and G4 settings require an activated Unity Personal license on this machine (`create.log` returned exit code `198`: `No valid Unity Editor license found`).

### Next
1. Once the Human Tasks below are done, run `Unity.exe -batchmode -nographics -quit -createProject . -logFile create.log`, configure URP 3D + G4 ProjectSettings (Force Text, Visible Meta Files, package name, IL2CPP ARM64, API levels, Portrait, 60 FPS, URP mobile quality), and commit `chore: init Unity project`.
2. Proceed to Prompt 2 (G5 & G6: core gameplay — `Boot` & `Game` scenes, grid, vehicles, tap input, path check, bump/exit animations, lives, win/lose flow, HUD, debug APK).

### Human Tasks
1. **Unity Hub Sign-In & License Activation (Required Now):**
   - Open **Unity Hub** from the Start Menu (`unityhub.exe`).
   - Sign in with your Unity ID and activate a free **Personal** license (Settings -> Licenses -> Add -> Get a free personal license).
   - If Unity Hub does not auto-detect `6000.6.12f1`, click *Locate* and point it to `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe`.
2. **GitHub CLI Auth (Recommended Now):**
   - Run `gh auth login` in a terminal and authenticate with a fine-grained token scoped to your game repos.
3. **Optional — Android Studio:**
   - Tell me if you still want `Google.AndroidStudio` installed (not strictly needed since `adb` and Unity's Android SDK/NDK/OpenJDK are already installed).
4. **Later Phases (Prompt 5 / Prompt 7 / G3):**
   - Firebase project + `google-services.json` (Android) / `GoogleService-Info.plist` (iOS)
   - AppLovin MAX account + SDK key + Android/iOS ad unit IDs
   - Google Play Console ($25 one-time) and Apple Developer Program ($99/year, requires Mac for iOS builds)
   - Meta Ads / TikTok Ads accounts for CPI test
