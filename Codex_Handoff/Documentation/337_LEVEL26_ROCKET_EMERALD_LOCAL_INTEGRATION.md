# Review 337 — Level 26 local gameplay

## Change

Level 26 is integrated into the local Unity campaign as a reference-informed full 9-column, 11-row board. It opens with 21 moves, six authored Rockets, 39 crates, six emerald pillars and two already-covered floor cells. Its targets are 39 crates, six emeralds and 97 floor cells. The opening Rockets are board occupants; they do not spend player booster stock. Four outer pillars are nine cells high and two inner pillars are eight cells high, leaving the two visible lower floor cells uncovered by bodies.

The six Rocket positions and axes, board dimensions, move count and three target counts come from the retained [native Level 26 opening](../../Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L026.json) and [opening-power witness](../../Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/OpeningPowerWitness_Level26.json). Top and bottom crate hit points, pillar contact rules and exact refill policy are not visible in that source and remain local design choices. The first local Rocket activation changes the crate target from 39 to six, matching the bounded native first-action count. This does not establish exact hidden-rule parity.

The displaced Level 26 definition (`b1771982912a8993da96d6f8d37050af788c59e00bf5851ba3205fb65edbdde3`) and board graphics are retained in `Resources/HOTR_LegacyLevels337` for saved attempts. The Android-tested candidate is `05e32acadf0f6cf70dec433615292700e7ed5e1a26e872488a91dd3bf3aba500`; the active definition is `00a355cbacb9e1423047f3ced50bd1da7568f7cecabf9c54e9d7edb2cd876d2b`. Only the revision text differs between candidate and active gameplay fields.

## Verification

- Unity 2022 candidate model: `PASS_LEVEL26_CANDIDATE`. Opening, Rocket activation, checkpoint recovery, invalid-power rejection and an 18-action clear passed. Three moves and zero target counts remained at the clear; the board had no vacant cells.
- Separate Unity 6 Android gameplay preview on realme RMX3938: `PASS_LEVEL26_ANDROID`. The full 11 rows, Rocket/crate opening, emerald damage, floor spread and final clear were captured in [Review337 Realme](../../Verification/Evidence/Review337/Realme). It recorded 18 accepted actions, three moves left, zero vacancies, zero managed errors and zero exceptions. A later screenshot confirms that transient debris cleared. The separate package `com.heartoftherain.integration337` did not replace the production app.
- After integration, the 50-level campaign, saved-attempt/graphics binding and obstacle-introduction checks are recorded in [Review337 Integrated](../../Verification/Evidence/Review337/Integrated).

## Remaining limits

This scripted clear is a functional gate, not a human difficulty rating. The opening follows the observed shape and count, but the exact obstacle durability, drop behavior, animation timing and sound of the reference app cannot be inferred from the retained frames. The hosted level catalog and signed RuStore release were not changed. Level 27 is next for local reference review.
