# Review 413 — Connected grass-green Level 7 flower beds

16 November 2026. Owner requested correction of the obstacle spacing and a grass-green bed design while reviewing Level 7. Level 8 has not started.

The old 64px bell-flower cut-outs contain transparent margins, exposing the board between neighboring obstacles. Merely enlarging them would overlap the leaves irregularly. Level 7 now uses full-cell foliage quads with continuous world texture coordinates, external contour rounding and a small boundary bevel. Shared edges and four-cell intersections have no gaps or repeated internal border. Only Level 7 opts into this presentation; the older artwork remains available for the later, unreviewed levels.

The objective/intro artwork uses the same green bed texture. Individual green leaf chips replace the stationary purple petal/glow image. They rotate, descend and fade over 0.82 seconds, remain board-masked, and use two chips per cell for broad clears or three for small contacts. Late-contact effect history is retained long enough without changing turn timing. Removed bodies still retire at the existing contact deadline. A HUD icon invalidation fix ensures a retry binds the new icon rather than retaining a destroyed board's sprite.

The 9×10 full board, 30 moves, 63 one-hit targets, seed 802403, four regular colors, adjacency/power contacts and level JSON are unchanged. The Level 7 data SHA-256 matches the pre-art Review 412 baseline. No inventory, economy, settlement, server catalog or replay-worker deployment changed.

Validation:

- Native Unity 2022.3.62f3 model regression: 538 checks; all eleven checked moves clear exactly 63 targets with 19 moves left. Invalid swaps, checkpoints, adjacency and controlled Rocket/Bomb/Rain/Golden contacts retain their previous results.
- Native production-shader GPU readback on RTX 5060 Ti: 77485 assertions, 39044 join samples, eight coverage shapes. Shared edges/junctions remain opaque and green; cleared holes and external corners follow the actual visible cells. Leaf positions descend about one cell between 0.20s and 0.70s, then retire.
- Final B APK physical realme: 2661 sampled frames; one real Android reference swipe and a separate eleven-action handler route at normal playback speed. Zero managed errors/exceptions, old flower SpriteRenderer frames, invalid/overdue bodies, Violet motion or goal/HUD mismatch. Mesh cell counts match the timed body list throughout. Retry returns to 30 moves / 63 targets with the matching icon.
- Dedicated LDPlayer instance 3: final explicit Activity-launch rerun passes the same checks over 2697 frames, including a fresh Android OS first swipe and retry. Default emulator instance 0 was not touched.
- Physical realme additional manual run: all eleven checked actions executed through Android touch gestures, finishing at 19 moves / zero targets. Captured the actual won board in Phone/FinalOS.png. This is a deterministic route check, not human difficulty certification.

The asynchronous automatic Final.png capture coincided with the QA retry, so it shows the new opening. Those raw pixels are curated as AutoRetryFrame.png and are not presented as a won-board image. CaptureNotes.json records the mapping. The separate physical touch run supplies the winning image. LDPlayer lacks the monkey shell binary; the host launcher now uses the explicit Activity, removes old QA completion reports before launch, and the collector refuses a pass unless it issues a fresh OS gesture. The final rerun passes these guards.

Final artifact: E:\HOTR_BuildTemp\Review413\GoldenHeart_GameplayReview413B.apk. Separate package com.heartoftherain.review413, version 0.9.170-review413 / code 1, development/debug certificate for review, zero build errors/warnings. SHA-256: 8716738f34c5c0129e40f9b3bd8bdd58f40cbe2d8f0e3b64a57b7eaed86e8e9a. BuildB/SourceReceipt.json confirms the changed runtime/art files match the built clone. The wrapper restored the clone's production guards and settings.

The phone retains only the newest Level 7 manual preview, with no automatic moves or timeout. Superseded review411/review412 phone previews and completed review412/review413 emulator probes were uninstalled. The main app remains 0.9.170 / code 337 and its profile was not touched.

Changed production files: M47/Runtime/ConnectedGrassBed413.cs, GameplayScreen.cs, GameplayHUD.cs; M46/Runtime/BoardPresentation.cs and M46AtlasBank.cs; Gameplay/Art/Review413 resources and provenance. New native verification, host build/device tools, source receipts and curated evidence accompany them. Existing asset GUIDs and level definitions are preserved.

Remaining reference gaps: the opening and first four goal counters agree, but later refill choices diverge (six cells in the second settled refill) and the fifth reference swap is rejected locally. Exact hidden refill/power policy and forced tutorial/tool gating remain under review. This visual correction does not claim complete Match Villains parity. Stop for the owner's Level 7 review.

Comparison: Verification/Evidence/GoldenHeart/Review413/Comparison.html.