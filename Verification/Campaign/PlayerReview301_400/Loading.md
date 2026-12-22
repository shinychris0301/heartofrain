# Level 301 loading and recovery

The original Home → Play flow could show **Unable to load** while the board was still being built. Its 15-second deadline measured the entire launch. The corrected flow gives a stalled launch 15 foreground seconds and renews that budget when an asset request advances or a batch of sprites, renderers or mesh geometry finishes. A required-resource error takes the failure path immediately.

| Native Unity case | Player-visible outcome |
|---|---|
| Original deadline, slowed frame delivery | Level 301 showed Retry loading. The board had 294 renderers and was still creating board objects 0.81 seconds before cancellation. The file-backed reservation changed from Reserved to Cancelled after 15.20 seconds. |
| Corrected deadline, same frame delay | Level 301 opened in 22.69 seconds. The fixture counted 27 productive frames, 50 textures, 50 sprites and 450 renderers. The attempt reached Started. |
| Preparation deliberately stopped | The reservation remained open through 4.01 background seconds and cancelled after 15.08 foreground seconds. The Retry loading button then opened level 301 with a fresh attempt. |
| Required effect deliberately missing | The missing texture produced one explicit resource error. The screen offered recovery in 0.49 seconds. |

All three cancelled reservations preserved the player's lives, starting boosters and tool inventory. The regression uses the live Home, pre-level and gameplay components with an isolated file-backed profile in Unity 2022.3.62f3. It delays each observed loading frame by 730 ms while the real board prepares, and uses the runtime pause handler for the background interval. [Native measurements](LoadingEvidence.json) · [Verification entry point](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterSevenLaunchProgressReview.cs)

The ordinary Android level 301 run encountered two loading retries with the original deadline. On the corrected build, a fresh process opened the level from Home with one Play tap. The QA fixture slowed 21 preparation frames on the single LDPlayer guest. Preparation lasted 20.92 seconds, with observed progress rising from 62 at 14.66 seconds to 63 at 15.62 seconds and reaching 92 at completion. The board accepted the first touchscreen swipe, changed its fingerprint and went from 30 moves to 29. No Retry appeared in the corrected run. [Original retry screen](Loading/Android/Original-RetryLoading.webp) · [Level preview](Loading/Android/Preview.webp) · [Preparation](Loading/Android/Preparing.webp) · [Opening](Loading/Android/Opening.webp) · [After one move](Loading/Android/AfterMove.webp) · [Android timing, gestures and hashes](Loading/Android/Result.json)
