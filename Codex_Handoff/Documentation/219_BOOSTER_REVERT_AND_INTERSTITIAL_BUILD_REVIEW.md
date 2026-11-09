# 219 — Original booster visuals and after-gameplay interstitial

7 November 2026.

## Cause

Review218 routed every legacy `power` effect lookup to the new R1 artwork. `BoosterTimeline` also emitted its impact, trail and orbit effects through that bank, so Hammer, Axe, Ram and Atlas inherited the new effects. Their in-board body bindings had also been changed to R2; the toolbar icons were already bound to the original sprites.

The main Unity source had the Review210 policy for an interstitial after the first clear of levels 5, 10, 15 and so on. The isolated Android build copy used for v265 still contained the older `InterstitialAds129.cs`: its policy selected levels 1, 6, 11 and its `ShowForLevel` path ran during level start. This source/build mismatch explains the observed start-of-level ad.

## Changes

- Restored the four original M48 booster body resource bindings. `BoosterTimeline` itself retains its original choreography and now marks its effects as `boosterFx`, which resolves the original M48 atlas clips. Match-created power-ups and obstacle/tile effects continue to use their approved R2/R1 assets.
- Added the original booster effect pages to command and playback prefetch only for a booster step. The existing bounded native frame preparation handles those pages before playback without loading them for ordinary matches.
- Moved interstitial preload from the level-start modal to the committed gameplay handoff. The only show call remains in `FinishCompletion`, after the victory or chapter celebration. First-clear milestone frequency and the no-fill fast path remain unchanged.
- Synced the corrected interstitial controller and Editor test into the Android build copy. Added `Release/RuStore/VerifyAndroidVisualInputs219.ps1` to fail a future isolated build when any of seven gameplay/ad source inputs differs from the current project.

## Verification

- Unity 2022.3.62f3 `BoosterRevert219Verification`: **PASS, 87 checks**. It sampled all four live booster timelines, resolved their sprites against the original atlases, and checked command/playback prefetch and ordinary-match isolation. Report: `Verification/Evidence/BoosterRevert219/UnityCheck.json`.
- Existing `GameplayAnimationR1Verification`: **PASS, 1,622 checks**. Non-booster R1 replacement bindings remain valid.
- Existing `Interstitial129Verification`: **PASS, 102 checks** for milestone policy, preloaded show, no fill, replay, callbacks and failed display. This is an Editor scripted-provider test.
- Signed Unity 6 Android **v266** built with **0 player errors and 0 player warnings**. Report: `C:\HOTR_Direct140\DirectSandbox04\Verification\Review266\Native.json`. APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox266.apk` (SHA-256 `4b1208382cf82d0c6cc72ffbbece8a6543d577a8d5ab9040b738c1114132eadb`). It is a sandbox build, not a production store upload.
- v266 installed on LDPlayer over the saved Level 5 state. The pre-level modal went directly to gameplay without an interstitial. `Verification/Evidence/BoosterRevert219/GameplayStart266.png` shows the original tool icons, and `Hammer266.mp4` / `Hammer266_2.4.png` show the original Hammer body and impact during an actual board action. Ram and Axe were also exercised. Level 5 was completed; `Level5Win266.mp4` records the board settling, victory celebration and Home handoff. No Yandex impression filled on this emulator, so Home resumed immediately. The parity script passed for all seven source inputs.

## Remaining native check

The LDPlayer first-clear Level 5 run reached the post-celebration ad slot but showed no advertiser creative; an emulator no-fill is inconclusive for live Yandex delivery. The realme later connected with v265 during an active Level 8 attempt. Installation waited until the owner returned Home. v266 then installed in place successfully, and the physical Home screen retained 5,900 coins, 4/5 lives and Level 11 progress. No focused `AndroidRuntime:E` or `Unity:E` log entry appeared after launch. `Verification/Evidence/BoosterRevert219/PhonePreinstall266.png` and `Phone266.png` record the before/after state. Complete a first-clear milestone and a replay on the phone before treating live ad timing as fully verified.
