# Gameplay and preview controls

The gameplay footer uses the new blue-and-gold gear painted from the supplied image. The open flyout keeps the same gear in place and gives Music, Sound and Exit matching blue enamel and gold rims. A diagonal slash identifies a muted setting. [Gameplay](Gameplay.webp) · [Settings open](QuickSettings.webp) · [Muted controls](QuickSettingsMuted.webp) · [Artwork and prompts](Artwork.md)

The booster purchase modal now shows the app’s red-and-gold X in its upper-right corner. The symbol is centered on its touch area. Closing an idle offer returns to the same board without spending coins, a move or a booster. [393 × 852](BoosterOffer.webp) · [320 × 568](BoosterOfferCompact.webp)

The pre-level and retry header X grew from 32 to 41.6 layout units in each dimension, centered on its existing 44 × 44 touch area. [Pre-level capture](PreLevel.webp)

Unity 2022.3.62f3 passed 34 connected Play Mode checks, 312 booster offer checks and 86 HUD checks across three GPU-rendered layouts. The connected run verified the preview X by raycast and checked both audio settings, Settings dismissal, and the Exit confirmation. The offer run exercised all four boosters and verified that tapping the visible X dismisses eligible offers and resumes the same board. [Connected results](Play_Smoke.json) · [Offer results](BoosterOfferPlayMode.txt) · [HUD results](BoosterControls.json)

Runtime files for the four controls. [Gameplay HUD](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayHUD.cs) · [Settings flyout](../../../Unity/Assets/HeartOfTheRain/App/Settings/Runtime/GameplaySettingsModal.cs) · [Booster offer](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayHUD.ToolOffer.cs) · [Pre-level layout](../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/PreLevelLayout.cs)
