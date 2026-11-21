param([string]$BuildSuffix='A')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review438'
$utf8=[Text.UTF8Encoding]::new($false)
$f=Get-Content -LiteralPath (Join-Path $out 'Findings.json') -Raw|ConvertFrom-Json
if($f.status -ne 'PASS_LEVEL27_REVIEW438'){throw 'Completed native and physical qualification required'}
$handoff=if($f.installedHandoff.status -eq 'PASS_MANUAL_INSTALL438'){'Fresh manual Level 27 remains ready with 16 moves, 45 spirits, 54 grass cells, fourteen Spirit Boxes, all tool stocks at 3, and zero accepted actions. There is no automatic play or timeout.'}else{'Additional post-test play was preserved; next launch is manual.'}
$regressionText=($f.regressions|ForEach-Object{$_.name+' '+$_.checks})-join ', '
$doc=@"
# Level 27: persistent Spirit Boxes and joined grass

17 November 2026. Owner approved Level 26 Review437 and requested the next phone APK. State: **IN_REVIEW on the realme**. $handoff Approved QA437 was archived and removed after the replacement passed. Main installed game/profile, backend catalog and RuStore release remain untouched.

The new Level 27 preserves the full 9-column / 11-row board, fourteen Spirit Box positions, 54 one-hit bed positions, 45-spirit quota and all 31 authored ordinary-tile positions. The reference opening has **16 moves**; the previous local definition supplied 21 as an easier proposal. Restored 16 and corrected eleven lower-row Sun/Drop colors. The thirteen opening Hearts at the top remain unchanged. Regular tiles still use only Leaf, Heart, Sun and Water Drop.

The new definition removes the disproved six-release ceiling, while retaining per-activation contact deduplication. Spirit Boxes persist after individual contacts and retire together only when the shared quota reaches zero. Reused the approved Murom chest, open lid, prominent rising spirit, objective flight and finite retirement effects. Joined grass-green beds and falling leaves replace the old disconnected purple presentation. Known obstacle families do not repeat their introductory tutorial; no starting boosters, free tool or automatic continue are added.

Exact pre-change JSON is retained in HOTR_LegacyLevels438. VersionedLevel117 resolves saved attempts by hash to the previous 21-move, capped-release rules, preserving their RNG and checkpoints. The resumed deferred work was applied as narrow Level 27 changes on top of the approved Level 26 source. Level 26 data and renderer remain byte-identical; its predecessor path and recovery tests remain in place. Current Level 26 passes a fresh native regression.

Source Unity2022.3.62f3 passes **$($f.nativeChecks) checks / $($f.gpuSamples) GPU pixel samples**, zero engine errors. Coverage includes the exact opening, one-contact deduplication, shared quota/retirement, old rules, four regular colors, checkpoint recovery after each action, connected-bed topology, cell centers and internal seams, visible Spirit Box stages, bounded HUD values and timed bed removal. The native clear uses **$($f.routeActions) ordinary actions / $($f.movesLeft) moves left**, releasing exactly 45 spirits, removing 54 beds and retiring all fourteen emitters once. The largest ordinary chain releases $($f.maxGhostsInTurn) spirits, confirming that it is not silently capped at six.

A fresh 128-seed opening and second-action probe selects local seed58315. The only exact first-counter candidate permits a two-move clear and is rejected. The selected seed does not allow a win on the second action; it leaves **15 moves / 45 spirits / 44 beds**, versus **43 beds** in the reference. This keeps the known counter discrepancy explicit instead of claiming exact cascade parity.

Regressions pass: **$regressionText**. Android uses the existing qualified Unity6 clone, with zero Unity build errors / $($f.buildWarnings) warnings. Source engine is unchanged. Build settings and production guards are restored by hash. Generated workspaces, caches, logs and APKs stay on E:.

