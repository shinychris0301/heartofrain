[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$UnityEditor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$draft = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'Unity'
$shared = Join-Path $draft 'ReferenceReview073_100'
$output = [IO.Path]::GetFullPath($OutputDirectory)
if ([IO.Path]::GetPathRoot($root) -ne 'E:\' -or [IO.Path]::GetPathRoot($output) -ne 'E:\') {
    throw 'The Unity project and its output must reside on E:.'
}
if (Test-Path -LiteralPath $output) { throw "Specify a fresh output directory. Found $output" }

function Get-Digest([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

$priorManifest = Join-Path $shared 'CaptureManifest.json'
$inputs = (Get-Content -Raw -Encoding UTF8 -LiteralPath $priorManifest | ConvertFrom-Json).renderingFiles
function Test-Sources {
    foreach ($entry in $inputs) {
        if ((Get-Digest (Join-Path $root $entry.path)) -ne $entry.sha256) {
            throw "Renderer or capture helper differs from shared manifest: $($entry.path)"
        }
    }
}
Test-Sources
$helper = Join-Path $shared 'CatalogOpeningCapture.cs'
$staged = Join-Path $project 'Assets/HeartOfTheRain/Verification/Editor/CatalogOpeningCapture.cs'
if ((Test-Path -LiteralPath $staged) -or (Test-Path -LiteralPath "$staged.meta")) {
    throw "Capture helper already staged: $staged"
}
$before = @(51..72 | ForEach-Object { Get-Digest (Join-Path $draft ('C02_L{0:D3}.json' -f $_)) })
$log = Join-Path $output 'Unity.log'
$temp = Join-Path $output 'Temp'
$gi = Join-Path $output 'Gi'
New-Item -ItemType Directory -Path $output,$temp,$gi | Out-Null
Copy-Item -LiteralPath $helper -Destination $staged
try {
    $launch = [Diagnostics.ProcessStartInfo]::new()
    $launch.FileName = $UnityEditor
    $method = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureCatalogOpenings'
    $quote = [char]34
    $launch.Arguments = "-batchmode -force-d3d11 -projectPath $quote$project$quote -executeMethod $method -logFile $quote$log$quote -giCustomCacheLocation $quote$gi$quote"
    $launch.UseShellExecute = $false
    $launch.CreateNoWindow = $true
    $launch.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
    $launch.EnvironmentVariables['TMP'] = $temp
    $launch.EnvironmentVariables['TEMP'] = $temp
    $launch.EnvironmentVariables['HOTR_CATALOG_OPENING_FIRST'] = '51'
    $launch.EnvironmentVariables['HOTR_CATALOG_OPENING_LAST'] = '72'
    $launch.EnvironmentVariables['HOTR_CHAPTER_TWO_CAPTURE_OUTPUT'] = $output
    $process = [Diagnostics.Process]::Start($launch)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $log" }
} finally {
    if ((Test-Path -LiteralPath $staged) -and (Get-Digest $staged) -eq (Get-Digest $helper)) {
        Remove-Item -LiteralPath $staged
        if (Test-Path -LiteralPath "$staged.meta") { Remove-Item -LiteralPath "$staged.meta" }
    }
}
Test-Sources
$reportPath = Join-Path $output 'CaptureReport.json'
$report = Get-Content -Raw -Encoding UTF8 -LiteralPath $reportPath | ConvertFrom-Json
if ($report.unity -ne '2022.3.62f3' -or $report.graphicsDevice -ne 'Direct3D11' -or $report.levels.Count -ne 22) {
    throw "Unexpected engine, device or opening count. See $reportPath"
}
$relativeReview = 'Verification/Campaign/Chapter2Draft/Review051_072'
$rows = foreach ($n in 51..72) {
    $row = $report.levels[$n-51]
    $definition = 'Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L{0:D3}.json' -f $n
    $name = "Level$n.png"
    if ($row.level -ne $n -or $row.definitionSHA256 -ne $before[$n-51] -or
        $row.definitionSHA256 -ne (Get-Digest (Join-Path $root $definition)) -or
        $row.imageSHA256 -ne (Get-Digest (Join-Path $output $name))) {
        throw "Definition or image changed at level $n"
    }
    [ordered]@{level=$n; definition=$definition; definitionSHA256=$row.definitionSHA256;
        image="$relativeReview/Screenshots/$name"; imageSHA256=$row.imageSHA256; artworkCheck=$row.artworkCheck}
}
$manifest = [ordered]@{
    engine=$report.unity; graphicsDevice=$report.graphicsDevice; status=$report.status; exitCode=$process.ExitCode
    scope='Current approved levels 51 through 72, authored seeds, live campaign catalog and real Unity GameplayScreen at 720 by 1600.'
    renderingManifest='Verification/Campaign/Chapter2Draft/ReferenceReview073_100/CaptureManifest.json'
    renderingManifestSHA256=(Get-Digest $priorManifest); verifiedRenderingFiles=$inputs.Count
    log="$relativeReview/Unity.log"; logSHA256=(Get-Digest $log)
    report="$relativeReview/CaptureReport.json"; reportSHA256=(Get-Digest $reportPath)
    levels=@($rows)
}
[IO.File]::WriteAllText((Join-Path $output 'CaptureManifest.json'), ($manifest | ConvertTo-Json -Depth 5) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
Write-Output "Captured $($rows.Count) approved boards. Artwork status is $($report.status)."
