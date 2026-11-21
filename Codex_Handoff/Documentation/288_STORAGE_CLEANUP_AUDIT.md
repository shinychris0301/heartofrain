# Storage cleanup audit — 11 November 2026

The current project and release work remain on E:. At the audit start, E: had **3.38 GiB free**. No Unity Editor, Android build, or Gradle process was active; the observed Java processes belonged to VS Code. The current signed candidate is `Release/RuStore/Builds/HeartOfTheRain_DirectLive312.apk`.

On the final follow-up, **all six groups in the table were verified absent** after the owner's manual cleanup. E: had **38.19 GiB free**, up from 3.38 GiB at audit start. The measured increase is about 34.81 GiB; the listed files accounted for approximately 34.35 GiB, with the difference attributable to other disk activity or measurement timing. Automatic approval review also rejected the agent's exact deletion of the `M70R2\Touch\Frames` directory with **“blocked by policy.”**

**No files were deleted by the agent.** Automatic approval review rejected the exact `Remove-Item` operation on the Gradle transforms directory with **“blocked by policy.”** No alternate deletion mechanism was used. The owner manually removed all six verified groups in File Explorer.

| Verified removed target | Measured size | Why it was disposable |
| --- | ---: | --- |
| `E:\HOTR_FontGradleCache\caches\9.3.1\transforms` | 13.42 GiB | Generated Gradle transforms. Keep the Gradle cache parent and its other dependencies; the next build will recreate transforms. |
| `E:\HOTR_BuildTemp\Review268\Unity\Library` | 11.67 GiB | Old review-clone Unity import cache. Keep the clone's `Assets`, `Packages`, and `ProjectSettings`; rebuilding this review will reimport. |
| `Verification\Evidence\M70R2\Touch\Frames` | 2.90 GiB | Extracted raw frames for ten recordings. All ten matching MP4 recordings remain in `Touch`; the curated `Comparison.html` links the MP4s and frame sheets, not this raw directory. |
| Nine APKs `HeartOfTheRain_DirectLive293.apk` through `297.apk`, `306.apk` through `308.apk`, and `310.apk` directly in `Release\RuStore\Builds` | 2.72 GiB | Superseded candidates; v306–v308 have known artwork defects and v310 has a title-layout defect. |
| Six `.apk` files under `Verification\Evidence\Review281\AndroidBuildB` through `AndroidBuildF` | 2.19 GiB | Superseded Level 11 development builds. Keep final `AndroidBuildG\Level11PreviewG.apk` and all curated reports/screenshots. |
| Four APKs other than `HeartOfTheRain_Level10SafePreview280e.apk` in `Unity\Builds\Review280` | 1.45 GiB | Superseded Level 10 development builds. Keep final preview 280e. |

Together these exact targets were about **34.35 GiB**; all are now absent. Their parent folders remain. Future Unity and Gradle builds may take longer after cache regeneration.

Retain `.verification-cache\Live293\Game` and its 12.76 GiB Library (current release snapshot), `Unity\Assets` and `.meta` files, `.git`, private signing custody, and `Verification\Evidence\MatchVillains237` (42.44 GiB of active reference research). Keep the signed v312 candidate, v309 installed-phone recovery build, v305 pre-optimization rollback build, v298 prior stable release, and the first-moderation v130 archive. Curated evidence screenshots and logs have direct links from handoff reports; no blanket extension-based deletion is safe. Source assets were not removed because GUID and runtime references have not proved any specific asset unused.

Final retention check: the five named release/rollback APKs, final Level 10 preview 280e, final Level 11 preview G, Unity Home asset, release snapshot source, both curated comparison pages and all ten M70R2 MP4 recordings remain present. The v312 APK still has SHA-256 `243be53bbc94eb3760c6b8601350c8bfbff85468c04dde0b9d268f18e94ad8df`.

## Follow-up, 11 November 2026 (agent deletions, owner-requested)

The owner asked for unnecessary caches, logs and legacy assets to be removed. E: went from 37 GiB to 97 GiB free (81% used). Everything removed is regenerable or superseded; no tracked file, no retained APK from the table above, no `Live293` snapshot content and no signing custody was touched.

