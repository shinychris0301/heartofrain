# Option F font rollout — First Start

5 November 2026. This stage applies the approved font roles to the opening story, tutorial lesson text and first-run language picker. The existing art, tutorial gestures, lesson boards, audio controls, language order and player routing are unchanged.

## Changes

- Headings use Rubik 800. Continue, Skip and language choices use Rubik 700. Supporting labels use Onest 700; story and lesson body copy uses Onest 500. The existing bounded uGUI Text renderer remains in use, with the prior font as fallback for missing glyphs.
- Two compact headings exceeded their text boxes when the new font was first applied. The existing per-line fitter may now reduce manually wrapped story lines by up to four points to keep them inside the panels. No board or tutorial state rules were changed.
- The isolated Unity 6 Android preparation copies the modified First Start runtime file. The source project's engine version and production scene setting (`reviewAlways: 0`) remain unchanged. Review180 found that `reviewAlways` isolates tutorial state but does not make a signed non-development build's player profile transient; the earlier broader claim of profile isolation was incorrect.

## Verification

- Pinned Unity 2022.3.62f3 compilation and shared Option F font verification passed. The native First Start fixture passed **4,405 checks across 60 cases** covering five languages, four sizes (320×480, 360×640, 393×852, 720×1024), the prologue, chapter opening and language picker. The fixture used an in-memory tutorial store. It is Editor layout evidence, not Android rendering evidence.
- A signed **v201 tutorial preview** was built and installed on LDPlayer. Only the isolated build scene set `reviewAlways: 1`, which selects an in-memory tutorial store. Review180 established that the player profile is **not** transient in this signed non-development build. Russian prologue, Chapter 1 story, first lesson and language picker were inspected at 900×1600; the prologue was also checked at 360×640. Text stayed within its panels and the approved artwork was retained. The emulator resolution was restored after the compact check. Preview APK SHA-256: `d549d26b6785d2a5216394c5b43260b2148e5414a39313917cf742406e7ea0fa`.
- The isolated scene was restored to `reviewAlways: 0` before the **normal signed sandbox v202** build. It built with zero errors and zero warnings; APK SHA-256: `46b03200117cdb64e16680e36a54ad89e5a61741839504f0b41b3410ab0f1ce3`. v202 was installed over v200 on the realme and over the preview on LDPlayer. The realme returned to Home with visible Level 15, 250.9K coins and five lives; LDPlayer returned to its saved Home profile. The focused AndroidRuntime/Unity error log had zero hits.
- See `Verification/Evidence/FontOptionF/Comparison.html`, `FirstStartEditor179_Report.json`, `FirstStartPreview201_Report.json` and `FirstStartAndroid202_Report.json` in that evidence directory.

## Remaining acceptance

A physical fresh-install first-run comparison remains open, along with independent small-phone and tablet Android visual checks. The preview was a test-only build and was replaced by normal v202 on LDPlayer. As found in review180, `reviewAlways` alone does not isolate a signed build's player profile, so this preview method must not be used for further gameplay tests on a saved profile. Other unconverted components require separate font stages; v202 is a sandbox test build, not a store publication decision.
