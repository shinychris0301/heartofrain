$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L022.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level22_CrateCabinets331.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels331'
$device=Join-Path $root 'Verification\Evidence\Review331\RealmeVisual\Review331_DeviceChecks.json'
$priorHash='7a146715ceb3b3cd3547be127a5162d5172d0dd54999def1bad9fb22ec6e748b'
$candidateHash='e8a920640f33d4eaf90d9d4af4f723cc8710b051d84bd8cd5f42d0a352851833'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 22 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 22 archive already exists'}
$report=Get-Content -LiteralPath $device -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL22_ANDROID' -or $report.device -notlike 'realme*' -or
   $report.openingMoves -ne 27 -or $report.openingCrates -ne 53 -or $report.openingLights -ne 16 -or
   $report.openingCabinets -ne 4 -or $report.openingVacant -ne 0 -or
   $report.postAxeMoves -ne 27 -or $report.postAxeCrates -ne 44 -or $report.postAxeLights -ne 16 -or
   $report.postAxeVacant -ne 0 -or $report.acceptedActions -ne 12 -or
   $report.terminalMoves -ne 15 -or $report.terminalCrates -ne 0 -or $report.terminalLights -ne 0 -or
   $report.terminalVacant -ne 0 -or $report.errors -ne 0 -or $report.exceptions -ne 0 -or
   -not $report.sawOpenedCabinet -or -not $report.sawHalfCrates -or -not $report.sawHalfLights){
    throw 'Realme Level 22 gameplay gate has not passed'
}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 22
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734 -or
   $entry.config -ne '183f9d6a7c39c7ae8de0424f45a777e3f11cb601d0525ad76910df628916aaeb'){
    throw 'Historical Level 22 graphics manifest differs'
}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){
    throw 'Historical Level 22 graphics changed'
}
$active=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($active.rows -ne 9 -or $active.columns -ne 9 -or @($active.activeCells).Count -ne 71){
    throw 'Previous Level 22 is not the reviewed board'
}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels321'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L022.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=22;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') '5a9d11f241014d5493ac0c36331a0001'
Meta (Join-Path $template 'C01_L015.json.meta') (Join-Path $archive 'C01_L022.json.meta') '5a9d11f241014d5493ac0c36331a0002'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '5a9d11f241014d5493ac0c36331a0003'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if((Hash (Join-Path $archive 'C01_L022.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash){
    throw 'Level 22 archive or activation hash mismatch'
}
Write-Output "Integrated local Level 22; retained prior attempt $priorHash; active $candidateHash"
