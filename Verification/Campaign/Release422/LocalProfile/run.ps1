param(
    [Parameter(Mandatory=$true)] [string]$Project,
    [Parameter(Mandatory=$true)] [string]$Output,
    [switch]$Verify421Baseline
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
$projectRoot=(Resolve-Path $Project).Path
if([IO.Path]::GetPathRoot($projectRoot) -ne 'E:\' -or [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($Output)) -ne 'E:\' -or $projectRoot -eq "$root\Unity"){throw 'Use a closed isolated Unity project and an output directory on E:.'}
$inUse=Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
    $_.CommandLine -and $_.CommandLine.Replace('/','\').Contains($projectRoot)
}
if($inUse){throw 'Unity project already open.'}
$runtime='Assets/HeartOfTheRain/App/Profile/Runtime'
foreach($name in 'ProfilePage','ServerProfilePage83'){
    if(!$Verify421Baseline){Copy-Item "$root/Unity/$runtime/$name.cs" "$projectRoot/$runtime/$name.cs" -Force}
}
Copy-Item "$PSScriptRoot/LocalProfileProgressVerification.cs" "$projectRoot/Assets/HeartOfTheRain/Verification/Editor/LocalProfileProgressVerification.cs" -Force
New-Item -ItemType Directory -Force "$Output/Temp" | Out-Null
$env:TEMP="$Output/Temp";$env:TMP=$env:TEMP;$env:TMPDIR=$env:TEMP;$env:UPM_CACHE_ROOT='E:/HOTR_BuildTemp/Chapter5Campaign/UPM'
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT=$Output;$env:HOTR_PROFILE_SOURCE_REVIEW='1'
$env:HOTR_PROFILE_421_BASELINE=if($Verify421Baseline){'1'}else{'0'}
$editor='C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$test=Start-Process $editor -WindowStyle Hidden -PassThru -Wait -ArgumentList '-batchmode','-force-d3d11','-projectPath',$projectRoot,'-giCustomCacheLocation','E:/HOTR_BuildTemp/UnityGICache','-logFile',"$Output/Unity.log",'-executeMethod','HeartOfTheRain.Verification.ChapterTwoDraftVerification.CheckLocalProfileProgress'
exit $test.ExitCode
