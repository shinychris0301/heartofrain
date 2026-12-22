# Existing reward-screen checks

The original Prize Wheel and the wheel using the shared chest both passed 238 live Unity checks. In both runs the wheel stopped after 5.20 seconds, held the winning segment for 0.45 seconds and displayed the award for 2.40 seconds. Reduced motion displayed the award for 1.45 seconds. The tests also exercised early repeat taps, paid spins, pause and close, narrow layout, and insufficient coins. [Original timing](Baseline/SpinTiming.txt) · [Shared timing](Wheel/SpinTiming.txt) · [Wheel receipt](Wheel/PlayMode.txt)

| Unity 2022.3.62f3 Play Mode fixture | Result |
|---|---|
| Automatic Daily Gift at 393 × 852 | 75 checks passed. [Receipt](Daily/DailyGift_Launch_Checks.txt) |
| Automatic Daily Gift at 360 × 800 | 75 checks passed. [Receipt](DailyNarrow/DailyGift_Launch_Checks.txt) |
| Manual Daily Gift calendar | 2,884 checks passed across 30 language and size combinations. [Native report](Calendar/Native_Review.json) |

The automatic tests check all seven grants against the actual sprite and quantity, including both day-seven rewards. They also cover the first-open gate, a blocked rapid tap, live flash and rays, a settled reduced-motion award, dismissal and persistence. The calendar run checks that a confirmed claim opens the chest, acknowledgement returns to the collected calendar, and Done returns to Home. [Original run outputs and full-size screenshots](E:/HOTR_BuildTemp/SharedRewardChests/Legacy)

The connected local probe passed 58 checks across eight Daily Gift claims, including an interrupted claim recovered from disk. [File-profile receipt](Connected/Native_Play_Checks.json)

The managed HTTP gameplay fixture’s localhost gateway rejected its archived replay worker at startup because its level catalog differs from the current backend catalog. The managed wallet and journal path remains unverified in this run.
