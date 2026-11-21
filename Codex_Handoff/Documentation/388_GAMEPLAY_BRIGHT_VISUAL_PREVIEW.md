# Gameplay daylight visual preview (review 388)

The gameplay-only visual pass is integrated into the Unity source. It replaces the night courtyard with a daylight courtyard, recolors the blue board surface to pale blue, lightens the header enamel, and adds a cream tray behind the four booster controls and Settings. Home, Journey, level masks, tile and obstacle sprites, hitboxes, move rules, and booster behavior are unchanged.

The full app loads `M48/M48GameplayUIAssets.asset`, while the isolated M47 gameplay scene loads `M47/GameplayUIAssets.asset`. Both assets now bind the new backdrop and shaders. The first preview changed only the footer because it updated M47 but missed the active M48 binding; the corrected full-app build and LDPlayer capture show all four visual changes.

## Source

- `Unity/Assets/HeartOfTheRain/M47/Art/Gameplay_Backdrop_Daylight388.png` and `.meta`: new 948 x 1659 portrait art, GUID `0b2969033ee6477fa6bc855f35cf158a`. SHA-256 `BD68C111C101E39FF5811CD35BEFF035A217BA421EC297302275B330AD47E933`. The original background remains present under its original GUID.
- `M47/Art/BrightBoardSurface388.shader` and `BrightHeaderChrome388.shader`: materials remap the board and header's blue pigment while preserving warm metal edges and alpha. They are scoped to those surfaces.
- `M47/Runtime/GameplayUIAssets.cs`, `GameplayScreen.cs`, and `GameplayHUD.cs`: expose and apply those shaders; the HUD places the existing sliced `Panel_Dock` behind the controls and releases its material on destruction.
- `M47/GameplayUIAssets.asset` and `M48/M48GameplayUIAssets.asset`: bind the artwork and shaders for the isolated scene and active full app.

The daylight image was generated from the existing gameplay courtyard with this direction: "Bright, elegant daylight Murom courtyard for Golden Heart: Legend of Murom; preserve side architecture and a quiet centre for an opaque puzzle board; warm morning sun, blue sky, pale honey stone, restrained spring greenery, painterly Slavic-inspired storybook art; portrait; no people, text, logo, tiles or UI."

## Native verification

- Final full-app build: `E:\HOTR_BuildTemp\Review388Active\GoldenHeart_0.9.170_337_GameplayBrightActivePreview.apk`, SHA-256 `A9AB532FEB36E338741DB7ADB56EAD11D4DD0B36BCB8F6D26B1E5655CA9B3663`. Unity's `Native.json` reports `PASS_DIRECT_LIVE293`, code 337/version 0.9.170, zero build errors/warnings. The existing release certificate signed the APK. This is a visual preview, not a new RuStore version.
- LDPlayer at 900 x 1600: installed in place; Home retained its existing artwork and Level 8 progress. Entered Level 8 and inspected the brighter background, board, header, and footer. Settings opened through the unchanged footer control; Continue closed it. A legal board swap reduced moves from 34 to 33 and violet targets from 40 to 39. Filtered logcat reported no Unity managed or shader errors during this route.
- Realme at 720 x 1600: signed code 337 installed over code 331 with the existing Home profile and Level 18 progress retained. The Level 18 board uses a stepped mask and shows the daylight background in the open area; goals, frame and footer fit the display. Settings opened from the footer. Filtered logcat found zero Unity managed, shader or Android fatal errors. The level was left paused so its attempt can be resumed without spending a life.
- Evidence: `Verification/Evidence/GoldenHeart/Review388Active/Comparison.html`, `LDPlayer_Gameplay.png`, `LDPlayer_Settings.png`, `LDPlayer_AfterMove.png`, `Realme_Gameplay.png`, and `Realme_Settings.png`. The old visual is in `Verification/Evidence/GoldenHeart/Review388/LDPlayer_Gameplay.png`.

No payment, ad, or later-level balance test was part of this visual pass. Owner aesthetic review of the new palette remains open.

The superseded first preview APK remains under `E:\HOTR_BuildTemp\Review388`; automatic approval review blocked its deletion. The final active APK is under `Review388Active`.
