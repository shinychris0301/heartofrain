# Review 231 — Shared header title depth

**7 November 2026.** The v286 hinted bitmap change fixed the blurry baseline but left the shared page titles looking nearly flat. The previous header preset sampled the shadow only four atlas pixels below each glyph while its outline reached roughly 4.5 pixels. The shader therefore hid most of the shadow beneath the outline. The bitmap glyph quad also needed more room for the full outside edge.

## Change

- The shared Rubik 800 header material keeps its existing GUID and live TextMeshPro wording. Its ivory face now has a brighter lantern-gold outline and an opaque navy edge shifted down and slightly right. The outline uses five atlas pixels; the lower edge uses an eight-pixel offset. Extra TMP bitmap padding is three pixels, keeping both effects inside the glyph geometry. The source font, title size, title position, illustrated background, and Start Level material remain unchanged.
- The shared bitmap shader now exposes the padding value TMP needs when constructing glyph quads. The page-header setup and Teams verification check the new offsets. Shop, Journey, Rankings, Teams, Daily Gift, Rain Cup, and Wellworks call the same shared header material.

## Verification

- Unity 2022 imported the material with no compile error. Teams alignment passed 79 checks in 12 cases. Journey font/layout passed 3,765 checks across 40 cases and five locales.
- Signed Unity 6 sandbox **v287** built with zero errors and zero warnings and was installed over v286 on the physical realme. The game retained Level 16 and 2,350 coins. Android captures inspected Shop, Journey, Rankings and Teams at 720×1600; the gold stroke and lower navy edge are visible without clipping.
- [Equal-size before/after comparison](../../Verification/Evidence/Header3D231/Comparison.html) and `Verification/Evidence/Header3D231/Native.json` document the phone check. The new material does not restore the former SDF baseline line.

## Limits

The effect is a two-dimensional layered lettering treatment, not a 3D mesh. Physical captures were made with the phone's English locale; the multi-locale checks are Unity Editor layout tests. Other page text and button labels were outside this narrow material change.
