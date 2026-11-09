# Option F font rollout — Account

4 November 2026. This stage applies the approved Rubik and Onest roles to the separate Account modal opened from Settings. The existing artwork, account actions, server routing and scroll/footer structure remain intact.

## Changes

- Account headings use Rubik 800; action labels use Rubik 700; display name and status labels use Onest 700; body and explanatory copy use Onest 500. The existing uGUI Text renderer and fallback for unsupported glyphs remain in use.
- Settings passes its already loaded Option F font roles to Account. The optional `Configure` parameter keeps existing fixture/caller compatibility.
- Native Account layout verification now checks font-role bindings, plain text and non-raycast labels. The isolated Unity 6 Android preparation copies the modified Account source.

## Verification

- Unity 2022 Option F font verification passed. The Account native Editor fixture passed **3,135 checks across 34 layouts**, producing 65 captures spanning five languages, six screen sizes and guest/linked/offline states. It uses isolated preferences and an account-service double, so it is not provider or Android integration evidence.
- Signed, non-development sandbox Android **v199** built with **zero errors** and three unchanged imported Yandex warnings. Package `com.heartoftherain.game`, version code 199, custom signing and APK SHA-256 `96993ff464a98d6429c7b4cf192111aa40774185d1b4c7fae6b7c6bcb6622fc2` were verified. Build report: `Verification/Evidence/FontOptionF/AccountAndroid199_Report.json`.
- v199 installed in place on the connected realme at **720×1600**. The live Russian server-account panel was captured before (v198) and after (v199). The title, VK action, status copy, scroll region and fixed Continue footer fit within the panel. Closing the panel returned to Settings. The focused AndroidRuntime/Unity error log contained zero lines. No sign-in, recovery-code action or account mutation was submitted.
- Visual comparison and selected Editor captures: `Verification/Evidence/FontOptionF/Comparison.html`. Full Editor fixture result: `Verification/Evidence/FontOptionF/AccountEditor176_Report.json`.

## Remaining acceptance

Independent small-phone and tablet Android visual checks remain open, as does end-to-end VK sign-in on this build. Other unconverted UI components need separate font stages. C: has under 1 GiB free; this build used a verified Gradle cache on E: after automatic approval review rejected deletion of old generated C: cache entries. This APK is a sandbox test build, not a store publication decision.
