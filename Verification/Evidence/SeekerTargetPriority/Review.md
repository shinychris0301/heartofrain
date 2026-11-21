# Rain Seeker and Golden Seeker targeting

21 November 2026 · Unity 2022.3.62f3

The live planners formerly ranked obstacles ahead of all other occupants, then relied on distance and spread. A distant regular tile could beat another power-up, and a Safe could absorb a flight without losing a lock. The shared priority now selects a damageable obstacle, exposed soil the impact can clear, a power-up available to trigger, or a regular tile, in that order. The landing search excludes the takeoff area, delivery jars, protected and already queued powers, and missing board cells. Existing flight counts, contact timing, and distinct Rocket lanes still apply.

`LivePowerPlan.cs`, `ReviewPlan.cs`, and `GoldenSeekerComboPlan.cs` apply the shared priority to the solo and combined flights. `BoardModel.cs` and `AdvancedObstacleRulesPure.cs` supply eligibility from the board's hit rules. The obstacle art and all 50 level definitions were preserved. The editor regression covers both Seekers, all eight combinations, reload, obstacle damage, soil and power chaining. The older alternation suite now uses allowed opening actions, including guided tools and authored opening power-ups.

| Native check | Result |
| --- | --- |
| [Seeker targeting](Final/TargetPriority/Checks.json) | 163 checks passed. |
| [Mixed swaps and protected power-ups](Final/MixedPower/Mixed_Swap_Checks.json) | 4,113 checks passed across 360 mixed swaps. |
| [Seeker bounds](Final/Bounds/Checks.json) | 241 checks passed. |
| [Alternating Seeker creation](Final/Alternation/Native.json) | 68 checks passed, including allowed opening actions across all 50 levels. |
| [Floor transport](Final/FloorTransport/NativeChecks.json) | Contact and landing regressions passed, including the Level 4 clear at its authored seed. |
| [Campaign](Final/Campaign/NativePlayerDiagnostics.json) | All 50 openings and verified clears, including 47 at their authored seeds. The 300 sampled attempts settled with zero model faults. This run used the new Level 33 recording and sampled replacement wins for 11 other levels. |
| [Level 33 dedicated clear](Campaign/Level33/NativeChecks.json) | Cleared all 100 spirits and 45 soil cells in 14 moves, with six remaining. |

Signed Android build `0.9.171` (code `354`) includes all five Seeker source changes. The package contains the new IL2CPP targeting methods, and all 50 level definitions match build 353. It installed in place on the realme Note 60x and opened at Home with the Level 31 save intact. The scoped startup log contained zero runtime errors. Seeker activation was tested in Unity. Android coverage for this build was package verification, upgrade, and startup. [Verified APK](../RuStoreFull354/VerifiedApk.json) · [Packaged targeting](../RuStoreFull354/PackagedUpdate.json) · [Phone install](../RuStoreFull354/RealmeRelease/Install354.json) · [Home capture](../RuStoreFull354/RealmeRelease/Home354.png)
