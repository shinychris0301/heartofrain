# Review 230 — Text clarity and Start Level spacing

**7 November 2026.** The previously installed v282 build showed a thin horizontal line under the Start Level label and a soft lower fringe on page titles. The same line appeared below unstyled Onest Shop section labels, so changing the outline and underlay strengths alone was insufficient. Native-size Unity rendering probes reproduced the line with the active SDF atlases and eliminated it with the same Rubik/Onest source fonts rendered as hinted bitmap TMP atlases.

## Changes

- `OptionFFontSetup` now creates static, seeded `SMOOTH_HINTED` bitmap TMP atlases for the four approved Option F roles. The existing TTF sources, SDF assets, and asset GUIDs remain in the project; active role bindings select the new atlases. Unity 2022 and the isolated Unity 6 build each have their own generated atlas variant.
- The existing Start Level and shared page-header material assets retain their GUIDs. They now use a small bitmap glyph shader that samples adjacent atlas pixels for a crisp outline and lower shadow. It preserves the editable TMP text, word spacing, page geometry, button artwork, and localized strings. It avoids the soft SDF underlay fringe. The Start Level label continues to use the actual Rubik 800 face with no synthetic bold dilation.
- The Start Level character-spacing coefficient changed from `-0.46 × font size` to `-0.32 × font size`; its separate word-spacing coefficient remains `+0.62 × font size`. On the 720×1600 realme capture, the white glyph span increased from 256 pixels in v284 to 265 pixels in v286 and still fits the button.
- Font and Teams verification assertions were updated to check the actual hinted atlas, bitmap shader, atlas binding, colors, and bounded stroke offsets.

## Verification

- Unity 2022 Option F font check passed for all four roles, Cyrillic/Latin characters and the ruble glyph. Start Level checks passed 80 cases across five locales and five device sizes, including levels 12, 50, 150, and 812. Journey font check passed 3,765 checks in 40 cases. Teams alignment check passed 79 checks in 12 cases.
- The isolated Unity 6 signed sandbox APK v286 built with **zero errors and zero warnings**. It is a test build, not a production publication. Native build receipt: `Verification/Evidence/TextClarity233/Native.json`; APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox286.apk`.
- LDPlayer v284 captures checked Home, Shop, Journey, Rankings, Teams, and Daily Gift. Realme v284 captures checked Home, Shop, Journey, Rankings, and Teams. The realme then upgraded in place to v286; its Home capture shows the wider Start Level text and no baseline line. Level 16, the 2,350-coin wallet, and the installed package identity were retained.
- Before/after phone screenshots: `Verification/Evidence/TextClarity231/PhoneBefore.png`, `Verification/Evidence/TextClarity231/PhoneAfterHome.png`, and `Verification/Evidence/TextClarity233/PhoneV286Home.png`. The v285 intermediate capture is retained only to document the smaller, insufficient spacing adjustment.

## Limits

This pass targets the active TMP font roles; most other screens still use legacy uGUI `Text`. Their visible labels were inspected on the sampled pages, but the complete app has not been exhaustively recaptured. The static bitmap atlas covers the current seeded localization corpus; add new characters to `GlyphCorpus.txt` and rebuild the font assets when introducing languages or strings outside that set. The custom bitmap shader adds a few atlas samples to the handful of large outlined labels; no gameplay performance claim is made from this typography review.
