$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review434';$utf8=[Text.UTF8Encoding]::new($false)
$f=Get-Content -LiteralPath (Join-Path $out 'Findings.json') -Raw|ConvertFrom-Json
if($f.status -ne 'PASS_LEVEL24_REVIEW434'){throw 'Completed qualification required before status update'}
$install=Get-Content -LiteralPath (Join-Path $out 'Phone\InstalledReceipt.json') -Raw|ConvertFrom-Json
$handoff=if($install.status -eq 'PASS_MANUAL_INSTALL434'){'Fresh manual opening remains ready, with32 moves,40 spirits,32 lights,16 boxes,eight closed cabinets,all masks15 and all tool stocks3; zero accepted actions, no automatic input or timeout.'}else{'Completion and retry were qualified, then additional moves were detected. The active attempt was preserved without a force-stop or reset. The next launch is set to manual mode with no automatic input or timeout. The verified retry opening had32 moves,40 spirits,32 lights,16 boxes,eight closed cabinets and all tool stocks3.'}
$doc=@"
# Level 24: persistent spirits and colored cabinets

17 November 2026. Owner approved Level23 and requested the next separate phone APK. This review covers **Level24 only**. Level25 has not started. Current state: **IN_REVIEW on the realme**. The final APK hash is verified. $handoff Approved QA433 was removed after its owner-approved report was archived. Main installed game/profile, backend catalog and RuStore release remain untouched.

## Reference and retained layout

Reference: Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L024.json. Original capture bytes and hashes are curated under Verification/Evidence/GoldenHeart/Review434/Reference/Receipt.json. The recorded reference has8 columns,10 rows and72 active cells; the owner-required adaptation retains9 columns,10 rows and82 active cells. Both cutouts and all obstacle positions stay unchanged. The ten extra-column ordinary colors are preserved.

Retained32 moves,16 Spirit Boxes /40 spirits and eight2x2 cabinets /32 lights. Corrected ten of the24 ordinary colors visible in the reference; all34 local authored tile positions survive opening validation. Seed58224 and the606x670 surface/mask remain unchanged. The reference uses no tools, selected starting boosters or continue. Both families are already known; there is no repeated obstacle tutorial.

## Corrected mechanics and presentation

- Applied the approved Level21 colored cabinet model to all eight cabinets. Opening takes no light. Adjacent matching colors take only their own remaining slots; each cabinet keeps an independent mask. The last light retires that four-cell cabinet. Same-activation deduplication remains; the disproved two-hit ceiling is absent.
- Reused approved centered cabinet artwork, opaque-art pivots, uniform sizing, larger shelf-aligned lights, four-color glass and timed goal flights. No artwork or GUID was replaced.
- The reference final-before frame shows ten spirits remaining and its final action reaches zero, disproving the previous six-per-turn cap. New Level24 uses the existing uncapped Spirit Box rule. Boxes persist until the shared quota is fulfilled, then all sixteen retire once. Open lids, prominent rising spirits, flights and retirement remain distinct phases.
- Header order is spirits, lights. The checked unaided route spends no tool stock or grants. All four tool stocks remain3.
- Retained exact predecessor JSON in HOTR_LegacyLevels434 and hash-based recovery in VersionedLevel117. Previous Level24 keeps its version1 checkpoint, fixed-order cabinets, two-hit ceiling and six-spirit cap. New Level24 uses version8 checkpoints. Older pre-integration Level24 art/model also remain available. Saved attempts are not silently rewritten.

## Qualification

Source Unity2022.3.62f3: **$($f.nativeChecks) native checks /$($f.gpuSamples) GPU readbacks**, zero engine errors. Tests cover geometry/colors/goals, independent cabinet masks, missing-color rejection, ten-spirit same-activation releases, quota persistence and exact final retirement, new/old checkpoint restoration, known-family tutorial suppression and HUD order. GPU readbacks cover closed/open/partial cabinet centering, actual light colors/size and approved spirit body textures. The spirit phase assertion samples the actual rise peak, rather than sampling after that phase has finished.

Regressions: legacy24 **72**, approved Level23 **1780**, Level16 spirits **684**, introductions **755**, saved definitions **777**. The saved fixture now checks current Level24 flags and exact predecessor recovery. No other level definition changes in this review.

Final Android build uses the existing qualified Unity6 clone, with **zero errors /$($f.buildWarnings) warnings**. The eight warnings are Android SDK repository/source-list connection failures; the APK builds successfully with the already installed SDK. Build settings and production guards are restored to their prior hashes. All generated work, logs, caches and APKs remain on E:.

