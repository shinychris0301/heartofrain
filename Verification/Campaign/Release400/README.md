# Golden Heart 0.9.211 (400)

The update fixes the slow visible Rocket flight reproduced on Level 138. Each visible pass uses its authored speed. The head and exhaust fade together when a lane has to wait and resume near the scheduled impact. Two paired comparisons on the realme and the native flight samples confirmed the revised animation. [Investigation and recordings](../TurtlePowerStrike/RocketFlightPacing/README.md)

The APK uses the established release signer and passed the ARM64 and 16 KB alignment checks. All 150 bound level assets matched build 399, and the packaged native library contains the flight and presentation changes. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.211_400.apk) · [Package audit](PackagedGameplayFix.json)

The realme Note 60x on Android 16 upgraded in place from build 399. Both save files matched byte for byte before the first launch. The game opened on Home with 137 clears and Level 138 ready. The startup check found zero fatal, Unity reference or shader errors. [Before installation](Physical/Before.json) · [Installed package and saves](Physical/Installed.json) · [Launch check](Physical/Launched.json) · [Home screenshot](Physical/Launch.png)
