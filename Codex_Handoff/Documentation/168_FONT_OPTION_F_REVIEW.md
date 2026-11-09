# Option F font integration — Home and Shop

4 November 2026. The user approved a staged rollout beginning with Home and Shop. The ZIP passed integrity and hash checks. Its Unity package contains the same six static TTFs and two OFL notices as the ZIP asset tree; the ZIP copies were imported with their supplied Unity GUIDs. The package preview is illustrative, so the existing page artwork and geometry remain the visual baseline.

## Implemented

- Added TextMeshPro 3.0.7 and its official Essential Resources to the Unity 2022 source project. Created four seeded TMP font assets and a role asset: Rubik 800 for major headings, Rubik 700 for buttons and tabs, Onest 700 for supporting labels, and Onest 500 for body text. Source fonts and licenses are retained.
- Bound the role asset to `HomePageAssets`. Home and Shop text now uses the requested source fonts. Static Home and Shop headings use TMP with bounded auto sizing, ellipsis, no rich text and no raycast target. Live counters and frequently changed labels remain uGUI Text in this stage. The shared pre-level dialog uses the new role fonts through its existing text renderer.
- Added `OptionFFontVerification` for role bindings, atlas material and sample Cyrillic, accented Latin, numeric, ellipsis and ₽ glyphs.
- The isolated Unity 6 Android build needs its own TMP shader and baked atlases. Unity 6 moves SDF scale data from `texcoord1.y` to `texcoord0.w`; using Unity 2022's mobile TMP shader caused bright horizontal streaks. Unity 6 also clears dynamic atlas data when the editor exits. `Release/FontOptionF/PrepareUnity6OptionF.ps1` copies the official Unity 6 TMP resources from that editor's uGUI package, generates static Unity 6 atlases, and verifies the bindings. It refuses to modify the Unity 2022 source project. Run it for a fresh isolated Unity 6 copy before building.

## Verification

- Unity 2022 batch compile and final font verification passed. The Unity 6 font verification passed after a fresh editor restart; its preparation script completed and passed `-Check` on the isolated build copy.
- Signed Android sandbox v189 built with **0 errors, 0 warnings**, package `com.heartoftherain.game`, version code 189 and expected release certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`. APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox189.apk` (SHA-256 `b5f72491cbdc95094eba11f67a05670c18b3033b2502e5b7e6eeb3f284c4a4f6`). It was installed as an update on the realme with profile data intact.
- Actual 720×1600 Android captures cover Home and Shop in English, Russian and German, plus a Russian offer-detail panel. Headings are clear, contained and free of the streak found in v186; the Russian chapter title, level button, Shop title, section headings and offer title fit. Longer German Home and Shop labels also remain within their panels. See `Verification/Evidence/FontOptionF/Comparison.html`. The offer was opened only for visual review; no purchase was submitted. The phone was returned to English Home after the check.
- A temporary 360×640 Android display override produced an operating-system “restart for a better view” overlay, so those images were excluded from acceptance. The phone was restored to its native 720×1600 size. Final tablet or independent small-device visual acceptance remains open.

## Remaining scope

The other pages still use their established fonts. Dynamic player names and other untrusted text are outside this first stage. The signed APK is a sandbox test build; this font review does not validate payments or constitute a store release. Continue the remaining page migrations individually with native captures and wrapping checks.
