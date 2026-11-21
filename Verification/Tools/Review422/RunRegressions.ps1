param([ValidateSet('All','Level10')][string]$StartAt='All')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review422\Regressions'
$work='E:\HOTR_BuildTemp\Review422\Native'
New-Item -ItemType Directory -Force -Path $out,(Join-Path $work 'Temp')|Out-Null
$env:TEMP=Join-Path $work 'Temp';$env:TMP=$env:TEMP
foreach($case in @(
 @{name='Level14';method='LevelFourteenOpposing421Verification';variable='HOTR_REVIEW421_NATIVE_OUTPUT'},
 @{name='Level10';method='LevelTenSafe416Verification';variable='HOTR_REVIEW416_NATIVE_OUTPUT'},
 @{name='SavedDefinitions';method='VersionedLevel117Verification';variable='HOTR_VERSIONED_LEVEL_OUTPUT'},
 @{name='Introduction';method='ObstacleIntroduction98Verification';variable='HOTR_REVIEW98_OUT'})){
 if($StartAt -eq 'Level10' -and $case.name -eq 'Level14'){continue}
 $folder=Join-Path $out $case.name;New-Item -ItemType Directory -Force -Path $folder|Out-Null
 [Environment]::SetEnvironmentVariable($case.variable,$folder,'Process')
 if($case.name -eq 'Casings13'){
  # The historical test resolves its ordinary route relative to this output.
  $routeFolder=Join-Path $out 'Review419';New-Item -ItemType Directory -Force $routeFolder|Out-Null
  Copy-Item -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review419\CheckedRoute.json') -Destination (Join-Path $routeFolder 'CheckedRoute.json') -Force
  $env:HOTR_REVIEW420_GPU='1'
 }
 $args='-batchmode -quit -projectPath "'+(Join-Path $root 'Unity')+'" -giCustomCacheLocation "'+(Join-Path $work 'GiCache')+'" -executeMethod HeartOfTheRain.Verification.'+$case.method+'.Run -logFile "'+(Join-Path $folder 'Native.log')+'"'
 $process=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
 if($process.ExitCode -ne 0){throw ($case.name+' native regression failed')}
 'PASS: '+$case.name
}
