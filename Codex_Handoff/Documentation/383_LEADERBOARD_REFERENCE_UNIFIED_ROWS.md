# Review 383: Leaderboard from the supplied reference

**Superseded on 15 November 2026:** the owner requested the original Leaderboard and Teams pages. Review 384 restores the earlier page-specific layouts; this file records historical work only.

The supplied image shows a cream and gold ranking list, blue selected tabs, inset avatar frames and a blue self row. The owner clarified that ranks 1–3 must use the **same horizontal panel format** as rank 4 and below, so the reference podium is intentionally replaced by uniform stacked cards.

## Implemented

- All player and team ranks use the same full-width cream card, rank plate, avatar or crest footprint, name and score alignment. The first card has a slight warm tint and the existing gold, silver and bronze medal art remains a small rank accent.
- Rows are 54–58 layout units high with a 2-unit model gap. Portraits are masked inside a 40-unit footprint with a thin gold rim. Rank plates and the self card use separate procedural nine-sliced art; the self card has a pale blue face with a gold border.
- The connected Friends/Players/Teams bar has a cream track and deep blue selected segment. The World/Region switch uses the same blue selection. The privacy action is in the header so it cannot overlap the first full-width ranking row.
- The page continues to use the existing illustrated background and shared main navigation. Ranking actions, opt-in privacy, regional availability and backend response validation are unchanged.

The reference's sample names and values are illustrative. Live player scores still mean **server-verified completed levels (0–50)**; team scores retain their existing team metric. The gold star is a visual rank emblem, not a new currency or scoring rule. Other players' selected portrait IDs are not part of the current backend leaderboard response, so the live app uses a contained neutral avatar for them; the editor-only visual fixture uses three existing portraits to check framing. No synthetic roster is included in player builds.

## Verification

Unity 2022.3.62f3 native GPU verification: `PASS_NATIVE_LEADERBOARD118`, 1,003 checks, zero errors at `Verification/Evidence/GoldenHeart/Review383/LeaderboardVerified/Native/LeaderboardParity118/LeaderboardParity118.json`. Captures at 360×640 and 390×844 cover Players, Teams, regional scope, unranked state and Friends. The suite checks equal card geometry and order for ranks 1–5, contained avatar/crest artwork, score spacing, rank plates, tab materials and privacy placement.

The signed code-337 Android preview completed with zero build errors or warnings at `Verification/Evidence/GoldenHeart/Review383/SignedPreview/Native.json`. Its revised page was then withdrawn in Review 384. It was not submitted to RuStore.
