# Wellworks removal

The Wellworks badge and page are retired from Home and the Events drawer. Both former Wellworks action IDs are ignored, and the player app stops fetching its badge status. Saved rewards and the recovery path for a previously recorded claim remain available to existing saves.

## Verification

- [Home](Home.png) and [Events drawer](Drawer.png) show the remaining badges in their existing slots. Pixel comparisons with the preceding native Home captures confined every change to the former Wellworks badge at both portrait sizes.
- The [393 × 852](Portrait393.txt) and [360 × 800](Portrait360.txt) Unity 2022.3.62f3 runs passed 225 checks each. They covered the remaining animations, the multicolored Wheel, and rejection of the old Wellworks routes.
- The [Daily Gift run](DailyGift.txt) passed 69 Unity checks. A profile containing a historical Wellworks reward opened with its receipt, coins, and tool inventory intact. The launch offer and all seven gift claims passed.
- Three isolated backend tests passed for legacy Wellworks claim idempotency, Daily Gift, and Rain Cup. The phone installation is build 393.

## Source

- [Home layout](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeLayoutEngine.cs), [route guard](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomePage.cs), and [badge motion](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeEventMotion.cs).
- [Profile startup](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfileHost.cs), [reward metadata](../../../Unity/Assets/HeartOfTheRain/App/ServerRewards/Runtime/ServerRewardsSession.cs), and [native motion checks](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/HomeEventMotionVerification.cs).

## Wheel placement

The Wheel now fills the former Wellworks slot at the top left, across from Rain Cup on both surfaces. Unity passed 225 checks at each portrait size for placement, motion, and tap targets. [Home](WheelMovedHome.png) · [Events drawer](WheelMovedDrawer.png) · [393 × 852](WheelMoved393.txt) · [360 × 800](WheelMoved360.txt)
