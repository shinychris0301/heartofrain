param([switch]$IncludeGPU)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review407'
$work='E:\HOTR_BuildTemp\Review407\Native'
New-Item -ItemType Directory -Force -Path $out,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
$env:HOTR_REVIEW407_OUTPUT=$out
$env:HOTR_REVIEW406_NATIVE_OUTPUT=Join-Path $out 'NativeChecks.json'
$env:HOTR_FLOOR255_OUT=$out
$env:HOTR_FLOOR255_CANDIDATE='Assets/HeartOfTheRain/M47/Data/Levels/C01_L004.json'
$phases=@('LevelFourFloor406Verification','CoveredFloorVisual255Verification','CoveredFloorGameplay255Verification')
if($IncludeGPU){$phases=@('ConnectedFloor407Verification')+$phases}
foreach($phase in $phases){
 $quit=if($phase -eq 'CoveredFloorGameplay255Verification'){''}else{'-quit'}
 $arguments='-batchmode '+$quit+' -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.'+$phase+'.Run -logFile "'+(Join-Path $out ($phase+'.log'))+'"'
 $process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
 if($process.ExitCode -ne 0){throw ('Native phase failed: '+$phase)}
 'PASS native phase: '+$phase
}
