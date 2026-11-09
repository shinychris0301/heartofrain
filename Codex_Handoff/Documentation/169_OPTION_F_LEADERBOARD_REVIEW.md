# Option F font rollout — Rankings

4 November 2026. After the approved Home and Shop stage, the Rankings page is the next bounded font component. The existing R3 blue, cream and gold layout, navigation, service adapter, artwork and GUIDs remain intact.

## Changes

- The Rankings title uses the Rubik 800 TMP asset with bounded auto sizing, no wrapping or rich text, and no raycast target.
- Ranking tabs, buttons, scores, names, notes and Find Friends input use the approved Rubik 700 / Onest 700 / Onest 500 source-font roles through the existing UGUI renderer. Existing name ellipsis and cell bounds remain active.
- The role switch is scoped to the Rankings/Friends/Teams ranking surface. Direct chat retains its prior renderer and fonts. The isolated Unity 6 preparation script now copies the two changed social UI source files before generating static Unity 6 font atlases.

## Verification

- Unity 2022 Option F role/atlas verification passed after adding a ranking title, tab, name and note binding check. The R3 ranking fixture passed 1,017 layout/binding/text-fit checks at 360×640 and 390×844. Its offscreen images were flat gray on this Editor run and were **not** accepted as visual proof.
- Signed sandbox Android v190 built with 0 errors and 3 warnings from unchanged Yandex dummy ad classes. APK SHA-256: `9e7f12c67cfca958d9502f23c2e028e25310dafaf7d332307cb3ef57cb82302d`. Package `com.heartoftherain.game`, version code 190, and signing certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` were verified before installation.
- v190 installed over v189 on the realme, preserving Level 15, the displayed 250.9K coin balance and 5/5 lives. Native 720×1600 captures show Players, Friends, Teams, Russian Teams and Russian Find Friends with clean, contained labels. The phone was restored to English Home. See `Verification/Evidence/FontOptionF/Comparison.html`.

## Remaining acceptance

The account has no opted-in player or team rankings, so populated podium and list cards have Editor geometry/text-fit checks but no live Android visual acceptance. Independent small-phone and tablet captures remain open. Other pages continue to use their established fonts; this is a sandbox test APK, not a store release or payment test.
