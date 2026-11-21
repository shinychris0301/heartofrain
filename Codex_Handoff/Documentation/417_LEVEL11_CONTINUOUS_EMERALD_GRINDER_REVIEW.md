# Review 417 — Level 11 continuous emerald pillars

16 November 2026. Owner approved Level 10 and requested the Level 11 obstacle design/function/role review and a phone test APK. The owner's subsequent feedback identified a stretched, disconnected appearance. Final preview B replaces the separate cap/shaft with one continuous rod authored at long-pillar proportions. It passes native, realme and dedicated LDPlayer checks and is installed on the phone in manual mode. Stop at Level 11 for review; Level 12 has not started.

## Reference and role

The retained native L011 record has nine columns, ten rows, 86 active cells, 30 moves and five vertical emerald pillars in columns 2–6. Their fixed grinders occupy the bottom stepped row. The reference attempt used RocketV at (0,5), TNT at (7,4) and Orb at (1,1). Approximate visible pillar heights after its first three actions are 8/10/10/10/9, 6/7/7/7/6 and 5/7/7/7/6. These are cap-row observations, not an internal HP trace.

Review of seconds 55–61 of the retained 13:02:21 video segment shows the crystal feeding downward into fixed bottom grinders and fragments emitted at those bases. Our vertical presentation lacked that base and used a scaling/fading shatter stamp near the tip. The model already represented a shared, anchored multi-cell obstacle: nearby matches and power contacts remove sections, one activation touching multiple shared cells counts once, cleared upper cells refill, and only removing the complete pillar reduces the five-pillar objective. Those rules were tested rather than replaced with an invented contact cap.

## Exact rendering cause and correction

The first component atlas had a shaft rectangle 238×526 pixels (2.21:1 height/width). Drawing it about 9.255 cells high and 0.82 cells wide created roughly 5.1 times more vertical than horizontal texture scale. A separately painted cap also introduced a visible color/facet seam. Cropping that stretched shaft during later shortening did not solve its initial distortion.

Final B uses a new continuous crystal including its pointed top. Its source texture is 1145×1374, with the tight rod region (523,38,99,1296) in Unity bottom-left pixels. Runtime width remains 0.82 cells. Both axes use exactly 99/0.82 source pixels per cell. At the opening, 9.63 cells of the rod are visible; the lower source pixels are hidden in the grinder. Every hit changes only the bottom crop while the top and facets keep their native proportions. There is no separate cap join, repeated segment, squeezing or anisotropic scale. GPU checks verify equal horizontal and vertical texel density at all ten remaining heights.

A compact stone/teal/brass grinder with visible teeth remains fixed at each anchor. Five independently moving/rotating green chips are emitted from its mouth per contact and fade within a bounded 0.80-second lifetime. They remain board-masked. A derivative-aware alpha shader limits the soft fringe to an antialiased screen edge. The last tiny rod section now retires when it is fully inside the base, fixing the three sampled below-board overrun frames caught on both devices in preview A. The base then fades and retires. Animation callbacks mutate no model/profile/rewards.

The new presentation is enabled only for Level 11. Later Emerald, Amethyst and cased/horizontal variants keep their approved settings until their own reviews. The objective uses the matching crystal icon and still displays five pillars, not fifty HP units. The localized first-encounter card explains nearby matches/powers, feeding into the grinder, whole-pillar goals and refill. Existing header/footer, regular tiles, boosters and gameplay economy are unchanged.

## Data and compatibility

Aligned the 33 observable ordinary reference slots (27 changes within those known slots). The three positions occupied by starters in the reference use green placeholders in the ordinary unaided opening; the separate reference fixture restores the three recorded powers. Geometry, 30 moves, five ten-section pillars, seed 281011 and refill spawn lanes remain unchanged. The exact prior JSON is retained in HOTR_LegacyLevels417/C01_L011 and resolved by VersionedLevel117 for existing attempts. Source meta GUIDs were preserved; no hosted catalog or backend deployment occurred.

## Verification

