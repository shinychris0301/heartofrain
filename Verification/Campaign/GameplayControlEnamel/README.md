# Gameplay enamel controls

The booster offer uses a jade face based on the supplied green swatch. On the compact layout, the former 320 × 311 raster close sprite was reduced to a button about 32 pixels across. The fine bevel and outline converged at that size. The replacement draws a simpler ivory X with antialiasing at screen resolution over an uncompressed enamel face. [Booster offer](BoosterOffer.webp) · [Compact booster offer](BoosterOfferCompact.webp)

Music, Sound and Exit use the settings button’s enamel highlights and rounded gold rim. The new materials take their color values from the original green, slate and garnet artwork. Green indicates active audio, and slate with a slash indicates muted audio. Exit keeps its garnet face. [Active settings](QuickSettings.webp) · [Muted settings](QuickSettingsMuted.webp)

Unity 2022.3.62f3 passed 34 connected checks and 318 booster offer checks. The offer tests sampled the ivory X and the jade face in rendered screenshots at 320 × 568 and 393 × 852, checked the tap target, and confirmed that dismissing the modal resumes the same board. The connected checks exercised both saved audio states, Settings dismissal, and the Exit confirmation. [Connected results](Play_Smoke.json) · [Booster offer results](BoosterOfferPlayMode.txt)

The runtime changes are in the [enamel shader](../../../Unity/Assets/HeartOfTheRain/App/Settings/Art/EnamelControl.shader), [settings flyout](../../../Unity/Assets/HeartOfTheRain/App/Settings/Runtime/GameplaySettingsModal.cs) and [booster offer](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayHUD.ToolOffer.cs).
