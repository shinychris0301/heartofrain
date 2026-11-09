# Option F font rollout — Journey

5 November 2026. This stage applies the approved Rubik and Onest roles to the Journey archive and its story reader. Chapter art, existing chapter masks, progress data, story text, buttons and navigation behavior are unchanged.

## Changes

- The Journey page title and chapter/story headings use Rubik 800. Action and locked-state labels use Rubik 700; chapter progress and supporting labels use Onest 700; the story body and reader notes use Onest 500.
- The page retains its existing bounded uGUI Text renderer. A label falls back to its prior font if its assigned Option F source lacks a character. No account, level, purchase or reward behavior changed.
- The isolated Unity 6 Android preparation now copies the modified Journey runtime file. The source project's engine version was not changed.

## Verification

- The pinned Unity 2022.3.62f3 Editor compiled and passed the shared Option F role, atlas and glyph verification. The native Journey fixture passed **3,845 checks across 40 archive/reader cases**, spanning five languages and four layouts (320×480, 360×640, 393×852 and 720×1024). It checked actual rendered text fonts, plain-text behavior and preferred width/height against each label's bounds. This fixture is not an Android rendering test.
- The isolated Unity 6 signed, non-development sandbox Android **v200** built with zero errors and three unchanged imported Yandex dummy-ad warnings. Package `com.heartoftherain.game`, version code 200, custom signing and APK SHA-256 `8156175a5d2dab925a2f4034ad7daf6d17b9c6052e18fff7b9ce41a0fbac78f2` were verified. Build report: `Verification/Evidence/FontOptionF/JourneyAndroid200_Report.json`.
- v200 installed in place over v199 on the connected realme. Equal-size **720×1600** Russian before/after captures cover the archive and Chapter 1 reader. The title, chapter plaques, progress, reader paragraphs and actions remain inside their existing panels. Home still displayed Level 15, 250.9K coins and five lives. The focused AndroidRuntime/Unity error log had zero hits. No level or reward action was submitted.
- Captures and comparison: `Verification/Evidence/FontOptionF/Comparison.html`; Editor fixture result: `Verification/Evidence/FontOptionF/JourneyEditor178_Report.json`.

## Remaining acceptance

Independent small-phone and tablet Android visual checks remain open. Other unconverted UI components need separate stages. This APK is a sandbox test build and is not a store publication decision.
