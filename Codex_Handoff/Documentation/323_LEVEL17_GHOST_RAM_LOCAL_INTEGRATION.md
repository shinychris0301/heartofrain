# Review 323 — Level 17 local gameplay and realme check

## Implemented

The retained Match Villains Level 17 opening shows 9 columns, 10 rows, 90 active cells, 30 moves, 29 crates, 25 Ghost Boxes, a 36-spirit objective, and 18 initially empty cells beneath a solid crate row. Its opening tool clears that row without spending a move. In Heart of the Rain, the existing **Channel Ram** clears rows, so Level 17 grants one automatic free Ram action; the normal Axe still clears columns. This is a Heart of the Rain adaptation, not a claim that the reference app uses a Ram or automatically activates its tool.

The active local [Level 17 board](../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L017.json) now uses the observed opening counts and a full 9×10 surface. After the free Ram, all 90 active cells refill. A Level 17 only sealed-segment refill rule also fills cells exposed beneath fixed obstacles during later moves. Its one-shot Ram state is saved in the attempt checkpoint, so restart cannot claim it twice; player tool stock and move count are unchanged by the free action. Existing Level 16 Spirit Box artwork is reused. The original Level 17 JSON and 606×734 board art are retained with exact hashes in [HOTR_LegacyLevels323](../../Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels323/).

The first-appearance registry now points to moss at Level 19, stone at Level 20 and sealed cases at Level 24, matching the active 50-level campaign. A hosted attempt cannot launch this new free-Ram board until the hosted worker supports and pins the same rule; local direct gameplay is available.

## Verification

- Unity 2022 integrated Level 17 check passed opening counts, free-Ram cost and animation plan, checkpoint restore, replay rejection, full refill after **every** accepted action, a 12-action unaided clear with 18 moves left, sprite binding, and 606×670 active board graphics. [Result](../../Verification/Evidence/Review323/Level17Integrated.json).
- All 50 campaign opening/replay checks passed. Saved-attempt routing passed 585 checks; historical graphics passed 40; obstacle introduction and localization passed 612. [Evidence](../../Verification/Evidence/Review323/).
- A separate Unity 6000.3.27f1 Android development package (`com.heartoftherain.integration323`) built with zero errors and zero warnings. On a realme RMX3938, the actual GameplayScreen played the free Ram once, preserved three Ram tools, accepted all 12 scripted actions, kept zero vacant cells after each action, and won with 18 moves left and zero managed errors/exceptions. [Build receipt](../../Verification/Evidence/Review323/Android/BuildB/BuildReceipt.json), [device report](../../Verification/Evidence/Review323/Android/realme_Review323_DeviceChecks.json), [opening](../../Verification/Evidence/Review323/Android/realme_Review323_opening.png), [after Ram](../../Verification/Evidence/Review323/Android/realme_Review323_after_free_ram.png), [midgame](../../Verification/Evidence/Review323/Android/realme_Review323_midgame.png), [settled win](../../Verification/Evidence/Review323/Android/realme_terminal_settled.png).
- The first Android run revealed two cells left empty beneath fixed obstacles after move two. The Level 17 only refill rule fixed that device defect; the corrected run passed. The failed first run is retained in [Review323 Android evidence](../../Verification/Evidence/Review323/Android/) for diagnosis.

## Remaining work

The 12-action automated path is not a human difficulty study; the available reference clears used 19 and 26 board actions, so parity of challenge is unproven. This isolated Android preview does not verify Home navigation, production profile settlement, hosted replay, a signed release APK, or RuStore distribution. The hosted catalog/worker and published app are unchanged. Level 18 onward still needs its own reference, gameplay and device review.
