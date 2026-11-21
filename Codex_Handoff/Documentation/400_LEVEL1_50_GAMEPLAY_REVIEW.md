# Review 400 — Levels 1–50 gameplay audit

15 November 2026. The first complete local campaign review is finished, with reference and balance gaps still open. The actual M48 campaign bindings were inventoried, all fifty boards were exercised through the production model and Android GameplayScreen, and their native opening captures were visually inspected. Three missing first-encounter lessons were corrected. This is not a claim of exact Match Villains parity or completed human playtesting.

## Changes and verified behavior

- Added floor (Level 4), Violet (Level 7), and Safe (Level 10) introduction descriptors in all five supported languages. Floor detection uses actual covered cells and excludes Soil. Floor artwork resolves through the live floor renderer. Existing replay/retry suppression and approved 1.5-second foreground display timing remain intact.
- Corrected a stale Rocket verification fixture that assumed Level 16 still had a particular exposed gem. The assertion now selects a real shaped-row gem from the actual campaign; no Rocket runtime rule changed.
- Added reproducible inventory, forward-only difficulty diagnostics and an isolated native review harness. No level masks, move counts, goals, authored tiles/powers, economy, inventory or obstacle mechanics were changed.

## Evidence and scope

- Unity 2022 production model: 50 levels, 300 forward-only trials across three seeds and two policies, 161 clears / 139 losses / 0 faults; 1438 checkpoint-action comparisons. These are diagnostic policy outcomes, not human win rates.
- Each action validates the model, exact one-move debit, goal terminal state and legal continuation. Free opening Ram/Axe actions remain free. Bounded searches provide checked win routes for the five levels not cleared by either simple policy.
- Android GameplayScreen: 50 clean realme level results cover all fifty levels, each reaching Won with zero remaining goals and zero in-app Unity error/exception callbacks. An overlapping LDPlayer run has 21 clears and one Level 4 readiness timeout after three actions. The fresh F 3-to-4 transition completes with the visible launch handoff and no concurrent build; the first timeout remains recorded and its cause is unproven. The phone switched apps after Level 44; D resumes its retained B results on the same realme. Batch playback was 2x and called the real command handlers, not simulated touches. Of the fifty win routes, 38 use an alternative refill seed, so default-seed solvability is not established for every level. Normal-speed touch checks are separate in ManualChecks.json. No real profile, inventory, payment or server was used.
- Native Editor checks: introductions 755; first-start gesture suite 319; original power/booster visual assertions 11367 (186 power clips, 28 booster effects, 22 power kinds). Obstacle art, crate stages/fragments and Spirit Box open/flight/burst bindings pass.
- Opening and terminal PNGs are Unity frame captures under Review400/Phone; all fifty openings and the three new introduction cards were inspected. The isolated scene initially bypassed LaunchPage and left the native Android curtain over those rendered frames. E adds the normal SubmitLogoFrame handoff after the prepared gameplay frame; subsequent manual evidence uses actual OS screen captures and touch input. This harness defect does not demonstrate a production LaunchPage fault. Contact sheets are resized inspection aids; originals remain unchanged. Vacancies include authored bare Soil and temporarily sealed regions; a count alone is not a refill failure.
- APKs B/C/D/E have zero build errors/warnings. B supplied realme Levels 1–44; D resumes 45–50 on the same phone and excludes background time from QA deadlines. C supplies an overlapping emulator prefix. E fixes the isolated native-curtain handoff for touch checks. The first QA APK had a screenshot-path error, fixed in B onward. The earlier visual verifier failure was a stale test fixture, not a proven runtime Rocket defect. Earlier receipts remain qualified, rather than being relabeled as passes.
- Normal-speed Android touch sample: one legal swipe, Hammer/Axe/Ram/Atlas buttons, Rain Seeker and Rocket taps, and pause/resume pass by reviewed OS captures. All four tool counts change 3 to 2 without consuming moves. Level 9 was sampled for three ordinary moves: objectives change 86/78 to 82/72 to 81/71 to 81/71, while moves fall 26 to 23. The third legal match makes no objective progress; this reinforces the early difficulty priority. This sample is not a full manual clear or a human participant test.
- Driver compatibility remains qualified: the manual process log contains native Mali allocator errors probing R8/RGBA_10101010 at startup. No related visible corruption was observed; successful fallback is not independently proven. Logcat exposes no Unity-tag lines, so its empty Unity filter is not reported as a zero-error manual result. The all-level zero-error figures come from the in-app Unity log callback during the scripted run.
- Recheck fixture: E displayed a storage error before managed startup despite ample guest free space. Its old IL2CPP extraction directory belonged to the previous app UID and denied access. Package-local cleanup did not remove protected old files. F uses a fresh isolated namespace and an app-created external directory, starts correctly and clears the 3-to-4 transition. No Android permission/security settings or main-app data were changed. See LDPlayerRecheck/E_FixtureFailure.json, Startup.log and RecheckReceipt.json.

