# Review 143 — RuStore credit, icon, Home rewards, and gameplay I/O

Icon follow-up: the R6 square and separate adaptive layers supersede the icon described below. See [Review 144](144_DEVICE_ICON_R6_REVIEW.md). Payment, rewards, and gameplay I/O findings in this document are unchanged.

## Payment incident and recovery

The reported product was `hotr_coins_1000`. The owner saw a normal RuStore payment sheet without the “Тестовая покупка” marker. Treat this as a possible live charge, independent of the card used; do not run another checkout to diagnose it.

The direct-pay intent in the installed review build expected a sandbox receipt, while RuStore returned a live receipt. Strict `sandbox` equality rejected its completed purchase. The direct path also required `orderId` and `developerPayload`, although RuStore may omit either. The server-verified path retains its original strict matching. Direct recovery now requires the exact product, quantity, price, invoice/purchase identity and at least one exact intent proof, rejects contradictory fields, and records the observed provider environment. `CONFIRMED` grants atomically to the local profile before acknowledgement; reopening Shop reconciles the pending intent before catalog refresh. The Shop wallet refreshes immediately after the durable grant, without waiting for the provider acknowledgement.

On the connected realme, the wallet changed from **1,250 to 2,250** after installing v147 and opening Shop, without another payment. The modal reported “Purchase confirmed”; after another app restart and updates through v149 the wallet remained **2,250**, with no duplicate grant. `DirectPurchase132Verification` passed 167 Editor checks, including live-receipt recovery, nullable provider fields, acknowledgement retry and duplicate protection. This confirms recovery for the reported transaction; it is not evidence that all 12 Console products have been charged and delivered on a device.

## Icon and Home pages

The supplied 512×512 PNG replaced `App_Icon_R1.png` while preserving its Unity `.meta` GUID and icon binding. SHA-256: `E27B5DC385ADA6C049956DACE951FE70ECA8D4E6A68283780E4B9F15A3F97E5D`.

The direct-wallet build had compiled out local Daily Gift, Rain Cup and Wellworks services. They now use the existing provisional local practice services and show their approved pages. Android v148 captures show Home badges as Ready, the Daily Gift claim panel, Rain Cup practice panel, and Wellworks milestones. Rain Cup first-clear point recording was also included in direct builds after a review found that `ProfileService.Win` still had a development-only guard.

## Rewarded video

The direct-wallet build also explicitly hid the Home Video shortcut and blocked the Shop ad action. The Shop and Home now use the configured Yandex placement in direct-wallet mode. Local reward accounting is an atomic profile grant of 400 coins on the SDK `OnRewarded` callback, with a three-claim local-day cap and 600-second cooldown. A duplicate callback ID cannot grant twice. The 12-check Editor policy test passes. This local policy is client reported and device-clock based; it is **not** production anti-fraud or a substitute for a server-authoritative reward service.

The first three real-device videos loaded and played but returned without `OnRewarded`, so no coins were credited. The vendor facade queues dismissal and reward on separate dispatches; releasing the ad on dismissal cleared a queued reward listener. Candidate v151 retains that listener for one second after dismissal. On the realme, a full fourth video then raised the wallet from **2,250 to 2,650** and the Shop displayed a **9:59** cooldown. This is direct Android evidence of one reward delivery. The three-per-day limit, duplicate callback protection and reset are Editor-tested; they have not yet been exhausted on-device.

## Final Android build

The diagnostic trace used to isolate the queued ad callback was removed. The signed v152 APK (`C:/HOTR_Direct140/DirectSandbox04/Game/Builds/HeartOfTheRain_DirectSandbox152.apk`, SHA-256 `37E08F187123F0246AFAA5876F9C985B7C70C10DA76C1EA4BD6F38833C103D7B`) installed over the test app without clearing data. Its physical-device Home capture (`Verification/Evidence/Review143/Final152Home.png`) retains **2,650** coins, the three event shortcuts marked Ready, and the Video shortcut in cooldown. Neither the prior purchase nor the ad reward credited again on this update. The APK adaptive icon references `hotr_icon_original99`; the extracted drawable (`Verification/Evidence/Review143/ApkIcon/res/NG.png`) was visually checked against the supplied icon.

The direct Shop host now starts pending-purchase recovery on Home initialization before any catalog request. Normal starts with no pending intent do not invoke purchase recovery. This entry point was compiled in v152; a second paid pending transaction was deliberately not created for a device test.

## Gameplay I/O audit

In the direct-wallet build, `HomeServerLevelFlow.Server` is null, so `ObserveServerActions` does not attach per-turn HTTP submission. `ContinueLevelFlow.ConsumeContinueCheckpoint` returns before disk access on ordinary turns; its one-time read/write is limited to a restored Continue purchase. Model swap/cascade code does not call the profile repository. Profile commits remain at attempt reservation/start/settlement, tool purchase/use and reward grants. `PlayerProfileHost.Update` exits while Home is hidden and does not poll reward badges during gameplay. The server-mode path still records accepted actions remotely and has not been performance profiled in this review. No per-move backend call or profile save was identified in the tested direct build, so this review makes no speculative removal from gameplay semantics.

## Release limits

The built APK is a **signed, non-debug review/sandbox candidate**, not a production launch approval. The live payment recovery depends on the same device's durable intent and local profile. The local event and ad rewards are provisional and not account-portable. The release should use a server-authoritative wallet and verified ad completion before exposing these as secure cross-device economies. Preserve the owner-approved first-moderation APK and Console submission.
