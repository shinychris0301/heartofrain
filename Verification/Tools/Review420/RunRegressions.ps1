$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review420\Regressions'
$work='E:\HOTR_BuildTemp\Review420\Native'
New-Item -ItemType Directory -Force -Path $out,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
foreach($case in @(
 @{name='Level13';method='LevelThirteenSleeves419Verification';variable='HOTR_REVIEW419_NATIVE_OUTPUT'},
 @{name='Level12';method='LevelTwelveBars418Verification';variable='HOTR_REVIEW418_NATIVE_OUTPUT'}
)){
 $folder=Join-Path $out $case.name;New-Item -ItemType Directory -Force -Path $folder|Out-Null
 [Environment]::SetEnvironmentVariable($case.variable,$folder,'Process')
 $args='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.'+$case.method+'.Run -logFile "'+(Join-Path $folder 'Native.log')+'"'
 $process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
 if($process.ExitCode -ne 0){throw ($case.name+' native regression failed')}
 'PASS: '+$case.name
}
