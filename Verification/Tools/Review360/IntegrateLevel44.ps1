$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L044.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level44_EggCabinet360.json'
$priorHash = 'd04cefeb2b1cefb575939d901a1507e85c70efb71d21e1294ecaa9f999b85126'
$candidateHash = '2288859f5e7d2c19ce042bcfc3040bcca10340c28f72a7fd391303047d8b1aa9'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 44 source changed since preflight' }
$saved = Join-Path $assets 'Resources\HOTR_LegacyLevels360\C01_L044.json'
if ((Hash $saved) -ne $priorHash) { throw 'Prior Level 44 is not retained for saved attempts' }
$graphics = Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels360\Graphics.json') -Raw | ConvertFrom-Json
$binding = @($graphics.entries | Where-Object level -eq 44)
if ($binding.Count -ne 1 -or $binding[0].config -ne $priorHash -or
    $binding[0].width -ne 606 -or $binding[0].height -ne 606) { throw 'Prior Level 44 graphics binding differs' }
$preview = 'E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L044.json'
if ((Hash $preview) -ne $candidateHash) { throw 'Android-tested Level 44 candidate differs' }
$model = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review360\Level44Preflight.json') -Raw | ConvertFrom-Json
if ($model.status -ne 'PASS_LEVEL44_PREFLIGHT' -or $model.openingEggs -ne 48 -or
    $model.openingBulbs -ne 24 -or $model.openingVacant -ne 0 -or
    $model.bestEggs -ne 0 -or $model.bestBulbs -ne 0 -or $model.bestVacant -ne 0 -or
    @($model.path).Count -ne 16) { throw 'Unity model gate has not passed' }
$device = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review360\LDPlayer\DeviceChecks.json') -Raw | ConvertFrom-Json
if ($device.status -ne 'PASS_LEVEL44_ANDROID' -or $device.openingMoves -ne 19 -or
    $device.openingEggs -ne 48 -or $device.openingBulbs -ne 24 -or $device.openingBodies -ne 72 -or
    $device.openingVacant -ne 0 -or $device.acceptedActions -ne 16 -or
    $device.terminalMoves -ne 3 -or $device.terminalEggs -ne 0 -or
    $device.terminalBulbs -ne 0 -or $device.terminalVacant -ne 0 -or
    $device.errors -ne 0 -or $device.exceptions -ne 0) { throw 'Android gameplay gate has not passed' }
$apk = 'E:\HOTR_BuildTemp\Review360\Level44Preview360b.apk'
$build = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review360\BuildCorrected\BuildReceipt.json') -Raw | ConvertFrom-Json
if ($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or
    $build.package -ne 'com.heartoftherain.integration360' -or
    $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)) { throw 'Android build receipt differs' }
$source = [IO.File]::ReadAllText($candidate)
$integrated = $source.Replace('Review360 reference-informed Level 44 egg/cabinet candidate; not active',
    'Review360 integrated reference-informed Level 44 egg/cabinet board').Replace(
    'Reference-informed opening geometry; model, Android and human difficulty pending.',
    'Reference-informed opening geometry; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only. The native assisted clear',
    'Integrated local adaptation. The native assisted clear').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; no exact reference-rule claim',
    'Unity model and isolated LDPlayer checked route; human difficulty and exact reference parity remain unverified')
if ($integrated -eq $source -or $integrated.Contains('candidate; not active')) { throw 'Candidate revision marker missing' }
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 44; retained prior attempt $priorHash; active $(Hash $level)"
