# Story physical full screen and shared light theme

14 November 2026. Source and signed Android test build `0.9.164` / code `331`.
APK: `Release/RuStore/Builds/GoldenHeart_0.9.164_331.apk` (SHA-256
`81D80E2A26622859D8A6021DEA3795E6BD9AF8A346B4BDF0CEDC24689C8FC9F7`).
This is a device verification build; it was not submitted to RuStore.

## Cause and correction

- The Story reader had been measured within the safe-area root. Its rounded
  panel was inset 14 logical units horizontally and eight units above the
  safe-area bottom. On the 720×1600 realme, the safe-area mask left visible
  teal bands at both sides and below the panel. The story image was also
  clipped at the physical top edge. The artwork now renders in a separate
  physical-screen layer behind safe-area content. Its cream base covers the
  lower system inset, the reader panel fills the safe width and touches its
  bottom, and the image reaches the top and side edges. Text, buttons and the
  close control remain inside the device safe area. The existing 0.7-second
  image scale and text fade still use the new full-screen image.
- The lighter blue material for the main dock was assigned only while Home
  built its UI. Journey, Rankings, Teams and Shop each built a fresh dock with
  the original dark sprite. `MainNavigationFeedback.Bind` now applies the
  shared material to each page's dock and plates. The source sprites, gold
  borders, icons and hit targets are unchanged.
- Home's header material had a weaker blue lift than the requested light
  treatment. The selective lift is stronger on the header panel, connector,
  default avatar plate and profile frame. Portrait artwork and counter faces
  remain unchanged.

## Verification

- Unity 2022.3.62f3 `JourneyReview.Validate` passed. `RunFontStage` passed
  40 locale/size/mode cases and 2,941 checks with zero failures.
- The isolated Unity 6 Android build reported zero errors and warnings,
  production channel, custom release signing and code 331 in
  `Verification/Evidence/GoldenHeart/Review373/Native.json`.
- The realme Note 60x installed code 331 in place and retained Level 17,
  85.8K coins and five lives. `Realme_Story.png` shows the art to the top
  and side edges and the cream panel to the physical bottom, without a dock
  or teal margin. `Realme_StoryTransition.mp4` and its early/final frames
  show the retained image zoom and text fade. `Realme_Home.png`,
  `Realme_Journey.png`, `Realme_Teams.png`,
  `Realme_Shop.png` and `Realme_Rankings.png` show the shared dock across
  pages. At a non-selected dock pixel (160,1500), Journey changed from
  RGB (1,65,131) in code 330 to (37,103,158) in code 331, matching Home's
  (38,103,158) within one channel. Home header enamel at (300,170) changed
  from (34,71,108) to (70,114,147).
- LDPlayer installed code 331 at 360×640. `LDPlayer_360_Story.png` shows
  full-screen art, readable text and visible Back/Next controls. The emulator
  display-size override was reset afterward. Filtered `Unity:E` and
  `AndroidRuntime:E` logs on both devices contained no errors for these routes.

Chapter 2's ending remains gated by campaign progress and was covered by
editor geometry, not a physical-device unlock. Live payments, ads and backend
operations were outside this visual review.
