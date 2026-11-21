# Review 261 — original Violet obstacle candidate

Review 262 subsequently selected a different provisional refill seed for this still-isolated candidate. The path counts below describe the Review 261 seed and are retained as historical test evidence. See `262_VIOLET_REFILL_TRACE_AND_CANDIDATE_SEED.md` for the current candidate.

10 November 2026

## Scope and evidence

The retained Match Villains Level 7 opening shows a full 9-column, 10-row board: 63 violet flowers in the upper seven rows, 27 gems in the lower three rows, 30 moves, and a Violet goal of 63. Its first recorded accepted swap changes the display to 29 moves and 60 remaining flowers, opening/refilling three lower flower cells. The observation does not establish later flower durability, all power interactions, refill probabilities, or overall level balance.

Reference opening: `Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T114251_992846500_BS_L007_R2_RootQ03_1_before.png`.

Reference first action: `Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T114257_168589000_BS_L007_R2_RootQ03_1_after.png` and `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L007.json`. The candidate's 27 gem colors and first action now come from this same attempt.

## Implementation

- Created an original one-cell **Violet Bell** obstacle with purple bellflowers, indigo foliage, and an amber rain bead. It is original artwork, not a trace of the reference game. The source is `ArtSource/GameBoard/VioletBell_R1_Source.png`; the 64×64 runtime sprite is `Unity/Assets/HeartOfTheRain/Gameplay/Art/RevisionR2/Resources/HOTR_GameplayR2/Obstacles/Obstacle_VioletBell_R1.png`. The sprite has its own Unity GUID, a one-cell pivot and no mipmaps.
- Bound the same art to the board body and the Violet goal icon through the existing M48 asset banks; used the existing short body-hit squash for this new family. No existing obstacle or power-up sprite was replaced.
- Added `C01_L007_VioletCandidate_R1.json` as an **isolated candidate**. It contains the observed opening geometry and bottom gem pattern. One-hit HP for every flower and the candidate's subsequent refill seed are explicitly provisional; neither is proven for all reference turns.
- Routed only this isolated 9×10 candidate through the existing rectangular board surface and mask. The first capture exposed clipping because the live Level 7's irregular mask was selected; the second capture shows the full rectangular field. Live Level 7 and its saved-attempt geometry remain untouched.

The image-generation prompt used for the source was: “One original 2D match-3 single-cell blocker: a compact rosette of twilight bellflowers and carved rain leaves, five-bell silhouette, purple/lavender/indigo with an amber dew bead, square orthographic view, transparent corners, no text, no reference-game tracing.” The source was generated as a bitmap and mechanically resized for the runtime sprite.

## Verification

- Native Unity Editor model and imported-art check: `PASS_VIOLET_CANDIDATE261`. Opening 90 active cells / 63 flowers / 27 gems; the first recorded swap yields 29 moves / 60 flowers / a filled 90-cell board. Checkpoint restore matches settled state and live Level 7 remains unchanged. See `Verification/Evidence/Review261/VioletCandidate_Checks.json`.
- Actual `GameplayScreen` Play Mode check: `PASS_VIOLET_GAMEPLAY261`. The screen renders and settles the same turn, binds the Violet goal icon, and reloads live Level 7 without leaking the candidate. Captures at 360×640 and 390×844 are in `Verification/Evidence/Review261/`. See `VioletGameplay_Checks.json` there.
- Bounded model paths: `PASS_WIN_PATH_FOUND`. Ten of ten ordinary-action trials won with no empty settled cells or model faults; the four random-choice trials needed 22–28 actions and six objective-seeking samples needed seven. All ten winning paths replayed to the same settled state. This indicates reachability, while the unusually fast objective-seeking paths still require human balance review. See `Verification/Evidence/Review261/VioletPaths_Checks.json`.
- Project native baseline: 535 passed, zero failed. See `Verification/Evidence/Review261/Native_Checks.json` and `NativeVerification.log`. No C# compile warnings or errors were reported in that run.

These are Unity Editor checks, **not** Android or physical-device results. The candidate is not in the active campaign, hosted catalog, or a release APK. Promotion requires later reference-turn/power evidence, balancing, and Android gameplay verification. The observed first turn alone is insufficient for full rule parity.
