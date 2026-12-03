# Golden Heart 0.9.210 (399)

The follow-up measured a sustained crawl in the flight approach used by build 399. Build 400 uses full-speed visible Rocket passes and was installed on the realme. [Flight-speed investigation](../TurtlePowerStrike/RocketFlightPacing/README.md)

The signed update corrects Rocket playback when several powers activate around a moving Turtle. Each Rocket direction advances on its own. The fall frame guard only intervenes when a frame would skip an entire fall, and the screen clock can advance through a positive time step smaller than its current precision. [Level 138 investigation and recordings](../TurtlePowerStrike/RollingRocketFreeze/README.md)

The package passed verification for the established signer, ARM64 and 16 KB alignment. All 150 bound level assets matched build 398, and the packaged native library contains the flight timing and screen clock changes. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.210_399.apk) · [Package audit](PackagedGameplayFix.json)

The realme Note 60x on Android 16 upgraded in place from build 398. Both saves matched byte for byte before the first launch. The game opened on Home with 137 clears and Level 138 ready, and the startup check found zero fatal, Unity reference or shader errors. [Before installation](Physical/Before.json) · [Installed package and saves](Physical/Installed.json) · [Launch check](Physical/Launched.json) · [Home screenshot](Physical/Launch.png)
