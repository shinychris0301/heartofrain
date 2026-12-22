# Gameplay flow in Golden Heart 0.9.226 (415)

This update addresses the post-swap pause measured in build 414 and uses the Match Villains recordings to tune Golden Heart's timing and visual feedback. [Baseline diagnosis and comparison](../../Evidence/GameplayFlow20261206/README.md) · [Measured reference intervals](../../Evidence/GameplayFlow20261206/Reference/BenchmarkIntervals.csv)

## Changes

| Area | Updated behavior |
| --- | --- |
| Post-swap preparation | The board warms resources for up to four plausible power recipes and eight textures. If the camera callback is unavailable, the playback worker starts on the frame after the first pose is submitted. The phase loader still handles actual effects outside the warm set. |
| Power combinations | Rocket + Bomb starts moving during anticipation and reaches release about one second into its effect phase. Double Rocket assembles and fires sooner. The combination sound, haptic and visible launch share the same translated event time. |
| Single powers and creation | A directly activated Rocket launches about 120 ms into its phase. Naturally matched power-ups replace their tile at match contact and become recognizable within 100 ms in the sampled recipes. The launch, beam, contact and cosmetic tail keep their distinct clocks. |
| Debris and refill | The compact regular-tile burst lasts 620 ms. Fresh tiles continue to fall while the chips are visible. A tile starting from rest still travels a cell in 141 ms, inside the recorded reference range. |
| Obstacles | Snap Bloom closes at about 115 ms and finishes its retract at 360 ms. Released powers keep their formed sprite through the landing. Briar Plate sheds the lid before the raised pose settles. The reservoir shows its closed cases in the opening spray and uses the existing landing reservations and goal timing. |

## Native Unity verification

Unity 2022.3.62f3 passed 5,875 assertions across 28 combination cases, 72 creation and debris assertions, and 147 startup and recovery checks. Nine live GameplayScreen stress cases passed 143 assertions with 17 commands settling once and the expected final model for every case. Both instrumented level 202 Rocket + Bomb runs waited zero measured milliseconds for phase resources. The chapter-five checks passed the old-save, retained-power, plate, capsule gravity, and fish conservation tests.

- [Combination and feedback clocks](Native/ComboTiming.json) and [match creation and debris](Native/MatchFeedback.json)
- [Startup lifecycle](Native/StartupLifecycle.json) and [live multi-power stress](Native/PowerStress.json)
- [Chapter-five regression](Native/ChapterFiveChecks.json) and [native input hashes](Native/SourceInputs.json)

## Signed Android package

The verified build stages 11 changed runtime files over signed build 414. The package audit confirmed that all 250 level assets and their order match build 414 and the Unity texture and sprite data are unchanged. The production certificate, ARM64 binaries, and 16 KiB alignment passed verification.

Unity generated the updated player export. The local Gradle cache lacked dependencies, so the APK combines that export with build 414’s verified Android app layer. The intermediate Gradle export was removed after signing and hashing.

- [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.226_415.apk)
- [Build receipt](Build.json), [staged inputs and levels](ChangedStagedInputs.json), and [package assembly audit](AndroidPackageRecovery.json)

## Android verification

The five signed LDPlayer cases settled and accepted their expected moves. Three reached visible effects sooner than build 414. The Level 202 clean Rocket + Bomb case still showed a pause of about 0.95 seconds before the original bodies began clearly moving. The ordinary Level 202 case reached its first local effect in about 0.53 seconds, down from about 0.98 seconds. [Touch inputs, frame measurements and recordings](../../Evidence/GameplayFlow20261206/Android415/README.md)
