# Golden Heart full-game Android candidate

14 November 2026. The full interactive game was rebuilt from the current
`Unity/Assets/HeartOfTheRain` source in an isolated Unity 6 Android workspace on
E:. The signed candidate is `Release/RuStore/Builds/GoldenHeart_0.9.162_329.apk`
(`com.heartoftherain.game`, version `0.9.162`, code `329`, SHA-256
`705B15E9C011331702FA7FB8BB316F31E9732E589EA5ABD4D170D851F363B836`).
It is a candidate, not a RuStore submission.
The Unity source Player Settings now carry the same version name and Android
version code, so a later project build cannot silently reuse code 297.

## Startup defect and correction

The first full build, code 320, held indefinitely on the native splash on both
LDPlayer and the realme. It reached the managed `BeforeSplashScreen` hook but
never reached `BeforeSceneLoad`; Unity's asset reader was busy. Code 321 was a
signed restore of the previous source and opened normally with saved progress
intact on both devices. Isolated signed builds established that the new loading
background alone works (324), the English logo plus background works (325), and
binding both language logos stalls (326 and 327). The Russian logo alone plus
the new background works (328). Re-encoding the Russian PNG with identical
decoded pixels did not make the two-logo binding work. Neither logo GUID is
duplicated among the project's `.meta` files.

The release launch scene now binds only the Russian mark. `LaunchPage` uses it
as the title for this RuStore build, including on English-language devices.
`LaunchSetup.Configure` recreates the same single-logo binding. The English
source logo remains available for a later safe localized loading solution. The
Russian PNG was losslessly re-encoded; decoded RGBA pixel SHA-256 is unchanged
(`A28CA0373A49E1685C19B519AC05A4160731F68EE67C9FA313A87FAC4EC419B7`).

## Checks

- The isolated Unity 6 narrative/asset review passed 1,805 checks. The clean
  Android build completed with zero errors and warnings, production environment,
  purchases enabled, non-development flag, published signing certificate, and
  verified APK signature/package/version. Receipt:
  `Verification/Evidence/GoldenHeart/Release329/Native.json`.
- LDPlayer installed code 329 over its saved game. A clean startup recording
  shows the supplied loading background and sharp Russian mark, followed by
  Home without a startup exception. Evidence:
  `Verification/Evidence/GoldenHeart/Release329/LDPlayer_StartupClean.mp4` and
  `StartupClean_4.0s.png`.
- LDPlayer captures show the full-width Chapter 1 Home painting, Journey with
  Chapters 1 and 2, the new Chapter 1 story text, Level 8 pre-level card,
  9-column gameplay board, Settings, and End Level confirmation. No Unity
  exception or error was reported during these routes. Captures are in
  `Verification/Evidence/GoldenHeart/Release329/`.
- Realme RMX3938 installed code 329 in place. It started twice, including a
  recorded cold launch with the Russian logo and new background. Home retained
  Level 17, 85.8K coins and five lives; Journey, Chapter 1 story and the Level
  17 pre-level card opened. No Unity exception or error was observed in filtered
  device logs. `Realme_Startup.mp4`, `Realme_Startup_4.0s.png`, `Realme_Home.png`,
  `Realme_Journey.png`, `Realme_Story.png` and `Realme_PreLevel17.png` provide
  physical-device evidence. The static `com.goldenheart.homepreview` fixture
  was removed after the full app was verified; the game package remains.

The production billing and ad configuration is inherited from the previously
signed direct-live build. This pass did not submit a payment, claim an ad reward,
complete every level, or test a live backend transaction. The English logo is
not selected on this RuStore candidate. The physical-device check covers the
launch and page routes above, not all 50 levels or live payment/ad settlement.
Automatic approval review blocked deletion of eight superseded diagnostic APKs
from the E: build workspace (reason: "blocked by policy"); they remain outside
the release path and can be deleted by the owner after review.
