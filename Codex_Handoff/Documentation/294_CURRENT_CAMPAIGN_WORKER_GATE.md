# Review 293–294 — current campaign replay worker gate

11 November 2026. This is an **isolated candidate**, not a VPS or release cutover.

## What changed

The new review-only [catalog](../../Verification/Campaign/Current293/ServerLevelCatalog.DRAFT.json) pins the current authored 50 Unity levels. Compared with the previous Review 269 draft, only Levels 8–14 changed. Level 14's pin is `b3b1307577cbdfcf4bf10b350b139edbb7f1eab606454f7742a2416afabb9c3f`: 27 moves, two pillar goals and 66 violet goals. The [preflight](../../Verification/Evidence/Review293/CatalogPreflight.json) records the full draft SHA-256 `7def805b5c9d393d2d96fc1ce78af2d6a88640cff29cd090b3a25a3cbf93c086`. Neither `Backend/config/levels.json` nor the hosted catalog was changed.

The first isolated worker build failed with three C# errors because `BoardModel` now calls `CollectSafeColor`, while the replay source closure still omitted `SafeCoinRules280.cs`. The failed Review 293 workspace and log were kept for diagnosis. The [worker builder](../../Unity/Assets/HeartOfTheRain/App/ServerVerification/Editor/PinnedReplayBuild.cs) now includes that rule. A fresh E: Review 294 project built the Windows Unity 2022.3.62f3 worker with **zero errors and one reported build warning**. The build log did not identify that warning in text, so it remains to be resolved before production approval. The [build receipt](../../.verification-cache/Review294/Build.json) pins the worker's `ReplayPins` manifest to `a19a9296b30050ef94c2e03d59345a2edcb4fb0087c29bd8085db94a721194a6`.

## Checks

- The draft preflight test and two phone-action parser tests passed.
- The [actual Windows worker qualification](../../Verification/Evidence/Review294/WorkerQualification.json) passed all 50 synthetic openings, five retained complete clear paths, and the 11-action Level 14 path captured on the realme in Review 292. The worker also won Level 14 with 16 moves left and zero goals, matching the phone run.
- The [dual-worker test](../../Verification/Evidence/Review294/DualWorkerRoute.json) ran the historical and new Level 14 openings through their respective Windows worker bundles. Their hashes differ; a cross-version job and removal of the old worker were both rejected.

These checks establish model replay compatibility and historical attempt routing in isolation. They do not establish human difficulty, exact Match Villains rules, a hosted schema 126 startup, API settlement, or production Android behavior.

## Next gate

The staging VPS still uses schema 125 with the original catalog and worker. Before activating these levels, repeat a stopped-service audit and fresh backup of the current player authority, stage and verify the new bundle, rehearse the schema 126 owned launcher on a **VPS disk copy** with both actual workers, and prove rollback cannot overwrite newer activity. Then coordinate catalog, worker and app release so the pre-level preview cannot show new goals while a server attempt still uses an old board. Keep the old worker for existing attempts. Do not use the Review 275 historical backup as a current restore point.
