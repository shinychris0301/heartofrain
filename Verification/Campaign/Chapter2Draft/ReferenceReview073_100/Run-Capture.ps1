[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateRange(73,100)][int]$First = 73,
    [ValidateRange(73,100)][int]$Last = 100,
    [switch]$SwordLaunch,
    [switch]$AssetReview,
    [string]$UnityEditor = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe'
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$project = Join-Path $repo 'Unity'
$destination = [IO.Path]::GetFullPath($OutputDirectory)
foreach ($path in @($repo, $destination)) {
    if ([IO.Path]::GetPathRoot($path) -ne 'E:\') { throw "Expected an E: path, got $path" }
}
if ($Last -lt $First) { throw 'Last level must follow first level.' }
if (Test-Path -LiteralPath $destination) { throw "Capture requires a new output directory: $destination" }
$relativeReview = 'Verification/Campaign/Chapter2Draft/ReferenceReview073_100'
$source = Join-Path $PSScriptRoot 'CatalogOpeningCapture.cs'
$audit = Join-Path $repo 'Verification/Campaign/Chapter2Draft/AssetReview074_100/GameplayAssetAudit.cs'
$staged = Join-Path $project 'Assets/HeartOfTheRain/Verification/Editor/CatalogOpeningCapture.cs'
$stagedAudit = Join-Path (Split-Path -Parent $staged) 'GameplayAssetAudit.cs'
if ($AssetReview -and ((Test-Path -LiteralPath $stagedAudit) -or (Test-Path -LiteralPath "$stagedAudit.meta"))) {
    throw "The additional audit is already staged: $stagedAudit"
}
if ((Test-Path -LiteralPath $staged) -or (Test-Path -LiteralPath "$staged.meta")) {
    throw "Capture helper already exists at $staged"
}

function Get-Digest([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Get-CaptureInputs {
    $paths = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $graphicsList = Join-Path $repo 'Verification/Campaign/Chapter2Reference/CaptureManifest.json'
    $historical = Get-Content -Raw -Encoding UTF8 -LiteralPath $graphicsList | ConvertFrom-Json
    foreach ($entry in $historical.renderingFiles) { [void]$paths.Add($entry.path) }
    $previousReview = Join-Path $repo 'Verification/Campaign/Chapter2Draft/Level073DeviceReview/SourceManifest.json'
    $previousSources = Get-Content -Raw -Encoding UTF8 -LiteralPath $previousReview | ConvertFrom-Json
    foreach ($entry in $previousSources.files) {
        if ($entry.path -like 'Unity/Assets/*' -and $entry.path -notlike '*/Verification/*' -and
            $entry.path -notlike '*/Levels/C02_*.json*') { [void]$paths.Add($entry.path) }
    }
    $game = Join-Path $project 'Assets/HeartOfTheRain'
    foreach ($part in @('M46/Runtime','M47/Runtime','M48/Runtime','M46/Resources')) {
        foreach ($file in Get-ChildItem -LiteralPath (Join-Path $game $part) -File -Recurse) {
            if (($part -like '*/Resources') -or $file.Extension -eq '.cs') {
                [void]$paths.Add($file.FullName.Substring($repo.Length+1).Replace('\','/'))
            }
        }
    }
    foreach ($file in @(
        'Unity/ProjectSettings/ProjectVersion.txt',
        'Unity/Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset',
        'Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTwoDraftCapture.cs',
        'Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTwoDraftVerification.cs',
        'Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTwoUpdatedArtVerification.cs',
        'Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTwoReferenceObstacleVerification.cs',
        "$relativeReview/CatalogOpeningCapture.cs"
    )) { [void]$paths.Add($file) }
    if ($AssetReview) {
        [void]$paths.Add('Verification/Campaign/Chapter2Draft/AssetReview074_100/GameplayAssetAudit.cs')
        foreach ($file in Get-ChildItem (Join-Path $game 'App/PreLevel/Runtime') -Filter '*.cs') {
            [void]$paths.Add($file.FullName.Substring($repo.Length+1).Replace('\','/'))
        }
    }
    foreach ($file in $paths | Sort-Object) {
        [ordered]@{path=$file; sha256=(Get-Digest (Join-Path $repo $file))}
    }
}

$tempPath = Join-Path $destination 'Temp'
$giPath = Join-Path $destination 'Gi'
$logPath = Join-Path $destination 'Unity.log'
$before = @(Get-CaptureInputs)
$helperHash = Get-Digest $source
New-Item -ItemType Directory -Path $destination,$tempPath,$giPath | Out-Null
Copy-Item -LiteralPath $source -Destination $staged
try {
    if ($AssetReview) {
        $auditHash = Get-Digest $audit
        Copy-Item -LiteralPath $audit -Destination $stagedAudit
    }
    $launch = [Diagnostics.ProcessStartInfo]::new()
    $launch.FileName = $UnityEditor
    $method = 'HeartOfTheRain.Verification.ChapterTwoDraftVerification.CaptureCatalogOpenings'
    $quote = [char]34
    $launch.Arguments = "-batchmode -force-d3d11 -projectPath $quote$project$quote -executeMethod $method -logFile $quote$logPath$quote -giCustomCacheLocation $quote$giPath$quote"
    $launch.UseShellExecute = $false
    $launch.CreateNoWindow = $true
    $launch.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
    $launch.EnvironmentVariables['TEMP'] = $tempPath
    $launch.EnvironmentVariables['TMP'] = $tempPath
    $launch.EnvironmentVariables['HOTR_CHAPTER_TWO_CAPTURE_OUTPUT'] = $destination
    $launch.EnvironmentVariables['HOTR_CAPTURE_SWORD_LAUNCH'] = if ($SwordLaunch) { '1' } else { '0' }
    $launch.EnvironmentVariables['HOTR_CAPTURE_ASSET_REVIEW'] = if ($AssetReview) { '1' } else { '0' }
    $launch.EnvironmentVariables['HOTR_CATALOG_OPENING_FIRST'] = "$First"
    $launch.EnvironmentVariables['HOTR_CATALOG_OPENING_LAST'] = "$Last"
    $process = [Diagnostics.Process]::Start($launch)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $logPath" }
} finally {
    if ($AssetReview -and (Test-Path -LiteralPath $stagedAudit) -and (Get-Digest $stagedAudit) -eq $auditHash) {
        Remove-Item -LiteralPath $stagedAudit
        if (Test-Path -LiteralPath "$stagedAudit.meta") { Remove-Item -LiteralPath "$stagedAudit.meta" }
    }
    if ((Test-Path -LiteralPath $staged) -and (Get-Digest $staged) -eq $helperHash) {
        Remove-Item -LiteralPath $staged
        if (Test-Path -LiteralPath "$staged.meta") { Remove-Item -LiteralPath "$staged.meta" }
    }
}

$after = @(Get-CaptureInputs)
if ((ConvertTo-Json -Compress -InputObject $before) -ne (ConvertTo-Json -Compress -InputObject $after)) {
    throw 'Captured source inputs changed during the run.'
}
$reportPath = Join-Path $destination 'CaptureReport.json'
$report = Get-Content -LiteralPath $reportPath -Encoding UTF8 -Raw | ConvertFrom-Json
if ($report.status -ne 'PASS' -or $report.levels.Count -ne $Last-$First+1) {
    throw "Unexpected capture result in $reportPath"
}
$shaRows = @(foreach ($n in $First..$Last) {
    $row = $report.levels[$n-$First]
    $level = ('C02_L{0:D3}.json' -f $n)
    $definition = "Unity/Assets/HeartOfTheRain/M47/Data/Levels/$level"
    $imageName = "Level$n.png"
    if ($row.level -ne $n -or $row.definitionSHA256 -ne (Get-Digest (Join-Path $repo $definition)) -or
        $row.imageSHA256 -ne (Get-Digest (Join-Path $destination $imageName))) {
        throw "Capture digest mismatch at level $n"
    }
    [ordered]@{level=$n; definition=$definition; definitionSHA256=$row.definitionSHA256;
        image="Verification/Campaign/Chapter2Draft/Screenshots/$imageName"; imageSHA256=$row.imageSHA256}
})
$manifest = [ordered]@{
    engine=$report.unity; graphicsDevice=$report.graphicsDevice; exitCode=$process.ExitCode
    scope='Authored-seed openings from the live campaign catalog on the Unity GameplayScreen at 720 by 1600.'
    log="$relativeReview/Unity.log"; logSHA256=(Get-Digest $logPath)
    report="$relativeReview/CaptureReport.json"; reportSHA256=(Get-Digest $reportPath)
    compiledGameplayAssemblySHA256=(Get-Digest (Join-Path $project 'Library/ScriptAssemblies/Assembly-CSharp.dll'))
    compiledEditorAssemblySHA256=(Get-Digest (Join-Path $project 'Library/ScriptAssemblies/Assembly-CSharp-Editor.dll'))
    renderingFiles=$after; levels=@($shaRows)
}
if ($SwordLaunch) {
    $swordReportPath = Join-Path $destination 'SwordLaunch91.json'
    $swordImage = Join-Path $destination 'SwordLaunch91.png'
    $witness = Get-Content -Raw -Encoding UTF8 -LiteralPath $swordReportPath | ConvertFrom-Json
    if ($witness.imageSHA256 -ne (Get-Digest $swordImage)) { throw 'Sword flight capture digest mismatch.' }
    $manifest.swordFlight = [ordered]@{
        level=91; report="$relativeReview/SwordLaunch91.json"; reportSHA256=(Get-Digest $swordReportPath)
        image="$relativeReview/SwordLaunch91.png"; imageSHA256=$witness.imageSHA256
    }
    $shelfReport = Join-Path $destination 'SwordShelf91.json'
    $shelf = Get-Content -Raw -Encoding UTF8 -LiteralPath $shelfReport | ConvertFrom-Json
    if ($shelf.swordCenters.Count -ne 10 -or $shelf.imageSHA256 -ne (Get-Digest (Join-Path $destination 'SwordShelf91.png'))) {
        throw 'Open Sword Rack capture failed validation.'
    }
    $manifest.swordShelf = [ordered]@{
        level=91; report="$relativeReview/SwordShelf91.json"; reportSHA256=(Get-Digest $shelfReport)
        image="$relativeReview/SwordShelf91.png"; imageSHA256=$shelf.imageSHA256
    }
}
[IO.File]::WriteAllText((Join-Path $destination 'CaptureManifest.json'), ($manifest | ConvertTo-Json -Depth 6) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
if ($AssetReview -and $Last -ge 74) {
    $artReview = 'Verification/Campaign/Chapter2Draft/AssetReview074_100'
    $auditFile = Join-Path $destination 'VisualAudit.json'
    $nativeAudit = Get-Content -Raw -Encoding UTF8 -LiteralPath $auditFile | ConvertFrom-Json
    $startAudit = [Math]::Max($First, 74)
    if ($nativeAudit.levels.Count -ne $Last-$startAudit+1) { throw 'The visual audit is missing a level.' }
    $panels = @(foreach ($n in $startAudit..$Last) {
        $observed = $nativeAudit.levels[$n-$startAudit]
        $opening = $report.levels[$n-$First]
        if ($observed.level -ne $n -or $observed.openingFingerprint -ne $opening.openingFingerprint -or
            $observed.openingImageSHA256 -ne $opening.imageSHA256) { throw "Visual audit opening differs at level $n." }
        foreach ($field in @('introduction','prelevel')) {
            $name = $observed.$field
            if ($name) { [ordered]@{path="$artReview/$name"; sha256=(Get-Digest (Join-Path $destination $name))} }
        }
    })
    $swordProof = [ordered]@{}
    if ($SwordLaunch) {
        foreach ($kind in @('swordShelf','swordFlight')) {
            $observation = $manifest[$kind]
            $swordProof[$kind] = [ordered]@{
                image=[ordered]@{path=$observation.image; sha256=$observation.imageSHA256}
                report=[ordered]@{path=$observation.report; sha256=$observation.reportSHA256}
            }
        }
    }
    $visualEvidence = [ordered]@{
        graphicsManifest=[ordered]@{path="$relativeReview/CaptureManifest.json"; sha256=(Get-Digest (Join-Path $destination 'CaptureManifest.json'))}
        nativeReport=[ordered]@{path="$artReview/VisualAudit.json"; sha256=(Get-Digest $auditFile)}
        openingsDirectory='Verification/Campaign/Chapter2Draft/Screenshots'
        prelevelsAndIntroductions=$panels
        shelfAndFlight=$swordProof
    }
    [IO.File]::WriteAllText((Join-Path $destination 'VisualEvidence.json'), ($visualEvidence | ConvertTo-Json -Depth 6) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
}
Write-Output "Captured $($shaRows.Count) openings in $destination"
