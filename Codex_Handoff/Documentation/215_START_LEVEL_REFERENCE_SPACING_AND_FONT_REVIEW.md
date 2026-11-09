# Review 215 — Start Level reference spacing and font comparison

## Reference and finding

The supplied `Level 812` bitmap is 870×230. Its near-white letter face, neutral dark-teal edge, and lower dark edge were compared directly with a same-text Unity Editor fixture at the same pixel dimensions. The reference has tight letter gaps inside `Level`, but a much wider gap before `812`. A single TMP `characterSpacing` setting reduced both gaps and could not reproduce that pattern.

The reference bitmap does not identify a font family. The available Rubik 800 Bold, Nunito 900 and Onest 700 assets were rendered with the same text treatment. Rubik is the closest of these three by visible glyph shape: the reference and Rubik both have a straight lowercase `l` and a `1` without Nunito's base foot. This is a visual inference, not proof of the original game's typeface. No unrelated app font role was changed. The owner's earlier Rubik/Onest choice remains intact pending an original licensed font file or confirmed family name.

## Implementation

- The live Home Start label now derives `characterSpacing` from its font size at `-13/180` and `wordSpacing` at `22/180`. This keeps the tight letters and larger word-to-number gap proportional across 360 px and 720 px layouts. Text remains dynamic and localized; the button image and action are unchanged.
- The Start-only TMP material's face is now white; its outline is neutral dark teal `#002628`, with lower edge `#002327`. The face gradient ends near white (`#FCFEFD`), matching the supplied bitmap's nearly white interior more closely than the prior gray/ivory lower face. The existing crisp outline and underlay geometry are retained.
- The offscreen fixture places the eight white-face glyph starts of `Level 812` within 8 px of the measured reference starts at 870×230. The measured word gap is 76 px versus 73 px in the reference. The comparison tests position, not identical glyph shapes.

## Verification

- Pinned Unity 2022.3.62f3 Start Level review passed 80 layout and live-label checks across five locales and five sizes. The live English `Level 812` text did not overflow; at the narrow review size its preferred width was 137.4 within a 150.5-unit label box.
- The editor-only same-text fixture passed its eight-glyph position check. It captures Rubik, Nunito and Onest separately; it is not a device test.
- Signed Android visual sandbox v253 built with zero errors and zero warnings. APK SHA-256: `13705351e0f16d3624176e0a0628c542af299e4a47c602fcc27325adae3ac286`. It was installed in place on LDPlayer and a realme, both reporting versionCode 253. Home captures show centered, unclipped Start labels in English and Russian. No filtered `AndroidRuntime:E` or `Unity:E` lines appeared after this navigation. See [equal-size font comparison and Android captures](../../Verification/Evidence/Review215/Comparison.html).

Exact font-family identity remains unverified: the bitmap has no font metadata, [Dream Games' public Royal Kingdom page](https://www.dreamgames.com/games/royal-kingdom) does not name the UI typeface, and the owner confirmed no original font file or family name is available. The installed Rubik choice is the closest of the project fonts tested. v253 is an isolated signed visual sandbox based on v247 plus Reviews 211, 213, 214 and 215; it excludes pending Review 209 VK-native and Review 210 post-celebration interstitial changes and is not a production release candidate.
