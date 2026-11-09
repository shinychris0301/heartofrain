# Review 214 — Start Level and page-title lettering

## Change

The Royal Kingdom and Match Villains screenshots show a light letter face, a crisp outer stroke and a darker lower edge. Their exact shader parameters are not visible in screenshots, so this is a visual reconstruction using the existing live Rubik 800 TextMeshPro labels.

- Home Start Level: increased the label's size factor from 0.13 to 0.145, tightened character spacing from -1.5 to -2.3, strengthened its dark teal outline to 0.27 and its navy underlay to a -0.42 vertical offset with 0.13 dilation. The green button image and dynamic localized level number are unchanged.
- Shop, Journey, Rankings and Teams: raised the shared header font size from 29 to 32 logical units. The shared material now uses a warm ivory face, a sharper muted-gold outline (0.34), and a deeper navy lower edge (-0.46 offset, 0.16 dilation). A subtle top-to-bottom face gradient adds depth to the glyphs themselves; no new title plaque or decoration was added.
- The Russian Shop title had too little width beside its coin wallet, causing TMP auto-sizing to negate the font increase. The wallet and title bounds now fit together while keeping the title centered. This also retains the wallet on the narrow portrait layout.

## Verification

- Pinned Unity 2022.3.62f3: Start Level material review passed 75 checks across five locales and five sizes, including a three-digit level number. Journey font stage passed 3,765 checks across 40 cases. Shop, Journey, Leaderboard parity (1,031 checks), Teams access (23,826 checks), and Teams chat/help (76,001 checks) passed. A second Shop layout check after the wallet adjustment passed at 360×640, 900×1600 and 960×540, asserting that the centered title clears the wallet and that the 360 px Russian title has at least 160 logical units of width.
- Signed Android sandbox v251 built with zero errors and zero warnings. APK SHA-256: `eede70c366d062814371f78964ff47ee340b22ed03ca53eea4831d7851aeadee`. It was installed in place on LDPlayer and the connected realme; both report versionCode 251.
- Android captures show the enlarged Start label, all four page headers and the corrected Russian Shop title. The 360×640 Shop title now renders at the intended visible size without meeting the wallet. The 720×1600 realme Shop title and wallet remain clear. No `AndroidRuntime:E` crash appeared. After navigation, the realme emitted one vendor-style `Unity:E` message, `Is ready to use Firebase`, with task frames but no exception or visible failure; this remains outside the typography change. See [visual comparison](../../Verification/Evidence/Review214/Comparison.html).

The v251 build is an isolated signed visual sandbox derived from v247 plus Reviews 211, 213 and 214. It excludes pending Review 209 VK-native and Review 210 post-celebration interstitial changes; it is not a production release candidate. Physical testing here covers rendering and navigation, not gameplay or transactions.
