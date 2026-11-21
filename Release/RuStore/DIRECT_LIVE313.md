# RuStore update candidate 0.9.146 (313)

Upload `Builds/HeartOfTheRain_DirectLive313.apk` for `com.heartoftherain.game`. This is the signed, non-development production-channel update to the approved v312 snapshot. Its Android version name is `0.9.146` and version code is `313`.

| Field | Verified value |
| --- | --- |
| APK SHA-256 | `188e8af7b41092ede2561c81b9471642746ee7d0792a6e1b8bfb232459b18349` |
| Release certificate SHA-256 | `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` |
| Size | 331,952,400 bytes |
| Unity receipt | 0 errors, 0 warnings; `sandbox:false`, `development:false`, `purchasesEnabled:true`, custom signing |

The build uses the same reviewed runtime and artwork as v312: the Chapter 2 chamber becomes the Home background after Chapter 1 completion, and Level 51 opens the localized chapter-complete/new-version notice. The main project's expanded Chapter 2 verification was included in the release snapshot and passed 77/77 native Unity 6 checks. The app still contains 50 playable levels; the owner will provide designs for Levels 51–100. This APK does **not** make Level 51 playable.

The signing wrapper verified the original protected release key, built on E:, checked the package/version metadata, compared the APK hash with Unity's receipt, and verified the APK certificate. `Verification/Evidence/Release313/Native.json` and `Frontier.json` contain the build and native-check results. LDPlayer accepted an in-place install over v312; the app launched to Home with its existing Level 8, 7/50, 300-coin profile intact and no filtered Unity/AndroidRuntime error. The Home capture is `Verification/Evidence/Release313/LDPlayerHome.png`. The emulator's previously open reference app was returned to the foreground after the check.

No payment or ad transaction was initiated in this release check. A physical-phone update, natural Level 50 completion, and RuStore Console acceptance of code 313 remain unverified. Confirm the highest version code already accepted in Console before uploading; if it is 313 or higher, increase the code and rebuild.
