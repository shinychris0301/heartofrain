# Obstacle review for levels 401–450

The [opening gallery](Gallery.html) pairs the authored boards with their recorded openings. [Motion clips](Motion/Gallery.html) show what happens during hits, growth and reveals. The [rules and test cases](Mechanics.md) describe how these transitions affect the board.

## What the player sees

The [level 401 tutorial](Tutorial401.png) introduces a white snow bed and a snowman with a teal hat and a cranberry scarf. A hit sends the hat, a mitten, the carrot and clumps of snow in separate arcs. On a large blast the larger fragments take priority. The [exposed bed](Motion/Gallery.html#snow) breaks into blue-edged ice and powder. Only clearing that layer sends Snow to the goal. Regrowth starts with a low puff, followed by the body and face.

The [level 405 tutorial](Tutorial405.png) introduces a plan for a timber bridge. Brass chips and curling paper fly from each pin. When the last fastener comes out, the upper and lower edges wind inward together. The paired rolls lift, tilt and fall away. Each remaining sheet stays attached to its own pins.

A [Spring Reservoir](Motion/Gallery.html#reservoir) throws two capsules out of the broken casing. A broken capsule shows its two fish before they leave. Rain Coils charge each Volt at the outlet. The flight paths separate above the board. The landing effect marks the cell where each new item takes over. A Blossom Reel casts petals across its lane, and a Snap Bloom scatters leaves as the returning power rises. Reduced motion shortens the arcs and uses a fade for Blueprints. Both modes use the same targets, item identities, arrival times and goal counts.

The illustrations are [original Golden Heart sprites](Artwork.md). No reference screenshot is included in the game resources.

## Recording notes

Each link in the first column opens a time range in the supplied footage. The Unity examples use the same interactions across different moves and boards. For a direct comparison of the original and revised Unity effects, [play the same five moves side by side](Motion/Gallery.html#comparisons).

| Source level and elapsed time | What to watch | Unity example |
|---|---|---|
| [401 · 26.23–26.95 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_87afd94f-0fcf-4cb8-bfd7-9a3710de8f28/Video/MV237_20261208T185553_260276300_0001.mp4#t=26.23,26.95) | The crest and pieces of snow separate as the raised figure breaks. | [423](Motion/Gallery.html#snowman) |
| [402 · 53.91–54.62 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_831ee7c6-1213-43d1-9f6d-7936d8368c61/Video/MV237_20261208T185844_068920800_0001.mp4#t=53.91,54.62) | White powder forms near the base. The face rises above it. | [431](Motion/Gallery.html#regrowth) |
| [414 · 63.43–64.35 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_fa0cf380-f1c8-4c14-b770-1c201cea58e8/Video/MV237_20261208T220831_153935800_0001.mp4#t=63.43,64.35) | A previously exposed patch grows a new figure while other pieces are moving. | [431](Motion/Gallery.html#regrowth) |
| [405 · 16.16–17.16 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_b83c37c5-edd2-4f1d-97a2-541abaac1ad6/Video/MV237_20261208T191931_344473600_0001.mp4#t=16.16,17.16) | Loose pins turn, travel across neighboring cells and cast shadows. | [430](Motion/Gallery.html#pin) |
| [405 · 66.15–67.06 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_b83c37c5-edd2-4f1d-97a2-541abaac1ad6/Video/MV237_20261208T191931_344473600_0001.mp4#t=66.15,67.06) | The top and bottom edges draw together, lift and leave the exposed pieces in place. | [405](Motion/Gallery.html#compare-reveal) |
| [430 · 38.52–39.52 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_b3117ad5-4d07-4ce8-aaa6-cd89b816e19d/Video/MV237_20261209T113418_404169800_0001.mp4#t=38.52,39.52) | A wide sheet tilts slightly as it falls. | [430](Motion/Gallery.html#pin) |
| [445 · 87.62–88.85 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_e619350c-9edc-4daa-81f9-2a0f1f70448c/Video/MV237_20261209T143716_697899800_0001.mp4#t=87.62,88.85) | The narrow pair of rolls turns much further than the wide sheet. | [445](Motion/Gallery.html#reveal) |
| [429 · 36.5–38.7 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_62c43174-71da-4813-876d-8f8a671c77ee/Video/MV237_20261209T112902_640976500_0001.mp4#t=36.5,38.7) | Shell fragments and spray separate from the released fish. | [414](Motion/Gallery.html#capsule) |
| [447 · 90.65–92.15 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_896f707d-ff4a-4607-a10f-f8c86e9140ad/Video/MV237_20261209T185554_339107700_0001.mp4#t=90.65,92.15) | Two charged coils release separate groups of three. Each group fans out. | [447](Motion/Gallery.html#coil) |
| [434 · 69.09–69.7 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_4b730433-8869-485c-b007-503f590204ba/Video/MV237_20261209T124059_789451400_0001.mp4#t=69.09,69.7) | A rolling head leaves a lane of colored pieces behind it. | [444](Motion/Gallery.html#reel) |
| [427 · 32.5–34.8 s](../../Evidence/MatchVillains237/ADBBlueStacks/Boot_610aefd0-ae47-46dc-9285-0bea195b4514/Video/MV237_20261209T110136_791996700_0001.mp4#t=32.5,34.8) | Petals and leaves scatter as flowers break in a chain reaction. | [427](Motion/Gallery.html#bloom) |

The recordings show some growth overlapping a cascade. The [existing model](Mechanics.md) selects sites after the cascade settles. The revised animation begins at that recorded model event. A sheet closes over 0.19 seconds and the joined rolls rise about 1.3 cells. These are visual timings. Neither the airborne pieces nor the landing effects decide which cells change.

## Verification

The [capture manifest](Motion/Capture.json) identifies each clip by level, move, seed, replay fingerprint and frame sequence. The [Editor checks](PlayVerification.json) sample 2,470 frames across both motion settings on the 50 primary routes. They follow 119 Volts, 36 capsules, 66 fish and five powers from 226 emissions. Each has one visible body in flight and one at its destination just after arrival. There were 409 contacts along Reel paths and 372 petal placements. Each placement produced a visible petal.

The separate mechanics checks strike both Snow layers, grow new figures and release a sheet with its last pin. They test debris spread after the change of board state, the two moving paper edges and the removal of expired effects. The rendered footage and the checks both use Unity 2022.3.62f3. Android frame time is unmeasured.

## Under the Blueprints

The eight recorded boards use 18 sheets with 151 pins. Multiple pins can share a grid cell. Counts below follow the order of the sheets in the Unity definitions. [Reveal evidence](Reveals.json) records the source image paths and SHA-256 values. [Contents](blueprint_contents.json) use zero-based row and column coordinates counted from the upper left of each recording.

| Level | Pins by sheet | What the reveal exposes |
|---|---|---|
| [405](Gallery.html#level405) | 9, 9, 9 | 51 Knights in two short banks and a taller central bank |
| [410](Gallery.html#level410) | 18 | 45 snow cells, with 32 snowmen and 13 Spirit Boxes |
| [415](Gallery.html#level415) | 4, 42, 6 | Nine Blossom Reels, 12 Lockers, two Storm Bells and ten Crowned Guardians |
| [425](Gallery.html#level425) | 9 | 12 Crowned Guardians above a separate three-color door |
| [430](Gallery.html#level430) | 4, 6 | 24 ordinary tiles, three Lasers, nine Watch Lanterns and 27 Mummies over soil |
| [435](Gallery.html#level435) | 4, 8 | 28 Eggs, five Coils, 48 snow cells and two visible Rain Key ends |
| [445](Gallery.html#level445) | 3, 3, 3 | Two Cameras, eight flat traps, two Spring Reservoirs and 24 Pumpkins |
| [450](Gallery.html#level450) | 4, 4, 6 | Four Storm Bells, 28 snow cells and three Rain Key ends. The two Jewel Cases cover another 18 snow cells. |

## Evidence limits

The supplied layouts describe all playable cells, move limits and goal totals. They identify many exact footprints, but omit some covered cells. For these, the transcriptions combine reveal frames, unchanged counters and the footprint of the obstacle above each cell. The [count comparison](ObstacleCounts.csv) includes these reconstructions. The [Unity snapshot audit](OpeningAudit.json) checks that the live model preserves the authored placements.

* Level 423 places the 18 concealed snow cells beneath the Mummies. The upper Knights move off bare cells. The lower bank shows snow as the Mummies break.
* Level 439 puts 32 concealed snow cells beneath the lower two groups of sculptures and tanks. The initial counter is 58 and there are 26 visible snowmen.
* Level 442 starts with 11 snowmen. The first large ice formation opens without reducing snow. The reconstruction places the other 33 cells under 24 Knights and the three short ice formations.
* Level 443 assigns 40 soil cells to the two Storm Bell footprints and the lower flower beds. Some of these cells are obscured until a cascade is under way.
* Level 425 follows the recorded first attempt for the vault. Its three stages require 14 Leaves, 30 Water Drops and 20 Hearts. A later recording starts the green stage at 15. The other attempts also show variation in ordinary tile colors. The campaign keeps the established four-color palette and seeded fill for unreadable tiles. Event and inventory boosts are separate from level definitions.

The recordings support the impact and reveal order. They do not determine the original game's random selection of regrowth sites or its tie-breaking rules when several hits reach a sheet together. The implemented rules and their limits are recorded in [Mechanics.md](Mechanics.md).
