# Golden Heart 0.9.221 (410) tile color update

The approved color grade now applies at import to Leaf, Heart, Sun and Water Drop, plus the three Water Drop breakup textures used by gameplay and the opening tutorial. The existing source art, sprite GUIDs, alpha, authored mipmaps, and non-readable texture settings carry through the import. The grade uses only the four active regular-tile colors. [Approved color comparison](../../Evidence/TileReferenceColorReview20261205/README.md) · [Texture importer](../../../Unity/Assets/HeartOfTheRain/Gameplay/Art/Refresh403/Editor/GoldenHeartTileTexturePostprocessor.cs)

## Native Unity verification

Unity 2022.3.62f3 with Direct3D 11 sampled all 40 imported regular-tile mip levels and all three breakup textures. The results match the approved color table, and every alpha byte matches its baseline. The four tiles have the original GUIDs, size, filtering, and mip bias. Each imported texture reports Read/Write disabled. [GPU comparison](Native/ApprovedGradeComparison.json) · [Imported tile properties](Native/TileRefreshNative.json)

The real Level 151 GameplayScreen opened with the same model state before and after the grade. The same first swap took the counter from 22 moves to 21 and produced the same settled board checkpoint. The opening tutorial passed all 28 native checks. Its Rocket lesson shows the cobalt fragments during breakup. [Level 151 opening](Native/BoardOpening.png) · [Move and checkpoint receipt](Native/Board.json) · [Tutorial capture](Native/FirstStart/RocketCreated.png) · [Tutorial checks](Native/FirstStart/Report.json)

## Signed Android package

The production-signed arm64 APK passed the 16 KB alignment check and uses the same signing certificate as build 409. It was built from the signed 409 inputs plus the grade importer and its lookup table. All 250 packaged level files, the ordered board catalog, and the compiled IL2CPP gameplay payload match build 409 byte for byte. Unity finished with zero build warnings and errors. The generated Gradle export was removed after APK verification. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.221_410.apk) · [Build receipt](Build.json) · [Staging and level audit](ChangedStagedInputs.json) · [Android platform audit](Platform.json)

An independent audit of the signed APK found the exact expected RGB values at every pixel in all 43 affected mip and fragment payloads. Alpha, texture format, mip count, and Read/Write settings match build 409. The nine non-blue breakup textures are byte-identical to their prior versions. [Packaged texture audit](PackagedTileGrades.json)

## Android gameplay and handset

One isolated LDPlayer instance upgraded in place from signed build 409. Both QA saves matched before first launch and the guest fixture state was restored after the runs. In the actual Home and Play flow, touchscreen swaps on levels 151 and 202 both settled and spent one move. The monitored logs recorded no managed exceptions, native crashes, rendering errors or ANRs. The replays cover the openings and first accepted moves on these two levels. [Upgrade receipt](Android/Upgrade.json) · [Gameplay checks](Android/Build410Gameplay.json) · [QA save restoration](Android/Restored.json)

The Android screenshots measured 53 matched regular tiles. The Water Drop center retained the largest luminance reduction, from 0.443 to 0.187 on the sampled Level 202 board. The actual Water Drop match shows its breakup fragments shift from cyan to cobalt. [Level 151 comparison](Android/L151-OpeningComparison.webp) · [Level 202 comparison](Android/L202-OpeningComparison.webp) · [Android color values](Android/AndroidColor.json) · [Breakup comparison](Android/L202-WaterDropFragments.webp) · [Build 410 match clip](Android/L202-WaterDropMatch-410.mp4)

The realme Note 60x on Android 16 upgraded from 409 to 410 with the exact signed APK. Both player save files matched byte for byte before the first launch. The app resumed Home at level 73 after startup settled a previously interrupted attempt. The physical-device check covered the upgrade and launch. [Handset installation](Phone/Installed.json) · [Saved attempt recovery](Phone/InterruptedRecovery.json) · [Launch receipt](Phone/Launch.json) · [Home capture](Phone/Launch.webp)
