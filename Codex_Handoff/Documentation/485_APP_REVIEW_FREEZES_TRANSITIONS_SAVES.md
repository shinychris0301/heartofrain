# App review: freezes, transitions, saves and performance

30 November 2026. The owner asked for a full review of the app, covering page transitions, malfunctions, freezes and other errors, with optimizations. Five read-only reviews covered:

- Page flow
- The gameplay board
- Saves and the economy
- Ads and online services
- Runtime performance

Each finding was checked against the code before it was changed.

All changes below are uncommitted and sit in the shared working tree. Devices were not tested: the realme and LDPlayer were not connected, and BlueStacks was running the MatchVillains capture.

## Changes in the tree

| Area | Problem | Change | Files |
| --- | --- | --- | --- |
| Save size | Every out-of-moves loss kept its exhausted board, about 16 KB, in `profile.json`. Every applied continue kept another board in its receipt. Measured on real saves: one board is 15–20 KB, while a whole settled attempt without one is 620 B. A player with a few hundred such losses carries megabytes. Each change reads, hashes and parses that file several times on the main thread. Above 16 MB every save fails. | When a profile is written, ended attempts (Won, Lost, Interrupted, Released, Cancelled) drop the continue board. An applied receipt keeps `sha256:<hash>` of its board instead of the board, so idempotent replays still work. Attempts with a pending continue are untouched. Existing large saves shrink at their next write. `Validate` also checks tool-purchase receipts against a set of attempt ids, which is O(n) instead of O(n·m). | `PlayerProfile.cs`, `ProfileRepository.cs` |
| Save lock | `profile.lock` uses `FileShare.None` with no wait. Since builds 387/388, the gameplay worker saves while the main thread may read, so they could collide and show a false save error. | Callers in one process queue on a lock per save directory before taking the file lock. | `ProfileRepository.cs` |
| Empty save | An empty `profile.json` was treated as a future-format save, so the valid backup was never tried and the game could not load. | An empty or unreadable envelope is treated as damage and recovered from the backup. Only `format>1` is refused. | `ProfileRepository.cs` |
| RuStore | A payment refunded or reversed before this device credited it left the order in `OutcomeUnknown`. That blocked every Shop purchase permanently. | The order closes as `RefundReview` with no grant, and the Shop is released. | `DirectPurchaseLedger.cs`, `DirectPurchaseCoordinator.cs` |
| Exit save failure | In the release (local economy) build, a failed End Level save offered only Retry. The board stayed blocked, so a persistent save failure trapped the player. | Close now returns to the board, or to the Out of Moves notice, as the server path already does. The worker commit is atomic, so the attempt is still unsettled. A fault in presenting the saved snapshot can no longer leave `savingExit` set. | `HomeLevelFlow.cs`, `NoMovesController.cs` |
| Cold-start restore | When a saved Out of Moves offer was restored at launch, Home could be hidden before the launch cover saw it. The cover then failed after 30 s and stayed over the running game. | The restore waits, for at most 35 s, until the launch cover has gone. | `ContinueLevelFlow.cs` |
| Teams/Players | A chat, friend or team write that stalled after suspension had no watchdog. The pages stayed busy until restart. | Writes get a 45 s deadline. The transport is cancelled, the durable journal command is kept, and the pane shows commit-unknown, so the existing recovery resends it. | `SocialPageSession82.cs` |
| Orb swap | Swapping an Orb with an Egg, Knight or Chapter 2 Coin passed color 0, the reserved Lantern ID. The Orb and the move were spent and nothing cleared. | A partner without a tile color now picks a color the same way a tapped Orb does. Gem and Volt partners keep their color. | `BoardModel.cs` |
| Tools on Chapter 3 obstacles | A Hammer on a Locker after its jewel goal, or on an emptied Coil, was spent with no effect. | The power-damage rule now also applies to tools: "No affected pieces" is shown and the tool is kept. | `BoosterRulesPure.cs` |
| Tool turn state | Tools skipped part of `BeginTurn`'s reset. Coins a Safe revealed on the last move refused the Hammer. Stale floor carriers could spread floor in the tool cascade. | The same-turn protections clear before the tool is checked. The cabinet hit count and floor carriers reset at commit. | `BoosterRulesPure.cs` |
| Playback fault | An exception while building a move's playback escaped `Update` after the model had moved, leaving stale steps queued. | It goes through `FailTurnPresentation`, which resyncs the screen and releases input. | `GameplayScreen.cs` |
| Performance | The interstitial host read Android reachability every frame while an ad was loaded. The hidden Teams page ran its `LateUpdate` every frame. The Out of Moves offer re-read the save twice a second. | The default reachability check is sampled once per second; injected checks are unchanged. Teams `LateUpdate` returns when hidden. The wallet poll runs every 1 s. | `InterstitialAds129.cs`, `OnlineTeamsPage82.cs`, `NoMovesController.cs` |

