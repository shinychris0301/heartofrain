# Review 158 — ranking card vertical balance

3 November 2026. The owner showed that R3 ranking card avatars and captions sat high, leaving visible unused space beneath them.

## Change

`LeaderboardR3Layout118` now uses card height when placing the avatar/badge, caption and score group. The content moves down as podium cards grow on taller phones, while the medal remains attached to the card footer. In list rows, names are centered against the panel height; avatar/badge, rank and score artwork receive a small optical adjustment. The same rules apply to Players World, Players Region and Teams. Card dimensions, sprites, hit targets, rank order and data sources are unchanged.

## Verification

- Unity 6000.3.27f1 Editor R3 fixture: **971 checks passed** at 360×640 and 390×844. New checks verify podium whitespace balance, avatar/name/score order, row icon centers, contained labels, existing medals and hit bounds. See [comparison](../../Verification/Evidence/Review158/Comparison.html).
- Signed direct sandbox Android **0.9.170**, version code 170, built with zero errors and three existing vendor warnings. It installed over v168 on the connected realme and v169 on LDPlayer. On the realme, Level 13, 3,250 coins and 3/5 lives remained after upgrade. Before the upgrade, its unranked personal card was visible; afterward it was absent as intended. No recent fatal or Unity null-reference exception appeared in the phone log excerpt.

The phone's ranking currently says no players have opted in, so a populated leaderboard card could not be captured there without changing account privacy or seeding service data. The populated-card alignment evidence is from the Editor-only visual fixture; live populated Android confirmation remains open. The realme was on Ranking before installation, with no active level or payment sheet visible.
