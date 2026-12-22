$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../..").Path
$out = Join-Path $root '.verification-cache/ComboReview301_400/Obstacles'
$routes = Join-Path $out 'Routes'
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$env:HOTR_COMBO_OBSTACLE_OUTPUT = $out
$env:TEMP = Join-Path $out 'Temp'
$env:TMP = $env:TEMP
$env:TMPDIR = $env:TEMP
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$null = New-Item -ItemType Directory -Force -Path $routes,$env:TEMP
foreach ($chapter in 7,8) {
    Expand-Archive -LiteralPath "$root/Verification/Campaign/Chapter$chapter/WinningReplays.zip" -DestinationPath $routes -Force
}
$argsList = @('-batchmode','-nographics','-quit','-projectPath',"$root/Unity",'-giCustomCacheLocation','F:/HOTR_BuildTemp/UnityGICache',
    '-executeMethod','HeartOfTheRain.Verification.ComboObstacleAudit301To400.Run','-logFile',"$out/Unity.log")
$worker = Start-Process -FilePath $editor -ArgumentList $argsList -PassThru -WindowStyle Hidden
try { $worker.PriorityClass='BelowNormal' } catch {}
$worker.WaitForExit()
if ($worker.ExitCode -ne 0 -or -not (Select-String '^COMBO_OBSTACLE_NATIVE_OK ' -Path "$out/Unity.log" -Quiet)) {
    throw "Unity did not confirm the obstacle/combination checks. See $out/Unity.log and Failures.txt."
}
Select-String '^COMBO_OBSTACLE_NATIVE_OK ' -Path "$out/Unity.log" | ForEach-Object Line
