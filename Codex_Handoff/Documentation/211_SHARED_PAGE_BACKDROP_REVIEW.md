# Review 211 — shared page header background

## Finding and correction

The physical-device Rankings capture used the full `TA_Background` image. Shop, Journey, and Teams bound the same texture but sent their `RawImage` backdrops through `PageBackdrop90.Cover`, cropping the lantern and buildings at the sides. These three backdrop roots now use full UVs to match Rankings. Their existing backdrop roots, safe-area fill, draw order, artwork GUIDs, controls, and content remain in place. Non-background cover images still crop as designed.

The related Journey scroll problem came from its viewport starting at y=62 while the fixed title ended at y=65. The viewport now starts at y=84, leaving 19 logical units between the title and content even at the top of the scroll range.

The live Start Level TMP label keeps Rubik 800 Bold and the same button image. Character spacing is reduced by 1.5 units; its teal outline and lower underlay are stronger. The shared Shop/Journey/Rankings/Teams page-title material has a stronger gold outline and navy lower edge. The mobile TMP shader provides crisp outline and underlay depth; it does not provide a true beveled 3D face.

## Verification

- Physical before captures: `Verification/Evidence/Review211/RankingsBefore.png`, `TeamsBefore.png`, `HomeBefore.png` (realme, 720×1600). These show the crop mismatch and prior text effect.
- Pinned Unity 2022.3.62f3 Journey, Shop, Start Level, and Teams checks passed. Start Level: 70 layout/live-label checks across five locales and five sizes. Teams: 23,826 checks across 135 layouts.
- Graphics-enabled Unity actual UGUI render passed: `Verification/Evidence/Review211/Native/Report.json`, 3,063 checks, zero failures. `Native/*_Native_Top64.png` captures include Shop, Journey, OnlineTeams, and OnlinePlayers at the same 720×1600 canvas with top inset. These are Editor framebuffer captures, not Android screenshots.
- The initial isolated Unity 2022 development APK was correctly rejected by `AdvertisingBuild107` because its verification package/profile cannot ship the commercial ad SDK. Subsequently, signed Unity 6 sandbox v248 built with zero errors and warnings and installed over the realme's prior v247. Equal-size 720×1600 Android captures are in `Verification/Evidence/Review212/` for Home, Rankings, Teams, Shop, and Journey, including a scrolled Journey. This verifies the shared backdrop and Journey clearance on the physical device. The v248 visual build does not include pending Review209/210 changes and is not a production release candidate. Review213 follows up on Teams title and Shop scroll clearance.

## Files

`PageBackdrop90.cs`, `ShopPage.cs`, `JourneyPage.cs`, `OnlineTeamsPage82.cs`, `JourneyLayout.cs`, `HomePage.cs`, the two Option F material assets and setup scripts, and their focused verification rules. Existing `.meta` files remain unchanged.
