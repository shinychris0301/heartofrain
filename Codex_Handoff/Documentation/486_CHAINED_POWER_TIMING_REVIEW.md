# Chained power-ups firing one after another

1 December 2026. The owner reported the following. When a power-up hits Spirit Boxes, nearby power-ups that the blast reaches sometimes fire one after another instead of together. The delay feels unnatural. It also happens near other obstacles. This review measures the cause. Fix A (presentation only) is now implemented; see the section on the owner's decision.

## Method

`Verification/Editor/ChainSimultaneityAudit.cs` is a new editor diagnostic. It runs on all 150 boards in `M48GameplayUIAssets`:

- For every obstacle family on a board, it takes three of its pieces: the first, the middle and the last.
- Around each one it injects 2–3 power-ups in five combinations: three Bombs; Rocket, Bomb, Rocket; Rocket, Rocket, Bomb; Bomb, Rocket, Rocket; Seeker, Bomb, Rocket.
- It taps the first power-up and compiles the real playback with `BoardPlayback.Build`.
- A control case puts the power-ups as far from any obstacle as the board allows.

For each chained power-up, the audit compares two times:

- **Natural start:** when the parent blast reaches it, on the parent's presented clock.
- **Actual start:** the track start that playback uses.

It counts a power-up as delayed when the actual start is more than 0.05 s later than the natural start, and names the rule that set the actual start. It also counts groups of power-ups that one blast reaches within 0.05 s of each other but that start more than 0.1 s apart.

The audit covered 2,270 scenarios and 3,274 chained power-ups, with no errors. Results are in `.runtime/ChainAudit/before2.json`. This is the editor model and playback clock, not a device recording.

## Result

| Boards | Chained power-ups | Delayed | Groups hit together that came apart |
| --- | --- | --- | --- |
| Turtle levels (21) | 600 | 437 (72%), mean 0.75 s, up to 3.0 s | 171 of 197 |
| Chapter 1, other boards | 787 | 47 (6%) | 16 of 251 |
| Chapter 2, other boards | 802 | 35 (4%) | 15 of 268 |
| Chapter 3, other boards | 1,085 | 58 (5%) | 25 of 352 |

A chained power-up is never started early. Outside Turtle levels, no power-up was fired by a later hit after an earlier blast had already reached its cell. On Turtle levels the audit flagged 9 such cases, up to 1.2 s. That check goes by cell, and pieces move between blasts on those levels, so these 9 are unconfirmed. Every delay comes from one of the three causes below.

## Causes

### 1. Turtle levels refill the board between chained power-ups

On levels that contain a Turtle, `BoardModel.Settle` runs gravity after every chained activation (`if(TurtleRollEnabled&&pending.Count>0)`). The comment gives the reason: Level 51's retained two-Rocket chain lets a survivor enter the cleared lane before the child strikes. The rule applies to every Turtle level, whether or not a Turtle is near the chain. Each later blast therefore hits tiles that have just fallen in, and the Turtle timeline (`TurtlePowerPlayback51`) must wait for them to land.

The rule applies to these 21 levels: 51–55, 59, 60, 64, 67, 76, 78, 88, 90, 94, 98, 108, 114, 126, 133, 138 and 146. Four of them have Spirit Boxes: 59, 76, 78 and 133. On those, 16 of 24 chained power-ups were delayed, up to 2.5 s.

A temporary experiment switched the rule off; the switch is removed and the model file is byte-identical to before. With the rule off on the Turtle levels:

- Delayed chained power-ups: 72% → 36%.
- Total delay: 326 s → 76 s.
- Groups that came apart: 171 → 94.

The rest comes from the Turtle timeline's cell rule: a later blast cannot touch a cell until every earlier contact in that cell has finished. The ordinary timeline does not apply that rule.

### 2. Cracked pillar casings hold the next power-up for 0.8 s

When a blast cracks a pillar casing (`emerald` with `coverHP`), every later power-up whose blast also reaches that pillar waits until 0.8 s after the crack. The whole power-up waits, not only its hit on the pillar (`coverReady` in `BoardPlayback.Build`). On boards with pillars, 32–40% of chained power-ups were delayed, by up to 2.0 s. Spirit levels 19 and 39 have pillars next to Spirit Boxes, so this is likely part of what was seen on Spirit levels in Chapter 1.

### 3. An obstacle that two blasts hit orders the power-ups

When the blasts of two power-ups in one chain hit the same obstacle, the later power-up is started so that its hit lands after the earlier one (`lastDamage` in `BoardPlayback.Build`). The rule keeps HP steps in model order. For example, a Rocket sweeping toward a Safe holds a Bomb that sits next to the Safe until the Rocket reaches the Safe.

Spirit Boxes stay on the board while they release spirits, so every blast near them adds another such hit.

