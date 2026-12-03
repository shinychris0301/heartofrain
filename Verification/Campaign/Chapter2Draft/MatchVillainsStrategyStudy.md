# Match Villains Levels 51-100 reference implementation study

23 November 2026. The current Chapter 2 definitions were rebuilt from retained Match Villains Android openings, revealed boards, action journals and videos. The previous original cart courses, Cistern boards, wider masks and retuned move limits described by this file are superseded. Their study was preserved under `.runtime/Chapter2Reference/PreviousDocs/MatchVillainsStrategyStudy.before-reference.md` before this rewrite.

The current work targets the reference's visible board masks, obstacle counts, placements, multi-cell footprints and move budgets. It does not establish identical hidden refill generation, event entitlements, every contact rule or human difficulty. Current compiled/rendered verification and remaining release work belong to [the chapter README](README.md) and its linked receipts; this study deliberately does not repeat a solver total while verification is running.

## Evidence and coordinate conversion

The [50 layout ledgers](../Chapter2Reference/Layouts/) retain top-down cell grids, symbol legends, source paths and SHA-256 fingerprints, screenshot center/pitch geometry, multi-cell actor footprints, floor seeds or soil targets, and explicit uncertainties. `extract_early_layouts.py` and `extract_late_layouts.py` preserve the transcriptions. [convert_layouts.py](../Chapter2Reference/convert_layouts.py) converts row `r` to runtime `y = rows - r - 1`, expands actor footprints and verifies objective totals before writing the draft definitions.

A count of cells with observed regular colors is given below. It is not the number of ordinary tiles in every board: most covered contents are concealed, and some entry tiles were replaced by event powers. Known colors map only to Leaf1, Heart2, Sun4 and WaterDrop5. Unknown ordinary slots use a deterministic four-color completion that avoids pre-existing matches; those choices are implementation data, not recovered native colors. Recorded event powers are excluded from clean openings unless the ledger explicitly identifies a required visible opening body with unresolved provenance.

## Current masks and objectives

Each level number links to its source ledger. The objective column describes collection goals: for example, 40 swords means four ten-sword racks, and 16 lights means four four-light cabinets. Footprints and coordinates remain in the linked grids and actors. `coverage` and `soil` are distinct floor modes.

