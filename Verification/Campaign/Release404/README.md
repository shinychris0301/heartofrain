# Gameplay visual verification

Golden Heart 0.9.215 (404) includes the gold board border and the updated board, regular tiles, tile fragments, power-ups and in-level tools. The Shop and Prize Wheel share the live gameplay tool sprites. The two current pre-level Seeker and Swirl entries point to the refreshed artwork. [Gameplay frames](GameplayFrames.webp)

## Native Unity

Unity 2022.3.62f3 passed 20 power-up cases, all four in-level tool checks, six Rainbow Swirl impact timing cases and two Swirl visual checks. Direct3D 11 captures covered the four tools and all five power-up designs, including their effects and tile fragments. The Rainbow Swirl shader clock advanced during playback. [Power cases](PowerAnimationNative.json) · [Tile import and size](TileRefreshNative.json) · [Swirl timing](RainbowSwirlLevel101.json)

Levels 1–150 passed opening and first-action checks. Tests on Levels 1–100 also restored the checkpoints after those actions, and the free tool checks covered Hammer on 12, Ram on 17, Axe on 22 and Atlas on 29. Native Unity cleared all 300 recorded routes across Levels 151–250 and checked older Snap Bloom saves. [Campaign evidence](UnityRouteSummary.json)

## Signed Android package

The signed ARM64 release uses the same certificate as build 403 and passed 16 KiB alignment. The successful Unity run reported zero errors and warnings. The package audit verified all 250 level payloads against build 403 and found all 36 refreshed textures. Earlier attempts exhausted disk space during native output and Gradle packaging. The final build completed after reversible compression of generated E: caches. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.215_404.apk) · [Build receipt](Build.json) · [Package audit](PackagedGameplayDesign.json)

One LDPlayer guest upgraded directly from build 403 with byte-identical primary and backup saves before first launch. On Level 102, Rocket advanced the move count from 23 to 22 and reduced the crate target from 52 to 46. Atlas shuffled the board, used one tool and kept 22 moves. The next swipe played the Heart fragments, created a Rain Seeker and settled at 21 moves and 40 crates. The test recorded zero missing-resource errors, shader errors, Unity exceptions, ANRs or crashes. The emulator reported certificate-trust errors outside the local gameplay checks. [Android opening](AndroidOpening.webp) · [Android effects](AndroidEffects.webp) · [Android smoke receipt](AndroidSmoke.json)

## Retirement scope

The build excludes 25 superseded textures and their Unity metadata. Unity found no remaining dependency on those files from the live board, HUD, pre-level panel or Shop. After the Android smoke test passed, the same 25 textures and 25 metadata files were removed from the project, reclaiming 10,267,676 source bytes. The Unity dependency check and release source preflight passed again after removal. The remaining older textures include in-use inventory artwork, fallback power-up and effect atlases, and the textures that resumed legacy boards still load. [Source removal receipt](SourceRetirement.json)
