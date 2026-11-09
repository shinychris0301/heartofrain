# Review 206 — page-header text stroke

The owner clarified that the reference effect belongs on the **letters**, not in decorative UI below the title. The temporary droplet/line component was removed. Shop, Journey, Rankings and Teams keep their existing title positions, safe-area roots, background art and live localized Rubik 800 TMP text.

## Change

- A shared atlas-matched `PageHeader_Rubik800` TMP material uses an ivory face (`#FFFDF5`), a crisp muted gold outline (`#A36B2B`, width `0.24`), and a navy underlay (`#051C33`) offset downward. The increased outline is the owner's requested stronger treatment. TMP extra padding is enabled on the four page titles.
- `OptionFFontRoles.ApplyPageHeader` assigns that material directly to each title's `TextMeshProUGUI`. It creates no extra header objects or graphics. The existing safe-area and Canvas Scaler behavior is unchanged.
- The material retains the prior Teams material GUID, so references survive the role rename. The Unity 2022 source asset and isolated Unity 6 Android variant each bind their own Rubik atlas. The Start Level button keeps its separate material.

## Verification

- Unity 2022: Teams access verification passed 23,691 checks across 135 layouts; Rankings verification passed 1,031 checks; Journey font stage passed 3,765 checks across 40 cases; Shop asset/layout validation passed.
- Signed Unity 6 sandbox APK `0.9.246`: zero build errors or warnings, installed on LDPlayer and a realme phone. LDPlayer captures for all four pages at 360×640 show the stronger outline without clipped letters or closed glyph openings. The focused Android runtime error filter returned zero lines.
- The realme install updated v237 in place without clearing app data, but its visible screen was the first-run story. I returned it to the launcher without advancing that story; the four page headers were therefore **not visually verified on the realme**.

Final Android captures are in [Comparison.html](../../Verification/Evidence/PageHeader207/Comparison.html). The earlier ornamented v243 capture is rejected visual evidence and is not the implemented design.
