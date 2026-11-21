$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L043.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level43_EggViolet359.json'
$priorHash = '10deb3418d544a99f0f38482b064c0e0c9e30c954dcd1e02e13139c501878b44'
$candidateHash = '9de4cf6dcc5156d4f7b36f34caf4ff17bcb66681c490e22105fefdca12817ba6'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 43 source changed since preflight' }
$saved = Join-Path $assets 'Resources\HOTR_LegacyLevels359\C01_L043.json'
if ((Hash $saved) -ne $priorHash) { throw 'Prior Level 43 is not retained for saved attempts' }
$graphics = Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels359\Graphics.json') -Raw | ConvertFrom-Json
$binding = @($graphics.entries | Where-Object level -eq 43)
if ($binding.Count -ne 1 -or $binding[0].config -ne $priorHash -or
    $binding[0].width -ne 606 -or $binding[0].height -ne 606) { throw 'Prior Level 43 graphics binding differs' }
$preview = 'E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L043.json'
if ((Hash $preview) -ne $candidateHash) { throw 'Android-tested Level 43 candidate differs' }
$model = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review359\Level43Preflight.json') -Raw | ConvertFrom-Json
if ($model.status -ne 'PASS_LEVEL43_PREFLIGHT' -or $model.openingEggs -ne 36 -or
    $model.openingViolets -ne 36 -or $model.openingVacant -ne 0 -or
    $model.bestEggs -ne 0 -or $model.bestViolets -ne 0 -or $model.bestVacant -ne 0 -or
    @($model.path).Count -ne 7) { throw 'Unity model gate has not passed' }
$device = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review359\LDPlayer\DeviceChecks.json') -Raw | ConvertFrom-Json
if ($device.status -ne 'PASS_LEVEL43_ANDROID' -or $device.openingMoves -ne 16 -or
    $device.openingEggs -ne 36 -or $device.openingViolets -ne 36 -or $device.openingBodies -ne 72 -or
    $device.openingVacant -ne 0 -or $device.acceptedActions -ne 7 -or
    $device.terminalMoves -ne 9 -or $device.terminalEggs -ne 0 -or
    $device.terminalViolets -ne 0 -or $device.terminalVacant -ne 0 -or
    $device.errors -ne 0 -or $device.exceptions -ne 0) { throw 'Android gameplay gate has not passed' }
$apk = 'E:\HOTR_BuildTemp\Review359\Level43Preview359.apk'
$build = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review359\Build\BuildReceipt.json') -Raw | ConvertFrom-Json
if ($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or
    $build.package -ne 'com.heartoftherain.integration359' -or
    $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)) { throw 'Android build receipt differs' }
$source = [IO.File]::ReadAllText($candidate)
$integrated = $source.Replace('Review359 reference-informed Level 43 egg/violet candidate; not active',
    'Review359 integrated reference-informed Level 43 egg/violet board').Replace(
    'Reference-informed geometry; model, device and human difficulty pending.',
    'Reference-informed geometry; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only; retained native clear',
    'Integrated local adaptation; retained native clear').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; no exact reference rule claim',
    'Unity model and isolated LDPlayer checked route; human difficulty and exact reference parity remain unverified')
if ($integrated -eq $source -or $integrated.Contains('candidate; not active')) { throw 'Candidate revision marker missing' }
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 43; retained prior attempt $priorHash; active $(Hash $level)"
