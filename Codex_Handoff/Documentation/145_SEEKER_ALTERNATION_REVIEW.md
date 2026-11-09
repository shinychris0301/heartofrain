# Review 145 — Seeker creation during gameplay

## Finding and rule

The live M46 board model always returned power ID 11 (Rain Seeker) for a 2×2 square. Power ID 16 (Golden Seeker) was available from pre-level stock and review placement, but had no match-creation path. The owner requested that both appear during play and suggested alternation.

Each square-created Seeker now alternates **Rain → Golden → Rain** within one level attempt. Only a Seeker actually created increments the sequence. A new attempt starts with Rain; a settled-board checkpoint saves the next position. Higher-priority Orb, Bomb and Rocket recipes are unchanged. Starting boosters do not advance the sequence. Golden keeps its existing two-flight activation; Golden + Golden remains an unsupported swap.

## Changes

- `M46/Runtime/BoardModel.cs`: select ID 11 or 16 at actual square-power birth.
- `M46/Runtime/BoardContinuation.cs`: persist and restore the per-attempt sequence; old version-1 checkpoints default to Rain for their next square birth.
- `Verification/Editor/SeekerAlternation145Verification.cs`: native sequence, checkpoint, mixed power swap, animation binding, Golden activation, unsupported pair and 50-board smoke checks.
- Current gameplay spec, handoff, and signed sandbox build harness updated.

## Verification

- Native Unity 6 Editor: `Verification/Evidence/SeekerAlternation/Native.json` reports 66 checks passed; first/second/third births were 11/16/11; all 50 authored opening boards accepted and settled a legal swap.
- Existing mixed power-swap suite: `Verification/Evidence/SeekerAlternation/Mixed_Swap_Checks.json` reports 4,113 checks passed, including 360 protected mixed-swap births.
- Signed non-debug Android sandbox v154: zero build errors, three existing IL2CPP large-method compile advisories; SHA-256 `ddb23cd08aa06c108da7af256dded838f6f9017ebe83f762cbca07b69ef424f6`. Installed over v153 on realme RMX3938RU; package reports versionCode 154, app launched, Level 12 Home progress and wallet remained visible.

## Remaining limits

The model and creation clip were tested natively, but two naturally created Seekers were not yet captured during Android gameplay. The owner deferred the separately pinned Windows server replay worker because the installed direct-play APK resolves gameplay locally. Do not enable this mechanic in a server-managed release until its worker uses the same rule. Alternating in the stronger Golden Seeker may change level difficulty, so extended campaign balance play remains needed before a public release.
