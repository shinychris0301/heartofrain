# Release review: purchases, rankings, teams and saving (22 November 2026)

This review played the installed RuStore build `0.9.171` (code `357`) on the realme Note 60x. It used real touches and the live staging server. It covers what a player sees before the next RuStore release.

## Purchases

The RuStore payment sheet showed **Test purchase** for the signed-in tester account. Payments used the official Sandbox Bank, so no real card was charged.

| Check | Result |
| --- | --- |
| 1,000 coins, 99 ₽ | Paid. Coins went from 950 to 1,950. The offer showed "Purchase confirmed". |
| Rainy Day Bundle, 199 ₽ | Paid. Coins rose by exactly 3,500 and every booster and tool by exactly 2. The offer then showed "Daily limit reached". |
| 5,000 coins, 299 ₽, bank returns an error | RuStore showed "Payment failed". **Check purchase status** in the game resolved to "Purchase not completed" and restored Buy. The coin balance did not change. |
| Sheet cancelled with no bank app installed | The offer kept "A purchase needs checking". The check restored Buy without a charge or grant. |
| Force-stop and relaunch | Coins and all inventory counts were unchanged. |

**Bug fixed: prices never retry after a failed startup check.** The game reads RuStore prices once at launch. On this phone that first read failed after each cold start, while RuStore was still binding. The Shop offer then showed "Checking RuStore prices…" until the player tapped Try again. The Play On coin shop has no Try again, so every pack stayed **Unavailable** ("Sign in to RuStore") until the app restarted, even though RuStore was signed in. Opening a checkout surface now retries when no price was loaded, at most every 10 seconds. A loaded catalog is still not re-read on tab switches. Unity: `DirectPurchase132Verification` passed 261 checks, including five new retry checks.

## Rankings, friends and teams

| Endpoint group (staging, from this PC) | Median | Max |
| --- | ---: | ---: |
| Player, team and friend rankings, friends, teams list, team view, region, wallet | 126–139 ms | 162 ms |
| Friend request and accept, team create, join and leave | 138–198 ms | 198 ms |
| Friend search | 478 ms | 478 ms |
| Guest sign-in (challenge plus guest) | 280–430 ms + 150 ms | 710 ms |

Disposable guests completed friend request and accept, friend search, team creation, a second member joining, a two-member team view, team standings, and both members leaving. All responses were HTTP 200. The temporary team closed when its last member left.

**Bug fixed: the Rankings "…" menu did not open.** Its tap area sat partly under the scroll viewport, so a tap on the icon reached the viewport. That menu holds the only "Show my ranking" control. Without it, every Players, Teams and friend-search list stays empty. On the phone the menu opened only from a few pixels above the icon. The tap area now sits in the overlay layer, above the viewport. `Social82Verification` now raycasts the visible icon, and the project compiles. That suite needs the local backend fixture and was not run here.

**Open: everyone ranks with 0.** Ranking and team scores come only from server-verified clears (`players.completed`). The release build plays levels locally (`LocalEconomyMode`) and never reports a clear. After opting in, this profile showed rank 1 with score 0 despite 50 cleared levels. Every release player is tied at 0. Fixing this needs a decision on how local clears reach the server.

**Open: team details show "—".** Team score and weekly helps are hard-coded placeholders in `TeamsAccessLayout109`, although team standings compute team scores.

## Saving

Progress and purchases survived three cold restarts. The profile writes atomically with a backup. The repeated SELinux `link` denials on `profile.json` come from .NET `File.Replace` on Android FUSE storage. The library falls back to a copy, and no load error appeared.

**Open, release risk: Save Progress claims server storage.** Settings → Save Progress says "Your guest progress is stored by this server" and "Progress confirmed by server". In the release build, progress, coins, inventory and purchases live only in the local `profile.json`. The confirmation time stayed at the install time after 48 levels and two purchases. A lost or reset phone loses everything, despite the text. Either upload the local profile or change the copy in all five languages.

## Other checks

- An offline cold launch shows "No internet connection" with **Play offline**. Home keeps all progress offline. Rankings and Teams show "unavailable, please try again".
  - **Minor:** Try again cannot recover after the network returns. A restart is required, as the launch notice says.
- Help & Support shows three FAQ answers and Contact Support. Terms of Service opens in the browser. The Support, Terms and Privacy pages return HTTP 200 in Russian.
- **Bug fixed: Back on "Chapter complete" left the game.** On Home, Android Back on the "Chapter complete / A new version will be released soon" notice closed it and also sent the app to the launcher. Home now ignores that press while the notice is open. The fix compiled in Unity 2022.3.62f3 but has not been verified on a device.
- Backend: 19 focused modules passed 320 tests (identity, wallet, commerce, friends, records, rankings, teams).

## Before release

- The hosted server reports `mode: staging, productionEnabled: false`.
- The next APK needs a version code above 357 and above the Console's highest accepted code.
- The three fixes above are in the main Unity tree and the release build project (`GoldenHeartFullQA371`) does not have them yet; they reach players only in an APK built from that project after it is synced.
- The probe left four zero-score guest players on staging. Two of them opted into rankings.

