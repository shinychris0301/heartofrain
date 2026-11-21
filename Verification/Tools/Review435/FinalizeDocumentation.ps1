$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review435';$utf8=[Text.UTF8Encoding]::new($false)
$f=Get-Content -LiteralPath (Join-Path $out 'Findings.json') -Raw|ConvertFrom-Json
if($f.status -ne 'PASS_LEVEL25_REVIEW435'){throw 'Completed qualification required before status update'}
$handoff=if($f.installedHandoff.status -eq 'PASS_MANUAL_INSTALL435'){'Fresh manual Level 25 remains ready, with 38 moves, all four goals, a Blue 12 lock, all tool stocks at 3, zero accepted actions, and no automatic play or timeout.'}else{'Additional post-test play was preserved without a stop or reset. The next launch is manual, with no automatic play or timeout.'}
$regressionText=($f.regressions|ForEach-Object{$_.name+' '+$_.checks})-join ', '
$doc=@"
# Level 25: three-color vault and hidden cabinet payload

17 November 2026. Owner approved Level 24 and requested the next phone APK. This review covers **Level 25 only**. Level 26 has not started. State: **IN_REVIEW on the realme**. The installed APK hash is verified. $handoff Approved QA434 was removed after its owner-approved report was archived. Main installed game/profile, backend catalog and RuStore release remain untouched.

## Reference and opening

Reference: Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L025.json. Eleven original opening, first-action, phase and terminal captures are hash-verified in Verification/Evidence/GoldenHeart/Review435/Reference/Receipt.json.

Preserved the exact nine-column, eleven-row, 80-cell mask, both cutouts, 38 moves, all obstacle positions and the local eight starting floor cells. The opening has twenty ordinary tiles, 44 one-hit beds and a 4x4 vault. Four goals are eight coins, eight lights, 44 beds and 72 uncovered floor cells. Corrected eleven ordinary opening colors; all twenty authored positions survive palette preparation. Regular tiles remain Leaf, Heart, Sun and Water Drop. No tools, starting boosters, continue or repeated known-family tutorial are required.

The original screenshot shows **Blue 12**, the first after-frame explicitly shows **Yellow 20**, and the fifth action shows **Green 10**. The previous local adaptation used Sun 12 / Drop 10 / Leaf 10, reversing the first two colors and understating the yellow quota. New safeLockVersion2 uses **Water Drop 12 / Sun 20 / Leaf 10**. A 256-seed probe selects seed58358, which reaches the same first Yellow20 phase; its grass count is32 versus reference35. Later RNG/cascade equivalence is not claimed.

## Model and presentation changes

- Wrong colors cannot debit the active vault lock. Each phase changes only when its actual quota reaches zero. The live color/count marker now occupies the exact center of the 4x4 footprint, instead of the previous raised location. Timed presentation samples individual contacts rather than jumping to a turn's final state.
- Reused approved safe artwork with a uniform 0.8 scale in both axes; no vertical stretching or artwork/GUID replacement. The fixed frame and two door regions animate apart before the cover disappears. The smaller vault remains inside its physical footprint.
- Opening reveals exactly eight uncredited coins and two 2x2 cabinets, filling the sixteen concealed cells. The opening wave preserves all eight coins, matching the reference reveal frame. Goal credit occurs only when actual items are collected.
- Revealed cabinets reuse approved centered artwork, larger shelf-aligned lights, independent four-bit masks and timed colored flights. Matching adjacent colors remove their own present slots; the final light retires its cabinet. Same-activation deduplication remains; there is no arbitrary two-hit ceiling in the new definition.
- Reused the approved joined grass-green bed surface, matching goal icon and falling leaves. Floor transport version2 propagates from covered contacts along outgoing paths at actual times. HUD order is coins, lights, beds, floor.
- Exact predecessor JSON is retained in HOTR_LegacyLevels435. VersionedLevel117 restores its old lock, cabinet and floor rules by hash with a version3 checkpoint. New Level25 uses version8 checkpoints. Older pre-integration model/art remain available. No saved attempt is silently rewritten.

## Verification

Source Unity2022.3.62f3 passes **$($f.nativeChecks) checks /$($f.gpuSamples) GPU readbacks**, zero engine errors. Tests cover all opening colors, geometry, goals, wrong-color rejection, Blue12/Yellow20/Green10 transitions, exact payload, opening-wave protection, independent revealed cabinet masks, contact-timed marker values, exact new/old checkpoints and known-family tutorial suppression. GPU checks verify the uniformly scaled vault/doors and the 44-cell joined grass surface: every center and internal vertical seam is opaque, and an isolated hit removes only its own cell.

Regressions pass: **$regressionText**. Shared safe, cabinet and floor behavior remain covered by the approved earlier fixtures. The saved-definition fixture now explicitly checks the new Level25 flags and predecessor recovery. No other level definition changes in this review.

