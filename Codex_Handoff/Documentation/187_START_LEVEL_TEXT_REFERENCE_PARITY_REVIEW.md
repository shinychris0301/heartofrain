# Start Level text reference review — 187

## Finding

The reference button uses a bright letter face, a crisp dark edge, and a firmer offset shadow below the letters. Our v217 material had a translucent, slightly softened underlay. On green, that lower edge blended into the button and made the text look flatter even though its outline was present.

## Change

Only the Home `start-label` TextMeshProUGUI text treatment changed. Rubik 800 and the smaller live font size from review 186 remain. The face keeps its warm white material color and gains a subtle top-to-bottom vertex tint. The dark teal outline stays crisp at width `0.16`; the underlay is now more opaque (`190/255`), offset farther downward (`-0.22`), with a small dilation (`0.05`) and no softness. This produces a clearer lower edge without a duplicate text object. The green `R4_Start` image, button dimensions, click behavior, level number and localization are unchanged.

## Verification

- Unity 2022.3.62f3 material setup and focused review passed: 70 layout/live-label checks across five locales and five screen sizes, including active label material, face shading, current-level update and original image binding.
- Isolated Unity 6 Android build v218 passed with zero errors and three existing `CS0414` warnings in imported Yandex dummy ad loaders. Signed sandbox APK SHA-256: `b1f9660c1e2d426ce8a85bdc57714645866ff39f0bcd235f51069f5c773bcd01`.
- Installed v218 on the 720×1600 realme and LDPlayer; captured LDPlayer at 900×1600 and 360×640. The text remains centered and inside the Start button, with open letterforms and visible lower depth. The realme retained Level 21, displayed 245.8K coins and 5/5 lives. Both devices reported v218; focused AndroidRuntime/Unity error logs were empty.

See [equal-size Android captures](../../Verification/Evidence/StartLevelRoyal187/Comparison.html). The reference art is from a different game and font, so the check concerns the visible face, edge and shadow treatment rather than exact glyph pixels. No store, reward or gameplay transaction was used in this visual test.
