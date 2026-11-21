# Review 382: brighter Leaderboard and Teams

**Superseded on 15 November 2026:** the owner requested the original Leaderboard and Teams pages. Review 384 restores the earlier page-specific layouts; this file records historical work only.

The local Match Villains capture at `Verification/Evidence/MatchVillains237/Windows/Screens/20261108T181914_598484900_Checkpoint010_Leaderboard_Players_after.png` shows a connected ranking tab bar with a raised active segment, compact stacked cards, and portraits held inside their cards. This review adapts those layout ideas to the approved Golden Heart art and palette.

## Implemented in Unity source

- Leaderboard uses a cream connected tab bar with a light turquoise active segment and dark teal text. World/region controls use the same palette. The three podium cards, list rows, and pinned self row use ivory or mint-tinted cream instead of dark blue; score and member counts remain legible on narrow screens.
- Leaderboard list row gap is 4 layout units. Player portraits are 38 units in list rows and 37 in the pinned row, placed within masked avatar plates. Team badges are inset to the same footprint. Podium portraits/badges are limited to 50 units to clear the medals and names.
- Teams discovery rows are 88 units high with 6-unit gaps and 54-unit badges. Chat and life-request avatars are inset within their cards. Blue action buttons, including invitation entry, use the light turquoise enamel and dark teal labels. The earlier removal of the primary Teams segmented strip remains in place; Mail is reachable from Team Info.
- Header illustrations, page backgrounds, gameplay, backend contracts, and saved profile data are unchanged.
- The main Unity Player Settings now match the signed preview at version 0.9.169/code 336 so a later build does not reuse code 335.

## Verification

- Unity 2022 Leaderboard native GPU check: `PASS_NATIVE_LEADERBOARD118`, 911 checks, zero errors in `Verification/Evidence/GoldenHeart/Review382/LeaderboardFinal/Native/LeaderboardParity118/LeaderboardParity118.json`. It captured world/region, team and narrow-phone states.
- Unity 2022 Teams functional check after the invitation style fix: `PASS_NATIVE_TEAMS_CHAT_HELP_FUNCTIONAL110`, 675 checks, zero errors in `Verification/Evidence/GoldenHeart/Review382/TeamsFunctionalFinal/Native/TeamsChatHelp110_Functional.json`. The broader legacy visual suite still reports glyph-bearing/background-corner mismatches and should not be called passing.
- Native screen evidence includes `Verification/Evidence/GoldenHeart/Review382/LeaderboardFinal/Native/LeaderboardParity118/Players_World_390x844.png`, `Teams_390x844.png`, and `Verification/Evidence/GoldenHeart/Review382/TeamsGPU/Native/TeamsChatHelp110/Chat_ru_768.png`.

The final signed Android preview is `E:\HOTR_BuildTemp\Review382\GoldenHeart_0.9.169_336_CompletePreview.apk` (code 336, version 0.9.169, SHA-256 `620fe4308fd92d2abe3084fdafbe55b659ad8808a71f74c078fb588db4e4f732`). `Verification/Evidence/GoldenHeart/Review382/SignedPreview/Native.json` reports `PASS_DIRECT_LIVE293`, zero errors/warnings, release certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`. The same APK hash was verified in the installed package on separate LDPlayer instance `GoldenHeartFresh371`; captures `LDPlayer_FinalTeamsDiscovery.png`, `LDPlayer_FinalTeamsCreate.png`, and `LDPlayer_FinalRankings.png` show the live layout. ADB's installer failed there because LDPlayer denied SELinux `restorecon`; LDPlayer's own installer installed the package successfully, and its installed APK hash matches the source. The preview has not been submitted to RuStore. Real-device appearance for these changes remains open.

Automatic approval review rejected deletion of two superseded preview APKs in `E:\HOTR_BuildTemp\Review382` with the reason `blocked by policy`. They remain alongside the final APK; no other folders were removed.