## Phone retest of the fixes

The owner approved a test build. `.runtime/PlayerFixes357T/BuildPlayerFixes357T.py` reruns the exact 357 overlay. That overlay matched all 141 recorded 357 inputs. The build added only the four fixed runtime files.

The result is `E:\HOTR_BuildTemp\PlayerFixes357T\GoldenHeart_0.9.171_357_PlayerFixesTest.apk` (code 357, SHA-256 `965748ee…967d`). It carries the release certificate, 0 build errors and 0 warnings, and passed the 16 KB alignment check. The shared build project was restored afterwards. This APK is for testing only and is not a release candidate.

Installed in place on the realme with the profile kept (Level 51, 5,450 coins, purchases):

| Fix | Result on the phone |
| --- | --- |
| Price retry | After a cold start, the Shop showed RuStore-quoted prices ("99.00 руб."). The 1,000-coin offer opened directly to Buy, without "Checking RuStore prices…". The Play On coin shop could not be reached, because every level is cleared. Unity covers its retry. |
| Rankings "…" | A tap on the icon itself opened Ranking privacy. Show and Hide both worked. The profile was set back to hidden. |
| Back on the frontier notice | Back closed only the notice, and the game stayed on Home. Back on Home without the notice still leaves for the launcher. |

## Release candidate 358 (owner-approved changes)

The owner approved the two recommendations:

- **Hide ranking scores in local-economy builds.** `SocialScores.Deferred` is set from `PlayerProfileHost.LocalEconomyMode`.
  - Players and Teams show "Rankings will open in a future update" in all five languages, without the zero-score list or the place bar.
  - Friends, search and profile views omit the cleared-level counts.
  - Server-economy builds are unchanged.
- **Truthful save copy.** `AccountStatus.deviceProgress` replaces "Progress confirmed by server" with "Progress saved on this device". The account explanation now says progress, coins and purchases are saved only on this device and not copied to the server.

Switching the hosted service to production was left to the owner and not changed. It still reports staging.

`.runtime/Release358/BuildRelease358.py` reruns the verified 357 overlay with 12 fixed runtime files. It built `Release/RuStore/Builds/GoldenHeart_0.9.171_358.apk`:

- Version 0.9.171, code 358.
- SHA-256 `60f90a34112d17e06a89485d46c4d6dc132f5c5f64dc4cf990cfa695f6d3d0e6`.
- Release certificate, 0 build errors and 0 warnings, 16 KB alignment.
- Receipts in `Verification/Evidence/RuStoreFull358`.
- The shared build project was restored afterwards.
- Unity 2022.3.62f3 compiled the tree, and `DirectPurchase132Verification` passed 261 checks.

**On the realme, installed in place over code 357** (installed hash matches):

- **Profile:** kept Level 51, 5,450 coins and purchases.
- **Shop:** showed RuStore prices after a cold start.
- **Rankings:** the "Rankings will open" notice appeared in English and Russian. Friends was unchanged.
- **Save Progress:** Settings and the account window showed the device-save text, which fit in both languages.
- **Chapter complete notice:** Back kept the game open.
- **Sandbox purchase:** a Test Bank purchase of 1,000 coins showed "Purchase confirmed", raised coins from 5,450 to 6,450, and survived a forced restart.
- **Logcat:** no crash, ANR or Unity exception.
- **Language:** the phone was returned to English.

Before upload, confirm that RuStore Console's highest accepted version code is below 358. No package was uploaded.

## Changed files

- `Unity/Assets/HeartOfTheRain/App/RuStore/Runtime/DirectPurchaseCoordinator.cs`
- `Unity/Assets/HeartOfTheRain/App/ShopCheckout86/Runtime/DirectShopCheckoutHost132.cs`
- `Unity/Assets/HeartOfTheRain/App/RuStore/Editor/DirectPurchase132Verification.cs`
- `Unity/Assets/HeartOfTheRain/App/OnlineSocial/Runtime/LeaderboardR3Layout118.cs`
- `Unity/Assets/HeartOfTheRain/Verification/Editor/Social82Verification.cs`
- `Unity/Assets/HeartOfTheRain/App/Home/Runtime/HomePage.cs`
- `Unity/Assets/HeartOfTheRain/App/OnlineSocial/Runtime/OnlinePlayersLayout82.cs`
- `Unity/Assets/HeartOfTheRain/App/OnlineSocial/Runtime/LeaderboardRefresh115.cs`
- `Unity/Assets/HeartOfTheRain/App/OnlineSocial/Runtime/FriendsParity118.cs`
- `Unity/Assets/HeartOfTheRain/App/OnlineSocial/Runtime/OnlinePlayersPage82.cs`
- `Unity/Assets/HeartOfTheRain/App/AccountDesign/AccountService.cs`
- `Unity/Assets/HeartOfTheRain/App/ServerAccount/Runtime/ServerAccountService83.cs`
- `Unity/Assets/HeartOfTheRain/App/ServerAccount/Runtime/ServerAccountModal83.cs`
- `Unity/Assets/HeartOfTheRain/App/ServerAccount/Runtime/ServerAccountText83.cs`
