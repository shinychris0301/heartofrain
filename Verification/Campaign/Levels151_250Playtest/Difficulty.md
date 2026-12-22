# Difficulty and objective completion on levels 151–250

Unity 2022.3.62f3 played nine unboosted attempts per level on the production board model. On each of the authored standard and two retry seeds, three deterministic scoring variants chose a legal action from the settled board, gave priority to powers and nearby objectives, and accepted the resulting refills. The first-visit seed followed the tutorial gestures. Retries used ordinary controls. Each attempt used the authored move allowance and zero tools.

The visible-board policies won 136 of 900 attempts. The other 764 reached the move limit with outstanding objectives. All 19,724 accepted turns cost exactly one move, passed occupancy and objective checks, and survived serialization and restore. A separate lookahead search and replay check completed all 300 level/seed combinations within the authored budgets, with 4,179 further checkpoint round trips.

The final native runs include both the Briar first-hit and Bloom delivery presentation fixes. All 900 forward input sequences and outcomes, 100 Chapter 5 retry trajectories and six first-visit winning inputs reproduced byte-for-byte against the earlier captures.

| Levels | Forward clears | Levels with 0/9 | Levels with 9/9 | Verified winning routes |
| --- | ---: | ---: | ---: | ---: |
| 151–200 | 79/450 | 26 | 3 | 150/150 |
| 201–250 | 57/450 | 32 | 2 | 150/150 |

Three chooser variants across three fixed seeds give a reproducible difficulty sample. They share a scoring rule and can overlook multi-turn setups. The inherited scorer gives the new Chapter 5 obstacle pieces a generic weight. Flat plates beneath ordinary tiles and future flower captures receive no separate score. Human win rates require player data. The search may inspect future refills. Its routes establish reachability. The headroom is specific to these routes. The source move budgets and board cells were checked against both chapter reference ledgers.

The 21 fish boards received a second independent pass over 3,957 forward inputs. It checked both occupied cells throughout 353 horizontal-capsule drops and 353 vertical-capsule drops. Both cells stayed together in the same orientation, followed an unobstructed path through playable cells, and stopped when the board boundary or an occupied cell supported them. All 5,860 recorded tank, capsule and fish contacts consumed one durability stage each.

All six first-visit tutorial levels also have native winning replays that follow the guided swipes. Earlier unrestricted route checks on 161, 181, 185, 231 and 235 began with other inputs. The separate first-visit witnesses handle this distinction. The current standard routes on 231 and 235 use these witnesses. The original Chapter 4 routes remain as regression tests. [Six first-visit winning inputs](FirstVisitReplays.zip)

## Levels with little room on the verified routes

At least one recorded win used all but one move or finished on the last move on 151, 175, 186, 194, 206, 209, 215, 218, 221, 223, 241, 243, 249. The table gives the moves left on each seed, so a budget-tight route can be distinguished from three consistently tight openings.

Level 206 asks for 29 sculptures and 20 swords, with additional petals from the Reels. The three verified runs used 26, 27, 27 of 27 moves. The nine forward attempts produced 0 wins.

Level 218 asks for 16 fish, eight emeralds and 48 volt charges. The three verified runs used 18, 17, 18 of 18 moves. The nine forward attempts produced 0 wins.

Level 241 asks for 100 ghosts, 28 fish and 25 pumpkins. The three verified runs used 18, 19, 19 of 19 moves. The nine forward attempts produced 0 wins.

The first general search on the corrected level 241 missed two seeds. A second search tried both directions of ordinary swipes and kept candidate paths that favored different objectives or power combinations. It produced an 18-move standard clear and a 19-move first-retry clear. The independent route runner then replayed and restored every turn on both. [Level 241 search](FishAndGhostSearch.cs)

For context, the Match Villains recording cleared level 206 on attempt one in 21/27 moves with one owned starting Rocket. On level 218 the controller selected no starter and cleared in 17/18 moves. Its level 241 recording reached the next Home on attempt two in 15/19 moves. The controller listed zero selected starters, in-level tools or paid continues for that attempt. Those individual clears used the reference game's refill sequences and account state. [Recorded level 206 win](../../Evidence/MatchVillains237/Derived/L206_A1_WinCheckpoint/Observation.json) · [Recorded level 218 win](../../Evidence/MatchVillains237/Derived/L218_A1_WinCheckpoint/Observation.json) · [Recorded level 241 win](../../Evidence/MatchVillains237/Derived/L241_A2_WinCheckpoint/Observation.json)

