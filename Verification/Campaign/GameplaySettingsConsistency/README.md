# Gameplay settings consistency

The footer gear, its open-flyout counterpart, Music, Sound, and Exit use the same painted gold frame, diameter, and gloss. Settings uses blue, audio uses green while active and slate with a slash while muted, and Exit uses garnet. The pressed tint covers each button’s enamel, rim, icon, and mute mark together. [Active and muted side by side](ActiveAndMuted.webp) · [Tall gameplay](Tall.webp) · [Compact gameplay](CompactMuted.webp)

Unity 2022.3.62f3 passed 36 connected Play Mode checks at 720 × 1600 and 36 at 320 × 568. The checks exercised both audio toggles independently, the gear’s opening and dismissal, Exit’s confirmation, and the same controls when gameplay was paused during a retry. [Tall Play Mode results](Tall.json) · [Compact Play Mode results](Compact.json)

The shader also serves the booster offer close button. All 318 booster offer checks passed, including the rendered jade face, ivory X, and tap target at both portrait sizes. [Booster offer regression](BoosterOfferRegression.txt)

[Gameplay settings modal](../../../Unity/Assets/HeartOfTheRain/App/Settings/Runtime/GameplaySettingsModal.cs) · [Shared frame shader](../../../Unity/Assets/HeartOfTheRain/App/Settings/Art/EnamelControl.shader)