| Level/source ledger | Columns x rows / active cells | Moves | Reference objectives | Observed regular-color cells |
| ---: | --- | ---: | --- | ---: |
| [51](../Chapter2Reference/Layouts/Level051.json) | 9 x 9 / 81 | 23 | 44 crates; 1 Armadillos | 36 |
| [52](../Chapter2Reference/Layouts/Level052.json) | 9 x 9 / 81 | 40 | 74 eggs; 3 Armadillos | 4 |
| [53](../Chapter2Reference/Layouts/Level053.json) | 9 x 11 / 93 | 18 | 48 eggs; 21 crates; 3 Armadillos | 16 |
| [54](../Chapter2Reference/Layouts/Level054.json) | 8 x 10 / 76 | 18 | 32 lights; 4 Armadillos | 40 |
| [55](../Chapter2Reference/Layouts/Level055.json) | 9 x 10 / 90 | 21 | 18 coins; 10 crates; 44 eggs; 2 Armadillos | 15 |
| [56](../Chapter2Reference/Layouts/Level056.json) | 9 x 11 / 80 | 26 | 8 gem bars; 26 flower beds; 74 coverage | 9 |
| [57](../Chapter2Reference/Layouts/Level057.json) | 9 x 10 / 78 | 19 | 24 lights; 22 spirits; 20 eggs | 19 |
| [58](../Chapter2Reference/Layouts/Level058.json) | 9 x 11 / 97 | 20 | 32 crates; 6 gem bars; 93 coverage | 23 |
| [59](../Chapter2Reference/Layouts/Level059.json) | 9 x 10 / 90 | 22 | 45 spirits; 4 Armadillos; 57 beds | 20 |
| [60](../Chapter2Reference/Layouts/Level060.json) | 9 x 10 / 88 | 23 | 4 gem bars; 2 Guardian locks; 32 eggs; 2 Armadillos; 36 soil | 14 |
| [61](../Chapter2Reference/Layouts/Level061.json) | 9 x 9 / 69 | 24 | 42 Pumpkins | 0 |
| [62](../Chapter2Reference/Layouts/Level062.json) | 8 x 10 / 80 | 18 | 16 lights; 32 Pumpkins | 32 |
| [63](../Chapter2Reference/Layouts/Level063.json) | 9 x 9 / 77 | 21 | 27 Pumpkins; 30 crates; 27 soil | 20 |
| [64](../Chapter2Reference/Layouts/Level064.json) | 9 x 10 / 90 | 18 | 32 Pumpkins; 2 Armadillos; 40 beds | 15 |
| [65](../Chapter2Reference/Layouts/Level065.json) | 9 x 11 / 95 | 23 | 27 Pumpkins; 40 eggs; 2 Guardian locks; 92 coverage | 22 |
| [66](../Chapter2Reference/Layouts/Level066.json) | 9 x 10 / 84 | 20 | 16 lights; 35 spirits; 3 gem bars | 24 |
| [67](../Chapter2Reference/Layouts/Level067.json) | 9 x 11 / 87 | 24 | 28 crates; 4 Armadillos; 28 soil; 40 beds | 15 |
| [68](../Chapter2Reference/Layouts/Level068.json) | 9 x 10 / 74 | 19 | 50 eggs; 8 lights; 70 coverage | 7 |
| [69](../Chapter2Reference/Layouts/Level069.json) | 9 x 9 / 81 | 29 | 52 Pumpkins; 78 beds | 0 |
| [70](../Chapter2Reference/Layouts/Level070.json) | 8 x 11 / 88 | 35 | 36 crates; 1 Cameras; 56 soil | 32 |
| [71](../Chapter2Reference/Layouts/Level071.json) | 9 x 10 / 90 | 20 | 24 crates; 3 Syrup Bottles; 90 coverage | 60 |
| [72](../Chapter2Reference/Layouts/Level072.json) | 9 x 9 / 73 | 23 | 4 Syrup Bottles; 44 crates; 73 coverage | 18 |
| [73](../Chapter2Reference/Layouts/Level073.json) | 9 x 10 / 86 | 18 | 79 eggs; 2 Syrup Bottles; 86 coverage | 0 |
| [74](../Chapter2Reference/Layouts/Level074.json) | 9 x 10 / 90 | 22 | 2 Syrup Bottles; 40 lights; 30 beds; 90 coverage | 16 |
| [75](../Chapter2Reference/Layouts/Level075.json) | 9 x 11 / 95 | 23 | 6 gem bars; 2 Cameras; 2 Syrup Bottles; 19 crates; 95 coverage | 22 |
| [76](../Chapter2Reference/Layouts/Level076.json) | 9 x 11 / 86 | 23 | 60 spirits; 41 Pumpkins; 2 Armadillos | 0 |
| [77](../Chapter2Reference/Layouts/Level077.json) | 8 x 11 / 80 | 24 | 16 lights; 32 eggs; 32 soil | 16 |
| [78](../Chapter2Reference/Layouts/Level078.json) | 9 x 11 / 91 | 17 | 36 spirits; 3 gem bars; 3 Armadillos; 38 beds | 0 |
| [79](../Chapter2Reference/Layouts/Level079.json) | 9 x 11 / 75 | 32 | 28 Pumpkins; 30 crates; 75 coverage; 1 Syrup Bottles | 15 |
| [80](../Chapter2Reference/Layouts/Level080.json) | 8 x 11 / 86 | 23 | 3 Cameras; 24 lights; 36 eggs; 86 coverage; 1 Syrup Bottles | 0 |
| [81](../Chapter2Reference/Layouts/Level081.json) | 9 x 9 / 81 | 20 | 45 Knights | 0 |
| [82](../Chapter2Reference/Layouts/Level082.json) | 9 x 10 / 90 | 20 | 26 crates; 40 Knights | 0 |
| [83](../Chapter2Reference/Layouts/Level083.json) | 8 x 10 / 76 | 17 | 40 Knights; 16 lights | 0 |
| [84](../Chapter2Reference/Layouts/Level084.json) | 9 x 10 / 86 | 18 | 36 Knights; 20 Pumpkins | 30 |
| [85](../Chapter2Reference/Layouts/Level085.json) | 9 x 11 / 91 | 21 | 38 Knights; 2 Cameras; 33 eggs; 83 coverage | 0 |
| [86](../Chapter2Reference/Layouts/Level086.json) | 8 x 11 / 88 | 22 | 24 Pumpkins; 24 lights; 32 beds | 0 |
| [87](../Chapter2Reference/Layouts/Level087.json) | 9 x 11 / 86 | 25 | 40 spirits; 62 eggs; 82 coverage | 0 |
| [88](../Chapter2Reference/Layouts/Level088.json) | 9 x 11 / 91 | 17 | 56 crates; 3 gem bars; 1 Armadillos | 0 |
| [89](../Chapter2Reference/Layouts/Level089.json) | 9 x 11 / 84 | 17 | 30 Knights; 53 beds; 30 soil | 0 |
| [90](../Chapter2Reference/Layouts/Level090.json) | 9 x 11 / 99 | 21 | 4 gem bars; 3 Guardian locks; 21 Knights; 1 Armadillos; 36 soil | 0 |
| [91](../Chapter2Reference/Layouts/Level091.json) | 8 x 9 / 72 | 20 | 40 swords | 0 |
| [92](../Chapter2Reference/Layouts/Level092.json) | 9 x 10 / 82 | 23 | 35 eggs; 80 swords | 0 |
| [93](../Chapter2Reference/Layouts/Level093.json) | 8 x 10 / 80 | 21 | 80 swords; 48 soil | 0 |
| [94](../Chapter2Reference/Layouts/Level094.json) | 9 x 11 / 87 | 26 | 60 swords; 32 lights; 2 Armadillos | 0 |
| [95](../Chapter2Reference/Layouts/Level095.json) | 9 x 11 / 79 | 25 | 25 coins; 12 crates; 50 swords; 78 coverage | 0 |
| [96](../Chapter2Reference/Layouts/Level096.json) | 9 x 11 / 87 | 29 | 50 spirits; 25 Knights; 32 Pumpkins | 0 |
| [97](../Chapter2Reference/Layouts/Level097.json) | 9 x 11 / 95 | 23 | 9 gem bars; 35 beds; 65 soil | 0 |
| [98](../Chapter2Reference/Layouts/Level098.json) | 9 x 11 / 87 | 23 | 15 crates; 12 Knights; 101 eggs; 1 Armadillos | 8 |
| [99](../Chapter2Reference/Layouts/Level099.json) | 8 x 11 / 80 | 31 | 120 swords; 76 coverage | 0 |
| [100](../Chapter2Reference/Layouts/Level100.json) | 9 x 11 / 87 | 24 | 4 Cameras; 50 swords; 1 Guardian locks; 16 soil | 0 |

