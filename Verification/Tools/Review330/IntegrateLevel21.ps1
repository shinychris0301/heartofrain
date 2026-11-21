$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L021.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level21_LanternCabinets330.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels330'
$device=Join-Path $root 'Verification\Evidence\Review330\RealmeVisual\Review330_DeviceChecks.json'
$priorHash='432f15b2a0c0c5fa9ce7979dab77be561ac3f08f0591f8133e78cef3f2078dc1'
$candidateHash='0a68e351d0159583d69a71788277eeb026ea46947dadc7e2e8945e0afacd31f3'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[System.IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [System.IO.File]::WriteAllText($destination,$new,[System.Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 21 changed since device preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 21 archive already exists'}
$report=Get-Content -LiteralPath $device -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL21_ANDROID' -or $report.device -notlike 'realme*' -or
   $report.openingMoves -ne 27 -or $report.openingLights -ne 16 -or $report.openingCabinets -ne 4 -or
   $report.acceptedActions -ne 10 -or $report.terminalMoves -ne 17 -or $report.terminalLights -ne 0 -or
   $report.terminalVacant -ne 0 -or $report.errors -ne 0 -or $report.exceptions -ne 0 -or
   -not $report.sawOpen -or -not $report.sawHalfCollected){throw 'Corrected realme gameplay gate has not passed'}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 21
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734 -or
   $entry.config -ne 'e0fa18dd3bb7c56784b86cb0f6fc07316348c8e331e93a7013947f0f958151a0'){
    throw 'Historical Level 21 graphics manifest differs'
}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){
    throw 'Historical Level 21 graphics changed'
}
$active=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($active.rows -ne 9 -or $active.columns -ne 9 -or @($active.activeCells).Count -ne 81){
    throw 'Previous Level 21 is not the 9x9 board compatible with archived graphics'
}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels321'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L021.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=21;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[System.IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[System.Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '5a9d11f241014d5493ac0c36330a0001'
Meta (Join-Path $template 'C01_L015.json.meta') (Join-Path $archive 'C01_L021.json.meta') '5a9d11f241014d5493ac0c36330a0002'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '5a9d11f241014d5493ac0c36330a0003'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if((Hash (Join-Path $archive 'C01_L021.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash){
    throw 'Level 21 archive or activation hash mismatch'
}
Write-Output "Integrated local Level 21; retained prior attempt $priorHash; active $candidateHash"
