# Review 385 — light blue page field

The owner supplied a light blue swatch for Journey, Leaderboard, Teams, and Shop, and confirmed that the village scenery and floral corners should remain visible. This change recolors only the open cyan/teal field in the shared painted backdrop. It does not replace the artwork, tabs, cards, Home background, or Story reader image.

## Implementation

- `PageBackdrop90.Sky` assigns one UI material to the four page background graphics. The shader is a Unity Resource so it is packaged with the Android player.
- `HOTR_PageBackdropSky.shader` uses the original texture and blends the lower blue field toward a sky blue gradient. A vertical and cyan color mask preserves the illustrated village and non-blue decorations. The original texture and GUID are unchanged.
- The material is bound in the active Journey, online Leaderboard, online Teams, and Shop renderers. The legacy Leaderboard/Teams renderers also use it so those entry points remain consistent. Journey's Story reader retains its original art.

## Verification

- Unity 2022.3.62f3 Leaderboard offscreen render: `PASS_NATIVE_LEADERBOARD118`, 1,031 checks, zero errors (`Verification/Evidence/GoldenHeart/Review385/Leaderboard/Native/LeaderboardParity118/LeaderboardParity118.json`).
- At coordinate (195, 600) in the 390×844 Leaderboard capture, the open field changes from `#098DA4` to `#71B9F6`; a scenery pixel at (180, 42) stays `#F3EAD0`, and a flower pixel at (8, 785) stays `#F9AE43`.
- Signed local Android preview built and inspected on isolated LDPlayer. Its four page captures are under `Verification/Evidence/GoldenHeart/Review385/LDPlayer`. This lighter blue was superseded by review386 at the owner's request.

The supplied inline swatch has no source file or stated hex value, so these colors are a visual match rather than an exact sampled value. The preview keeps version `0.9.170`/code `337` for local inspection and is not a RuStore submission.
