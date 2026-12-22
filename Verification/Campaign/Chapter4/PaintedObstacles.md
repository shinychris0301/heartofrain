# Chapter 4 painted obstacles

The art takes its cues from Golden Heart’s Jewel Locker, Volt, Seed Launcher, and Rain Coil. Warm metal bevels, faceted glass, carved wood, and colored enamel tie the three new obstacles to the rest of the board. The layout, hit counts, and spawn rules use the existing campaign definitions. [Opening gallery](Gallery.html)

![The three painted obstacles on the Unity GameplayScreen](PaintedObstacles.webp)

## Frost Trellis

The painted pane combines cyan glass, fine frost, and bronze leaf inlays. Narrow glass joints and sharper angled facets define each pane, and the bronze follows the wall outline. Each hit leaves a local fracture. When a wall breaks, large faceted shards drop, smaller splinters travel outward, and pale powder lifts. The Frost goal counter follows the pane breaks. [Before and after](FrostTrellis/BeforeAfter.webp) · [Frost motion](FrostTrellis/FrostMotion.mp4) · [Level 169](Gallery.html#level169)

## Blossom Reel

Carved walnut, a jade faceplate, and a copper spring frame the coral flower. A warm glint follows the crank as the spring compresses. On discharge, the flower leads the wave down its lane and a petal settles into each new bed. [Current Reel review](BlossomReel/README.md) · [Level 182](Gallery.html#level182)

## Watch Lantern

Mint glass identifies a ready Lantern, and closed shutters show a stun. The amber window casts a beam that suspends the held power above a pool of light. Bronze and glass fragments scatter when the Lantern reaches its exit. [Current Lantern review](WatchLantern/README.md) · [Level 185](Gallery.html#level185)

## Art prompts and implementation

The three ImageGen prompts used Golden Heart’s own Chapter 3 artwork as style references. The following are the prompt briefs used to produce the final sprites.

| Asset | Prompt brief | Golden Heart style references |
| --- | --- | --- |
| Frost Trellis | Paint a square, front-facing game sprite of thick cyan ice in an aged bronze frame. Use faceted blue glass, satin highlights, fine inner frost, and teal botanical corner inlays. Keep the shape readable at small tile sizes. Place it alone on transparent alpha. | Jewel Locker and Volt |
| Blossom Reel | Paint a transparent sheet of three disconnected, right-facing game parts. Use a carved walnut housing with a jade face and brass hardware, a copper spring around an enamel shaft, and a coral flower with layered petals and gold stamens. Keep the three connectors on a common axis. | Seed Launcher and Jewel Locker |
| Watch Lantern | Paint three copies of a frontal bronze-and-teal lantern on a transparent sheet. Keep the same ring, arched window, botanical accents, and base. Show mint light, brighter amber light, and closed shutters. | Rain Coil and Jewel Locker |

Nine centered 256-pixel source sprites supply the live board, goals, and movement, including the petal bed and petal objective. The Frost source is remapped into 16 board variants at 224 pixels per pane according to the wall’s neighboring panes. The Lantern’s amber window is painted, and the capture beam and floor light are drawn by the board renderer. [Painted PNGs](../../../Unity/Assets/HeartOfTheRain/M46/Resources/HOTR_ChapterFourPaint) · [Sprite bindings and glass](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourArtwork.cs) · [Motion and debris](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterFourEffects.cs)

## Verification

The initial Unity 2022.3.62f3 paint review verified seven painted sprite bindings and captured 34 checked stills and 102 motion samples. The petal artwork pass verified the two additional sprites and the live objective binding. The layout audit matched all 50 chapter openings and 4,311 playable cells. [Frost receipt](FrostTrellis/Evidence.json) · [Reel receipt](BlossomReel/Evidence.json) · [Petal artwork review](BlossomReel/README.md#petal-bed-artwork) · [Lantern receipt](WatchLantern/Evidence.json) · [Source audit](ReferenceAudit.json)

The same Unity build passed all six guided gestures and four retry checks across the chapter’s obstacle tutorials. The first-visit cards on levels 161, 181, and 185 displayed the new artwork. [Tutorial screenshots and receipt](PlayerReview/Tutorials/README.md)

The Android QA build passed four touch-input encounters at normal speed on one LDPlayer guest. Level 161 cracked and healed the expected panes, level 169 revealed all concealed objectives, level 182 placed 24 petals, and level 185 released the original caught Rocket. [Device receipt and screenshots](PaintedDevice.json)
