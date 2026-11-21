# Review 325 — reference-informed crate stages and darker obstacle art

## Cause and design decision

The first Review325 pale teal crate revision rendered its one-hit (`crate_1`) state as a nearly empty frame. Level 17 starts with one-hit crates, so most of the opening row looked hollow on the realme. This did not match the retained Match Villains capture, where a one-hit crate remains a filled wooden block. The Level 3 research also documents reinforced crates losing metal straps before the plain crate is removed. We use that visible progression without copying the reference sprites: HP3 has two slate-blue bands, HP2 has one, and HP1 is a full walnut-and-amber wooden crate. The crate HUD icon uses the same HP1 body.

The crate palette is darker and warmer than the superseded pale art. A hit at HP3 or HP2 now sheds a matching metal-band fragment; the final plain-crate hit uses wood fragments and the matching broad wood burst. The row impact still caps debris at three pieces per crate. The Spirit Box intact and opening sprites use deeper teal and sapphire with warm ivory; its separate white ghost stays bright enough to read during the rising flight. Obstacle HP, goals, scoring, saved attempts, and payouts are unchanged.

The active sprites and preserved GUID bindings are in `Unity/Assets/HeartOfTheRain/Gameplay/Art/Review325/Resources/HOTR_Obstacles325/`, `M48/M48Chapter01Boards.asset`, and `M48/M48GameplayUIAssets.asset`. The debris switch is in `M46/Runtime/GameplayVisualR1.cs` and `M46/Runtime/BoardPresentation.cs`.

## Verification

- `Verification/Evidence/Review325/ObstacleArt325_DarkerChecks.json`: Unity 2022 focused check passed. All active body/HUD/resource bindings resolve. Each crate stage is more than 65% opaque; slate-band coverage descends from 18.16% to 10.02% to zero. Metal fragments on reinforced hits, wood fragments on final hits, crate burst, Spirit Box open/close, ghost flight, finite box burst, and prefetch passed.
- `Verification/Evidence/Review325/Android/BuildDarker/BuildReceipt.json`: isolated Unity 6 Android development preview built on E: with zero errors and warnings. It is `com.heartoftherain.integration324`, not the release package.
- `Verification/Evidence/Review325/Android/realme-darker/Review324_DeviceChecks.json`: realme RMX3938 GameplayScreen Level 17 ran with 30 moves, 29 crates and 25 Spirit Boxes. The free Ram and 12 accepted actions reached Win with 18 moves left, zero vacant active cells after the settling checks, and zero managed errors or exceptions. `Review324_opening.png`, `Review324_crate_impact_late.png`, and `Review324_ghost_rise.png` are equal-device captures of the current preview. The opening shows full wooden blocks; the impact shows matching wood debris; the ghost is legible above the opened boxes.

## Limits

The realme scripted preview exercises the Level 17 one-hit crate opening and final break. The HP3-to-HP2-to-HP1 strap progression is checked by Unity's active renderer and sprite coverage, but was not played on the phone in this review. This is local source plus a separate development preview, not a signed RuStore update or hosted catalog change. The full art overhaul and human difficulty review remain separate work.