Level 55's sealed chamber hides its contents in the opening. Its payload reconstruction uses the later revealed alternating columns and exact goals; the ledger identifies four coins already removed by that reveal. Level 98's 101-egg objective includes 51 opening eggs and a finite reserve of 50 refill eggs, rather than 101 static cells.

## Corrections established from the native records

- Levels 51-54 retain the dense reference obstacle fields and Armadillo counts. Level 51 has 44 crates and one Armadillo; Level 52 has 74 eggs and three Armadillos. The superseded original drafts' 37 crates/two-cart courses are not the current definitions.
- Pumpkins appear in intact and damaged stages and can fall into ordinary vacancies. Level 62's first guided four-match retains all 32 Pumpkins while three roof columns shift down one cell. Level 84 independently shows the same movement with its 20-Pumpkin goal unchanged. The [direct before/after evidence](../Chapter2Reference/OpeningColorEvidence/PumpkinGravityEvidence.md) gives exact swaps, source links and hashes. This evidence does not make Pumpkins swappable or establish a different rule for unrelated obstacles.
- The lower square objects introduced at Level 70 are Cameras. Their four bright side arcs extinguish bottom, right, then top, leaving the left arc. Levels 75, 80, 85 and 100 use the same family; historical field-note labels such as jars or laser devices are retained as historical descriptions, not current family identification. [Camera stage study](../Chapter2Reference/CameraStageStudy.png).
- The green fixtures introduced at Level 71 are Syrup Bottles, with vertical and horizontal 1x2 placements. Their source opening gates coverage. They are separate from Cameras, colored-light cabinets and Guardian locks.
- Level 79's entire 3x5 ordinary pocket was recovered from its entry video before five event Winged replacements landed. Level 84's 5x6 ordinary pocket is unobscured in its opening. Only those two drafts' `initialTiles` arrays changed when the recovered colors were applied; no initial powers, masks, obstacle HP, goals, budgets or seed metadata changed. [Exact colors and static conversion receipt](../Chapter2Reference/OpeningColorEvidence/RecoveredColorConversion.json); [native frame analysis](../Chapter2Reference/OpeningColorEvidence/PumpkinGravityEvidence.md).
- The coverage seeds are recorded separately from obstacle bodies: Level 56 has six seed cells beneath the last three pillar columns, Level 85 has eight beneath its two Cameras, and Level 87 has four beneath the center-row outer Spirit Boxes. Level 95's center coin `(4,8)` reveals its single coverage seed. Camera footprints at Level 100 contain all 16 soil cells.
- Sword Racks begin at Level 91 with ten collectible swords per 2x2 rack. The visible closed-door stage, remaining sword contents and depleted state are separate. The local renderer shows the actual remaining count; the goal is not one unit per cabinet.
- Level 95 has a sealed 5x5 coin chamber, distinct from Level 100's narrow Guardian lock. Level 100 contains four Cameras, five Sword Racks, one 1x2 Guardian lock and 16 soil cells. The earlier Safe/jar/Cistern descriptions no longer describe the current layout.
- Level 98's native census establishes finite refill supply. After one move the record has 39 visible eggs with 89 remaining; after the next, 40 visible eggs with 83 remaining. Seven new eggs therefore entered between these frames. The implementation persists and validates a finite 50-egg reserve. [Source census and implementation boundary](../Chapter2Reference/Level98EggSupply.md).