| Removed | Size | Why |
| --- | ---: | --- |
| `.verification-cache/Review264/Candidate/Game/Library`, `Review248/…/Library`, `Review246/…/Library` | 26.2, 14.2, 13.6 GiB | Unity import caches of the superseded 303/304-era candidate projects. Their `Assets`, `ProjectSettings` and recorded APKs remain. |
| `.verification-cache/Unity6Migration94/Project/Library` and `ModelProbe/Candidate6/Library` | 3.1 GiB | Import caches of the October migration probe; the current Unity 6 editor is `E:\HeartRainUnity6LTS95`. |
| `E:\HOTR_BuildTemp\Review268/269/277/278/279` preview APKs (8 files) and `Review268\Temp`, `Logs` | 2.9 GiB | Level 6–9 development previews superseded by 280e, Level 11 G and the release candidates; no document names them. |
| `E:\HeartOfTheRain_Development.apk` | 289 MiB | Stray October copy at the drive root; the documented file is `Unity/Builds/Verification/HeartOfTheRain_Development.apk`. |
| `.verification-cache/PinnedReplay136`, `Launch82/HTTP`, `ServerGameplay83/HTTP` and `Client`, `ServerRewards83/HTTP`, run folders under `Review102` and `Review115`, `EventFramework/Temp` | about 0.1 GiB | Local HTTP fixture databases and a worker copy whose Level 17 pins are now live. |

Left in place, for the owner to decide: `E:\LDPlayer` (82 GiB), `E:\vm` (56 GiB), `E:\AndroidDev` (20 GiB) and `E:\workstation` (3.1 GiB) are tools and VMs outside the project; `E:\HOTR_EV` (3.7 GiB, 9 November, undocumented Unity copy with a 3.0 GiB Library); `C:\Users\shiny\.gradle` (3.0 GiB, a second Gradle home); the October `.verification-cache` folders `Gameplay74–79`, `LocalCascade73`, `CascadeResponsiveness`, `ObstacleDensity`, `CrateBurst`, `PowerWarmup`, `M70`, `M70R2`, `DailyGift`, `Wellworks`, `RainCup`, `LaunchRuStoreR3`, `RuStore81`, `Review125` (about 17 GiB together), which hold baseline APKs and sources that review documents still cite; and `.verification-cache/MatchVillains237` (7.5 GiB, active research). The main project's `Unity/Library` (13 GiB) and `Live293/Game/Library` (12.8 GiB) stay because they are in use.


## Second cleanup, 12 November 2026 (agent deletions, owner-requested)

The owner asked for all residual build artifacts, logs, review screenshots and test-version files to be removed, keeping what building and developing the app needs. E: went from **19 GB free (97% used) to 149 GB free (71%)**. The project folder went from 228 GB to 115 GB. Of what remains, 56 GB is Match Villains research, 26 GB is the two Unity import caches (main project and release snapshot), 14 GB is evidence from the last two days plus committed evidence, and 6.4 GB is git. No git-tracked file was deleted; the only tracked edit is one `.gitignore` line.

| Removed | Size | Rule |
| --- | ---: | --- |
| Unreachable git objects: 36 GB of loose objects, a 12.3 GB pack whose 16 objects nothing referenced, a 3.9 GB `tmp_pack` left by an interrupted operation on 8 November, and 24 GB of blobs from an interrupted bulk add at 13:37 today (no commit referenced them) | `.git` 64.4 GB to 6.4 GB | `git gc --prune=1.day.ago`, then `--prune=1.hour.ago`; `git fsck --connectivity-only` reports no missing objects. Every commit, branch, reflog entry and staged file is kept. |
| 99 `.verification-cache` folders last touched before 10 November (old candidate Unity projects and Libraries, device captures, browser profiles, fixture databases) | 27 GB | Untracked review/test output. |
| 21,349 untracked or ignored files in 170 `Verification/Evidence` folders last touched before 10 November (screenshots, frames, videos, logs) | 26 GB | Tracked evidence in those folders stays, so links to committed files still work. Links to untracked captures from older review documents now point at missing files. |
| `Release/RuStore/Builds`: DirectLive298/305/309/312/318, FirstModeration130 and measurement APKs 314-319 | 3.7 GB | Superseded or test versions. Kept: `DirectLive313.apk` (live release) and `DirectLive319.apk` (current candidate), plus 319's Burst debug information. |
| `Unity/Builds` (sandbox and preview APKs) | 1.0 GB | Ignored test build output. |
| `E:\HOTR_BuildTemp` Review292 (Level 14 diagnostic builds), Review268/269/277 and the build logs of finished reviews 246-295 | 29.5 GB | Finished preview workspaces. Kept: `Release319`, `Device319`, `Release`, reviews 320-323 (in progress) and the shared Unity, GI and uv caches. |
| `.verification-cache/Live293/Backup_v313_Review291` | 0.3 MB | Review 291 rollback copy; `sync_release_snapshot.py --restore` now stops with a message. |

