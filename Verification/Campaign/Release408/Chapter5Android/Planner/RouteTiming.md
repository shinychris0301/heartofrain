# Signed Android input and timing correlation

Build 408 `067e0f4b91245330591230c0cf0e1b1e9d23b885408de50ad9354c86a0de2a98`. The settled Android receipts cover **50/50 levels** and **749 accepted inputs**. The complete comparison includes the Android-assigned seed, the original Unity route hash, each tap or swap, grid and pixel coordinates, every move budget, and the saved first clear. Independent reading of the actual per-turn HUD screenshots matched **749/749 move counts**. The per-level checker recorded **0 discrepancies** and **0 unreadable receipts**. The original SHA-pinned routes and level-specific compiled playback traces are in [SignedAttemptRoutes.zip](SignedAttemptRoutes.zip), SHA-256 `db0e32ded1b18877556890a371910a297a13cdf9ca2059024cc0a9b4ab85e859`.

The recorded seed routes scheduled 16,250 presentation events. Each compiled event describes a model prediction. The signed app ran on one LDPlayer Android guest. Its evidence includes HUD screenshots, actual touch acknowledgements, recorded frames where available, and the final saved settlement. [Turn records, predicted intervals and observed timings](DeviceRouteTiming.json)

Across the Android recordings on 9 levels, the frame reader identified **143/148 visible move-counter transitions** from the accepted routes on those levels. It reads the 540 × 960 video at every encoded frame and verifies its PTS count. The other accepted gestures are backed by signed HUD screenshots. The move counter changes at the start of playback. The host can begin a gesture earlier while waiting for the board or Android input delivery. For the 707 turns that recorded separate delivery timestamps, 176 required a repeated input delivery before the counter acknowledged that turn.

| Level | Accepted touches | Filmed counter changes | Main / supplemental last PTS (s) |
| --- | ---: | ---: | ---: |
| 201 | 29 | 24 | 169.644 |
| 206 | 20 | 20 | 65.682 |
| 218 | 14 | 14 | 89.389 |
| 231 | 23 | 23 | 50.017 |
| 235 | 8 | 8 | 31.971 / 12.467 |
| 240 | 13 | 13 | 75.140 / 14.137 |
| 241 | 17 | 17 | 87.180 / 13.599 |
| 249 | 14 | 14 | 78.891 / 24.715 |
| 250 | 10 | 10 | 43.222 / 11.863 |

## Obstacle objective arrivals

For bloom, riverfish, spiketrap, the analyzer matched 73 collection groups to a sustained positive goal numeral change. The median time between the compiled arrival and the first sustained legible numeral was +0.033 s. The checker retains unrecognized values, simultaneous deliveries, terminal checkmarks, and clip cutoffs as separate cases in the turn records. Positive values can include the counter pulse or a flying sprite passing in front of the digits.

On level 201 turn 13, the move counter changes at PTS 78.923578 and the river-fish objective changes from 17 to 16 at 80.197167. The 1.273589 s observed interval differs by +0.003589 s from the compiled collection arrival. On turn 17, the fish visibly overlaps the goal icon at 109.567889. The next encoded frame at 109.601867 shows the sprites blended and the old count of 13. The following frame at 109.648933 shows 12. The visible interval from first overlap to the new count is 81 ms. Identical artwork obscures the precise instant the flying sprite disappears. There is no sustained visible empty interval. [Signed arrival frames](L201-T17-FishArrival.png) · [Counter close-up](L201-T17-GoalFrames.png) · [Manual measurements](ManualNumeralObservations.json)

The separate offline model checks cover all 50 authored seeds and 50 independently generated seeds. [Verification results](OfflinePlanAudit.json) · [Authored replay traces](AuthoredRoutes.zip) · [Verified editor worker and source hashes](OfflinePlannerSources.zip)

## Consecutive-frame arrival checks

| Level and turn | Goal count | Visible contact or impact (s) | First visible new number (s) | Recording evidence |
| --- | --- | --- | ---: | --- |
| 201, turn 17 | 13 → 12 | 109.567889, moving fish overlaps icon | 109.648933 | [Frames](L201-T17-FishArrival.png) |
| 218, turn 9 | 9 → 8 | 59.079189, moving fish overlaps icon | 59.179489 | [Frames](L218-T9-FishArrival.png) |
| 218, turn 11 | 5 → 4 | 68.326056, moving fish overlaps icon | 68.477033 | [Frames](L218-T11-FishArrival.png) |
| 231, turn 2 | 29 → 28 | 3.977944, gold impact flash | 3.977944 | [Frames](L231-T2-BloomArrival.png) |
| 235, turn 8 | 31 → 30 | 11.985144, objective impact | 11.985144 | [Frames](L235-T8-SpikeArrival.png) |
| 240, turn 10 | 6 → 4 | 58.016356, gold impact flash | 58.016356 | [Frames](L240-T10-SpikeArrival.png) |
| 240, turn 11 | 4 → 1 | 63.463722, gold impact flash | 63.463722 | [Frames](L240-T11-SpikeArrival.png) |
| 240, turn 4 | 7 → 6 | 21.457300, gold impact flash | 21.457300 | [Frames](L240-T4-BloomArrival.png) |
| 249, turn 14 | 1 → checkmark | 14.159433, gold impact flash | 14.159433 | [Frames](L249-T14-BloomCompletion.png) |
| 241, turn 13 | 14 → 12 | 62.424856, moving fish overlaps icon | 62.609289 | [Frames](L241-FishArrivals.webp) |
| 241, turn 14 | 9 → 8 | 70.434033, moving fish overlaps icon | 70.554978 | [Frames](L241-FishArrivals.webp) |
| 241, turn 14 | 8 → 7 | 71.300056, moving fish overlaps icon | 71.368589 | [Frames](L241-FishArrivals.webp) |

On level 241 turn 14, the measured 121 ms and 69 ms run from the first clearly visible overlap of the moving and fixed fish artwork to the first legible 8 and 7. On the first flight there are two visible fish eyes at 70.434033 s. The moving image overlaps the fixed icon at 70.516000 s with 9 still visible. The following frame shows 8 at 70.554978 s. On the next flight the fish rises over the counter at 71.269233 s, blends with the target at 71.300056 s, and the 8 remains through 71.334378 s. The following frame shows 7 at 71.368589 s. The overlapping art obscures the exact end of flight and onset of the HUD pulse. The measurements bound the time from first contact to the new numeral. The model-to-screen offsets of +1.405 s and +1.219 s also include the later physical approach. Turn 13’s grouped pair changed 14 to 12 within 184 ms of clear overlap. [Goal close-ups](L241-FishArrivals.webp) · [Flight and target context](L241-FishFlightContext.webp)

## Goal counter defects on build 408

The signed 249 terminal recording shows the Sculpture objective falling below zero. The signed level 250 film shows the Launcher reaching a check early, then displaying −1 from 19.311567 to 22.087011 seconds. Both saved win results are correct. Independent Unity replay isolated these two affected families in the 100-route overlap corpus. [Signed 249 terminal film](../L249-LastObjective.mp4) · [Signed 250 vault and HUD frames](../../Features/Chapter5/Timing/L250-Vaults.md) · [Goal ownership by family](FrozenGoalOwnership.md)

## Level 241 search recovery

The ordinary optimizer exhausted its time allowance on signed opening seed 3724124013. A separate search found a legal route of 18 moves out of 19. The regular board and playback worker independently replayed every input and reached zero remaining objectives. [Original optimizer report, witness and full playback](Deep241-3724124013.zip)
The settled signed Android receipt for level 241 records seed 2376577033 and 17 accepted touches.
