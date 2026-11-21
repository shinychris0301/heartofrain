# Review 418 — Level 12 free Hammer and horizontal emeralds

Owner approved Level 12 on 16 November 2026. The next isolated review is [Level 13](419_LEVEL13_COVERED_CRYSTAL_REVIEW.md); the findings below retain the Level 12 test scope.

16 November 2026. Owner approved Level 11 and requested the next isolated test. The phone was unavailable; the owner explicitly selected **LDPlayer for now**. Work is limited to Level 12. Level 13 has not started.

## Reference and scope

The retained native Match Villains L012 record has nine columns, ten rows, 82 active cells, 30 moves, 26 crate objectives and four horizontal emerald objectives. The four bars occupy seven cells each in the lower bank, with fixed grinders on their left. The opening has no starting power-ups. Its mandatory free Hammer removes the highlighted plain crate at (4,9): moves stay 30, crate goals change 26 to 25 and emerald goals stay four. Other opening crates visibly have reinforcement bands. Use existing local two-stage artwork for those 25 crates; do not copy reference art.

Reference manifest: `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L012.json`. Its recorded accepted sequence includes one free tool followed by nine board moves. The first board swipe is (3,6) to (3,5); the next recorded tap is (4,6). The after-screenshot of the first swipe is mid-animation and the manifest omits a settled intermediate crate count. `Sources.json` records original/copy hashes and exact source/Android clone hashes.

## Changes

- Preserved mask, obstacle placement, 30 moves, seed 282012 and objective totals. Aligned all 28 visible ordinary slots; 23 colors changed using only Leaf, Heart, Sun and Water Drop.
- The central tutorial crate remains one hit; the other 25 use reinforced two-hit then plain one-hit stages. Goal counters count crates, not their remaining layers.
- Added a one-shot free Hammer in the board model, accepted through the existing tap transcript. Wrong targets, premature swaps and normal tool spending are rejected before inventory authorization. The action does not decrement moves, turn or owned stock. A pending/consumed receipt is persisted in checkpoint version 6 and validated on restoration. The localized target frame, instruction and pointer remain live until the action succeeds.
- Rotated the owner-approved Review417 continuous rod, grinder and chips by 90 degrees for these horizontal bars. Equal source pixels per cell on both axes, bottom-only source cropping and fixed left bases remove the stretching/seam defects. No new bitmap art was generated. Each shared bar takes one hit per activation and clears its objective only at the last section; independent chips leave the grinder and fall inside the board mask.
- Ordered emerald then crate HUD goals, matching the retained reference.
- A native route exposed empty pockets under fixed crate ceilings after the first normal move. Enabled the existing `refillBelowFixedObstacles` policy only for this new Level 12 definition; every settled route state now contains all 82 active cells.
- Retained the exact prior Level 12 JSON in `Resources/HOTR_LegacyLevels418`. Historical saved definitions/checkpoints retain their previous colors, crate HP, no-free-Hammer behavior and refill policy. Compatibility geometry matching normalizes only the scoped Level 12 version fields; it does not rewrite old attempt rules.

## Validation and boundaries

Current native Unity 2022.3.62f3 passes **1,154 assertions**. Coverage includes invalid and repeated opening actions, inventory authorization ordering, pending/consumed/tampered checkpoints, prior exact definition resolution, seven GPU length samples, equal texture scale, hit deduplication, masked debris, stationary obstacle anchors, full board occupancy and complete objective settlement. The diagnostic route is the free Hammer plus eight board moves, leaving 22 moves; it removes 26 crates, 25 reinforcement layers, 28 emerald sections and four full bars.

Regression results: Level 11 native 2,084 assertions; floor transport 2,204; saved definitions 765. The Android clone uses the existing qualified Unity 6000.3.27f1 toolchain; the source project engine was not upgraded. APK, temporary work, Gradle cache and evidence stay on E:.

The isolated package is `com.heartoftherain.review418`, display name **Golden Heart - Level 12 Test**, version `0.9.170-review418`, code 1, signed with a dedicated E: debug certificate. It is not a RuStore release. Android build passes with zero Unity errors/warnings. LDPlayer passes **2,348 sampled frames**, the fresh OS free Hammer tap and OS first board swipe, fresh nine-action normal-speed checked-handler clear, all stage/debris/HUD checks and retry, with zero managed errors/exceptions or audited rendering violations. See `Verification/Evidence/GoldenHeart/Review418/Comparison.html`, `LDPlayer/DeviceChecks.json` and `LDPlayer/InstalledReceipt.json`. The installed APK hash is `5e89ff7f032242e089dcb7ae48b8dc31fbfa5f1ee2c8421a89805f742fa941c5`. The final manual preview is left at the untouched Level 12 opening with zero accepted actions, no automatic input and no timeout.

Source groups changed: Level 12 and its historical JSON; M46 board/checkpoint/palette/presentation and shared emerald partial; M48 obstacle presentation; BoosterRulesPure; M47 GameplayScreen, GameplayHUD, OpeningHammerGuide418 and EmeraldColumnVisual417; VersionedLevel117; native verifier and Review418 build/device/evidence tools. Existing .meta identities are preserved; new assets/scripts have new .meta files.

## Remaining discrepancies

Reference refill RNG, later power creation and cascading outcomes are not identical. The controlled reference first normal swipe leaves 22 local crates and four bars at 29 moves; the next recorded power tap is unavailable locally. The local diagnostic clear uses one fewer board move than the retained reference; it is not human difficulty certification. Reinforcement bands support a visible two-stage interpretation but do not prove exact per-contact reference hit scheduling. The local guide accepts the highlighted crate directly, whereas reference tool selection/highlighting and tool-lock choreography remain different.

Production app/profile, hosted catalog/worker, backend, payments and ads were neither changed nor certified by this isolated preview. Physical-device verification is deferred per the owner's LDPlayer instruction. Level 12 remains **IN_REVIEW**; Level 11 is **OWNER_APPROVED**.
