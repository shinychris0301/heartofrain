# Home events and Daily Gift

The Home event badges draw the backing and animated artwork in separate layers. The rim, ribbon, and status label stay stationary while the Wellworks hammer, Rain Cup, Wheel dial, and Team Quest pennants move. With the Daily Gift shortcut removed, Wellworks and Wheel occupy the first two slots on the left. The Events drawer packs the same two rows.

An eligible player's launch opens a compact Daily Gift over dimmed Home. The first tap commits the claim and opens the chest. The lid seats against the rim when closed, then reveals the lit interior and the awarded items. Home accepts input again after a second tap. Reduced motion shows the open chest and rewards immediately. The next-day eligibility rule for new installations and the one-claim-per-day ledger still apply.

## Unity Play Mode

- [Home layout](Home.png) and [event icon motion](IconMotion.webp). [393 × 852 checks](Home393.txt) and [360 × 800 checks](Home360.txt).
- [Closed gift](DailyGift_Closed.png), [opening](DailyGift_Opening.png), [reward reveal](DailyGift_Revealed.png), [Day 7 rewards](DailyGift_Day7_ReducedMotion.png), and [return to Home](DailyGift_Returned_Home.png). [393 × 852 checks](Gift393.txt) and [360 × 800 checks](Gift360.txt).
- Daily Gift checks cover the startup handoff, tap routing, the lock during animation, durable one-time credit, same-day reopen, reduced motion, and the full seven-day schedule. Android packaging and handset testing are pending.

## Source

- [Home layout](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeLayoutEngine.cs), [animation timing](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeEventMotion.cs), [layer binding](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeEventBodyLayer.cs), [shader](../../../Unity/Assets/HeartOfTheRain/App/Home/Resources/HOTR_HomeEventBody.shader), and [Home page](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomePage.cs).
- [Startup handoff](../../../Unity/Assets/HeartOfTheRain/App/Launch/Runtime/LaunchPage.cs), [Home flow gate](../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/HomeLevelFlow.cs), [Daily Gift routing](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/DailyGiftPage.cs), [launch view](../../../Unity/Assets/HeartOfTheRain/App/DailyGiftDesign/DailyGiftLaunchView.cs), [chest artwork motion](../../../Unity/Assets/HeartOfTheRain/App/DailyGiftDesign/DailyGiftChestGraphic.cs), and [localized prompts](../../../Unity/Assets/HeartOfTheRain/App/DailyGiftDesign/DailyGiftDesignText.cs).
- [Home verification](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/HomeEventMotionVerification.cs) and [Daily Gift verification](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/DailyGiftLaunchVerification.cs).
