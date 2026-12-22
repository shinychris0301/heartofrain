# Gameplay artwork on the Prize Wheel

The Prize Wheel uses the board’s idle portraits for Rocket, Bomb, Rainbow Orb and Golden Seeker. Rocket and Bomb previously used the Daily Gift illustrations. Hammer, Axe and Ram now all resolve through the same HUD sprite registry as the in-level tool tray. Both the dial and the chest reveal use the wheel’s prize icon lookup. [Wheel binding](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PrizeWheelPage.cs) · [Chest reveal](../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PrizeWheelGiftMotion.cs) · [Gameplay tool tray](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayHUD.cs)

The current wheel offers Hammer, Rocket, Ram, Bomb and Rainbow Orb. Axe and Golden Seeker use the corresponding artwork when handling an older prize catalog.

Unity 2022.3.62f3 compared all four starting power-up portraits against their live idle frames. Every source RGBA pixel and crop dimension matched Rocket, Bomb, Rainbow Orb and Golden Seeker. [Native atlas check](RegistryPixels.json)

The rendered wheel suite passed 1,268 checks. It exercised all eight slots on both free and paid spins, plus the 150-coin replacement at full lives. In all 18 draws, the chest showed the sprite from the winning wedge and the exact saved quantity. The normal-speed checks captured Rocket and Bomb as awarded. The before-and-after dial captures differ only inside those two icon areas. [Wheel comparison](../../Evidence/WheelGameplayArt20261207/WheelComparison.webp) · [Reward reveals](../../Evidence/WheelGameplayArt20261207/Awards.webp) · [Native results](../../Evidence/WheelGameplayArt20261207/NativeChecks.json)
