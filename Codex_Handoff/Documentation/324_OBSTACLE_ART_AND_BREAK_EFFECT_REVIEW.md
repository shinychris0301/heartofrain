# Review 324 — obstacle art and destruction feedback

## Cause and changes

The active crate used three visually similar states while its final impact and flying fragments still resolved to retired orange-crate animation resources. The Spirit Box had a busy small intact sprite and no corresponding opening burst. Emerald and amethyst pillar hits showed a glint without a body-matched segment break; violet bellflower damage had no dedicated effect. The Safe and Vault unlock flash was too brief to read. A row tool multiplied the crate's eight fragments by every crate it struck, covering much of the board.

The active board now uses one blue, gold and warm-wood crate family with clearly separate pristine, split and nearly empty states. Its objective icon uses the same family. A matching crate burst and two matching fragment sprites replace the retired clip and fragments in the live renderer. A row impact emits at most three pieces per crate; an isolated crate can still emit up to six. The Spirit Box now has an intact navy, teal and gold body matching its timed opening burst. Emerald and amethyst pillar hits use color-matched shatters at the damaged tip, violet bellflowers emit a short petal burst, and Safe/Vault opening keeps its centered glint long enough to read. All effects expire; obstacle HP, goals, scoring and reward settlement are unchanged.

I also inspected the active moss, stone, case, gate, spirit pod, cabinet and vault art at source size. These existing R2/animation assets share the game's painted materials, blue/cream/gold accents and readable silhouettes, so they remain in place. Their existing authored break clips and debris profiles continue to resolve through the same renderer.

These bindings live in `Unity/Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset`, `M48GameplayUIAssets.asset`, and the M46 renderer/resolver. New transparent PNGs and their stable `.meta` files are under `Unity/Assets/HeartOfTheRain/Gameplay/Art/Review324/Resources/HOTR_Obstacles324/`. The historical source assets remain available for older pinned attempts.

## Verification

- Unity 2022 focused editor check: `Verification/Evidence/Review324/ObstacleArt324_verified5.json` reports `PASS_OBSTACLE_ART324`. It verifies live body and HUD bindings, all 11 new resources, crate HP3→HP2→HP1, matching final burst and fragments, a bounded nine-crate impact, finite Spirit Box, emerald/amethyst and violet effects, Safe unlock, and prefetch.
- The final isolated Unity 6 Android development preview (`com.heartoftherain.integration324`) built with zero errors and warnings: `Verification/Evidence/Review324/Android/BuildFinal4/BuildReceipt.json`. On the realme RMX3938, actual GameplayScreen Level 17 completed 12 accepted actions with 18 moves left, every active cell filled after each action, and zero managed errors or exceptions: `Verification/Evidence/Review324/Android/realme-final/Review324_DeviceChecks.json`. Its crate impact and Spirit Box frames and a continuous 27.95-second phone recording are in that same directory. `Verification/Evidence/Review324/Comparison.html` compares the old opening with the new art and the initial crowded row impact with the reduced final impact.

## Remaining gate

Violet petals and crystal/safe effects have focused Unity sampling checks but have not been captured during live phone play in this review. The isolated preview does not test RuStore distribution or hosted attempt replay; no production APK or VPS service was changed. LDPlayer's package manager returned `INSTALL_FAILED_MEDIA_UNAVAILABLE` during a fresh preview install, so the final Android visual check used the realme instead.
