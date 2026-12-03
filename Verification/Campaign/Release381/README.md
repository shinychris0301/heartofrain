# Golden Heart 0.9.192 handset verification

Signed build 381 passed package, signature, and 16 KB alignment checks. Unity reported zero errors and zero warnings. The Android build and signing output stayed on E:. [Build receipt](Build.json)

- The realme Note 60x (RMX3938, Android 16) upgraded from build 375. Both save files matched their pre-update backups byte for byte before the first launch. [Upgrade receipt](Physical/Upgrade.json)
- The pre-level Rocket selected and deselected with its stock intact. Play started Level 101 with all starting boosters deselected. Both new button cues are present as distinct audio clips in the signed APK. The Unity audio test passed. Phone speaker playback remains unverified. [Booster selected](Physical/BoosterSelected.webp) · [Booster deselected](Physical/BoosterDeselected.webp) · [Unity audio check](../../Evidence/GameplayFeedback20261130/PreLevelAudio.json)
- Normal touch input cleared Levels 101 and 102 in 15 and 6 moves. Each level awarded 50 coins and one star. The clear used zero boosters or tools. The realme finished at Home on Level 103 with no attempt open. [Level 101 receipt](Physical/Level101.json) · [Level 102 receipt](Physical/Level102.json) · [Home](Physical/HomeAfter102.webp)
- Level 101 exercised both Seekers and multiple combinations, including Rocket + Bomb. The Golden Seeker's wing remained visible past the right edge of the board. The combo resolved and the board accepted further input. The exact half-duration windup was measured in Unity. [Seeker flight](Physical/GoldenSeekerFlight.webp) · [Combo release](Physical/RocketBombCombo.webp) · [Unity timing](../../Evidence/GameplayFeedback20261130/ComboTiming.json)
- Dariya's crystal, palm glow, wave, and star field rendered after Level 102. The live interstitial appeared afterward and closed back to Home. The app process recorded zero Unity or AndroidRuntime error lines during this check. [Victory capture](Physical/DariyaCelebration.webp)

The signed APK also passed an LDPlayer smoke test with a regular Rain Seeker creation and activation. [LDPlayer receipt](../../Evidence/GameplayFeedback20261130/AndroidLDPlayer381/Smoke381.json)