## Reference findings and next corrections

1. **Layered obstacles / Level 49:** the local board approximates the state after the native guided Orb-pair burst. It omits the covered opening and its reveal. The native opening shows 85 crate covers, 37 hidden eggs and 32 moves; the local board starts with 34 two-hit crates, revealed eggs and 31 moves. Correcting this needs separate cover/content state, checkpoint and visual support, then a guided opening candidate. Changing the counter alone would not fix it.
2. **Difficulty:** prioritize Level 9 early, then 26, 36, 38, 44 and 47. The latter five had zero clears in six simple-policy trials each, but bounded searches and phone playback did clear them. This indicates a need for broader player testing rather than proof of an impossible board. Do not cut budgets based on the shortest solver route.
3. **Finale and pacing:** Level 50 has 44 moves/four starting powers versus 22 moves in the reference. Level 27 uses 21 versus 16. Nine-column/minimum-nine-row adaptations are owner requirements; they alter geometry and cannot be called exact copies. Levels 47–49 also have extra rows that need deliberate candidate review.
4. **Obstacle contact rules:** Ghost Box six-release command limits, Level 33 ten-release override, Level 39 whole-bank release, cabinet turn caps and fixed Safe quotas contain local choices or bounded observations. Their universal native equivalence is unverified. Eggs clear next to matches and powers locally, but the retained Level 41 first action removes 20 eggs natively versus three in the earlier local comparison; cascades differ, so this does not prove a particular missing egg chain rule.
5. **Starting aids and tutorials:** authored Seekers in many later boards substitute for reference Magic Book/Sky Drop eligibility. The free Ram/Axe introductions at 17/22/23 are automatic model actions, not guided touch lessons. The approved automatic card duration is retained; long instructions still need user readability testing.
6. **Visual legibility:** crate metal-band stages, cabinet bulbs, Laser stages, Emerald/Amethyst shortening, Safe lock color/count and Spirit collection are present. Two-hit Violets rely on overlapping blossoms and are less explicit than the crate bands. Floor tutorial art uses an existing 64-pixel tile enlarged in the card and remains softer than the Safe art; no replacement artwork was silently generated.
7. **Intermittent emulator readiness:** retain the original C Level 4 timeout and the successful fresh F recheck. A passing phone route and one fresh rerun do not establish the cause or exclude an intermittent focus/playback problem.

