# 218 — Gameplay Animation R1 integration

## Scope and cause

The R2 gameplay sprite change replaced resting tile, obstacle and power-up bodies, but the live M46 presentation still resolved activation, hit and debris frames from the earlier M48 power and obstacle atlases. A newly created power could therefore show its R2 body and then briefly show the retired art as its old clip played. The uploaded R1 package contains rendered PNG sequences and fragments; it has no Unity Animator controllers or event wiring. Its README is package guidance, not a change to the approved gameplay rules.

## Changes

- Validated the source ZIP's SHA-256 manifest and matched all 406 PNGs and GUIDs against the Unity package before importing. Kept GUIDs and placed the sprites in the board's on-demand Resources tree. Detailed moving artwork uses the project's corrected mipmap/trilinear import policy.
- Routed every live legacy power and obstacle effect-bank lookup through R2/R1 artwork. All 28 supplied sequences now have a board event role: six tile breaks; nine obstacle break/delivery families plus Cabinet open and Rainlight collection; and eleven power-up create, idle, activation, target, flight and merge sequences. The Golden dual-flight sheet shows two seekers, so individual Golden seekers use the R2 body with the new wake; only the duplicate event uses the paired sheet.
- Replaced old per-tile fragment accents with the matching R1 colored break sequence and obstacle debris with material-specific R1 fragments. Kept damage, reward and collision authority in the board model; the visuals sample those results.
- Assembled Storm Crystal from one new R2 module per occupied cell, and bound Cabinet light-count states and the Rainlight child to the new art. The underlying obstacle dimensions and level masks are unchanged.
- Prefetched effect frames for the accepted command and prepared their native sprites in bounded batches. Six shared R1 effects are also included in the board's initial mesh warmup. This avoids first-use texture or mesh creation during a dense power-up burst. One canonical size per effect path prevents prewarmed and demand-loaded sprites from changing scale.

The older atlas files and metadata remain in the repository. Review219 restored their use for the four approved booster animations only; match-created power-ups, tiles and obstacles still render the R2/R1 replacements. Board surfaces and masks retain their approved resources.

## Verification

- Unity 2022.3.62f3 `GameplayAnimationR1Verification`: **PASS, 1,622 checks**. It checked 406 imported sprites, all 186 prior power clips and 132 obstacle clips against replacement bindings, missing resources, the effect size invariant, command/board prefetch and native mesh preparation selection. Report: `Verification/Evidence/GameplayAnimationR1/UnityCheck.json`.
- Existing R2 art check: **PASS, 251 checks**. Existing cell-fit check: **PASS, 11,314 checks** for 9×9, 10×9 and 11×9 boards.
- Signed Unity 6 Android sandbox v265: **0 errors, 0 warnings**, 336,290,617 bytes, installed on LDPlayer. The release-mode build report is at `C:\HOTR_Direct140\DirectSandbox04\Verification\Review265\Native.json`; APK is `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox265.apk`.
- LDPlayer v263 captured a real Level 2 Orb swap and Bomb swap, including R2 power bodies, R1 detonation/obstacle debris and refill. The retired Bomb art did not reappear in the captured activation frames. Native captures: `Verification/Evidence/GameplayAnimationR1/OrbSwap263.mp4`, `Bomb263.mp4`, and `Bomb263Contact.png`. The final v265 installed, launched and opened Level 2 with its new shared-effect warmup; no focused Unity/AndroidRuntime error appeared. The connected realme upgraded in place from v261 to v265 at Home; its 4,200-coin wallet, five lives and Level 8 progress remained visible. `Phone265.png` is its Home capture.

## Remaining limit

The package supplies no new audio. Golden individual flight, rare Cabinet/Rainlight interactions and every one of the 28 clips have not been visually exercised on a physical device. The realme check was an upgrade/Home smoke test and did not spend a life or start a level. The static binding audit does not prove those rare timings on hardware; a targeted real-phone gameplay pass is still needed before claiming full visual parity.
