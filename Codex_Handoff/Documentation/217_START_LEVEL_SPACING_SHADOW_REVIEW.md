# Review 217 — Start Level letter spacing and shadow

## Cause

The v254 phone capture showed that increasing the font size did not fix the spaces inside `Level`. At 720×1600, those white-face gaps stayed about 8–10 px. The scaled reference calls for smaller gaps while retaining a distinct space before the level number. TMP's Editor fixture at 870×230 did not predict that Android result reliably, so the final spacing was tuned from Android captures.

## Change

- The live Start label remains Rubik 800 Bold TMP, with its separate text-only material and unchanged green button sprite. Its font size is 15.3% of button width, and only the text transform is scaled 1.11 vertically to keep the larger v254 glyph height while narrowing the lettering.
- Character spacing is now `-0.46 × fontSize`; word spacing is controlled independently at `0.62 × fontSize`. This is applied to localized, dynamic text, not a raster label.
- The Start-only material underlay offset is now `-0.60` instead of `-0.42`, with dilate `0.20` instead of `0.13`. The crisp dark-teal outline remains `0.27`; the button artwork and hit area are unchanged.

## Checks

- Pinned Unity 2022.3.62f3 live-label check passed 80 assertions across five locales and five screen sizes. A three-digit `Level 812` label remained inside its 157.7-unit text box (preferred width 123.6). This is an Editor layout check.
- Signed Android visual sandbox v260 built with zero errors and zero warnings, SHA-256 `6f1408daeae4872202e6b260e02e53613e8c1842933e40cb6a5f29ec31cc70f9`. It installed in place on LDPlayer and the physical realme; both reported versionCode 260.
- On the realme at 720×1600, white-face gaps within `Level` changed from 8,9,9,10 px in v255 to 2,2,2,4 px in v260. The gap before the number is now 21 px. The supplied reference scaled to the same 41-pixel glyph height has approximate gaps 2,2,1,4 and 22–23 px. The dark lower edge extends 6 px below the white face, slightly stronger than the reference proportion as requested. The live button remains centered and unclipped in the [equal-size physical comparison](../../Verification/Evidence/Review217/Comparison.html).
- LDPlayer at 360×640 showed distinct letters with gaps 1,2,2,2 px and a 12-pixel number gap. Filtered `AndroidRuntime:E` and `Unity:E` logs on the realme showed no new crash/error lines after the v260 Home capture.

The reference bitmap does not disclose the original font. Rubik is the closest available project font tested, so exact proprietary glyph shapes cannot be guaranteed. v260 is an isolated signed visual sandbox based on the v247 lineage and excludes pending Review209/210 work; it is not a production release candidate.
