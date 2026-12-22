param(
    [string]$Project,
    [string]$Output = ('F:\HOTR_BuildTemp\VaultFootprints\Run-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')),
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
if (-not $Project) { $Project = Join-Path $repo 'Unity' }
$Project = (Resolve-Path $Project).Path
if ((Test-Path (Join-Path $Project 'Temp/UnityLockfile')) -or
    (Get-Content (Join-Path $Project 'ProjectSettings/ProjectVersion.txt') -First 1) -ne 'm_EditorVersion: 2022.3.62f3') {
    throw "A closed Unity 2022.3.62f3 project is required: $Project"
}
if ([IO.Path]::GetPathRoot($Project) -ne 'F:\' -or
    [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($Output)) -ne 'F:\') {
    throw 'Keep the Unity project and verification output on F:'
}
New-Item -ItemType Directory -Force -Path $Output | Out-Null
$Output = (Resolve-Path $Output).Path
$scratch = Join-Path (Split-Path -Parent $Output) 'Temp'
New-Item -ItemType Directory -Force -Path $scratch | Out-Null
$env:TEMP = $scratch
$env:TMP = $scratch
$env:TMPDIR = $scratch
$env:UPM_CACHE_ROOT = 'F:/HOTR_BuildTemp/Chapter5Campaign/UPM'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $repo 'Verification/Campaign/Chapter6/StandardReplays.zip'))
try {
    foreach ($number in 260,295) {
        $entry = @($archive.Entries | Where-Object Name -eq "Level$number.json")
        if ($entry.Count -ne 1) { throw "Expected one level $number campaign replay" }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry[0],(Join-Path $Output "Route$number.json"),$true)
    }
} finally {
    $archive.Dispose()
}
foreach ($number in 135,205,250) {
    $chapter = [Math]::Ceiling($number / 50)
    Copy-Item -LiteralPath (Join-Path $repo "Verification/Campaign/Chapter$chapter/Replays/Level$number.json") -Destination (Join-Path $Output "Route$number.json")
}
& "$PSScriptRoot/../PlayerPass151_300/Regression/copy_current.ps1" -Destination $Output -Levels 205,250,260,295 -StandardOnly -Prefix 'Route'
$env:HOTR_CHAPTER_TWO_CAPTURE_OUTPUT = $Output
$env:HOTR_VAULT_FOOTPRINTS = '1'
$argsForUnity = @('-batchmode', '-projectPath', ('"{0}"' -f $Project),
    '-giCustomCacheLocation', 'F:/HOTR_BuildTemp/UnityGICache', '-logFile', ('"{0}"' -f (Join-Path $Output 'Unity.log')),
    '-executeMethod', 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureVaultFootprints')
$process = Start-Process -FilePath $Editor -ArgumentList $argsForUnity -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0) { throw "Vault capture failed ($($process.ExitCode)). See $Output\Unity.log" }
if (-not (Select-String -Quiet -SimpleMatch -Pattern 'VAULT_FOOTPRINT_COMPLETE 19 levels 23 bodies' -Path (Join-Path $Output 'Unity.log'))) {
    throw "Vault capture did not complete. See $Output\Unity.log"
}