| Obstacle | Typical delay | Longest seen |
| --- | --- | --- |
| Spirit Box | — | 0.7 s |
| Safe | — | 1.4 s |
| Sword rack, cabinet, sculpture, crate, Locker | 0.07–0.3 s | 0.6 s |

## Recommended fixes (need the owner's approval)

| # | Change | Kind | Effect | Risk |
| --- | --- | --- | --- | --- |
| A | For causes 2 and 3, let the chained power-up fire at its natural time and delay only its hit on the shared obstacle. That hit's damage, removal and spirit collection wait until the earlier hit or the casing reaction has finished. | Presentation only. Moves, rewards and saved results are unchanged. | Removes most delays outside Turtle levels and the casing delays on Turtle levels. | Per-hit retiming needs a retimed copy of each affected track's step, because the board draws hits from each track's own clock. The timing suites for each level need rerunning. |
| B | On Turtle levels, refill between chained power-ups only when a Turtle actually moved in that chain (the Level 51 case). Otherwise refill once after the whole chain, as on every other level. | Gameplay rule | Halves the Turtle delays in the experiment. | Changes which tiles later blasts hit on 21 levels. A replay server needs a worker built from the same tree. Level 51 and its Turtle verifications must keep their retained behaviour. |
| C | After B, apply the Turtle timeline's cell rule only to cells that the Turtle or a refill actually enters. | Presentation only | Closes most of the remaining Turtle gap. | Same suites as B. |

Recommended order: A first, because it changes no rules. Then B and C together, with the Turtle level verifications.

## Owner decision and what was done (1 December 2026)

The owner approved A, B and C.

### A is implemented

`BoardPlayback.DeferSharedHits` is used by both `BoardPlayback.Build` and the Turtle timeline (`TurtlePowerPlayback51`).

- A chained power-up keeps the start its parent's blast gives it.
- If its blast reaches an obstacle that an earlier blast in the chain also hit, or a casing that is still cracking, only the following move later on a retimed copy of the step:
  - its hit on that obstacle
  - the obstacle's removal (and the full Spirit Box release)
  - the goal flight from that hit
- HP changes still show in model order.
- The model steps, moves, goals and saves are unchanged.
- `PlaybackTrack.step` stays the model step. The retimed copy is `PlaybackTrack.view`, read through `PlaybackTrack.Shown` by `BoardPresentation.AddTrack`, the Turtle timeline's event copy and `FeedbackPlan` (sound cues). An earlier version replaced `track.step`. That broke the 23 verification files that find tracks by `ReferenceEquals(track.step, …)`, for example `ChapterTwoTurtle54Verification.Observe`.

Audit after A (`.runtime/ChainAudit/afterA4.json`):

| Boards | Chained power-ups delayed (before → after) |
| --- | --- |
| Chapter 1 | 47 → 0 |
| Chapter 2 | 35 → 0 |
| Chapter 3 | 58 → 1 (a Chapter 3 delivery that must land first) |
| Turtle | 437 → 434 (casing waits removed; refill waits remain, see B) |

The audit now fails if, across chained power-ups, a later hit on an obstacle is drawn before an earlier one, if an obstacle or its Spirit Box release is removed before a later hit, or if playback changes the model steps. All three counts are 0.

Verification:

- **35 Unity suites:** all pass in `.runtime/TransitionReview/ChainTimingA-20261201`. In that run, Tutorial timed out on three plain-match cases after 40 s of real time. Those cases do not use the changed code. A rerun on its own (`ChainTimingA-Tutorial-20261201`) passed.
- **Gameplay checks that pass:** the chain audit; Level 51 double-Rocket ordering (`RunAfter`); Turtle clock integration; Turtle power items; mixed power swaps and combo timing; Levels 24, 27, 36 and 39.
- **Gameplay checks that fail with the same messages without the change** (`.runtime/ChainAudit/ChainBaseline`):
  - Cascade timing and local cascade: a fixture level whose move is refused.
  - Power-fall preparation and sampling: they need `.verification-cache/Gameplay77`, which no longer exists.
  - Turtle natural clocks: "startup shifted away from its Turtle crossing".
  - Gameplay animation R1: unexpected `ghostbox_1` binding.
  - Level 16 review: a Level 33 ceiling assertion.
  - Levels 33 and 47 reviews: a reflection parameter mismatch.

  These checks are out of date or depend on removed data. They were not changed.

### B and C are on hold

B needs a decision. The approved Level 51 reference behaviour (`Level51DoubleRocketOrderingVerification`, matched to the MatchVillains reference `DoubleRocketFallingRehit`) requires a refill between two chained Rockets with no Turtle movement: a tile falls into the second Rocket's lane before it strikes. So "refill only when a Turtle moved" would break an approved rule. C only makes sense after B, because without B the later blasts really do hit tiles that are still falling.

