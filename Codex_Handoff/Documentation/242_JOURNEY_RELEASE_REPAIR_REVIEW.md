# 242 Journey release repair

## Cause

The installed v297 app reproduced a blank Journey page. Android logcat recorded a `NullReferenceException` in `JourneyPage.Render` on each frame. `JourneyLayout.Chrome` requested the `TA_Background` cover sprite, but the v297 release snapshot's `JourneyAssets.asset` lacked that ID after concept artwork was excluded from the production snapshot. The renderer then dereferenced a null Sprite in its cover branch.

## Change

The isolated production snapshot `.verification-cache/Live293/Game/Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset` now binds Journey's `TA_Background` to the approved Teams Access R4 sprite (GUID `aad9493a907f5cf5aba91e7fb5831d55`). The v298 build wrapper enforces that Journey and Teams use this exact shared binding. Main Unity source already has a Journey background binding for the in-progress redesign; this release repair does not replace that artwork.

The signed APK is `Release/RuStore/Builds/HeartOfTheRain_DirectLive298.apk`, version `0.9.132` / code `298`. Its SHA-256 is `515f78ec8ca2023398785f43595046bda6646c90cc076d8dabae6eabd9610e2e`. The release signing certificate SHA-256 remains `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`.

## Checks

- Unity 6 `JourneyReview.Validate` passed shared-backdrop, dock, title and scroll-boundary checks in the release snapshot.
- Signed Android build reported zero errors and zero warnings. `aapt` and `apksigner` confirmed package, version and original release certificate.
- Realme in-place upgrade preserved Level 16 and 1,850 coins. Journey opened, Chapter 1 story opened, scroll exposed Chapter 2, and Journey reopened after returning Home.
- Filtered Unity and Android runtime logs were empty during the repaired Journey and Story navigation. Pre-fix v297 logcat captured the repeated `JourneyPage.Render` exception.

Native screenshots and logs: `Verification/Evidence/Release298/`. No live payment or ad was exercised in this targeted navigation check.
