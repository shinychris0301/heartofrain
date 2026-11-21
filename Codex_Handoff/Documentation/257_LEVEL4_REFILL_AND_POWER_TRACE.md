# Review 257 — Level 4 refill and power trace

9 November 2026. The isolated Level 4 floor candidate was replayed against settled native Match Villains Level 4 frames. This review changes only the Unity Editor verification; it does **not** bind the candidate to the live game, alter power rules, build an APK or update the backend catalog.

## Source and method

The retained native [Level 4 action record](../../Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L004.json) supplies the input coordinates. The settled frames immediately before actions two and three give the board after the first and second actions. A 900-pixel capture maps cell centers as `x=90+90*column`, `y=508+90*topDownRow`. Gem colors were sampled at those centers; the known rocket cell in the second frame was checked visually. The [native Unity trace](../../Verification/Evidence/Review257/Level4Candidate_Checks.json) compares all 77 active cell roles and records the model's spawn destinations and power births. It does not claim knowledge of the reference game's hidden random-number generator.

## Results

| State | Reference | Isolated candidate, seed 759 |
| --- | --- | --- |
| After guided swap | 29 moves / 73 uncovered | 29 / 73; two gem-color differences at top-down row 1, columns 6–7 |
| After second swap | 28 / 69; vertical rocket | 28 / 69; same rocket cell, six gem-color differences |
| After fourth action | 26 / 56; bomb at top-down row 3, column 4 | 26 / 56; no bomb there; an unrelated rainbow orb exists elsewhere |
| After fifth action | 25 / 50; horizontal rocket at top-down row 7, column 2 | 25 / 50; horizontal rocket in that same cell |
| After sixth rocket tap | 24 / 40 | 24 / 41 |

Both first-frame differences are at cells refilled by the model's first turn. Of the six second-frame differences, four are at direct model spawn destinations and two are in cells changed by later gravity/cascade. Among 4,096 refill seeds, some matched the first settled board exactly, but the closest combined first-and-second-board result still differed in three cells. Seed 759 is the only tested seed that matched the first five move/goal totals; none matched all six.

The model's existing match rules **can** create a bomb at the reference fourth-action cell: seeds 1655 and 1688 do so and also reach 26 / 56. Their fifth-action results are 25 / 52 instead of the reference 25 / 50. This supports a refill/cascade explanation for the missing bomb in seed 759; it does not prove that the reference and local power rules are identical. The fifth-action horizontal rocket is already born and falls into the reference cell under seed 759, so no rocket-rule change is justified.

## Decision and next gate

Keep seed 759 as the isolated candidate because it matches the first five observed totals and the fifth rocket placement. Do not change shared power-generation rules to force a bomb on the fourth turn. A reference-specific refill sequence or more constrained first-move spawning would require a separate design and playability review; hard-coding the observed replay alone could make alternate player moves behave poorly. Before activating Level 4, validate multiple player paths, coverage progression, the tutorial, and Android rendering. The active moss Level 4 and production remain unchanged.
