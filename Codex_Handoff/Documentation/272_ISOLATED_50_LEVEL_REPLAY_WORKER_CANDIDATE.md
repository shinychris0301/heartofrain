# Review 272 - isolated replay worker for the updated 50 levels

10 November 2026. This continues the [SDK125 history rehearsal](271_SDK125_HISTORY_MIGRATION_REHEARSAL.md). **The live VPS, worker, catalog, database, APK and player attempts were not changed.**

## Built candidate

The [preparation tool](../../Verification/Tools/Review272/prepare_candidate.py) checked the exact 50 entries of the separate [draft catalog](../../Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json) against the authored Unity JSON, including SHA-256, move budgets and tile seeds. The levels have nine columns and 9, 10 or 11 rows. It copied the current model/planner source, preserved their `.meta` files, and created an isolated Unity 2022.3.62f3 project only under `E:\Projects\Heart_of_the_Rain\.verification-cache\Review272\Project`. It did not substitute the draft for `Backend/config/levels.json`.

Unity built a Windows Mono `PinnedReplayWorker.exe` from that isolated project with **zero errors and one reported build warning**. Its [build receipt](../../Verification/Evidence/Review272/NativeBuild.json) records executable SHA-256 `f5f73d8616a2500e0fb0223d83774e2d7f6a74c1bbdad772f4fefc9bf5812036`. The Editor log did not identify the warning in text, so that warning remains to be inspected before deployment. The candidate's pins are `3b05679c9166844f174a233feff58793e2344f52f65009e56531f2f0e70148e5`; its separate [local approval manifest](../../Verification/Evidence/Review272/Local_Approval.json) has SHA-256 `d99c8e2f623a6ca4483a1eee58f035cfb2001a7def12de90a4d953abdb0f91d6` and lists 175 files. This is **candidate verification metadata**, not a production approval.

## Actual executable test

The [qualification tool](../../Verification/Tools/Review272/qualify_candidate.py) used `ApprovedWorker` to verify every bundle file and run 55 synthetic jobs in the actual Windows executable. All **50 level openings** returned `Playing` with their pinned level and no action. Five full known-win replays passed: levels 21, 28, 36, 49 and 50, with 11, 16, 9, 36 and 37 actions respectively. The [result](../../Verification/Evidence/Review272/CandidateQualification.json) records the five final checkpoint hashes. Two preflight tests passed, including rejection of a tampered draft hash before a project is created. The three SDK125 history tests also passed with warnings treated as errors.

These jobs are synthetic, so this verifies the model worker and its pinned bundle. It does not verify the authenticated API, real player history, payment state, Android rendering or human level difficulty.

The [two-worker routing check](../../Verification/Tools/Review272/check_dual_worker_route.py) then loaded the retained exact old worker and the new candidate through the existing `WorkerRegistry`. An old saved-version binding for the hosted Level 17 hash `9b196ae5...` ran on the old executable; a new active-catalog binding for Level 17 hash `72033a91...` ran on the new executable. Both returned `Playing`. A cross-version job and removal of the old worker were rejected. The [route evidence](../../Verification/Evidence/Review272/DualWorkerRoute.json) is still isolated and uses synthetic jobs; the live service has no schema126 route.

## Remaining cutover gate

The production authority still uses schema125 and a single old worker. The new worker must remain isolated until a schema126-aware owned runtime can keep all historical attempts on the archived worker, bind new reservations atomically to the new worker, route replay/settlement/restart by stored binding, and handle the 14 closed no-replay records without falsely claiming a worker run. An owned on-disk backup and rollback rehearsal, the unidentified build warning, and a fresh VPS preflight are also required. Do not upload the candidate or replace the hosted catalog yet.
