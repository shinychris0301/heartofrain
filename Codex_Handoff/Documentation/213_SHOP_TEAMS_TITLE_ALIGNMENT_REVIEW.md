# Review 213 — Shop and Teams header alignment

## Finding and change

Physical v248 captures showed that Journey and Shop titles already had the same safe-area geometry (y=22, height=43, font size=29). The active Teams member/chat layout still used y=13, height=38, font size=28, so its title appeared higher. The Teams access and detail layouts already used the Journey geometry.

The Teams member title now uses Journey's geometry. Its member header and chat tabs move down with it, leaving 18 logical units from the title box to the member panel; the saved-lives control and content move together. Keyboard composition retains its compact layout. No artwork, text material, or service behavior changed.

Shop's scroll viewport began at y=62 while its fixed title ended at y=65. Its viewport now begins at y=84, the same as Journey, so scrolled offers remain below the title without hiding their content. Shop title coordinates did not need changing.

## Verification

- Pinned Unity 2022.3.62f3 Shop asset/layout check passed at 360×640, 900×1600, and 960×540. It asserts Shop title geometry matches Journey and that scroll content clears the title by at least 18 logical units.
- Pinned Unity 2022 Teams chat/help suite passed 76,001 checks across 285 layouts and 51 functional cases. Its existing legacy-text assertion was updated for the already-live TMP page title; all message/body checks still require plain text. The suite asserts Teams and Journey title geometry and header clearance.
- Signed Unity 6 Android sandbox v249 built with zero errors and warnings. SHA-256: `44d7cc2bd03d74e6aed6a65b7c2075d76a384548db8cd0848b45070f5e00c21b`. It installed over v248 on the realme without clearing data; wallet remained 4,150 coins and progress remained Level 7.
- Equal-size 720×1600 physical captures: [Journey](../../Verification/Evidence/Review213/Journey249.png), [Shop](../../Verification/Evidence/Review213/Shop249.png), [Teams](../../Verification/Evidence/Review213/Teams249.png), and [Shop scrolled](../../Verification/Evidence/Review213/ShopScrolled249.png). These show the titles at the same vertical position and a clear Shop header during scrolling. Filtered Unity/AndroidRuntime error log was empty during navigation.

The v249 sandbox is an isolated visual comparison based on v247 plus the Review211/213 layout changes. It does not include the main project's pending Review209 VK-native or Review210 post-celebration interstitial changes and is not a production release candidate.
