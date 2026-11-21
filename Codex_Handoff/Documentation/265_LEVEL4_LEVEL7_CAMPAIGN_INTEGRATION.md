# Review 265 — Level 4 and Level 7 campaign integration

10 November 2026

## Change

The active M48 campaign bank retains its asset GUIDs and now reads the updated `C01_L004.json` and `C01_L007.json` definitions. Level 4 is a 9×9, 30-move covered-floor board with 76 cells to spread to. Level 7 is a full 9×10, 30-move Violet Bell board with 63 flowers. Their story beats and the existing Level 7 name remain. Candidate observation notes were removed from the active JSON.

The exact previous Level 4 and 7 JSON bytes and board-art bindings are retained in `Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels265`. `VersionedLevel117` resolves saved attempts by exact configuration hash; the graphics build guard checks archived bytes. Server-bound attempts also set `RestoredLevelGraphics` when their catalog hash selects an older board. The full 9×10 surface path now recognizes active Level 7, while archived 9×9 attempts keep their original art.

## Verification

- Unity 6 isolated E: project: [versioned-level report](../../Verification/Evidence/Review265/VersionedLevels117.json) passed 492 checks across 50 levels, including new and archived Level 4/7 checkpoint bindings. [Graphics guard](../../Verification/Evidence/Review265/GraphicsGuard117.json) passed 16 source/art tamper checks.
- Actual GameplayScreen Play Mode: [floor report](../../Verification/Evidence/Review265/FloorPlay/FloorGameplay_Checks.json) passed opening 30/76 and first guided 29/73, floor art, reveal and archived-moss reload. [Violet report](../../Verification/Evidence/Review265/VioletPlay/VioletGameplay_Checks.json) passed 30/63 to 29/60, objective art and archived-stone reload. The floor test used active `C01_L004.json`; Violet Play Mode still uses the candidate override, which has the same model fields as the active definition. A first GPU-capture attempt was mistakenly launched with `-nographics` and crashed in `Camera.Render`; the normal GPU Play Mode rerun passed.
- The isolated Android package `com.heartoftherain.integration265` read `uiAssets.boards.levels[3]` and `[6]` directly and did not set `VerificationLevelOverride`. Its [build receipt](../../Verification/Evidence/Review265/PhoneNative.json) reports zero compiler errors and warnings; APK SHA-256 is `a25784f2e01196f948e26133deba7349d93ab3b1419f4d9845ac90d63389ca38`. The [realme Android 16 run](../../Verification/Evidence/Review265/PhoneActiveGameplay265.json) won Level 4 in 9 actions with 21 moves left and Level 7 in 10 actions with 20 moves left. No empty settled cells or managed errors were recorded. [Level 4](../../Verification/Evidence/Review265/PhoneLevel4Opening265.png) and [Level 7](../../Verification/Evidence/Review265/PhoneLevel7Opening265.png) captures show both boards and objective icons within the 720×1600 screen.
- The separate preview package was uninstalled after evidence capture. The phone's published `com.heartoftherain.game` stayed at version `0.9.132` / code `298` with its profile untouched.

## Remaining gates

The exact reference action sequence still differs: Level 4's sixth action leaves 41 uncovered cells versus 40 in the reference, and the reference's fourth-action Bomb is absent. Level 7's fifth recorded swipe remains rejected after four matching goal counts. Automated wins do not establish human difficulty or full reference parity.

The hosted gameplay catalog and pinned replay worker still use the previous definitions. This client integration does not change the VPS or production APK. Connected players will receive server-bound older boards until a versioned worker/catalog migration is prepared and audited; pre-level objective preview for those server-bound attempts can temporarily reflect the newer client goal. Do not replace the hosted catalog without preserving existing attempt bindings and verifying replay worker pins.
