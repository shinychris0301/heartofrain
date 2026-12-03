# Level 51 Turtle power-up review

**Build051G4 is installed and passes the complete Level 51 emulator suite.** All 153 cases, 80 power-item contacts, 244 individual Turtle pose audits and three natural clears pass, with zero audited runtime/rendering faults. Independent real Android swipes and all 36 opening tile colors also pass. The app is back at the fresh opening for owner review; Level 52 stays on hold.

The rolling Turtle consumes a power-up tile at its cell crossing, activates that original item from its original cell and continues. An already queued item fires once under its earlier trigger. A detached source snapshot prevents an activation from removing the Turtle when it occupies the item's former cell. Rocket, vertical Rocket, Bomb, Rain Seeker, Golden Seeker and Orb retain their standalone rules; no new combination rule was added.

Adjacent matches and direct body hits still activate the current-row roll. The Turtle retracts, rotates in its closed shell and emerges upright. It strikes a match-damageable obstacle once, continues if that strike removes it, and stops at survivors. Power-only obstacles block without a shell strike. Later distinct hits can activate it again after falling. Delivery remains a separate bottom-of-column action.

The source begins its ordinary charge at contact. If a later payload must wait for a falling target or a prior hit, the source holds its anticipation while the shared clock keeps effects, damage, later reactions, goals and feedback together. Gravity and refill occur between completed pending activations, allowing a survivor to fall into the next Rocket's lane. Crates remain anchored, as observed in the reference.

The 9 x 9 / 81-cell opening, all 36 ordinary colors, 44 crate placements, one Turtle, 23 moves and configured seeds are unchanged. Fresh preservation checks cover all 56 retained Chapter 1 definitions, 50 Chapter 2 definitions and 15 approved artwork/meta pairs. The final independent audit also matches all 52 current source inputs, 106 definition metadata files and a broader baseline of 1,940 artwork/meta pairs. [Preservation receipt](Turtle/Preservation.json) - [Final source/preservation audit](Turtle/FinalSourcePreservationAudit.json) - [Final review receipt](Turtle/FinalReviewReceipt.json)

[Actual current Unity opening](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow/GameplayScreen/Seed51023_Opening.png) - [Visual comparison and gameplay frames](Comparison.html) - [Implementation and changed files](Turtle/Implementation.md) - [52 production/art/data bindings](Turtle/SourceManifest.json) - [New Turtle artwork and prompts](Turtle/Art/Prompts.md)

## Current native verification

Canonical source and native verification use Unity 2022.3.62f3. Components are explicitly authored test inputs; they are separate from earned powers in the unchanged natural board.

The current production delta is confined to `TurtlePresentation51.cs`: a narrow, source-owned contact window preserves a closed-shell frame through a long frame advance. Fresh stall/GPU/GameplayScreen qualification passes under `PowerItems/ContactWindow`, bound to the current 52-file manifest. The model, source/hold clocks, introduction, definitions and artwork are unchanged; their native proofs remain applicable. Previous rendering receipts and all 52 prior source inputs are archived.

