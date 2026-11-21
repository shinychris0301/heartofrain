# Review 269 — Level 6 catalog and full app flow gate

10 November 2026. This review follows the local Level 6 integration in [Review 268](268_LEVEL6_ANCHORED_CRATE_CANDIDATE.md). The current Unity source has a 9-column, 10-row, 36-move Level 6 with 36 anchored crates and 72 floor cells to cover. The former Level 6 source and art remain archived for saved attempts.

## Catalog preflight

The active local [backend catalog](../../Backend/config/levels.json) still pins older Unity source bytes for 35 levels. A Level 6-only edit would leave the other 34 pins inconsistent with the current client. [The draft catalog](../../Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json) is generated from the exact current 50 Unity level files by [build_current_catalog.py](../../Verification/Tools/Review269/build_current_catalog.py). The [preflight](../../Verification/Evidence/Review269/CatalogPreflight.json) checks source hashes, dimensions, moves, seeds, goals, and floor-cell counts. It changes no active catalog or server.

The VPS catalog is also different from the checked-in backend catalog: its file SHA-256 is `af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84`. The only semantic difference is Level 17: the VPS has a 13-moss goal and source hash `9b196ae5…`, while the local file has 12 moss and source hash `72033a91…`. [The drift report](../../Verification/Evidence/Review269/HostedCatalogDrift.json) records the exact hashes and goals. The hosted Level 17 definition must be archived as a distinct version before any catalog replacement.

## Live history audit

The VPS was inspected through its existing RDP PowerShell session using a read-only SQLite online backup. The audit source and draft catalog were transported in memory because this RDP session does not redirect E:. The command verified the hosted and draft catalog hashes, removed its temporary backup, and printed aggregate counts only. The [aggregate result](../../Verification/Evidence/Review269/HostedHistory.json) reports:

| Measure | Result |
| --- | ---: |
| Existing attempts | 231 |
| Won / Lost / Started | 132 / 98 / 1 |
| Old-only / shared / candidate-only / unknown definitions | 165 / 66 / 0 / 0 |
| Active attempts using an old-only definition | 1 |
| Replay attempts / level mismatches | 216 / 0 |
| Pending replay work / occupied worker slot | 0 / false |
| Attempts without version bindings | 231 |

The audit's cutover blocker is `historical_worker_provenance_required`; `migrationReady` and `catalogActivated` are false. These counts do not prove that the old replay worker can settle historical attempts after a catalog switch. The active attempt and all historical hashes must remain serviceable. Do not activate the draft catalog or replace the replay worker until its exact old build provenance is established and a versioned migration passes on a backup.

## Android app flow

A separate development package, `com.heartoftherain.integration269`, uses the production Launch and FirstStart scenes with a memory-only profile set to completed Level 5. It does not install over the production game and cannot settle server rewards. The [Android build receipt](../../Verification/Evidence/Review269/BuildReceipt.json) reports zero errors and warnings. The second [Android flow report](../../Verification/Evidence/Review269/Flow.json) on LDPlayer's OPPO PJJ110 profile passed Home → Level 6 preview handler → gameplay → victory celebration → Home. It recorded nine accepted actions, 27 moves left, completed Level 6, current Level 7, no life loss, and zero Unity errors/exceptions. The [rendered opening board](../../Verification/Evidence/Review269/Review269_board_opening.png), [celebration](../../Verification/Evidence/Review269/Review269_celebration.png), and [returned Home](../../Verification/Evidence/Review269/Review269_home_after.png) were captured at 900×1600. An earlier run also passed in 13 actions with 23 moves left; the difference is an automated-path result, not a human balance measurement. The probe invokes the same HomeLevelFlow play handler programmatically and does not validate the button hit target. Its [preview capture](../../Verification/Evidence/Review269/Review269_prelevel.png) catches separate loading art, so the Level 6 modal appearance is not visually verified.

The local backend tests [test_current_catalog269.py](../../Backend/tests/test_current_catalog269.py) and the existing history audit tests pass (3 and 8 tests respectively). The current production APK, hosted catalog, replay worker, and player data were not changed. This is an isolated functional check, not a human difficulty judgment or exact Match Villains parity. The reference opening locks its four in-level tools; this test profile displays four stocked tools, so FTUE tool availability remains a visible behavior gap.

The Unity clone, Gradle home, APK, temporary files and build log were placed on E:. Unity nevertheless initialized its machine-wide GI cache under the Windows user profile on C: during the build; the attempted `UNITY_GI_CACHE_ROOT` environment variable did not override the editor preference. [Unity's GI Cache preferences](https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/editor-settings-reference/preferences/gi-cache) provide a custom cache-folder setting. Configure that setting to E: before another E-only build; do not manually delete the shared cache while an Editor is running.

## Next gate

Preserve the hosted Level 17 hotfix and old worker/source bundle, establish worker provenance for all historical attempts, design and test versioned bindings that retain the old definitions, then run a dry-run migration and replay check on a fresh database backup. Only after that can the new 50-level catalog be considered for staged activation. The Level 6 human difficulty and recorded reference refill/power differences remain separate gameplay review items.
