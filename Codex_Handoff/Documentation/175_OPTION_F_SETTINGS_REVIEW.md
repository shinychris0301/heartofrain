# Option F font rollout — Settings

4 November 2026. This stage applies the approved Rubik and Onest roles to the existing Settings page and its Inventory, Language, Help and Follow views. The account status modal remains a separate component. Artwork, saved preferences, language ordering, links and navigation behavior are unchanged.

## Changes

- Settings headings use Rubik 800. Buttons, language choices, inventory counts and legal links use Rubik 700. Card titles and supporting labels use Onest 700; descriptions, status and help answers use Onest 500. Existing uGUI Text renderers, fit behavior and font fallbacks remain in place.
- A compact 320×480 review exposed the Terms and Privacy labels touching at the footer. Their existing hit regions now have an 8-unit gap while staying inside the panel.
- The isolated Unity 6 build preparation copies the two changed Settings runtime files before generating the Android APK.

## Verification

- Unity 2022 Option F role/atlas/glyph verification passed. The native Settings and account fixture passed **2,373 checks across 34 layouts** and generated 65 captures covering five languages and six display sizes. The fixture uses isolated preferences and an account-service double; it did not alter the live player. Selected captures and the full report are in `Verification/Evidence/FontOptionF/`.
- Signed, non-development sandbox Android **v198** built with zero errors and three unchanged imported Yandex warnings. Package `com.heartoftherain.game`, version code 198 and release certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` were verified. APK SHA-256: `521cb5d8774f149e08e5bd20dc8a86fce1ad7f9fff246c17e1439bb2fee66a0a`.
- v198 was installed in place on the realme at **720×1600**. Russian Settings, Inventory, Language, Help and Follow were captured and inspected. The app returned to Home with Level 15, the displayed 250.9K coins and five lives preserved. No toggle, language, link, purchase or account action was submitted. The focused AndroidRuntime/Unity error log contained zero lines.
- Visual evidence: `Verification/Evidence/FontOptionF/Comparison.html`; build report: `SettingsAndroid198_Report.json` in the same folder.

## Remaining acceptance

Independent small-phone and tablet Android visual checks remain open. The separate account modal and other unconverted components need their own font stage. The APK is a sandbox test build, not a store publication decision. C: has under 1 GiB free after this build; another Android build may require cleanup of verified generated caches.
