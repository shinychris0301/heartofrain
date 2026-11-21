$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review428\Regressions';$work='E:\HOTR_BuildTemp\Review428\Native'
New-Item -ItemType Directory -Force $out,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
$env:HOTR_REVIEW420_GPU='1'
foreach($case in @(
 @{name='Casing13';method='CasingIsolation420Verification';variable='HOTR_REVIEW420_OUTPUT'},
 @{name='Level14';method='LevelFourteenOpposing421Verification';variable='HOTR_REVIEW421_NATIVE_OUTPUT'},
 @{name='Level18';method='LevelEighteenMixed427Verification';variable='HOTR_REVIEW427_NATIVE_OUTPUT'},
 @{name='SavedDefinitions';method='VersionedLevel117Verification';variable='HOTR_VERSIONED_LEVEL_OUTPUT'})){
 $folder=Join-Path $out $case.name;New-Item -ItemType Directory -Force $folder|Out-Null
 [Environment]::SetEnvironmentVariable($case.variable,$folder,'Process')
 $args='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.'+$case.method+'.Run -logFile "'+(Join-Path $folder 'Native.log')+'"'
 $process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
 if($process.ExitCode -ne 0){throw ($case.name+' regression failed')};'PASS: '+$case.name
}
