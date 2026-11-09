# 234 — Board power-up animation review

## Finding

The active M46 board renders match-created Rocket, Bomb, Rainbow Orb, Rain Seeker, Golden Seeker and their approved combinations from the retained original M48 atlas. Hammer, Axe, Ram and Atlas use the updated R2 bodies and R1 effects. The Rocket regression was in presentation timing, not a missing sprite: playback skipped the first 0.84 seconds of its one-second anticipation, and a centered Rocket crossed toward either edge at 18 cells per second. On the realme v287 Level 16 capture, the main horizontal flight occupied only a few recorded frames before the board refilled. The original plume, contact and wake clips were bound, but their brief exposure made the action feel weak.

## Change

- Retained the original Rocket body, atlas clips and activation rule. Reduced the Rocket-only playback skip to 0.68 seconds (0.72 for a triggered Rocket), so its charge is visible.
- Reduced a single Rocket's lane speed from 18 to 14 cells per second. Strengthened its existing ignition, jet, wake and contact sprite scales modestly, and emitted the original StarTrail along the full active lane. The other power-up and booster timings/art remain as before.
- Filtered StarTrail in the live plan by the authored active-cell mask. This prevents the added sparks from floating over holes in irregular boards. No board mask, damage rule, target, reward or inventory code changed.

## Scope checked

| Effect family | Review result |
| --- | --- |
| Horizontal and vertical Rocket | Original flight, charge, jet, wake, contacts and spark sprites resolve; adjusted timing and scale as above. |
| Bomb | Original detonation and burst clips resolve; no timing change. |
| Rainbow Orb | Charge, link, packet, target, hit and star clips resolve; no timing change. |
| Rain and Golden Seekers | Original flight, trail, shadow, target and impact clips resolve; no timing change. |
| Approved power combinations | All 22 planner kinds (including single powers) resolve 136 distinct original effect clip bindings. Golden + Golden remains undefined and was not added. |
| Hammer, Axe, Ram, Atlas | All 28 sampled tool-effect draws remain on their approved updated visual path. |

## Verification

- Unity 2022.3.62f3 `GameplayVisualSplit220Verification`: **PASS, 14,219 checks**. It checks both Rocket orientations, their visible flight windows, original atlas references for all 22 planner kinds, and Rocket sparks on an irregular Level 16 mask. [Report](../../Verification/Evidence/PowerFx234/VisualFinal/UnityCheck.json).
- Unity 2022.3.62f3 `GameplayAnimationR1Verification`: **PASS, 1,630 checks** for retained R1 tile, obstacle and tool resources. [Report](../../Verification/Evidence/PowerFx234/AnimationCheck.json).
- Unity 2022.3.62f3 `MixedPowerSwapVerification`: **PASS, 4,113 checks across 360 swaps**. The test now checks the original power-up atlas for newly created pieces, matching the approved Review 220 visual split; swap and creation behavior remains unchanged. [Report](../../Verification/Evidence/PowerFx234/Swap/Mixed_Swap_Checks.json).
- Signed Unity 6 direct sandbox v289: **PASS, zero build errors and zero warnings**. Package `com.heartoftherain.game`, version code 289, release signing preserved, sandbox channel. [Native receipt](../../Verification/Evidence/PowerFx234/Build289/Native.json). This is a test APK, not a production update.
- Physical realme v287 baseline: Level 16 horizontal Rocket consumed one move and cleared its row; its short visual beat is recorded in [video](../../Verification/Evidence/PowerFx234/PhoneBeforeRocket_v287.mp4) and [contact sheet](../../Verification/Evidence/PowerFx234/PhoneBeforeRocket_v287.jpg). The test left the Level 16 attempt active with 29 moves, 5/5 lives and the 2,350-coin wallet.
- Native LDPlayer v289 (fresh isolated account): confirmed installed version code 289 and captured the live Rocket [video](../../Verification/Evidence/PowerFx234/EmulatorRocket.mp4)/[frames](../../Verification/Evidence/PowerFx234/EmulatorRocketSheet.png), Bomb [video](../../Verification/Evidence/PowerFx234/EmulatorBomb.mp4)/[frames](../../Verification/Evidence/PowerFx234/EmulatorBombSheet.png), Rainbow Orb [video](../../Verification/Evidence/PowerFx234/EmulatorOrb.mp4)/[frames](../../Verification/Evidence/PowerFx234/EmulatorOrbSheet.png), and Golden Seeker from the fourth start booster [video](../../Verification/Evidence/PowerFx234/EmulatorGoldenSeeker.mp4)/[frames](../../Verification/Evidence/PowerFx234/EmulatorGoldenSeekerSheet.png). A further cascade-created Seeker also flew to a target [video](../../Verification/Evidence/PowerFx234/EmulatorGold.mp4), but its exact subtype was not confirmed from the image alone. Rocket's original body and paired flight remain visible through the charge, lane pass and impacts; the other captured families retain their original effect sequence. These are native emulator captures, not physical-device post-change proof.

The [comparison page](../../Verification/Evidence/PowerFx234/Comparison.html) puts the realme Rocket baseline beside the updated Android capture and includes the other power-up footage.

## Remaining device check

The realme disconnected during v289 compilation. LDPlayer ADB remained offline, but its native app registry reported version code 289 and the game's running render window was captured directly through Win32, including each activation above. Once the active phone attempt is completed and the device reconnects, install v289 in place and record the updated Rocket on the physical display, including vertical flight when available. Native visual checks of every power combination and unambiguously identified Rain Seeker remain open; the 22 plan kinds have Unity clip coverage. No physical-device post-change parity is claimed yet.
