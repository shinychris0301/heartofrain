# Review 335 — Level 25 local gameplay

## Result

Level 25 is integrated into the local Unity campaign as a reference-informed nine-column, eleven-row board with 80 active cells and 38 moves. It opens with 44 violet obstacles and a 4×4 Safe. The Safe has blue, yellow and green phases; opening it reveals eight coins and two 2×2 cabinets. The four goals are eight coins, eight rainlights, 44 violets and 72 floor cells. The Safe's smaller footprint is opt-in for this board; the existing larger Safe levels retain their behavior. See the [equal-size opening and phone captures](../../Verification/Evidence/Review335/Comparison.html).

The previous Level 25 definition (`cbacb458f7d513da8d77caac7ace941481da76755a8bce6062134135cfb8574b`) and its exact board graphics are retained in `Resources/HOTR_LegacyLevels335`. `VersionedLevel117` resolves that definition and artwork by saved-attempt hash. The active Level 25 definition is `e5b62cbcacb8362017faced6f57b2acd3f2545229bd0499d592f3bdde8f9de26`. Its gameplay fields match the Android-tested candidate; only the descriptive revision string differs. The obstacle introduction index now places case at Level 27, stone at Level 29 and gate at Level 31, their next actual appearances.

## Verification

- Unity 2022 candidate model: `PASS_LEVEL25_CANDIDATE`. A checked route clears all four goals in 23 actions with 15 moves left and no empty cells. The model covers phase transitions, payload reveal and checkpoint restore.
- Separate Unity 6 Android preview on realme RMX3938: `PASS_LEVEL25_ANDROID`. The opening showed 38 moves, all four goal counts, 16 Safe cells, six legal swaps and no vacancies. The run saw yellow and green Safe phases, payload reveal, cabinet damage/opening, floor spread and coin collection. All goals reached zero in 23 accepted actions with 15 moves left, zero vacant cells and zero managed errors or exceptions. The captured Safe and lower board fit their cells. This preview uses `com.heartoftherain.integration335`, leaving the production app untouched.
- After local activation, Unity 2022 Level 10, 15, 20 and 25 Safe checks, the 50-level campaign check, 626 saved-attempt/versioned-level checks, graphics guard and obstacle introduction checks passed. Reports are in `Verification/Evidence/Review335/Integrated`.

## Evidence limits and next work

The reference recording shows an opening and one assisted completion. Its yellow-phase quota and exact floor seed positions cannot be established from the retained frames; the local phase values and seed positions are explicit design choices. The checked route and Android preview do not establish human difficulty parity. The hosted catalog, replay worker, signed release and production app have not changed. Level 26 is next for reference-informed review.