Possible directions for the owner:

1. Keep the refill between chained power-ups on Turtle levels, as in the reference.
2. Keep it only for Rocket-to-Rocket chains, the case the reference shows.
3. Check more reference footage of chains on Turtle levels first.

### Option 2 was approved, built, tested and taken out again (since restored, see below)

The owner chose option 2. It was built as follows:

- **B:** `BoardModel.Settle` refilled between chained power-ups on Turtle levels only in three cases:
  - A Rocket struck by the Rocket that had just resolved (`triggerOriginId`). An earlier version, which also counted two Rockets that the same Bomb set off, was corrected.
  - A Turtle rolled or delivered during the activation.
  - Either power-up was a Turtle crossing (`consumedSource`).
- **C:** in the Turtle timeline, a blast waited only for cells that a falling tile or a rolling Turtle moves into.
- **Test fixture:** the `Competing_PriorFall` case in `ChapterTwoTurtlePowerItems51Verification` got a vertical Rocket at (1,2), so its Turtle and item still fall before the Bomb.

Results on Turtle levels:

| | A only | A, B and C |
| --- | --- | --- |
| Chained power-ups delayed | 434 of 600 | 159 of 605 |
| Total delay | 317 s | 117 s |
| Groups hit together that came apart | 171 of 197 | 48 of 196 |

Almost all the remaining delays were the refills option 2 keeps: Rocket-to-Rocket, or a Turtle that rolled. Level 51 double-Rocket ordering, the Turtle clock and power-item checks, and the mixed power checks passed.

B changes which tiles later blasts hit, so the approved recorded play-throughs no longer reproduce. "Replay stopped: board differs after action" appeared in:

- `ChapterTwoTurtle52Verification.RunModel`
- `ChapterTwoTurtle53Verification.RunModel`
- `ChapterTwoTurtle54Verification.RunModel`
- `ChapterTwoTurtle55Verification.RunModel`

Those replays are the evidence behind the level approvals and their move budgets, and the same is expected on the other Turtle levels. Re-approving 21 levels was not part of the decision. So B was taken out of the tree until the owner decides. `BoardModel.cs` is byte-identical to its state before this work, and the fixture is restored. Without B, C changed almost nothing (430 against 434 delayed), so it was taken out too.

Owner decision needed: keep option 2 and re-record and re-check the Turtle levels' approved play-throughs and move budgets (one level at a time, as with other level changes), or keep A only.

An intermediate verified state was A only (`ChainFinalA-20261201`: all 35 suites pass, and the gameplay checks match the original code).

### Option 2 restored and Levels 51–56 re-checked (1 December 2026)

The owner decided: put option 2 back and re-check levels 52–55.

B, C and the `Competing_PriorFall` fixture are back as built. The model and Turtle timeline are byte-identical to the tested copies in `.runtime/ChainAudit/option2`.

**Old evidence kept.** Before re-recording, each affected evidence folder's files were copied into a `BeforeChainRefill486` subfolder:

- `Level51Review/Turtle51/PowerItems/Native`
- `Level52Review/Native` to `Level55Review/Native`
- `Level55Review/QueuedMetadataSupplement`
- `Level56Review/Baseline` and `Level56Review/ClipContracts`

**Re-recorded in chain order.** Each level's check solves three seeded play-throughs from the opening and writes `CurrentReplays.json`. The later levels replay the earlier levels' files.

| Level | Move budget | Actions per play-through, before → after | Moves left, before → after | Result |
| --- | --- | --- | --- | --- |
| 51 | 23 | 8, 7, 6 → identical | 15, 16, 17 → identical | Pass |
| 52 | 40 | 3, 4, 7 → 3, 5, 6 | 37, 36, 33 → 37, 35, 34 | Pass |
| 53 | 18 | 9, 8, 7 → 7, 9, 6 | 9, 10, 11 → 11, 9, 12 | Pass |
| 54 | 18 | 6, 5, 5 → 6, 6, 5 | 12, 13, 13 → 12, 12, 13 | Play-throughs written and won |
| 55 | 21 | 10, 8, 8 → same lengths; the boards diverge from action 1–4 | 11, 13, 13 → identical | Pass |

Every play-through still wins, clears every goal and delivers every Turtle. Difficulty is effectively unchanged: no level lost more than one move of margin on any seed.

Level 54's model and contract checks still stop at the cabinet-window step ("Cabinet full-history sampler disagrees with a qualified window mask"). They do the same on the original code without any change from this work. That step runs after the play-throughs, so their new recordings are complete.

Test constants and pins updated to the re-recorded play-throughs. Each change is commented "Doc 486":

