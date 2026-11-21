$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review423\Regressions'
$work='E:\HOTR_BuildTemp\Review423\Native'
New-Item -ItemType Directory -Force $out,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
foreach($case in @(
 @{name='Level15';method='LevelFifteenVault422Verification';variable='HOTR_REVIEW422_NATIVE_OUTPUT'},
 @{name='SavedDefinitions';method='VersionedLevel117Verification';variable='HOTR_VERSIONED_LEVEL_OUTPUT'},
 @{name='Introduction';method='ObstacleIntroduction98Verification';variable='HOTR_REVIEW98_OUT'})){
 $folder=Join-Path $out $case.name;New-Item -ItemType Directory -Force -Path $folder|Out-Null
 [Environment]::SetEnvironmentVariable($case.variable,$folder,'Process')
 $args='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.'+$case.method+'.Run -logFile "'+(Join-Path $folder 'Native.log')+'"'
 $process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
 if($process.ExitCode -ne 0){throw ($case.name+' native regression failed')}
 'PASS: '+$case.name
}
