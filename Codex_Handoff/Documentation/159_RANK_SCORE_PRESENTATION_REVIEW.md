# Review 159 — ranking score presentation

3 November 2026. The owner identified the light-blue `TA_Stat` backing on rows ranked fourth and below and a right-shifted score group on the first-place card.

## Change

- Removed the separate `TA_Stat` score backing from Player and Team ranking list rows. The score icon and number remain on the cream card with dark text. Team score text has a wider slot, with the team-name slot shortened enough to keep a gap between them.
- The podium score icon and value are positioned together as one centered group. This applies to Player levels and Team points at all podium ranks, including first. The medal, name, score value, ranking order, card art, hit targets and data source are unchanged.

## Verification

- Unity 6000.3.27f1 Editor R3 fixture passed **1,005 checks**, including score-group centering, absence of row score backing, text fit, score containment, medal assignment and 360×640/390×844 rendered captures. See [comparison](../../Verification/Evidence/Review159/Comparison.html).
- Signed direct sandbox Android **0.9.171**, version code 171, built with zero errors and three existing vendor warnings. It installed over v170 on the connected realme. The app opened Home and Ranking; Level 13, 3,250 coins and 4/5 lives survived the upgrade. The recent phone log excerpt had no fatal or Unity null-reference exception.

The phone currently shows no opted-in ranking entries, so its Android capture cannot show a populated row or podium. The populated-card visual evidence is the Editor-only fixture; a live Android populated-ranking comparison remains open. No leaderboard privacy setting or server data was changed during this review.
