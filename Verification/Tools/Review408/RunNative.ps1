$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review408'
$work='E:\HOTR_BuildTemp\Review408'
New-Item -ItemType Directory -Force -Path $out,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP;$env:HOTR_REVIEW408_OUTPUT=$out;$env:HOTR_M68_SMOKE_OUTPUT=$out
foreach($phase in @('Dariya408Verification','M68PlaybackSmoke')){
 $quit=if($phase -eq 'M68PlaybackSmoke'){''}else{'-quit'}
 $arguments='-batchmode '+$quit+' -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.'+$phase+'.Run -logFile "'+(Join-Path $out ($phase+'.log'))+'"'
 $process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
 if($process.ExitCode -ne 0){throw ('Native verification failed: '+$phase)}
 'PASS native phase: '+$phase
}