Physical realme: **$($f.phoneFrames) audited frames**, actual Android opening swipe, then ordinary checked GameplayScreen inputs at normal playback speed, full clear and retry. All per-action moves, goals, box counts, cabinet HP and masks equal the native model. The route clears in**$($f.routeActions) actions /$($f.movesLeft) moves left**, with8 openings,32 light collections,8 cabinet retirements,40 spirits and16 box retirements counted once. Maximum spirits released in one ordinary turn:**$($f.maxGhosts)**. All required cabinet and spirit phases are observed; largest visible spirit scale is$($f.largestSpirit). Audited runtime errors/exceptions, obsolete regular colors/obstacle draws, bounds, light material and two-goal HUD mismatches are zero. This is not a wholly manual touch playthrough or a human balance certification.

Installed package: **com.heartoftherain.review434**, label **Golden Heart - Level24 Test**. APK: E:\HOTR_BuildTemp\Review434\GoldenHeart_GameplayReview434A.apk. SHA-256: $($f.apkSHA256). $handoff

## Remaining reference differences

The first reference swipe leaves31 moves /40 spirits /31 lights. Our same ordinary gesture leaves31 /40 /32 and opens two cabinets. All visible opening colors were rechecked against the original before frame; a128-seed probe produced no31-light checkpoint. The reference's extra green-light contact is not explained by the visible matches. A swap/fall contact rule is not established, so it remains open rather than introducing a speculative global rule.

The reference has8 columns versus the approved local9. Its trace clears in19 ordinary actions /13 moves left; the local checked route uses15 /17. Exact refill, gravity, cascades, RNG and human difficulty parity remain unverified. Unspecified direct-power light priority remains local. Earlier Review426 tutorial gaps remain open. Native tests flag board masking but do not independently GPU-certify SpriteMask clipping; the device captures and bounds audit provide separate evidence.

Evidence: Verification/Evidence/GoldenHeart/Review434/Comparison.html, Findings.json, NativeChecks.json, Phone/DeviceChecks.json, Phone/InstalledReceipt.json and Phone/CleanupReceipt.json. Device host, native fixture, build, collector, regression and strict findings tools are retained under Verification/Tools/Review434 and Unity/Assets/HeartOfTheRain/Verification/Editor.
"@
[IO.File]::WriteAllText((Join-Path $root 'Codex_Handoff\Documentation\434_LEVEL24_SPIRIT_AND_COLORED_CABINETS.md'),$doc,$utf8)
$head="17 November review434 LEVEL 24: Owner approved Level23. Preserved9x10/82 cells,32 moves,16 Spirit Boxes/40 spirits,eight cabinets/32 lights, all obstacle positions and seed58224. Corrected ten reference-visible colors; retained ten extra-column colors. Reused approved centered larger colored cabinets and independent masks; removed the disproved six-spirit cap only for new Level24. Exact predecessor/version1 retained; new checkpoints version8. Native$($f.nativeChecks)/$($f.gpuSamples) GPU; legacy24 72, Level23 1780, spirits684, intro755 and saved777 regressions pass. Android errors0/warnings$($f.buildWarnings). Realme:$($f.phoneFrames) frames, actual OS opening, checked-handler ordinary clear in$($f.routeActions) actions/$($f.movesLeft) left, retry, all8/32/8 cabinet and40/16 spirit accounting exact; zero audited runtime/render/bounds/material/HUD faults. Installed hash verified; additional post-test play preserved, next launch manual. Approved QA433 archived/removed; main game/profile/catalog untouched. Reference8-column adaptation, extra opening green-light contact, refill/power priority and human balance parity remain open, as do earlier Review426 tutorial gaps. Level24 IN_REVIEW; Level25 not started. See434_LEVEL24_SPIRIT_AND_COLORED_CABINETS.md and Verification/Evidence/GoldenHeart/Review434/Comparison.html."
foreach($name in @('00_START_HERE.md','01_STATUS_AND_DECISIONS.md')){$path=Join-Path $root ('Codex_Handoff\Documentation\'+$name);$text=[IO.File]::ReadAllText($path);if(!$text.Contains('17 November review434 LEVEL 24:')){$break=$text.IndexOf("`n");$text=$text.Substring(0,$break+1)+"`r`n"+$head+"`r`n"+$text.Substring($break+1);[IO.File]::WriteAllText($path,$text,$utf8)}}
$prior=Join-Path $root 'Codex_Handoff\Documentation\433_LEVEL23_ORDINARY_OPENING_BEDS_AND_FLOOR.md';$text=[IO.File]::ReadAllText($prior)
$text=$text.Replace('Current state: **IN_REVIEW on the realme**.','Current state: **OWNER APPROVED on17 November2026**. Superseded on the phone by the separate Level24 Review434 after its qualification; owner-approved report archived before QA433 uninstall. Original Level23 qualification follows.')
[IO.File]::WriteAllText($prior,$text,$utf8)
'PASS: Level24 current handoff and owner-approved Level23 status updated.'