| Evidence | Result |
| --- | --- |
| [Power-item matrix](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts/Verification.json) | 1,070 checks, 72 cases and 80 item contacts; rows/directions, six solo kinds, endpoints, queued transfers, multiple items, competing powers/prior falls and two one-cell scenes |
| [Held-clock integration](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ClockIntegration/Verification.json) | 44 checks; actual background worker/resource parity, visible charge, history expiry, goal/feedback clocks and zero-hold controls |
| [Actual swap-prefix observer](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/LivePrefix/Verification.json) | 25 fixture and 48 exact probe checks; real GameplayScreen prefix deferral, later complete queue/source clocks and actual rendered item handoff/startup/continued shell; four screenshots |
| [Natural item clocks](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/NaturalClocks/Verification.json) | 73 checks; eight actual item encounters in 21 commands, including six new and two already queued activations |
| [Retained row/contact/blocker checks](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/Model/Verification.json) | 1,201 checks; all rows/directions, match/Rocket/Hammer hits, nine obstacle policies, distinct reactions and exact checkpoints/RNG |
| [Chained-hit chronology](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/Chronology/Verification.json) | 70 checks; fall-then-rehit, pinned queued sources, delivery, worker/resource parity, stall and legacy controls |
| [Recorded-stall/contact GPU](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow/Review.md) | 3,493 checks, nine cases/eleven contacts, 2,459 normal-clock controls, 45 GPU readbacks and fifteen PNGs; exact recorded and 400 ms jumps |
| [Power-item GPU](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow/ItemGPU/Verification.json) | 6,532 checks, 72 cases, 77 GPU frames and nine held sources |
| [Natural GPU/sampling](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow/NaturalGPU/Verification.json) | 103,023 checks, 47 GPU frames, 153 clock profiles, 25,105 occupancy samples and 177 positive intermediate-born/consumed witnesses |
| [Actual GameplayScreen](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow/GameplayScreen/Verification.json) | 15,538 checks, all three clears, 27 screenshots, seven natural item-startup/continued-shell frames and both endpoint source+shell frames |
| Exact G4 observer/capture path in that native screen run | 230 checks per one-cell direction; actual prefix deferral/full queue, source/contact/continuation and deferred PNGs pass; zero report writes during commands |
| [Actual introduction](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/Introduction/Verification.json) | 408 checks; all five existing locales at 320 x 568 and 393 x 852, ten screenshots, actual seven-second gates and exact checkpoint/tool conservation |

| Current native seed | Commands / 23 moves | Moves left | Result |
| --- | ---: | ---: | --- |
| 51023 | 8 | 15 | All goals cleared |
| 151042 | 7 | 16 | All goals cleared |
| 251056 | 6 | 17 | All goals cleared |

The current natural routes contain no one-cell roll. Short-roll rotation is verified by two explicitly restored components, including actual GameplayScreen captures. The introduction foreground is controlled in the Editor; only the named first card exercises its simulated background-pause check. These are not phone lifecycle claims.

[Current render receipt and limits](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow/README.md) - [Unchanged model receipt](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ModelReview.md) - [Bound current native captures](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/ContactWindow/CaptureManifest.json) - [Independent 263-binding audit](Turtle/NativeCaptureBindingAudit.json) - [Current routes](../../Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json) - [Current test state](TestSummary.json)

## Android qualification

Installed Build051G4, version code 6, matches APK SHA-256 `151957b3a48810fd66709099903f68a702584e847cb6437a2b64d99e9fca7eb2`. The complete run passed **72,070 checks across 45,024 audited frames**, 153/153 cases and 171 component actions. All 80/80 power-item contacts and 244 distinct Turtle activations pass. Natural clears take 8/7/6 moves; retry and Continue remain on Level 51. Both short-roll recordings start before input and show rotation, contact, source startup and emergence. All nine held sources were observed charging and resuming. Material, bounds, body-overlap, runtime error and exception counts are zero.

[Final automated report](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/FinalAutomatedReport.json) - [Assessment and 12 video receipts](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/AutomatedAssessment.json) - [Frozen automated evidence](../ReferenceParity/Android/Build051G4/AutomatedEvidenceManifest.json) - [Independent actual-video review](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/PixelReview/README.md)

The independent OS audit rejected an actual invalid swipe without consuming a move or changing the model fingerprint. The guided swipe matched the qualified first move exactly: 23 to 22 moves, 44 to 36 crates and one manual action. All 36 ordinary opening tile colors matched the actual Android screenshot. A separate installed-package readback confirms the APK identity. After these checks, the app was reset to turn 0, 23 moves, 44 crates and one Turtle; the actual OS opening screenshot was inspected.

