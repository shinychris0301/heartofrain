# Start Level font: Rubik 800 with bold styling (review 189)

The owner superseded the proposed Nunito font and requested the established Rubik/Onest font set. The active Home Start Level label now uses the Rubik 800 TextMeshPro font asset with `FontStyles.Bold`. Its live translated level text, green button image, alignment, size limit and Rubik material preset remain intact. Other Option F roles remain Rubik 700 for actions, Onest 700 for supporting labels and Onest 500 for body text. The bold style applies only to this Start label; it increases the SDF glyph weight without changing the button art or the font used elsewhere.

The material still uses the warm white face, crisp dark teal outline and slight downward underlay from review 187. At the existing font size, the Russian `Уровень 2` text remains centered, its counters stay open and its outline does not touch the button edge in the inspected Android captures.

Verification:

- Unity 2022 Editor review: `START_LEVEL_MATERIAL_REVIEW186_PASS`, 70 live-label/layout checks across five locales and five sizes, including the Rubik font binding, Bold style and preserved material.
- Unity 6 preparation check: `OPTION_F_UNITY6_PREPARED`; the Android font roles use the Unity 6 compatible Rubik/Onest atlases.
- Signed Android direct-sandbox v220: zero build errors; three existing imported vendor warnings. Native report: `C:\HOTR_Direct140\DirectSandbox04\Verification\Review220\Native.json`.
- Installed v220 on LDPlayer. Captured Home at 900×1600 and 360×640; both display the centered Start label without clipping. No AndroidRuntime/Unity error lines were returned by the filtered logcat check. See `Verification/Evidence/RubikBold189/Comparison.html`.

The connected physical phone was unavailable to ADB during this review, so a fresh phone capture remains open. The unused Nunito asset files added during the superseded proposal remain in the source tree because automatic approval review rejected their deletion (`blocked by policy`). The Home label, serialized Home assets and build material have no Nunito binding; runtime presentation uses Rubik. No player data or purchases were changed.
