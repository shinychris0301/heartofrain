# Review 275 — hosted stopped-copy history rehearsal

10 November 2026. This is a **copy-only VPS rehearsal**, not a production catalog or schema cutover. The live authority, hosted level catalog, old worker, and app APK remain on their previous versions.

## Access and guard

The existing Windows VPS RDP session was reachable, but this session did not redirect the PC's E: drive. SSH port 22 was reachable yet rejected the already approved key because `C:\ProgramData\ssh\administrators_authorized_keys` was absent. The previously approved public key was restored with SYSTEM and Administrators full-control ACLs; `sshd -t` and key-only `Administrator` login then passed. No private key or password was copied to the VPS or project.

The [operator wrapper](../../Release/RuStore/WindowsVps/Review275HostedBackup.ps1) and [snapshot runner](../../Verification/Tools/Review275/hosted_snapshot.py) were staged over that verified SSH connection. [All five transferred files](../../Verification/Evidence/Review275/StagedInputHashes.json) matched their E: source SHA-256 hashes. The default wrapper preflight checked the pinned hosted catalog/worker approval, service readiness, exact SDK125 schema, zero pending replay operations, and a free worker slot. It reported **231 attempts**.

## Stopped rehearsal

With the service stopped and its process exited, the runner opened the authority read-only and made a coherent SQLite online backup inside `C:\ProgramData\HeartOfTheRain\Review275Backup\20261110190359` on the **VPS**. That folder's ACL grants only SYSTEM and Administrators. The backup and a separate working database remained on the VPS; no database or player record was transferred to the PC. The original service was restarted in the wrapper's `finally` block.

The [aggregate receipt](../../Verification/Evidence/Review275/HostedCopy.json) reports:

| Check | Result |
| --- | ---: |
| Attempts | 231 |
| Replay-proof bindings | 216 |
| Active future old-worker route | 1 |
| Closed no-replay bindings | 14 |
| Pending replay operations / occupied worker slot | 0 / false |
| Existing attempts matching only hosted catalog / both catalogs / neither | 165 / 66 / 0 |
| Active attempts matching only hosted catalog | 1 |
| Original, migrated and rolled-back old-table digest | `25a497211fdb5ad311eeab726aa2879b57440a18bf9b60d1550e845e596571d3` |

The disk working copy migrated SDK125→126 and rolled back 126→125; the untouched backup remained SDK125. This confirms the revised `new_reservation` schema definition against the actual hosted history, including commerce tables. The separate [post-run check](../../Verification/Evidence/Review275/PostRun.json) verified that `HOTRStaging` was Running, the live authority was still SDK125 with 231 attempts, the private backup ACL named only SYSTEM and Administrators, and `https://api.novamind-it.ru/readyz` returned `{"status":"ready"}`. The original catalog and approved worker were unchanged.

The aggregate receipt is written while the service is stopped, so its `serviceRestarted: false` field describes that moment. The later post-run check establishes the final Running/ready state.

Four local synthetic tests of the hosted runner passed with warnings treated as errors. They cover the full file-backed cycle, incorrect worker proof, service-stopped guard and live preflight with pending work. The PowerShell wrapper parsed successfully. The hosted result comes from the real VPS copy, not those synthetic tests.

## Remaining cutover gate

The snapshot is a **point-in-time rehearsal backup**, not a future restore point after new player activity. Before activating the draft catalog, implement and test a production owner/launcher that holds the authority lock, verifies and dispatches both old and new approved workers, atomically binds every new reservation, and recovers after restart. Repeat the stopped audit and backup at the actual cutover; do not restore this Review275 backup over newer player activity. The old worker must remain available for the one active old attempt and any resumable historical work.