- Native Unity 2022.3.62f3: PASS_LEVEL11_NATIVE417, 2,084 assertions. Includes current M48 binding, all ten GPU height stages, opaque bodies/bases, equal texel scale, 100-frame final-retraction bounds, finite moving base debris, shared-cell hit deduplication, exact old definition resolution and partial checkpoint restores. The unaided diagnostic route clears all fifty sections/five pillars in 13 actions with 17 moves left.
- Existing floor transport: PASS_FLOOR_TRANSPORT409_NATIVE, 2,204 assertions. Saved definitions: PASS_VERSIONED_LEVEL117, 765 checks. This is compatibility coverage, not fifty Android level playthroughs.
- Physical realme final B: PASS_LEVEL11_DEVICE417, 4,243 sampled frames; 3,872 base frames, 1,607 chip frames and 3,258 partial-height frames. Exactly fifty sections and five completed pillars; zero managed errors/exceptions, old body/shatter draws, bounds violations, mesh mismatches or HUD mismatches. Clear and retry pass.
- Dedicated LDPlayer final B: PASS_LEVEL11_DEVICE417, 4,049 frames; 3,676 base frames, 1,592 chip frames and 3,256 partial-height frames. Same exact accounting and zero violations/errors; clear and retry pass.

Each Android run uses a fresh OS first ordinary gesture and a separate OS swipe on the three-starter checkpoint, followed by a fresh unaided checked-handler clear at normal playback speed. This does not claim thirteen OS gestures or human difficulty certification. The phone opening, shortened state, falling chips and final manual opening were visually inspected. Android uses the existing qualified Unity 6000.3.27f1 QA clone; no engine/SDK upgrade was made.

## Remaining reference differences

In the controlled three-starter local case, the first recorded swipe leaves heights 8/10/10/10/8 versus approximately 8/10/10/10/9 in the reference. Later refill/power spawns differ; the third same-coordinate reference input is rejected locally. Exact later cascade/refill and power-equivalence remain unproven. The introduction is informational; reference forced tutorial/tool-lock timing is not certified. The aided reference's clear length is not directly comparable to the unaided diagnostic clear. No fabricated rule change was used to force screenshot equality.

## Installed build and scope

Final APK: E:\HOTR_BuildTemp\Review417\GoldenHeart_GameplayReview417B.apk. Package com.heartoftherain.review417, label Golden Heart - Level 11 Test, version 0.9.170-review417/code 1. It is a separate E:-based debug-signed review build, not a RuStore release. SHA-256: 3c7e2557e5150c69414c858f1e904d7fe0f7ab6ad9a9db28c4fd731e16aa06d5. The installed phone base.apk hash matches. Unity build reports zero errors/warnings; pre-existing Gradle library/manifest warnings are unchanged. SourceReceipt verifies thirteen final production code/data/art/shader inputs against the build clone. Build settings and guards were restored; project/build/cache/log/APK work remains on E:.

The phone was left at an untouched manual Level 11 opening with zero accepted owner inputs, no automatic play and no timeout. It left ADB afterward, so removal of the superseded phone Level 10 preview is deferred. The completed dedicated emulator preview was removed. Production app/profile, backend catalog, default emulator and other projects were not modified.

Changed production files: M46/Runtime/BoardPresentation.cs and new EmeraldColumns417.cs; M48/Runtime/AdvancedObstaclePresentationPure.cs; M47/Runtime/GameplayScreen.cs, GameplayHUD.cs and new EmeraldColumnVisual417.cs; M47/Data/Levels/C01_L011.json; App/PreLevel/Runtime/ObstacleIntroductionRules.cs; App/Profile/Runtime/VersionedLevel117.cs; new Resources/HOTR_LegacyLevels417 and Gameplay/Art/Review417. Tests/tools: LevelElevenEmerald417Verification.cs and Verification/Tools/Review417.

Evidence: Verification/Evidence/GoldenHeart/Review417/Comparison.html, Sources.json, ArtPrompt.txt, RodPrompt.txt, NativeChecks.json, NativePillars10/5/1.png, Phone/DeviceChecks.json, LDPlayer/DeviceChecks.json, Phone/ManualOpening.png, Phone/InstalledReceipt.json, BuildB/BuildReceipt.json, BuildB/SourceReceipt.json, Cleanup.json and PreflightA. Only final B is the current phone candidate.