## Artwork and shared Chapter 1 variants

Approved Chapter 1 artwork remains the source for existing families: Review325 wooden crate HP1-3, Level41 Rainstone Eggs, Review401 Spirit Chests, color-selective cabinet431, connected grass413/flower447, the approved emerald417/419 variants and wooden Safe416/469. Chapter 2 must reach their current rendering predicates as well as their resource paths; selecting the right file name alone is insufficient. The [read-only binding audit](../Chapter2Reference/CurrentGameplayArtAudit.json) records exact GUIDs and the older grass/Safe fallback conditions found before correction.

New family resources use separate GUIDs for Armadillo, Knight, two Pumpkin stages, Camera ring stages, Syrup Bottle stages, Sword Rack/sword pieces and reinforced crate HP4. [Artwork prompts and known provenance](../Chapter2Reference/ArtPrompts.md) and [asset hashes/import settings](../Chapter2Reference/ArtManifest.json) separate generated output from the retained native screenshots. These are newly generated sprites following the reference designs, not pixel copies of the native textures. The exact Armadillo prompt was unavailable after tool-history compaction and is explicitly marked unavailable.

## Material limits on reference parity

Level 70 recordings establish the Camera warning, the lock on the following move, release by adjacent match or power hit, and four-hit retirement. The later multi-Camera boards reuse these rules. Ordering between Cameras competing for the same power remains unobserved. The Syrup Bottle's exposed purple vial is visible. Its final cork detail remains provisional in the retained frames. [Camera observations](Level070DeviceReview/CameraBindingReview/README.md) · [Late campaign review](ReferenceReview073_100/README.md)

Level 95's dial order is green -> red -> yellow. The first green quota15 is visible; the later original red/yellow quotas are obscured by already-applied contacts and transitions. The current 15/12/8 configuration is documented as provisional for the latter phases. It must not be presented as an exact recovered native quota sequence.

Refill order, color weights, retry generation and target choices remain private native behavior. The Level 98 local one-in-three egg-candidate policy with a forced egg when none remain is a deterministic implementation choice, not a recovered native rate. Several other entries still have event-obscured or concealed regular colors. The visible rivet/band tiers support distinct crate artwork, while an opening alone does not establish every contact threshold or immunity.

The central TNT at Level 89 is directly visible and opens an otherwise covered workspace; its level-versus-event entitlement provenance remains unresolved. Other aided recordings cannot be used as clean unaided difficulty comparisons. Power-birth placement, cascade timing, Armadillo delivery and targeting, every combination footprint, audio and equivalent human first-attempt win rates require their own observations and checks.

## Verification and readiness boundaries

Source transcriptions, JSON conversion, screenshot analysis and hashes are static evidence. Real Unity GameplayScreen captures, native model/checkpoint tests, file-profile settlement tests and Android execution are different forms of evidence and must retain their own receipts. See [the current chapter README](README.md), [finite egg supply tests](../Chapter2Reference/Level98EggSupply.md) and [durable local progression verification](../Chapter2Reference/ProgressionReview.md).

The local progression work accepts Levels 51-100, preserves old balances/inventory and archived active C01 definitions, and gates a future Level101 after completion. Hosted server gameplay/catalog/verifier paths still capped at50 need separate work before an authoritative server configuration can use this chapter. Android preparation is [recorded separately](ReferenceParity/Android/Preparation.md); a prepared isolated workspace and historical Android compile baseline do not constitute a current Chapter 2 APK or device test. No RuStore upload is implied.
