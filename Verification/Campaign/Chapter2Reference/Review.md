# Levels 51–100: reference boards and updated gameplay artwork

26 November 2026. The levels 74–100 artwork review updates the Knight, Sword Rack and sword in the garden palette. Prelevel screens now show the correct Knight and all five objectives on levels 75, 80 and 90. [Per-level openings and clears](../Chapter2Draft/AssetReview074_100/Levels.md) · [Artwork and interaction checks](../Chapter2Draft/AssetReview074_100/README.md)

26 November 2026. All 22 levels from 51 through 72 match their owner-approved definitions and all 66 approved replays still clear. Levels 57, 71 and 72 use approved layout variations. Levels 58, 61, 65 and 68 match the recorded structure and differ in ordinary starting colors. [Approved-level comparison](../Chapter2Draft/Review051_072/Comparison.html) · [Changes from the reference and replay results](../Chapter2Draft/Review051_072/README.md)

26 November 2026. The current review for levels 73–100 includes corrected opening pieces and soil, updated obstacle behavior, 28 new Unity screenshots and replay checks. The sections below record the earlier chapter integration. [Current comparison](../Chapter2Draft/Comparison.html#level73) · [Current verification](../Chapter2Draft/ReferenceReview073_100/README.md)

23 November 2026. The local Unity campaign has been extended to Level 100. The fifty Chapter 2 definitions use the archived reference masks, obstacle formations, counts and move budgets, with uncertainties recorded in individual source ledgers. This work also corrects the older artwork reported during implementation. The published RuStore build is unchanged.

[Review the actual Unity opening of each level beside its reference](../Chapter2Draft/Comparison.html) · [Run instructions](../Chapter2Draft/README.md) · [Reference findings](../Chapter2Draft/MatchVillainsStrategyStudy.md)

## Correction to existing obstacle artwork

Three reference-only paths were bypassing the approved Chapter 1 renderers. Their board cells and objectives remain authored data; the following changes select the current visual components.

| Obstacle | Corrected Chapter 2 presentation | Principal files |
| --- | --- | --- |
| Grass and flower beds | Connected green grass from Review 413; two-hit beds retain the approved Review 447 flower → grass stages, current goal icon and leaf debris. | `M47/Runtime/ConnectedGrassBed413.cs`, `GameplayScreen.cs` |
| Emerald pillars | Continuous Review 417 rods, fixed grinders, Review 419 purple casing and staged chips. Arbitrary lengths and reversed horizontal/vertical placements retain their authored anchors. | `M47/Runtime/EmeraldColumnVisual417.cs`, `M46/Runtime/EmeraldColumns417.cs`, `M48/Runtime/AdvancedObstaclePresentationPure.cs`, `M46/Runtime/BoardPresentation.cs` |
| Large Safe | Approved teal-and-gold wooden artwork under the existing `HOTR_Safe416/Safe` resource and GUID. Its frame, folding doors and color counter fit the reference 5×5 and 5×6 footprints. | `M47/Runtime/SafePresentation416.cs`, `SafeCounter280.cs`, `GameplayScreen.cs`, `M46/Runtime/M46AtlasBank.cs` |

Crate HP1–3, Rainstone Eggs, Spirit Boxes and colored Cabinets already selected the current approved resources. Their existing PNGs and metadata were retained. The [initial read-only audit](CurrentGameplayArtAudit.json) records the resource paths, GUIDs and hashes; its findings describe the state before these corrections. The [preservation audit](PreservationAudit.json) confirms that all 56 retained Chapter 1 definitions and all 15 audited approved PNG/meta pairs remain byte-for-byte unchanged.

The [live GameplayScreen artwork report](../Chapter2Draft/ReferenceParity/UpdatedArtGameplayScreen.json) passed 289 checks across all 50 actual 720×1600 openings, with zero missing-material magenta pixels. It checks the instantiated components, their textures, HUD bindings and actual PNG GPU readback. The [capture manifest](CaptureManifest.json) ties every displayed opening to the current definition, screenshot and 73 renderer/art/catalog hashes. The separate [emerald fixture report](Emerald417/Verification.json) passed 1,087 native checks and 28 actual GPU frames across all nine pillar levels, including exposed and shortened stages. These isolated fixtures are distinct from the full GameplayScreen captures.

The [complete capture log](CaptureUpdatedArt50.log) also records actual Level 51/52 clears and both authored retries on Levels 52, 60, 75 and 100. Extra native screenshots show the [Level 95 wooden doors parting](../Chapter2Draft/Screenshots/Level95SafeOpening.png), the [Level 55 wooden doors parting](../Chapter2Draft/Screenshots/Level55SafeOpening.png), their revealed model payloads and the [Level 62 Pumpkin motion](../Chapter2Draft/Screenshots/Level62PumpkinFall.png). Screenshot requests pause presentation during readback; they do not change the model result.

The final sequence review also found a texture lifetime bug: the atlas cache evicted the new reference Safe resource while its direct mesh still used it. The same Level 55 route displayed no frame before the fix and correctly parted wooden doors afterward. `GameplayScreen` now retains the existing reference Safe and flower material textures through the bank's existing external-texture API. The cache budget and artwork remain unchanged. [Native before/after captures, cache diagnostics and passing retention assertion](SafeTextureRetention/evidence.md)

## Reference data and new obstacles

`Layouts/Level051.json` through `Level100.json` contain top-down source grids, actor footprints, source paths and hashes. `extract_early_layouts.py` and `extract_late_layouts.py` retain the extraction decisions; `convert_layouts.py` maps those grids into the runtime coordinate system and the approved four regular colors. The [source hash audit](SourceHashAudit.json) matches all 82 referenced source bindings across the fifty ledgers.

The definitions live in both `Verification/Campaign/Chapter2Draft/C02_L051.json` through `C02_L100.json` and the main `M47/Data/Levels/` directory. `M48Chapter01Boards.asset` contains the first fifty approved assets followed by these fifty boards. Integration checks preserve the original first fifty asset references and contents.

New transparent resources are separate from approved Chapter 1 artwork. [ArtManifest.json](ArtManifest.json) records all fifteen PNGs, GUIDs, alpha metadata and 256-pixel Sprite import caps. [ArtPrompts.md](ArtPrompts.md) records available generation prompts and provenance. `M46AtlasBank.cs`, `ChapterTwoReferencePresentation.cs`, the gameplay HUD and localized obstacle introductions bind these resources.

The versioned model changes in `BoardModel.cs`, `AdvancedObstacleRulesPure.cs`, `ReferenceEggReserve.cs` and `ChapterTwoReferenceVaultPure.cs` implement:

- Armadillo row sweeps through mixed obstacles, braking on surviving blockers, falling and bottom delivery. The exact Level 51 and 52 guided openings have native model and Play Mode evidence.
- Two-hit Pumpkins that fall into cleared cells; power-only Knights; four-hit 2×2 Cameras; and three-hit Syrup Bottles whose final contact clears their row or column and creates coverage at the vacated source cells.
- Shared 2×2 Sword Rack state: one opening contact, then ten individually collected swords. Existing colored Cabinets and reservoir Spirit Boxes retain their approved interactions.
- Exact deferred vault contents and a finite fifty-egg reserve on Level 98. Model goals, checkpoint recovery and spawned/remaining accounting include content that is not yet visible.
- Top-entry refill across separated mask regions, concealed Pumpkins beneath beds, reference casing variants, protected/timed floor and existing Guardian Seal direction rules where the reference requires them.

The recovered Level 79 and 84 ordinary colors and native Pumpkin gravity proof are documented in [OpeningColorEvidence](OpeningColorEvidence/OpeningColorsAndPumpkinGravity.json). Event-granted powers have not been silently converted into default inventory. Regular IDs 0 and 3 remain excluded; purple obstacle variants remain independent.

## Progression and saved state

`App/Profile/Runtime/CampaignProgression.cs`, `PlayerProfile.cs`, `PlayerProfileHost.cs`, `VersionedLevel117.cs`, the local event bounds, `HomeLevelFlow.cs` and the gameplay Continue clamp now support the local 100-board catalog. An old completed Level 50 save advances to 51. Completed Level 100 displays the future frontier 101 without reserving an unavailable board.

The [native file-profile suite](../Chapter2Draft/ReferenceParity/Progression/Progression.json) passed 81 checks through 100 using isolated E: profiles. It covered inventory persistence and distinct Rocket/Bomb debits, retries of the same durable commands, continuation and saved attempts, interruption/loss/refund, a lost acknowledgement after a committed win, duplicate reward prevention, an active local Cup spanning 50→51, and recovery of an archived Chapter 1 definition. The passing run needed zero transient I/O retries. [Progression review](ProgressionReview.md)

## Verification evidence and release limits

The [final archive audit](../Chapter2Draft/ReferenceParity/ArchiveFinal.json) passed all 50 fresh openings, all 50 exact checkpoint/RNG round trips and all 50 unaided all-goal clears within their native move budgets. It independently replays retained routes against the current definitions and removes stale fingerprints. Search is offline verification against the actual BoardModel and may inspect future refills; its wins do not establish human difficulty.

Additional native suites cover the reference obstacles, source interactions, custom vaults and the finite egg reserve. The [latest obstacle suite](../Chapter2Draft/ReferenceParity/PumpkinGravityModelsFixed.log) includes the exact Level 62 guided match, its twelve identified falling Pumpkins, three top births, unchanged 32-Pumpkin goal and vertical Rocket. The [source suite](../Chapter2Draft/ReferenceParity/BottleAxisAfterPumpkinGravity.log) passed 36 checks, including Level 73's recorded two Bottle column clears and 79→63 egg result. The [egg reserve report](../Chapter2Draft/ReferenceParity/EggReserve.json) passed 953 checks, including 123 checkpoint round trips. The [custom vault suite](../Chapter2Draft/ReferenceParity/VaultFinal2.log) passed 16 checks. Logs retain both earlier failures and their later passing reruns; an earlier attempt is not presented as current proof.

Material remaining limitations:

- Camera capture, cage target selection and release timing remain unisolated. Four-hit clearing and visual stages are implemented; capture gameplay is not implemented.
- Level 95's first fifteen-Leaf lock is directly observed. Later twelve-Heart and eight-Sun values are working counters from the recording, not proven full phase quotas; those configured phases remain provisional.
- Exact later RNG/refill and egg-birth weights, native power targeting, the final Syrup Bottle cork detail and equivalent human difficulty remain unverified. Unknown opening colors and authored-power provenance are marked in the per-level ledgers.
- The hosted backend catalog/verifier still supports fifty levels. Local catalog integration is not a backend deployment.
- Level 51-only Build051D is now installed and tested on LDPlayer, with exact source/pixel parity, actual OS input and all three current-seed clears. It awaits owner approval before Level 52. Physical-phone, later-level Android and RuStore acceptance remain open. [Level 51 device review](../Chapter2Draft/Level051DeviceReview/README.md) · [Android build/cache history](../Chapter2Draft/ReferenceParity/Android/Preparation.md)

All engine work used the canonical Unity 2022.3.62f3 project on E:. Earlier draft definitions and route archives are recoverable under `.runtime/Chapter2Reference/`. The canonical engine, approved Chapter 1 assets and their GUIDs were not upgraded or redesigned.
