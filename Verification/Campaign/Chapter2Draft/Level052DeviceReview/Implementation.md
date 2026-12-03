# Level 52 implementation

The owner approved Level 51 Build051G4 on 24 November 2026. This change carries its Turtle artwork and mechanics into Level 52, whose unchanged reference formation contains three actors rather than one. Level 53 remains outside this implementation and requires approval of 52.

Production changes are limited to seven paths:

- `Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs`: accept `turtleRollVersion=1` only for the reviewed single-Turtle 51 or three-Turtle 52 definitions. Older unflagged definitions retain their path.
- `Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs`: enable the existing composite Turtle/power/gravity compiler for the scoped Level 52 flag.
- `Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs`: preserve Level 52's flag and geometry in the detached background playback job.
- `Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs`: on Level 52, identify a body-hit clock by actor ID and source ID together. A single power's hits on three actors no longer overwrite each other's start times. Level 51 keeps its preceding lookup path and exact tested outputs.
- `Verification/Campaign/Chapter2Reference/convert_layouts.py`: preserve the explicit Turtle version flag for 51 and 52 when regenerating reference definitions.
- `Verification/Campaign/Chapter2Draft/C02_L052.json` and `Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L052.json`: add only `turtleRollVersion=1`; masks, obstacle placement/HP, opening colors, moves, seeds and other mechanics are unchanged.

No artwork or existing metadata changes are needed. The existing idle, retracting and shell resources from approved Level 51 supply all three actors and the goal/introduction bindings. Eggs use the existing Chapter 1 resources. [55 production/art/data bindings](SourceManifest.json) and [preservation audit](Preservation.json) record the exact inputs and unchanged assets.

Model/services continue to own movement, damage, delivery, goals and action costs. The playback compiler and presentation only schedule and draw that model result. Each distinct match or direct body hit can trigger the current-row pass. Match-damageable targets receive one strike; destruction permits continued movement, survivors stop it and power-only targets block without a strike. A power-up item is consumed and triggered once at contact while the pass continues. Unsupported pieces retain existing gravity/refill behavior.

The source's opening three seven-egg passes reach 53 eggs. Normal cascades from the retained local seed then leave 47 eggs and trigger one actor again under a distinct match. Tests separate this source wave from the settled result instead of suppressing a valid cascade or changing the seed. Exact private reference refill/RNG equivalence remains unproven.

New native and Android tools are staged under `Verification/Tools/ChapterTwoAndroid20261124`, with actual native fixtures imported into the canonical Editor verification folder. The Android observer binds each pose to its actor's draw ID and unique actual SpriteRenderer, checks complete prepared queues and source clocks, and persists diagnostic captures after command playback. Recorded/synthetic fixtures remain separate from the natural board. Existing-egg motion obligations come from exact native replay witnesses: authored seed 52017 has none; the two retries have three and one respectively.

[Current tests, actual screen captures and material limits](README.md) · [Comparison](Comparison.html) · [Owner approval of 51](../Level051DeviceReview/Approval/OwnerApproval.json)
