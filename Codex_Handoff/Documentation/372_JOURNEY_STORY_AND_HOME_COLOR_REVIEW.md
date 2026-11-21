# Journey story and Home color refinement

14 November 2026. The source project and signed full-game Android candidate
`0.9.163` (code 330) include this pass. APK:
`Release/RuStore/Builds/GoldenHeart_0.9.163_330.apk` (SHA-256
`968657A45A6FD3BE2E61F05101D94A3319FCF1011791BE975B30EFCDE2EB3832`).

## Changes

- Journey chapter plaques and their level-range plates use a selective blue
  lift. Gold borders, alpha and original sprite GUIDs are unchanged. The
  chapter heading is warm ivory; the level label is pale cream and sits eight
  logical units higher. On the realme, a blue plaque sample changed from
  RGB `(6,55,113)` to `(45,98,147)`.
- Opening a story now fills the safe screen. The tab bar disappears, the
  chapter image fills the upper area, and the text and navigation sit in a
  fixed bottom panel. Only long story prose can scroll within that panel.
  The image eases from 1.14× to 1× over 0.7 seconds while the text fades in.
  Reduced-motion mode shows the final state immediately.
- The existing Home header enamel and main tab bar are lighter without
  changing their shapes or icons. Realme samples changed from RGB
  `(14,48,87)` to `(34,72,108)` on the header and `(2,65,131)` to
  `(38,103,158)` on the dock.

## Verification

- Unity 2022 `JourneyReview.Validate` passes the list and full-screen reader
  geometry, plus Chapter 1 and 2 opening/ending bounds across five locales
  at 360×640 and 390×844. `RunFontStage` passes 40 cases and 2,985 checks.
- Unity 6 Android build receipt `Verification/Evidence/GoldenHeart/Review372/Native.json`
  reports zero errors, one unrelated IL2CPP compilation warning, production
  channel, and a verified release signature. The APK is 243,418,366 bytes.
- The realme installed code 330 in place and retained Level 17, 85.8K coins
  and five lives. `Realme_Home.png`, `Realme_Journey.png`, and
  `Realme_Story.png` show the updated views. `Realme_StoryTransition.mp4`
  and `Story_Early.png`/`Story_Final.png` show the simultaneous image scale
  and text fade. Closing the reader returned to Journey, then Home.
- LDPlayer screenshots at 390×844 and 360×640 show the Journey list and
  bottom-anchored Story controls without clipping. The temporary display-size
  override was reset afterward.

Chapter 2 imagery and both beats passed editor geometry checks, but the
realme's saved Level 17 does not unlock Chapter 2 for an ordinary player
capture. Live payments, ads and backend traffic were outside this visual
check. Device logs contained two transient `Curl error 56` connection resets;
no managed exception or missing-shader error was observed during these routes.
