param(
    [string]$Workspace = 'E:/HOTR_BuildTemp/LateChapterReferenceModel',
    [string]$Output = $PSScriptRoot,
    [string]$Method = 'HeartOfTheRain.Verification.LateReferenceModelReview.Run',
    [string]$LogName = 'NativeModel.log'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$workspacePath = [IO.Path]::GetFullPath($Workspace)
$outputPath = [IO.Path]::GetFullPath($Output)
$project = Join-Path $workspacePath 'Unity'
if ($workspacePath -notlike 'E:\*' -or $outputPath -notlike 'E:\*' -or
    $project -eq (Join-Path $root 'Unity')) { throw 'Use an isolated E: project for the model checkout.' }
$paths = @($outputPath, "$project/Assets", "$workspacePath/Temp", "$workspacePath/GI", "$workspacePath/UPM")
New-Item -ItemType Directory -Force -Path $paths | Out-Null
function Copy-Tree([string]$From, [string]$To, [string[]]$Files) {
    robocopy $From $To $Files /S /NJH /NJS /NFL /NDL /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copy failed for $From." }
}
Copy-Tree "$root/Unity/Assets" "$project/Assets" @('*.cs', '*.cs.meta')
Copy-Tree "$root/Unity/Packages" "$project/Packages" @('*')
Copy-Tree "$root/Unity/ProjectSettings" "$project/ProjectSettings" @('*')
if (Test-Path "$root/Unity/Library/PackageCache") {
    Copy-Tree "$root/Unity/Library/PackageCache" "$project/Library/PackageCache" @('*')
}
Copy-Tree "$root/Verification/Campaign/Chapter2Draft" "$workspacePath/Verification/Campaign/Chapter2Draft" @('C02_L*.json')
Copy-Tree "$root/Unity/Assets/HeartOfTheRain/M47/Data/Levels" "$project/Assets/HeartOfTheRain/M47/Data/Levels" @('C02_L*.json', 'C02_L*.json.meta')
$editorFolder = "$project/Assets/HeartOfTheRain/Verification/Editor"
Copy-Item -LiteralPath "$PSScriptRoot/LateReferenceModelReview.cs" -Destination $editorFolder -Force
$env:TEMP = "$workspacePath/Temp"
$env:TMP = $env:TEMP
$env:UPM_CACHE_ROOT = "$workspacePath/UPM"
$env:HOTR_REFERENCE_MODEL_SOURCE = $root
$env:HOTR_REFERENCE_MODEL_OUTPUT = $outputPath
$editor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
$argsList = @('-batchmode','-nographics','-projectPath',"`"$project`"",'-executeMethod',$Method,
    '-logFile',"`"$(Join-Path $outputPath $LogName)`"",'-giCustomCacheLocation',"`"$workspacePath/GI`"")
$run = Start-Process -FilePath $editor -ArgumentList $argsList -PassThru -Wait -WindowStyle Hidden
exit $run.ExitCode
