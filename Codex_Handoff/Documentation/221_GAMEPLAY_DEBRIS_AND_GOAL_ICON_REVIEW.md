# 221 — Gameplay debris and objective icon fit

## Findings and changes

- The M46 obstacle hit accent stayed fixed on the cleared cell for up to one second. The removed body ends after 0.24 s. `BoardPresentation` now ends the clear accent with that body, bounds partial-hit accents to 0.26 s, and fades the last frames. Cabinet's fixed accent follows the same bound. Flying fragments keep their separate motion.
- Obstacle fragments could appear to pause near the top of their arc as horizontal drag stopped their travel. A small downward drift after launch keeps them moving; they fade only as they pass the camera bottom. Their material sprites and damage logic are unchanged.
- R1 tile break frames previously ended after 0.53 s at the original cell. They now remain for 0.88 s, descend progressively by roughly 1.3 cells, and fade at the end. This affects presentation only.
- `GoalIconLayout106` still used alpha bounds measured from the retired 512 px obstacle art. The current R2 crate, moss, stone, pail, case, gate and rainlight dimensions differ. Updated bounds fit their visible artwork into the existing 60 px masked objective slots without changing the header or goal values.

## Verification

- Unity 2022.3.62f3 `GameplayAnimationR1Verification`: **PASS, 1,630 checks**, including new tile duration/descent and impact cutoff checks. `Verification/Evidence/GameplayDebris221/UnityCheck.json`.
- Unity 2022.3.62f3 `GoalOptics106Verification`: **PASS, 7,425 checks**, nine imported source-alpha checks, 108 actual HUD layouts, 12 GPU layouts and all 50 level goal definitions. `Verification/Evidence/GameplayDebris221/Native/GoalOptics106.json`. The first headless attempt could not render GPU pixels; the normal graphics rerun passed.
- Signed Android sandbox v271: **PASS**, zero build errors/warnings, SHA-256 `1142893bebbcb5a57aec9f0be9a4ddc0a8ecbbfbedd7b24f30aa90fd8d7683f5`. APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox271.apk`; isolated build report: `C:/HOTR_Direct140/DirectSandbox04/Verification/Review271/Native.json`.
- Realme RMX3938 v271: in-place update retained the 5,600-coin wallet, Level 13 and four lives. `Verification/Evidence/GameplayDebris221/Phone271_Board.png` shows all three objective icons within the cream panel. `Phone271_RamClear.mp4` and `Phone271_GoldenObstacle.mp4` show crate debris descending and clearing, a brief hit flash, and tile fragments during the resulting cascade. After the Golden hit, the crate count went from 32 to 31. The focused game-process log had zero Unity/AndroidRuntime errors. The Level 13 attempt remains active with 32 moves; it was not abandoned for this check.
- LDPlayer v270 additionally exercised a match against crate and stone rows and captured the three-objective HUD. v270 was an intermediate timing build; v271 is the corrected final build on the phone.

## Limit

The device captures cover crate destruction and tile breaks, with stone, pail, moss and other obstacle artwork checked in the Unity HUD fixtures. They do not prove every obstacle-family debris animation or every power-up combination on hardware. The 0.88 s tile tail slightly increases simultaneous visible effect sprites in very dense cascades; no perceptible stall occurred in these short captures, but a long dense-burst performance run was not made here.
