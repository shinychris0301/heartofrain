# 220 — Original board power-ups with updated booster tools

## Decision and cause

The owner clarified that Hammer, Axe, Ram and Atlas must keep the updated R2 art and R1 effects. Only match-created board power-ups should return to their original M48 atlas artwork and animations. Review219 had restored the four tools instead. The R1 visual resolver also intercepted every `power` draw, so switching its global flag would have changed both categories together.

## Implementation

- Board power-up resting, creation, flight, activation, target, charge and combination draws use a separate `originalPower` bank. It reads the retained authored atlas manifest and frames. The R1-only Seeker split substitute was removed so the original paired animation plays.
- Pre-level selection, Shop bundle, inventory and reward popups now use the retained original Rocket, Bomb, Rainbow Orb and Golden Seeker icons. This does not change the four updated in-level tool icons.
- Hammer, Axe, Ram and Atlas bodies again bind to the updated R2 resources. Their HUD sprite GUIDs already point to the R2 icons. Tool effect draws use the R1 resolver and preserve the existing choreography. Tile and obstacle R2/R1 bindings remain as approved.
- Command and playback resource planners now distinguish original board-power atlas pages from R1 tool effects. Initial boards with a power-up request that original atlas. The old power-up pages are prepared through the existing bounded power-frame worker; R1 tool frames use the existing R1 worker. No board model or reward rule changed.
- `VerifyAndroidVisualInputs220.ps1` checks all thirteen gameplay/ad inputs copied into the isolated signed Android build, including the corrected interstitial controller from Review219.

## Verification

- Unity 2022.3.62f3 `GameplayVisualSplit220Verification`: **PASS, 13,443 checks**. It resolved all 186 original power clips, sampled six live M46 activation plans and checked original atlas prefetch, verified updated bodies/HUD icons and sampled 28 tool-effect draws against the R1 texture path. `Verification/Evidence/GameplayVisual220/UnityCheck.json`.
- Existing `GameplayAnimationR1Verification`: **PASS, 1,622 checks** for retained R1 tile, obstacle and tool visual resources. Existing `GameplayArtR2Verification`: **PASS, 251 checks** for retained R2 tile, obstacle and tool assets. The latter also verifies that live power-up resting sprites resolve to the original atlas.
- Signed Android v269 direct sandbox build: **PASS**, zero player errors/warnings, version code 269, SHA-256 `e9daa7668c47ee00f84d734ffa2da7939884c820267060148855fa8ad1e04ee9`. Build report: `C:\HOTR_Direct140\DirectSandbox04\Verification\Review269\Native.json`; APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox269.apk`.
- LDPlayer v269 was installed and launched. `Verification/Evidence/GameplayVisual220/LDPlayer269_Home.png` shows normal Home rendering; `LDPlayer269_PreLevel.png` shows original starting power-up icons; `LDPlayer269_Board.png` shows updated tool HUD icons with R2 tiles/obstacles. Atlas was used on this emulator board and its stock fell from 3 to 2 while the board changed. `LDPlayer269_AtlasFx.mp4` records a second activation; the short effect itself has not been frame-reviewed. A prior v267 run captured an original Rocket board body.
- After the owner finished the active Level 11 attempt, v269 was installed in place on the realme (`RMX3938`) and launched. `Phone_PreInstall.png` and `Phone269_Home.png` show 5,900 coins, 4/5 lives and Level 11 on both sides of the upgrade. `Phone269_PreLevel.png` shows the original Rocket, Bomb, Rainbow Orb and Golden Seeker icons. The package manager reports version code 269 and the app stayed alive; no gameplay attempt was started during this install check.

## Limit

7 November follow-up: the realme v269 gameplay pass exercised Hammer, Axe, Ram and Atlas, plus Rocket, Bomb, Rainbow Orb, Rain Seeker and Golden Seeker. Review221 then captured a Golden Seeker obstacle hit and Ram crate clear on v271 after the debris timing correction. These are live phone actions; rare multi-power combinations and every obstacle family remain untested on hardware. See `221_GAMEPLAY_DEBRIS_AND_GOAL_ICON_REVIEW.md`.

At the initial v269 build, the original atlas animation and new tool effect mappings were verified in Unity; the later physical-device follow-up is recorded above. The original pre-level icons are small source images and may appear less sharp than the R2 icons at high DPI. Two Android trust-anchor errors appeared in the phone log during startup; their source is not identified and no Home/pre-level failure was observed. The R2 power-up source textures remain in the asset package for historical GUID continuity but are not used by live board power-up draws.
