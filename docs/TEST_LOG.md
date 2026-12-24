# Turbo Jam — Market & Build Test Log

## Success Thresholds (G14)
| Metric | Keep Going / Scale | Kill |
| :--- | :--- | :--- |
| CPI | Under `$0.40` | Over `$0.80` |
| Day-1 Retention | `35%` or more | Under `25%` |
| Day-7 Retention | `10%` or more | — |
| Session Length | `4 min` or more | Under `2 min` |
| Ad Impressions / User / Day | `8` or more (`6+` Phase D) | Under `3` |

## Automated Build & PlayMode Verification

### Session 7 — Indian Parking Lot Upgrade (`2026-12-19`)
- **Unity PlayMode Test Suite (`Logs/test-results.xml`, `2026-12-19 05:55:42Z`):** **PASS `5/5`** (`0` failed, `0` skipped, total `23.32s`).
  | Test Case | Result | Duration |
  | :--- | :--- | :--- |
  | `All200Levels_VerifySolvableBalancedLimitsAnd4Worlds` | PASS | `4.01s` |
  | `FirstLaunchFlow_StudioBadge_LogoColors_Welcome_Profile_And_Settings` | PASS | `3.53s` |
  | `Gameplay_OutOfMoves_And_OutOfTime_TriggerLosePopup` | PASS | `6.03s` |
  | `Gameplay_WrongMoveDeducts_UndoRefunds_CoinHint_WinStars_And_NextLevel` | PASS | `5.51s` |
  | `ParkingEnvironment_12IndianVehicles_Garage_And_PauseFlow` | PASS | `4.20s` |
- **Android APK (`BuildScript.BuildAndroidApk`, commit `d0e4167`):**
  - Package / Label: `com.zoomifystudios.turbojam` / `Turbo Jam` (`minSdkVersion='26'`, valid debug `apksigner` cert)
  - Size: `22.46 MB` (`23,549,099` bytes)
  - SHA-256: `5E06AD8C11CA5EA43C6C77B719BB9DFCC759D5B6C97FADC2FFC4C81415F3EA3A`
  - Auto-copied to Desktop (`C:\Users\aarya\OneDrive\Desktop\TurboJam.apk` and `C:\Users\aarya\Desktop\TurboJam.apk`).

## Market / CPI Test Runs

*(No CPI / live store test runs recorded yet.)*

| Date | Build / Version | Skin | Creative | Spend | CPI | D1 Ret | D7 Ret | Avg Session | Ad Impr / User | Notes / Decision |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| — | — | — | — | — | — | — | — | — | — | — |
