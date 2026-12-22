# Visible-board play on the three configured seeds

The goal-aware player won **355 of 1,800 attempts (19.7%)** and cleared 39 of 50 levels at least once. The earlier scoring policy won 210 of 1,800 (11.7%) and cleared 35 levels. Every attempt ended with all goals complete or with the original moves exhausted. [Per-level outcomes](ConfiguredOutcomes.csv) · [Native traces](ConfiguredSummary.json)

**No clears in 36 goal-aware attempts** — 252, 258, 260, 264, 269, 271, 276, 277, 280, 283, 291. **One to three clears in 36** — 255, 256, 272, 273, 278, 279, 282, 285, 288, 289, 292, 295, 300. The CSV lists the objectives most often left on each board. A separate deterministic replay cleared all 150 level/seed combinations. These samples measure friction for these two automated players. Human success rates require observation of people playing. [Verified model clears](../NativeVerification.json)

Each policy played 12 attempts on each of the standard, first retry and second retry seeds. Three scoring styles each received four independent tie-break seeds. Both players considered legal taps and both directions of a swap. They committed to the current move before the production Unity model resolved hits, cascades or refills. Only ordinary board inputs were available. All trials, including losses, retain their inputs and remaining goals. [Trial records](ConfiguredTrials.zip) · [Replay witnesses](ConfiguredWins.zip)

The prior policy rewards power use, four-tile patterns and contacts with nearby obstacles. The goal-aware policy distinguishes lines of five, T/L shapes, lines of four and squares. It can save a power for a nearby combination and favors exposed targets, remaining obstacle layers, matching cabinet lights, and moves that actually spread paint or clear soil. It scores visible Rocket lanes, Bomb squares and Orb colors. It estimates the benefit of a Seeker or multi-power conversion without predicting individual flight destinations, replacements or later cascades. Both receive the legal gesture list and recognize matches systematically. [Goal-aware scoring](VisibleGoalStrategy.cs) · [Prior scoring](../../Chapter4/PlayerReview/ChapterFourPlayerProbe.cs)

The trials produced 80,079 accepted moves and no model or input faults. The replay archive contains the first observed winning trajectory for each of 40 boards with a success in either cohort. Selection prefers a standard seed, then the goal-aware policy. Each witness replay checked its terminal fingerprint and restored every turn from a serialized checkpoint. [Witness selections](ConfiguredSummary.json)

## Results by level

The last column reports goal-aware wins on the standard, first retry and second retry seeds respectively. Each has 12 attempts.

| Level | Moves | Prior | Goal-aware | Wins by configured seed |
| ---: | ---: | ---: | ---: | --- |
| 251 | 25 | 19/36 | 17/36 | 6 / 5 / 6 |
| 252 | 22 | 0/36 | 0/36 | 0 / 0 / 0 |
| 253 | 18 | 9/36 | 16/36 | 8 / 7 / 1 |
| 254 | 22 | 10/36 | 19/36 | 10 / 2 / 7 |
| 255 | 21 | 0/36 | 1/36 | 0 / 1 / 0 |
| 256 | 27 | 1/36 | 2/36 | 1 / 1 / 0 |
| 257 | 21 | 1/36 | 7/36 | 1 / 0 / 6 |
| 258 | 18 | 0/36 | 0/36 | 0 / 0 / 0 |
| 259 | 27 | 3/36 | 4/36 | 1 / 0 / 3 |
| 260 | 23 | 1/36 | 0/36 | 0 / 0 / 0 |
| 261 | 40 | 36/36 | 36/36 | 12 / 12 / 12 |
| 262 | 18 | 5/36 | 10/36 | 4 / 5 / 1 |
| 263 | 20 | 3/36 | 10/36 | 0 / 7 / 3 |
| 264 | 24 | 0/36 | 0/36 | 0 / 0 / 0 |
| 265 | 23 | 0/36 | 5/36 | 0 / 3 / 2 |
| 266 | 20 | 20/36 | 30/36 | 11 / 12 / 7 |
| 267 | 20 | 8/36 | 8/36 | 3 / 4 / 1 |
| 268 | 20 | 0/36 | 8/36 | 5 / 2 / 1 |
| 269 | 25 | 0/36 | 0/36 | 0 / 0 / 0 |
| 270 | 26 | 4/36 | 6/36 | 1 / 4 / 1 |
| 271 | 26 | 0/36 | 0/36 | 0 / 0 / 0 |
| 272 | 24 | 1/36 | 1/36 | 0 / 0 / 1 |
| 273 | 21 | 2/36 | 3/36 | 1 / 2 / 0 |
| 274 | 24 | 17/36 | 27/36 | 11 / 6 / 10 |
| 275 | 27 | 3/36 | 9/36 | 1 / 4 / 4 |
| 276 | 24 | 0/36 | 0/36 | 0 / 0 / 0 |
| 277 | 22 | 0/36 | 0/36 | 0 / 0 / 0 |
| 278 | 22 | 1/36 | 1/36 | 0 / 1 / 0 |
| 279 | 24 | 5/36 | 2/36 | 0 / 1 / 1 |
| 280 | 23 | 0/36 | 0/36 | 0 / 0 / 0 |
| 281 | 28 | 12/36 | 34/36 | 12 / 11 / 11 |
| 282 | 24 | 1/36 | 3/36 | 2 / 0 / 1 |
| 283 | 18 | 0/36 | 0/36 | 0 / 0 / 0 |
| 284 | 22 | 2/36 | 7/36 | 6 / 0 / 1 |
| 285 | 23 | 1/36 | 1/36 | 0 / 1 / 0 |
| 286 | 19 | 8/36 | 18/36 | 7 / 7 / 4 |
| 287 | 22 | 2/36 | 12/36 | 3 / 5 / 4 |
| 288 | 24 | 0/36 | 1/36 | 1 / 0 / 0 |
| 289 | 22 | 1/36 | 3/36 | 1 / 1 / 1 |
| 290 | 24 | 2/36 | 5/36 | 1 / 4 / 0 |
| 291 | 24 | 0/36 | 0/36 | 0 / 0 / 0 |
| 292 | 22 | 5/36 | 1/36 | 1 / 0 / 0 |
| 293 | 18 | 4/36 | 8/36 | 4 / 3 / 1 |
| 294 | 25 | 3/36 | 4/36 | 3 / 1 / 0 |
| 295 | 23 | 2/36 | 3/36 | 0 / 2 / 1 |
| 296 | 26 | 8/36 | 9/36 | 6 / 1 / 2 |
| 297 | 20 | 4/36 | 11/36 | 5 / 0 / 6 |
| 298 | 20 | 3/36 | 6/36 | 0 / 5 / 1 |
| 299 | 24 | 3/36 | 4/36 | 0 / 1 / 3 |
| 300 | 24 | 0/36 | 3/36 | 3 / 0 / 0 |

Use `publish_configured.py --check` with the project Python environment to verify the retained results. To repeat the experiment, run `run.ps1` for the prior policy and `run.ps1 -GoalAware` for the informed policy, then run `publish_configured.py` to record the new Unity log hashes. The runner stages the production sources into an isolated E: project. [Runner](run.ps1) · [Publisher](publish_configured.py)
