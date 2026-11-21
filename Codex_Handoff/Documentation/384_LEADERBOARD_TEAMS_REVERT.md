# Review 384: restore the original Leaderboard and Teams pages

The owner withdrew the Leaderboard and Teams redesign. The active Unity page layouts now use their pre-redesign presentation again: the Leaderboard's dark segmented tabs, three-position podium, original list and pinned-rank cards; the Teams discovery Find/Create tabs and member Chat/Mail tabs, original directory/chat spacing, button art and message avatars. Mail and saved rewards are reachable through their original tabs and controls. The procedural `LeaderboardTabSkin374` and its `.meta` were removed because no active page uses them.

Only presentation and its matching editor checks were reverted. Ranking and team service contracts, privacy, membership, chat writes, saved game data, gameplay, Journey, and the shared header/background/dock remain unchanged. Historical reviews 377, 382 and 383 describe withdrawn styling and are retained as evidence.

## Verification

- Unity 2022.3.62f3 Leaderboard offscreen UGUI check: `PASS_NATIVE_LEADERBOARD118`, 1,031 checks, zero errors. The restored podium, rows, dark tabs, Friends, regional scope and unranked state are captured at 360×640 and 390×844 in `Verification/Evidence/GoldenHeart/Review384/Leaderboard/Native/LeaderboardParity118`.
- Unity 2022.3.62f3 Teams access and alignment check: `PASS_NATIVE_TEAMS_ACCESS_ALIGNMENT157`, 79 checks, zero errors in `Verification/Evidence/GoldenHeart/Review384/TeamsAccess/Native/TeamsAccess109_Alignment157.json`.
- The broader Teams chat suite ran 46,215 checks. It reported 165 previously known visual-only glyph/capture failures; none of its failures came from service, mail routing, or mutation checks. Its report is `Verification/Evidence/GoldenHeart/Review384/Teams/Native/TeamsChatHelp110.json`. This suite is not reported as passing.

The restored preview is `E:\HOTR_BuildTemp\Review384\GoldenHeart_0.9.170_337_RevertedPagesPreview.apk` (SHA-256 `6b8860bf4899befa724316a8c9a7f2b3d103f7dc32c64b0f432e9000f3e20ae1`). `Verification/Evidence/GoldenHeart/Review384/SignedPreview/Native.json` reports a signed non-development build with zero errors and warnings; `apksigner` confirms the existing release certificate. The same APK hash was verified in LDPlayer's installed package. `Verification/Evidence/GoldenHeart/Review384/LDPlayer_Leaderboard.png` shows the restored dark tabs and `LDPlayer_Teams.png` shows Find/Create and the earlier directory card.

The old and reverted local previews both use version 0.9.170/code 337. This is a **local comparison build**, not a new RuStore upload candidate. No RuStore submission or physical-phone installation was performed.
