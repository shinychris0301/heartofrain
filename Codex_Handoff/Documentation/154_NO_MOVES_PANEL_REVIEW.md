# Review 154 — Out-of-moves notice panel

> Superseded by [review 156](156_SINGLE_OUT_OF_MOVES_NOTICE_REVIEW.md). The added outer frame created a double-panel appearance; the original single notice band has been restored.

3 November 2026.

## Finding

The live zero-move path rendered `NM_Notice_Band` across the full safe width. That sprite is a blue strip with horizontal gold rules, not a framed panel. Both local and server continuation controllers started loading the design only when the last move ended, then displayed the notice immediately. On a cold load, the renderer therefore could show only its solid-blue fallback and localized text.

## Change

- The notice now uses the existing gold-framed `AccountChrome` as a compact centered panel, with the approved blue band and localized title inset inside it. Its bounds remain within the safe area.
- Both continuation controllers start loading `HOTR_NoMoves/Design` when the level begins. The timed notice opens only after its sprite bindings are available. A restored Continue/Shop session still goes directly to its saved state.
- The existing one-second notice, input block, Continue transition, coin price, and attempt settlement remain unchanged.

## Verification

- Native Unity Editor connected Level 1 zero-move fixture: **PASS**, ten focused checks. It verified the frame and band sprite bindings, compact bounds, blocked input, no premature Back dismissal, minimum display time, transition to one Continue offer, and no life debit. [Result](../../Verification/Evidence/Review154/Focused2/NativePlay.json), [notice capture](../../Verification/Evidence/Review154/Focused2/Connected_Notice_EN.png), and [Continue capture](../../Verification/Evidence/Review154/Focused2/Connected_Offer_EN.png).
- Signed Unity 6 Android sandbox v166: zero build errors, three existing vendor dummy-client warnings. [Build receipt](C:/HOTR_Direct140/DirectSandbox04/Verification/Review166/Native.json). SHA-256 `1c14f0cc3e3d7deef0f01d7573f06aee77f73a151f41124cf26c0f8b979233d5`.
- v166 installed as an upgrade on the realme. It launched to Home with Level 13, 3,150 coins and 5/5 lives preserved. [Phone capture](../../Verification/Evidence/Review154/Phone_Home_v166.png). No fatal or null-reference exception appeared in its launch log sample.
- The broad Editor continuation fixture produced the notice capture but timed out while traversing its remaining 255 layouts; the earlier attempt failed on a test-only node lookup, which was corrected. These are recorded as `InitialFixtureAssertion.json` and `Rerun/FullFixtureTimeout.json`.

## Remaining check

The out-of-moves panel has not yet been reached naturally on the physical phone with v166. The focused native Editor capture validates the rendering; a device-level zero-move capture remains useful before release. No player progress was spent to force a loss for this review.
