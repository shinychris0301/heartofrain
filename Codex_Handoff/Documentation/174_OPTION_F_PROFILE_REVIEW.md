# Option F font rollout — Profile

4 November 2026. This stage applies the approved Rubik and Onest font weights to the existing Profile and Change Name panels. It retains the R2 artwork, authored geometry, avatar/frame selections, saved profile and team routing.

## Changes

- Profile, Rename and section headings use Rubik 800. Tabs, buttons, level/stat values use Rubik 700. Player and team names, captions and stat labels use Onest 700; rename guidance, input and error copy use Onest 500.
- Profile keeps its outlined uGUI headings and editable uGUI input. The existing label path assigns the approved source fonts and continues to fit dynamic names and localized text; the separate TMP font assets remain available for pages whose renderers use them.
- The Profile design review now checks actual font bindings, plain-text labels, single-line headings and the Russian Rename modal in addition to its saved-state and layout checks.
- A connected-account Stats capture exposed the records summary overlapping the lower stat cards. The records summary now stays in its existing footer while the cards scroll in a shorter masked viewport. Relayout preserves that viewport height. No record values or reward rules changed.

## Verification

- Unity 2022 Option F font-role, atlas and glyph checks passed. The Profile design Play Mode review passed **728 checks across 18 cases** with Russian, English, Spanish, French and German text at phone, compact and tablet sizes, including the connected-summary viewport regression. It uses a review-memory profile, tests selections and scrolling, and does not change the live account. The Russian 393×852 Rename capture shows its title, guidance, input and buttons contained in their original panel.
- Signed, non-development sandbox Android **v197** built with zero errors and three unchanged imported Yandex warnings. Package/version and release signing certificate were verified; APK SHA-256 is `d0bb1c9235bd0fd6899802fabbd62c7f58ef24da28b5b4e31bc9cd66f3afad35`.
- v197 was installed in place on the realme **720×1600** phone. Home retained Level 15, avatar, 250.9K displayed coins and 5/5 lives. Russian Profile, connected Stats, scroll to the lower cards, and Rename were captured. The records summary no longer crosses the stat cards; the lower cards remain reachable by scrolling. Rename was opened and cancelled without changing the saved name. No AndroidRuntime or Unity error lines appeared in the focused device log.
- Evidence: `Verification/Evidence/FontOptionF/Comparison.html`, `ProfileEditor174_Report.json`, and `ProfileAndroid197_Report.json`.

## Remaining acceptance

Independent small-phone and tablet Android visual checks remain open. Other pages still need their own font stage. This is a sandbox test build, not a store publication decision.
