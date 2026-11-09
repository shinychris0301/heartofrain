# Option F font rollout — Wellworks

4 November 2026. This stage applies the approved Rubik and Onest font roles to the existing Wellworks page. It retains the R1 art, five permanent milestone rewards, claim behavior and service routing.

## Changes

- The title uses Rubik 800 through a bounded TextMeshPro label. Milestone numbers, reward quantities and claim actions use Rubik 700. Supporting labels use Onest 700, while descriptive copy and state labels use Onest 500.
- At compact widths, the claim label has a four-pixel inset so the French action text fits inside the existing button at a legible size. The button and touch target remain the same size.
- The Play Mode review waits for the first asynchronous art load before exercising rules and layout. It also checks the title's TMP binding, fitting and input behavior.

## Verification

- Unity 2022 font role, atlas and glyph verification passed. The Wellworks Play Mode review passed **5,340 checks across 75 layouts** covering five locales, three reward states and five screen sizes. Its isolated profile checks duplicate claim protection and collection effects; it does not claim a live account reward. The first run exposed a French 320×568 label two pixels wider than its text box; the adjusted inset passed on rerun.
- Signed sandbox Android v193 built with zero errors and three unchanged Yandex dummy-ad warnings. Package `com.heartoftherain.game`, version code 193, release signing certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`, and APK SHA-256 `63670a803b2f0dfc1d9200d39ca62cbb39ccce44f8f072a0da37e39b55392098` were verified before installation.
- v193 installed over v192 on the connected realme. Russian 720×1600 before/after captures show the title and five milestone cards contained in the original panel. The installed package reports version code 193; Home still shows Level 15 and 5/5 lives. The checked AndroidRuntime/Unity error log had no matching exception. See `Verification/Evidence/FontOptionF/Comparison.html` and its Editor/build JSON reports.

## Remaining acceptance

Independent small-phone and tablet Android checks remain open. Other pages need their own staged font review. This is a sandbox test build, not a store publication decision.