The publisher explicitly describes hidden sublayers and overlayers in Match Villains: [Good Job Games — Match Villains](https://www.goodjobgames.com/games). That supports investigating layered architecture, but does not supply exact HP, contact, cap or timing rules. Concrete comparisons use the retained identified native version 7315 records through Level 44; Levels 45–50 use qualified later notes. Older unversioned Windows observations are retained separately when they disagree.

## Obstacle review

| Component | Current behavior and visual cue | Remaining verification |
|---|---|---|
| Crates | Adjacent matches/direct powers remove durability; blue bands distinguish 3/2/1 layers; fragment/burst bindings pass. Some boards anchor crates. | Exact reference falling/anchoring and per-wave contact parity. |
| Violet beds | Adjacent matches/direct powers; one-hit base, denser overlapping blossoms for two-hit beds. | Two-hit appearance clarity; reference durability in Level 35. |
| Emerald/Amethyst pillars | Shared owner across footprint; matching or power contacts remove sections; body/cap/sockets shorten with state. | Multi-contact deduplication and covered/cased transitions against reference footage. |
| Spirit Boxes | Reusable releases toward shared spirit quota, then boxes disappear; open/spirit-flight/burst are bound. | Command limits and Level 39 bank exception are not universal rules. |
| Lantern cabinets | 2x2 shared body; opening shell then four visible bulbs collected; local per-turn caps on selected boards. | Reference shell/contact timing and cap equivalence. |
| Safe and coins | Collect lock color, change phase, reveal coins; same opening wave cannot immediately collect protected coins. | Native variable quotas and layered hidden payloads. |
| Laser Locks | 1x2, three direct power hits, separate damage stages; adjacent ordinary matches do not damage. | Reference timing and all combo contacts. |
| Rainstone Eggs | Adjacent matches/direct powers, intact/cracked animation and fragments. | Native sublayers, cascades and birth rules remain unproven. |
| Rain floor / Soil | Floor spreads from covered matches/powers; Soil clears separately beneath pieces; separate introductions. | Native carriage/contact timing and initially bare Soil layouts. |

## Every-level matrix

Simple-policy results are clears out of three seeds for each policy. Phone results are checked, selected win routes. They must not be combined into a human clear rate.

| Level | Board / cells | Moves local / reference | Local goals | Visible / random | Android device: actions / moves left | Finding |
|---|---|---|---|---|---|---|
| 1 | 9 columns / 9 rows / 81 cells | 30 / 30 | crate: 45 | 3/3 / 2/3 | Phone: 5 / 25 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 2 | 9 columns / 10 rows / 90 cells | 30 / 30 | crate: 69 | 3/3 / 3/3 | Phone: 8 / 22 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 3 | 9 columns / 9 rows / 81 cells | 30 / 30 | crate: 40 | 3/3 / 3/3 | Phone: 11 / 19 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 4 | 9 columns / 9 rows / 77 cells | 30 / 30 | floor: 76 | 3/3 / 2/3 | Phone: 15 / 15 | Fixed: missing live floor introduction. |
| 5 | 9 columns / 11 rows / 59 cells | 25 / 25 | floor: 58 | 2/3 / 3/3 | Phone: 13 / 12 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 6 | 9 columns / 10 rows / 90 cells | 36 / 36 | crate: 36; floor: 72 | 3/3 / 0/3 | Phone: 18 / 18 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 7 | 9 columns / 10 rows / 90 cells | 30 / 30 | violet: 63 | 3/3 / 3/3 | Phone: 10 / 20 | Fixed: missing live Violet introduction. |
| 8 | 9 columns / 10 rows / 90 cells | 34 / 34 | crate: 20; violet: 40 | 3/3 / 2/3 | Phone: 12 / 22 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 9 | 9 columns / 11 rows / 87 cells | 26 / 26 | violet: 78; floor: 86 | 1/3 / 0/3 | Phone: 26 / 0 | Early difficulty priority: only 1/3 visible-policy clears; one opening legal swap. |
| 10 | 9 columns / 10 rows / 86 cells | 28 / 28 | coin: 25 | 3/3 / 2/3 | Phone: 12 / 16 | Fixed: missing live Safe introduction. Phase quotas remain locally authored. |
| 11 | 9 columns / 10 rows / 86 cells | 30 / 30 | emerald: 5 | 3/3 / 2/3 | Phone: 14 / 16 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 12 | 9 columns / 10 rows / 82 cells | 30 / 30 | emerald: 4; crate: 26 | 3/3 / 2/3 | Phone: 13 / 17 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 13 | 9 columns / 11 rows / 99 cells | 39 / 39 | emerald: 8; floor: 95 | 3/3 / 1/3 | Phone: 17 / 22 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 14 | 9 columns / 11 rows / 99 cells | 27 / 27 | emerald: 2; violet: 66 | 3/3 / 2/3 | Phone: 19 / 8 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 15 | 9 columns / 11 rows / 89 cells | 35 / 35 | emerald: 3; coin: 20; crate: 27; floor: 84 | 3/3 / 1/3 | Phone: 19 / 16 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 16 | 9 columns / 9 rows / 79 cells | 25 / 25 | ghost: 55 | 3/3 / 3/3 | Phone: 12 / 13 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 17 | 9 columns / 10 rows / 90 cells | 30 / 30 | crate: 29; ghost: 36 | 3/3 / 2/3 | Phone: 12 / 18 | Approved free Ram opening; automatic action, not a guided touch lesson. |
| 18 | 9 columns / 11 rows / 75 cells | 30 / 30 | ghost: 35; violet: 45 | 3/3 / 0/3 | Phone: 21 / 9 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 19 | 9 columns / 11 rows / 95 cells | 29 / 29 | ghost: 30; emerald: 5 | 2/3 / 2/3 | Phone: 18 / 11 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 20 | 9 columns / 11 rows / 99 cells | 31 / 31 | ghost: 32; coin: 35; violet: 30; floor: 80 | 2/3 / 0/3 | Phone: 24 / 7 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 21 | 9 columns / 9 rows / 81 cells | 27 / 27 | rainlight: 16 | 3/3 / 3/3 | Phone: 11 / 16 | Nine-row minimum differs from eight-row reference. |
| 22 | 9 columns / 11 rows / 89 cells | 27 / 27 | crate: 53; rainlight: 16 | 3/3 / 1/3 | Phone: 15 / 12 | Approved free Axe opening; automatic action, not a guided touch lesson. |
| 23 | 9 columns / 10 rows / 82 cells | 34 / 34 | rainlight: 24; violet: 40; floor: 74 | 3/3 / 0/3 | Phone: 20 / 14 | Approved free Axe opening; automatic action, not a guided touch lesson. |
| 24 | 9 columns / 10 rows / 82 cells | 32 / 32 | ghost: 40; rainlight: 32 | 2/3 / 0/3 | Phone: 26 / 6 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 25 | 9 columns / 11 rows / 80 cells | 38 / 38 | coin: 8; rainlight: 8; violet: 44; floor: 72 | 2/3 / 0/3 | Phone: 23 / 15 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 26 | 9 columns / 11 rows / 99 cells | 21 / 21 | crate: 39; emerald: 6; floor: 97 | 0/3 / 0/3 | Phone: 19 / 2 | Difficulty priority: no simple-policy clears; six authored Rockets make the zero-swap opening actionable. |
| 27 | 9 columns / 11 rows / 99 cells | 21 / 16 | ghost: 45; violet: 54 | 1/3 / 0/3 | Phone: 17 / 4 | 21 moves locally versus 16 in native reference. |
| 28 | 9 columns / 10 rows / 70 cells | 26 / 26 | emerald: 8; crate: 10; floor: 68 | 3/3 / 1/3 | Phone: 8 / 18 | Five opening Seekers substitute for unimplemented reference starting-aid eligibility. |
| 29 | 9 columns / 11 rows / 95 cells | 35 / 35 | rainlight: 64 | 3/3 / 1/3 | Phone: 26 / 9 | Nine-column adaptation; authored Seekers are not reference Sky Drop eligibility. |
| 30 | 9 columns / 10 rows / 86 cells | 30 / 30 | rainlight: 16; laser: 2 | 3/3 / 2/3 | Phone: 10 / 20 | Nine-column adaptation; power-only Laser stages are present. |
| 31 | 9 columns / 9 rows / 69 cells | 17 / 17 | floor: 45 | 2/3 / 2/3 | Phone: 7 / 10 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 32 | 9 columns / 9 rows / 81 cells | 18 / 18 | emerald: 2; floor: 36 | 3/3 / 2/3 | Phone: 8 / 10 | Nine-column adaptation; initially bare Soil is intentional. |
| 33 | 9 columns / 10 rows / 90 cells | 20 / 20 | ghost: 100; floor: 45 | 1/3 / 0/3 | Phone: 20 / 0 | Local ten-spirit command limit, based on one observed opening; universal cap unverified. |
| 34 | 9 columns / 10 rows / 75 cells | 26 / 26 | rainlight: 24; crate: 24; floor: 24 | 2/3 / 0/3 | Phone: 15 / 11 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 35 | 9 columns / 10 rows / 84 cells | 18 / 18 | violet: 50; laser: 2 | 2/3 / 0/3 | Phone: 15 / 3 | Local two-hit Violets use an overlapping blossom layer; exact durability parity unverified. |
| 36 | 9 columns / 11 rows / 83 cells | 30 / 30 | ghost: 24; rainlight: 40; floor: 79 | 0/3 / 0/3 | Phone: 30 / 0 | Difficulty priority; local cabinet-hit cap and starting Seekers affect pacing. |
| 37 | 9 columns / 11 rows / 99 cells | 17 / 17 | crate: 15; emerald: 5; violet: 48 | 3/3 / 0/3 | Phone: 7 / 10 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 38 | 9 columns / 11 rows / 99 cells | 27 / 27 | crate: 40; rainlight: 20; floor: 95 | 0/3 / 0/3 | Phone: 25 / 2 | Difficulty priority; nine-column adaptation and local cabinet pacing. |
| 39 | 9 columns / 10 rows / 84 cells | 25 / 25 | emerald: 13; ghost: 42; floor: 50 | 3/3 / 1/3 | Phone: 17 / 8 | Level-specific whole Spirit Box bank release; not a universal rule. |
| 40 | 9 columns / 10 rows / 84 cells | 18 / 18 | crate: 28; laser: 2; floor: 28 | 3/3 / 0/3 | Phone: 14 / 4 | Nine-column adaptation; one authored Orb. |
| 41 | 9 columns / 9 rows / 81 cells | 18 / 18 | egg: 63 | 2/3 / 1/3 | Phone: 12 / 6 | Egg rule parity open: native first action removes 20, earlier local comparison removes 3; cascades differ. |
| 42 | 9 columns / 10 rows / 90 cells | 16 / 16 | egg: 40; crate: 40 | 3/3 / 0/3 | Phone: 14 / 2 | Egg/crate first combo differs in retained comparison; layering/contact parity open. |
| 43 | 9 columns / 11 rows / 99 cells | 16 / 16 | egg: 36; violet: 36 | 1/3 / 0/3 | Phone: 16 / 0 | No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified. |
| 44 | 9 columns / 10 rows / 80 cells | 19 / 19 | egg: 48; rainlight: 24 | 0/3 / 0/3 | Phone: 17 / 2 | Difficulty priority: no simple-policy clears; six authored opening powers. |
| 45 | 9 columns / 11 rows / 85 cells | 20 / 20 | egg: 63; laser: 2; floor: 81 | 1/3 / 0/3 | Phone: 15 / 5 | Nine-column adaptation; later reference fields are provisional notes. |
| 46 | 9 columns / 10 rows / 90 cells | 24 / 24 | rainlight: 36; emerald: 2 | 3/3 / 0/3 | Phone: 13 / 11 | Nine-column adaptation; later reference fields are provisional notes. |
| 47 | 9 columns / 11 rows / 93 cells | 20 / 20 | crate: 32; ghost: 30; floor: 40 | 0/3 / 0/3 | Phone: 19 / 1 | Difficulty priority; local eleven rows versus ten in reference notes. |
| 48 | 9 columns / 11 rows / 99 cells | 22 / 22 | emerald: 1; violet: 56; floor: 89 | 2/3 / 0/3 | Phone: 17 / 5 | Local eleven rows versus ten; larger pillar and additional starting floor cells need a separate candidate. |
| 49 | 9 columns / 11 rows / 96 cells | 31 / 32 | crate: 34; egg: 37; floor: 87 | 2/3 / 0/3 | Phone: 22 / 9 | Major reference gap: local board approximates the state after a guided Orb pair, omitting its layered opening. |
| 50 | 9 columns / 11 rows / 83 cells | 44 / 22 | egg: 55; coin: 12; rainlight: 4; floor: 79 | 1/3 / 0/3 | Phone: 41 / 3 | 44 moves and four opening powers locally versus 22 moves in reference; finale balance is not equivalent. |

## Files and retained limits

Runtime changes: App/PreLevel/Runtime/ObstacleIntroductionRules.cs and M47/Runtime/GameplayScreen.cs. Editor verification: ObstacleIntroduction98Verification.cs, GameplayVisualSplit220Verification.cs and new CampaignPlayerReview400.cs. Reproduction scripts and Android harness: Verification/Tools/Review400. Evidence browser: Verification/Evidence/GoldenHeart/Review400/Comparison.html.

The source remains Unity 2022.3.62f3. The existing qualified Unity 6 Android clone was used for this isolated build; its temporary project settings, defines and build guards were restored to their recorded hashes. All 50 level source hashes remain unchanged. The main app and real save data were preserved. The three new lessons are verified in the isolated QA build; no new main signed release or hosted catalog has been published. Home settlement, commercial ads, payments, audio quality, thermal/long-session performance and human balance are not certified by this gameplay-only pass.
