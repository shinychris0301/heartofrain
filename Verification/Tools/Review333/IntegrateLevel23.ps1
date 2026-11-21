$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L023.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level23_VioletCabinetFloor333.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels333'
$device=Join-Path $root 'Verification\Evidence\Review333\LDPlayer\DeviceChecks.json'
$priorHash='dcecc6982c98542250db7fcfe9834158110f0824d1152d9f8cacdc8982cd39e1'
$candidateHash='ba9e81c08e03ae5886f1cb904e31a8a95c0320ce3a89e3587eb557bc93aced8c'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 23 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 23 archive already exists'}
$report=Get-Content -LiteralPath $device -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL23_ANDROID' -or $report.device -ne 'OPPO PJJ110' -or
   $report.openingMoves -ne 34 -or $report.openingViolets -ne 40 -or
   $report.openingLights -ne 24 -or $report.openingFloor -ne 74 -or
   $report.openingCabinets -ne 6 -or $report.openingVacant -ne 8 -or
   $report.postAxeMoves -ne 34 -or $report.postAxeViolets -ne 20 -or
   $report.postAxeLights -ne 24 -or $report.postAxeFloor -ne 74 -or
   $report.postAxeVacant -ne 0 -or $report.acceptedActions -ne 18 -or
   $report.terminalMoves -ne 16 -or $report.terminalViolets -ne 0 -or
   $report.terminalLights -ne 0 -or $report.terminalFloor -ne 0 -or
   $report.terminalVacant -ne 0 -or $report.errors -ne 0 -or $report.exceptions -ne 0 -or
   -not $report.sawOpenedCabinet -or -not $report.sawFloorSpread){
    throw 'Android Level 23 gameplay gate has not passed'
}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 23
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 23 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 23 graphics changed'}
$active=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($active.rows -ne 9 -or $active.columns -ne 9 -or @($active.activeCells).Count -ne 73){throw 'Previous Level 23 is not the reviewed board'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels331'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L023.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=23;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') 'f28b81b5e1c64d22a6731a6a2b7f3301'
Meta (Join-Path $template 'C01_L022.json.meta') (Join-Path $archive 'C01_L023.json.meta') 'f28b81b5e1c64d22a6731a6a2b7f3302'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') 'f28b81b5e1c64d22a6731a6a2b7f3303'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if((Hash (Join-Path $archive 'C01_L023.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash){throw 'Level 23 archive or activation hash mismatch'}
Write-Output "Integrated local Level 23; retained prior attempt $priorHash; active $candidateHash"
