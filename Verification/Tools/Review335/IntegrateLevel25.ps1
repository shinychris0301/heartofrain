$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L025.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level25_SmallSafeVioletFloor335.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels335'
$device=Join-Path $root 'Verification\Evidence\Review335\Realme\DeviceChecks.json'
$priorHash='cbacb458f7d513da8d77caac7ace941481da76755a8bce6062134135cfb8574b'
$candidateHash='c35d3d245eba35d4e7be7e5c08a97a71737be33b8ab1ae01b8f6bcb20f68a2d7'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 25 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 25 archive already exists'}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L025.json'
if((Hash $preview) -ne $candidateHash){throw 'Android-tested Level 25 candidate hash differs'}
$report=Get-Content -LiteralPath $device -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL25_ANDROID' -or $report.device -ne 'realme RMX3938' -or
   $report.openingMoves -ne 38 -or $report.openingCoins -ne 8 -or $report.openingLights -ne 8 -or
   $report.openingViolets -ne 44 -or $report.openingFloor -ne 72 -or $report.openingSafeCells -ne 16 -or
   $report.openingVacant -ne 0 -or $report.openingLegal -lt 1 -or $report.acceptedActions -ne 23 -or
   $report.terminalMoves -ne 15 -or $report.terminalCoins -ne 0 -or $report.terminalLights -ne 0 -or
   $report.terminalViolets -ne 0 -or $report.terminalFloor -ne 0 -or $report.terminalVacant -ne 0 -or
   $report.errors -ne 0 -or $report.exceptions -ne 0 -or
   -not $report.sawYellow -or -not $report.sawGreen -or -not $report.sawPayload -or
   -not $report.sawOpenedCabinet -or -not $report.sawFloorSpread -or -not $report.sawCoinCollection){
    throw 'Realme Level 25 gameplay gate has not passed'
}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 25
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 25 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 25 graphics changed'}
$active=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($active.rows -ne 9 -or $active.columns -ne 9 -or @($active.activeCells).Count -ne 75){throw 'Previous Level 25 is not the reviewed board'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels334'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L025.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=25;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') 'f28b81b5e1c64d22a6731a6a2b7f3501'
Meta (Join-Path $template 'C01_L024.json.meta') (Join-Path $archive 'C01_L025.json.meta') 'f28b81b5e1c64d22a6731a6a2b7f3502'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') 'f28b81b5e1c64d22a6731a6a2b7f3503'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if((Hash (Join-Path $archive 'C01_L025.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash){throw 'Level 25 archive or activation hash mismatch'}
Write-Output "Integrated local Level 25; retained prior attempt $priorHash; active $candidateHash"
