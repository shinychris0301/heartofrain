# Golden Heart pre-release test · 16 December 2026

**Hold RuStore submission.** The complete campaign has a verified winning path in build 425. I found a reproducible Blueprint contact error on 455, inconsistent animation timing and significant difficulty risks. This is a local signed candidate. Nothing was published.

[Browse all 500 stages](index.html) · [Difficulty and winning moves](Levels.csv) · [Obstacle review](Obstacles.md) · [Android checks](DeviceChecks.csv) · [Signed APK on F](file:///F:/HOTR_BuildTemp/Preflight500Release/GoldenHeart_0.9.236_425.apk)

Open the browser page directly from the F drive. It filters by level, chapter, difficulty, obstacle and finding. The stage panel opens the actual Unity screenshot, receipt, model replay and 60 difficulty trials. Chapters 9 and 10 also include links to the supplied opening frames. The page reads its table from [levels.js](levels.js) beside it. The original screenshots and traces stay in the local test workspace.

## Release findings

| Priority | Finding | Action before release |
| --- | --- | --- |
| High | Two horizontal Rockets in row 5 remove two row-9 pins on 455. The reference leaves both pins. Straight Rockets also released distant pins on the other 13 Blueprint levels. | Confirm contact rules across the affected sheets, retain the approved five-Golden rule, then replay both the controlled moves and the affected levels. |
| High | The animation worker produced different movements, clocks, created pieces or phase counts for 744 of 7,237 eligible swaps on 129 levels. A missing Turtle timeline changes phase counts on 23 stages. | Review the [isolated patch](PlaybackGeometry.patch). The tested control eliminated the measured differences. Build 425 still contains the original code. Validate motion on a new native build after adoption. |
| High | Two ordinary strategies had no wins in 60 trials on 83 stages. Another 122 stages had one to five wins. | Prioritize human playtests of 56, 324, 431, 445, 450 and 490. Confirm how often a player can win without starting items, paid moves or foreknowledge of refills. |
| Service coverage | Team ranking remained unavailable after retry. An earlier Android log sample contained certificate trust errors. The affected endpoint and relationship to ranking are unconfirmed. | Test production services on a physical Android device with the intended service configuration. Payment, ad fulfillment, accounts and network rankings remain unverified. |
| UX review | After 500 the home button reads 501. Selecting it opens the upcoming-version notice and consumes nothing. | Consider a completion label to avoid implying that 501 is currently playable. The saved level stays at 500. |

## Full build

The local candidate is **0.9.236 (425)**, package `com.heartoftherain.game`. I used the next local version after 424 for testing. Availability of that version code in RuStore has not been checked. The project version settings, release archive, runtime code, levels, artwork and signing setup are unchanged. The version override was confined to a disposable release workspace. After testing, all 10,904 recorded Unity inputs matched the source snapshot. The prior 424 APK and installed 425 package also matched their recorded hashes.

* The pinned source and gameplay test editor is Unity 2022.3.62f3. The existing RuStore build process projects the game into a separate Unity 6000.3.27f1 Android workspace. An initial staging attempt lacked the scene settings file. Restoring it in staging allowed the full build to complete with zero reported build errors or warnings.
* The signed ARM64 APK is 296,663,798 bytes, non-debuggable and 16 KiB aligned. Its SHA-256 is `eef28fe0047069242023f16d6ebe504d0de6753d04390a4c2ef30064bbb04142`. The installed package matched. The generated Gradle export was removed after packaging.
* I checked the archive CRCs, both scenes and the serialized references from First Start through PreLevel and gameplay UI to the level catalog. All 500 ordered asset GUIDs and level payloads match the project. The resource check covered 383 retained legacy definitions, 49 chapter resource files and ten chapters of story artwork.
* [Build checks](file:///F:/HOTR_BuildTemp/Preflight500Release/Checks/Build.json) · [Serialized player catalog](file:///F:/HOTR_BuildTemp/Preflight500Release/Checks/Player.json) · [Build and replay hashes](BuildEvidence.json)

## Campaign completion

| Run | Result | Limits |
| --- | --- | --- |
| Unity GameplayScreen | 500 consecutive wins, 7,517 accepted inputs, 7,513 charged moves and 2,137 power-up pairs | Scripted, with chosen winning attempts and accelerated playback. This run uses the actual Unity board screen and its input handlers. |
| Android build assembly | Same 500 winning sequences, move costs, combos and final board fingerprints. All 21 pair identities occurred when Rocket orientation is counted separately. | Managed replay of the release build's player assembly before IL2CPP linking on a desktop host. |
| Retained winning routes | 500 ordered wins, 6,764 inputs and 1,531 pairs, including state restoration after every input. QA and release builds produced identical result chains. | Independent deterministic regression path using previously recorded routes. |
| Signed APK in LDPlayer | Seven sampled stages, two complete touchscreen wins, four free lessons and one controlled exit test, plus app navigation and rewards | Separate disposable profiles, one Android 14 emulator at 900 × 1600. The complete campaign run was in Unity Play Mode. |

The ordered Unity run started from a fresh file-backed profile. The driver verified that the predecessor was complete before reserving each next attempt. It applied legal taps, swaps and the four prescribed tutorial commands. Each input had to settle on the expected board. Every level had to report a win within its move allowance, write its reward once and survive a reload. No starting items, owned tools or continues were consumed. The profile ended with 500 first-clear records, 500 stars, five lives and ten confirmed chapter chests. The reward round spent all 18 moves, collected 605 coins and received the ordinary 50-coin first clear.

After the first seven wins I deliberately paused the test by locking its next input file. The first log contains a sharing violation before the level 8 board loaded. The driver checked the same saved profile and resumed at 8. The next 493 stages finished with Unity exit code 0. Combined logs show one opening immediately followed by one win for every level, with no missing or duplicate stages.

The harness disabled normal level-introduction cards, hints and terminal presentation in the ordered run. It exercised the live M46 board and M48 rules through GameplayScreen, then used the profile service for progression and rewards. It counted 26 guided inputs on 19 stages. Selected early turns used ordinary playback speed. Most turns advanced multiple playback ticks per rendered frame, so the timings cannot be used as device performance measurements. All 500 opening PNGs decoded at 720 × 1600. [Image and result hashes](Evidence.csv) · [Final profile totals](file:///F:/HOTR_BuildTemp/Preflight500Release/ScreenRun/Final.json)

## Difficulty

The separate study used 30 ordinary attempt seeds on each stage. An objective-first policy and a combination-first policy each played all 30, producing 30,000 trials. The policies selected moves from visible boards, followed guided inputs and received no extra moves. No trial produced a model fault. Failed trials exhausted their moves. The sample does not estimate a human win probability.

* Objective first produced **4,249 wins** and 35,543 power-up pairs. Combination first produced **4,148 wins** and 52,245 pairs. Pairing more frequently did not improve the aggregate result. The sample includes the reward round.
* Of the 500 Unity winning sequences, 417 came from the visible-board trials. On the other 83 levels I used a search that could evaluate future moves and refills. These replayed through legal player commands with ordinary attempt seeds. No such wins entered the difficulty sample. Of those 83 stages, 71 are labeled normal in the authored data.
* The selected winning routes ended with at most one move left on 99 of the 499 ordinary levels. A solved seed demonstrates feasibility. It does not show that every random opening or retry is winnable.

| Wins in 60 trials | Report rating | Levels |
| --- | --- | ---: |
| 0 | Search required in this test | 83 |
| 1–5 | Very hard | 122 |
| 6–14 | Hard | 107 |
| 15–29 | Challenging | 83 |
| 30–44 | Moderate | 32 |
| 45–60 | Accessible | 72 |
| Fixed 18-move coin collection | Reward round | 1 |

These are review bands chosen for this test. [Levels.csv](Levels.csv) includes each authored difficulty, both trial win counts, most frequently unfinished goal, number of losses containing it, median unfinished quantity when present, successful route cost and power-up use. A frequent remaining goal is a diagnostic clue. It may depend on unlocking something else first.

| Stages | Trial wins out of 3,000 | Zero-win stages | One to five wins |
| --- | ---: | ---: | ---: |
| 1–50 | 2,593 | 0 | 0 |
| 51–100 | 1,583 | 2 | 2 |
| 101–150 | 936 | 6 | 5 |
| 151–200 | 764 | 5 | 11 |
| 201–250 | 550 | 9 | 15 |
| 251–300 | 618 | 6 | 9 |
| 301–350 | 481 | 6 | 24 |
| 351–400 | 247 | 16 | 21 |
| 401–450 | 274 | 15 | 22 |
| 451–500 | 351 | 18 | 13 |

**Priority examples.** Level 56 is the first zero-win stage. All 60 losses left Emeralds. On 324, all 56 losses left Turtles and the swap replay has timing differences. On 431 every loss left Swords, with a median of 68.5 remaining. The winning route used five pairs and the last of 22 moves. Level 445 left Briar Plates in every loss. On 450 only 19 of 60 trials fully released the pins, and all losses left snow. On 490 the winning route needed seven pairs and the final move.

## Reference comparison

The opening checks covered 42,186 active cells in 500 levels. The comparisons found no new drift within their checked scope. The 30 opening obstacle families and additional layered, generated and hidden targets are covered in the [obstacle report](Obstacles.md).

* **1–200** used retained approved definitions, metadata and prior review records. The [archive maintenance record](../../Evidence/MatchVillains237/Maintenance/DeleteLevels001_200_20261207/README.md) explains the missing original footage. The [approved variations](../Chapter2Draft/README.md) include layouts on 57, 71 and 72 and ordinary colors on 58, 61, 65 and 68.
* **201–300** used the source-frame and mask audits. **301–400** used the cell and group comparisons. **401–500** checked source images, layouts, goal counts, layers and piece footprints. The last two chapter checks also confirmed 488 grouped counts and 125 reveal hashes.
* Some covered pieces and initial states remain inferred, including the vault phase on 460 and the initial red count on 480. The exact random refill, target-selection and regrowth rules cannot be recovered from the recordings. The app deliberately keeps its own art and approved Golden Seeker pairing rule.

## Signed Android tests

The app upgraded from 424 to 425 in a single LDPlayer guest. Screens and actions used temporary test profiles after the original save was protected. After the tests I restored the original data, removed 19 disposable profiles and rechecked all 88 original profile files and preferences against the pre-upgrade hashes. The install time was unchanged. The emulator is closed with build 425 installed.

**Local data handling.** Automatic approval review blocked the desktop cleanup command under a policy restriction. Nine temporary profile, preference and tracking files remain in `F:\HOTR_BuildTemp\Preflight500Release\Device\Release425\Private`. The directory permits access only to the current Windows account, administrators and SYSTEM. The copies are outside the repository and APK. Exclude that folder from any report or artifact shared externally.

* **Launch and practice.** The captured loading portrait matched the approved artwork much more closely than the former image. The face region's mean absolute RGB error was 0.597 versus 46.284 on a 0–255 scale. Practice blocked a wrong swipe, resumed the Rocket lesson after restart and left the campaign wallet unchanged.
* **Navigation and economy.** All 233 recorded assertions in 15 sections passed, including profile, settings, help, Russian, English, Spanish, French, German, Journey, leaderboard and team screens, lives, local Rain Cup, free and local-coin wheel spins, inventory, shop navigation, daily gift, refill and local Hammer purchase. The assertions include test setup and screen recognition. The team ranking retry returned the unavailable state. There were no real purchases, ad claims, posts or account operations.
* **Gameplay.** The Hammer on 12, Ram on 17, Axe on 22 and Atlas on 29 left both moves and inventory unchanged. The following swap spent one move each. Level 31 cleared in four touches including Golden Seeker plus Bomb, and its reward remained stable after returning Home. On 251, four starting items and four owned tools were each charged once. Backgrounding opened the pause controls. Resuming preserved the board and wallet, cancelling exit cost nothing, and confirming exit deducted one life without awarding a win.
* **Final chapter.** The transition to 451 and interrupted final chest both passed. On the actual level 500 touchscreen run, 14 of 18 moves combined powers. The game credited 585 board coins plus 50 for first clear, then 1,000 chest coins and three of each tool and starting booster. Reopening the frontier notice produced no new attempt or duplicate reward.
* **Automation corrections.** A Journey screen check included scrolling artwork below the fixed header. A rerun isolated the fixed region and verified that the content had moved. The harness also initially expected an unpaused 251 board and an unobstructed Home screen after 500. It resumed those same attempts after verifying the pause overlay and automatic campaign notice. The first level 500 story selector responded to a green toolbar during the coin animation. The subsequent ending and notice checks used known screenshots and persisted transactions.
* **Device limits.** Android's available events reported zero application crashes or ANRs. The log buffer rotated, so the retained application log only covers the tail. A prior filtered sample included emulator graphics allocation and certificate trust messages. No physical phone, live billing, ad payout, remote ranking or backend reliability certification was performed.

[Device results](AndroidResults.json) · [Assertion list](DeviceChecks.csv) · [LDPlayer evidence](file:///F:/HOTR_BuildTemp/Preflight500Release/Device/Release425/Evidence/) · [Restoration](file:///F:/HOTR_BuildTemp/Preflight500Release/LDPlayer/Restored.json)

## Rechecking the evidence

Run from the F drive repository root with the retained test workspace. The three reports read the completed test outputs and stop on missing records or mismatches. The optional fourth command compiles the proposed method in an isolated .NET harness and checks it against the captured inputs. It does not patch the Unity project.

```powershell
$review = 'Verification/Campaign/Preflight500'
$python = '.venv/Scripts/python.exe'
& $python -B "$review/Report.py"
& $python -B "$review/VerifyRun.py"
& $python -B "$review/DeviceReport.py"
& $python -B "$review/ProbeProposal.py"
```

[PlayerEvents.csv](PlayerEvents.csv) is the replay of the Unity run using the Android build assembly. [Events.csv](Events.csv) covers the earlier retained routes. [Playback.csv](Playback.csv) records the current worker, direct calculation and diagnostic controls. Review code and reports are confined to this folder. The local APK and primary evidence are in `F:\HOTR_BuildTemp\Preflight500Release`. The isolated gameplay harness is excluded from production.
