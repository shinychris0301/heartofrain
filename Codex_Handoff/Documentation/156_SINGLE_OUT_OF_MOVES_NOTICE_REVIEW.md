# Review 156 — Restore the single out-of-moves notice

3 November 2026.

## Finding and correction

The review-154 notice drew `AccountChrome` as an outer panel and `NM_Notice_Band` as an inset panel. Both have gold edges, so their superposed borders looked like two overlapping panels. The owner clarified that the approved R2 presentation is the original short, unobtrusive blue notice band.

`NoMovesPage.Layout` now renders only `NM_Notice_Band` with the localized title at the original 86-unit height and original safe-area width. The extra `AccountChrome` notice image is gone. Artwork preloading from review 154 remains, so this band is loaded before it appears. The one-second notice, blocked input, Continue transition, wallet rules and attempt settlement are unchanged.

## Verification

- The [equal-size comparison](../../Verification/Evidence/Review156/Comparison.html) shows the approved R2 notice, the flawed review-154 double art, and the corrected native Unity frame.
- Connected native Unity gameplay fixture: **PASS, 11 checks**. It reaches a real zero-move board, verifies one band and no second frame, safe-area bounds, blocked input, minimum display time, one Continue offer, no lingering notice canvas beneath Continue, and no life debit. [Result](../../Verification/Evidence/Review156/Editor/NativePlay.json), [notice](../../Verification/Evidence/Review156/Editor/Connected_Notice_EN.png), [Continue](../../Verification/Evidence/Review156/Editor/Connected_Offer_EN.png).
- Signed, non-development Android sandbox v168: zero build errors, three existing Yandex dummy-client unused-field warnings. SHA-256 `4951e3002bc584ffc268e1febaf82629128d44ba8c0b45d9bd24253e2fac310c`.
- v168 installed over v167 on the connected realme. The existing zero-move Continue board reopened after upgrade with 3,250 coins and its objectives intact; no test continuation purchase or life settlement occurred. [Before](../../Verification/Evidence/Review156/Phone_PreInstall.png), [after](../../Verification/Evidence/Review156/Phone_AfterUpgrade.png). The sampled launch log had no fatal or null-reference exception.

## Device observation limit

The phone was already in its saved Continue state, which correctly skips the transient notice on restoration. Capturing another natural notice on that owner profile would require spending 900 coins or ending the attempt. Neither was done. The exact single-band frame was captured from connected Unity gameplay, and the updated APK was verified on the real phone; the brief notice itself remains to be captured during a future natural zero-move turn on Android.
