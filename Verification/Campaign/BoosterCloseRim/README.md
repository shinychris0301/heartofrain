# Booster purchase close button border

At 320 × 568, the 72-unit button draws at 32 pixels across. The old border came from the scaled button texture, leaving a thin, uneven gold edge. The new border draws both edges at screen resolution, with a wider gold bevel and antialiasing. [Compact before and after, enlarged 6×](RimBeforeAfter.webp) · [320 × 568](BoosterOfferCompact.webp) · [393 × 852](BoosterOffer393.webp)

The new rendered check samples 32 points around the middle of the intended gold band. The old 393 × 852 capture passed only 3 of 32 points. The fixed capture passed all 32 points in each of the three offer screenshots across both portrait sizes. The full offer suite passed 321 checks, including the jade face, the ivory X, and dismissal. [Baseline check](BeforeRimCheck.txt) · [Offer Play Mode result](BoosterOfferPlayMode.txt)

The shader is also used by the gameplay settings flyout. Its compact connected Play Mode run passed all 36 checks. [Settings regression results](SettingsPlayMode.json)

[Border shader](../../../Unity/Assets/HeartOfTheRain/App/Settings/Art/EnamelControl.shader) · [Rendered regression check](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/BoosterPurchaseModalPlayVerification.cs)
