# Application checks for build 421

Unity 2022.3.62f3 passed all 540 core Editor checks, including validation of 300 campaign openings, approved asset bindings, guided practice, starting inventory and first-clear settlement. The first run exposed an obsolete import assertion that rejected two approved tool textures. The check now admits the exact Ram and Atlas GUIDs and rejects other direct body texture references. Gameplay assets and runtime were unaffected. [Core checks](NativeCore.json) · [Import report](ImportValidation.json)

| Area | Verification |
| --- | --- |
| Save, wallet, inventory, and rewards | 13,609 native transaction checks. [Profile transaction results](ProfileTransactions.json) |
| Daily Gift and shared chest | 75 connected startup gift checks and five graphical prize cases, covering the Prize Wheel, both Daily Gift entry points and chapter rewards with both motion settings. [Daily Gift](DailyGift.txt) · [Shared rewards](SharedRewards.json) |
| Story, chapter reward, and restart | 58 connected level 50 checks. A separate file-backed test reopened Chapter 7 after an interruption, preserved the chest grant, and displayed the campaign frontier after Continue. [Chapter transition](ChapterTransition.txt) · [Save recovery](ChapterRecovery.json) |
| Loading and player input | 6,528 gameplay loader checks across 150 layouts and 147 live GameplayScreen lifecycle checks. [Gameplay loading](GameplayLoading.json) · [Gameplay lifecycle](GameplayLifecycle.json) |
| Continue, exit, and Retry | 187 checks on the coin continuation and 23 on the quit, settlement and Retry flow. The broad layout-and-card fixture did not finish within its first run's time limit. Its connected flows were rerun separately. [Continue](NoMovesCoin.json) · [Exit and Retry](NoMovesExit.json) |
| Power targeting | 239 independent targeting checks, including five distinct Golden Seeker landings, all four swipe directions, and checkpoint replay. [Seeker targeting](SeekerTargeting.json) |
| Settings, Shop, Journey, Leaderboard and Teams | Settings destinations, Shop bindings and layouts, Journey archive and story layouts, and the local Leaderboard and Teams bindings passed in the Editor. |

The Shop and community checks cover the surfaces and their configured local data. Live purchases, ads and remote social services are outside these results.
