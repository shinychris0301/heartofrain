# Frost Trellis playtest

The corrected Frost Trellis uses sharper glass facets, narrower joints, and larger first-hit branches. During the second level 161 lesson the three panes stay lit while the swipe goes through the two highlighted gems. On the same level 161 capture crop, the dark transition at one sampled pane joint contracted from 11 pixels to 4 pixels at the same luma threshold. [Android before and after](Android/Clarity.webp) · [Unity before and after](BeforeAfter.webp) · [Healing lesson](../PlayerReview/Tutorials/Screens/Level161-Step2.webp)

## Results

QA build 8 ran one complete unboosted attempt on each of the 19 Frost levels using a single LDPlayer guest at normal speed. The driver selected a move from the current board and delivered it through Android tap or swipe input. It checked the Frost counter against the remaining panes after every settled move, required each wall to break as a unit, and verified that healing advanced by one stage. The attempts covered 430 moves, with 1 clears and 7 completed Frost objectives. There were 737 local pane damage events and 624 healing events. Damage and healing occurred on the same turn 123 times. [Device receipt](Android/Playtest.json)

The Windows Unity GameplayScreen also cleared all 19 standard-seed winning routes. The touch attempts used live seeds and current-board choices. The two results show both repeatable clears and the pressure of finding useful moves within each stage’s budget. [Campaign route data](../RouteResults.json) · [Earlier difficulty samples](../PlayerReview/Difficulty.md)

| Level | Walls | Frost panes | First wall break, move | Android result | Standard clear, moves |
| --- | ---: | ---: | ---: | --- | ---: |
| [161](../Gallery.html#level161) | 4 | 36 → 18 | 12 | Move limit (26/26) | 10 |
| [162](../Gallery.html#level162) | 2 | 50 → 0 | 3 | Clear (18/20) | 7 |
| [163](../Gallery.html#level163) | 2 | 24 → 0 | 4 | Move limit (26/26) | 14 |
| [164](../Gallery.html#level164) | 2 | 20 → 20 | — | Move limit (21/21) | 9 |
| [165](../Gallery.html#level165) | 3 | 23 → 0 | 15 | Move limit (25/25) | 15 |
| [169](../Gallery.html#level169) | 1 | 85 → 0 | 1 | Move limit (21/21) | 12 |
| [170](../Gallery.html#level170) | 4 | 31 → 31 | — | Move limit (23/23) | 13 |
| [172](../Gallery.html#level172) | 4 | 44 → 0 | 6 | Move limit (23/23) | 13 |
| [174](../Gallery.html#level174) | 2 | 12 → 0 | 3 | Move limit (19/19) | 13 |
| [176](../Gallery.html#level176) | 16 | 28 → 28 | — | Move limit (23/23) | 19 |
| [178](../Gallery.html#level178) | 13 | 41 → 25 | 10 | Move limit (19/19) | 12 |
| [180](../Gallery.html#level180) | 6 | 18 → 15 | 27 | Move limit (27/27) | 25 |
| [184](../Gallery.html#level184) | 4 | 16 → 12 | 12 | Move limit (17/17) | 8 |
| [187](../Gallery.html#level187) | 1 | 12 → 12 | — | Move limit (22/22) | 13 |
| [189](../Gallery.html#level189) | 1 | 17 → 0 | 8 | Move limit (29/29) | 17 |
| [192](../Gallery.html#level192) | 3 | 30 → 30 | — | Move limit (16/16) | 7 |
| [195](../Gallery.html#level195) | 3 | 16 → 8 | 18 | Move limit (25/25) | 18 |
| [197](../Gallery.html#level197) | 9 | 24 → 10 | 19 | Move limit (26/26) | 15 |
| [198](../Gallery.html#level198) | 2 | 12 → 6 | 14 | Move limit (24/24) | 12 |

Level 162 exposed the pumpkin bank while a separate wall remained intact. Level 169’s opening Bomb removed all 85 panes and revealed 15 eggs, 15 pumpkins, 44 Knights, and 44 soil cells. On level 180 the vault made all 18 panes visible on move 8 and left the count at 18 until a wall broke. The connected pane break, debris, and goal counter timing also passed the focused Unity capture. [Level 162 reveal](Android/L162-PumpkinReveal.webp) · [Level 169 at normal speed](Android/L169-CrispBombReveal.mp4) · [Native motion receipt](Evidence.json)
