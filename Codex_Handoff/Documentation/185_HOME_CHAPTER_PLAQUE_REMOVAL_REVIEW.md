# Home Chapter 1 plaque removal

5 November 2026. The owner asked to remove the small Chapter 1 plaque directly beneath the Home header. `HomeLayoutEngine` no longer creates its group, artwork, chapter index, or chapter title in portrait or wide layouts. The compact Events access button now sits beneath the header rather than below the removed plaque. The chapter model and the separate Chapter 1 progress track remain available for progression and other pages; no asset or GUID was deleted.

## Verification

- Pinned Unity 2022.3.62f3 passed `HomeChapterPanelReview185.Run`: **610 checks** across five locales, five sizes, and Home/drawer layouts. It confirms the four plaque elements are absent, the header, level, progress, navigation and event controls remain, and compact Events access stays below the header. Log: `.verification-cache/Home185/HomeChapterPanel185_Editor.log`.
- Normal signed non-development Android v215 built with zero errors and three existing Yandex dummy-client warnings, SHA-256 `66133f2d69e823526545e9d4ae0eb8f7e92ae99f9527d66d8b7584499eb4066f`. It replaced v214 on LDPlayer; Home still shows Level 2, 3,300 coins and 5/5 lives. Focused `Unity:E` and `AndroidRuntime:E` logs were empty after launch.
- Equal-size **900×1600** v214/v215 Home captures show the plaque removed with the other controls in place. A **360×640** v215 capture confirms the narrow portrait layout. See `Verification/Evidence/HomeChapter185/Comparison.html`.

This visual change was checked on LDPlayer. An independent physical-device check remains open.