[OS input receipt](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/IndependentOs/Receipt.json) - [36-color audit](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/IndependentOs/OpeningColorParity.json) - [Installed APK identity](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/IndependentOs/InstalledApkIdentity.json) - [Final manual-board receipt](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/FinalManual/Receipt.json) - [Final Android opening](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G4/FinalManual/OpeningOs.png)

The connected target is LDPlayer `emulator-5554`, Android 14, 900 x 1600. The separate diagnostic projection uses Unity 6000.3.27f1; canonical native verification remains Unity 2022.3.62f3. This GameplayScreen QA package does not qualify the full app/profile, production providers, backend services or RuStore publishing. Physical-phone acceptance is pending.

### Preserved diagnostic history

Build051G2, version code 4, reached the correct opening and cleared all three routes in 8/7/6 moves. Its installed APK matched SHA-256 `f523603b8b33e3b3b8262196a327de2df12f00d024bef289b09c2d8ecd8fa1e2`. It completed 81 coverage/chronology cases before a new observer asserted against the synchronous swap-only queue while background preparation was still pending. The [failed receipt](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G2/FailedReport.json) is retained. This is a partial diagnostic result, not full acceptance.

The corrected observer waits for the owning phase and keeps the exact source, clock and terminal checks. A focused real GameplayScreen check passed the early deferral and subsequent full assertions with the exact corrected observer methods. Build051G3, code 5, installed with matching APK SHA-256 `ee230fc15ef2cafa20d2d7127dadda205530de266cb897c09141630d2a7a2119` and completed 151 cases/78 item contacts with 242 separately pose-validated activations. Its final Left one-cell capture incurred a 421 ms frame gap while encoding/writing a PNG/report. That skipped the contact shell window; the Right case was not executed. [Preserved G3 failure](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051G3/FailedReport.json)

G4 combines the scoped contact-window render guard with deferred diagnostic encoding/report writes and a before-input recording gate for both short-roll cases. Strict contact/source/pose checks remain. All 49 capture audits confirm encoding after command playback, and report writes during commands are zero. Earlier G2/G3 screenshots and videos remain partial historical evidence; the completed G4 results above qualify the current revision.

## Reference evidence and remaining limits

[Retained reference frame analysis](../../Chapter2Reference/Level51Review/ReferencePowerTiming51/SourcePowerGravityTiming.md) distinguishes falling actors from fixed crates and records local refill while powers remain live. The [two-Rocket addendum](../../Chapter2Reference/Level51Review/ReferencePowerTiming51/TwoHorizontalRockets/DoubleRocketFallingRehit.json) records a yellow survivor falling into the later Rocket lane; score text obscures the exact centre contact. The local component uses authoritative IDs to prove fall-then-rehit. Its later replacement is a Leaf; it does not claim the reference's later colors or private RNG.

The model roll is atomic. Contacts within one power plan retain existing group rules, with gravity between completed pending activations. Full continuous per-contact/converted-payload scheduling, exact private refill RNG, audio/haptic device behavior, physical-phone performance and human difficulty remain unproven. No RuStore upload is claimed.

Prior D/E/F2 results remain historical. [F2 device evidence](../../Chapter2Reference/Level51Review/Turtle51/Device/Build051F2/ChapterTwoAndroid.json) passed the preceding 81-case rule; its APK and 155 frozen native capture inputs are retained. The new revision also preserves the failing multi-item clock, natural startup and queued duplicate-body witnesses, with corrected after evidence linked from the native receipt.

An earlier graphics run initialized Unity's shared GI cache on C: while source, Temp, logs and outputs stayed on E:. The shared cache was left untouched. Subsequent launches use [Unity's documented cache option](https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/command-line-arguments/editor#unity-editor-special-command-line-arguments), `-giCustomCacheLocation`, with an E: folder; F2 records the effective E: path. The new build uses that corrected option.

[Approval gate](../ReviewProgress.json). Automated passes do not grant owner approval. Level 52 remains pending.
