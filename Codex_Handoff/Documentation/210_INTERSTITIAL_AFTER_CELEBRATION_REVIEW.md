# 210 — Interstitial after fifth-level celebrations

6 November 2026. The owner requested the interstitial after completing every fifth level instead of before levels 1, 6, 11, and so on.

## Change

- The progression policy now selects the first clear of levels 5, 10, 15, and so on. Replays, losses, exits, and ordinary levels do not display an interstitial.
- The pre-level view may preload the Yandex placement, but Play immediately starts the level. No ad is shown at level start.
- Once the committed win receipt has been presented and either the normal or chapter celebration finishes, the Home handoff calls the ready interstitial directly in that callback. Home remains non-interactive while it is open. Closing or failing the ad resumes Home and starts the existing reward reveal. Missing inventory does not start a native load, add a loading delay, or block Home.
- The existing impression key is marked only on the SDK's shown callback, retaining one display per milestone even if the close callback is repeated. The placement ID, privacy configuration, payment path, and rewarded-video behavior are unchanged.

## Verification

- Unity 2022.3.62f3 batch import and `Interstitial129Verification.Run` passed 102 checks. The scripted-provider cases cover levels 1–60, 5/10/15, replay, skipped progress, no fill, missing preload, late load, failed show, duplicate dismissal, impression persistence, and disposal. This is an Editor test, not a live Yandex impression.
- The server gameplay fixture now expects no interstitial on its Level 1 Play tap or replayed win. It was updated but not rerun against its external HTTP fixture in this review.

## Remaining device check

A signed Android build reaching a first clear of Level 5 is needed to confirm the real Yandex ad appears after the celebration and before interactive Home. Also check a replay of Level 5 and a no-fill/offline run. The current installed APK still uses the earlier level-start placement until updated.
