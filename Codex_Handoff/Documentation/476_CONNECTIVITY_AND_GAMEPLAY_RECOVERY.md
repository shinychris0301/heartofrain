# Connectivity and gameplay recovery

Interstitials are eligible after the victory celebration on first clears of Levels 2, 4, 6, and every second level thereafter. The ad service skips the slot if the device is offline, if capacity is unavailable, or if the SDK fails to load or display an ad. If the connection drops during preload, the pending request is discarded and a late result is ignored. The post-win handoff still completes.

An offline cold launch shows a localized notice to enable Wi-Fi or mobile data and restart for online features. Play offline opens the normal Home or tutorial route.

Gameplay could hold the board still while a new effect texture loaded. Level preparation now loads the 40 break frames for the four active tile colors before accepting input. The background and foreground dependency scans also resolve the crate, egg, emerald, Spirit Box, and Safe effects before their animations. If an asset request fails or stalls for eight seconds of active play, or a pending turn encounters a render exception, the fault is logged and the existing recovery flow offers a retry without a life charge. A missing camera callback can no longer keep an accepted swap waiting indefinitely.

Dense obstacle animations count each damage family once per wave sample. Connected grass reuses uploaded meshes while cell appearances stay identical. A failed celebration handoff removes its input shield and restores Home controls without settling the win again.

## Verification

Unity passed the ad policy and offline paths, launch and localization, missing camera and asset load cases, active-turn render recovery, artwork and dependency coverage, and regular gameplay smoke tests. [Ad policy](../../Verification/Evidence/GoldenHeart/Review476/Interstitial/Interstitial129.json) · [Offline launch](../../Verification/Evidence/GoldenHeart/Review476/Launch/Native_Review.json) · [Gameplay recovery](../../Verification/Evidence/GoldenHeart/Review476/ResourceRecovery/Native/ResourcePreparation93.json) · [Camera lifecycle](../../Verification/Evidence/GoldenHeart/Review476/Gameplay/Native/StartupLifecycle79.json) · [Home handoff](../../Verification/Evidence/GoldenHeart/Review476/HomeHandoff/M68_Play_Smoke.json)

The signed Campaign Test APK passed all 50 openings on the separate LDPlayer instance. It verified 43 ordinary swaps, two authored power activations, and five guided openings with zero reported runtime errors or exceptions. The ordinary startup, tutorial, navigation, and touch smoke also passed. These runs used the local QA package. Unity verifies the disconnected launch and interstitial behavior, and physical-device reproduction and commercial fill remain pending. [Android campaign](../../Verification/Evidence/GoldenHeart/Review476/LDPlayer/CampaignChecks.json) · [Android navigation](../../Verification/Evidence/GoldenHeart/Review476/LDPlayer/FrontendChecks.json) · [Signed build receipt](../../Verification/Evidence/GoldenHeart/Review470/BuildGameplayRecovery476/BuildReceipt.json)

The separate Android offline-launch capture stopped when changing network settings disconnected its ADB transport. The emulator's original airplane mode and Wi-Fi settings were restored through Quick Settings.
