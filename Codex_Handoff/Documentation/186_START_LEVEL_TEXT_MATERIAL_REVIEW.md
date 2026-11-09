# Start Level text material — review 186

## Change

The live Home `start-label` TextMeshProUGUI now uses Rubik 800 with a material preset assigned only to that label. Its face is `#FFFDF5`, its crisp dark teal outline is `#07313C` at width `0.10`, and a faint teal underlay sits slightly below it. Extra Padding is enabled. The maximum label font size is about 9% smaller, and its text rectangle is slightly wider and taller inside the existing Start button. The `R4_Start` sprite, its bounds and click action were not changed. The level number and translation still come from the live Home state.

`StartLevelMaterialSetup.Build` recreates the same preset against the active Rubik 800 atlas. The isolated Unity 6 preparation runs it after creating its separate baked atlas, with a GUID guard to prevent a stale atlas binding.

## Verification

- Pinned Unity 2022 Editor: `StartLevelMaterialReview186.Run` passed 70 focused layout and live-label checks across five locales and five screen sizes. It verified the material, colors, shader keywords, current-level update, font, extra padding, and unchanged Start sprite binding.
- Signed, non-development Android build `0.9.216`: zero errors; three existing `CS0414` warnings in imported Yandex dummy ad-loader files. SHA-256: `f7442c024783a1c7dbafbb50c1fe159ddc640077b76bd26854ab87a3396ef59f`.
- Installed v216 on the realme phone at 720×1600 and LDPlayer at 900×1600; also inspected LDPlayer at 360×640. The Russian label is centered and contained, its white strokes remain open, and the green button art is unchanged. The realme retained Level 21, its displayed 245.8K wallet and 5/5 lives across the upgrade. Both devices reported v216 and no `AndroidRuntime:E` or `Unity:E` lines in the focused launch log.
- `PrepareUnity6OptionF.ps1 -Check` passed against the isolated Android build project and its atlas binding.

See [equal-size captures](../../Verification/Evidence/StartLevelText186/Comparison.html). The before capture is older phone build v202 and therefore contains unrelated Home layout differences; only the Start label is assessed here. Other languages and numeral combinations were checked in the Editor; the installed phone capture shows Russian Level 21, and LDPlayer shows Russian Level 2. No payment or gameplay transaction was submitted during this visual check.