## Per-level results

Headroom is in standard, first retry, second retry order. The final column shows the two families most frequently left unfinished at the move limit and how many of the nine attempts ended with that family outstanding. The opening objective for a Blossom Reel can start at zero and grow when the Reel releases petals.

| Level | Moves | Opening objectives | Forward wins / 9 | Winning moves left | Frequent unfinished objectives |
| ---: | ---: | --- | ---: | --- | --- |
| 151 | 22 | ironseal 71, emerald 12, volt 24 | 0 | 3 / 0 / 1 | ironseal (9), volt (9) |
| 152 | 21 | syrupbottle 3, pumpkin 27, launcher 1, sculpture 27, floor 88 | 0 | 10 / 9 / 7 | floor (9), pumpkin (9) |
| 153 | 26 | ghost 70, rainlight 12, crate 15, ironseal 22 | 0 | 15 / 5 / 15 | ironseal (9), rainlight (6) |
| 154 | 25 | launcher 2, sword 60, floor 28, sculpture 28 | 1 | 13 / 11 / 7 | floor (8), sculpture (8) |
| 155 | 22 | lockergem 15, coin 10, violet 29 | 0 | 11 / 10 / 8 | lockergem (9), coin (7) |
| 156 | 28 | sculpture 16, egg 21, pumpkin 21, floor 79 | 2 | 19 / 13 / 14 | floor (7), sculpture (7) |
| 157 | 20 | crate 42, launcher 2, sword 50, millcart 2 | 0 | 7 / 5 / 9 | crate (9), launcher (9) |
| 158 | 25 | emerald 4, sculpture 11, ghost 50, floor 24, violet 20 | 0 | 10 / 14 / 8 | floor (9), sculpture (9) |
| 159 | 24 | syrupbottle 4, crate 24, sword 40, rainlight 16, floor 85 | 1 | 11 / 11 / 8 | floor (8), crate (6) |
| 160 | 20 | camera 2, lockergem 55, sculpture 14, pumpkin 25, laser 2 | 0 | 3 / 2 / 3 | camera (9), lockergem (9) |
| 161 | 26 | frosttrellis 36 | 6 | 16 / 19 / 18 | frosttrellis (3) |
| 162 | 20 | frosttrellis 50, pumpkin 38 | 2 | 13 / 13 / 13 | pumpkin (7), frosttrellis (2) |
| 163 | 26 | rainlight 32, frosttrellis 24, floor 80 | 1 | 12 / 8 / 12 | floor (8), rainlight (7) |
| 164 | 21 | ghost 100, launcher 2, frosttrellis 20, emerald 4, sculpture 10 | 0 | 12 / 12 / 11 | ghost (9), launcher (8) |
| 165 | 25 | frosttrellis 23, lockergem 50, coin 22, volt 36 | 0 | 10 / 11 / 8 | volt (9), frosttrellis (8) |
| 166 | 24 | crate 30, syrupbottle 2, millcart 2, violet 28, floor 92 | 1 | 13 / 15 / 9 | floor (8), millcart (5) |
| 167 | 25 | sculpture 23, floor 41, rainlight 24 | 1 | 13 / 9 / 10 | floor (8), sculpture (8) |
| 168 | 18 | launcher 1, sword 40, emerald 8, floor 80 | 0 | 6 / 8 / 5 | floor (9), sword (9) |
| 169 | 21 | frosttrellis 85, floor 44, egg 15, pumpkin 15, ironseal 44 | 3 | 9 / 7 / 9 | floor (6), ironseal (4) |
| 170 | 23 | frosttrellis 31, lockergem 50, crate 21, laser 2, floor 95 | 2 | 10 / 8 / 13 | floor (7), frosttrellis (7) |
| 171 | 33 | sculpture 4, rainlight 8, violet 30, volt 21 | 5 | 22 / 20 / 22 | sculpture (3), volt (3) |
| 172 | 23 | ghost 88, launcher 1, frosttrellis 44, ironseal 34 | 1 | 10 / 8 / 11 | frosttrellis (8), ghost (8) |
| 173 | 24 | sculpture 24, emerald 8, millcart 2, floor 84 | 0 | 8 / 9 / 9 | floor (9), millcart (9) |
| 174 | 19 | launcher 2, sword 40, crate 16, frosttrellis 12, floor 32 | 0 | 6 / 8 / 6 | floor (9), sword (8) |
| 175 | 26 | lockergem 40, camera 3, violet 24, volt 30 | 0 | 11 / 1 / 5 | camera (9), lockergem (9) |
| 176 | 23 | syrupbottle 2, sculpture 14, frosttrellis 28, pumpkin 29, floor 87 | 0 | 4 / 7 / 3 | floor (9), frosttrellis (9) |
| 177 | 18 | crate 33, sword 60, ironseal 20, launcher 1, millcart 1 | 0 | 10 / 5 / 8 | crate (9), millcart (9) |
| 178 | 19 | frosttrellis 41, launcher 2, crate 12, floor 41, violet 15 | 1 | 7 / 6 / 3 | floor (8), frosttrellis (7) |
| 179 | 29 | sculpture 9, egg 45, volt 33 | 0 | 14 / 18 / 12 | volt (9), sculpture (8) |
| 180 | 27 | lockergem 75, frosttrellis 18, coin 15, laser 2, volt 15 | 0 | 2 / 9 / 7 | frosttrellis (9), lockergem (9) |
| 181 | 25 | petal 0 | 9 | 19 / 19 / 17 | — |
| 182 | 40 | crate 36, petal 0 | 9 | 32 / 31 / 28 | — |
| 183 | 24 | ghost 100, ironseal 24, petal 0 | 3 | 15 / 15 / 13 | petal (6), ghost (3) |
| 184 | 17 | rainlight 20, frosttrellis 16, petal 0 | 6 | 9 / 11 / 11 | frosttrellis (3), petal (3) |
| 185 | 40 | crate 15, watchlantern 3 | 9 | 35 / 32 / 30 | — |
| 186 | 24 | sculpture 27, launcher 2, emerald 2, volt 123 | 0 | 4 / 0 / 5 | emerald (9), sculpture (9) |
| 187 | 22 | frosttrellis 12, sword 50, violet 24, floor 80 | 2 | 9 / 12 / 5 | floor (7), frosttrellis (6) |
| 188 | 21 | pumpkin 42, sculpture 14, millcart 2, floor 42 | 0 | 12 / 8 / 5 | floor (9), sculpture (9) |
| 189 | 29 | petal 0, emerald 4, frosttrellis 17, volt 99 | 1 | 12 / 16 / 14 | volt (8), emerald (3) |
| 190 | 21 | lockergem 30, crate 30, pumpkin 20, watchlantern 3 | 2 | 9 / 9 / 10 | crate (7), watchlantern (7) |
| 191 | 21 | sculpture 12, ghost 16, syrupbottle 2, crate 28, floor 80 | 1 | 12 / 10 / 10 | floor (8), sculpture (5) |
| 192 | 16 | frosttrellis 30, petal 0, launcher 1, millcart 2 | 3 | 9 / 8 / 12 | petal (5), frosttrellis (4) |
| 193 | 24 | ironseal 20, rainlight 16, floor 16, violet 14, volt 15 | 0 | 10 / 9 / 14 | floor (9), volt (9) |
| 194 | 21 | petal 0, pumpkin 28, launcher 1, sword 50 | 0 | 8 / 1 / 6 | pumpkin (9), sword (8) |
| 195 | 25 | crate 24, laser 2, frosttrellis 16, watchlantern 4 | 0 | 7 / 12 / 3 | crate (9), watchlantern (9) |
| 196 | 25 | sculpture 10, petal 0, violet 30 | 7 | 16 / 13 / 15 | petal (2) |
| 197 | 26 | frosttrellis 24, crate 20, ironseal 24, millcart 3, floor 87 | 0 | 11 / 4 / 3 | floor (9), frosttrellis (9) |
| 198 | 24 | petal 0, frosttrellis 12, egg 25, volt 21 | 0 | 12 / 9 / 10 | petal (9), volt (9) |
| 199 | 19 | launcher 2, emerald 2, syrupbottle 2, sword 60, floor 89 | 0 | 10 / 9 / 10 | floor (9), sword (8) |
| 200 | 25 | petal 0, camera 3, lockergem 30, watchlantern 6 | 0 | 5 / 11 / 9 | lockergem (9), watchlantern (8) |
| 201 | 30 | riverfish 20 | 9 | 21 / 20 / 23 | — |
| 202 | 18 | sculpture 9, riverfish 24 | 0 | 5 / 4 / 2 | riverfish (9), sculpture (9) |
| 203 | 18 | riverfish 16, petal 0 | 0 | 5 / 3 / 8 | petal (8), riverfish (8) |
| 204 | 23 | ghost 75, riverfish 16, crate 27 | 0 | 10 / 9 / 6 | ghost (9), riverfish (9) |
| 205 | 29 | coin 25, riverfish 16, watchlantern 3, violet 25, volt 30 | 0 | 8 / 9 / 7 | riverfish (9), volt (9) |
| 206 | 27 | sculpture 29, sword 20, petal 0 | 0 | 1 / 0 / 0 | sculpture (9), sword (9) |
| 207 | 19 | ironseal 38, rainlight 16, launcher 1, floor 78 | 0 | 8 / 10 / 4 | floor (9), ironseal (7) |
| 208 | 19 | pumpkin 38, ghost 80, petal 0, millcart 1 | 0 | 9 / 6 / 5 | ghost (9), pumpkin (4) |
| 209 | 20 | frosttrellis 20, sword 60, riverfish 8, launcher 1 | 0 | 2 / 4 / 0 | frosttrellis (9), riverfish (9) |
| 210 | 25 | riverfish 24, crate 21, laser 3, watchlantern 2, floor 80 | 0 | 6 / 8 / 6 | floor (9), riverfish (9) |
| 211 | 20 | rainlight 20, petal 0 | 2 | 6 / 8 / 8 | rainlight (7), petal (5) |
| 212 | 18 | launcher 2, ghost 45, egg 29, frosttrellis 12 | 3 | 7 / 6 / 8 | ghost (6), egg (1) |
| 213 | 18 | riverfish 8, petal 0, ironseal 40 | 0 | 7 / 4 / 8 | riverfish (9), ironseal (7) |
| 214 | 26 | sculpture 9, crate 5, emerald 5, volt 30 | 0 | 8 / 8 / 8 | volt (9), sculpture (8) |
| 215 | 24 | lockergem 25, sword 60, watchlantern 6, floor 86 | 0 | 2 / 0 / 0 | floor (9), sword (9) |
| 216 | 19 | pumpkin 30, riverfish 16 | 0 | 6 / 7 / 5 | riverfish (9), pumpkin (7) |
| 217 | 23 | frosttrellis 33, petal 0, millcart 3, violet 15 | 1 | 14 / 10 / 12 | millcart (8), violet (8) |
| 218 | 18 | riverfish 16, emerald 8, volt 48 | 0 | 0 / 1 / 0 | riverfish (9), volt (9) |
| 219 | 24 | sculpture 9, crate 25, rainlight 20, petal 0 | 3 | 10 / 12 / 7 | petal (6), crate (3) |
| 220 | 28 | camera 6, watchlantern 4, millcart 2, floor 59, violet 35 | 2 | 19 / 10 / 15 | floor (7), camera (6) |
| 221 | 22 | petal 0, frosttrellis 26, pumpkin 80 | 0 | 1 / 3 / 0 | petal (9), pumpkin (9) |
| 222 | 19 | riverfish 12, egg 57, floor 87 | 3 | 10 / 10 / 10 | floor (6), riverfish (5) |
| 223 | 21 | rainlight 32, riverfish 20, millcart 1, floor 84 | 0 | 2 / 1 / 7 | floor (9), riverfish (9) |
| 224 | 25 | petal 0, sword 60, ghost 50, launcher 1 | 0 | 9 / 6 / 8 | ghost (9), sword (9) |
| 225 | 20 | pumpkin 16, coin 12, watchlantern 6, riverfish 16, floor 28 | 0 | 8 / 6 / 4 | coin (9), floor (9) |
| 226 | 24 | petal 0, egg 33, millcart 1 | 3 | 15 / 11 / 7 | petal (6), millcart (2) |
| 227 | 20 | launcher 1, emerald 7, riverfish 12, ghost 25 | 0 | 8 / 9 / 6 | riverfish (9), emerald (7) |
| 228 | 19 | sword 30, riverfish 12, pumpkin 24, ironseal 20 | 0 | 5 / 4 / 5 | riverfish (9), sword (9) |
| 229 | 20 | crate 16, petal 0, volt 21 | 2 | 8 / 10 / 13 | crate (7), volt (6) |
| 230 | 22 | emerald 10, lockergem 30, riverfish 8, camera 1, watchlantern 2 | 0 | 7 / 10 / 4 | lockergem (9), emerald (7) |
| 231 | 23 | bloom 29 | 6 | 11 / 13 / 15 | bloom (3) |
| 232 | 20 | bloom 27, crate 27 | 3 | 7 / 9 / 9 | crate (6), bloom (5) |
| 233 | 18 | bloom 28, egg 24 | 0 | 6 / 9 / 7 | bloom (9), egg (3) |
| 234 | 26 | sculpture 10, bloom 13, pumpkin 16, floor 65 | 4 | 10 / 7 / 14 | floor (5), sculpture (3) |
| 235 | 38 | camera 2, spiketrap 36 | 9 | 19 / 28 / 27 | — |
| 236 | 22 | sword 40, petal 0, violet 20 | 0 | 10 / 11 / 5 | sword (9), petal (6) |
| 237 | 20 | riverfish 8, syrupbottle 2, emerald 8, millcart 2, floor 68 | 0 | 7 / 5 / 5 | floor (9), riverfish (8) |
| 238 | 20 | frosttrellis 46, rainlight 32, volt 60 | 0 | 8 / 10 / 8 | rainlight (9), volt (9) |
| 239 | 26 | ironseal 26, riverfish 8, bloom 18, floor 34 | 3 | 10 / 9 / 12 | bloom (6), floor (6) |
| 240 | 25 | sword 80, bloom 15, laser 2, petal 0, spiketrap 18 | 0 | 9 / 6 / 5 | petal (9), spiketrap (9) |
| 241 | 19 | ghost 100, riverfish 28, pumpkin 25 | 0 | 1 / 0 / 0 | ghost (9), pumpkin (9) |
| 242 | 22 | bloom 30, launcher 1, violet 14, volt 36 | 1 | 7 / 7 / 7 | bloom (8), volt (8) |
| 243 | 21 | sword 80, pumpkin 27, millcart 2 | 0 | 3 / 1 / 1 | millcart (9), sword (9) |
| 244 | 27 | bloom 23, riverfish 8, frosttrellis 34, ironseal 24 | 0 | 14 / 13 / 11 | bloom (9), riverfish (9) |
| 245 | 19 | ghost 30, crate 25, watchlantern 3, spiketrap 28 | 1 | 4 / 5 / 6 | spiketrap (8), watchlantern (8) |
| 246 | 25 | syrupbottle 2, bloom 20, emerald 5, floor 69 | 1 | 8 / 14 / 9 | floor (8), bloom (7) |
| 247 | 24 | rainlight 32, petal 0, launcher 1, ironseal 30 | 0 | 8 / 10 / 10 | rainlight (9), ironseal (7) |
| 248 | 18 | crate 24, syrupbottle 12, frosttrellis 16, floor 83 | 1 | 7 / 8 / 2 | floor (8), crate (7) |
| 249 | 22 | sculpture 6, millcart 8, bloom 24, riverfish 8 | 0 | 8 / 1 / 13 | sculpture (9), millcart (8) |
| 250 | 22 | pumpkin 22, lockergem 30, coin 35, launcher 1, spiketrap 24 | 0 | 7 / 11 / 13 | spiketrap (9), coin (3) |

The earlier normal-speed LDPlayer review settled one attempt per Chapter 4 level, with 7 wins and 43 move-limit losses. Those Android attempts used an independent seed and a different controller setting. [Chapter 4 Android difficulty](../Chapter4/FullPlaytest/Difficulty.md)

[All 900 outcomes](ForwardOutcomes.csv) · [Unboosted input sequences and terminal goals](ForwardInputs.zip) · [The 100 Chapter 5 retry wins](Chapter5RetryReplays.zip) · [Native run hashes and counts](DifficultyEvidence.json) · [Standard routes and receipts before the obstacle fixes](Chapter5BeforeFixes.zip)

The PowerShell runner stages the model into isolated E: workspaces. Use the Forward stage with Sync, then Guided with Sync to verify the six first-visit witnesses. Run Routes4 and Routes5 with Sync and VerifyOnly to check the published routes. The runner stages missing Chapter 5 retry inputs from the published archive. [Runner](run_difficulty.ps1) · [Forward model test](ForwardAttempts.cs)
