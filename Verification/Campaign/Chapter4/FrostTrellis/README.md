# Frost Trellis art and motion

Frost Trellis uses painted cyan glass with angled facets and aged bronze rails. The glass and crack textures now render at 224 pixels per pane. A narrow beveled joint gives each pane a defined edge, and the bronze still follows the wall’s outer contour. [Before and after](BeforeAfter.webp) · [Level 161 opening](../Gallery.html#level161) · [Level 169 opening](../Gallery.html#level169)

A shallow nick, a deeper fracture, and an open cavity show the three damage stages at board scale. The branches of the first crack extend farther across the glass and have brighter edges. A normal match on level 161 marks three panes. The healing prompt keeps those panes lit, and the next match away smooths the marks out. [First contact](Frames/Trellis-AdjacentMatch.webp) · [Android clarity comparison](Android/Clarity.webp) · [Healing tutorial](../PlayerReview/Tutorials/Screens/Level161-Step2.webp) · [Recovery](Frames/Trellis-AwayMatch.webp) · [Shallow](Frames/Trellis-SettledLayer3.webp) · [Deepening](Frames/Trellis-SettledLayer2.webp) · [Deep](Frames/Trellis-SettledLayer1.webp)

Light hits shed small chips. On the final hit, a bright fracture travels through the wall. Matching glass pieces split and fall, and small bronze offcuts peel away from the exposed rails. The large fragments pass behind surviving and refilling tiles. Larger walls use mostly fine chips near the revealed payload. [Current shatter review](Shatter/README.md) · [Shatter sequence](Shatter/Motion/Sequence.webp)

The reference counter falls while the ice is breaking on levels 165 and 169. Golden Heart now counts each scheduled pane break and credits the wall once. On level 169 the shield stays in place until its pane breaks, then the payload descends into its cell. The capture records an intermediate count of 35 and a final checkmark. The settled payload still has 15 eggs, 15 pumpkins, 44 Knights, and 44 soil cells. [Reference level 165, 9.0–9.75 seconds](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_acb9c791-4807-4bb5-b0f3-e5f39ba5db85/Video/MV237_20261130T030126_891867500_0001.mp4#t=9,9.75) · [Reference level 169, 6.25–9 seconds](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_ded6a31a-4862-4ca7-9106-976dede92b6e/Video/MV237_20261130T063033_300163900_0002.mp4#t=6.25,9) · [Counting](Frames/FrostPayload-GoalCounting.webp) · [Reveal](Frames/FrostPayload-Emerges.webp) · [Goal complete](Frames/FrostPayload-GoalSettled.webp)

Windows Unity 2022.3.62f3 passed the Chapter 4 model suite for all 50 stages. The original clarity pass verified the Frost sprite binding, local damage and healing, concealed contents, and HUD timing. The current shatter pass adds the fracture wave, the rail breakup, and the longer debris tail. [Original clarity evidence](Evidence.json) · [Current shatter evidence](Shatter/Native.json) · [Source and board audit](../ReferenceAudit.json)

One LDPlayer guest ran all 19 Frost stages at normal speed using one unboosted scripted touch attempt per stage. The two level 161 lesson moves cracked and healed the same three panes. The level 169 Bomb spent one move, cleared all 85 panes, and preserved the four other objective totals. The level 180 vault revealed its 18 panes before the Frost count started to fall. [Per-level playtest](Playtest.md) · [Android motion](Android/L169-CrispBombReveal.mp4) · [Device receipt](Android/Playtest.json)

## Level 198 staircase joins

The bronze trim follows the eight inside bends across the two six-pane walls. Each bend uses the same rail widths as the straight sections. The renderer follows visible panes in the same wall, so the outline updates as panes leave and the surviving wall keeps its own trim. [Before and after](Level198/BeforeAfter.webp) · [Opening](Level198/Trellis-StepJoins.webp) · [First pane breaking](Level198/Trellis-StepShatter.webp) · [Surviving wall](Level198/Trellis-StepSurvivor.webp)

The Unity GameplayScreen checked pixels at all eight corners, verified that a filled corner on level 169 stayed glass, and cleared level 198 in 12 of its 24 moves. The four-hit fixture changed the Frost goal from 12 to 6 and kept the lower staircase intact. [Native receipt](Level198/Evidence.json) · [Updated level in the gallery](../Gallery.html#level198)

Android QA build 9 reproduced the four Hammer hits through touch input on one LDPlayer guest. The Frost counter stayed at 12 during the first three hits and dropped to 6 on the fourth. The remaining wall kept its inside bends. [Android opening](Level198/AndroidOpening.webp) · [Android survivor](Level198/AndroidSurvivor.webp) · [Device receipt](Level198/Android.json)

## Runtime files

- Frost surfaces, cracks, and fragment art. [ChapterFourArtwork.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourArtwork.cs)
- Break motion, powder, and concealed tile descent. [ChapterFourEffects.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourEffects.cs)
- Visible goal accounting and payload drawing. [BoardPresentation.cs](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs)
- Healing lesson observation and input gates. [LaserOpeningGuide442.cs](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/LaserOpeningGuide442.cs) · [OpeningRamTutorialGraphics425.cs](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/OpeningRamTutorialGraphics425.cs) · [ChapterFourTutorialReview.cs](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourTutorialReview.cs)
- Native visual and gameplay assertions. [ChapterFourEffectReview.cs](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourEffectReview.cs) · [ChapterFourObstacleVerification.cs](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourObstacleVerification.cs)
