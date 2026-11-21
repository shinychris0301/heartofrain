# Review 250 — Level 2 first-move investigation and Android completion

## Decision

The recorded Match Villains Level 2 first move settles at 29 moves and 49 crates. The Heart of the Rain Level 2 opening in Review249 uses the observed 9-column × 10-row geometry, 30 moves, 69 crates and gem corridor, but its Android first move settled at 29/55 in that run. I investigated power formation and refill before changing a gameplay rule.

The active model's first match removes nine crates and creates Bomb kind 21; a later cascade removes one more crate with its current seed, yielding 29/59 in the native test. A temporary alternate power rule did not change this first-match result. That experiment was reverted. The active Level 2 JSON and gameplay/model files are unchanged from Review249; the Level 2 JSON SHA-256 remains `547bf8c5b06468e432a786b4afeb225e27e8355de04a52bae3aac9f1ce289bab`.

Across 128 deterministic refill seeds (1000–1127), the same first swap was accepted in every run. Its settled crate count ranged from 38 to 60; three seeds reached 49. This establishes that the reference's **crate total** is possible under the current model, but it does not establish identical refill distribution, resulting tile arrangement or special-piece sequence. The reference screenshot shows TNT, two flyer-like pieces and an orb after cascades; the current-seed native trace shows one Bomb and no other created power in that turn. A single reference run cannot identify which hidden rule or random draw produced those extra pieces. No seed was forced into production.

The only retained source change is a diagnostic extension to `ReferenceOpening249Verification.cs`: it records match phases, crate hits/removals, created power kinds and the 128-seed sweep. Native Unity 2022 ran it successfully: 136 checks, zero failures. The report is [SeedSweep.json](../../Verification/Evidence/Review250/SeedSweep.json).

## Isolated Android playthrough

The existing signed internal preview `0.9.135` / code `301` was used on an isolated LDPlayer Android user. No APK was rebuilt because gameplay rules did not change. The realme's published-profile data and the hosted backend were not touched.

Level 1 was replayed to open Level 2 in the temporary profile. It used ordinary swaps, generated powers and the free starter tools, with no paid item or coin purchase. Level 2 opened at 30 moves/69 crates. The recorded first swap settled at 29/56 in this fresh run; [opening](../../Verification/Evidence/Review250/Level2Opening.png) and [first-turn capture](../../Verification/Evidence/Review250/Level2AfterFirst.png) are preserved. Subsequent normal board actions used generated Bombs, Rain/Golden Seekers, a Rocket and an Orb. The attempt reached one crate with 18 moves remaining, then a Rocket cleared it. The Atlas tool was tapped once at one crate, reported that no valid shuffle was available and preserved its stock; it did not affect the win. See [near win](../../Verification/Evidence/Review250/Level2NearWin.png) and [celebration](../../Verification/Evidence/Review250/Level2Celebration.png).

The win credited 50 coins exactly once (1,300 → 1,350), raised Rain Cup/Wellworks counters to 2/10 and unlocked Level 3. After force-stop and relaunch, Home still showed Level 3, 1,350 coins and five lives: [restart capture](../../Verification/Evidence/Review250/Level3AfterRestart.png). The sampled game-process log showed no Unity exception or Android fatal error. The temporary Android user was switched out and removed after evidence capture.

## Remaining work

The Level 2 first-turn **resulting board** still differs from the one recorded in Match Villains, even though its crate total falls inside the current seeded range. Obtain more independent reference openings/turns to separate refill randomness from power-creation and cascade rules before changing either. The one Atlas no-shuffle response merits a separate reproducible check if it recurs. This was one emulator playthrough, not a physical-device test, complete campaign test or proof of exact reference parity.

The draft level catalog remains inactive. Public rollout still requires the Review247 saved-attempt history audit and a versioned catalog/replay-worker migration; neither was performed here.
