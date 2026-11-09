# Option F font rollout — Rain Cup

4 November 2026. This stage applies the approved Rubik and Onest font roles to the existing Rain Cup page. The R1 art, five-rank practice rules, 48-hour timer, reward schedule and service calls remain unchanged.

## Changes

- The title uses Rubik 800 through a bounded TextMeshPro label. Primary action, tab labels, ranks, scores and reward quantities use Rubik 700. Names and supporting labels use Onest 700; practice notes, descriptions and timer copy use Onest 500.
- The existing name truncation retains each full name as an accessibility label. The countdown keeps its established local tick and does not add a backend poll.
- A visual inspection caught the 50-coin quantity wrapping at 393 pixels. The quantity slot is four pixels wider, and all prize quantities now fit on one line inside their slots.
- The Play Mode review waits for the first asynchronous art load and checks the title's TMP binding and bounds across its state/locale/size matrix.

## Verification

- Unity 2022 font role, atlas and glyph verification passed. The Rain Cup Play Mode review passed **8,837 checks across 140 layouts**, covering five locales, locked/ready/active/finished/claimed states and eight screen sizes, including wide and tablet layouts. Its isolated profile also checks duplicate join and one-time claim behavior; it does not mutate the live account.
- The first visual pass exposed the 50-coin quantity wrapping at 393 pixels; the final pass checks that every prize quantity fits on one line.
- Signed sandbox Android v194 built with zero errors and three unchanged Yandex dummy-ad warnings. Package `com.heartoftherain.game`, version code 194, signing certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`, and APK SHA-256 `1436f2155f9c46b6d3eb3ecca5ffeffe586825a594dd5fdf8d744b65f1e3dece` were checked before installation.
- v194 installed over v188 on LDPlayer. Its live Russian locked state at 900×1600 has a contained title, reward quantities, progress and fixed footer; the checked AndroidRuntime/Unity error log had no matching exception. See `Verification/Evidence/FontOptionF/Comparison.html` and the Editor/build JSON reports.

## Remaining acceptance

Live join/claim was not used for this typography review. The owner selected LDPlayer for this stage, and v194 was installed and inspected there; same-phone before/after was not attempted after the realme disconnected. Independent physical small-phone and tablet release checks remain open. This is a sandbox test build, not a store publication decision.
