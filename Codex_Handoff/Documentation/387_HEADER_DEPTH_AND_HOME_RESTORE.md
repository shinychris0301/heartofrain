# Review 387 — page-title depth and restored Chapter 1 Home art

Date: 15 November 2026.

## Scope and decisions

- Journey, Rankings, Teams and Shop use a shared Rubik 800 bitmap TextMeshPro atlas. Their previous gold outline and navy lower edge were partly clipped. A larger initial trial sampled neighboring atlas glyphs, leaving visible marks above some letters. The final scoped material uses enough glyph padding for a clearer edge while keeping all sample offsets within the atlas gutter.
- The Chapter 1 source image has a saturated red cloak. An initial Home-only color adjustment was tested, but the owner asked to restore the background. The adjustment and its shader were removed. Home now displays the original image; the original PNG and asset GUID were never changed.

## Source change

- `OptionFFontRoles.ApplyMainPageHeader` assigns a cached material clone only to these four page titles. It uses a darker lantern-gold edge, a navy lower shadow, padding 5 atlas pixels, outline radius 4.5 and shadow offset (1.5, 4.5). Other headings retain the original material. Title text, Rubik font, font size and letter spacing are unchanged.
- The four active page renderers call that scoped method. Journey, Rankings and Teams checks assert the scoped material.
- `HomePage` again binds the Chapter 1 sprite directly to its background. No Home-specific color material or shader remains.

## Verification

- Unity 2022 Journey font stage: 40 cases, 2,941 checks, no failures (`Verification/Evidence/GoldenHeart/Review387Final/JourneyFont.json`).
- Unity 2022 Rankings model/layout: 1,031 checks, no errors (`Verification/Evidence/GoldenHeart/Review387Final/Leaderboard/Native/LeaderboardParity118/LeaderboardParity118.json`). Its headless captures are gray and are not visual proof.
- Unity 2022 Teams alignment: 79 checks, no errors (`Verification/Evidence/GoldenHeart/Review387Final/TeamsAccess/Native/TeamsAccess109_Alignment157.json`).
- Final signed Android preview: code 337, version 0.9.170, SHA-256 `e1698f4e90d525fbf6e924b1d7ae0872cdb34da63f7d0d98f1be64fa13858352`. `Verification/Evidence/GoldenHeart/Review387Restored/SignedPreview/Native.json` reports `PASS_DIRECT_LIVE293`, zero build errors and warnings. Installed on LDPlayer; `sha256sum` of its installed `base.apk` matches the local APK. Captured Home plus all four pages at 900 × 1600. The four final page captures exactly match the tested atlas-safe material build; filtered Unity error log showed no matching exceptions or shader errors. See `Verification/Evidence/GoldenHeart/Review387Restored/Comparison.html`.
- Original Chapter 1 portrait PNG SHA-256 remains `178cd137230cb1d4c391ce70ca0e08f569229e403db1db7a2b339e1dcd04989c`. The earlier `Review387` and `Review387Final` captures document discarded trials, not the current Home implementation.

This signed APK is a local preview; it has not been submitted to RuStore or installed on the connected realme.
