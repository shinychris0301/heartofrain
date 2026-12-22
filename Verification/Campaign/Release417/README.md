# First-move playback preparation

The earlier gameplay update synchronized the swap cue, power-up clocks, tile fragments, obstacle reactions, and refill. Build 417 addresses the remaining first-move planner delay measured on Android. [Gameplay changes and campaign verification](../Release416/README.md) · [Measured Match Villains events](../../Evidence/GameplayFlow20261206/Reference/BenchmarkIntervals.csv)

In the recorded build 416 Level 202 Rocket + Bomb case, Unity measured a 900 ms handoff after the swap and 776 ms waiting for the background job. A fresh run without screen recording measured a 194 ms handoff and 170 ms worker wait. Both inputs spent one move and settled. The attempts shared the authored opening and swipe, and each used its own refill seed. [Android timing and input evidence](../../Evidence/GameplayFlow20261206/Android416/README.md)

The Android player now starts one bounded, detached planner warm-up during level loading when entering levels 151 and above. It compiles an ordinary match and a Rocket + Bomb turn on a private fixture using the same playback and resource-plan routines. The game discards both plans. Level readiness follows the existing load path, and a real accepted turn can cancel unfinished warm-up work. [Warm-up implementation](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayStartupPreparation79.cs) · [Planner fixtures](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs)

Unity 2022.3.62f3 passed 284 checks covering the swap, pending cues, both warm-up fixtures, cancellation, and an independent turn’s raw steps, resource plan, and saved checkpoint. The live GameplayScreen also passed all 147 startup and recovery checks. [Swap and planner checks](Native/SwapAndWarmPlanner.json) · [Startup lifecycle](Native/StartupLifecycle.json) · [Native source hashes](Native/SourceInputs.json)

## Signed Android package

Golden Heart 0.9.228 (417) packages three changed M47 files over build 416. All 250 level assets, their catalog order, and the original tile, power-up and menu portrait assets passed the byte or GUID checks. The production certificate, ARM64 binaries, and 16 KiB package alignment passed verification. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.228_417.apk) · [Build receipt](Build.json) · [Staged source and level audit](ChangedStagedInputs.json)

The local Gradle cache lacked external dependencies. Packaging used the freshly generated Unity export and the verified Android app layer from build 416. The staged Unity payload, version fields, Java resources and production signature passed the assembly audit. The intermediate Gradle export was removed after signing and hashing. [Assembly audit](AndroidPackageRecovery.json)

## Android gameplay

The same Level 202 Rocket + Bomb opening spent one move and settled on signed build 417 in both LDPlayer checks. The recorded run also accepted a separate Rainbow Orb activation. The planner finished warming before both first moves. Each test keeps its own refill seed. [Recorded gameplay and inputs](../../Evidence/GameplayFlow20261206/Android417/L202-ComboControl/AndroidTurn.json) · [Run without screen recording](../../Evidence/GameplayFlow20261206/Android417/L202-ComboNoScreenrecord/NoScreenrecord.json)

| Level 202 single swipe | 416 handoff | 417 handoff | 416 worker wait | 417 worker wait |
| --- | ---: | ---: | ---: | ---: |
| Screen recording active | 900 ms | 6 ms | 776 ms | 0 ms |
| Screen recording inactive | 194 ms | 5 ms | 170 ms | 0 ms |

These are elapsed times from the production app. The handoff starts when the swap phase ends and finishes when the next phase is sampled. Playback after the handoff still includes the timed build-up, launch, impacts and refill. [Recorded production trace](../../Evidence/GameplayFlow20261206/Android417/L202-ComboControl/UnityHandoff.log) · [Trace without recording](../../Evidence/GameplayFlow20261206/Android417/L202-ComboNoScreenrecord/UnityHandoff.log)

The ordinary Level 202 match also spent one move and settled. The handoff measured 12 ms after a completed warm-up, compared with 374 ms in the recorded build 416 sample. [Ordinary match trace](../../Evidence/GameplayFlow20261206/Android417/L202-Ordinary/UnityHandoff.log) · [Build 416 ordinary match](../../Evidence/GameplayFlow20261206/Android416/L202-Ordinary/UnityHandoff.log)

The recorded rapid-input scenario spent one move on Rocket + Bomb, then accepted a deliberate Rainbow Orb activation after settling. The handoff was 8 ms, with zero measured worker wait. The guest’s original saves and preferences were restored after the run. [Rapid-input receipt](../../Evidence/GameplayFlow20261206/Android417/L202-ComboRapid/VerifiedCase.json) · [Rapid-input trace](../../Evidence/GameplayFlow20261206/Android417/L202-ComboRapid/UnityHandoff.log) · [Restore receipt](../../Evidence/GameplayFlow20261206/Android417/RestoredAll.json)

In the recorded build 417 clip, clear tilt appeared about 86 ms after the first complete exchange frame. The first identifiable merged sockets appeared about 609 ms after the exchange, the flash followed at about 1.048 s, and the released heads were visible by about 1.132 s. The corresponding build 416 recording took about 1.445 s to show the merged sockets. The reference clips show the fully assembled Rocket and TNT near one second, with launch in the same or following sampled frame. The first visible sockets and the fully assembled launch pose are separate markers. [Build 417 recording](../../Evidence/GameplayFlow20261206/Android417/L202-ComboControl/L202-ComboControl.mp4) · [Reference frame intervals](../../Evidence/GameplayFlow20261206/Reference/BenchmarkIntervals.csv)

## Installation

The realme Note 60x on Android 16 upgraded in place from build 416. The installed base APK matched the signed artifact, and both save files matched byte for byte before first launch. The handset remained locked. Gameplay visual checks ran on LDPlayer index 1, which upgraded from 416 with both saves and preferences intact. [Realme receipt](PhoneInstall.json) · [Handset scope](PhoneScope.json) · [LDPlayer receipt](../../Evidence/GameplayFlow20261206/Android417/Upgrade.json)
