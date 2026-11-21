# Review 386 — updated blue swatch for four page backgrounds

The owner supplied a second, more saturated blue swatch. Journey, Leaderboard, Teams, and Shop now use the revised blue for the open field while retaining the illustrated village and floral corners. Home, Story reader art, tabs, cards, and page layouts are unchanged.

## Change

`PageBackdrop90.Sky` now sets `_SkyTop` to `#58A4FF` and `_SkyBottom` to `#60ACFF` in the scoped UI material. The resulting open field is approximately `#58A5F8` in the Android preview. The inline swatch has no source file or stated hex value, so this is a visual match, not an exact sampled match. The source backdrop texture and GUID are untouched.

## Verification

- Unity 2022.3.62f3 with graphics enabled: `PASS_NATIVE_LEADERBOARD118`, 1,031 checks, zero errors. The 390×844 offscreen render changes the field pixel at (195, 600) from review385's `#71B9F6` to `#58A6F7`; scenery at (180, 42) remains `#F3EAD0`, and the flower at (8, 785) remains `#F9AE43`.
- Signed local Android preview: `0.9.170`, code `337`, SHA-256 `f93ba3eeb99d317af095ffcc95535f458c47ef76a01ed6c6588c5101a4f56432`; native receipt `PASS_DIRECT_LIVE293`, zero build errors/warnings. Installed only on isolated LDPlayer. At (12, 930), all four page captures show the identical field pixel `#58A5F8`. No Unity exception markers appeared in the filtered emulator log during navigation.
- Captures: `Verification/Evidence/GoldenHeart/Review386/LDPlayer/{Journey,Leaderboard,Teams,Shop}.png`; `StoryUnaffected.png` confirms that the full-screen story art keeps its original color. Side-by-side comparison: `Verification/Evidence/GoldenHeart/Review386/Comparison.html`.

This design preview was not submitted to RuStore or installed on the physical phone. Billing, ads and live social behavior were outside this visual check. A no-graphics Editor run produced gray placeholder images; its images are excluded from the visual conclusion. A graphics-enabled rerun produced the cited captures.
