# Chapter 9 obstacle rules

The first encounters are [Snow at 401](../../Evidence/MatchVillains237/Derived/Campaign401_500/Tutorials/Level401.json) and [Blueprint at 405](../../Evidence/MatchVillains237/Derived/Campaign401_500/Tutorials/Level405.json). The supplied [layout ledgers](../../Evidence/MatchVillains237/Derived/Campaign401_500/Layouts/) and [concealed contents](blueprint_contents.json) provide the opening geometry. Frame names below are in the same capture folders as the relevant opening.

## Snow

* The 401 opening has 40 Snow cells and 16 Snowmen. In `Continuous_L401_A1_G0_1_after_2`, the target reads 31 while ordinary tiles and a Rocket occupy some of the remaining white cells. Flat Snow is ground. Counting visible Snowmen would undercount the objective.
* In `Continuous_L414_A1_G0_1_after_0`, three Eggs have gone, gems have fallen onto the white ground and the Snow counter still reads 62. In `Continuous_L414_A1_G0_2_after_0` a Snowman occupies one of those sites. Destroying a covering body exposes Snow. Matching on the exposed cell or contacting it directly clears it. A match beside a Snowman or a direct hit removes the raised body first. The same impact cannot collect both layers.
* The 402 first action shows new Snowmen at the edge of existing groups while the counter stays at 66. The 410 lower bank includes 13 Spirit Boxes. Their sites remain Snow after the shared Ghost quota releases the boxes. Keys under Snow remain covered until the whole strip is free.

The recordings do not establish the random selection algorithm. The model resolves one growth wave after a move and its cascades. Each surviving Snowman can raise one eligible orthogonal neighbor. When no such neighbor exists, an exposed patch can start a group. An isolated Snowman removed this turn leaves its ground available for a follow-up. Growth preserves power-ups, blocked cells and the Snow target count. A tool does not advance this clock. Tie breaking uses the checkpointed board generator.

## Blueprints

* The 405 opening shows three independent covers, each with nine pins, and 51 Knights as the only target. Compare `Continuous_L405_A1_G0_2_after_1` with `Continuous_L405_A1_G0_3_after_1`. A Rocket combination dislodges pins from the left and center covers without collecting Knights. Repeated pins at one position have separate identities.
* The [430 reveal sequence](../../Evidence/MatchVillains237/Derived/Campaign401_500/ObstacleSequences/Level430_Blueprints.json) shows three upper Lasers and a separate lower group of nine Watch Lanterns and 27 Mummies. All four counters hold through the reveals. Pinned sheets prevent swaps, matches, gravity, Camera targeting, Laser interception, Lantern capture and damage to their contents. The final pin rolls the sheet away after its contact wave. A later impact can act on the revealed contents.
* The 415 lower-left panel has 42 pins around several edges. A hit on a covered Locker removes a pin and leaves the Locker quota intact. The 445 covered Cameras and the 450 covered Storm Bells also stay inactive.

The precise priority of pins within a stack and every possible overlapping blast are not visible in the reference. The model selects the nearest remaining pin, then the authored index. A straight line counts once per sheet. Independent projectile arrivals, parallel lanes and distinct cells of a broad blast can remove further pins. The model emits timed pin and roll events and owns all objective changes.

## Temporary inlets and delivery

In 440 the two lower pockets refill below the Lockers. In `Continuous_L440_A1_G1_14_after` the two remaining Watch Lanterns rest above the banks. In `Continuous_L440_A1_G1_18_after_0` the Locker quota is complete, the banks are gone and the Lanterns have dropped into the formerly separated column sections. The two temporary inlets stop splitting the columns when the quota reaches zero. The normal bottom exits still govern collection.

## Verification

Run `Verification/Campaign/Chapter9/run_review.ps1 -Stage Mechanics` in the project workspace. The independent Unity Editor entry point is `HeartOfTheRain.Verification.ChapterNineMechanicsReview.Run`. It checks layer accounting, growth and deterministic resume, duplicate pin and cell rejection, lane damage, shielded goals, unrolling, a real falling Rocket crossing the 430 ray before and after the reveal, hidden Camera targeting and both late-game Lantern deliveries on the 440 mask. The delivery test isolates the late position with authored inlets. It does not substitute for a full winning route.

Chapter 9 uses checkpoint version 17. Replay fingerprints include the remaining Snow coordinates and pin identities. Earlier chapters keep their existing versions and fingerprint inputs.
