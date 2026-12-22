# Obstacle checks for levels 401–450

## Rain Keys in the Snow

In the [level 450 recording](../../../Evidence/MatchVillains237/Derived/Campaign401_500/ObstacleSequences/Level450_DataKeys.json), each key has a visible head in column 7. Its left half stays under Snow in column 6, even after a Rocket removes the Snowman. The complete key lifts when the last cover clears. During the recorded final cascade, the top case awards its gem before the lower case opens.

Two defects broke that sequence. [The reveal calculation](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterSevenObstacleRules.cs) accounted for solid obstacles, soil and petals but missed Snow on a gem or empty cell. The key could reach the dial before the hit that freed it. [The key drawing code](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterSevenPresentation.cs) could also draw the tip above intact Snow.

The revised calculation waits until the last Snow impact on the key's own cells. The renderer hides only the covered segments and raises the whole key for the existing 0.32-second flight. The level definitions, moves, item counts and reward rules are unchanged.

| Interaction | Previously | Now |
|---|---|---|
| [435, move 2](RainKey435.mp4), lower key | Began lifting 0.05 s before the match | Clears at 0.05 s and reaches the dial at 0.37 s |
| [450, move 13](RainKey450.mp4), upper key | In combined power playback the key and dial both triggered at 1.168 s. The Snow remained until 1.713 s | Clears at 1.713 s and reaches the dial at 2.033 s |
| 450, Hammer on exposed Snow above the top key | The case opened at 0.32 s before the Hammer struck at 0.80 s | The head stays visible and the tip stays hidden until impact. The case opens at 1.12 s |

Times in the table are relative to the start of the corresponding phase. The [capture records](RainKeys.json) identify the exact moves, seeds and phase clocks. Each normal-speed clip contains 32 frames at 24 fps from Unity 2022.3.62f3 GameplayScreen, starting shortly before contact. The [mechanics test](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterNineMechanicsReview.cs) checks the Hammer sequence, visible key parts, one jewel collection and exactly one removed key. A separate managed review of all three opening seeds at 435 and 450 checked 15 lifts in both the resolved moves and combined playback.

## Coverage of the rest of the chapter

* The [opening gallery](../Gallery.html) and [obstacle study](../ObstacleStudy.md) pair the supplied footage with the original project art. The Snowman and flat Snow are separate layers. A hit on the figure alone leaves the Snow objective unchanged. A last pin uncovers only its own Blueprint and leaves the contents intact. The [430 recording](../../../Evidence/MatchVillains237/Derived/Campaign401_500/ObstacleSequences/Level430_Blueprints.json) shows the separate Laser and Watch Lantern reveals.
* The [per-level results](ObstacleContacts.csv) cover 5,357 fresh-board tool requests. The checks use each active cell for the Hammer, each distinct column for the Axe, each distinct row for the Ram and one Atlas per level. The 5,180 accepted requests spent exactly one item. The 177 unavailable requests kept the charge. No tool consumed a move or advanced Snowman growth.
* On the eight Blueprint levels, the review tested three opening seeds and six starting-power configurations. The 144 checks combined a starting grant, Atlas, an explicit reshuffle and checkpoint restoration. Covered pieces retained their identities, coordinates, colors, hit points and power state. They could neither swap nor activate. The 24 concealed tiles at 430 were protected by their Blueprint wrappers.
* A further 27 stress attempts at each level mixed legal swaps, power taps, random tools and interruptions. All 1,350 attempts ended in a win or move exhaustion. The 30,316 accepted actions included 1,780 power-pair swaps and 6,104 mid-attempt restores. The review counted 47,900 Snow, growth, pin and sheet events across the tool probes and stress attempts. The checks compared Snow removals with collections, pin counts with releases and covered cells with their previous state.

The [probe](ObstacleContacts.cs) runs the compiled board assembly in a managed .NET process. Its [receipt](ObstacleChecks.json) includes the source, runtime assembly, level and result hashes. These stress attempts test integrity and do not estimate player win rates. Their counts are separate from the Unity footage and Android sessions.

The reference does not reveal the exact selection algorithm for Snowman regrowth or tied pin contacts. The existing model resolves regrowth after cascades, although some recorded growth overlaps falling pieces. The [level 448 recording](../../../Evidence/MatchVillains237/Derived/Campaign401_500/ObstacleSequences/Level448_PairedLuckySnitches.json) shows six visible flyers. The project keeps its specified five Golden Seekers for that adjacent pair.

## Reproduction

Run one Unity stage at a time from the project root on E: with the project closed. The managed probe uses the runtime assembly compiled by Unity.

```powershell
$review = 'Verification/Campaign/Chapter9'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run_review.ps1" -Stage Mechanics
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/PlayerReview/capture_rain_keys.ps1"
$env:TEMP = (Resolve-Path '.verification-cache/Chapter9/Temp').Path
$env:TMP = $env:TEMP
./.venv/Scripts/python -B "$review/PlayerReview/package_rain_keys.py"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/PlayerReview/run_obstacles.ps1"
```
