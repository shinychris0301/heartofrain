# Level 455 · The pinned Blueprint on the right

**Subsequent Seeker fix, 16 December 2026.** The [current Unity capture](../../../SeekerReview/Gallery.html) shows both Golden Seeker deliveries opening the sheet in the reconstructed move. This page records the earlier behavior. Standalone Rockets and ordinary matches still use the earlier contact rules.

16 December 2026 · Golden Heart · Chapter 10 · Unity 2022.3.62f3

[Compare the replays side by side](Gallery.html) · [See the corrected impact](Gallery.html#fix) · [Examine the Unity replays](Sheet/README.md) · [Inspect all three recordings](Reference.json) · [Read the rule experiment](Experiment/README.md)

**A Rocket that misses every pin can open the sheet, while two Rockets travelling through the pins can leave it closed.** This makes it hard to predict which move will reveal the right side. It also explains why some impacts have little visible debris. The game emits a pin effect only when it accepts a hit, and the effect starts at the selected pin even if the blast happened several rows away.

## What the player sees

Both boards have nine columns and ten rows, with 23 moves. Count rows from the top and columns from the left, starting at 1. A single 5 × 10 sheet covers columns 5–9. Twelve heads are arranged in pairs at column 5 in rows 1–3 and 8–10. The player starts with 40 exposed cells. The sheet has no separate goal counter. Under it are ten horizontal Emerald tracks, three Cameras and two Syrup bottles. [Opening in the recording](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225541_520915300_Continuous_L455_A1_G0_1_before_1.png) · [Opening in Unity](Sheet/AllPins.png) · [Authored level](../../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L455.json)

The matching footprint and counts rule out an initial placement error. The reference uses orange heads in a straight line on blue paper. Our dark teal drawing, bridge, brass edging and red pins fit the Golden Heart art direction. Each pair is staggered inward by 0.37 tile. The diagonal spacing makes two hits at the same board coordinate look like two different targets. The lower head also competes with the corner ornament.

### Replays of the same visible positions

| Recording and input | Match Villains | Golden Heart | What the comparison establishes |
|---|---|---|---|
| [Attempt 1, move 5](Gallery.html#horizontal) · Tap the left of two horizontal Rockets in row 5 | Both row-9 pins stay attached, 2 → 2 | Both eject, 2 → 1 → 0 | The game credits hits far from the attack. All 40 exposed cells match before and after the controlled refill. |
| [Attempt 2, move 10](Gallery.html#vertical) · Golden Seeker + vertical Rocket | Both deliveries use column 5. Ten pins come off and the sheet opens. | Columns 5 and 9. The Rocket wave leaves eight pins. Later matches leave seven, then five. | Both the target selection and the number of credited contacts differ. |
| [Attempt 1, move 7](Gallery.html#last) · Rocket + Bomb with one pin left | The wide attack reaches the pin column. The paper rolls off. Later, six tracks are green, one sleeve has cracked and three stay sealed. | The last pin drops. All ten sleeves remain sealed on the local refill. | Both unlock. The different subsequent damage cannot be attributed to the initial blast with confidence. |
| [Attempt 3, move 4](Reference/A3-Move4.mp4) · Merge two Golden Seekers | Six airborne pieces appear. Eight pins become two. | Five Seekers launch. Eight pins become three. | Golden Heart explicitly uses five for this combination. The experiment preserved that approved rule. |
| [Attempt 3, move 5](Reference/A3-Move5.mp4) and [move 6](Reference/A3-Move6.mp4) · Ordinary matches beside the lower pins | The first removes one of two pins. A four-tile match removes the last and creates a Rocket. | Starting each test from the corresponding screen reproduces 2 → 1 and 1 → 0. | Ordinary adjacent matches can release the sheet. No power-up is required for the last pin. |

The first three rows use native Unity GameplayScreen captures of the reconstructed left side. The last two use a managed replay of each visible starting grid. Confirmed outcomes refer to the current game. The recordings do not expose the original random state. [Row-5 method](Row/README.md) · [Payload and winning-attempt controls](Payload/Payload.json) · [Unity event times](Sheet/TranscribedEvents.csv)

### Why the same move gives a different result

* **Where a hit lands.** [HitBlueprint](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNineObstacleRules.cs) chooses the remaining pin with the smallest grid distance anywhere on the sheet. There is no requirement that a pin occupy the hit cell. In the [horizontal replay](Row/Row5.mp4), both Rockets travel four rows above the pins. The game ejects those pins at 0.501 s and 0.781 s and starts the roll at 0.861 s. The refill follows. Even a single Rocket in that row takes one pin in the managed control.
* **How often a line counts.** [LivePowerPlan.Contacts](../../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/LivePowerPlan.cs) produces an arrival and ten line contacts for each vertical delivery. The arrival shares its activation with its line. For these Rockets, the damage check gives every cell of a sheet the same contact key. Thus 22 contact records collapse to two pin events. [Forcing both flights down column 5](Payload/Payload.json) still produces 10 → 8. The extra arrival at a lane cell should not count as an additional independent strike.
* **Where the two Seekers aim.** The current [Seeker obstacle check](../../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs) accepts covered positions even when no pin remains there. [GoldenSeekerComboPlan](../../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/GoldenSeekerComboPlan.cs) explicitly chooses different lines for the two Rocket payloads. In this example the second Rocket flies to the far right, yet the bottom-left pin pops. Local damage alone still leaves four pins in the isolated experiment with the original line restriction.
* **How the moves settle.** At 14 moves left, our two impacts occur at 2.475 and 2.675 seconds. A match at 3.175 takes one pin. A match at 3.645 takes two more. The board settles at 4.186 seconds with five pins. The source settles with the right half accessible and 13 moves left. One attempted combination has a markedly different strategic value.

The strongest interpretation is **one layer per occupied pin position per distinct attack**, with repeated hits possible on a stacked line. [A level 480 vertical Rocket](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_0a009e28-b775-4cba-8cde-86c3de0623ef/Screens/20261210T104135_481388100_Continuous_L480_A2_G2_1_before_0.png) takes one layer from each of four stacks, leaving [1, 1, 1 and 2](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_0a009e28-b775-4cba-8cde-86c3de0623ef/Screens/20261210T104142_905100600_Continuous_L480_A2_G2_1_after_0.png). At 495 an ordinary match against three edge cells changes [2, 1, 0](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_e1bcfbfa-eefc-405e-b5cf-cd700b069453/Screens/20261210T143458_884961000_Continuous_L495_A2_G0_3_after_0.png) to [1, 0, 0](../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_e1bcfbfa-eefc-405e-b5cf-cd700b069453/Screens/20261210T143504_628109300_Continuous_L495_A2_G0_4_after_1.png). Contact beside the empty third cell does not spend the remaining pin on the first. These checks support a local damage rule. The recordings do not determine exact rules for every Bomb, Orb or inventory tool. No level 455 source attempt used a tool on the attached sheet.

## Destruction and reveal effects

| Detail | Reference footage | Current app |
|---|---|---|
| Pin departure | The orange head separates from the edge, rises, turns and falls with a detached shadow. In the winning attempt it rises about **1.8 tile heights**. Multiple heads scatter to both sides in attempt 2. | Normal motion gives a **0.51–0.77 tile** rise. Every one of the twelve initial sideways velocities points left. A head can overlap the left-side tile fragments and disappear among them. |
| Impact detail | The most readable fragments are whole moving pins. In the vertical attack several are in flight together. | Each accepted hit already has a ring, spark, rotating head, shadow and up to seven small paper or gilt pieces. The head lasts up to 0.77 s. The problem is easier to see when eight expected pin departures never happen during the attack. |
| Closing paper | Pale edges enter from the top and bottom, meet near the center, then lift, tip and fall away together. The inward motion takes roughly **0.3 s**. | The same sequence uses brass rollers. The fabric closes in **0.19 s**, starting 0.08 s after the last credited pin in an isolated wave. The roller effect ends by 0.80 s. A large area is exposed in very few frames. |
| Damage beneath | Gray pieces appear when the sleeves covering the tracks break. The beams are Camera activity. The sheet leaves as a roll. | The model protects the covered occupants through the release wave. Later child effects can overlap the roll visually. Large gray debris would misrepresent a pin impact while an intact sleeve remains in place. |

[Watch the last pin](Gallery.html#motion) · [Pin positions by frame](ReferencePin.csv) · [Current arcs](UnityArcs.csv) · [Roll samples](ReferenceRolls.csv) · [Visual effects code](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNineImpactEffects.cs)

The final orange pin in attempt 3 rises from approximately y=1,139 to y=971 at 93.5 pixels per row. The sampled top and bottom rolls converge between about 16.24 s and 16.55 s. Attempt 2 has a similar interval near 23.19–23.51 s. These are video estimates subject to frame spacing. [The measurement script](measure_motion.py) tracks an orange region in hand-selected windows and samples the pale bands in a central strip. It calculates our arc heights from the current vertical velocity and gravity. The pin seed combines coordinates and index. In this specific arrangement all twelve seeds are odd, so each left-edge pin takes the same direction. [Pin offsets and drawing](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNinePresentation.cs) · [Noise function](../../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourEffects.cs)

### Does the last hit also break an Emerald?

**No direct damage was seen in our model on the wave that removed the last pin.** All 183 local play paths retained ten Emeralds, 20 sleeve layers and 34 track cells through that wave. Another activation in the same move hit an Emerald in 72 paths. The actual Android solution opens on move 5. The Unity replay starts winding at 1.225 s. A different match at 1.675 s cracks one sleeve from 2 to 1 without shortening its track.

In the second and third recordings all ten sleeves are intact after the reveal. The first recording shows new cracks and debris during a later cascade. Their timing supports separate damage. It does not prove that the reference always protects every occupant for an entire combined blast.

### Fixed in the Unity project · Sleeve fragments over intact paper

The [earlier replay](Tracks/Frames/Before/Trial78.mp4) reproduces a separate timing error. A Rocket starts a Seeker while the Rocket is still moving. The Seeker's sleeve impact was scheduled about 10 ms **before** the roll started. Ten purple fragments appeared about 28 ms into the roll, in front of the drawing that still covered their source. A second early contact involved a Camera at the edge, which was already visible at that point.

[BoardPlayback](../../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs) and the [Turtle chain](../../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs) now hold follow-up damage to occupants under the sheet for the 0.19-second winding period. The change uses the same duration as the renderer. The original model events, pin damage, powers and projectile paths are preserved.

In the [corrected replay](Tracks/Frames/After/Trial78.mp4) the first sleeve fragments appear about 228 ms into the roll, after the paper has cleared. [The before and after frames](Gallery.html#fix) were recorded at 120 Hz in the Unity Editor. [All 183 model routes](Tracks/Tracks.json) matched the background worker and no subsequent contact started before the end of the wind. The Android playthrough used the earlier build. This final timing change has Unity Editor and managed coverage only.

## Reference sequences and difficulty

[All 26 original screenshots](Gallery.html) were checked against the capture journal. Each sequence starts with the opening and ends when the paper is gone. Different player choices and refills make the overall opening turn a poor test by itself.

| Route | Attached pins after successive moves | Reveal |
|---|---|---:|
| Recording 1 | 12 → 12 → 6 → 4 → 2 → 2 → 1 → 0 | 7 |
| Recording 2 | 12 through move 8 → 10 → 0 | 10 |
| Recording 3 | 12 → 12 → 10 → 8 → 2 → 1 → 0 | 6 |
| [Android solution](Sheet/Device.json) | 12 → 12 → 12 → 8 → 4 → 0 | 5 |

The first two recorded attempts lost. The third won in 19 moves. The Android solution used 14 of 23 moves with three power-up pairs. The [independent player study](../Difficulty.md) rates level 455 hard. In 180 attempts it won 43 times. All 137 losses had already removed the sheet and still had Syrup to spread. The sheet opened on move 6 at the median. These are automated play results.

## Recommended order of work

1. Count independent contacts at actual pin positions. Allow both Rocket payloads to follow a stacked pin line. Keep the existing five-Seeker rule. Retest the row-5 miss, vertical sweep and ordinary match controls before changing the effects.
2. Make the two heads at a site read as a stack. Keep the bridge, palette and brass fittings. Vary departure direction, increase the height of the pin arcs and give the two rollers more time to meet. Keep the reduced-motion option and the timing link between follow-up damage and the cover's exit.
3. Recheck all six Blueprint stages. The [isolated rule experiment](Experiment/README.md) reproduces the two decisive Rocket outcomes. All 18 original winning input sequences eventually become invalid on the changed boards. At 455 the median opening shifts from move 6 to move 12 among trials that reveal the sheet, and independent wins fall from 43 to 13 out of 180. [The contact audit](Contacts/README.md) explains the reach of the change. Establish new winning routes and reassess difficulty before adopting it.

The game retains the existing Blueprint pin rules, artwork, roll speed and trajectories. The only change to its presentation is the timing of follow-up impacts. The alternative damage and targeting rules run solely in the verification workspace. The supplied recordings are preserved.
