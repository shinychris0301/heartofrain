# Review 216 — Start Level text on the installed phone

## Finding

The realme reported `com.heartoftherain.game` versionCode 253 before this correction. Its 720×1600 Home capture confirmed that the live TMP label had changed, but the difference from the earlier treatment was too small to read as an improvement on the phone. The issue was the size of the live label, not a stale installation.

## Correction

The Start label's nominal size is now 17% of the button width instead of 14.5%, and its text box uses 88% instead of 84% of the button width. Rubik 800 Bold remains live, localized TMP text. Character spacing is `-20/200` of font size and word spacing is `30/200` of font size. The original green button sprite, action, and all other font roles are unchanged.

## Verification

- Pinned Unity 2022.3.62f3 live-label review passed 80 checks across five locales and five screen sizes. English `Level 812` had preferred width 156.3 within a 157.7-unit label box at the narrow review size; the test also checked for text overflow after `ForceMeshUpdate`.
- Signed Android visual sandbox v254 built with zero errors and zero warnings. APK SHA-256: `ea44b1b3f602428ff0d44b9d855a0063096bc86586ff0fe09844c489b369fb29`.
- v254 installed in place on LDPlayer and the physical realme; both reported versionCode 254. On the realme, the same 720×1600 Home capture gives a near-white letter-face bounding box of 236×42 px versus 206×36 px in v253: 14.6% wider and 16.7% taller. The text stays centered and clear of the decorative button border. No AndroidRuntime crash appeared during the Home capture; a Firebase readiness line is still logged by Unity at error priority.
- [Equal-size device crops and full captures](../../Verification/Evidence/Review216/Comparison.html) show the actual change.

The original Royal Kingdom font family remains unidentified from the supplied bitmap. Rubik is the closest available tested family, not a claim of exact proprietary-font identity. This is an isolated signed visual sandbox based on v247 plus Reviews 211, 213, 214, 215 and 216; it excludes pending Review209/210 work and is not the production release candidate.
