# Level 53 implementation

The owner approved Level 52 Build052B on 24 November 2026. This revision applies its approved Turtle artwork and mechanics to Level 53's irregular terrace and three actors sharing the upper row. Level 54 remains outside this review.

Production changes are limited to the reviewed opt-in and source correction:

- `Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs` permits the Level 53 flag with three actors, retaining the previous 51/52 validations.
- `M46/Runtime/BoardPlayback.cs` enables the existing versioned composite timeline for 53.
- `M47/Runtime/PlaybackPreparationJob79.cs` carries the exact 53 geometry/flag into the detached worker.
- `M46/Runtime/TurtlePowerPlayback51.cs` extends actor-plus-full-source contact clock ownership to 53. Nested `/launch_`, `/child_` and `/converted_` contact IDs retain their actual owning contact identity.
- `M46/Runtime/BoardPresentation.cs` uses the reference egg/crate/Turtle HUD order only for the reviewed flagged eleven-row three-family board. Model goal counts do not change; approved 51/52 orders remain intact.
- `Verification/Campaign/Chapter2Reference/convert_layouts.py` retains the explicit 53 Turtle flag and validates/applies the source-bound recovered colors without replacing the original ledger.
- The live and draft `C02_L053.json` add `turtleRollVersion=1` and correct only two former fallback colors: runtime (0,8) 1 to 4 and (2,6) 5 to 2. The mask, counts, HP, moves and seeds are preserved.

The converter's additional input is [RecoveredOpeningColors.json](../../Chapter2Reference/Level53Review/RecoveredOpeningColors.json), which binds the clean pre-event frame and source video/journal/ledger hashes. All21 ordinary colors are now directly visible. Event powers remain excluded from the authored board.

No artwork or existing asset metadata changes are needed. Reuse the approved Turtle idle/retract/shell resources and current Chapter 1 egg/crate resources. The 21 crates retain authored HP3. A Turtle strikes a match-damageable target once, stops if it survives, continues if removed, and stops without a strike at power-only targets or another Turtle. No chain push or newly invented sibling reaction is introduced. Each actor retains its own source clocks and once-only bottom delivery; unsupported pieces use existing gravity/refill.

Level 53 does not repeat the Turtle introduction already taught in 51/52. Actual input and draw geometry retain all93 cells and the six-cell upper-left void. Model/services own damage, movement, costs and goals; presentation does not mutate them.

The first GPU pass exposed a real corner overlap: Turtle91 had reached (0,0) while Turtle92 fell diagonally from (0,1) to (1,0). Their shared delivery batch kept91 visible until92's arrival. The scoped53 follow-up in `BoardPlayback.cs` and `TurtlePowerPlayback51.cs` dates each actor's presentation delivery from its own final arrival, then holds an incoming diagonal leg until the neighboring delivered body has retired. Raw model paths, goals, costs and RNG are preserved. The corrected former-collision frame and retirement boundaries pass the targeted GPU proof, full GPU suite and actual GameplayScreen suite. Android qualification remains in progress.

[Exact pre-fix59-input archive](../../Chapter2Reference/Level53Review/Visual/BeforeSharedRowFix/ArchiveReceipt.json) · [Independent before/after review](../../Chapter2Reference/Level53Review/Visual/AfterSharedRowFixTarget/IndependentReview.json)

Android verification tools are in `Verification/Tools/ChapterTwoAndroid20261124/Level53/`. They bind full actor/source clocks and actual renderer poses, test distinct Turtle body separation, date each egg fall by its own raw leg and compiled owner, and share a mask-derived birth validator between preflight and player. The earlier C player stopped on an inherited rectangular-board assertion despite matching the exact native first-action result. D corrects that verification assumption: new tiles originate above each column's actual terrace entrance, retaining strict identity, destination, source occupancy and held-body checks. No gameplay input changed for this harness rebuild. Failed A/B preflights and C player evidence remain separately preserved in the test summary.

[59 production/art/data bindings](SourceManifest.json) · [Preservation audit](Preservation.json) · [Current tests and limitations](README.md)
