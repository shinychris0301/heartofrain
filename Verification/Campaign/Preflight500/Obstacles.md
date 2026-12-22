# Obstacle review for build 425

**Hold the release.** There is a confirmed pin contact discrepancy on level 455. The animation data prepared for swaps also differs from the full-board calculation on 129 levels. The current APK contains both issues. All the counts below refer to build 425 or to a replay of its gameplay assembly before Android linking.

## The pinned Blueprint on level 455

[Unity opening](file:///F:/HOTR_BuildTemp/Preflight500Release/ScreenRun/Openings/L455.png) · [Player recording and reconstructed moves](../Chapter10/PlayerReview/Level455/Gallery.html) · [Controlled Rocket tests](file:///F:/HOTR_BuildTemp/Preflight500Release/ReleaseChecks/Row/Row455.json) · [Seeker delivery tests](file:///F:/HOTR_BuildTemp/Preflight500Release/ReleaseChecks/Payload/Payload.json)

The opening has 23 moves, a nine-column by ten-row board and 40 exposed cells. The sheet covers columns 5–9. Twelve heads share six positions in column 5, in the first three and last three rows. The target counters agree at 14 Golden Eggs, ten Emeralds, three Cameras, two bottles and 90 floor cells. Rows here run from top to bottom.

| Input | Recording | Build 425 |
| --- | --- | --- |
| Attempt 1, move 5. Tap the left Rocket of the pair in row 5 | The two row-9 pins stay in place | The first Rocket takes one, the second takes the other and the sheet opens. Matching all 40 exposed cells after refill reproduces the error. |
| Control with one Rocket in row 5 | No independent recording for this variant | One distant pin still comes off. A Rocket on row 9 also takes one, and two on row 9 take both. |
| Attempt 2, move 10. Golden Seeker and vertical Rocket | Both deliveries use column 5. All ten remaining heads release | The two landings in column 5 reach the remaining pins and open the sheet. |
| Attempt 3, move 4. Two Golden Seekers | Six visible flights leave two of eight pins | Five flights leave three pins. Five is the approved Golden Heart rule. |
| Attempt 3, moves 5 and 6. Matches by the remaining pins | Two heads become one, then zero | Both reconstructed moves agree. The last pin can come off without a power-up. |

[HitBlueprint](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterNineObstacleRules.cs#L250) applies a local pin check to Seeker payloads. The other branch accepts a contact on the sheet and chooses the nearest remaining head. A hit on blank paper can therefore eject a pin several rows away. Debris then appears at that head. Adding particles at the blast would leave the underlying early reveal in place.

I replayed 60 attempts on each of the 14 Blueprint boards in both QA and release assemblies. The per-event results agreed byte for byte. Of 821 ejections attributed to straight Rocket steps, 463 occurred outside the row or column of the Rocket. These came from 294 of 840 attempts. Of 7,111 match-step ejections, 4,202 were farther than one orthogonal cell from a removed piece. The match measure uses the closest removal in the step and is a screening test. A single move can affect several pins.

The 14 flagged levels are 405, 410, 415, 425, 430, 435, 445, 450, 455, 465, 470, 480, 490 and 495. On 455, 15 of 40 Rocket ejections missed their lane, and one was eight rows away. All 60 attempts opened the sheet. Only 12 won, and the 48 losses all left floor coverage unfinished. The [per-level pin report](BlueprintContacts.csv) separates geometric flags from the recorded control. The original game's complete rules for overlapping hits remain uncertain.

The dark teal paper, brass frame and bridge illustration fit Golden Heart. On 455 the paired red heads are staggered inward, while the reference heads line up along the edge. The lowest pair touches the corner flourish. Straightening the pairs and clearing the ornament behind them would make the hit positions easier to read. On [405](file:///F:/HOTR_BuildTemp/Preflight500Release/ScreenRun/Openings/L405.png) the three independent sheets and nine heads per sheet read clearly. Preserve the three separate sheets.

**Retest before changing pin rules.** Check single and paired Rockets across blank rows, stacks on the same lane, adjacent matches, wide attacks, Seeker payloads and reveal order. The [earlier local-contact experiment](../Chapter10/PlayerReview/Level455/Experiment/README.md) invalidated 18 saved winning routes. Recheck all affected levels with replacement routes and fresh difficulty trials before adopting any change.

## Swap playback

The gameplay model emitted 87,240 steps. The screen combined them into 43,262 presentation phases. Comparing those two totals directly would misclassify legitimate overlapping animations. The [playback test](CheckPlayback.cs) instead calculates the queue that the screen uses. That calculation reproduced the observed phase count in all 500 stages.

For 7,237 eligible swaps I compared the result of using the complete level with the result of copying its data twice, as the [live worker](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs#L108) does. In **744 swaps across 129 levels**, the two paths diverged. The first detected difference per swap was a change in 321 fall sequences, 194 phase clocks, 185 phase counts, 33 track timings and 11 lists of created pieces. These are differences between two internal calculations. The count does not establish that a player saw 744 distinct defects.

* On 23 Turtle levels the worker lost the rule enabling the rolling sequence. For example, on level 324, turn 14, the normal calculation gave seven phases and the worker produced 27. The sums of scheduled durations were 21.22 and 57.68 seconds. Actual elapsed playback time depends on overlapping animation and device speed. Level 431 is also affected.
* Created pieces differed on levels 303, 330, 340, 358, 360, 372, 395 and 443. The code deciding which new anchors to animate checks the chapter. The swap copy omitted the chapter 7–9 markers.
* Retaining those three markers left 74 differing swaps. Retaining sheet geometry resolved four more, on levels 405, 415, 435 and 445. Preserving the earlier chapter identity and reference flags resolved the other 70. Falling pumpkins are one example where the level version affects whether a piece is considered mobile.

[All levels and phase counts](Playback.csv) · [Individual differences](PlaybackDifferences.csv) · [Proposed code change](PlaybackGeometry.patch) · [Isolated compilation and check](ProbeProposal.py)

The proposed change preserves immutable identifiers and version fields. It copies Blueprint geometry for chapter 9 as well as chapter 10. The isolated method matched the full-board calculation on all the compared swaps, including motion coordinates, delays, launch and arrival clocks, tracks, petals, winter events and created piece identities. The test compiled the proposed method outside the app and called the assembly's internal vault reader through an adapter. **The patch is unapplied.** Its visual result still needs a native build and device comparison, especially on 324, 405, 431 and 445. It does not change hit selection.

## Mechanic coverage

The [family ledger](Families.csv) lists every authored obstacle family, its observed event count and controlled Seeker results. Event levels include objects revealed or generated later. The numbers below are from the Android assembly replay of the actual Unity winning inputs. Damage records, spawned objects and credited goals are different measures. An event count alone cannot verify the visual quality of every impact.

| Family or layer | Behavior and evidence |
| --- | --- |
| Crate and flower bed (`violet`) | 5,487 crate and 3,051 flower-bed damage records. The checks include layers, removal and settlement after gravity. |
| Safe, Color Vault and coin | 188 safe contacts, 945 vault damage records and 1,215 coin contacts. Direct Seeker landing on a closed Safe or vault is ineligible. Unlocking and payload release are separate checks. |
| Emerald | 2,824 contacts across 76 levels. Covered Emeralds must wait for the sheet to open. The 455 recording does not determine the subsequent refill sequence. |
| Spirit box and Rainlight cabinet | 3,315 Spirits and 1,664 lights credited. Quotas, color-specific lights and owner footprints matter when more than one projectile arrives. |
| Laser barrier and Knight (`ironseal`) | 239 Laser and 1,457 Knight damage records. The level 30 guided opening and the 405 covered Knights are included. |
| Patterned Egg and Pumpkin | 2,243 Egg and 4,092 Pumpkin damage records. Egg counters are separate from nest rewards. Check falling Pumpkin motion after the proposed copy fix. |
| Turtle (`millcart`) | 1,271 travel steps across 76 levels. The model reaches the exits. The swap playback issue above can break the intended rolling timeline. |
| Camera and binding | 304 body hits, 559 binding contacts and 76 collections. Bound powers and free powers are distinct targets. |
| Syrup bottle and floor | 324 bottle damage records and 108 collections. The trials also checked supported floor transport counters and layer integrity. |
| Sword rack | 3,260 Swords collected. On 431 the 80-Sword objective remained unfinished in every ordinary trial. |
| Rain Coil and Volt | 3,233 Coil contacts and 2,682 Volts collected. Charging, tile launch, collection and an exhausted reservoir's continued occupancy are separate events. |
| Seed Launcher and Kingfisher Sculpture | 440 hits for 110 Launchers and 2,409 for 803 Sculptures. The former shares a 2 × 2 owner and the latter has three direct-hit carving stages. |
| Jewel Locker | 1,024 jewels credited. Level 145 used the guided Rocket gestures. A shining locker also supplies a Golden Seeker. |
| Frost Trellis | 1,446 panes credited and 272 repair steps. Missed moves can mend a pane before a group breaks. |
| Blossom Reel and petals | 1,195 Reel damage events and 2,805 petals collected. The HUD starts at zero while a reel can still produce petals. |
| Watch Lantern | 84 deliveries and 78 relight steps. The lit state affects horizontal power capture. |
| Spring Reservoir, capsule and fish | 756 reservoir hits, 378 generated capsules, 756 exposed fish and 756 fish credited. The dispenser, capsule and fish each have their own state. |
| Snap Bloom and Briar Plate | 98 capture steps and 1,256 Blooms collected. The 422 plate collections followed 844 damage events. Raised thorns need power contact. |
| Linen Sprout (`mummy`) | 4,449 damage events and 1,483 collections. Check newly revealed and falling sprouts after the playback correction. |
| Crowned Guardian and Rose Jewel Case | 2,368 Guardian hits and 1,184 collections. The replay logged 88 key releases or contacts and 35 case collections. The glass itself is not a direct Seeker target. |
| Storm Bell | 665 damage records and 133 collections. Five hits charge and release a cross strike. The reference does not reveal the full destination-selection formula. |
| Snow and Snowman | 1,416 snow collections, 1,332 Snowman changes and 325 growth steps. The reference does not reveal all regrowth tie-breaks. |
| Blueprint | 225 pins and 29 sheet releases across the winning run. See the controlled discrepancy above. |
| Coop, hen and Golden Egg | 237 nest-change steps across 24 levels and 692 Golden Eggs collected. Empty nests block cells. The trials checked the shift at move settlement and the egg counter. |

## Effects and targeting

The full campaign used 21 pair identities when horizontal and vertical Rockets are tracked separately. A separate controlled survey covered all 13 Seeker input types on 500 openings, 500 later positions and 27 controlled Camera states. The QA and Android build outputs matched the retained [Seeker survey](../SeekerReview/Coverage/README.md) byte for byte. There were 52,225 assigned flights across 13,340 inputs, including 498 pin landings, no bare-paper landings and no missed available alternatives under the survey rules. Empty coops, stationary Turtles and unavailable repeated destinations do not behave like fresh targets.

There were 3,476 generator emission records in the Android assembly replay. In the [level 455 motion sample](file:///F:/HOTR_BuildTemp/Preflight500Release/ScreenRun/Motion455-3-48.png) an egg is visibly leaving a hen and the pin fragments are at the top of the sheet. The [level 201 sample](file:///F:/HOTR_BuildTemp/Preflight500Release/ScreenRun/Motion201-2-48.png) shows charge indicators and matched tile debris. These selected frames establish visible feedback at those instants. Most of the campaign used accelerated playback. The full motion of every generation and destruction effect has not been compared frame by frame.

Reference records include the [chapter 2 comparison](../Chapter2Draft/Review051_072/README.md), [Coils and Launchers](../Chapter3/README.md), [Trellis and Reels](../Chapter4/README.md), [Reservoirs and Blooms](../Chapter5/MechanicsReview.md), [Sprouts](../Chapter6/README.md), [Guardians and Cases](../Chapter7/README.md), [Storm Bells](../Chapter8/ObstacleStudy.md), [Snow and Blueprints](../Chapter9/ObstacleStudy.md) and [Hens and nests](../Chapter10/README.md).
