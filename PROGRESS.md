# Jam Out — Progress Log

Repo: `https://github.com/Duke-07/retention`
Spec: `Antigravity_Game_Build_Guide.pdf` (Part 2: Jam Puzzle)

## Session 1 (2026-12-07)

### Done
- Connected local workspace `d:\hyper casual game` to `https://github.com/Duke-07/retention` (`main` tracking `origin/main`).
- Audited machine environment (G2):
  - **OS:** Windows 10.0.26300 (Windows 11)
  - **Installed:**
    - `git`: `git version 2.56.1.windows.2`
    - `git-lfs`: `git-lfs/3.8.1`
    - `node`: `v24.17.0`
    - `python`: `Python 3.14.6`
    - `dotnet`: `10.0.400`
    - `VS Code`: `1.133.0`
    - `adb`: Android Debug Bridge `1.0.41` (`37.0.0-14910828`) at `C:\Users\aarya\AppData\Local\Android\Sdk\platform-tools\adb.exe` (Android SDK, `build-tools`, `cmdline-tools`, `ndk`, `platforms` present at `C:\Users\aarya\AppData\Local\Android\Sdk`)
    - `winget`: `v1.30.310` at `C:\Users\aarya\AppData\Local\Microsoft\WindowsApps\winget.exe`
  - **Missing / Incomplete:**
    - `gh` (GitHub CLI) — missing
    - `Unity Hub` — previously at `D:\Unity\Unity Hub\Unity Hub.exe`, no longer present
    - `Unity 6 LTS` — `C:\Program Files\Unity\Hub\Editor\6000.4.1f1` only contains `metadata.hub.json` and `modules.json` (`Unity.exe` is not installed)
    - `Android Studio` — not found (note: Android SDK + NDK + `adb` already exist under `C:\Users\aarya\AppData\Local\Android\Sdk`)
    - `scrcpy` — missing
    - `ImageMagick` — missing
    - `FFmpeg` — missing
- Initialized local Git LFS hooks (`git lfs install --local`).
- Created `.gitignore`, `.gitattributes`, `.env.example`, and `PROGRESS.md` per G4.

### Blocked
- Unity project creation (`G4`) is blocked until **Unity Hub** and **Unity 6 LTS** (with Android Build Support: SDK, NDK, OpenJDK) are installed and a Unity Personal license is activated.
- Awaiting confirmation to run `winget install` for the missing tools (per Rule 2 / G2: list exact commands and reasons before installing).

### Next
1. Install missing tools via `winget` (`GitHub.cli`, `Unity.UnityHub`, `Genymobile.scrcpy`, `ImageMagick.ImageMagick`, `Gyan.FFmpeg`; optionally `Google.AndroidStudio` if desired).
2. Complete Unity Hub sign-in / Personal license activation (Human Task) and install Unity 6 LTS + Android modules.
3. Create the Unity 3D URP project at repo root (`d:\hyper casual game`), apply G4 project settings, and commit `chore: init Unity project`.

### Human Tasks
- **Confirm software installs** (or install manually) for missing G2 tools.
- **Unity ID & License:** Open Unity Hub once installed, sign in, and activate a free **Personal** license (G2/G3).
- **GitHub CLI auth:** Run `gh auth login` (fine-grained token scoped to game repos) once `gh` is installed (G3).
- *(Later phases)*: Firebase account & `google-services.json` (G11), AppLovin MAX account & ad unit IDs (G11), Google Play Console ($25) & Apple Developer ($99/yr) accounts (G3/G15).
