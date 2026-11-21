# 401 - Obstacle reference parity review

15 November 2026. Owner requested comparison of obstacle design, function, effects, destruction and debris. This review uses retained native Match Villains footage, identified version 7315, and the actual M46/M48 runtime. It does not claim access to the reference game's internal code or exact parity from endpoints.

## Outcome

Confirmed role gaps: native eggs fall, while ours stay fixed; native lasers intercept falling powers, while ours are only hit-point blockers. A third architectural gap is Level 49's crate covers over hidden contents. Cosmetic replacement alone cannot repair those puzzles.

Source corrections in this pass: original matching Spirit Box closed/open chest states replace the flat medallion and erroneous broken-frame open binding; final retirement fades the intact chest. Egg break now throws separate shell pieces on masked ballistic paths, with bounded fade and a short contact glint. First-hit egg resources are prepared in advance.

Falling eggs and leftward laser interception are implemented as **inactive per-level candidates** for Levels 41 and 30. Saved definitions without those flags keep their old rules. Model and playback use one fall-policy function; the detached playback worker now preserves those policies. Laser removals carry model-owned contact events, complete snapshots and resource dependencies; they do not activate powers, charge extra moves or grant rewards. Laser rays and interception flashes are board-masked. The isolated verification scene generates its mask from its explicit override; release masks are unchanged.

The installed main APK, hosted catalog, live level JSONs, moves, targets and real player saves were not changed. The active M48 visual binding and runtime effects **are changed in project source**. This is a component review and tested candidate implementation, not a claim that all eight obstacle families are already redesigned or mechanically identical.

## Verification

- Native Unity 2022: PASS_OBSTACLE_PARITY401_CANDIDATE, 117 checks.
- Fifty current-campaign diagnostic trials: 0 faults. These are invariant checks, not human balance tests.
- Sixteen comparative egg trials: 0 faults. Same four seeds and two forward-only policies per mode; the candidate is not selected by changing the opening board, moves or targets.
- Thirty opt-in trials across all ten affected boards, including the combined egg/laser board: 0 faults. These trials do not promote those definitions into the campaign.
- Controlled laser cases: crossing power removed at the left ray without activation; gems, non-crossing powers, right-side powers and legacy definitions remain unaffected. Timed playback and pure resource planning are checked.
- Android: LDPlayer: PASS_OBSTACLE_DEVICE401; 11 samples; 0 errors / 0 exceptions.

See [comparison and native media](../../Verification/Evidence/GoldenHeart/Review401/Comparison.html), [model checks](../../Verification/Evidence/GoldenHeart/Review401/EggCandidateChecks.json), [reference hashes](../../Verification/Evidence/GoldenHeart/Review401/Reference/Index.json) and the final Android build receipt in the same evidence folder.

## Obstacle findings

## Crates

Single-cell damage gate, adjacent matches and power contacts; reinforcement changes the number of hits.

Reference: broad orange bevels and a horizontal reinforcement stage. Current: fine-grain wood and diagonal blue straps. Stage silhouettes and material density differ.

Current has independently moving wood pieces, plus a precomposed final burst. The burst and the new straps do not consistently describe the same structure.

OPEN: simplify the two intact stages and make lost reinforcement a separate, readable piece. Gravity/contact equivalence needs a controlled comparison; do not infer it from the goal count.

## Violet patches

Removable plant obstacle; multi-hit patches should communicate remaining cover.

Reference: a low, dense carpet of purple flowers. Current: separate upright bouquets with more empty space; the two-hit cover state is subtle.

Current petals are a single cluster image expanding/fading in place. This lacks the independent flower/petal motion visible in the reference.

OPEN: low patch silhouette, clear cover removal, and individually moving petals.

## Safes

Large color-phase objective producer, rather than a simple hit-point block.

Reference prioritizes the dial, phase color and remaining quota. Current ornate gold enclosure competes with those cues.

Current uses phase overlays and a central glint. Its large opening/reveal transitions need closer visual staging.

OPEN: simplify decoration and strengthen phase feedback. Existing phase quotas/reveal payloads are authored adaptations; native equivalence is unproven.

## Emerald pillars

Shared multi-cell obstacle shortens from the end while keeping its anchor.

Reference: clean luminous rods and a readable grinder/socket. Current: stronger saturated facets and a small base. The same art is stretched for several variants.

The current shatter is a precomposed stamp. It scales/fades near the tip rather than dispersing as independent chips.

OPEN: readable base, quieter shaft and physical chips. Multi-contact deduplication and special cased variants remain qualified.

## Spirit Boxes

Reusable spirit emitter: opens, sends a spirit toward the goal, recloses; retires when its shared objective ends.

Confirmed mismatch: a flat medallion was used as the closed box, and the open state pointed at the broken-frame texture. New original ivory/teal chest states now express closed versus open.

The existing rising spirit flight is retained. Final retirement now fades the intact open chest instead of showing the old broken medallion.

