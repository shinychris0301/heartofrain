# Levels 1-16 tutorial verification

26 November 2026 follow-up. The four guided moves and the Hammer onboarding identified below are now implemented and tested on first entry and retry. [Current playtest and screenshots](../../Verification/Campaign/PlayerReview001_100/Tutorials.md)

17 November 2026. **Audit complete; tutorial implementation has confirmed gaps.** This review does not approve the earlier tutorials as equivalent to Level 17. No production runtime, level definition, artwork, gameplay mechanic or player profile was changed by this audit.

## Findings

| Level | Reference / current app | Result |
| --- | --- | --- |
| 1 | Reference forces the first match beside crates. The separate FirstStart practice lesson does not provide this on the campaign board. | Missing guided overlay/hand and required-swap restriction. An unrelated legal Android swipe is accepted. |
| 2 | No distinct guided opening in the retained opening/action trace. | App opens normally. No new tutorial inferred from absence of a recording. |
| 3 | No distinct guided opening in the retained opening/action trace. | App opens normally. |
| 4 | Reference explains spreading syrup, then forces a match on the existing patch. | App's floor introduction displays and blocks input correctly, but the subsequent highlighted/forced swap is missing. Unrelated Android swipe accepted. |
| 5 | Reference forces a square, then explains the created Lucky Snitch and forces its activation. | Both guided stages are missing. The local square creates a Rain Seeker and it can be tapped, but there is no spotlight/hand, required swap or second explanation/tap restriction. |
| 6 | No distinct guided opening in the retained opening/action trace. | App opens normally. |
| 7 | Reference has a Violets reveal/explanation. App uses the approved grass-green beds. | Existing timed introduction displays the proper local obstacle role, blocks play and resumes without spending a move. Its modal presentation/automatic advance differs from the reference reveal. |
| 8 | No distinct guided opening in the retained opening/action trace. | App opens normally. |
| 9 | No distinct guided opening in the retained opening/action trace. | App opens normally. |
| 10 | Reference forces a red match to teach the safe's color requirement. | App's safe role explanation works, but the guided color match/hand/spotlight is missing. Unrelated Android swipe accepted. |
| 11 | Reference has an Emerald reveal/explanation. | Existing timed emerald introduction displays, blocks input and resumes without a move. Presentation differs from the reference reveal. |
| 12 | Reference introduces the free Hammer, then targets the highlighted plain crate. | Partial: frame/caption, wrong-target rejection, free action and durable one-use receipt work. Level 17-style Discover/Explain/Free badge/tool-selection presentation is absent. Stock remains three, moves remain thirty. |
| 13 | App adds the approved covered-core role explanation. Retained reference opening already shows the board. | Existing supplemental introduction displays, blocks input and resumes without spending a move. Not certified as identical reference tutorial choreography. |
| 14 | App adds the approved opposing covered-core role explanation. | Same functional introduction checks pass; no claim that the reference has this exact extra modal. |
| 15 | App adds the vault/crate role explanation. | Same functional introduction checks pass; no forced opening inferred. |
| 16 | Reference reveals Ghost Box and explains adjacent matches. | Existing spirit-box introduction displays, blocks input and resumes without a move. Presentation differs from the reference reveal. |

Thus **Levels 1, 4, 5 and 10 need guided-action implementation; Level 12 needs the complete free-tool tutorial presentation**. Existing role introductions in Levels 4, 7, 10, 11, 13, 14, 15 and 16 function, but that is different from demonstrating full reference tutorial parity.

## Evidence and tests

- Sixteen reference opening captures are hash-verified against their campaign manifests in `ReferenceIndex.json`. OCR-assisted text review covers 519 distinct retained opening/before/after/entry images from Levels 1-16. Twelve primary tutorial candidates and six broader text matches were inspected; the broader matches include the Level 12 target instruction and unrelated loading/desktop text. OCR is a search aid, not proof that every possible tutorial is absent.
- Native Unity 2022.3.62f3: 99 baseline assertions, zero engine errors. These exercise every imported board, four-color policy, demonstrated opening moves, alternative legal swipes, Hammer target/one-shot behavior, introduction suppression on retries/already-started/completed levels, and foreground-only introduction timing.
- Existing native introduction regression: **755 assertions across 50 levels** for actual campaign selection, localized instructions and art/font bindings.
- Separate Android build: **zero Unity errors and warnings**, existing qualified Unity 6 clone, all build work/cache/output on E:.
- Physical realme RMX3938: **all sixteen boards loaded, 11 actual Android OS gestures, 5,222 sampled frames**. Actual HUD introductions are displayed through the same `ObstacleIntroductionRules.Plan` and `GameplayHUD.ShowObstacleIntroduction` path used by HomeLevelFlow. The fixture releases the temporary launch pause after the introduction completes, as its owning flow must do.
- Four unrelated legal swipes are accepted in Levels 1, 4, 5 and 10; the corresponding demonstrated opening swaps are then exercised from fresh isolated boards. Level 5's resulting Rain Seeker is tapped. Level 12's wrong/correct taps confirm the free charge and unchanged inventory/move count. Runtime errors, exceptions and retired-tile draws are zero.
- Installed audit APK hash: `9d6936c297f61e750b9ce65c0364d92eb4839974c3439c8fa9aecebf34f54c12`. Source/clone hashes for the actual runtime and introduction files are in `Findings.json`.

Results: `Verification/Evidence/GoldenHeart/Review426/Comparison.html`, `Findings.json`, `Phone/DeviceChecks.json` and `Phone/InstalledReceipt.json`. Audit completion is explicitly labeled `AUDIT_COMPLETE_WITH_GAPS426`; it is not a claim that the tutorials pass.

## Scope and next implementation

The isolated fixture does not perform a fresh profile-to-Home launch, modify the real player's progress, or clear sixteen complete levels. Later refill/cascade rules, exact Lucky Snitch behavior, reference character/reveal artwork and tool-unlock progression are not certified. Reference tools are visibly locked before their introductions, while the local test inventories contain all four tools; no unlock schedule was invented or changed during this review.

Implement a shared spotlight/hand and accepted-action gate for the observed Level 1/4/5/10 gestures, then the second seeker explanation/tap stage in Level 5. Reuse the Level 17 presentation components for Level 12 while retaining its existing durable free-use receipt. The retained Hammer captures establish a free-tool introduction followed by highlighted targeting; they do not establish every intermediate explanation tap. Match that observed sequence rather than adding extra confirmation taps solely to copy the Ram flow. Verify wrong input, pause/resume, reduced motion, restart/retry, stock and move costs independently from the explanatory modals. Preserve the approved boards, mechanics, tile identities and Level 17 behavior.

New files are audit-only: native verifier and editor compile-check host under `Unity/Assets/HeartOfTheRain/Verification/Editor`, plus `Verification/Tools/Review426`. The temporary audit package is `com.heartoftherain.review426`; remove it after collecting evidence, preserving the main game and current owner-review preview. No Level 18 work or RuStore release is started.