- **`ChapterTwoTurtle55Model.cs` and `ChapterTwoTurtle55Verification.cs`:** the approved Level 51–54 action total is now 74 (was 75).
- **`ChapterTwoLevel56Verification.cs` and `ChapterTwoLevel56ClipContracts.cs`:** the approved Level 51–55 total is now 100 (was 101).
- **`ChapterTwoTurtle55QueuedMetadata.cs`:**
  - It now pins the queued Turtle crossings of the new play-through `Natural_267368` (items 238 and 408) instead of `Natural_167354` (items 294 and 542). Those crossings no longer happen in the new play-throughs, while the new one again has exactly two.
  - Its parent-mapped start calculation now includes the parent's combo wind-up, as `BoardPlayback.TrackTime` does. The new play-through is the first where an Orb+Rocket combo sets off a queued power. The live timeline started that power at 2.499 s, before the Turtle reached it at 3.754 s. The old formula, without the wind-up, expected 3.257 s.

Re-check runs (`.runtime/ChainAudit/Recheck486*`):

- **Pass:** `ChapterTwoTurtle51CoverageVerification`; `ChapterTwoTurtle52Verification.RunModel`; `ChapterTwoTurtle53Verification.RunModel`; `ChapterTwoTurtle55Verification.RunModel` and `RunContracts`; `ChapterTwoTurtle55QueuedMetadata.Run`; `ChapterTwoLevel56Verification.RunClipContracts`.
- **Fail, also on the original code:** `ChapterTwoTurtle54Verification` (cabinet window, see above) and `ChapterTwoLevel56Verification.RunBaseline`. RunBaseline pins the hash of an older `C02_L056.json`; the level file changed on 24 November in other work. Its baseline evidence was restored after the failed run.

### Final state verified (option 2)

In `ChainOption2-20261201`, all 35 Unity suites pass.

Chain audit (`.runtime/ChainAudit/ChainOption2.json`):

- No cross-power order, removal or model-change violations.
- Delayed chained power-ups: Chapters 1 and 2: 0; Chapter 3: 1 (a delivery).
- Turtle levels: 159 of 605 delayed (was 437), and 48 of 196 hit-together groups came apart (was 171).

The gameplay checks give the same result as the original code:

- **Pass:** the chain audit, Level 51 ordering, Turtle clock integration, Turtle power items, mixed power swaps and combo timing, and Levels 24, 27, 36 and 39.
- **Fail with the same message as on the original code:** cascade timing, local cascade, power-fall preparation and sampling, Turtle natural clocks, animation R1, and the Level 16, 33 and 47 reviews.

No phone test has been done.

### Other 16 Turtle levels re-checked (1 December 2026)

The owner asked for the remaining Turtle levels to be re-checked: 59, 60, 64, 67, 76, 78, 88, 90, 94, 98, 108, 114, 126, 133, 138 and 146. The evidence is in `Verification/Campaign/Chapter2Reference/TurtleChainRecheck486` (README, reports and `Routes.json`). The tool is `Verification/Editor/TurtleChainRecheck486.cs`.

- **Current recordings:** 54 recordings from six source files were verified.
  - Under the original rule, 20 were already out of date because of later model changes: levels 59, 60, 67 and 90, one of 64, and the Build 378 player routes for 108 and 126.
  - Under option 2, all 54 diverge.
  - The source files were not rewritten, because other checks pin them by hash. The new play-throughs are kept separately.
- **Same solver, both rules:** each seed was re-solved with `ChapterTwoReferenceSolver.FindVerifiedRoute` and the same time limit under each rule.
  - 35 seeds win under both rules. The mean change is +0.06 moves left, with the largest drops of 3 moves on 60, 78, 88 and 90.
  - Level 98 stays a 0–3-move level under both rules.
- **New play-throughs:** 37 winning play-throughs under option 2 are in `Routes.json`, and all reproduce under the live model.
- **Regression: Level 146, opening seed 146023.**
  - The solver wins it under the original rule with 14 moves left, in under 4 minutes.
  - Under option 2 it finds no win in 10 minutes; its best line clears everything except one Turtle.
  - Its retry seeds 246042 and 346056 win with 9 and 13 moves left.
  - This needs an owner decision: accept it, tune Level 146, or exclude it from the rule.

### Separate finding, not fixed

On levels 71 and 72, a syrup bottle's row or column discharge is applied in the model as soon as the bottle breaks (`ChapterTwoReferenceSourcesPure`). A match or blast contact on the same crate that comes earlier but is processed later is then drawn out of order: the crate is removed at the earlier contact and the bottle's hit comes after. The audit found 18 such entries inside single model steps. Chained power timing does not cause them.

## Diagnostic

The diagnostic is `Verification/Editor/ChainSimultaneityAudit.cs`. Run it with `-executeMethod HeartOfTheRain.Verification.ChainSimultaneityAudit.Run`. Set `HOTR_CHAIN_AUDIT_NAME` to name the report written to `.runtime/ChainAudit`.