**Moved, not deleted:** 19 owner design packages (`Package`, `ArchiveAudit` and `Source` folders: Account R6, Daily Gift R1, Rain Cup R1, Teams 109-113, No Moves R3, Wellworks R1, UI Clarity R1, M68/M70/M71 sources, Launch R3 archive audit, the Nunito font archive), 1.0 GB, now in `ArtSource/DesignPackages/<former cache folder>/`. That folder is listed in `.gitignore` so it is not committed by accident.

**Kept on purpose in `.verification-cache`:** `Live293` (release snapshot), `MatchVillains237`, `references` (design PDFs: storybook, design guide, level reviews), `Review104` (VPS candidate cited by `Release/RuStore/WindowsVps/DEPLOY.md`), `Review93`, `Review105`, `Review122`, `Review126`, `Review127` and `Review130` (deployment and publication bundles), `WindowsVps`, `PinnedReplay83` and `Review272` (backend test inputs), every folder under 5 MB, and everything touched since 10 November (the other workstream's current reviews and suites). Before deletion, no file in the removed set matched a credential pattern.

**Left for the owner:** `Verification/Evidence/MatchVillains237` (48.7 GB) and `.verification-cache/MatchVillains237` (7.5 GB), the reference research behind the level adaptations, which was still being written today; the 8 GB of committed evidence (removing it from the working tree needs a commit, and from history a rewrite and force-push to GitHub); `Unity/Library` (12.6 GB) and `Live293/Game/Library` (12.8 GB), which are needed to work and build without a long reimport.


## Third cleanup, 14 November 2026 (owner decisions)

The owner decided: keep the Match Villains research as it is; delete the committed review evidence with a commit; remove the unused git copies of the Match Villains files. Before this round E: had fallen back to **1.6 GB free**, because the reviews since 12 November (321-380, `GoldenHeartFullQA371`, `SafeRestore321`) had put 100 GB into `E:\HOTR_BuildTemp`. After it, E: had **34 GB free**; the project folder is about 110 GB.

| Change | Size | Notes |
| --- | ---: | --- |
| Commit `4f5ca983` deletes 22,850 tracked files in `Verification/Evidence` | 8.0 GB on disk | The files stay in earlier commits, so git's pack stays at 6.4 GB; no history rewrite. GitHub `main` (4 commits, 15 evidence files) is unaffected. Kept: 1,099 files (0.13 GB) that code names by path, the `ServerReplay83/Native/Fixtures` folder that `ServerGameplay83Verification` reads, `GameplayAudit/Before` and `Promo121/Raw` inputs, files that `00_START_HERE`, `01_STATUS_AND_DECISIONS` or `Verification/README.md` cite by exact path, the files on GitHub `main`, files rewritten since 10 November and `MatchVillains237`. Documents that cite a whole evidence folder now point at a folder that holds only those kept files. |
| 10,083 unreachable blobs: copies of `Verification/Evidence/MatchVillains237` files | 24 GB | `git prune --expire=5.minutes.ago`; `git fsck --connectivity-only` clean. The Match Villains files themselves are untouched. |

**Recurring git copies.** The same 24 GB of unreachable blobs appeared on 12 November 13:37, 13 November 02:00 and 14 November 14:00-15:10, each time with no index change, no commit and no ref. This matches an agent's per-turn working-tree snapshot that hashes untracked files into git without keeping a reference. They will come back while `MatchVillains237` is untracked and not ignored; listing it in `.git/info/exclude` (local, not committed) would stop this. That is not done yet because it also hides the folder from `git status`.

**Finished level-review workspaces (14 November, later).** Deleted 37 folders in `E:\HOTR_BuildTemp`, `Review320` to `Review360` (38.8 GB): Unity 6 project copies, preview APKs and temporary build output of the Level 16-44 integration reviews, all last written on 12-13 November and each superseded by the next review. Their evidence is in `Verification/Evidence`, not in these folders, and each folder can be recreated by its review's `Prepare*`/`Integrate*` script. Kept: `Review331` (the shared Unity 6 workspace that the integration tools used through Level 50 at 03:44 on 14 November), `Review361`-`Review368`, `SafeRestore321`, `GoldenHeartFullQA371`, the other `GoldenHeart*` and `Visual37x`/`Visual380*` workspaces, `Release319`, `Device319`, `Release` and the shared caches. E: is now at **72 GB free**. `E:\Projects\World_Justice` (17.6 GB) is a separate, active project and was not touched.


## Fourth cleanup, 15 November 2026 (full project analysis, owner-requested)

The owner asked for a thorough analysis and removal of caches, logs, screenshots and unused assets, with the reference-app analysis data left untouched. E: went from **30 GB free to 120 GB free**.

**Protected and untouched:** the reference-app research (`Verification/Evidence/MatchVillains237`, `.verification-cache/MatchVillains237`, `Verification/Tools/MatchVillains237`, `Verification/Tools/MatchAdaptation251`, `.verification-cache/references`, every `Review245`-`Review259` folder, documents 237 and 245-259), `E:\HOTR_EV` (event and compatibility fixtures of 9 November), every git-tracked file, everything written on or after 14 November, the 418 files that tools name by path, `ArtSource`, both Python environments, the deployment bundles and backend test inputs, the RuStore Pay SDK, JDK toolchain and launch-plan package in `.verification-cache/RuStore81`, and the `Live293` release sources.

| Removed | Size | Notes |
| --- | ---: | --- |
| Regenerable caches in the project: `Unity/Library/Bee` and `PlayerDataCache`, `Unity/Logs`, `.verification-cache/Live293/Game/Library` and `Logs`, `RuStore81/Spike`, `RunnerBackups`, `Baseline80`, Python caches | 25.0 GB | Unity was closed and no lock file existed. The first Unity open of the main project recompiles scripts; `Library/Artifacts` (the import cache) is kept, so there is no full reimport. The `Live293` snapshot reimports if it is ever opened again; nothing has opened it since release 313. |
| Untracked screenshots and videos in `Verification/Evidence` and `.verification-cache` written before 14 November | 6.2 GB (8,099 files) | Mainly Gameplay79, Regression, Timing and RuStore81 runner captures. |
| Test APKs | 5.0 GB (18) | Review 264-267 and 281-283 previews, October baselines and incremental builds. `Release/RuStore/Builds` keeps 313 (live), 319, 0.9.162/329 (doc 371 candidate), 0.9.163-0.9.168 (14 November). |
| Logs written before 14 November | 0.1 GB (911) | |
| `E:\HOTR_BuildTemp`: `SafeRestore321`, `Review361`-`368`, `GoldenHeartLogoPreview`/`Background`/`Android`/`Pdf`, `Visual378`-`Visual380*`, `Device319`, `UnityCBMCrashes`, and the `Library` and `Temp` of `Review331` | 30.8 GB | `Review331` itself stays: the level-integration scripts require that clone and cannot recreate it. Kept: `GoldenHeartFullQA371` (active), `Release319` (clone template), `Release`, reviews 382-392 (today) and the shared caches. |
| `E:\HOTR_FontGradleCache` transform entries created 12-14 November | 15.1 GB | Per-build outputs of earlier Unity exports; no Gradle or Unity build was running. The 11 November base entries and today's entries stay. Gradle recreates any missing entry. |
| Unreachable git copies of the Match Villains files | 8 GB | Pruned; they are recreated by every working-tree snapshot (see the third cleanup). |

**Unused Unity assets.** A reference graph from the enabled build scenes, `Resources`/`StreamingAssets`/`Plugins`/`Editor` folders, scripts and project settings, following every GUID in scenes, prefabs, materials and data files, and treating any asset named in code or data or whose GUID appears in any repository text as used, found 41 unreferenced assets (47 MB) out of 4,204. None were removed: 40 MB are Option F branding font weights, the rest are Teams/Leaderboard design-contract JSON (pages under active redesign), untracked level and Level 30 laser-art candidates awaiting a decision, and font licence texts. Unity only packages referenced assets, so they do not enlarge the APK.

**Not removed, for the owner:** two empty folders at the drive root, `E:\HOTR_Review276Temp` and `E:\HOTR_Review297Temp` (a safety check stops removals at the drive root); `E:\LDPlayer` (84 GB, the emulator in use), `E:\vm` (57 GB), `E:\AndroidDev` (20 GB), `E:\HeartRainUnity6LTS95` (17 GB, the Unity 6 editor that builds the app), `E:\Projects\World_Justice` (a separate project).

### Recurring git copies stopped (15 November 2026, owner-approved)

The 24 GB of unreachable git objects came back within an hour of the fourth cleanup, because working-tree snapshots kept copying the untracked `Verification/Evidence/MatchVillains237`. With the owner's approval, `/Verification/Evidence/MatchVillains237/` was added to `.git/info/exclude`. That file is local and never committed. The research files are unchanged. `.verification-cache/MatchVillains237` was already ignored through `.gitignore`. The copies were then pruned with `git prune --expire=5.minutes.ago`, leaving 25 KiB of loose objects. `git fsck` is clean and E: has 110 GB free. Side effect: `git status` no longer lists that folder.

## Fifth cleanup, 19 November 2026 (owner-requested, disk full)

E: had 12 GB free; it now has 71 GB. Nothing tracked by git was deleted, and the reference-app data (MatchVillains237, MatchAdaptation251, `.verification-cache/references`, Review245–259) was not touched.

| Removed | Size |
| --- | ---: |
| `E:\HOTR_BuildTemp` Review382–Review460 workspaces (82 folders: test APKs, `CloneBackup`, caches; last written before 18 Nov 22:00; each is referenced only by its own review tools) | 33.2 GB |
| Gradle 9.3.1 `transforms` entries in `E:\HOTR_FontGradleCache` last written before 17 Nov 10:00 (no Gradle 9 daemon running; Gradle rebuilds missing entries) | 21.4 GB |
| `GoldenHeartFullQA371/Builds`: the v320 and StartupDiagnostic322–326 APKs from 14 Nov | 1.8 GB |
| Review screenshots/videos from before 17 Nov that no doc names, release candidates 0.9.165–0.9.167, and old logs (1,926 files) | 3.1 GB |
| Unreachable git objects | ~1 GB |

Kept: `.runtime` (today's Unity 2022 integrated build; its Library would be corrupted by a partial delete), Review447 and Review461–470, `GoldenHeartFullQA371`, `Release319`, `Review331`, and the APKs 313, 319, 0.9.162–0.9.164 and 0.9.168. The unused-asset scan found 36 unreferenced assets (46.6 MB, mostly the spare branding font set); they were not removed.

Largest remaining users outside the project's own build output: `Verification/Evidence/MatchVillains237` (61 GB) plus `.verification-cache/MatchVillains237` (7.5 GB), `E:\LDPlayer` (53 GB live emulator plus a 37 GB `repair-20261102` copy), and `E:\vm\Ubuntu` (57 GB).


## RuStore submission cleanup, 20 November 2026

Removed 29,025 files totaling 12,075,128,221 bytes (11.25 GiB) from six verified generated paths on E:. Unity and browser process checks cleared the cache targets. The 19 November Unity lock marker in the second clone could be opened exclusively. The cache paths contained zero reparse points. Each target was verified absent after removal.

| Removed | Bytes |
| --- | ---: |
| `.runtime/IntegratedBaseline/b20261119a/Game/Library` | 2,934,532,947 |
| `.runtime/IntegratedBaseline/b20261119b/Game/Library` | 9,118,953,919 |
| `.runtime/LoadingArtReview/ChromeV3`, `ChromeV3Late`, and `ChromeV4` | 21,548,002 |
| `.runtime/IntegratedBaseline/General.BeforeFixtureRepair.log` | 93,353 |

The two clones retain their source snapshots for reimport. The loading review retains its recordings. The integrated baseline retains the final `General.log` and curated `Verification/Evidence/IntegratedBaseline/Native_Checks.json`. The release build uses the active `GoldenHeartFullQA371` Android workspace and `HOTR_FontGradleCache`. E: free space measured 77.02 GiB before cache removal and 88.32 GiB after it. Volume readings include concurrent workspace activity.

The source review inventoried 4,125 Unity assets with metadata and searched 4,582 text files for GUID and filename references. The review protected Resources, StreamingAssets, Addressables, Editor, and Plugins paths. It found 22 candidates totaling 25,864,801 bytes. The largest three are older generated Option F SDF font atlases. Current font roles bind their bitmap variants. The rest are source font weights, design contracts, or attributions. The release validation keeps the canonical asset set for a stable input snapshot.
