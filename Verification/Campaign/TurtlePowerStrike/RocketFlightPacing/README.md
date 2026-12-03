# Rocket flight speed during Turtle chains

Build 399 stretched the last half-cell of a Rocket's flight across the entire wait for a falling tile. An authored half-cell took about 36 ms at 14 cells per second. During a Level 138 Bomb chain, the same half-cell took about 1.77 seconds. The heads moved at 0.28 cells per second, about 2% of their authored speed. A previous check counted changing positions and missed the crawl. The packaged build 399 source matches the implementation measured in the earlier realme replay. [Earlier realme replay and sampled flight](../SuccessiveRockets138/README.md) · [Build 399 source audit](../../Release399/PackagedGameplayFix.json)

Each visible pass now uses the authored flight time. When its lane has a clearance gap, the head and exhaust fade together and resume at full speed near the scheduled impact. The other direction uses its own clock. Ignition stays tied to the original activation, and contact effects, hit order and falling-tile arrivals keep their scheduled times. The Level 51 reference shows a fast later pass hitting after a surviving tile has entered its lane. [Rocket timing](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/TurtlePowerPlayback51.cs) · [Presentation](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [Retained reference chronology](../../Chapter2Reference/Level51Review/ReferencePowerTiming51/TwoHorizontalRockets/DoubleRocketFallingRehit.md)

## Unity verification

The native simulation sampled drawn Rocket heads and exhaust at 60 and 120 Hz. The 60 Hz build 399 baseline found sustained slow flight on 37 of 114 lanes, with a longest crawl of 2.05 seconds. The revised playback found zero sustained slow flights across 228 lane checks. It also found zero mismatched exhaust, duplicate heads, reversed heads or delayed-contact misses. All 18 fixtures retained their prior playback durations and settled board fingerprints. [Native results](NativeResults.json)

The paired-Rocket regression verifies that the clear direction moves at its authored speed, the other direction has no head or exhaust during its clearance gap, and the resumed head, exhaust and impact reach the falling tile together. [Regression](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/SuccessiveRocketPlaybackVerification.cs)

The visible-speed range was 13.9996–14.0014 cells per second across the 60 and 120 Hz samples. All 884 checked impact poses aligned the Rocket head, exhaust and hit effect. The campaign chain audit also passed 2,270 scenarios across all 150 levels. [Native results](NativeResults.json)

## Physical-device comparison

The realme Note 60x on Android 16 replayed two Level 138 routes using actual taps and swipes in a separate QA package. The 399 and revised modes used identical boards, input, launch and phase clocks. Each pair reached the same settled board. Both production save hashes matched before and after the isolated test. [Device results](PhoneResults.json)

- The Bomb and sibling Rocket chain measured **0.2825 cells per second** at its slowest in build 399, including 0.70 seconds of crawl during the Turtle roll. The revised pass measured **14.0 cells per second** whenever the head was visible. [Bomb-triggered Rockets](Level138-Bomb-Siblings-Rocket-Pacing.mp4)
- In the two-roll, four-Rocket replay, the slowest visible head rose from **0.6043 to 14.0 cells per second**. Visible heads stayed at their authored speed through the second roll. [Two Turtle rolls and four Rockets](Level138-Two-Turtle-Rolls-Rocket-Pacing.mp4)

Signed build 400 includes the tested source. The realme upgraded from build 399 with both saves intact and opened Home with Level 138 ready. [Installed build](../../Release400/README.md)
