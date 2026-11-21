# Review 282 — Level 12 horizontal Emerald, local integration

## Reference and authored opening

The retained Match Villains Level 12 capture in `Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T131440_914889400_BS_L012_Start_NoStarters_after.png` shows a 9-column, 10-row board with 82 active cells, 30 moves, 26 upper crates and four horizontal green bars across the lower four rows. The capture also shows a free Hammer instruction. The captured play shows the bars shortening from right to left. It does not establish their exact hit rules or the source game's refill algorithm.

The active Unity Level 12 now uses the observed opening geometry and counts, with four seven-cell Emerald bars, a 26-crate objective and a four-bar objective. The bar hit rule is a local adaptation: each accepted hit removes its rightmost segment, and the last segment advances the Emerald goal. The prior 9×11 crate/pail Level 12 source and 606×734 graphics are retained by exact hash in `Resources/HOTR_LegacyLevels282` for unfinished attempts. Unknown level hashes fail closed. The new art uses a generated 606×670 surface and mask; it does not alter the older artwork.

The left socket is an original bitmap generated with the built-in imagegen tool and copied to `Unity/Assets/HeartOfTheRain/Gameplay/Art/Review281/Resources/HOTR_Level12/EmeraldBarSocket.png`, with its Unity `.meta` GUID preserved. The prompt requested an original compact blue-steel and muted-gold left socket for a horizontal emerald bar, transparent background, facing right, with no text or branding, using the existing Emerald shaft only as a material and palette reference. The shaft and pointed tip reuse the Level 11 Emerald art and rotate in the live drawing layer.

## Rendering defect found and corrected

The first Android preview showed vertical pillars despite the horizontal model. `BoardPresentation.SampleLive` copied position, family and HP into a reusable scratch piece but omitted its `horizontal` flag. The Emerald presentation therefore followed its vertical branch. The copy now includes `horizontal`; the editor verification asserts four horizontal shafts, four rotated tips and four left sockets. The second Android preview is the visual acceptance build.

## Verification

- Unity 2022.3.62f3 native `Level12Emerald282Verification`: 9×10, 82 active cells, 28 gems, 26 crates, 4 bars/28 body cells, 30 moves, 3 legal opening swaps; the rightmost bar cell retracts on hit, last hit reduces its objective, checkpoint retains orientation, and a bounded model search wins in 12 accepted actions with 18 moves remaining. See `Verification/Evidence/Review282/Level12ModelB.json`.
- Unity native campaign validation: all 50 openings and five replay paths pass (`Review282/CampaignLogic.json`). Saved-attempt resolution passes 547 checks, and legacy graphics pass 30 checks (`Review282/Versioned/VersionedLevels117.json`, `Review282/GraphicsGuard/GraphicsGuard117.json`).
- Isolated Unity 6000.3.27f1 Android development package `com.heartoftherain.integration282` builds with zero reported errors/warnings (`Review282/AndroidBuildB/BuildReceipt.json`). It does not overwrite the published app or use release signing.
- LDPlayer rendering and gameplay evidence is under `Verification/Evidence/Review282/AndroidBuildB/Device`; the device report is `PASS_LEVEL12_EMERALD_ANDROID` with 12 accepted actions, 18 moves left, zero empty cells, zero errors and zero exceptions. The opening, shortened and settled images show the bars within the board and their right-to-left retraction. The first build's vertical defect remains under `AndroidBuildA` as regression evidence. See `Verification/Evidence/Review282/Comparison.html` for the equal-size opening comparison.

## Open differences and release boundary

The free Hammer instruction and its no-move-cost tutorial action are not yet implemented for Level 12. The Emerald hit rule and first-play difficulty are local adaptations, not verified Match Villains parity. The reference goal display places Emerald before crate; the current HOTR HUD sorts crate before Emerald. The board art, gem symbols, character portrait and Emerald materials are original HOTR designs, so pixel parity is neither claimed nor the acceptance target for this local gameplay candidate. The automated local clear takes 12 actions/18 moves left, while the retained reference run took 19 accepted moves/11 left; this is not a human difficulty assessment. No physical phone, hosted catalog, worker, VPS or published APK was changed in this review. The live production service still needs its versioned catalog/worker cutover and separate saved-attempt migration gate before this board can be released.
