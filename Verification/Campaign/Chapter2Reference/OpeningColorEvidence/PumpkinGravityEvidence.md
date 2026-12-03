# Native Pumpkin gravity and recovered ordinary colors

23 November 2026. These are observations from retained Match Villains Android captures, not Unity or device tests of Heart of the Rain. Coordinates are zero based: columns run left to right and rows run top to bottom. `g/r/y/b` mean green/red/yellow/blue and map to the approved HOTR regular IDs `1/2/4/5`.

## Pumpkins visibly fall

Level 62's first guided swipe exchanges the red tile at `(3,5)` with yellow at `(3,6)`. It completes four yellows across row 5, columns 1-4, and leaves a vertical Rocket at `(3,5)`. In the settled after-frame, columns 1, 2 and 4 each have their original four-Pumpkin roof shifted from rows 0-3 into rows 1-4. The new top cells are blue, green and red respectively. All 32 Pumpkins remain on the goal counter. This is direct evidence of existing Pumpkins falling into ordinary vacancies, rather than being fixed stops.

Level 84 supplies an independent example. Its first swipe exchanges green `(2,4)` with yellow `(2,5)`. The exact colors complete horizontal YYYY across row 4, columns 0-3, and a green 2x2 across columns 2-3, rows 5-6. The settled frame contains a vertical Rocket at `(2,5)` and Winged at `(2,6)`. These are settled positions; the screenshot does not isolate their creation cells or the intervening cascade timing. Roof Pumpkins occupy formerly ordinary rows 4-6 afterward, while the Pumpkin goal remains 20. Both the intact and damaged appearances are visible after settling.

These observations support Pumpkin fallability in the reference chapter. They do not establish that Pumpkins can be swapped, dictate a new rule for unrelated blockers, or recover the reference's hidden refill sequence. The source evidence itself does not authorize an invented initial power.

## Exact ordinary colors applied

| Level | Ordinary pocket | Exact top-down rows | Entry power granted |
| ---: | --- | --- | --- |
| 79 | Columns 3-5, rows 3-7 | `ggb / ybg / yby / byg / ggy` | None |
| 84 | Columns 0-4, rows 4-9 | `yygyr / yrygy / bbggr / ggyrr / grbbg / ygyyr` | None |

The Level 79 video briefly shows all 15 ordinary tiles before the event chest replaces five of them with Winged powers. [The extracted full frame](L79_PreEvent_10.05.png) at the requested 10.05-second offset recovers the five previously obscured originals: `(3,3)=g`, `(5,3)=b`, `(3,4)=y`, `(3,5)=y`, `(5,5)=y`. The event replacements are excluded from the authored clean definition. Level 84's opening has all 30 ordinary colors unobscured.

The late extractor now retains these colors and their provenance. Only Layout079/084 and Draft079/084 were regenerated. A comparison with the byte-preserved drafts under `.runtime/Chapter2Reference/BeforeRecovered79And84` confirmed that `initialTiles` is the only changed top-level field. Masks, obstacle placements and HP, goals, moves, seeds, and every other metadata field remain unchanged, and both initial power arrays remain empty. [Static conversion receipt](RecoveredColorConversion.json); [Machine-readable source observations](OpeningColorsAndPumpkinGravity.json).

## Source fingerprints

| Source | SHA-256 |
| --- | --- |
| [L62 before](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261118T001549_213224900_BS_L062_TutorialYellowFour_before.png) | `da2d2cab00f491b79861e688b43236627b085255abd8e38bd81f4c3331c6e0cb` |
| [L62 after](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261118T001555_134323700_BS_L062_TutorialYellowFour_after.png) | `1b35df81833e7222ea4f4fd72b031ae847d4d40a2c2fecca51657eac3ddd79d5` |
| [L84 before](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_8072e26a-2a2e-473e-82f4-95f824e43c38/Screens/20261120T021315_957896400_L084_Opening.png) | `f4de228f4ca450dc85cfc31f6e0bc48f020f3e64c0d98652d2f94b443cbb62bc` |
| [L84 after](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_8072e26a-2a2e-473e-82f4-95f824e43c38/Screens/20261120T021353_920207900_L084_M01_FourYellowUnderPumpkins_after.png) | `764e2bbbb55a0ae1c5b0ad30c612a3bdffd8d2bd2c9811216e92baf01a1c1bdc` |
| [L79 original entry video](../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_0203ba59-4688-4f5b-a8e4-a217ec6d55bf/Video/MV237_20261119T053719_499893900_0001.mp4) | `303fb03a4852960b0974c17cc3c2367dbbf520abee97e3eba6bd1b00807332fe` |
| [L79 clean frame at 10.05s](L79_PreEvent_10.05.png) | `7dd8905fad6e43aca2ea92215f967f7900c7b7db5e42e412c7fb1782569acf68` |
