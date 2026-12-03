# Home event icon overhang

The Home event panel uses a stationary blue medallion, a separate parchment title ribbon and a status pill. The full hammer and blueprint, trophy and laurels, wheel and crossed pennants move in front of those layers. The icons lift and tilt over the panel edge. The multicolored Home Wheel lifts as a complete icon. Its segments turn beneath the original red pointer.

The compact Events drawer uses the same composition. Event glints can follow their icons beyond the artwork edge. The original tap areas stay in place, and reduced motion uses stationary cues for ready events.

## Unity Play Mode

- [Home](Home.png), [restored Wheel in motion](Wheel.png), [event icon animation](IconMotion.webp), and [Events drawer](Drawer.png).
- [393 × 852](Portrait393.txt) and [360 × 800](Portrait360.txt) each passed 588 native checks. These cover rendered pixels beyond each independently captured plate, the original Wheel colors at rest and in motion, the optional Video badge, stationary labels, touch cancellation, button raycasts, and reduced motion.
- The RuStore staging manifest includes the standalone artwork and its existing texture importers. APK and handset testing are pending.

## Source

- [Badge layout](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeLayoutEngine.cs) and [art bindings](../../../Unity/Assets/HeartOfTheRain/App/Home/HomePageAssets.asset).
- [Icon movement](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeEventMotion.cs) and [pivot handling](../../../Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomeEventBodyLayer.cs).
- [Multicolored Home Wheel](../../../Unity/Assets/HeartOfTheRain/App/Home/Art/PrizeWheelHomeIllustration.png) and [wheel animation shader](../../../Unity/Assets/HeartOfTheRain/App/Home/Resources/HOTR_HomeEventBody.shader).
- [Native fixture](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/HomeEventMotionVerification.cs) and [RuStore staging](../../../Release/RuStore/BuildCampaignUpdate.py).