New regression cases:

- `ProfileTransactionVerification` covers ended-attempt compaction, empty-primary recovery and the absence of rewrites on read.
- `DirectPurchase132Verification` covers the uncredited refund releasing the Shop.
- `TeamsChatHelp110Verification` covers the write watchdog.

## Final verification (after the approved changes)

All 35 suites in `.runtime/TransitionReview/ClaudeApproved-20261130` passed in 18.4 minutes, with no timeouts.

| Suite | Result |
| --- | --- |
| `NoMovesTransactions` | 3,673 checks, 301 boards, 4 reshuffled continues, no errors |
| `ProfileTransactions` | 13,609 checks, including compaction, empty-save recovery and the new timer rule |
| `TeamsChatHelp` | 76,004 checks, including the write watchdog |
| `RewardedLifecycle` | 762 checks |
| `DirectPurchase` | 268 checks, including the uncredited refund |
| `RainCup` | 8,840 checks |
| `Wellworks` | 5,355 checks |
| `AppPlay` | Passed |
| `General` | Passed |

The earlier runs below are kept for the record.

## Verification during the review

- **Baseline:** before any change, all 35 suites in `.runtime/TransitionReview/ClaudeBaseline-20261130` passed, with no timeouts.
- **After the changes:** `ClaudeAfterFixes-20261130` passed 30 suites. Among them:
  - `DirectPurchase` passed 268 checks, including the refund case.
  - `AppPlay`, `General`, `ShopOpen`, `RewardedContinuePlay`, `Tutorial`, `BoosterOffer` and `ToolWallet` passed.
  - `ProfileTransactions` passed both new save cases. Its only failure is described below.
- **The five failures in that run:**
  - `ProfileTransactions`, `NoMovesTransactions`, `RainCup` and `Wellworks` each failed on a change that was then reverted (below), which returns that code to the baseline.
  - `JourneyGallery` failed on a compile error in the concurrent Chapter 3 Rain Coil work (`M46AtlasBank.cs` → `RainCoilArtwork`).
- **Not rerun after the reverts:** `ProfileTransactions`, `NoMovesTransactions`, `RainCup`, `Wellworks`, `JourneyGallery`, `RussianLocale`, `TeamsInvites`, `TeamsParity`, `RankingsParity` and `TeamsChatHelp`. That includes the new watchdog case. Two reruns failed:
  - The first hit `ChapterThreeEffectReview.cs` → `CaptureRainCoil`.
  - The second crashed when another tool started `ChapterTwoDraftVerification.Verify` on the same project during the run.
  - **Run the 35 suites once the Chapter 3 work compiles.**
- **Backend:** all 80 modules ran under the loopback guard: 1,162 tests, 0 failures, 1 skipped (root-only worker proof) and 1 error. The error is `test_staging_upgrade110.test_02`, which raises `staging_upgrade_interrupted` only in the full run. Both staging-upgrade modules pass on their own (24 tests), so the error depends on test order or shared state.

## Owner-approved changes (30 November 2026)

The owner approved the recommendations. These replace three rules that tests had recorded.

