# Match Villains research method and archive

13 December 2026 UTC. This describes the recorded approach through level 500
and the continuation requested through 600. It does not change Heart of the Rain.

## How the first 500 levels were approached

The playthrough used the existing Google Play profile in BlueStacks, with
ordinary touchscreen inputs. Before a level, the researcher retained its Home
difficulty label, opening move limit, objective counters and board screenshot.
Board ledgers distinguish physical cells, absent cells, obstacle footprints,
layers and initially concealed regions. Coordinates are zero based. A regular
tile's color is an observed deal, not part of an assumed fixed obstacle layout.

During play, the recorder retained the input, its time, and before/after Android
screenshots. Automatic board inputs used recognized regular tiles and power-ups,
checked move counters and agreeing settled scenes. Unknown tutorials, dialogs
and appearances stopped for review. A successful input transport alone did not
prove a move, a goal decrement or a clear. Completion was checked against the
native completed HUD or the next numbered Home screen.

The faster later runs favored adjacent power combinations and moves creating
Orbs, TNT, Rockets or flight pieces. Placement mattered: a blast that opened a
source, reached an isolated bank, exposed a floor or cleared a key could be more
useful than a larger blast elsewhere. Sources and currently generated targets
were studied separately. Owned starter items and earned in-level tools were
recorded when used; assisted attempts were kept distinct from unboosted ones.
Losses and retry opening changes were retained. No globally shortest solution
or causal improvement in win rate was established by this strategy.

Analysis followed the fast playthrough. Selected gestures were reviewed in
the original clips to separate activation, projectile travel, impact, secondary
chains, gravity, refill and final goal settlement. Event visits documented
eligibility, visible prices, free rewards, timers, progress and return to Home.
A rendered event or advertised reward was not evidence of its hidden service
rules. No real-money purchase was needed for this continuation.

## What the later hundreds established

| Levels | Examples of the study | Detailed record |
| --- | --- | --- |
| 1–100 | Initial power recipes and combinations, layered blockers, Armadillo movement, color quotas, tools, event unlocks and tutorials | [Research chronology](237_MATCH_VILLAINS_RESEARCH.md) and its linked per-level field notes |
| 101–200 | Coils and collectible Volts, Launchers, Sculptures, jewel lockers, dynamic goals, constrained masks and interruption recovery | [Field notes](237_MATCH_VILLAINS_LEVELS_101_200_FIELD_NOTES.md) |
| 201–300 | Water Tank releases, moving fish, Confetti sources, syrup seeding/spread, staged doors and late-goal cleanup | [Field notes](237_MATCH_VILLAINS_LEVELS_201_300_FIELD_NOTES.md) · [100-level index](../../Verification/Evidence/MatchVillains237/Derived/Campaign201_300/StudyIndex.html) |
| 301–400 | Crown-first Lions, Data Keys and diamond cases, Mjolnir charging/strikes, repeated combinations and event handoffs | [Field notes](237_MATCH_VILLAINS_LEVELS_301_400_FIELD_NOTES.md) · [100-level index](../../Verification/Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.html) |
| 401–500 | Snow, blueprints and pins, Chicken/coop supply, connected Ice, cross-gap gravity, retry deals, combination timing and escalating Continue offers | [Field notes](237_MATCH_VILLAINS_LEVELS_401_500_FIELD_NOTES.md) · [100-level index](../../Verification/Evidence/MatchVillains237/Derived/Campaign401_500/StudyIndex.html) |

Examples with measured evidence include the level 428 TNT fall across a mask
gap, the level 445 repeat openings and pin reveals, level 451 alternating coop
banks, and level 464 Ice cracks and exposed cores. The 401–500 index contains
6,509 recorded gestures with video links, including menus and events; 33 use
recovered clip links. These are counts of recorded commands, not gameplay moves.
See [coverage scope](../../Verification/Evidence/MatchVillains237/Derived/Campaign401_500/RecordingCoverage.json).

## Where the material is stored

The archive paths below are relative to `F:\Projects\Heart_of_the_Rain`, the active project since the 16 December drive move. Earlier receipts preserve their original E: paths. New captures and the current run are indexed on F:. [Current continuation through 800](../../Verification/Evidence/MatchVillains237/Derived/Campaign701_800/StudyIndex.html) | [Completed 601 to 700 study](../../Verification/Evidence/MatchVillains237/Derived/Campaign601_700/StudyIndex.html) | [Storage and post-copy steps](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/StorageAndReviewFlow.md).