CORRECTED IN SOURCE / PREVIEW: closed/open/retirement artwork. OPEN: native release quotas and timing. Local six-spirit cap, Level 33 override and Level 39 global bank release are adaptations, not proven universal rules.

## Lantern cabinets

Opening hit exposes four collectible bulbs, followed by bulb releases; shared 2x2 footprint.

Confirmed readability gap: native closed shutters hide the bulbs; our closed glass doors already display four lamps. The extra opening hit is therefore poorly explained. Native bulbs have distinct colors; our four lamps are all cyan.

Our R1 opening and final-clear clips exist, with separate bulb flights; they need to match an opaque closed-state design.

OPEN: opaque closed artwork, stronger open-to-four-bulb transition. Native color-targeting and contact policy are explicitly unverified in the retained records; keep them as test questions.

## Lasers

Confirmed: a leftward beam between the emitter rows removes a falling power-up at crossing without activating it. Ordinary gems pass through.

Current campaign has a three-hit lock body but no beam. It does not communicate the hazard role.

Candidate now renders a thin masked red beam, intercepts at the swept crossing and adds a brief flash; no board-wide power activation or reward is produced.

IMPLEMENTED AS INACTIVE CANDIDATE: controlled positive and negative cases plus playback timing. Current live level rules remain unchanged. Stationary powers, Atlas relocation and other unseen behaviors are not assumed.

## Rainstone Eggs

Confirmed: intact eggs fall into cleared spaces. They remain unswappable. Breaking an egg opens a cell; the clips do not prove a universal power-up hatching rule.

Existing ivory/gold/violet artwork is retained. The current campaign keeps eggs stationary, so the same move produces a different refill puzzle.

Corrected: six separate shell assets on ballistic arcs, bounded fade, board masking and a short contact glint. Dense hits use three chips per egg.

SHELL EFFECT CORRECTED IN SOURCE. FALLING IMPLEMENTED AS INACTIVE CANDIDATE: Level 41 retains geometry, colors, moves and targets, changing only its gravity flag. It uses our existing diagonal-feed policy; native diagonal behavior has not been isolated. The checked candidate route clears in 14 actions; this is not human balance certification.

## Underlays and layered content

Native floor coverage and removable soil are different roles; the current app has separate coverage and soil rules. Reference floor/soil action windows were reviewed and are retained under Reference with an UnderlayIndex.json. Exact spread/contact equivalence and material-specific soil breakup remain open.

Level 49 currently represents exposed eggs and separate crates after an approximated opening. Reference crate covers conceal content and participate in the reveal sequence. This requires cover/content state, correct hit routing, saved-state compatibility and reveal playback. Increasing crate HP is not a replacement for that system.

## Next corrections and limits

Review the new Spirit Box at cell size, then correct the crate component with broad reinforcement states and matching material fragments; follow with opaque cabinet opening states, independently moving Violet petals and Emerald chips. Promote gravity/laser flags only after all seven egg and four laser levels pass saved-attempt, target and route tests. Quotas/contact caps, Safe reveal variants and cabinet color targeting need isolated native observations; unproven rules are not silently generalized.

Reference dispatch/video alignment is approximate. A native first move clearing more eggs is not a controlled comparison when its opening tile positions differ. Both the native and local Level 41 use four active colors; six-color claims are incorrect. The egg footage does not establish automatic power hatching. The implementation also handles swept diagonal descent; the native clip establishes vertical crossing only. Candidate laser introduction text still needs a localized hazard warning before promotion. Human difficulty and full reference parity remain open.

## Initial verification failures

The initial D run exposed an unsupported synthetic mask shape, which caused a constructor failure followed by rendering exceptions. The fixture now uses a supported full 9x10 geometry and has a native Unity mask assertion. D/E also sent a Level 23 swap before the free opening Axe finished; the driver now waits for pending opening actions and CanAct. These were isolated verification setup/driver faults. The archived LDPlayer_InitialD and LDPlayer_InitialE reports remain available; only the final F result is used for the Android pass.

## Files and provenance

- M46 runtime: BoardModel, LaserBarrier401, BoardPlayback, BoardPresentation, M46AtlasBank and both local cascade copy helpers.
- M47 runtime: GameplayScreen and PlaybackPreparationJob79.
- M48: EffectResourcesPure and M48Chapter01Boards visual binding.
- New original art: Gameplay/Art/Review401/Resources/HOTR_Obstacles401, with preserved alpha, unique new GUIDs and bounded 128/256 texture imports. Existing asset GUIDs remain.
- Inactive definitions: Verification/Candidates/Level41_FallingEgg401.json and Level30_LaserBarrier401.json.
- Native checks: Verification/Editor/ObstacleParity401Verification.cs and ObstacleFixtures401.cs.
- Reproducible extraction/build/report tools: Verification/Tools/Review401. QA build changes are restricted to the E: clone and its exact debug package; production build guards/settings are restored by hash.

The imagegen skill created original shell and chest artwork in the project's approved palette; native reference sprites were not imported into the game. Generated results were copied into E: before use. All project/build/temp/log/APK paths for this review use E:.