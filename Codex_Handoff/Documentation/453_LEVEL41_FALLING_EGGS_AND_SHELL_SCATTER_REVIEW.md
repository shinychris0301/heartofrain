# Level41 — falling eggs andshell scatter

Level 41 — falling eggs and shell scatter

Level 40 is approved. Level 41 retains the full 9×9 board, 81 cells, 18 moves, 63 one-hit eggs, 18 ordinary opening cells and seed 356041. All 18 opening colors now match the reference. No starting power-up or owned Cannon is granted.

Eggs now fall into cleared spaces and remain unswappable. Refill enters from the top. The exact previous definition preserves its fixed-egg rules, refill and colors for saved attempts; older definitions also remain recoverable. The first-encounter card explains adjacent matches, power-up hits and falling. Localized text is provided for five languages; the Russian card was verified on the phone for seven visible foreground seconds. Retry skips the card.

The obstacle uses the approved ivory, gold and purple intact/cracked artwork and six matching shell fragments. The first phone capture exposed excessive overlap with the cracked egg and fading before the fragments had spread. Final build B gives Level 41 larger fragments, wider arcs and a later fade. The original artwork, GUIDs and older levels' effects remain unchanged.

Fragments scatter to both sides, rotate and fall independently. Between the 0.12-second and 0.86-second samples, the mean drop is 2.22 cells. At 0.8 seconds, fragment opacity is 0.95, compared with 0.10 before the refinement. They retire by 1.08 seconds. The stationary contact glint ends by 0.24 seconds. Dense phases use three fragments per egg to limit clutter. All shell resources load before first contact, and fragments remain clipped to the board.

Verification: 3499 native Unity 2022 checks, four actual GPU stage samples and zero engine errors; all 28 regression suites pass. Android build: zero errors and warnings. The realme check audited 4288 frames. It used actual Android input for the outside-board rejection and first blue swipe, then normal-speed gameplay handlers for the remaining checked route. The board cleared in 9 moves with 9 left, then passed retry. It recorded 63 egg contacts/collections, 53 egg motions, 1101 shell frames and 288 late-fade frames. No audited runtime, HUD, material, bounds or text faults occurred. The installed APK hash, legacy resource and fresh manual opening were verified. The approved Level 40 test app was archived and uninstalled after qualification. Main app 337 / 0.9.170, its profile and the backend catalog are preserved.

The reference's first match leaves 43 eggs; ours leaves 58. The recording includes several cascades and does not establish a special egg-chain or hidden grant rule. Exact refill, random generation, contact priorities and power-up birth parity remain open. The reference cleared in ten moves with one owned Cannon; our nine-move route uses no boosters. These automated results do not establish human difficulty. Level 41 remains IN_REVIEW; Level 42 has not started. Earlier Review 426 tutorial gaps remain open.

APK: E:\HOTR_BuildTemp\Review453\GoldenHeart_GameplayReview453B.apk
SHA256: 2d5f228ce1378eb309de30909d07b38a0f3d7908ec2af0d3f3e4d24dc17788b8

Changed files: `M47/Data/Levels/C01_L041.json`, `App/Profile/Runtime/VersionedLevel117.cs`, `Verification/Editor/VersionedLevel117Verification.cs`, `App/PreLevel/Runtime/ObstacleIntroductionRules.cs`, `M46/Runtime/BoardPresentation.cs`, `M47/Runtime/GameplayScreen.cs`;new exact predecessor resource,`LevelFortyOne453Verification.cs`/meta and`Verification/Tools/Review453` QA tools. Gameplay art andallGUIDs retained;only new41 gets wider,larger,later-fading fragments.

Evidence: [Comparison](../../Verification/Evidence/GoldenHeart/Review453/Comparison.html),`ReferenceReview.json`,`NativeChecks.json`,`RegressionSummary.json`,`SourceCloneParity.json`,`DefinitionDiff.json`,phone/build receipts.
