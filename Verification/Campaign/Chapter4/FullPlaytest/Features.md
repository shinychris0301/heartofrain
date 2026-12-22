# Chapter 4 obstacle and feature verification

The current Golden Heart Unity project was tested with Unity 2022.3.62f3. The authored data and source audit passed for all 50 stages and 4,311 playable cells. The board masks, obstacle footprints and orientations, move limits, and goals match the recorded opening evidence. The level audits record the evidence for concealed layers and identify reconstructions that remain inferred. [Opening gallery](../Gallery.html) · [Per-level source audit](../ReferenceAudit.json)

## Gameplay and presentation

| Feature | Level and scope | Evidence |
| --- | --- | --- |
| Opening and checkpoint integrity | All 50 stages ran on their standard seed and both retry seeds. Each opening had a valid first action, matched its catalog identity, and restored its exact checkpoints before and after that action. | Native catalog verification |
| Deterministic completion | All 150 published routes still cleared their objectives within 4–25 moves. The recheck restored 1,986 exact checkpoints, checked 101,647 refills and 2,340 gap crossings, and reproduced every published route result. | Native route recheck |
| Rendered openings and clears | Current GameplayScreen captures show openings for levels 151–168. The same run cleared levels 151–167 with their standard-seed routes in 209 total moves. The follow-up replay paused at level 168 to free host capacity for the LDPlayer playtest. | Native rendered replay |
| Frost Trellis | L161 verifies local pane cracks and one-stage recovery after a paid move that misses the damaged pane. Distinct impacts can deepen the same crack. Finishing a pane shatters its connected wall. The HUD counts individual cleared panes during playback and after settling. | Native board and playback verification |
| Frost Trellis reveal | L169 starts with four Bombs and 85 ice cells. The lower Bomb clears that wall and reveals existing objectives. The board keeps 15 Eggs, 15 Pumpkins, 44 Knights, and 44 soil cells. | Native board and checkpoint verification |
| Adjacent Trellis panes | L198 exercises straight pieces, turning corners, intersecting panes, and adjacent groups. The rendered check confirmed that the first six panes break over 0.270 seconds while the HUD drops from 12 to 6. The neighboring Frost Trellis stays intact. The L169 reveal separately verified an ordered 0.670-second sweep over all 85 panes. | Combined effects receipt |
| Blossom Reel | L181–182 verify one step of winding per qualifying hit, a single discharge through the lane, and subsequent petal collection. L182 has 24 crates and 24 petal beds at 39 moves after the guided swipe. The render check detected all 24 beds beneath gems, and the same painted icon appeared in the preview and gameplay HUD. The wave can charge a Coil and continues past it. Covered petals require a subsequent hit. | Native board verification and combined effects receipt |
| Watch Lantern | L185 verifies side capture, blocked taps and swipes without move debit, release after a direct hit, and a possible recapture after the next paid move. The warm beam, suspended power, and pool of light indicate a hold. Shared holds retain the suspension while one Lantern still holds the power. Reduced Motion has a static hold pose. | Native board verification and combined effects receipt |
| Watch Lantern delivery and Jewel Lockers | L190’s last Locker collection retires the bank and lets all three Lanterns descend to their exits. Each Lantern counts toward the goal at its exit. | Native board verification and combined effects receipt |
| Rain Coil and Volt storage | L151 verifies individual Volts in flight and on arrival, including replacement of an existing tile. L155’s Volt Safe requires 18 Volts and reveals ten coin tiles. L189 shows the exhausted Coil with a dim casing and unlit cap. | Native board verification, source mechanics, and source impacts receipts |
| Seed Launcher | L152 and L186 cover pods reaching their target cells. The painted collar stays within its mesh. The visual check samples release, trails, target contacts, and brass/enamel debris. | Source mechanics and source impacts receipts |
| Spirit Chest and Kingfisher | L153 checks that the final Spirit collection opens the chest bank with the Knight still concealed until that event. L160 checks the sculpture break with sandstone fragments. | Source impacts receipt |
| Syrup Bottle | L152 checks that the finished bottle discharges along the full active part of its authored lane. | Source mechanics receipt |
| Camera | L160 and L200 check fragments at the camera footprint and model rules for power damage, complete 2×2 clearance, and an adjacent-match cage release followed by activation. | Source mechanics and source impacts receipts |
| Refill and falling powers | L151 checks the independent regular-tile and Knight refill lanes. L157 checks Turtle and gap geometry. L160, L170, L180, and L195 check Guardian beam direction and interception. | Native board verification |
| First visit and booster guidance | L161 and L185 use two guided swipes. L181 and L182 use one. The fixture checks that rejected gestures and attempted tool use retain moves and stock, and that retries restore ordinary controls. No free Hammer, Axe, Ram, or Atlas tutorial is authored in this range. The Hammer can collect a petal bed with no tile above it. | Tutorial receipt |
| Starting booster stock | L161 defers Rocket and Orb until the second step. L182 defers Rocket until the discharge. Pending delivery survives checkpoints, and the stock is debited once. L169 disallows optional starting powers while its opening has no regular tiles. | Native board and profile verification |
| Chapter boundary and rewards | L150→151 checks access to Chapter 4. L200 verifies first-clear finale eligibility, chapter chest payment and confirmation, and the Chapter 5 preview at the campaign frontier. Duplicate claims preserve a single grant of 1,000 coins and three of each starting booster and each in-level tool. The Chapter 4 title agrees with Journey in all five supported languages. | Native profile, Journey, and localization verification |

