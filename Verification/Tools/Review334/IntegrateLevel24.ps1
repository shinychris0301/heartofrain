$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L024.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level24_GhostCabinets334.json'
$archive=Join-Path $assets 'Resources\HOTR_LegacyLevels334'
$device=Join-Path $root 'Verification\Evidence\Review334\Realme\DeviceChecks.json'
$priorHash='4ea1ecd2dc26a870b2b8445e6a62a3ec03c8e776effce582d195ec10c4f3768d'
$candidateHash='7c9211dde56a7b9da7be68421776577a9b536703d205ec2858eaed7051760617'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Meta([string]$template,[string]$destination,[string]$guid){
    $source=[IO.File]::ReadAllText($template)
    if($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$'){throw "Unexpected meta template $template"}
    $new=[regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: '+$guid),1)
    [IO.File]::WriteAllText($destination,$new,[Text.UTF8Encoding]::new($false))
}
if((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash){throw 'Level 24 changed since candidate preflight'}
if(Test-Path -LiteralPath $archive){throw 'Level 24 archive already exists'}
$report=Get-Content -LiteralPath $device -Raw|ConvertFrom-Json
if($report.status -ne 'PASS_LEVEL24_ANDROID' -or $report.device -ne 'realme RMX3938' -or
   $report.openingMoves -ne 32 -or $report.openingGhosts -ne 40 -or $report.openingLights -ne 32 -or
   $report.openingBoxes -ne 16 -or $report.openingCabinets -ne 8 -or $report.openingVacant -ne 0 -or
   $report.openingLegal -lt 1 -or $report.acceptedActions -ne 22 -or
   $report.terminalMoves -ne 10 -or $report.terminalGhosts -ne 0 -or $report.terminalLights -ne 0 -or
   $report.terminalVacant -ne 0 -or $report.errors -ne 0 -or $report.exceptions -ne 0 -or
   -not $report.sawOpenedCabinet -or -not $report.sawHalfGhosts -or
   -not $report.sawHalfLights -or -not $report.sawReleasedBoxes){
    throw 'Realme Level 24 gameplay gate has not passed'
}
$preview='E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L024.json'
if((Hash $preview) -ne 'e7b64738a47b3c87de244973b48ddf07c878bfec73102ca6dca7a52a8d3da4f5'){
    throw 'Android-tested Level 24 candidate hash differs'
}
$old=Get-Content -LiteralPath $preview -Raw|ConvertFrom-Json
$new=Get-Content -LiteralPath $candidate -Raw|ConvertFrom-Json
$metadata=@('targetTypeCount','metrics','integrationNotes')
foreach($p in $new.PSObject.Properties){
    if($p.Name -in $metadata){continue}
    if(($p.Value|ConvertTo-Json -Depth 30 -Compress) -ne ($old.($p.Name)|ConvertTo-Json -Depth 30 -Compress)){
        throw "Android-tested gameplay field changed: $($p.Name)"
    }
}
$manifest=Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels117\Graphics.json') -Raw|ConvertFrom-Json
$entry=$manifest.entries|Where-Object level -eq 24
if(@($entry).Count -ne 1 -or $entry.width -ne 734 -or $entry.height -ne 734){throw 'Historical Level 24 graphics manifest differs'}
$surface=Join-Path $assets ('M48\Resources\'+$entry.surface.Replace('/','\')+'.png')
$mask=Join-Path $assets ('M48\Resources\'+$entry.mask.Replace('/','\')+'.png')
if((Hash $surface) -ne $entry.surfaceSHA256 -or (Hash $mask) -ne $entry.maskSHA256){throw 'Historical Level 24 graphics changed'}
$active=Get-Content -LiteralPath $level -Raw|ConvertFrom-Json
if($active.rows -ne 9 -or $active.columns -ne 9 -or @($active.activeCells).Count -ne 69){throw 'Previous Level 24 is not the reviewed board'}
$template=Join-Path $assets 'Resources\HOTR_LegacyLevels333'
New-Item -ItemType Directory -Path $archive|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L024.json')
$graphics=[ordered]@{entries=@([ordered]@{
    level=24;config=$priorHash;surface=$entry.surface;mask=$entry.mask;width=734;height=734
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[Text.UTF8Encoding]::new($false))
Meta ($template+'.meta') ($archive+'.meta') 'f28b81b5e1c64d22a6731a6a2b7f3401'
Meta (Join-Path $template 'C01_L023.json.meta') (Join-Path $archive 'C01_L024.json.meta') 'f28b81b5e1c64d22a6731a6a2b7f3402'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') 'f28b81b5e1c64d22a6731a6a2b7f3403'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if((Hash (Join-Path $archive 'C01_L024.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash){throw 'Level 24 archive or activation hash mismatch'}
Write-Output "Integrated local Level 24; retained prior attempt $priorHash; active $candidateHash"
