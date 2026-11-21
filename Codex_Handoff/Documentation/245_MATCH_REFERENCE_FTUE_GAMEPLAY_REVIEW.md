# Review 245 — reference-informed Chapter 1 gameplay balance

## Source and scope

The retained Match Villains study in `Verification/Evidence/MatchVillains237` has 25 uniquely completed observed levels, not a complete level catalog or source code. The records establish visible openings, stated move budgets, accepted actions and selected obstacle/power interactions. They do not establish the reference game's hidden tile generator, refill weights, assistance policy, complete obstacle ownership rules, or a population difficulty curve. The reference's Syrup is an independent floor state; Heart of the Rain's moss is a board obstacle, so they are **not mechanically equivalent**. We did not copy reference boards, artwork, hidden algorithms or economy rules.

This pass changes **our** Chapter 1 opening pace. It keeps the existing 2D match rules, power recipes, booster behavior, story, tile palette, approved art and active-cell masks. The owner is preparing a separate visual redesign.

| Element | Retained reference observation | Heart of the Rain decision |
| --- | --- | --- |
| Opening order | Crates alone in Levels 1–3; a separate floor mechanic in 4–5; combinations follow. | Isolate existing crate, moss and stone families before combining them. Moss is **not** represented as equivalent floor logic. |
| Moves and goals | The observed first three reference levels start with 30 moves, but their crate counts and power behavior differ from ours. | Set per-level budgets against our own model and test same-seed clears. Do not transplant reference move/goal numbers into different board mechanics. |
| Board geometry | Observed reference masks include 9×9, 9×10, 9×11 and later other widths. | Preserve the owner's nine-column, nine-to-eleven-row contract and our 50 existing masks. |
| Tiles/refill | Visible openings and selected refills are recorded; hidden generation and aid rules are unknown. | Fill only cells vacated by removed obstacles, deterministically and without opening matches. Preserve the approved live refill algorithm. |
| Obstacles | One/two-hit crates and later layered floor, Violets, shared actors and payloads appear in bounded observations. | Use existing crate HP and obstacle art. New independent floor/shared actors need versioned model, checkpoint and artwork work, not a silent reinterpretation of moss or stone. |
| Powers and tools | Selected creation, activation and tutorial moments are observed; general recipe priority and grants are unresolved. | Preserve approved Rocket/Bomb/Seeker rules and four tool effects; audit all 50 levels for power-pair and tool model behavior. |

## Active Unity changes

- Levels 1–3 now introduce crates alone. Level 3 contains a small two-hit crate subset. Levels 4–5 introduce moss alone; Level 6 combines crates and moss. Level 7 introduces stone alone; Levels 8–9 combine known families. Later introductory goal mixtures are retained. The obstacle introduction flags were moved with the content: Level 1 introduces only crates, and Level 4 introduces moss.
- Moves for Levels 1–15 are `30,30,38,30,30,36,36,40,30,30,42,30,36,40,40`. Removed obstacles are replaced by deterministic, match-free opening tiles within the original active-cell mask. Goals count the remaining obstacle owners and use the original model rules.
- The current 50-board campaign still uses nine columns and nine or eleven rows, with 50 distinct configurations. Levels 16–50 are byte-for-byte unchanged by this pass.
- The 15 old level JSON files remain byte-for-byte in `Resources/HOTR_LegacyLevels117` for saved attempts. Active M47 TextAsset GUIDs and board art are unchanged. `CampaignValidationPure` accepts a single introductory goal through Level 7.
- The active regression replay resource is updated to current nine-column paths for Levels 21, 28, 36, 49 and 50. Its former 11-column actions caused four native validation failures even before the FTUE retune.

## Verification and limits

- `Verification/Campaign/MatchAdaptation245/SolverFinal/CampaignSolver117.json` replay-verifies a normal-action win on each changed level, 15/15, in Unity 2022's native `BoardModel`. The separate exhaustive Level 8 report demonstrates an objective-policy path with substantial margin after its move retune.
- Equal-seed automated model sampling on Levels 1–10 improved from **75/80 to 80/80** clears; no sampled level regressed (`BalanceComparison.json`). These are eight bounded random/objective strategies per level, **not human player win rates** or a guarantee for all seeds.
- The final 50-level native model stress audit passed **18,157 checks**: 150 seeded boards, 1,194 natural actions, 700 power-pair cases and 200 booster-tool cases (`GameplayAuditFinal.json`).
- The final active Unity Editor project validation passed **535 checks, zero failures** (`Native_Checks.json`).
- Static audit passed all 50 nine-column candidate boards, all 50 masks and 50 distinct configurations. Backend `LevelCatalog` schema accepted the draft matching all candidate hashes, goals and move budgets. This is **not** a hosted catalog change.
- An internal Unity 2022 Android preview build was attempted on E:, but the existing Yandex owned-build guard rejected that generic development package (`Ads107SdkRequired`, `Ads107OwnedProfileRequired`, `Ads107NoScriptDebugging`, `Ads107PackageMismatch`). No Android APK or physical-device test of this new campaign has been completed. The published v298 app is unchanged.

## Production boundary and next acceptance work

The published app uses a local direct economy, but this source change is not in a release APK. The staged backend still has older level hashes; its `ServerGameSession` can resolve retained original JSON, but the new balance is not available in connected gameplay until an explicitly versioned backend/replay-worker cutover. Do not replace `Backend/config/levels.json` or the live VPS catalog in place while attempts exist. `Verification/Campaign/MatchAdaptation245/ServerLevelCatalog.DRAFT.json` is a prepared, non-active catalog.

To ship this balance pass: build an isolated Unity 6 Android candidate through the owned signing/build profile on E:, inspect a fresh-profile Levels 1–10 play sequence and level-intro/HUD goal counts on a device, confirm upgrade recovery of an old in-progress attempt, then coordinate backend version activation and rollback. Collect player completion times and failures before claiming the first 15 minutes are easy enough. The reference-inspired independent floor state and advanced shared obstacles need their own schema, checkpoint and visual review; their exact third-party rules remain unverified.
