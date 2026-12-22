# Golden Heart gameplay flow

The update addresses the visible pause after an accepted swap and adjusts the timing of power-ups, tile fragments, obstacle reactions, and refill using recorded Match Villains gameplay. The comparison uses the preserved recordings and Golden Heart’s approved artwork. [Baseline diagnosis](../../Evidence/GameplayFlow20261206/README.md) · [Reference frame intervals](../../Evidence/GameplayFlow20261206/Reference/BenchmarkIntervals.csv)

| Area | Behavior in the updated build |
| --- | --- |
| Swap and first response | The 120 ms swap uses elapsed time during jitter and keeps a visible moving pose when a late first frame would skip the tween. During continuation preparation, confirmed match tiles ease into a highlight and a confirmed Rocket + Bomb pair starts moving. |
| Effect preparation | The first raw effect tracks can request their textures while the background job builds the final playback plan. The final plan still checks that each required texture is ready before its phase plays. |
| Combination and single-power clocks | Rocket + Bomb tilts and converges into its release. Double Rocket assembles and fires sooner. A directly activated Rocket launches about 120 ms into its phase. Sound, haptics, and impact events use the same timeline as the corresponding effect. |
| Creation and refill | Naturally created power-ups start becoming visible at match contact. Tile fragments use a shorter 620 ms burst, and refill can proceed while the fragments fade. A tile starting from rest crosses one cell in 141 ms. |
| Obstacle feedback | Snap Bloom closes at about 115 ms and finishes retracting at 360 ms. Released powers retain their formed sprite through landing. Briar Plate sheds its lid before the raised pose settles. Reservoir cases appear during the initial spray and travel to their model-reserved cells. |

Build 415 introduced the resource lookahead and animation changes. Its five Android cases settled and accepted the expected inputs. Level 202 still showed about 0.95 seconds before the first clear local motion after a clean Rocket + Bomb swap, which prompted the follow-up in build 416. [Build 415 timing measurements and clips](../../Evidence/GameplayFlow20261206/Android415/README.md)

## Changed runtime areas

- M46 board playback and presentation control the swap, retained poses, combo lead-in, power birth, tile break, and atlas readiness. [BoardPlayback.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs) · [BoardPresentation.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [M46AtlasBank.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/M46AtlasBank.cs) · [TurtlePowerPlayback51.cs](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs)
- M47 starts preparing the accepted turn, waits for actual phase dependencies, and samples the same event clock for feedback. [GameplayScreen.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs) · [GameplayStartupPreparation79.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayStartupPreparation79.cs) · [GameplayPowerFramePreparation.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayPowerFramePreparation.cs) · [FeedbackPlanPure.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/FeedbackPlanPure.cs) · [SafePresentation416.cs](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/SafePresentation416.cs)
- M48 controls the visible Bloom, reservoir, capsule, and plate handoffs. [ChapterFivePresentation.cs](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFivePresentation.cs) · [SnapBloomPresentation.cs](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/SnapBloomPresentation.cs)

## Unity verification

Unity 2022.3.62f3 passed 278 swap and pending-cue checks, 147 startup and recovery checks, and 72 power-creation and debris checks. Nine live GameplayScreen stress cases passed 143 assertions. All 17 commands settled once and matched their expected board checkpoints. Both Level 202 Rocket + Bomb stress runs and the texture-warmed control recorded zero phase-resource wait. [Swap and pending cue](Native/SwapAndPendingCue.json) · [Startup lifecycle](Native/StartupLifecycle.json) · [Match feedback](Native/MatchFeedback.json) · [Live power stress](Native/PowerStress.json) · [Source hashes](Native/SourceInputs.json)

All 300 saved winning routes for levels 151–250 passed in the model, with the expected objectives and a checkpoint restore after each move. For the animation work introduced in 415, the earlier native checks include 28 combination cases and the chapter-five obstacle suite for Bloom, Briar Plate, reservoir, capsule gravity, and fish conservation. [Campaign route receipts](Native/CampaignRoutes.json) · [Combination clocks](../Release415/Native/ComboTiming.json) · [Chapter-five checks](../Release415/Native/ChapterFiveChecks.json)

## Signed Android package

Golden Heart 0.9.227 (416) uses the production certificate, ARM64 binaries, and 16 KiB package alignment. All 250 packaged levels and their catalog order match build 415 byte for byte. The audit also matched the original tile, power-up, and menu portrait assets. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.227_416.apk) · [Package and stage audit](ChangedStagedInputs.json) · [Build receipt](Build.json)

The local Gradle cache lacked external dependencies. Packaging used the freshly generated Unity export and the verified Android app layer from build 415. The audit verified the production signature, Android manifest version fields, native libraries, and the retained app resources and DEX entries. The intermediate Gradle export was removed after the APK was signed and hashed. [Assembly audit](AndroidPackageRecovery.json)

## Installation

The realme Note 60x on Android 16 upgraded in place from build 410. Both save files matched byte for byte before the first launch, and the installed base APK matched the signed artifact. LDPlayer index 1 upgraded from 415 with both saves and preferences intact. [Realme receipt](PhoneInstall.json) · [LDPlayer receipt](../../Evidence/GameplayFlow20261206/Android416/Upgrade.json)

## Android gameplay

The four selected pacing cases settled and accepted their expected gestures after two rapid-input retests. The single-swipe Level 202 footage shows the new lift and tilt while the board prepares the combination. Production tracing separated time spent waiting for the worker from time before the next phase rendered. [Recordings, original timestamps, and app traces](../../Evidence/GameplayFlow20261206/Android416/README.md)

The guided Level 231 Snap Bloom captured its power, the Level 235 Rocket raised all nine sampled Briar Plates, and the sampled Level 201 reservoir broke and emitted two visible cases. The fish counter stayed at 20 while the fish were still inside their cases. [Obstacle screenshots and receipts](../../Evidence/GameplayFlow20261206/Android416/VerifiedObstacleWitnesses.json)

## Reference measurement scope

The reference footage placed a one-cell fall at about 134–167 ms and its sampled Rocket launch onset at about 51–134 ms. Golden Heart’s authored one-cell fall and player-triggered Rocket onset are 141 ms and about 120 ms. Its Orb schedules beam-to-hit contact at 100 ms per target, within the sampled reference interval of 51–118 ms. Long cascades and refill durations depend on the layout, payloads, and fall distances. The fixed-seed campaign tests verify Golden Heart’s outcomes. The reference comparison covers visible events at the resolution and frame cadence of the recordings. [Reference timing ledger](../../Evidence/GameplayFlow20261206/Reference/BenchmarkIntervals.csv)
