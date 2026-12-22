# LDPlayer gameplay controls test build

The user approved this LDPlayer test build on 11 December 2026 after the level 306 booster purchase modal was presented for inspection.

Golden Heart `0.9.233-ch7-qa.2` (code 2) was built from the current Unity 2022.3.62f3 project and installed on the single running LDPlayer guest in slot 1. It updates the separate `com.heartoftherain.chapter7review` test app, which uses a debug signature and omits ads and VK sign-in. The installed base APK matched the local file by SHA-256. Both app save trees matched before first launch. Unity's generated Gradle export was removed after the APK was copied and hashed. [Build receipt](Build.json) · [Install receipt](Install.json)

The upgraded test app opened the existing level 306 save. The gameplay settings opened and the gear resumed the board. The new gold rim passed all 32 sampled points on the settled modal at 900 × 1600. Tapping the X resumed the same board at 17 moves with the same coins and inventory. The booster purchase modal was reopened for inspection. [Settings](QuickSettings.webp) · [Booster purchase modal](BoosterOffer.webp) · [Device results](DeviceCheck.json)