## Focused Android checks

The stocked Android fixtures confirmed the deferred Rocket and Orb on L161, the restricted starting-power preview and lower Bomb on L169, and the winding and discharge on L181–182. On L182 all four in-level tools consumed their own stock and kept 39 moves available. The L151 Continue checkpoint survived cold launches before and after the local coin debit. A separate 13-move L200 clear reached the finale, chapter chest, and level 201 frontier. Two cold launches recovered the progress and rewards following a native startup crash and one timeout. [Focused feature checks and issue](README.md#focused-ldplayer-feature-checks) · [Receipts](LDPlayerFeatures.json)

## Reference limits

The recordings conceal 67 initial regular tile colors. Knight reserves on levels 151 and 172 and parts of the soil placement on levels 154, 167, 174, 178, and 193 are inferred from the recorded reveals. The supplied footage establishes lateral Watch Lantern capture and leaves behavior when several targets qualify or when a power sits below the Lantern unresolved. The exact Camera target preference among several eligible powers also remains unconfirmed. The Frost Trellis recordings confirm local cracks and healing. The Blossom Reel recordings confirm winding and discharge. Hit rules for unrecorded power combinations remain unresolved. Golden Heart keeps its existing behavior in those cases. [Chapter data reconstruction](../README.md) · [Frost Trellis sources](../PlayerReview/FrostTrellis.md) · [Blossom Reel sources](../PlayerReview/BlossomReel/README.md) · [Watch Lantern sources](../PlayerReview/WatchLantern/README.md) · [Camera sources](../PlayerReview/SourceEffects/README.md)

Unity opening and checkpoint tests exercise the live board model. Rendered fixtures use the real GameplayScreen with controlled moves and selected checkpoints to make the individual effects repeatable. Chapter reward assertions use a local profile service fixture. The LDPlayer attempt evidence concerns Android touchscreen events, visible Android behavior, and the app lifecycle. The deterministic routes demonstrate that the three configured seeds are solvable. Player difficulty was assessed from the separate attempt samples. Shop, Leaderboard, Teams, and event timers use demo data in this build.

## Current native evidence

The verification logs, full-resolution 720 × 1600 captures, and summaries are in `E:/HOTR_BuildTemp/Chapter4FullReview/Native`.

| Receipt | Result |
| --- | --- |
| `AuthoredLevels.log` and `ReferenceAudit.log` | Author check passed. The source audit matched all 50 openings and 4,311 playable cells. |
| `VerifyChapterFour.log` | Passed 50 sets of three opening seeds, the initial action and checkpoint checks, the obstacle suite, first-visit gating and localization, and profile settlement. |
| `SourceMechanics/Unity.log` | Passed six recorded routes with 171 Coil contacts, 45 Volt flights, 12 pod flights, three full-bottle discharges, five Camera footprint retirements, five cage releases, and 115 Jewel Locker collections. |
| `Tutorials/Unity.log` and `Tutorials/TutorialOverview.webp` | Passed 50 stage scans, six guided gestures, and four retries. |
| `Effects/ChapterFourEffects.json` and `Effects/EffectsOverview.webp` | Passed 45 rendered Frost Trellis, Blossom Reel, Watch Lantern, and Jewel Locker captures. |
| `SourceImpacts/SourceImpactFrames.json` and `SourceImpacts/SourceImpactsOverview.webp` | Passed 14 rendered captures of emissions, damage effects, and restraint release. |
| `Routes/Unity.log` and `RecheckedRoutes` | Reproduced all 150 published route results with the same actions, definition hashes, final states, and board fingerprints. |
| `ScreenRoutes/ScreenRoutes.json` and `ScreenRoutes/Paused.json` | Verified 17 completed rendered replays. The current native replay paused at 168 while the Android pass continued. |
