# Teams header title style (review 205)

## Design and implementation

The supplied reference uses depth around a centered, bold title. The live Teams page already rendered a centered Rubik 800 TextMeshPro heading, but with a flat white font material. This review changes the **Teams title only**: a separate Rubik 800 material gives it a warm ivory face, crisp deep-sapphire outline, small downward shadow, and faint pale-blue lower shading. The text remains live and localized. The approved painted background, blue/gold controls, title bounds, other page titles and team service behavior are unchanged.

`TeamsHeader_Rubik800.mat` is distinct from the Start Level button's preset, honoring that button's exclusive material assignment. The Editor setup rebinds the same material GUID to the matching font atlas in Unity 2022 and the isolated Unity 6 Android build. Runtime applies the preset only when the font atlas matches, with extra padding to protect the outline from clipping. The isolated-build preparation guard verifies the material binding and shader keywords.

## Verification

- Unity 2022.3.62f3 `TeamsAccess109Verification.Run`: **PASS**, 23,556 checks and 135 layouts. It verifies the actual TMP title, independent material, atlas binding, outline/underlay keywords, and padding. Russian Editor capture: `Verification/Evidence/PageHeader205/Editor/Native/TeamsAccess109/Find_ru_720.png`.
- Unity 6 `PrepareUnity6OptionF.ps1 -Check`: **PASS**, including the new Teams material guard.
- Signed direct-sandbox Android v242: **PASS**, zero build errors/warnings and zero Editor C# warnings. APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox242.apk`; SHA-256 `84a26419eac8c5a029e5807bde5b053949593af0fe9bb2a7a21b5249cc9c957d`.
- LDPlayer: v242 installed as an upgrade and the Teams page captured in Russian at 900×1600 and 360×640. The heading is centered and fully visible at both sizes. Focused AndroidRuntime/Unity exception scan was empty. See `Verification/Evidence/PageHeader205/Comparison.html`.

This is an Android emulator and Editor visual check; no physical-phone capture was made. Other page headings have not been restyled in this review.
