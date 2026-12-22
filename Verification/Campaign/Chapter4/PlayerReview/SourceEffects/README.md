# Chapter 4 obstacle sources and impacts

| Level | GameplayScreen evidence |
| --- | --- |
| 151 | A Rain Coil releases Volts on visible rose-colored trails. Each Volt arrives at its own cell, scatters crystal facets and settles into a playable tile. [In flight](Frames/Volt-InFlight.webp) · [Landing](Frames/Volt-Landing.webp) |
| 152 | Seed Launcher pods leave distinct sockets. Their trails lead to the actual damage cells, where brass and enamel fragments scatter. [Volley](LauncherMesh/Launcher-PodWake.webp) · [Impact](LauncherMesh/Launcher-PodContact.webp) |
| 153 | The last Spirit collection retires the chest bank. A Knight stays behind its chest until the retirement event, when wood and brass pieces fly off. [Before the reveal](Frames/SpiritBox-BeforeReveal.webp) · [Knight reveal](Frames/SpiritBox-KnightReveal.webp) |
| 160 | Sandstone chips scatter as the final Kingfisher is freed. The Camera releases lens and brass fragments from its 2×2 footprint. [Carving](Frames/Kingfisher-SandstoneScatter.webp) · [Camera](Frames/Camera-LensScatter.webp) |
| 189 | A lit Coil cap identifies a reservoir that can still charge. Its cap goes dark and the casing dims once the Coil supply is exhausted. [Ready](Frames/Coil-ReadyToCharge.webp) · [Spent](Frames/Coil-Spent.webp) |

During the Level 151 Volt-release replay, the texture cache could evict the goal sprite and leave a bare count in the HUD. The board now retains imported goal art while the HUD uses it. At matching playback positions, the area that displays the Volt icon contained zero pink pixels before the fix and 1,389 after it. [Before and after](VoltGoalTexture.webp)

The Launcher could log a geometry error when a loaded pod first appeared. The collar now uses the tight mesh of its painted brass rim. The rendered volley also checks the separate cutouts used for flying fragments. [Launcher mesh check](LauncherMesh.json)

The source recordings show individual Volt arrivals, a pod volley toward distinct targets, and material debris on the first carving impact. Chapter 4 preserves the game’s painted rose quartz, brass, enamel and sandstone. The Level 153 source frames show the last Spirit clearing to expose Knights on the left bank. [Source footage and impact observations](../../../Chapter3/Effects/Review.html) · [Level 153 opening and reveal references](../../sources151_175.json)

The checked frames come from the live Windows Unity GameplayScreen using deterministic gameplay actions. A verified late Level 189 checkpoint supplies the Coil exhaustion case. The tests sample the actual flight and creation positions, check that a hidden Knight stays concealed until the chest releases, and require visible fragment draws. [Frame manifest](Frames.json) · [Unity capture runner](../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourSourceImpactReview.cs)

The native model also replayed levels 151, 152, 160, 186, 190 and 200 with a checkpoint restore after each move. It checked Coil charges, 45 Volt flights, twelve pod impacts, three full-bottle discharges, five destroyed Camera footprints and 115 Jewel Locker collections. A legal branch on level 200 showed that tapping a caged power keeps the move counter intact. An adjacent match released the power, and the next tap activated it. The source recording shows that same release and activation sequence. Exact target preference when several powers are available remains unisolated. [Native model results](Mechanics.json) · [Level 200 recorded inputs](../../../../Evidence/MatchVillains237/Derived/L200_A2_CageAndPowerReview/Observation.json)
