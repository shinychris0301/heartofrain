# Review 147 — victory presentation handoff

## Defect and cause

On a normal level win, `HomeLevelFlow.TryShowCompletion` started the M68 victory animation and exposed Home in the same frame. The M68 opening is transparent until its scrim reaches near-full opacity, so the player saw Home briefly before Dariya appeared, then Home again after the animation.

## Change

- `VictoryCelebrationPlayer` accepts a presentation-only callback and invokes it once after the opening scrim reaches at least 0.95 opacity. The settled gameplay screen stays beneath the transparent opening; Home is prepared behind the covered celebration.
- Completion hides the gameplay screen before removing the celebration canvas, including when playback is skipped or ends early. The Chapter finale keeps its existing opaque handoff.
- The native Editor smoke test now checks the normal, reduced-motion, skip, and Chapter handoff order. Rewards and attempt settlement remain in the model/service path.

## Verification

- Native Unity 6 Editor Play Mode: `PASS_NATIVE_M68_PLAY_SMOKE`; checks include no immediate Home handoff, one handoff after scrim coverage, reduced motion, skip, and Chapter finale. See `Verification/Evidence/Review147/M68_Play_Smoke.json`.
- Signed, non-development Android sandbox `0.9.159` built with zero errors and three existing Yandex dummy-ad warnings. Build receipt: `Verification/Evidence/Review147/AndroidBuild159.json`.
- Installed in place on connected realme `RMX3938RU`; prior Home progress and wallet remained. A natural Level 2 completion was recorded at 30 fps. The captured frames show board → Dariya celebration → Home, with no visible Home frame before celebration and no board frame after it. Short device clip: `Verification/Evidence/Review147/Level2VictoryTransition159.mp4`.

## Limits

This verifies the normal Level 2 win on one physical device and the animation lifecycle in native Editor Play Mode. It does not constitute a 50-level visual sweep or a physical-device Chapter finale test. Existing purchase/provider release gates are unaffected.
