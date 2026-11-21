# Review 379 — Leaderboard and Teams design direction

## Scope and correction

The owner corrected the scope: **redesign Leaderboard and Teams only**. Keep the existing village header artwork, title treatment, page background, and shared bottom navigation. The Journey design concept made earlier in the turn is withdrawn; it was never connected to Unity. Its generated files remain marked as withdrawn because automatic approval review rejected deletion (`blocked by policy`). No Journey Unity source or asset was changed in this turn.

## Reference findings

- The project's recorded [Match Villains Leaderboard](../../Verification/Evidence/MatchVillains237/Windows/Screens/20261108T181914_598484900_Checkpoint010_Leaderboard_Players_after.png) puts category, region and result rows in a tight, readable hierarchy. It uses a strong selected state and dense row content. The current Heart of the Rain [Android empty state](../../Verification/Evidence/GoldenHeart/Review377/LDPlayer_Rankings.png) leaves most of the page without a defined content surface.
- The earlier [realme Teams member capture](../../Verification/Evidence/GoldenHeart/Review373/Realme_Teams.png) shows that the team summary and old segmented strip take substantial vertical space while message cards are oversized. Code 335 removed the Teams strip; a new physical member-chat capture is still needed. The stored Match Villains Teams capture from Level 10 is an unlock gate, so it does **not** prove the later chat layout.
- [Royal Match's official help](https://dreamgames.helpshift.com/hc/en/3-royal-match/faq/77-what-is-leaderboard/) confirms separate friends, global/local players and teams ranking contexts. Its [Teams help](https://dreamgames.helpshift.com/hc/en/3-royal-match/faq/52-what-are-teams/) describes communication and life sharing within a team. Those information routes support keeping our Leaderboard scopes and life request/chat functions while simplifying their presentation; the help pages do not establish pixel-level visual styling.
- The new direction adapts hierarchy, contrast, and compact controls. It does not reuse Match Villains characters, panels, badges, or row artwork. Existing Golden Heart chapter art, header and background remain the visual identity.

## Reviewable proposal

[Interactive 360×640 and 390×844 concept](../../Verification/Evidence/Visual379/LeaderboardTeamsConcept.html) · [side-by-side comparison](../../Verification/Evidence/Visual379/Comparison.html)

- **Leaderboard:** compact connected category control; a separate scope control; legible rank rows; a deliberate empty state that shows no player-rank card before a rank is available. Populated names and scores are labeled samples.
- **Teams discovery:** small identity introduction, search and Create grouped together, one recommended team card, invitations as a secondary route; no segmented page tabs.
- **Teams member:** compact team identity with Mail and Info actions, chat as the main surface, messages near the composer, and life request as a secondary composer action. Existing network and reward rules are unchanged by the concept.
- **Unchanged context:** the mockup uses the actual `Page_Riverside_R1` background and screenshot crops of the current header and dock. These are review aids. The Unity implementation should continue using its existing assets and localization bindings. The compact selected tab and shallow gold control edges adapt the reference's clear hierarchy to Golden Heart's own palette; no reference artwork is copied.

## Verification and limits

Edge rendered browser previews at 360×640 and 390×844. [Leaderboard rows](../../Verification/Evidence/Visual379/LeaderboardRows_360x640.png), [Leaderboard empty](../../Verification/Evidence/Visual379/LeaderboardEmpty_390x844.png), [Teams discovery](../../Verification/Evidence/Visual379/TeamsDiscovery_360x640.png), and [Teams member](../../Verification/Evidence/Visual379/TeamsMember_390x844.png) were inspected for clipping and hierarchy. This is **not** a Unity or installed-device test. No live Leaderboard or Teams layout, backend, APK, or player data was changed in this review. Before implementation, the page-specific layout must retain touch targets, localization, chat recovery and opt-in ranking behavior; then pass Unity and Android checks on both portrait sizes.
