# Golden Heart 0.9.222 (411) RuStore update

The four screen updates were present in Unity but absent from build 410’s frozen signing inputs. Build 411 explicitly stages the reviewed frontend registries and runtime files over signed build 410. The release preflight now requires the frontend input set. Shop reuses the pre-level starter registry, so staging that registry also updates the starter booster portraits in Shop offers. [Reviewed frontend changes](../../Evidence/GameplayArtSync20261205/README.md) · [Approved source hashes](FrontendInputPins.json) · [Release staging audit](ChangedStagedInputs.json)

## What changed on screen

- **Pre-level and retry** use the gameplay Sun Rocket, Star Dynamite, Rainbow Swirl, and Golden Seeker artworks. [Native pre-level capture](Native/PreLevel.png)
- **Shop** uses the shared starter and toolbar artworks in the offers and offer detail. [Native Shop capture](Native/Shop.png) · [Offer detail](Native/ShopOffer.png)
- **Opening tutorial** uses the live board surface, piece mask, selection treatment and current gameplay pieces. Its Rocket lesson shows the updated Water Drop fragments. [Native Rocket lesson](Native/TutorialRocket.png)
- **Loading after Play** uses the revised composition, current tile and power-up artwork, and Rain Seeker and Rainbow Orb diagrams. Retry and Back share the recovery panel. [Native loading captures](Native/LoadingTip1.png) · [Second loading example](Native/LoadingTip3.png)

## Native Unity verification

Unity 2022.3.62f3 passed 6,428 checks across 150 layout, language, and loading or recovery scenarios. The connected flow exercised accepting Play, handing off the initialized board, rejecting an invalid starting grant, Retry, and Back. The first-start suite passed all 28 checks. [Loading and connected flow](Native/LoadingChecks.json) · [First-start results](Native/TutorialChecks.json)

The related reward artwork from the same frontend revision is included. The native reward suite passed 4,518 checks. [Reward layout and interaction results](Native/RewardChecks.json)

## Signed package verification

The production-signed arm64 APK uses the same package name and certificate as build 410. It passed the Android manifest, 16 KB ZIP alignment and arm64 load-segment checks. Unity reported zero build warnings and errors, and the temporary Gradle export was removed after verification. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.222_411.apk) · [Build receipt](Build.json) · [Android platform audit](Platform.json)

The signed APK contains the updated serialized bindings for all four requested surfaces. The code audit found 65 changed members in the nine approved frontend types. The package check matched 250 level payloads, the board catalog, and 16 graded and control texture objects byte for byte against build 410. [Serialized bindings and texture audit](PackagedFrontendBindings.json) · [Compiled code audit](FrontendManagedFingerprint.json) · [Level catalog audit](ChangedStagedInputs.json)

## Installed Android verification

The same signed APK upgraded one dedicated LDPlayer instance in place from build 410. Both save files and PlayerPrefs matched before launch. The run opened pre-level, the Shop and an offer preview, the Match tutorial, and the level-play loader. The tutorial accepted a touchscreen swipe, and the loader handed off to level 151. The gameplay and Shop preview used the new artwork. The monitored logs recorded no managed exceptions, native crashes, rendering errors or ANRs. The guest save files and preferences were restored after testing. [Upgrade receipt](Android/Upgrade.json) · [Screen checks and screenshot hashes](Android/FrontendScreens.json) · [Restored guest state](Android/RestoredAll.json)

Direct Android captures show the four changes. [Pre-level](Android/PreLevel.png) · [Shop](Android/Shop.png) · [Tutorial](Android/Tutorial.png) · [Loading](Android/Loading.png) · [Build 410 and 411 comparison](Android/AndroidScreenComparison.webp)

## Local RuStore bundle

The verified local archive contains the signed APK, Russian release notes, checksums, and six screenshots from the installed Android build. The six captures retain their original pixels. [RuStore upload bundle](../../../Release/RuStore/Upload/0.9.222-411.zip) · [Bundle receipt](LocalRuStorePacket.json)
