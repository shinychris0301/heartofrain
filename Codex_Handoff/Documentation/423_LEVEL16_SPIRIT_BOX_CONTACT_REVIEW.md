# Review 423 — Level 16 Spirit Boxes

17 November 2026. The owner approved Level 15 and requested the next level and a test APK on the phone. This review covers Level 16 only. The final separate test APK is installed on the realme in untouched manual mode for owner review. Level 17 has not started.

## Reference findings

The retained native Match Villains `L016.json` and hash-verified frames show a nine-column, nine-row board, 79 active cells, 23 boundary emitters, 25 moves and a 55-spirit objective. The two lower corners are outside the mask. All boxes remain during the reviewed intermediate actions; the final win frame shows the boundary refilled with ordinary tiles.

The recorded opening includes three selected starters. It exposes 53 ordinary tile colors; three underlying ordinary slots are obscured. The new local opening maps those 53 visible colors to the four approved tile identities, changing 43 visible entries. Two obscured cells retain their prior authored colors. The third, `(1,2)`, uses Leaf instead of its old Heart: without the selected reference starter that Heart formed a vertical opening match, causing palette repair to recolor the entire board. This single unseen filler adjustment prevents that repair; all 56 effective opening colors now match the authored definition. The mask, obstacles, 56 ordinary slots, goal, move allowance and refill seed 36016 are preserved. The normal local board has no starting powers.

A confirmed functional discrepancy was the local six-spirit ceiling per accepted command. Settled reference frames show 52 spirits after the first action and 42 after the next TNT action: ten releases in one command. A six-release limit cannot reproduce this. It also cannot complete a 55-goal board in the recorded six actions. The original ceiling was a local balance assumption, not an established reference rule.

## Corrections and presentation

- `M47/Data/Levels/C01_L016.json`: observed opening colors and scoped `ghostReleaseLimitPerTurn: -1`, meaning no artificial per-command ceiling for this Level 16 revision.
- `M46/Runtime/BoardModel.cs`: validates this negative revision only for Level 16; Level 33 retains its explicit ten-release limit. Zero continues to mean the historical six-release rule.
- `M48/Runtime/AdvancedObstacleRulesPure.cs`: an uncapped revision permits each valid contact to release one spirit. The existing per-activation, per-owner deduplication still prevents a single power hitting the same box twice. A box persists while the shared quota remains. The final release retires all 23 boxes once; goal units cannot go negative or over-credit.
- `Resources/HOTR_LegacyLevels423/C01_L016.json` and `App/Profile/Runtime/VersionedLevel117.cs`: retain and resolve the exact prior definition for saved attempts, including its old opening colors and six-release behavior. Geometry normalization includes the scoped release revision; no old attempt is silently migrated.
- `App/PreLevel/Runtime/ObstacleIntroductionRules.cs`: five-language first-encounter text now explains adjacent matches/power hits, persistent boxes and retirement at goal completion. It stays fully readable for seven seconds.

The approved cream/teal/gold chest, open-lid sprite, separate rising spirit, collection trail and final emitter fade are reused. Ordinary hits do not play a false destruction animation. Native rendering checks cover the closed/open/spirit textures, and phone checks exercise actual `GameplayScreen` playback. No new bitmap was generated; existing artwork, palette and asset GUIDs are retained.

## Native verification

Unity 2022.3.62f3 passes **684 assertions**, three real GPU probes and zero engine errors. The focused checks cover old/new release limits, the unchanged Level 33 limit, same-power duplicate protection, persistent emitters, quota exhaustion, exactly 55 collection units and 23 retirements, late-contact rejection, exact checkpoint restores, unsupported revisions, open/closed/spirit phases, effect expiry, four approved regular colors, mask refill and bounded live counters.

A checked ordinary route clears the local default seed in five actions, leaving 20 moves. Its spirit counters are 48, 38, 30, 10 and 0; the maximum local chain releases 20 spirits. All per-action checkpoints restore exactly. Regression checks also pass: Level 15 **1,340**, historical definitions **765**, obstacle introductions **755**. The complete QA host compiles in native Unity before the Android build.

Preflight A passed its mechanical audit, but visual review caught the whole-board palette repair described above. Its captures are retained under `PreflightA`. The corrected build adds native and physical assertions that every authored opening color survives initialization; its narrower native assertion count reflects the different clear route and playback length, not a waived check.

## Remaining reference limits

The native reference clear uses three selected starters and six actions, leaving 19 moves. The local five-action route is an assisted search on an unaided board, not a human difficulty measurement. A separate local fixture with the three observed starters leaves 53 spirits after its first vertical rocket; the retained source frame shows 52. Exact later refills, cascades, per-emitter source contact semantics and tutorial/tool gating are not established. Removing a disproved six-release ceiling does not certify the reference title's entire private ruleset.

The isolated Android build uses the existing qualified Unity 6000.3.27f1 clone. Source remains Unity 2022.3.62f3. Projects, generated caches, logs and APKs are on E:. No production release, hosted catalog, backend, billing, advertising or main-profile change is included.

## Final physical qualification and delivery

Final B builds with zero errors and warnings. On the realme RMX3938, the normal-speed Android run passes **2,106 sampled frames**, a fresh OS opening gesture, a separate five-action checked-handler clear and retry. Every per-action move/ghost/box count equals the native result: 24/48/23, 23/38/23, 22/30/23, 21/10/23 and 20/0/0. Exactly 55 spirits are collected and 23 boxes retired once; the largest ordinary chain releases twenty. The actual opening is checked against all 56 authored colors and visually compared with the retained reference.

The phone records 503 open-box frames, 569 rising-spirit frames, thirteen final-retirement frames and a maximum spirit scale of 1.13 cells. It reports zero managed errors/exceptions, forbidden tile draws, stale effect keys, out-of-board box positions and HUD counter mismatches. The seven-second introduction and unchanged tool stock also pass. The retry returns to 25 moves, 55 spirits and all 23 boxes.

- APK: `E:\HOTR_BuildTemp\Review423\GoldenHeart_GameplayReview423B.apk`.
- SHA-256: `b730ce7c960cd89e513a8f168a79053f45e579d91e73695b4f2f84a77e67db49`; verified against the installed APK.
- Package: `com.heartoftherain.review423`; label **Golden Heart - Level 16 Test**; QA version `0.9.170-review423`, code 1, signed with its isolated E: debug keystore. This is not a production RuStore submission.
- Final owner state: fresh manual Level 16, 25 moves, 55 spirits, 23 boxes, zero accepted actions, no automatic moves or testing timeout. A reset control is available.

Evidence is in `Verification/Evidence/GoldenHeart/Review423/Comparison.html`, `Findings.json`, `NativeChecks.json`, `Phone/DeviceChecks.json`, `Phone/InstalledReceipt.json` and `Phone/CleanupReceipt.json`. The approved prior Level 15 QA package is removed after this installation is verified. The main `com.heartoftherain.game` app remains installed and its profile is untouched. Stop at Level 16 for owner review.