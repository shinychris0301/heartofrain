# Review 420 — Level 13 independent casing transitions

16 November 2026. The owner reported that striking a purple-covered crystal also appeared to crack untouched casings. The required sequence is one hit to crack that actor’s casing, a second hit to reveal its full green core, then ordinary core retraction. Level 13 remains in review; Level 14 has not started.

## Reference and reproduced cause

The retained Match Villains Level 13 opening and `Review419/Reference/After1.png` show one cracked lower casing and three intact lower casings. A shared crack state across separate bars is not supported by that evidence. Each long bar is one obstacle with its own owner ID; hitting several cells of that same bar during one activation must still count once.

Direct native model and raw-presentation tests passed 512 checks: targeting each of the four bars individually did not mutate another owner or its snapshot. The model’s owner propagation was therefore retained. The confirmed regression was in **compiled power playback**, which the earlier raw-step visual checks did not cover:

- `BoardPlayback` rebuilt each damage record without `beforeCoverHP` and `afterCoverHP`. The visible casing reaction no longer carried the model’s actual transition. The new test fails on the original code at `chain-0`; the failure is retained in `Review420/BeforeFix.json`.
- Consecutive child powers could compress reactions on one owner to almost the same instant, skipping its readable crack phase.
- After the cover was removed during a merged chain, a subsequent core hit could fall back to the opening snapshot’s intact cover and draw it again.

These are verified animation-state defects. A durable model mutation spreading damage to unrelated owners was not reproduced and is not claimed as the cause.

## Changes

`M46/Runtime/BoardPlayback.cs` now retains the before/after casing fields when retiming damage. A cover reaction reserves its existing 0.8-second reaction span against another child contact on the **same owner**. Unrelated owners keep independent clocks; legitimate later blast contacts still affect their actual targets.

`M46/Runtime/EmeraldColumns417.cs` now derives the cover phase from the active damage record whenever one exists, including zero cover on a bare-core hit. It uses the snapshot only before that actor receives a contact. This prevents a later hit from resurrecting an old casing.

Level geometry, move allowance, objectives, opening colors, masks, artwork, asset GUIDs, checkpoint rules and model hit deduplication are unchanged. No new art, backend change, production release or catalog rollout was made.

## Verification

Native Unity 2022.3.62f3: **5,330 assertions**, **32 real GPU pixel probes** on NVIDIA GeForce RTX 5060 Ti, zero engine errors. Coverage includes both presentation sampling paths; first and second isolated hits on each of the four owners; immutable snapshots; real Hammer settlement; compiled interleaved chains with untouched bars between targets; later core hits; and the existing eleven-action ordinary Level 13 clear. Every compiled damage operation retains its model identity and stages. GPU images show one cracked or exposed bar while the remaining three stay opaque.

Unchanged-behavior regressions also pass: Level 13 **998** checks and Level 12 **1,154** checks. A historical exact74 playback benchmark could not execute because its previously cleaned `.verification-cache/Gameplay75/BaselineSources` archive is absent. Its diagnostic report is retained under `Review420/Regressions/Playback`; it is not counted as a pass or used as a baseline.

Dedicated LDPlayer instance 3 (`GoldenHeartFresh371`, `emulator-5560`): **6,041 sampled frames**, eight isolated Hammer contacts across all four casings, a separate fresh Android OS opening swipe, a fresh eleven-action checked-handler clear at normal playback speed, and retry. Zero managed errors, exceptions, casing-phase violations, legacy frames, geometry/bounds violations or HUD mismatches. The route clears eight cover layers, sixty core sections, eight whole cores and all 99 floor cells, with 28 moves remaining. Isolated cover damage retains 39 moves, eight goals and the full eight-section core. Screenshots were inspected; `CasingChain.mp4` retains a normal-speed chain sample.

The physical phone was absent from ADB; no physical-device result is claimed for this correction. The separate Android preview uses the existing qualified Unity 6000.3.27f1 clone; source remains Unity 2022.3.62f3. Build work, caches, logs and APK are on E:. Build errors and warnings are zero; temporary clone build guards/settings were restored and runtime source/clone hashes match.

## Artifact and cleanup

- APK: `E:\HOTR_BuildTemp\Review420\GoldenHeart_GameplayReview420.apk`
- Package: `com.heartoftherain.review420`; label: `Golden Heart - Level 13 Test`.
- Version: `0.9.170-review420`, internal code 1, isolated E: QA certificate.
- SHA-256: `bec010eb018a6a93536e649615c666df7ee8748f20c5ae05a8b808845c749e47`.
- Evidence: `Verification/Evidence/GoldenHeart/Review420/Comparison.html`, `Findings.json`, `Isolation.json`, and `LDPlayer/DeviceChecks.json`.

The exact installed APK hash and untouched manual opening were verified before cleanup. In accordance with the owner’s standing instruction, completed emulator previews `review418`, `review419` and `review420` were then uninstalled. The APK and curated evidence remain on E:. The production app/profile, default LDPlayer instance and disconnected physical phone were not touched. Later reference refill/cascade and forced tutorial parity remain outside this correction.