| Decision | Change | Files and test |
| --- | --- | --- |
| Life timer after a device clock correction | A due time more than one 30-minute period ahead is reset to one period from now. Smaller corrections leave the timer unchanged. This replaces "A clock that moved backwards stalls the timer without rewriting it". Daily Gift and the Prize Wheel keep their current rule. | `PlayerProfile.cs` (`RegenerateLives`, `CreditLives`). `ProfileTransactionVerification` checks both a small and a large correction. |
| Continue onto a board with no legal move | `ApplyContinue` runs the ordinary deterministic reshuffle when the exhausted board has no legal swap and no power. A board that already has a move keeps its exact pieces and RNG. The receipt's `afterCheckpoint` is computed the same way, so the receipt and the live board still match. A server replay needs a worker rebuilt from this tree. | `BoardContinuation.cs`. `NoMovesVerification` requires an identical board when a move existed. Otherwise it requires the same piece ids, positions, families and goals, plus a legal swap. It counts these as `reshuffledContinues`: 4 of the 301 fixture boards. |
| Rain Cup and Wellworks opening over another page | After the first design load, the page opens unless the player has since opened Settings, Shop, the Prize Wheel or Profile. Rain Cup and Wellworks do not close those pages. They still replace the automatic Daily Gift. | `RainCupPage.cs` (`PlayerOpenedOtherPage`), `WellworksPage.cs` |

Also from the recommendations:

| Area | Change | Files |
| --- | --- | --- |
| Rewarded ads | A save or inbox fault before a local rewarded ad now reports `AdsRewardSaveFailed` instead of returning silently to Watch. An ad the SDK reports as Shown but that never takes focus is released after 300 s, so a lost dismissal can no longer leave the Shop or the continue offer busy. That is longer than any observed 60–170 s carousel and the 240 s retention the test requires. | `RewardedShop85.cs`. The `RewardedAdsFlow85Verification` check `LongLocalPresentation` releases at 300 s. |
| Server mode (not in the RuStore build) | A faulted board that cannot be checkpointed goes to the fault exit (save dialog, then `SettleLoss`) instead of throwing with input blocked. A failed checkpoint in `PlayerActionCompleted` is skipped. Server exit and fault paths present an interactive Home before queuing the preview, so a busy server can no longer leave a blank screen. | `HomeServerLevelFlow.cs` |

## Found and not changed

**Gameplay:**

- "No legal moves" after a failed reshuffle charges a life. The code treats this as an intended loss, but it is more likely on dense Chapter 3 boards.

**Ads and online:**

- VK sign-in waits have no deadline while they hold the server session. This applies only if VK ships.
- Two save errors at once overwrite the first retry callback (suspected).

**Save growth:**

- `attempts` (620 B each) and `lifeCredits` are never pruned. Attempt ids are idempotency keys, so compacting them needs a decision.

**Performance (estimates; profile on the RMX3938).** These need asset or presentation work that should be profiled on the phone, so they were not changed under the approval:

- Celebration availability loads the art. It needs a small availability record separate from the art.
- Profile art also draws the Home avatar.
- Teams art is shared with Leaderboard.
- Some pages animate while idle, so they cannot take an idle frame-rate cap.
- A refresh with fewer reads needs each recovery step to return its snapshot.

The findings:

- One `Refresh` reads the profile about five times.
- Every refresh rebuilds Home.
- Page art is never released: Profile about 42 MB, the celebration asset loaded by Journey at least 30 MB, Teams about 23 MB, Account 14 MB.
- Pages other than Home and the board render at 60 fps while idle.
- Some HUD and fade values are written every frame.
- `SafeCounter280` and `Soil443` allocate small amounts every frame.

## Notes for the workstream

- The edited files overlap with your work in `HomeLevelFlow.cs`, `NoMovesController.cs`, `BoardModel.cs` and `GameplayScreen.cs`. Each change is small and commented in place.
- An idle adb server was started on port 5037 during the device check and is still running. It holds no devices.
- The Unity runner refuses to start while `Temp/UnityLockfile` exists. A batch run that fails to compile leaves a stale lock, and two of those were cleared during this review. Your Chapter 2 draft verification also started Unity while another run held the lock.
