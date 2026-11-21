# Review 322 — Level 16 Spirit Boxes, local gameplay

## What changed

The retained Match Villains Level 16 opening shows 9 columns, 9 rows, 79 active cells, 23 perimeter Ghost Boxes, 25 moves, and a goal of 55 released spirits. A separate reference run cleared without starting boosters in 10 actions with 15 moves left. The recording does not expose the exact per-contact release rule or refill weights.

The active local [Level 16](../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L016.json) now uses those visible opening counts and shape. Heart of the Rain's original Spirit Box sprite is blue/gold with a floral base, glass dome and water spirit; its Unity binding is `ghostbox_1`. The image was created with the imagegen skill and is stored at `Gameplay/Art/Review322/Resources/HOTR_Level16/GhostBox.png`, not copied from the reference app. Existing tile, booster and character art remain in place.

The model releases one spirit for each eligible Ghost Box contact, capped at six releases per accepted command. Boxes stay visible while the goal is incomplete and all leave together when it reaches zero. This cap is a Heart of the Rain balance choice inferred from the visible first-contact delta; exact reference rules are not established. The board surface and mask now follow this 9×9, 79-cell shape. A localized Level 16 introduction uses the new art. Obstacle introduction levels for moss, stone, sealed cases and jars were also corrected to match the revised campaign's actual first appearances.

Before activation, the previous Level 16 JSON was archived in `HOTR_LegacyLevels322` with its original 606×734 surface and mask hashes. Exact-hash saved attempts continue to resolve to that older board. Active Level 16 SHA-256: `b6fd92aad43778159955371d54e4d32260444c533921c0b422cd6154ec536625`. Prior SHA-256: `353d7f6dc490c10d44cbabf3559e21ffeedd25188a2e099d2d5cf536e8f00a95`.

## Verification

- Unity 2022 focused integrated check: 9×9, 79 active cells, 23 Spirit Boxes, 25 moves, 55-spirit goal, 25 opening legal swaps, graphic binding, checkpoint restore, full clear, and zero-goal invalidity passed. [Result](../../Verification/Evidence/Review322/Level16Integrated.json).
- All 50 campaign openings and retained replays passed; 577 saved-attempt checks and 38 historical graphics build-guard checks passed. The localized introduction check passed 612 cases, including 55 locale cases. [Evidence](../../Verification/Evidence/Review322/).
- The isolated Unity 6000.3.27f1 Android development APK (`com.heartoftherain.integration322`) built with zero errors and two legacy icon warnings. On LDPlayer, the actual GameplayScreen accepted ten scripted actions, went from 55 to zero spirits, removed all 23 boxes, left 15 moves and no empty active cells, and reported zero Unity errors or exceptions. The active and tested Level 16 JSON hashes match. See [build receipt](../../Verification/Evidence/Review322/Android/BuildReceipt.json), [device report](../../Verification/Evidence/Review322/Android/Review322_DeviceChecks.json), [configuration equivalence](../../Verification/Evidence/Review322/Android/ConfigEquivalence.json), and [equal-size opening comparison](../../Verification/Evidence/Review322/Comparison.html).

## Remaining gate

The ten-action automated clear is a scripted path, not a human balance study. The Android preview is a separate debug package and does not test Home navigation, a saved production profile, a physical phone, hosted versioned reservations, signed release, or RuStore distribution. The backend catalog, VPS, release snapshot and production app were not changed. Review the Spirit Box art and human Level 16 difficulty, then run the guarded catalog/worker/release sequence before shipping this level.

The isolated preview generated an 11.12 GiB Unity `Library` at `E:\HOTR_BuildTemp\Review322\Unity6\Library`. Automatic approval review rejected its deletion command (“blocked by policy”). The owner removed that exact regenerable folder in File Explorer; verification found it absent and E: free space rose to 22.80 GiB. The tested APK, source clone and curated evidence remain.
