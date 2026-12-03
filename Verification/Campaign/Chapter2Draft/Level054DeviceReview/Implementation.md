# Level 54 implementation

Level 53 Build053D is owner approved. This change covers Level 54 only. Its board remains 8 x 10 with 76 active cells, eight shared cabinets containing 32 colored lights, four Turtles, 40 ordinary tiles and 18 moves. Layout, colors, seeds, artwork, GUIDs and metadata are preserved. The only definition change is `turtleRollVersion=1`; the converter retains that explicit opt-in.

The live M46 model and playback gates, with the M47 background preparation caller, now include this four-Turtle geometry. Adjacent matches and power hits retain full source ownership, separate actor activation/delivery and local gravity. A rolling Turtle consumes and triggers encountered power items once. It strikes match-damageable obstacles and stops at survivors; power-only obstacles block without a strike. Existing shared-cabinet rules already support uncolored shell hits: opening the shutter removes no light, and each eligible later contact removes one available light. No cabinet gameplay or artwork was changed.

Actual native rendering exposed two presentation faults. A diagonal fall crossed a stationary Turtle at retry seed267271/action3. The Level 54-only correction uses two existing orthogonal fall legs through the vacated upper corner, reserves that corner against incoming pieces and derives approach clearance from body geometry and fall duration. The final targeted GPU proof passes 83,332 checks, including 82,932 body-pair samples, 388 dense samples and seven saved frames. Minimum observed axis clearance is .961993277. Turtle76 moves through the corner over 1.410000/1.551421/1.610000; incoming tile230 arrives at 1.686813. Raw endpoints, model state, checkpoints, RNG and costs are conserved. Mirrored and moving-upper-occupant controls also pass.

The notched right column also exposed a birth-clipping fault: new tiles born above its real highest entrance were hidden until reaching the lower contiguous segment. A guarded Level 54 presentation change clips against the actual highest active source-column cell. Raw births, paths and clocks remain unchanged. Focused before/after GPU frames and the complete final GPU suite verify visible top entry and subsequent transit through the gap.

The Level 54 HUD now lists lights before Turtles, matching the reference. Approved51-53 route and HUD regressions pass. A 4,090-file preservation audit covers earlier definitions and approved artwork/metadata. The exact 75 current inputs and original54 data are retained in the review archives.

Changed production/data files:

- `Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs`
- `Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs`
- `Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs`
- `Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs`
- `Unity/Assets/HeartOfTheRain/M47/Runtime/PlaybackPreparationJob79.cs`
- `Verification/Campaign/Chapter2Reference/convert_layouts.py`
- `Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L054.json`
- `Verification/Campaign/Chapter2Draft/C02_L054.json`

Canonical Unity2022.3.62f3 passes 9,616 model checks, 60 actual worker checks and 436,017 full GPU checks with 301 saved frames. Three unaided seeded routes clear in 6/5/5 moves. All 19 actual GameplayScreen cases are qualified by an explicit 15 completed-prefix plus four fresh-tail bridge. The failed 508-frame attempt remains failed; no combined passed-check total is invented. A separate 1,889-check/eight-frame test proves the optional dated idle endpoint for two spawned-gap identities; all 78 existing-Turtle motion obligations still require moving observations.

Historical failures and exact source snapshots remain linked in the [native receipt](../../Chapter2Reference/Level54Review/Native/NativeReceipt.json). An earlier strict Screen rotation comparison failed intermittently and has not been reproduced; its cause remains unresolved. Later unchanged-guard checks passed, without changing runtime rotation or tolerance. Android qualification is reported separately in [TestSummary.json](TestSummary.json). Canonical Unity has not been upgraded; the diagnostic Android app uses the existing isolated Unity6 projection. Level 55 requires owner approval of 54.

The installed diagnostic verifier now distinguishes powers present before the action from powers earned during a cascade. Failed Build054B is frozen with its exact observer failure; actual frames already showed earned 99 before contact and source startup afterward. Build054C keeps four authored pre-action proofs and adds a native-bound earned promotion window, real sprite ownership capture and independent any-frame sprite absence. It passes 33,847 compiled preflight checks and the full896,097-check Android run, with allfive item contacts validated. This verification-only correction changes no production input, gameplay packet, artwork or level data. [Observer and clone audit](BuildProjectionBindingAudit.json) records the executed source and independent review.

Independent Android OS input, all 40 source/Android opening colors, installed code 10 APK identity and separate final manual reset passed. The app is left at turn 0/18 moves/32 lights/4 Turtles for owner review. [Final manual evidence](../../Chapter2Reference/Level54Review/Device/Build054C/FinalManual/Receipt.json).
