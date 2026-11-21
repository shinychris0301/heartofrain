$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$path=Join-Path $root 'Unity\Assets\HeartOfTheRain\M48\Resources\HOTR_Playtests\Campaign_Replays.json'
$newPath=Join-Path $root 'Verification\Evidence\Review330\Level21Replay.json'
$text=[System.IO.File]::ReadAllText($path)
$before=$text|ConvertFrom-Json
if(@($before.runs).Count -ne 5 -or $before.runs[0].level -ne 21 -or
   $before.runs[0].seed -ne 518919 -or $before.runs[0].budget -ne 30){
    throw 'Old Level 21 replay differs from the fixture that was reviewed'
}
$new=Get-Content -LiteralPath $newPath -Raw|ConvertFrom-Json
if($new.level -ne 21 -or $new.seed -ne 58221 -or $new.budget -ne 27 -or
   @($new.actions).Count -ne 10 -or $new.expectedStatus -ne 'Won'){
    throw 'Generated Level 21 replay differs from the realme-verified route'
}
$pattern='(?s)(?<=\"runs\"\s*:\s*\[)\s*\{\s*\"level\"\s*:\s*21,.*?\n    \},(?=\s*\{\s*\"level\"\s*:\s*28,)'
$matches=[regex]::Matches($text,$pattern)
if($matches.Count -ne 1){throw "Expected one Level 21 replay block, got $($matches.Count)"}
$formatted=($new|ConvertTo-Json -Depth 8).Trim()
$replacement="`n    "+(($formatted -split "`r?`n") -join "`n    ")+','
$updated=[regex]::Replace($text,$pattern,[System.Text.RegularExpressions.MatchEvaluator]{param($match)$replacement},1)
$after=$updated|ConvertFrom-Json
if(@($after.runs).Count -ne 5 -or $after.runs[0].level -ne 21 -or
   @($after.runs[0].actions).Count -ne 10){throw 'Updated replay JSON is invalid'}
for($i=1;$i -lt 5;$i++){
    if(($after.runs[$i]|ConvertTo-Json -Depth 8) -ne ($before.runs[$i]|ConvertTo-Json -Depth 8)){
        throw "Replay $i changed unexpectedly"
    }
}
[System.IO.File]::WriteAllText($path,$updated,[System.Text.UTF8Encoding]::new($false))
Write-Output 'Updated only the Level 21 campaign replay'
