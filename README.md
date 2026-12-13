# Jam Out

Tap-to-clear hybrid-casual traffic jam puzzle built with **Unity 6 LTS (`6000.6.12f1`)**, URP 3D, AppLovin MAX mediation, and Firebase Analytics/Crashlytics/Remote Config.

## Project Spec & Docs
- Design Doc: [docs/GDD.md](docs/GDD.md)
- Market Test Log: [docs/TEST_LOG.md](docs/TEST_LOG.md)
- Asset Licenses: [docs/ASSETS.md](docs/ASSETS.md)
- Session Progress & Human Tasks: [PROGRESS.md](PROGRESS.md)

## Target Structure (`G5`)
- `Assets/_Game/Scripts/` — `Core/`, `Grid/`, `Vehicles/`, `Levels/`, `Input/`, `UI/`, `Meta/`, `Services/`
- `Assets/_Game/Scenes/` — `Boot.unity`, `Game.unity`
- `Assets/_Game/Resources/Levels/` — `level_001.json` ...
- `Assets/_Game/Prefabs/`, `Art/`, `Audio/`, `VFX/`

## Build Commands (Once Unity Project Is Initialized)
```powershell
"C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath . -executeMethod BuildScript.BuildAndroidApk -logFile build.log
```
