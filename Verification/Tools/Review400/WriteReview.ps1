$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review400'
function ReadJson($name){Get-Content -LiteralPath (Join-Path $out $name) -Raw -Encoding UTF8 | ConvertFrom-Json}
function Html($value){[Net.WebUtility]::HtmlEncode([string]$value)}
$inventory=ReadJson 'CampaignInventory.json'
$diagnostics=ReadJson 'NativePlayerDiagnostics.json'
$phone=ReadJson 'Phone\DeviceChecks.json'
$emulator=ReadJson 'LDPlayer\DeviceChecks.json'
$phoneClean=@($phone.levels|Where-Object {$_.status -eq 'Won' -and !$_.error -and $_.errors -eq 0 -and $_.exceptions -eq 0})
$emulatorClean=@($emulator.levels|Where-Object {$_.status -eq 'Won' -and !$_.error -and $_.errors -eq 0 -and $_.exceptions -eq 0})
$emulatorFailures=@($emulator.levels|Where-Object {$_.error -or $_.status -eq 'FAILED'})
$recheck=ReadJson 'LDPlayerRecheck\DeviceChecks.json'
$recheck4=$recheck.levels|Where-Object level -eq 4
if(!$recheck4 -or $recheck4.status -ne 'Won' -or $recheck4.error){throw 'The extra emulator Level 4 recheck is not complete'}
$covered=@(@($phoneClean+$emulatorClean)|Select-Object -ExpandProperty level -Unique | Sort-Object)
if($covered.Count -ne 50 -or @($covered|Where-Object {$_ -lt 1 -or $_ -gt 50}).Count -gt 0 -or $phone.errors -ne 0 -or $phone.exceptions -ne 0 -or $emulator.errors -ne 0 -or $emulator.exceptions -ne 0){throw 'A clean native result for every level across the two devices is required'}
$visual=ReadJson 'PowerBoosterVisualsFinal\UnityCheck.json'
$intro=ReadJson 'Introductions\ObstacleIntroduction98.json'
$first=ReadJson 'FirstStart\Report.json'
$build=ReadJson 'BuildE\BuildReceipt.json'
$manual=ReadJson 'ManualChecks.json'
if($manual.status -ne 'PASS_NATIVE_TOUCH_SAMPLE_WITH_REVIEW_FINDINGS'){throw 'Normal-speed touch sample is not complete'}
$notes=@{
 4='Fixed: missing live floor introduction.'
 7='Fixed: missing live Violet introduction.'
 9='Early difficulty priority: only 1/3 visible-policy clears; one opening legal swap.'
 10='Fixed: missing live Safe introduction. Phase quotas remain locally authored.'
 17='Approved free Ram opening; automatic action, not a guided touch lesson.'
 21='Nine-row minimum differs from eight-row reference.'
 22='Approved free Axe opening; automatic action, not a guided touch lesson.'
 23='Approved free Axe opening; automatic action, not a guided touch lesson.'
 26='Difficulty priority: no simple-policy clears; six authored Rockets make the zero-swap opening actionable.'
 27='21 moves locally versus 16 in native reference.'
 28='Five opening Seekers substitute for unimplemented reference starting-aid eligibility.'
 29='Nine-column adaptation; authored Seekers are not reference Sky Drop eligibility.'
 30='Nine-column adaptation; power-only Laser stages are present.'
 32='Nine-column adaptation; initially bare Soil is intentional.'
 33='Local ten-spirit command limit, based on one observed opening; universal cap unverified.'
 35='Local two-hit Violets use an overlapping blossom layer; exact durability parity unverified.'
 36='Difficulty priority; local cabinet-hit cap and starting Seekers affect pacing.'
 38='Difficulty priority; nine-column adaptation and local cabinet pacing.'
 39='Level-specific whole Spirit Box bank release; not a universal rule.'
 40='Nine-column adaptation; one authored Orb.'
 41='Egg rule parity open: native first action removes 20, earlier local comparison removes 3; cascades differ.'
 42='Egg/crate first combo differs in retained comparison; layering/contact parity open.'
 44='Difficulty priority: no simple-policy clears; six authored opening powers.'
 45='Nine-column adaptation; later reference fields are provisional notes.'
 46='Nine-column adaptation; later reference fields are provisional notes.'
 47='Difficulty priority; local eleven rows versus ten in reference notes.'
 48='Local eleven rows versus ten; larger pillar and additional starting floor cells need a separate candidate.'
 49='Major reference gap: local board approximates the state after a guided Orb pair, omitting its layered opening.'
 50='44 moves and four opening powers locally versus 22 moves in reference; finale balance is not equivalent.'
}
$priority=@(9,26,36,38,44,47,49,50)
$rows=@(foreach($l in $inventory.levels){
 $d=$diagnostics.levels | Where-Object level -eq $l.level
 $p=$phoneClean | Where-Object level -eq $l.level
 $deviceFolder='Phone'
 if(!$p){$p=$emulatorClean|Where-Object level -eq $l.level;$deviceFolder='LDPlayer'}
 if($p.status -ne 'Won' -or $p.remainingGoals -ne 0 -or $p.error){throw ('Invalid device clear '+$l.level)}
 $v=@($d.trials|Where-Object {$_.policy -eq 'visible' -and $_.status -eq 'Won'}).Count
 $r=@($d.trials|Where-Object {$_.policy -eq 'random' -and $_.status -eq 'Won'}).Count
 $goals=($l.goals|ForEach-Object {$_.family+': '+$_.count}) -join '; '
 $geometry=('{0} columns / {1} rows / {2} cells' -f $l.columns,$l.rows,$l.activeCells)
 $refGeometry=('{0} x {1}' -f $l.reference.columns,$l.reference.rows)
 $note=if($notes.ContainsKey([int]$l.level)){$notes[[int]$l.level]}else{'No new fault found in this pass; exact reference timing/contact rules and human balance remain unverified.'}
 $routeDefaultSeed=$d.trials[0].seed
 [pscustomobject]@{level=$l.level;board=$geometry;moves=$l.moves;goals=$goals;referenceBoard=$refGeometry;referenceMoves=$l.reference.moves;visibleWins=$v;randomWins=$r;samplePerPolicy=3;openingLegalSwaps=$d.openingLegal;defaultSeed=$routeDefaultSeed;nativeRouteSeed=$p.seed;nativeUsesDefaultSeed=($p.seed -eq $routeDefaultSeed);nativeStatus=$p.status;nativeActions=$p.acceptedActions;nativeRemainingMoves=$p.remainingMoves;nativeDevice=$deviceFolder;maxVacancies=$p.maxVacancies;routeOrigin=$p.routeOrigin;introductions=$p.introductions;note=$note;priority=($l.level -in $priority);sourceSha256=$l.sourceSha256}
})
$summary=[pscustomobject]@{
 status='FIRST_PASS_COMPLETE_WITH_REFERENCE_AND_BALANCE_GAPS';date='2026-11-15';levelsReviewed=50
 modelTrials=$diagnostics.trials;modelWins=$diagnostics.wins;modelLosses=$diagnostics.losses;modelFaults=$diagnostics.faults
 checkpointChecks=($diagnostics.levels.trials|Measure-Object checkpointChecks -Sum).Sum
 phoneDevice=$phone.device;phoneLevelsCleared=$phoneClean.Count;phoneErrors=$phone.errors;phoneExceptions=$phone.exceptions
 phoneErrorSource='In-app Application.logMessageReceived callbacks during the BD scripted batch; not all native driver logs or later manual input.'
 emulatorDevice=$emulator.device;emulatorLevelsCleared=$emulatorClean.Count;emulatorErrors=$emulator.errors;emulatorExceptions=$emulator.exceptions
 emulatorReadinessFailures=$emulatorFailures;emulatorLevel4Recheck=$recheck4
 androidLevelsCovered=$covered.Count;alternativeSeedNativeRoutes=@($rows|Where-Object {!$_.nativeUsesDefaultSeed}).Count
 nativeCoverageSources=@('Phone/DeviceChecks.json: Levels 1-44 from B, resumed 45-50 from D on the same realme; raw B prefix is retained.','LDPlayer/DeviceChecks.json: overlapping C run with 21 clears and one Level 4 readiness timeout; original failure retained.','LDPlayerRecheck/DeviceChecks.json: fresh-namespace F 3-to-4 transition, no concurrent build, visible launch handoff; does not erase the original timeout.')
 firstStartGestureChecks=$first.checks;introductionChecks=$intro.checks;powerBoosterVisualChecks=$visual.checks
 buildErrors=$build.errors;buildWarnings=$build.warnings;apkSha256=$build.apkSha256
 fixes=@('Live floor introduction at Level 4','Live Violet introduction at Level 7','Live Safe introduction at Level 10')
 manualChecks=$manual
 limitations=@('Scripted 2x Android playback invokes GameplayScreen commands, not touch delivery or human play.','Thirty-eight checked win routes select an alternative refill seed; this does not establish a default-seed winning route for every board.','Three seeds per simple policy do not establish player win rates.','Batch PNGs are Unity frame captures. The isolated scene initially omitted the native launch-curtain handoff; E corrects it for OS-visible manual checks.','Terminal presentation is deferred in the isolated harness: Home settlement, celebrations, chapter progression, backend, ads and purchases are outside this run.','No level masks, objectives, move budgets, reward data or obstacle rules changed.','No release APK or hosted catalog was published.','Native build uses the existing Unity 6 Android clone; source Editor tests use Unity 2022.3.62f3.')
 levels=$rows
}
$summary|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $out 'ReviewSummary.json') -Encoding UTF8
$md=New-Object Collections.Generic.List[string]
$md.Add('# Review 400 — Levels 1–50 gameplay audit')
$md.Add('')
$md.Add('15 November 2026. The first complete local campaign review is finished, with reference and balance gaps still open. The actual M48 campaign bindings were inventoried, all fifty boards were exercised through the production model and Android GameplayScreen, and their native opening captures were visually inspected. Three missing first-encounter lessons were corrected. This is not a claim of exact Match Villains parity or completed human playtesting.')
$md.Add('')
$md.Add('## Changes and verified behavior')
$md.Add('')
$md.Add('- Added floor (Level 4), Violet (Level 7), and Safe (Level 10) introduction descriptors in all five supported languages. Floor detection uses actual covered cells and excludes Soil. Floor artwork resolves through the live floor renderer. Existing replay/retry suppression and approved 1.5-second foreground display timing remain intact.')
$md.Add('- Corrected a stale Rocket verification fixture that assumed Level 16 still had a particular exposed gem. The assertion now selects a real shaped-row gem from the actual campaign; no Rocket runtime rule changed.')
$md.Add('- Added reproducible inventory, forward-only difficulty diagnostics and an isolated native review harness. No level masks, move counts, goals, authored tiles/powers, economy, inventory or obstacle mechanics were changed.')
$md.Add('')
$md.Add('## Evidence and scope')
$md.Add('')
$md.Add(('- Unity 2022 production model: 50 levels, {0} forward-only trials across three seeds and two policies, {1} clears / {2} losses / {3} faults; {4} checkpoint-action comparisons. These are diagnostic policy outcomes, not human win rates.' -f $diagnostics.trials,$diagnostics.wins,$diagnostics.losses,$diagnostics.faults,$summary.checkpointChecks))
$md.Add('- Each action validates the model, exact one-move debit, goal terminal state and legal continuation. Free opening Ram/Axe actions remain free. Bounded searches provide checked win routes for the five levels not cleared by either simple policy.')
$md.Add(('- Android GameplayScreen: {0} clean realme level results cover all fifty levels, each reaching Won with zero remaining goals and zero in-app Unity error/exception callbacks. An overlapping LDPlayer run has {1} clears and one Level 4 readiness timeout after three actions. The fresh F 3-to-4 transition completes with the visible launch handoff and no concurrent build; the first timeout remains recorded and its cause is unproven. The phone switched apps after Level 44; D resumes its retained B results on the same realme. Batch playback was 2x and called the real command handlers, not simulated touches. Of the fifty win routes, {2} use an alternative refill seed, so default-seed solvability is not established for every level. Normal-speed touch checks are separate in ManualChecks.json. No real profile, inventory, payment or server was used.' -f $summary.phoneLevelsCleared,$summary.emulatorLevelsCleared,$summary.alternativeSeedNativeRoutes))
$md.Add(('- Native Editor checks: introductions {0}; first-start gesture suite {1}; original power/booster visual assertions {2} ({3} power clips, {4} booster effects, {5} power kinds). Obstacle art, crate stages/fragments and Spirit Box open/flight/burst bindings pass.' -f $intro.checks,$first.checks,$visual.checks,$visual.powerClips,$visual.boosterEffects,$visual.powerKinds))
$md.Add('- Opening and terminal PNGs are Unity frame captures under Review400/Phone; all fifty openings and the three new introduction cards were inspected. The isolated scene initially bypassed LaunchPage and left the native Android curtain over those rendered frames. E adds the normal SubmitLogoFrame handoff after the prepared gameplay frame; subsequent manual evidence uses actual OS screen captures and touch input. This harness defect does not demonstrate a production LaunchPage fault. Contact sheets are resized inspection aids; originals remain unchanged. Vacancies include authored bare Soil and temporarily sealed regions; a count alone is not a refill failure.')
$md.Add('- APKs B/C/D/E have zero build errors/warnings. B supplied realme Levels 1–44; D resumes 45–50 on the same phone and excludes background time from QA deadlines. C supplies an overlapping emulator prefix. E fixes the isolated native-curtain handoff for touch checks. The first QA APK had a screenshot-path error, fixed in B onward. The earlier visual verifier failure was a stale test fixture, not a proven runtime Rocket defect. Earlier receipts remain qualified, rather than being relabeled as passes.')
$md.Add('- Normal-speed Android touch sample: one legal swipe, Hammer/Axe/Ram/Atlas buttons, Rain Seeker and Rocket taps, and pause/resume pass by reviewed OS captures. All four tool counts change 3 to 2 without consuming moves. Level 9 was sampled for three ordinary moves: objectives change 86/78 to 82/72 to 81/71 to 81/71, while moves fall 26 to 23. The third legal match makes no objective progress; this reinforces the early difficulty priority. This sample is not a full manual clear or a human participant test.')
$md.Add('- Driver compatibility remains qualified: the manual process log contains native Mali allocator errors probing R8/RGBA_10101010 at startup. No related visible corruption was observed; successful fallback is not independently proven. Logcat exposes no Unity-tag lines, so its empty Unity filter is not reported as a zero-error manual result. The all-level zero-error figures come from the in-app Unity log callback during the scripted run.')
$md.Add('- Recheck fixture: E displayed a storage error before managed startup despite ample guest free space. Its old IL2CPP extraction directory belonged to the previous app UID and denied access. Package-local cleanup did not remove protected old files. F uses a fresh isolated namespace and an app-created external directory, starts correctly and clears the 3-to-4 transition. No Android permission/security settings or main-app data were changed. See LDPlayerRecheck/E_FixtureFailure.json, Startup.log and RecheckReceipt.json.')
$md.Add('')
$md.Add('## Reference findings and next corrections')
$md.Add('')
$md.Add('1. **Layered obstacles / Level 49:** the local board approximates the state after the native guided Orb-pair burst. It omits the covered opening and its reveal. The native opening shows 85 crate covers, 37 hidden eggs and 32 moves; the local board starts with 34 two-hit crates, revealed eggs and 31 moves. Correcting this needs separate cover/content state, checkpoint and visual support, then a guided opening candidate. Changing the counter alone would not fix it.')
$md.Add('2. **Difficulty:** prioritize Level 9 early, then 26, 36, 38, 44 and 47. The latter five had zero clears in six simple-policy trials each, but bounded searches and phone playback did clear them. This indicates a need for broader player testing rather than proof of an impossible board. Do not cut budgets based on the shortest solver route.')
$md.Add('3. **Finale and pacing:** Level 50 has 44 moves/four starting powers versus 22 moves in the reference. Level 27 uses 21 versus 16. Nine-column/minimum-nine-row adaptations are owner requirements; they alter geometry and cannot be called exact copies. Levels 47–49 also have extra rows that need deliberate candidate review.')
$md.Add('4. **Obstacle contact rules:** Ghost Box six-release command limits, Level 33 ten-release override, Level 39 whole-bank release, cabinet turn caps and fixed Safe quotas contain local choices or bounded observations. Their universal native equivalence is unverified. Eggs clear next to matches and powers locally, but the retained Level 41 first action removes 20 eggs natively versus three in the earlier local comparison; cascades differ, so this does not prove a particular missing egg chain rule.')
$md.Add('5. **Starting aids and tutorials:** authored Seekers in many later boards substitute for reference Magic Book/Sky Drop eligibility. The free Ram/Axe introductions at 17/22/23 are automatic model actions, not guided touch lessons. The approved automatic card duration is retained; long instructions still need user readability testing.')
$md.Add('6. **Visual legibility:** crate metal-band stages, cabinet bulbs, Laser stages, Emerald/Amethyst shortening, Safe lock color/count and Spirit collection are present. Two-hit Violets rely on overlapping blossoms and are less explicit than the crate bands. Floor tutorial art uses an existing 64-pixel tile enlarged in the card and remains softer than the Safe art; no replacement artwork was silently generated.')
$md.Add('7. **Intermittent emulator readiness:** retain the original C Level 4 timeout and the successful fresh F recheck. A passing phone route and one fresh rerun do not establish the cause or exclude an intermittent focus/playback problem.')
$md.Add('')
$md.Add('The publisher explicitly describes hidden sublayers and overlayers in Match Villains: [Good Job Games — Match Villains](https://www.goodjobgames.com/games). That supports investigating layered architecture, but does not supply exact HP, contact, cap or timing rules. Concrete comparisons use the retained identified native version 7315 records through Level 44; Levels 45–50 use qualified later notes. Older unversioned Windows observations are retained separately when they disagree.')
$md.Add('')
$md.Add('## Obstacle review')
$md.Add('')
$md.Add('| Component | Current behavior and visual cue | Remaining verification |')
$md.Add('|---|---|---|')
$md.Add('| Crates | Adjacent matches/direct powers remove durability; blue bands distinguish 3/2/1 layers; fragment/burst bindings pass. Some boards anchor crates. | Exact reference falling/anchoring and per-wave contact parity. |')
$md.Add('| Violet beds | Adjacent matches/direct powers; one-hit base, denser overlapping blossoms for two-hit beds. | Two-hit appearance clarity; reference durability in Level 35. |')
$md.Add('| Emerald/Amethyst pillars | Shared owner across footprint; matching or power contacts remove sections; body/cap/sockets shorten with state. | Multi-contact deduplication and covered/cased transitions against reference footage. |')
$md.Add('| Spirit Boxes | Reusable releases toward shared spirit quota, then boxes disappear; open/spirit-flight/burst are bound. | Command limits and Level 39 bank exception are not universal rules. |')
$md.Add('| Lantern cabinets | 2x2 shared body; opening shell then four visible bulbs collected; local per-turn caps on selected boards. | Reference shell/contact timing and cap equivalence. |')
$md.Add('| Safe and coins | Collect lock color, change phase, reveal coins; same opening wave cannot immediately collect protected coins. | Native variable quotas and layered hidden payloads. |')
$md.Add('| Laser Locks | 1x2, three direct power hits, separate damage stages; adjacent ordinary matches do not damage. | Reference timing and all combo contacts. |')
$md.Add('| Rainstone Eggs | Adjacent matches/direct powers, intact/cracked animation and fragments. | Native sublayers, cascades and birth rules remain unproven. |')
$md.Add('| Rain floor / Soil | Floor spreads from covered matches/powers; Soil clears separately beneath pieces; separate introductions. | Native carriage/contact timing and initially bare Soil layouts. |')
$md.Add('')
$md.Add('## Every-level matrix')
$md.Add('')
$md.Add('Simple-policy results are clears out of three seeds for each policy. Phone results are checked, selected win routes. They must not be combined into a human clear rate.')
$md.Add('')
$md.Add('| Level | Board / cells | Moves local / reference | Local goals | Visible / random | Android device: actions / moves left | Finding |')
$md.Add('|---|---|---|---|---|---|---|')
foreach($r in $rows){$md.Add(('| {0} | {1} | {2} / {3} | {4} | {5}/3 / {6}/3 | {7}: {8} / {9} | {10} |' -f $r.level,$r.board,$r.moves,$r.referenceMoves,$r.goals,$r.visibleWins,$r.randomWins,$r.nativeDevice,$r.nativeActions,$r.nativeRemainingMoves,$r.note))}
$md.Add('')
$md.Add('## Files and retained limits')
$md.Add('')
$md.Add('Runtime changes: App/PreLevel/Runtime/ObstacleIntroductionRules.cs and M47/Runtime/GameplayScreen.cs. Editor verification: ObstacleIntroduction98Verification.cs, GameplayVisualSplit220Verification.cs and new CampaignPlayerReview400.cs. Reproduction scripts and Android harness: Verification/Tools/Review400. Evidence browser: Verification/Evidence/GoldenHeart/Review400/Comparison.html.')
$md.Add('')
$md.Add('The source remains Unity 2022.3.62f3. The existing qualified Unity 6 Android clone was used for this isolated build; its temporary project settings, defines and build guards were restored to their recorded hashes. All 50 level source hashes remain unchanged. The main app and real save data were preserved. The three new lessons are verified in the isolated QA build; no new main signed release or hosted catalog has been published. Home settlement, commercial ads, payments, audio quality, thermal/long-session performance and human balance are not certified by this gameplay-only pass.')
$utf8=New-Object Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $root 'Codex_Handoff\Documentation\400_LEVEL1_50_GAMEPLAY_REVIEW.md'),($md -join "`n")+"`n",$utf8)
$cards=foreach($r in $rows){
 $n='{0:D3}' -f $r.level
 '<article data-priority="'+$r.priority.ToString().ToLowerInvariant()+'"><h2>Level '+$r.level+'</h2><p>'+ (Html $r.board)+' · '+$r.moves+' moves · reference '+$r.referenceMoves+'</p><p>'+ (Html $r.goals)+'</p><a href="'+$r.nativeDevice+'/L'+$n+'_Opening.png"><img loading="lazy" src="'+$r.nativeDevice+'/L'+$n+'_Opening.png" alt="Native Level '+$r.level+' opening"></a><p><a href="'+$r.nativeDevice+'/L'+$n+'_Terminal.png">'+$r.nativeDevice+' terminal: '+$r.nativeStatus+'</a> · '+$r.nativeActions+' actions / '+$r.nativeRemainingMoves+' moves left.</p><p>Visible '+$r.visibleWins+'/3 · random '+$r.randomWins+'/3 diagnostic clears.</p><p>'+ (Html $r.note)+'</p></article>'
}
$html='<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Levels 1–50 review 400</title><style>body{font:16px/1.5 system-ui,sans-serif;background:#eef5fa;color:#143247;margin:24px auto;max-width:1500px;padding:0 20px}h1{line-height:1.2}a{color:#075b9d}button{padding:10px 18px;margin:6px;border:1px solid #30769c;border-radius:8px;background:white;color:#143247;cursor:pointer}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:18px}article{background:white;border:1px solid #c7dce8;padding:14px;border-radius:12px}article h2{margin:0}article img{width:100%;height:auto}article p{font-size:14px}aside{background:#fff4d5;border-left:4px solid #d5a333;padding:14px;margin:20px 0}</style><h1>Levels 1–50: first detailed gameplay review</h1><p>15 November 2026 · Realme native gameplay · actual M48 campaign</p><aside><strong>Three missing introductions fixed: floor 4, Violet 7, Safe 10.</strong> All 50 checked routes clear on the phone with zero logged errors/exceptions. This is scripted 2x GameplayScreen playback, not human balance or touch certification. Normal-speed touch checks are separate. Reference behavior and difficulty gaps remain.</aside><p><a href="../../../../Codex_Handoff/Documentation/400_LEVEL1_50_GAMEPLAY_REVIEW.md">Detailed review and obstacle matrix</a> · <a href="ReviewSummary.json">Machine-readable summary</a> · <a href="NativePlayerDiagnostics.json">300 model trials</a> · <a href="Phone/DeviceChecks.json">50 native routes</a> · <a href="Phone/ManualChecks.json">Manual touch checks</a> · <a href="CampaignInventory.csv">Campaign inventory</a></p><p>Priority: early Level 9, difficult samples 26/36/38/44/47, layered opening 49, finale budget 50. No level budgets/masks or obstacle rules were changed.</p><button onclick="filter(false)">All 50</button><button onclick="filter(true)">Priorities</button><section class="grid">'+($cards -join "`n")+'</section><script>function filter(priority){document.querySelectorAll("article").forEach(x=>x.hidden=priority&&x.dataset.priority!=="true")}</script></html>'
$html=$html.Replace('All 50 checked routes clear on the phone with zero logged errors/exceptions','All 50 checked routes clear on the phone with zero in-app Unity error/exception callbacks').Replace('Realme native gameplay','Native Android gameplay').Replace('Phone/ManualChecks.json','ManualChecks.json')
$html=$html.Replace('<button onclick="filter(false)">All 50</button>','<p>The overlapping emulator run recorded a Level 4 readiness timeout; a fresh rerun passes, while the original failure and unknown cause remain documented. Native driver-format probes also remain qualified in the detailed report.</p><button onclick="filter(false)">All 50</button>')
[IO.File]::WriteAllText((Join-Path $out 'Comparison.html'),$html,$utf8)
Write-Output ('Review written for '+$rows.Count+' levels; reference and player-balance gaps remain open.')
