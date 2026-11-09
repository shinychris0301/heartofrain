# Review 160 — selected navigation panel and icon

3 November 2026. The requested change is to enlarge the panel shown for the selected main tab by about 1.2×, and to enlarge its icon at the same time.

## Change

- The active `Nav_Active` panel and its `R3_*` icon use a uniform 1.2× layout scale. Inactive icons retain their prior size and 5% tighter spacing.
- The active panel is fitted within the safe viewport at the two ends of the dock. Its icon and caption follow the panel's center; the caption stays below the enlarged icon. The dock artwork, five touch columns, routes and approved sprites are unchanged.
- The existing short tap feedback still runs on the enlarged icon. Reduced-motion behavior is unchanged.

## Verification

- Unity 6000.3.27f1 Editor navigation fixture: **7,543 checks / 80 cases**, including Russian captures for all five selected tabs at 360×640, 390×844, 393×852 and 768×1024. It checked the 1.2× panel/icon geometry, safe bounds, label separation, unchanged touch columns, repeated binding and click routes. Result: `PASS_NATIVE_NAVIGATION108` in `Verification/Evidence/Review160/Native/Navigation/Navigation108.json`.
- Signed Android direct-sandbox build **0.9.172**, version code 172, built with **zero errors** and three existing Yandex dummy-client compiler warnings. The [build receipt](../../Verification/Evidence/Review160/Android_Build.json) records APK SHA-256 `bebd7704eedb17d5a084b8f01618b7c20f46c5f63d5e5c79908b0b62415e3d74`.
- Upgraded the connected realme and captured Home, Journey, Rankings, Teams and Shop at 720×1600. The active plate, icon and caption are visible and unclipped on all five pages. Home retained Level 13, 3,250 coins and 5/5 lives. Retained Unity device log has no filtered null-reference, missing-reference or index-range exception. See [comparison](../../Verification/Evidence/Review160/Comparison.html).

The selected-state presentation is device checked. This review did not measure frame-by-frame transition timing or change page contents, server data, purchases or gameplay.
