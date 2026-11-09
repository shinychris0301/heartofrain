# Review 200 — Editor API warning cleanup

## Finding and change

The signed v239 build had zero Android player warnings, but its Unity 6 Editor compilation still emitted ten distinct `CS0618` deprecation warnings. Seven were old `BuildTargetGroup.Android` overloads in the advertising/production checkout guards and the isolated monetization build fixture. Those now use `NamedBuildTarget.Android`; their configuration values and validation rules are unchanged.

The other three references were Unity's obsolete `Legacy` and `Round` icon slot names in `LaunchSetup`. They still configure the approved launcher artwork, so the calls remain and `CS0618` is disabled only around those references. No icon slot, texture, Android manifest, or splash behavior was redesigned. The generated launcher manifest still points both icon entries to `@mipmap/hotr_launcher_icon99`, whose adaptive foreground and background are the approved R6 layers.

## Verification

- Unity 2022.3.62f3: the advertising boundary suite passed all 25 checks. Its compile log has zero `CS` warnings or errors.
- Isolated Unity 6000.3.27f1 signed sandbox build v240: passed with zero Android player errors/warnings and zero Editor `CS` warnings/errors. Script compilation, IL2CPP and Gradle packaging completed. See `Verification/Evidence/Review200/WarningScan.json` and `Native.json`.
- LDPlayer: v240 installed as an upgrade, opened Home with the saved level and wallet, and produced no focused Android runtime exception signature. See `Verification/Evidence/Review200/LDPlayerHome.png`.
- APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox240.apk`, SHA-256 `5cef9328be9a7c86e6e1cef4ef3931d9edeb36282547d7b92a813b4fb519687a`.

The first Unity 6 launch attempt exited during process initialization before compilation (`0xC000013A`). A fresh retry compiled and packaged successfully. This review did not submit a payment, run a live ad, or test a physical phone; the changes are Editor-only.
