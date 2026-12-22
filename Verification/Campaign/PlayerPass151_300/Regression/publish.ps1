param([string]$Work = 'F:/HOTR_BuildTemp/PlayerPass151_300/OrbRocketRegression',[string]$PublishedReview)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
function ReadJson($path) { Get-Content -LiteralPath $path -Raw | ConvertFrom-Json }
function HashFile($path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
function SameMove($first,$second) {
    $first.kind -eq $second.kind -and $first.ax -eq $second.ax -and $first.ay -eq $second.ay -and
        ($first.kind -eq 'tap' -or ($first.bx -eq $second.bx -and $first.by -eq $second.by))
}
$auditLog = Get-ChildItem "$Work/audit-*.log" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
$verifyLog = Get-ChildItem "$Work/verify-*.log" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
foreach ($expected in @{audit=$auditLog;verify=$verifyLog}.GetEnumerator()) {
    if (!$expected.Value -or !(Select-String -Quiet -SimpleMatch -Path $expected.Value.FullName -Pattern "ROUTE_IMPACT_COMPLETE mode=$($expected.Key) routes=452 faults=0")) {
        throw "Missing full native $($expected.Key) completion"
    }
}
$sourceMechanics = (Select-String -Path $verifyLog.FullName -Pattern '^CHAPTER4_SOURCE_MECHANICS_OK' | Select-Object -First 1).Line
if (!$sourceMechanics) { throw 'Missing Chapter 4 source impact verification' }
$records = @(foreach ($source in Get-ChildItem "$Work/Original/Level*.json" | Sort-Object Name) {
    $old = ReadJson $source.FullName
    $observation = ReadJson "$Work/Observed/$($source.Name)"
    $verified = ReadJson "$Work/Verified/$($source.Name)"
    $currentPath = "$Work/Current/$($source.Name)"
    $updated = Test-Path -LiteralPath $currentPath
    if ($observation.identical -eq $updated) { throw "Inconsistent witness selection: $($source.Name)" }
    if (!$updated) { $currentPath=$source.FullName }
    $route = ReadJson $currentPath
    if ($old.level -ne $route.level -or $old.seed -ne $route.seed -or $old.budget -ne $route.budget -or
        $route.actions.Count -ne $verified.moves -or $route.actions[-1].after -ne $verified.terminalFingerprint) {
        throw "Unverified or misidentified witness: $($source.Name)"
    }
    $common = 0
    while ($common -lt $old.actions.Count -and $common -lt $route.actions.Count -and
        (SameMove $old.actions[$common] $route.actions[$common])) { $common++ }
    [pscustomobject][ordered]@{
        level=$old.level;seed=$old.seed;budget=$old.budget;witness=$source.Name
        historicalMoves=$old.actions.Count;historicalAcceptedOnCurrent=$observation.accepted
        historicalOutcomeOnCurrent=$observation.status;historicalFirstDifferentTurn=$observation.firstDifference
        historicalOrbRocketCombos=$observation.orbRocketCombos
        result=if($observation.identical){'exact'}elseif($observation.cleared){'recorded inputs still clear'}else{'replacement inputs'}
        commonInputPrefix=$common;verifiedMoves=$verified.moves;terminalFingerprint=$verified.terminalFingerprint
        historicalSha256=HashFile $source.FullName;currentSha256=HashFile $currentPath
    }
})
if ($records.Count -ne 450 -or ($records | Group-Object level | Where-Object Count -ne 3)) {
    throw 'Expected three verified seeds for each of 150 levels'
}
$records | Sort-Object level,seed | Export-Csv -NoTypeInformation -Encoding UTF8 "$PSScriptRoot/Results.csv"
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
$archive = "$PSScriptRoot/CurrentRoutes.zip"
$stagedArchive = "$Work/CurrentRoutes-$([Guid]::NewGuid().ToString('N')).zip"
$file = [IO.File]::Open($stagedArchive,[IO.FileMode]::CreateNew)
$zip = [IO.Compression.ZipArchive]::new($file,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($row in $records | Where-Object result -ne 'exact' | Sort-Object witness) {
        $entry = $zip.CreateEntry($row.witness,[IO.Compression.CompressionLevel]::Optimal)
        $entry.LastWriteTime = [DateTimeOffset]::new(2026,12,6,0,0,0,[TimeSpan]::Zero)
        $inputFile = [IO.File]::OpenRead("$Work/Current/$($row.witness)")
        $destination = $entry.Open()
        try { $inputFile.CopyTo($destination) } finally { $inputFile.Dispose(); $destination.Dispose() }
    }
} finally { $zip.Dispose(); $file.Dispose() }
if ([IO.File]::Exists($archive)) { [IO.File]::Replace($stagedArchive,$archive,"$Work/PreviousRoutes-$([Guid]::NewGuid().ToString('N')).zip") }
else { [IO.File]::Move($stagedArchive,$archive) }
$engine = [ordered]@{}
foreach ($fileName in 'M46/Runtime/BoardModel.cs','M46/Runtime/LivePowerPlan.cs','M46/Runtime/ReviewPlan.cs','M46/Runtime/BoardPresentation.cs',
    'M48/Runtime/AdvancedObstacleRulesPure.cs','M48/Runtime/EffectResourcesPure.cs') {
    $engine[$fileName] = HashFile "$root/Unity/Assets/HeartOfTheRain/$fileName"
}
$summary=[ordered]@{
    unity='2022.3.62f3';levelCount=150;routeCount=$records.Count
    historicalExact=@($records | Where-Object result -eq 'exact').Count
    originalGesturesStillClearWithNewFingerprints=@($records | Where-Object result -eq 'recorded inputs still clear').Count
    replacedGestures=@($records | Where-Object result -eq 'replacement inputs').Count
    verifiedMoves=($records | Measure-Object verifiedMoves -Sum).Sum
    androidReceipts=@(249,250 | ForEach-Object { ReadJson "$Work/Verified/Android$_.json" })
    sourceMechanics=$sourceMechanics
    auditLogSha256=HashFile $auditLog.FullName;verifyLogSha256=HashFile $verifyLog.FullName
    currentRoutesSha256=HashFile $archive;resultsSha256=HashFile "$PSScriptRoot/Results.csv";runtime=$engine
}
if ($PublishedReview) {
    $clean = Get-ChildItem "$PublishedReview/verify-*.log" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (!$clean -or !(Select-String -Quiet -SimpleMatch -Path $clean.FullName -Pattern 'ROUTE_IMPACT_COMPLETE mode=verify routes=452 faults=0')) {
        throw 'Missing independent published-package verification'
    }
    $receipts=@(Get-ChildItem "$PublishedReview/Verified/*.json")
    if ($receipts.Count -ne 452) { throw 'Expected 452 independent receipts' }
    foreach ($receipt in $receipts) {
        if ((HashFile $receipt.FullName) -ne (HashFile "$Work/Verified/$($receipt.Name)")) { throw "Receipt changed: $($receipt.Name)" }
    }
    $summary.publishedReview=[ordered]@{identicalReceipts=$receipts.Count;logSha256=HashFile $clean.FullName}
}
[IO.File]::WriteAllText("$PSScriptRoot/Verification.json",($summary | ConvertTo-Json -Depth 6))
