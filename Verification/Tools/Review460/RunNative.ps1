$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out = Join-Path $root 'Verification\Evidence\GoldenHeart\Review460'
$work = Join-Path $root '.runtime\Review460\Native'
$tempPath = Join-Path $work 'Temp'
New-Item -ItemType Directory -Force -Path $out,$work,$tempPath | Out-Null
$env:TEMP = $tempPath
$env:TMP = $tempPath
$env:HOTR_REVIEW460_NATIVE_OUTPUT = $out
$args = '-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.LevelFortySeven460Verification.Run -logFile "'+(Join-Path $out 'NativeChecks.log')+'"'
$started = Get-Date
$process = Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
$receipt = Join-Path $out 'NativeChecks.json'
if(!(Test-Path -LiteralPath $receipt) -or (Get-Item -LiteralPath $receipt).LastWriteTime -lt $started) {
    throw 'Unity did not write a fresh Level 47 report. See NativeChecks.log.'
}
$result = Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json
$result | Select-Object status,checks,routeActions,routeMovesLeft,error
if($process.ExitCode -ne 0) { exit $process.ExitCode }
