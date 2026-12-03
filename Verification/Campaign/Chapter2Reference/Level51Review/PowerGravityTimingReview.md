# Level 51 power hits and gravity timing

The owner reported delayed obstacle movement after power hits and movable pieces suspended after their support cleared. The Level 51 review remains open until the corrected playback is tested on the installed app. Build051E is a failed timing/rotation baseline, not acceptance.

## What the reference establishes

[The frame-by-frame source review](ReferencePowerTiming51/SourcePowerGravityTiming.md) binds the retained Level 51 clips, original presentation timestamps and 19 frame crops.

- Ordinary refill descends in one column while a Rocket and a winged power are still travelling elsewhere. Gravity does not wait for every power-up in the whole chain to finish.
- A plain crate remains fixed above two empty cells, supporting the animal above it. The reference permits anchored crates over holes.
- In the final TNT sequence, the animal's support disappears before its descent. The observed unsupported dwell is approximately 0.303–0.465 seconds. Falling overlaps remaining effects; the clip does not establish an instantaneous fall or a universal fixed delay.

The last damaging pass through the measured refill cell, offscreen spawn start and whether the final TNT directly hits the animal remain uncertain. Implementation must preserve the observed local ordering without claiming private engine timing or exact later RNG parity.

## Reproduced implementation defects

[The native baseline](Turtle51/TimingBaseline/Report.json) replays actual authored actions 4 and 7 in Unity 2022.3.62f3 and exports raw/compiled phases, contact footprints and route clocks. These are analytical playback samples, separate from GPU frames.

`cartTravel` splits the old contiguous power/refill group. A child whose parent precedes a roll can consequently receive its model trigger time as a fresh delay in a later group. Match-to-roll and roll-to-gravity boundaries also withhold the existing local refill scheduler. In action 7, the compiled actor fall begins at 13.7023 seconds, while its last path-release marker is 3.7219 seconds. Some intervening actor activity is legitimate; the difference is a diagnostic of the sequential schedule, not permission to ignore those dependencies. The largest child clock difference is 9.0604 seconds.

[Build051E's Android report](Turtle51/Device/Build051E/BaselineSummary.json) preserves three successful natural clears and the subsequent failed repeated-route rotation check. No component case was completed before that failure. Two one-cell rolls in the unrecorded authored repeat showed retraction and emergence but no observed rotated shell frame. The recorded run also clipped one roll's visible states. PNG readback and encoding overhead must be separated from production timing; the final harness will retain strict per-activation observations while limiting representative readbacks.

The [normal-speed Android video](Turtle51/Device/Build051E/Authored8_NormalSpeed_BaselineE.mp4) and [coarse navigation sheet](Turtle51/Device/Build051E/CoarseTimeline/ContactSheetSmall.jpg) retain the visible empty-board hold. Sheet timestamps are rounded navigation samples, not precise event measurements.

## Correction under verification

The scoped Level 51 model now compacts falling pieces and refills reachable entrances between completed power activations while child powers remain queued. An existing survivor can therefore enter the next Rocket's lane and receive its hit. Queued power sources keep their firing cells until activation; matches remain deferred until that queue resolves. This deliberately changes post-hit states and refill consumption; the old Build051E routes are superseded. The opening definition is unchanged.

The compiler keeps one chain clock across rolls, intermediate falls and delivery. It dates actual gravity routes, stitches ordinary tile identities across successive falls, and delays a later contact until its target reaches the modeled cell. Prior occupied paths and local Turtle approach clearance prevent clipping; future hits no longer impose a blanket hold on a newly opened lane. Raw power activation IDs provide authoritative witnesses for the first and second hits. The source-shaped native fixture proves the same Sun ID falls and is removed by the child Rocket, with an unflagged legacy control.

Presentation follows each dated fall and roll, including a Turtle that falls and rolls again within one chain. Short retraction, rotation and emergence states retain visible samples across a late frame. A tile born and consumed inside the same composite now receives a motion-witnessed body even though neither endpoint snapshot contains it. The live worker captures the Level 51 flag, and both resource planners preload all three Turtle textures. These caller, resource and transient-body paths are tested explicitly.

The native model suite passes 1,201 checks; the separate chronology suite passes 70. Fresh authored/retry clears require 9/8/5 moves with exact checkpoint/RNG restoration. This does not equate their later random tiles with the reference's private generator. The source does not establish continuous collision or every converted sub-payload's internal scheduling within one compound plan; those contacts retain their existing group rules.

The full GPU/GameplayScreen checks and replacement Android run remain the acceptance gate. No Level 52 work or owner approval is claimed.