Physical realme passes **$($f.phoneFrames) audited frames**: actual Android opening swipe, subsequent ordinary GameplayScreen handler inputs at normal playback speed, full clear and retry. Every per-action move count, goal count and remaining box count matches native. Open lids, rising spirits, retirement, joined grass and leaf phases are observed; largest sampled spirit scale is $($f.largestSpirit). Runtime errors/exceptions, retired regular colors, old obstacle draws, connected-bed mesh, bounds and HUD mismatches are zero in those audits. This is not a wholly manual touch playthrough or a human difficulty certification.

The reference trace uses nineteen ordinary actions and a 900-coin continue granting five moves, finishing with two moves. Local checked play clears in ten without tools or continue. Later refill/RNG/cascade behavior, exact sound/effect timing and human difficulty remain unverified. Approved Murom artwork intentionally differs from the reference artwork. Earlier Review426 tutorial gaps remain open. Native mask flags and sampled physical bounds do not independently certify every GPU clipping edge.

Installed package: **com.heartoftherain.review438**, label **Golden Heart - Level 27 Test**. APK: E:\HOTR_BuildTemp\Review438\GoldenHeart_GameplayReview438$BuildSuffix.apk. SHA-256: $($f.apkSHA256).

Evidence: Verification/Evidence/GoldenHeart/Review438/Comparison.html, Findings.json, NativeChecks.json, Phone/DeviceChecks.json, Phone/InstalledReceipt.json and Phone/CleanupReceipt.json. Reproducible native/build/device/regression tools are retained in Verification/Tools/Review438. Level 28 is not started in this review.
"@
[IO.File]::WriteAllText((Join-Path $root 'Codex_Handoff\Documentation\438_LEVEL27_SPIRIT_BOXES_AND_JOINED_GRASS.md'),$doc,$utf8)
$head="17 November review438 LEVEL 27: Owner approved Level26 Review437. Narrowly resumed deferred27 atop current source; Level26 data/renderer and saved-definition recovery retained. Preserved full9x11/99 cells,14 emitters,45 spirits,54 beds and31 tile positions. Restored reference16 moves from local21, corrected11 Sun/Drop colors, removed disproved six-release ceiling only for new27 and enabled approved joined grass/leaves/open/rising/retirement visuals. Exact prior JSON/capped rules/checkpoints retained. Seed58315 rejects known two-move clear but first44 beds versus reference43 remains explicit. Native$($f.nativeChecks)/$($f.gpuSamples) GPU samples; regressions:$regressionText. Android errors0/warnings$($f.buildWarnings). Realme:$($f.phoneFrames) audited frames, actual OS first swipe, checked-handler clear in$($f.routeActions)/$($f.movesLeft) left,45 spirits/54 beds/14 retirements, required effects and retry; zero audited runtime/render/mesh/bounds/HUD faults. Installed hash verified. $handoff Approved QA437 archived/removed; main app/profile/catalog untouched. Reference uses19 moves plus+5 continue; human balance/exact later refill/cascade and Review426 tutorial gaps remain open. Level27 IN_REVIEW;28 not started. See438_LEVEL27_SPIRIT_BOXES_AND_JOINED_GRASS.md and Verification/Evidence/GoldenHeart/Review438/Comparison.html."
foreach($name in @('00_START_HERE.md','01_STATUS_AND_DECISIONS.md')){
 $path=Join-Path $root ('Codex_Handoff\Documentation\'+$name);$text=[IO.File]::ReadAllText($path)
 if(!$text.Contains('17 November review438 LEVEL 27:')){$break=$text.IndexOf("`n");$text=$text.Substring(0,$break+1)+"`r`n"+$head+"`r`n"+$text.Substring($break+1);[IO.File]::WriteAllText($path,$text,$utf8)}
}
$prior=Join-Path $root 'Codex_Handoff\Documentation\437_LEVEL26_CONTINUOUS_PILLARS_AND_ROCKET_OPENING.md'
$text=[IO.File]::ReadAllText($prior).Replace('State: **IN_REVIEW on the realme**.','State: **OWNER APPROVED on 17 November 2026**. Superseded by qualified Level27 Review438; original qualification follows.')
[IO.File]::WriteAllText($prior,$text,$utf8)
'PASS: current Level27 handoff and approved Level26 status updated.'
