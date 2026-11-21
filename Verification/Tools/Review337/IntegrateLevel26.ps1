$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L026.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level26_RocketEmerald337.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels337'
$device=Join-Path $root 'Verification\Evidence\Review337\Realme\DeviceChecks.json'
$priorHash='b1771982912a8993da96d6f8d37050af788c59e00bf5851ba3205fb65edbdde3'
$candidateHash='05e32acadf0f6cf70dec433615292700e7ed5e1a26e872488a91dd3bf3aba500'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 26 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 26 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L026.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 26 candidate hash differs'}
$report=Get-Content -LiteralPath $device -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL26_ANDROID' -or $report.device -ne 'realme RMX3938' -or
   $report.openingMoves -ne 21 -or $report.openingCrates -ne 39 -or $report.openingEmeralds -ne 6 -or
   $report.openingFloor -ne 97 -or $report.openingPowers -ne 6 -or $report.openingVacant -ne 2 -or
   $report.acceptedActions -ne 18 -or $report.terminalMoves -ne 3 -or $report.terminalCrates -ne 0 -or
   $report.terminalEmeralds -ne 0 -or $report.terminalFloor -ne 0 -or $report.terminalVacant -ne 0 -or
   $report.errors -ne 0 -or $report.exceptions -ne 0 -or
   -not $report.sawRocketClear -or -not $report.sawEmeraldDamage -or -not $report.sawFloorSpread){
    throw 'Realme Level 26 gameplay gate has not passed'
}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 26
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 26 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 26 graphics changed'}
$old=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($old.rows -ne 9 -or $old.columns -ne 9 -or @($old.activeCells).Count -ne 73){throw 'Previous Level 26 is not the reviewed board'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels335'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L026.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=26;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '76a7767a5f2b4c5e99f80337f06a2603'
Meta (Join-Path $template 'C01_L025.json.meta') (Join-Path $archive 'C01_L026.json.meta') '76a7767a5f2b4c5e99f80337f06a2604'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '76a7767a5f2b4c5e99f80337f06a2605'
$integrated=[IO.File]::ReadAllText($candidate).Replace(
    'Review337 reference-informed Level 26 candidate; not active',
    'Review337 integrated reference-informed Level 26 Rocket and Emerald board')
if($integrated -eq [IO.File]::ReadAllText($candidate)){throw 'Candidate revision marker missing'}
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
if((Hash (Join-Path $archive 'C01_L026.json')) -ne $priorHash){throw 'Prior Level 26 archive hash mismatch'}
Write-Output "Integrated local Level 26; retained prior attempt $priorHash; active $(Hash $level)"
