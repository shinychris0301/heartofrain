# Review 419 — Level 13 covered crystals

16 November 2026. Owner approved Level 12 and requested the Level 13 test APK on the phone, then specifically requested corrections to the purple obstacle's design, role, function and cut-off front edge. Work remains limited to Level 13. Level 14 has not started.

## Reference findings and implemented role

The retained native L013 manifest and reviewed screens show a 9-column, 11-row full board, 39 moves, eight whole-crystal objectives and 95 uncovered floor cells. Four upright green crystals occupy seven cells each; four lower protected bars point left toward their free ends and have grinders on the right. Four purple floor seeds sit in the bottom right column. All 35 ordinary opening slots already match the observed reference using Leaf, Heart, Sun and Water Drop; no regular tile IDs were reintroduced.

The lower purple object is a protective cover around a green crystal. The former local implementation treated it as an ordinary purple crystal and shortened it immediately. Reviewed reference screens instead show an opaque full-length cover, a crack revealing green, then a bare green crystal. The first local revision therefore implements two cover hits without changing the eight-cell core footprint or objective count; later hits retract the green core toward the fixed grinder. Only clearing a complete core decreases the eight-crystal goal.

The initial definition contains 60 core sections and eight cover layers, not 68 independent objectives. The goal remains eight crystals. Cover state is owned by the board model, propagated to every shared member and persisted in checkpoint version 7. Nearby-match and power contacts use existing per-activation deduplication, so a beam crossing several cells of one actor removes one cover layer or core section per activation.

## Art, front edge and debris

The initial mesh-only prototype exposed the new states but looked flat. Final C uses original painted gray-violet stone with a light bevel and dark underside, plus a separately authored irregular stone-chip sprite. Both were generated with the built-in imagegen tool and saved under `Unity/Assets/HeartOfTheRain/Gameplay/Art/Review419/Resources/HOTR_Sleeve419`. Exact prompts are in `ArtPrompt.json` and `ShardPrompt.json` in this review's evidence.

`Sleeve.png` is 2172×724. Its padded bottom-left crop is (24,198,2123,329). The nose/endcap and vertical bevels retain a fixed 350 source pixels per cell; the smooth middle is sliced to fit the fixed eight-cell bank. No full-image stretch is applied to the endcap. The green cores reuse the continuous rod texture and grinders approved in Levels 11–12, with equal texel scale on both axes and bottom cropping as they retract.

The first-hit crack is a real geometric opening over the separately rendered green core. It closes before the front endcap, which remains solid in intact and cracked states. The padded crop includes the complete silhouette. Native GPU probes test all four front edges in both states and the bounds at every remaining core length.

Cover chips travel independently along falling, rotating paths; green chips emerge from the grinders. Both stay masked to the board. The painted B build caught a runtime fragment geometry error on the realme. Final C removes `Sprite.OverrideGeometry` entirely and uses an ordinary full-rectangle sprite whose transparent alpha defines the irregular fragment. The fragment imports at 512×512, remains non-readable and requires no runtime texture readback or geometry override.

Texture configuration is explicit and limited to these two new textures. A first global postprocessor caused an unnecessary reimport; it was removed. The source engine and qualified Android toolchain were not upgraded. Generated assets, build work, caches, logs and APKs are on E:.

## Board/refill and compatibility

The first native route exposed four empty cells underneath fixed obstacles. The new Level 13 definition now opts into the existing sealed-segment refill rule and version-2 floor transport. The verified route fills all 99 active cells after every settled action and eventually covers all 99 floor cells.

The exact previous JSON is retained in `Resources/HOTR_LegacyLevels419/C01_L013.json`. `VersionedLevel117` resolves it by its original hash, retaining its earlier cover-free/floor/refill rules and checkpoint version 2. Compatibility geometry matching normalizes only the scoped new rule fields; it does not rewrite an old attempt. Existing .meta identities are retained; new scripts and art have their own .meta files.

The new localized cover explanation remains visible for seven foreground seconds and does not repeat on a retry or previously started/completed attempt. Other introduction cards keep their established timing. Introduction regression verifies all 50 campaign queues and pause/focus behavior.

## Verification and release boundary

