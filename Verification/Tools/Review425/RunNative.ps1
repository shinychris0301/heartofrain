$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review425';$work='E:\HOTR_BuildTemp\Review425\Native'
New-Item -ItemType Directory -Force $out,(Join-Path $out 'Model'),(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:HOTR_REVIEW424_NATIVE_OUTPUT=Join-Path $out 'Model';$env:HOTR_REVIEW425_NATIVE_OUTPUT=$out
foreach($phase in @(@{method='LevelSeventeenRam424Verification';log='Model.log'},@{method='LevelSeventeenTutorial425Verification';log='NativeChecks.log'})){
 $args='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.'+$phase.method+'.Run -logFile "'+(Join-Path $out $phase.log)+'"'
 $p=Start-Process 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
 if($p.ExitCode -ne 0){throw ($phase.method+' failed')}
}
Get-Content (Join-Path $out 'NativeChecks.json') -Raw|ConvertFrom-Json|Select-Object status,checks,modelChecks,gpuSamples,error
