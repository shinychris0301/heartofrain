# Winning with power-up combinations on levels 301–400

Every level has an unboosted winning route with at least two adjacent power-up combinations. Across 100 selected wins, the player spent 1,679 moves and combined two powers 501 times. Level 305 follows both first-visit Rain Key tutorial swipes before the player chooses subsequent moves. [Per-level moves and damaged obstacles](WinningComboRoutes.csv) · [Input histories, fingerprints and source hashes](WinningComboRoutes.zip)

| Levels | Winning routes | Moves used | Power-pair swaps |
|---|---:|---:|---:|
| 301–350 | 50 | 827 | 267 |
| 351–400 | 50 | 852 | 234 |

All 15 supported combinations appeared in the selected wins. The counts include 90 Rocket–Bomb swaps, 73 Rainbow Orb–Rocket swaps and two Golden Seeker pairs. Each Golden pair launched five assigned seekers, on turn 18 of level 331 and turn 11 of level 348. Direct damage events from the selected combinations named 32 obstacle or layer families, including Storm Bells, Reservoirs, fish capsules, Blossom Reels, Rain Coils and the separate Camera binding. [Counts for all 15 combinations](WinningComboSummary.json)

## What was measured

The verifier loaded the live M46 game assembly compiled by Unity 2022.3.62f3 into a .NET test process. Before each swap it inspected both pieces on the board. It counted a combination when two adjacent power tiles were swapped, the game accepted the move, one move was spent and the first emitted power plan matched the pair. Each recorded direct-damage family comes from that plan’s own step. Chained powers, cascade matches and ordinary power activations can cause additional damage during the same turn. The verifier compared the before and after fingerprints to the saved move and restored the full board checkpoint after each input. A successful ending required every goal to reach zero within the stage budget.

The route pool consisted of three archived standard/retry wins per level plus 93 earlier successful fresh-seed input histories. The verifier replayed all 393 routes and restored 6,278 checkpoints. Of those routes, 392 included at least one pair. The level 351 standard-seed win used individual powers only. Other level 351 routes supplied winning combinations for that stage. For each stage the verifier selected the eligible route with the greatest number of distinct pair types, then the most paired swaps, then the fewest moves. These are deliberately selected wins. Use the independent attempt sample to assess difficulty. [Verifier](Routes/Program.cs) · [Reproduction script](Routes/run.ps1)
