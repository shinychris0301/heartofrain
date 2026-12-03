**Chapter 2 runtime verification — 23 November 2026**

The runtime uses the live M46 model and M48 partials in Unity **2022.3.62f3**. New reference behavior is scoped to `chapterTwoReferenceVersion == 1`; existing Chapter 1 definitions and asset GUIDs are retained.

| Native check | Result | Evidence |
| --- | --- | --- |
| Current obstacle, casing, gravity and checkpoint regressions | PASS | [Latest Unity log](../Chapter2Draft/ReferenceParity/PumpkinGravityModelsFixed.log) |
| Exact Level 62 first swap | Twelve intact Pumpkins fall one cell; three ordinary tiles enter from the top; all 32 Pumpkin goals remain; a vertical Rocket is created | [Model snapshots, motions and checkpoint](../Chapter2Draft/ReferenceParity/Level62PumpkinGravity.json) |
| Syrup Bottle axis discharge and Camera rules | PASS, 36 checks | [Latest Unity log](../Chapter2Draft/ReferenceParity/BottleAxisAfterPumpkinGravity.log) |
| Exact Level 73 opening | Bottle columns remove 16 eggs: 79 → 63. Only four source floor cells are added; refill leaves legal play | [Discharge contacts and checkpoint](../Chapter2Draft/ReferenceParity/Level73BottleAxisOpening.json) |
| Approved Emerald artwork, casings, reversed actors and retirement | PASS, 1,087 checks and 28 actual GPU frames | [Unity log](../Chapter2Draft/ReferenceParity/ApprovedEmeraldGPU.log), [GPU report](Emerald417/Verification.json) |
| Final current-definition campaign archive | PASS, all 50 fresh openings, exact checkpoints/RNG and unaided all-goal wins after the Pumpkin, Bottle and casing corrections | [Canonical native archive report](../Chapter2Draft/ReferenceParity/ArchiveFinal.json) |
| Finite Level 98 Egg supply | PASS, 953 checks, 42 top births, 48 collections and 123 checkpoint round trips | [Native report](../Chapter2Draft/ReferenceParity/EggReserve.json) |
| Durable progression through Level 100 | PASS, 81 checks using isolated file profiles; zero transient I/O retries in the passing run | [Native report](../Chapter2Draft/ReferenceParity/Progression/Progression.json) |
| Earlier saved-definition compatibility run | PASS, 795 checks across all 50 Chapter 1 levels | [Unity log](../Chapter2Draft/ReferenceParity/SavedDefinitionVerified.log) |
| Source and approved-art preservation | All 56 retained C01 definitions and all 15 audited PNG/meta files unchanged | [SHA-256 audit](PreservationAudit.json) |

The runtime changes cover mixed Armadillo sweeps, power/coin exchanges, falling two-stage Pumpkins, concealed Pumpkin payloads, shared Sword Racks, Syrup Bottle discharge, Cameras, color-lock Vaults, finite Egg supply, top-entry refill across gaps, covered-bed transit, Guardian interception and authored-power retries. Rewards and mutations remain in the model transaction. Discharge contacts are recorded in `BoardStep.obstacleContacts`; animation callbacks do not apply damage or rewards.

The final native Level 55 sequence exposed cache eviction of the active wooden Safe texture. Reference Safe and flower mesh textures now use the bank's existing external retention contract; no new texture or larger budget is introduced. The same seven-action route visibly restores the frame and doors after the fix, and a native retention/readback assertion passes above the unchanged 128 MiB cache cap. The managed texture wrapper stayed truthy before the fix; the evidence records actual cache removal and lost pixels. [Controlled before/after proof](SafeTextureRetention/evidence.md)

The real GameplayScreen capture runner now verifies the active grass/flower, Emerald and wooden Safe components, approved Chapter 1 Ghost/Cabinet/Crate texture bindings and HUD artwork. It also decodes each actual 720 × 1600 PNG to check dimensions and missing-material regions. Its per-level result is written to `Chapter2Draft/ReferenceParity/UpdatedArtGameplayScreen.json` during the refreshed capture run.

The final canonical archive was revalidated after the latest Pumpkin gravity correction. The refreshed capture receipt separately establishes the final rendered artwork. These checks establish native Editor model and rendering behavior, not Android acceptance, private refill-RNG parity or human difficulty.