The native route clears all four targets in **$($f.routeActions) ordinary actions /$($f.movesLeft) moves left** without tools. Eight coins, eight cabinet-member cells, 44 beds, eight coin collections, two cabinet openings, eight lights, two cabinet retirements and 72 new floor cells are counted once. The compiled opening animation retains 34 sampled frames.

Final Android APK uses the existing qualified Unity6 clone, with **zero build errors /$($f.buildWarnings) warnings**. Source engine is unchanged. Clone project settings and production build guards are restored to their prior hashes; generated work, logs, caches and APKs remain on E:.

Physical realme passes across **$($f.phoneFrames) audited frames**: actual Android opening swipe, remaining ordinary GameplayScreen handler inputs at normal playback speed, full clear and retry. Every per-action move count, goal, lock, cabinet HP and mask agrees with native. Blue/yellow/green locks, opening doors, joined grass/leaves, spreading floor and cabinet phases are observed. Audited runtime errors/exceptions, retired tile/obstacle draws, bounds, lock position/count, mesh, light material and HUD mismatches are zero. This is not a wholly manual touch playthrough or a human balance certification.

Installed package: **com.heartoftherain.review435**, label **Golden Heart - Level 25 Test**. APK: E:\HOTR_BuildTemp\Review435\GoldenHeart_GameplayReview435A.apk. SHA-256: $($f.apkSHA256).

## Remaining differences

Reference first move leaves37 moves /35 beds /Yellow20; local first move leaves37 /32 /Yellow20. The retained reference clears in27 ordinary moves /11 left; the checked local route uses11 /27 left. Exact refill, gravity, cascades, RNG and human difficulty equivalence remain unverified. Both traces are assisted tests rather than player balance measurements.

The reference hides the floor beneath the closed vault; exact initial coverage positions are not established. Local eight starting cells under the future coins remain an explicit retained choice. Artwork follows the approved Murom style. Unspecified direct-power light priority stays local. Earlier Review426 tutorial gaps remain open. Native tests flag board masking but do not independently GPU-certify SpriteMask clipping; actual phone captures and bounds audits provide separate evidence.

Evidence: Verification/Evidence/GoldenHeart/Review435/Comparison.html, Findings.json, NativeChecks.json, Phone/DeviceChecks.json, Phone/InstalledReceipt.json and Phone/CleanupReceipt.json. Build, native, reference-probe, host, collection, handoff and regression tools are retained in Verification/Tools/Review435 and Unity/Assets/HeartOfTheRain/Verification/Editor.
"@
[IO.File]::WriteAllText((Join-Path $root 'Codex_Handoff\Documentation\435_LEVEL25_BLUE_YELLOW_GREEN_VAULT.md'),$doc,$utf8)
$head="17 November review435 LEVEL 25: Owner approved Level24. Preserved9x11/80 cells,38 moves,44 beds,4x4 vault/eight coins/two cabinets/eight lights/72 floor targets. Corrected11 opening colors and the reference Blue12/Yellow20/Green10 lock sequence; live marker centered, approved vault uniformly scaled, doors animated, joined grass/leaves, colored cabinet masks and floor2 applied. Exact predecessor/version3 retained; new checkpoints version8. Seed58358 matches first Yellow20;32 beds versus reference35 remains explicit. Native$($f.nativeChecks)/$($f.gpuSamples) GPU; regressions:$regressionText. Android errors0/warnings$($f.buildWarnings). Realme:$($f.phoneFrames) frames, actual OS opening, checked-handler clear in$($f.routeActions)/$($f.movesLeft) left, exact payload/goals, retry and all required phases; zero audited runtime/render/bounds/lock/mesh/material/HUD faults. Installed hash verified; $handoff Approved QA434 archived/removed, main game/profile/catalog untouched. Exact later refill/cascade/human balance, hidden floor seeds and prior Review426 tutorial gaps remain open. Level25 IN_REVIEW; Level26 not started. See435_LEVEL25_BLUE_YELLOW_GREEN_VAULT.md and Verification/Evidence/GoldenHeart/Review435/Comparison.html."
foreach($name in @('00_START_HERE.md','01_STATUS_AND_DECISIONS.md')){$path=Join-Path $root ('Codex_Handoff\Documentation\'+$name);$text=[IO.File]::ReadAllText($path);if(!$text.Contains('17 November review435 LEVEL 25:')){$break=$text.IndexOf("`n");$text=$text.Substring(0,$break+1)+"`r`n"+$head+"`r`n"+$text.Substring($break+1);[IO.File]::WriteAllText($path,$text,$utf8)}}
$prior=Join-Path $root 'Codex_Handoff\Documentation\434_LEVEL24_SPIRIT_AND_COLORED_CABINETS.md';$text=[IO.File]::ReadAllText($prior).Replace('Current state: **IN_REVIEW on the realme**.','Current state: **OWNER APPROVED on17 November2026**. Superseded on the phone by qualified Level25 Review435; report archived before QA434 removal. Original Level24 qualification follows.');[IO.File]::WriteAllText($prior,$text,$utf8)
'PASS: current Level25 handoff and approved Level24 status updated.'