| Material | Location |
| --- | --- |
| Study chronology, mechanics findings and source links | `Codex_Handoff/Documentation/237_MATCH_VILLAINS_*.md` |
| Original Android captures and video | `Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_<boot UUID>/Screens/` and `Video/` |
| Separately recovered historical PNGs | `Verification/Evidence/MatchVillains237/RecoveredFromBlueStacks_20261212/` (1,585 PNGs; mainly 195–200, some later references through 487; no identified 501–530 captures) |
| Exact input times, targets and capture hashes | Each boot's `Actions.jsonl` and `Fullscreen<level>Decisions.jsonl` |
| Per-level masks, move limits, goals and coordinates | `Verification/Evidence/MatchVillains237/Derived/Campaign<range>/Layouts/LevelNNN.json` |
| Searchable level, attempt, clip and pacing indexes | The `StudyIndex.html` files linked above |
| Tutorials, obstacle sequences and combination frame studies | Each campaign's `Tutorials/`, `ObstacleSequences/`, `PowerCombinations/` and related derived folders |
| Verified next-Home wins and recorded losses | `Verification/Evidence/MatchVillains237/Derived/ContinuousCampaign<range>/<session>/` |
| Event role and implementation analysis | [Event plan](237_MATCH_VILLAINS_EVENTS_IMPLEMENTATION_PLAN.md) and its source-linked observations |
| Research scripts and classifiers | `Verification/Tools/MatchVillains237/` and `.verification-cache/MatchVillains237/Proposals/` |

Earlier raw level 1–200 media was retired on 7 December under a previously
recorded owner request. Written notes and some calibration/derived sources
remain; the older links are not a promise that those raw files still exist.
The later recovered PNG folder above retains partial older captures, so the
retirement record must not be read as saying every level 1–200 image is absent.
Currently existing Match Villains materials must all be preserved. Derived
images or recovered recordings retain their source qualifications.

The observer can stream pixels directly to a project PNG without creating an
Android file. Its fallback instead creates a temporary PNG in
`/sdcard/Download/`, verifies the local copy, then deletes that exact generated
guest copy and journals the cleanup. Native recording segments are likewise
finalized, copied and validated before temporary guest cleanup. Historical
recovery copies are separate and preserve the guest originals. Copying alone
does not create a reviewed layout or complete a per-level study.
[Verified storage paths, copy receipts and expanded 501–530 search](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/StorageTrace20261213/README.md).

## Continuation and evidence boundary

The saved research ledger ended at Home 501. On 13 December, the existing
BlueStacks guest visibly opened at **Home 531**, with Play-installed version
7354. [Reconciliation evidence](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/Resume20261213/Reconciliation.json)
records that discrepancy. Levels 501–530 are confirmed as passed by the current
Home label; no detailed attempts, layouts or recordings for those levels are
invented. The new recorded run starts at level 531 and verified Home 601 after clearing level 600.

A later Android media search recovered nine historical recordings, including
a literal Level 507 retry and Home 508, plus nine cached ability demonstrations.
All copied hashes match the guest files, which remain in place. Eight of the
recordings are readable; one incomplete MP4 is preserved. A later derived
H.264 recovery decoded 308 frames from that incomplete file, restoring Power
Cards tutorial imagery while leaving its timing and level identity unknown.
These partial clips
add references without closing the full 501–530 coverage gap.
[Recovered media and reviewed scope](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/RecoverySearch/README.md).

[Current collection](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/README.md)
tracks new observations. Hidden refill weighting, complete obstacle HP tables,
event server behavior and optimal clear times remain open unless an individual
study provides direct evidence. Research automation time includes captures,
analysis and pauses, and must not be reported as the game's animation speed.

The run through level 600 is complete. Attempt 11 took 17 exact automatic moves and verified native Home 601 twice before the emulator closed. The 70 detailed sets for levels 531 to 600 passed the final integrity audit. [Final integrity audit](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/CoverageChecks/Coverage501_600_20261215T140613_915847.md) | [Level 600 completion report](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/Completion600.md).

The later run toward level 700 continues on F:. The current index links reviewed boards, outcome receipts, goal traces and finalized original video segments. The separate historical coverage report records the partial material for levels 501, 507 and 508 and the missing individual sets. [Levels 601 to 700 research index](../../Verification/Evidence/MatchVillains237/Derived/Campaign601_700/StudyIndex.html) | [Levels 501 to 530 storage audit](../../Verification/Evidence/MatchVillains237/Derived/Campaign501_600/StorageTrace20261213/README.md).
