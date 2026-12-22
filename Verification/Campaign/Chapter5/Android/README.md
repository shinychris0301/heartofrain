# Chapter 5 Android smoke run

Levels 201, 231, 235 and 250 opened through Home, the level preview and Play on the Android 14 LDPlayer test guest. Each began with zero starting boosters and zero tools. Eight Android touchscreen swipes at normal speed changed the board and each used one move. The screenshots are 900 × 1600 framebuffer captures in the guest’s Russian locale.

| Level | Opening | Result on the device |
|---|---|---|
| 201 | Five intact 2×2 reservoirs, 76 active cells, 30 moves and a target of 20 fish. [Home](L201-Home.webp) · [Preview](L201-Preview.webp) · [Board](L201-Opening.webp) | The fourth swipe broke a reservoir into two capsules. Four reservoirs remained and the fish target stayed at 20. [After the break](L201-After.webp) |
| 231 | Twenty-nine blooms, 89 active cells and 23 moves. [Home](L231-Home.webp) · [Preview](L231-Preview.webp) · [Board](L231-Opening.webp) | The first teaching swipe stored one power. The second released it, left a soil socket and reduced the bloom count to 28. [Capture](L231-Capture.webp) · [Release](L231-After.webp) |
| 235 | Thirty-six flat plates, two cameras, 89 active cells and 38 moves. [Home](L235-Home.webp) · [Preview](L235-Preview.webp) · [Board](L235-Opening.webp) | Sliding the opening Rocket left raised nine thorns and left 27 flat plates. The target stayed at 36. [After the Rocket](L235-After.webp) |
| 250 | Both vaults were visible at their different heights, with 84 active cells, five objectives and 22 moves. [Home](L250-Home.webp) · [Preview](L250-Preview.webp) · [Board](L250-Opening.webp) | The first swipe damaged pumpkins and reduced the left vault’s opening lock from five to two. The right vault stayed at nine. [After the swipe](L250-After.webp) |

The development APK used Unity 2022.3.62f3, OpenGLES3, Mono ARMv7 and the Android debug certificate. Its separate package ID was `com.heartoftherain.chapter5review`. The QA probe set only that package’s profile to the preceding completed level before each Home visit. It supplied board observations and gesture coordinates. The operating system delivered the taps and swipes. This exercise covered the opening interactions on one emulator. [Per-turn state, definition hashes and screenshot hashes](DeviceReceipt.json)

The installed APK matched [the local debug build](<E:/HOTR_BuildTemp/Chapter5Android/GoldenHeart-Chapter5-Smoke.apk>) at SHA-256 `cdc00d956a334008490dbb8d5d394dfb6880c6b6018dab558cbf4a3f7b244a1e`. The build workspace retains its Unity and Gradle logs and runtime input hashes. The temporary Gradle export was removed after hashing. Guest 17 was stopped after the run.
