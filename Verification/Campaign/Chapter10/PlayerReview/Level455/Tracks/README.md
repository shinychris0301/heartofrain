# Level 455 · The moment the Blueprint opens

**Removing the last pin leaves the tracks intact.** A separate match or power in the same move can strike them once the sheet opens. The Emerald counter stays at ten until a track is completely gone. A cracked sleeve or an exposed green track still occupies the original cells.

## Corrected presentation timing

[Compare the impact](../Gallery.html#fix) · [Earlier image](Frames/Before/Trial78.png) · [Same instant after correction](Frames/After/Trial78-SameTime.png) · [First corrected chips](Frames/After/Trial78.png) · [Draw sample comparison](Frames/Comparison.json)

The fix uses the winding duration from the renderer. The original model and the child launches keep their timing. In the [new replay check](Tracks.json) both early contacts now occur 0.190 seconds after roll start. All 183 replays agree between the direct and worker preparation paths. The two later contacts at 0.368 seconds stay unchanged. These impacts may still occur within the longer 0.40-second reservation for falls.

In trial 78 ten chips had been drawn above paper about 28 ms into the roll. They first appear at 228 ms in the corrected Editor capture. Trial 33 had a Camera impact at an already exposed edge. Its halo now appears after winding, while the flying power's own flash remains at impact. This test sampled both sequences at 120 Hz in the Unity Editor. The videos play five times slower. The [gameplay events](Frames/After/Model.csv) are identical before and after the change.

## Reference observations

The [frame list](References.json) links the three attempts to their input records, screenshots and sampled colors. Rows below count from zero at the top.

* **Attempt one, 17 to 16 moves.** A horizontal Rocket and TNT strike the [last pin](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225616_528234700_Continuous_L455_A1_G1_1_before_1.png). The [two rolling edges](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225619_813225000_Continuous_L455_A1_G1_1_after_0.png) expose intact gray sleeves at the top and bottom as the blast passes. [Later in the same turn](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225621_049346400_Continuous_L455_A1_G1_1_after_1.png) the middle paper is gone and gray fragments scatter around cracks. In the [settled frame](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens/20261209T225625_504187600_Continuous_L455_A1_G1_1_after_4.png) rows 1–3 and 5–7 are fully green, row 8 is cracked and rows 0, 4 and 9 are still gray. All ten tracks remain at full length. The extra hits occur during the cascade. The screenshots do not identify each individual damage source.
* **Attempt two, 14 to 13 moves.** The [winged power and vertical Rocket](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_399642f8-e332-4301-bd12-df3a25ffb605/Screens/20261209T230212_085695300_Continuous_L455_A2_G0_9_after_1.png) open the sheet. All ten [gray sleeves](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_399642f8-e332-4301-bd12-df3a25ffb605/Screens/20261209T230219_805093500_Continuous_L455_A2_G0_10_after_1.png) remain intact.
* **Attempt three, 18 to 17 moves.** A [normal swap](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_521a984b-fb85-498c-880f-43b20edf4954/Screens/20261209T231205_639253300_Continuous_L455_A3_G0_5_after_0.png) from row 8 column 2 to row 8 column 3 creates a vertical four adjacent to the sheet. The [opening](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_521a984b-fb85-498c-880f-43b20edf4954/Screens/20261209T231210_528521900_Continuous_L455_A3_G0_6_after_0.png) shows ten intact gray tracks, three Cameras and blue target markings. The next [winged power and Rocket](../../../../../Evidence/MatchVillains237/ADBBlueStacks/Boot_521a984b-fb85-498c-880f-43b20edf4954/Screens/20261209T231217_220350700_Continuous_L455_A3_G0_7_after_1.png) crack row 5 and expose the green track on row 9. The goal counters still read ten Emeralds and three Cameras.

## Baseline clock check

The [managed probe](Tracks455.cs) replays the three archived solutions and 180 independent inputs up to the reveal. Every unpinning wave preserved ten Emeralds spanning 34 squares and all 20 sleeve layers. In 72 of 183 cases a later activation in the same move hit an Emerald. The [before report](BeforeTracks.json) uses the frozen game assembly with SHA-256 beginning `5db8f200`. It tests model and playback events outside Unity and renders no frames.

Of 20 later contacts inside the same merged power chain, four occurred within the 0.40-second reservation for the sheet. Two of these were earlier than the end of the 0.19-second winding animation. Negative time here means the impact began before the sheet started rolling.

| Trial | Seed | Turn | Child contact | Seconds from roll start |
|---|---:|---:|---|---:|
| 33 | 3114823287 | 5 | Camera | +0.062 |
| 78 | 978527099 | 3 | Emerald, row 5 | −0.010 |
| 107 | 1881591432 | 11 | Emerald, row 8 | +0.368 |
| 144 | 3327514070 | 6 | Emerald, row 9 | +0.368 |

In trial 78, enter the three swaps `(3,4) → (2,4)`, `(2,2) → (1,2)` and `(0,4) → (0,5)` from the lower left in game coordinates. The Rocket triggers a Seeker at 0.454 seconds into the last turn. The pin drops at 0.526. The child Seeker hits the Emerald at 0.596, then the roll begins at 0.606. This is a playback ordering issue. The model still correctly prevents damage from the action that removed the pin.

Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./run.ps1` from this folder for the current compiled game. The optional `-Assembly` parameter selects a different DLL. Use `-Baseline` with the original assembly to regenerate the before report. All temporary files stay on E.