Native Unity 2022.3.62f3: **998 assertions, zero engine errors**. Tests cover shared contact deduplication, each cover/core transition, no footprint/goal change during cover damage, durable phase restoration, invalid states, exact historical resolution, GPU cover/core colors, front-endcap opacity, native rod proportions, animated bounds, independent debris, a readable introduction and a complete ordinary-tool-free clear.

Regressions pass: Level 11 native 2,084; Level 12 native 1,154; floor transport 2,204; saved definitions 765; introduction rules/timing 755. Prototype A passed on the realme and dedicated LDPlayer; retained evidence is under `PreflightA`. B's startup error is retained under `PreflightB`. Final C's completed phone checks and installed hash are in `Verification/Evidence/GoldenHeart/Review419/Phone`, with the readable comparison in `Comparison.html`.

The diagnostic route uses eleven checked actions, no paid tools or extra moves, clears eight cover layers, sixty core sections and eight complete cores, covers the whole floor and leaves 28 moves. The device harness separately performs the reference opening swipe through Android OS touch input; the complete clear uses checked GameplayScreen handlers at normal playback speed. It is not a claim that all eleven actions were OS gestures or that human difficulty is certified.

Final C passes on the physical realme across **5,597 sampled frames**, with zero errors/exceptions, old/reserved draws, mesh/bounds violations or HUD mismatches. The OS reference swipe, eleven-action checked-handler route, all eight cover losses, sixty sections, eight whole-crystal removals, 99 covered floor cells, tool-stock preservation, seven-second introduction and retry pass. Final per-action counters match the qualified prototype route.

The test package is `com.heartoftherain.review419`, display name **Golden Heart - Level 13 Test**, version `0.9.170-review419`, code 1, signed with the dedicated E: debug certificate. Final artifact: `E:\HOTR_BuildTemp\Review419\GoldenHeart_GameplayReview419C.apk`, SHA-256 `34f27bbba5b5e526dd3c1bee65f8176ccea2ac35e3ca481a6df95440aff6a941`. It is an isolated preview, not a RuStore release. The installed hash is verified and the app is left at the untouched manual opening with zero accepted actions, no automatic input and no timeout. Superseded Level 10/11 phone previews were uninstalled; the main game remains installed. Final C was tested on the phone; the final texture is not certified by the earlier prototype's LDPlayer result.

## Changed files

- Level definition and exact historical copy: `M47/Data/Levels/C01_L013.json`, `Resources/HOTR_LegacyLevels419/C01_L013.json`.
- Durable rules and compatibility: `M46/Runtime/BoardModel.cs`, `BoardContinuation.cs`, `M48/Runtime/AdvancedObstacleRulesPure.cs`, `App/Profile/Runtime/VersionedLevel117.cs`.
- Presentation: `BoardPresentation.cs`, `EmeraldColumns417.cs`, `AdvancedObstaclePresentationPure.cs`, `M47/Runtime/EmeraldColumnVisual417.cs`, `EmeraldSleeveGeometry419.cs`, `GameplayScreen.cs`, `GameplayHUD.cs` and `App/PreLevel/Runtime/ObstacleIntroductionRules.cs`.
- Art/import: the two new PNGs and `Casing.shader` in `Gameplay/Art/Review419/Resources/HOTR_Sleeve419`, with `Verification/Editor/SleeveArt419Import.cs` configuring only those textures.
- Verification: `LevelThirteenSleeves419Verification.cs`, the new Level 13 introduction expectation in `ObstacleIntroduction98Verification.cs`, and the Review419 build/device/evidence tools. Current handoff and this review record the completed gate.

## Remaining differences

The observed protective-cover sequence is represented explicitly, but exact later refill RNG, power creation and cascade parity remain open. The first local reference swipe leaves all eight objectives and floor 95, with one cracked cover; the next recorded reference swipe is rejected locally. The current retained manifest records fifteen board actions / 24 moves left. The local eleven-action / 28-move diagnostic route is not equivalent-difficulty evidence. An older review's thirteen-action clear was a local diagnostic, not the current reference trace.

One retained after-receipt is the Android Home screen. It is excluded from visual gameplay-state claims. Valid opening/after-first/later-before screens support the cover-stage comparison. The local informational introduction does not establish identical reference tutorial choreography.

Production app/profile, hosted catalog/worker, backend, purchases and advertisements were neither changed nor certified by this isolated preview. Level 12 is **OWNER_APPROVED**. Level 13 remains **IN_REVIEW** until the owner reviews the corrected obstacles.
