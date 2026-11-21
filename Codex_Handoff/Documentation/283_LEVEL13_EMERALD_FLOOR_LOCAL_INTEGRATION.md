# Review 283 — Level 13 Emerald and covered-floor local integration

## Reference and implemented opening

The retained Match Villains Level 13 opening in `Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T132631_145102900_BS_L013_A01_BlueRedH3_before.png` shows 9 columns, 11 rows, 39 moves, four upper vertical crystals, four lower bars pointing left, and a floor objective of 95. Its recorded run cleared with 26 moves left. The capture does not establish every hidden hit or floor-spread rule.

The local active `C01_L013.json` now has the observed opening geometry and counts: 99 active cells, 35 gems, four seven-cell vertical Emerald rods, four eight-cell reverse horizontal rods, four initially covered floor seeds and goals of eight Emerald actors plus 95 floor cells. The lower bars are original violet counterparts of HOTR's Emerald rods. The implemented hit rule is local: each hit retracts the pointed end toward the socket; the actor goal decreases when its last segment clears. The existing covered-floor mechanic provides the second goal. No shared Golden/Golden or unrelated obstacle rule was changed.

The old 9×11 crate, stone and pail Level 13 source and 606×734 graphics are retained in `Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels283`, with exact hashes in `Graphics.json`. `VersionedLevel117` resolves old saved attempts by their prior hash, and the graphics build guard checks both source and image bindings. Unknown hashes still fail closed.

## Art and presentation

The existing green Emerald sprites are used for upper vertical rods. Two original violet sprites, `AmethystShaft.png` and `AmethystTip.png`, live under `Unity/Assets/HeartOfTheRain/Gameplay/Art/Review281/Resources/HOTR_Level13`. They were made with the built-in imagegen edit tool from the existing green shaft and tip as visual guides. The shaft prompt called for the same tall rectangular silhouette and transparent background with longitudinal violet facets; the tip prompt called for a pointed violet crystal cap and restrained gold ornament. Their separate `.meta` GUIDs and `M48Chapter01Boards.asset` bindings are retained. The rendering code mirrors the horizontal rod so its pointed end is on the left and the socket is on the right. Atlas prewarm includes the new keys. The Android captures show both orientations filling the board cells without clipping.

## Verification

- Unity 2022.3.62f3 native model and presentation: opening counts and legal swaps, purple/green sprite bindings, reverse hit/retraction, checkpoint restoration, floor art dimensions 606×734, and a bounded model win in 13 accepted actions with 26 moves remaining. `Verification/Evidence/Review283/Level13IntegratedModel.json` reports `PASS_LEVEL13_CANDIDATE_MODEL`.
- Native campaign validation passed all 50 openings and five known replay paths (`Review283/CampaignLogic.json`). Saved-attempt/versioned resolution passed 555 checks (`Review283/Versioned/VersionedLevels117.json`). The legacy graphics build guard passed 32 checks (`Review283/GraphicsGuard/GraphicsGuard117.json`). The first graphics run caught a missing 734-pixel allowance for archived Level 13; the corrected guard passed. That initial failure is retained in the local E: build log.
- An isolated Unity 6000.3.27f1 Android development APK built with zero reported errors/warnings (`Review283/AndroidBuildA/BuildReceipt.json`). On LDPlayer, the real `GameplayScreen` preview reported `PASS_LEVEL13_EMERALD_ANDROID`, 13 accepted actions, 26 moves remaining, both goals zero, no empty cells, and zero managed errors or exceptions (`Review283/AndroidBuildA/Device/Review283_DeviceChecks.json`). Opening, first-hit, shortened, cleared and terminal captures are in the same Device folder. See `Verification/Evidence/Review283/Comparison.html` for equal-size opening and progression images.

## Limits and next gate

The local automated clear reaching the reference's move total is not proof of identical source-game rules or human difficulty. The specific actions and refill differ. This review did not use a physical phone and did not deploy a hosted catalog, replay worker, VPS change or production APK. The new local Level 13 needs human play and the existing guarded hosted history/catalog cutover before release. Level 14 is the next reference-informed local gameplay candidate; Levels 42–50 still await source material from the owner.
