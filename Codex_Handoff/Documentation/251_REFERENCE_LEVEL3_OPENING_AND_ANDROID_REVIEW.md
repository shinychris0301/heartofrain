# Review 251 — observed Level 3 opening and Android check

9 November 2026. This is an internal gameplay preview, not a public release or a claim of complete Match Villains parity.

## Source and change

The recorded Match Villains Level 3 opening in `Verification/Evidence/MatchVillains237/Windows/Screens/20261108T160135_534452400_L003_PreLevelPlay_NoBoosters_after.png` has a full 9-column × 9-row board, 30 moves and 40 wooden crates. Twenty upper crates look plain; twenty lower crates look reinforced. The supplied recording also captures the first vertical swap in the center and a settled 29-move/28-crate state. These observations describe that recorded session; they do not reveal the game's random seed or all hidden cascade rules.

The active `C01_L003.json` previously had a 69-cell diamond, 18 crates and 38 moves. `Verification/Tools/MatchAdaptation251/prepare_level3.py` transcribed the observed nine opening rows to the active 81-cell board: 41 gems, 40 crates, 30 moves, and full-width top spawns. The lower twenty use two-hit crates. It retained the original diamond JSON and its exact graphics binding in `HOTR_LegacyLevels251` for saved attempts, with unique Unity `.meta` GUIDs. The active JSON SHA-256 is `32664cae440b264d4821bf011c822c56d59c6bf4682d81efd71af9d4c8663408`; the archived JSON SHA-256 is `26e87f4e6bdca08a840d471090bff02e9a603f00e8238003b484f7e458c31f5c`.

`VersionedLevel117` selects the archived model and graphics only when an unfinished attempt carries the old exact hash. `GameplayScreen` uses the existing approved full 9×9 board surface and mask for the new rectangular Level 3. No gameplay rule, palette, tile art, booster art, payment path or backend authority was changed.

## Verification

| Check | Result |
| --- | --- |
| Unity 2022.3.62f3 opening/model verification | 92 checks passed; opening geometry, colors, crate HP, first valid swap and two-hit behavior exercised. [Report](../../Verification/Evidence/Review251/OpeningNative.json). |
| Saved-attempt versioning | 478 checks passed; old Level 3 checkpoint restores with its original diamond definition. [Report](../../Verification/Evidence/Review251/Versioned/VersionedLevels117.json). |
| Legacy graphics build guard | 12 checks passed, including tampered/missing archive rejection. [Report](../../Verification/Evidence/Review251/GraphicsGuard/GraphicsGuard117.json). |
| Native Editor suite | 535 passed, 0 failed. [Report](../../Verification/Evidence/Review251/Native/Native_Checks.json). |
| Bounded solver | All replays verified. Of 12 sampled seeds, two random-play trials exhausted 30 moves with crates remaining; the other sampled searches found wins. This is model playability evidence, not a human difficulty result. [Report](../../Verification/Evidence/Review251/Solver/CampaignSolver117.json). |
| Signed Android preview | `0.9.136` / code `302`, built on E: with the existing release-signing wrapper; zero build errors/warnings and pinned certificate matched. Internal APK: `.verification-cache/MatchExact251/HeartOfTheRain_GameplayPreview302.apk`, SHA-256 `940bacf33f307405960be692d5ff89a6ccf97888c8b3c5f1443108d98cd10e07`. |
| LDPlayer runtime | In an isolated temporary Android user, Levels 1 and 2 were completed without paid items. Level 3 opened with 30 moves and 40 crates; its recorded first swipe was accepted. No sampled Unity/Android fatal exception. The temporary user was removed; the owner profile and physical realme were left untouched. [Comparison](../../Verification/Evidence/Review251/Comparison.html). |

The live Android first turn settled at **29 moves/36 crates**. The fixed-seed Unity check settled at **29/33**. This Windows reference run settled at **29/28**; a second independent reference run later established **29/35** for the same opening and swap. The opening layout matches, while exact power positions and hidden-rule parity remain unverified. The [Review 252 seed sweep](252_LEVEL3_CASCADE_AND_LEVEL4_SPREAD_REVIEW.md) reaches both reference crate totals without a gameplay rule change. A complete Level 3 Android win and a physical-device check are still open.

## Backend and release boundary

`Verification/Tools/MatchAdaptation251/catalog_preflight.py` generated an **inactive** `Verification/Campaign/MatchAdaptation251/ServerLevelCatalog.DRAFT.json` and passed its local preflight. It has not been deployed. A public rollout still needs the Review247 read-only history audit against the actual hosted state, an approved versioned catalog and replay-worker migration, and full release checks. The existing production APK and VPS catalog remain unchanged.
