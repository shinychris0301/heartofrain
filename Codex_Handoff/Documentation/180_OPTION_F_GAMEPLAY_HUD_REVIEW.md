# Option F font rollout — gameplay HUD

5 November 2026. This stage changes the active M47 gameplay HUD used with `M48GameplayUIAssets`. It does not change board rules, tile art, animations, rewards or gameplay dialogs.

## Changes

- The Moves and Targets tabs use Onest 700. Moves, objective counts and in-level tool counts use Rubik 700. The small helper line uses Onest 500. The existing centered, bounded uGUI Text boxes and font sizing remain.
- Dynamic counts and helper text select the font again when their value changes. A missing glyph, including the goal-complete checkmark, falls back to the prior HUD font. The M47 and M48 UI assets reference the existing Option F role asset by GUID.
- The isolated Unity 6 build preparation now copies the modified M47 renderer and M47/M48 UI asset bindings. The source scene and normal Android scene both retain `reviewAlways: 0`.

## Verification

- Pinned Unity 2022.3.62f3 compiled and passed `GameplayHudFontReview180.Run`: 185 active-HUD font/box checks across English, Spanish, French, German and Russian, plus shared Option F role/TMP-atlas checks. The fixture constructs the actual M47 HUD with the active M48 asset and checks changed counts and the completion glyph. It is Editor evidence, not Android rendering evidence.
- Signed isolated Android v203 preview built with zero errors and three existing Yandex dummy-client warnings. The actual Level 2 HUD was inspected on LDPlayer at 900×1600 and 360×640. Tab labels, move count, objective counts and tool badges remained centered and inside their panels. Captures: `Verification/Evidence/FontOptionF/GameplayHud180/Preview203_05.png` and `Preview203_Hud360x640.png`.
- The isolated scene was restored to `reviewAlways: 0` before signed normal v204. v204 built with **zero errors and zero warnings**, SHA-256 `98e4e480d01b3fc1122c407d7ce1d3436dfab0fbe17d6da28d2592428ebc6985`, and installed on LDPlayer. Its Home loaded with Level 2 and 3,300 coins. The focused Unity/AndroidRuntime error log had no hits. Build reports are in `Verification/Evidence/FontOptionF/GameplayHud180/`.

## Test-profile limitation discovered

The v203 preview flag isolated the tutorial but **did not isolate the profile in a signed non-development build**. `PlayerProfileHost.IsTransient` is set inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. Starting Level 2 in v203 and replacing it with v204 settled the interrupted attempt as one loss on LDPlayer: lives changed from 5/5 to 4/5 and the normal regeneration timer started. Level and coins remained unchanged. The connected real phone was not used for this stage. Future signed previews should use a separate application ID or a verified isolated repository before opening a level; do not assume `reviewAlways` protects the normal profile.

The in-level tool purchase, pause, settings and result dialogs still use their existing fonts and need a separate visual stage. A physical phone HUD check and other aspect ratios remain open.
