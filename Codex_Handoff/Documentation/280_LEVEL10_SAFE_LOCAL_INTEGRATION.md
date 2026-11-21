# Review 280 — Level 10 Safe local integration

10 November 2026. Level 10 is now the next reference-informed **local Unity campaign** level. The hosted catalog, replay worker, production APK, VPS, and player data were not changed.

## Observed reference and local adaptation

The retained Match Villains Level 10 recording shows 9 columns, 10 rows, 86 active cells, 28 moves, a 25-coin goal, and one opaque 5×5 Safe in the lower middle. A red counter starts at 20 and falls to 15 after the guided first match. A later capture shows a green counter at 17, followed by 25 revealed coins; the attempt won with 16 moves remaining while using three selected starting aids. The recording does not isolate the green starting quota, exact damage schedule, aid insertion, or all collection rules.

HOTR's authored opening uses the same recorded geometry, move budget, footprint, and goal count. It has 61 initial gems, four tile colors, and original Safe and coin art. Removed red gems lower the first counter; when it reaches zero, green gems lower the second counter; the Safe then reveals 25 fixed coins. The green quota of **20** and the detailed collection rules are local balancing proposals. They must not be presented as verified Match Villains mechanics. The Level 10 lesson is localized in the existing five supported languages. All state changes live in `BoardModel` pieces and goals, and checkpoint version 3 restores Safe phases and coins after interruption.

The former 9×9 Level 10 JSON is retained byte-for-byte under `HOTR_LegacyLevels280`, with its exact SHA-256 source and original surface/mask hashes. `VersionedLevel117` resolves an older saved attempt by hash and rejects unknown hashes. Active Level 10 uses its existing TextAsset GUID, so asset references are preserved.

## Evidence

- [Isolated Unity model](../../Verification/Evidence/Review280/Level10IntegratedModel.json): 9×10, 86 active cells, 28 moves, 21 legal opening swaps; red, green and coin phases observed; 25 coins revealed; a bounded search won in 10 accepted actions with 18 moves remaining and restored a checkpoint after every action. This is a playability check, not human balance approval.
- [All-campaign validation](../../Verification/Evidence/Review280/CampaignLogic.json): all 50 local openings and five existing replay paths pass. [Versioned saved-attempt checks](../../Verification/Evidence/Review280/Versioned/VersionedLevels117.json): 531 checks pass, including old Level 10 source/art and checkpoint restoration. [Graphics guard](../../Verification/Evidence/Review280/GraphicsGuard/GraphicsGuard117.json): 26 checks pass, including corrupt and missing retained sources.
- [Android preview build](../../Verification/Evidence/Review280/AndroidBuildE/BuildReceipt.json): separate development package `com.heartoftherain.integration280`, built on E:, with zero Unity build errors/warnings. Gradle emitted a 32-bit-only warning for this emulator preview; it is not a release artifact.
- [LDPlayer gameplay run](../../Verification/Evidence/Review280/AndroidDeviceChecksE.json): actual `GameplayScreen` on OPPO PJJ110 emulator, ten accepted actions, red/green/coin phases, zero remaining coin goals and empty cells, zero Unity errors/exceptions. The [equal-size comparison](../../Verification/Evidence/Review280/Comparison.html), [opening](../../Verification/Evidence/Review280/AndroidOpeningE.png), [green counter](../../Verification/Evidence/Review280/AndroidGreenE.png), and [coin reveal](../../Verification/Evidence/Review280/AndroidCoinsE.png) capture the rendered UI. An initial TMP counter was off-screen due to mixed anchor coordinates; the final UI.Text counter with a dark edge is visible on Android.
- Original generated raster art is integrated at `Unity/Assets/HeartOfTheRain/Gameplay/Art/Review280/Resources/HOTR_Level10/Safe.png` and `Coin.png`, with Unity `.meta` files and atlas bindings. The built-in image generation tool produced project-specific Safe/coin concepts; the selected outputs were copied into the E: workspace.

## Remaining gates

This preview did not exercise Home-to-Home profile settlement, a real phone, hosted attempt replay, or paid services. The hosted schema125 catalog and worker still serve their existing Level 10; changing them requires the separately prepared schema126 historical-attempt migration and fresh VPS backup. Level 10 human difficulty, exact green quota, and reference mechanics need more observed footage. Levels 11–41 still need reference-informed adaptation; Levels 42–50 await the owner's reference material.
