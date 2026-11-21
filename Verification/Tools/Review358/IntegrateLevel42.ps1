$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L042.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level42_EggCrate358.json'
$priorHash = '7d73bd9462eaa8fd1f2999f03c76bf4e525411eb89c8af325d0859a49a4fc3f7'
$candidateHash = '5dafb9fd0ddd737444c6830064089fbb86bb5d16087d8fb6ebcba6073d1bd7bd'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 42 source changed since preflight' }
$saved = Join-Path $assets 'Resources\HOTR_LegacyLevels358\C01_L042.json'
if ((Hash $saved) -ne $priorHash) { throw 'Prior Level 42 is not retained for saved attempts' }
$graphics = Get-Content -LiteralPath (Join-Path $assets 'Resources\HOTR_LegacyLevels358\Graphics.json') -Raw | ConvertFrom-Json
$binding = @($graphics.entries | Where-Object level -eq 42)
if ($binding.Count -ne 1 -or $binding[0].config -ne $priorHash -or
    $binding[0].width -ne 606 -or $binding[0].height -ne 606) { throw 'Prior Level 42 graphics binding differs' }
$preview = 'E:\HOTR_BuildTemp\Review331\Unity6\Assets\HeartOfTheRain\M47\Data\Levels\C01_L042.json'
if ((Hash $preview) -ne $candidateHash) { throw 'Android-tested Level 42 candidate differs' }
$model = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review358\Level42Preflight.json') -Raw | ConvertFrom-Json
if ($model.status -ne 'PASS_LEVEL42_PREFLIGHT' -or $model.openingEggs -ne 40 -or
    $model.openingCrates -ne 40 -or $model.openingVacant -ne 0 -or
    $model.bestEggs -ne 0 -or $model.bestCrates -ne 0 -or $model.bestVacant -ne 0 -or
    @($model.path).Count -ne 6) { throw 'Unity model gate has not passed' }
$device = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review358\LDPlayer\DeviceChecks.json') -Raw | ConvertFrom-Json
if ($device.status -ne 'PASS_LEVEL42_ANDROID' -or $device.openingMoves -ne 16 -or
    $device.openingEggs -ne 40 -or $device.openingCrates -ne 40 -or $device.openingBodies -ne 80 -or
    $device.openingVacant -ne 0 -or $device.acceptedActions -ne 6 -or
    $device.terminalMoves -ne 10 -or $device.terminalEggs -ne 0 -or
    $device.terminalCrates -ne 0 -or $device.terminalVacant -ne 0 -or
    $device.errors -ne 0 -or $device.exceptions -ne 0) { throw 'Android gameplay gate has not passed' }
$apk = 'E:\HOTR_BuildTemp\Review358\Level42Preview358.apk'
$build = Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\Review358\Build\BuildReceipt.json') -Raw | ConvertFrom-Json
if ($build.status -ne 'PASS_ISOLATED_ANDROID_BUILD' -or
    $build.package -ne 'com.heartoftherain.integration358' -or
    $build.errors -ne 0 -or $build.apkSha256 -ne (Hash $apk)) { throw 'Android build receipt differs' }
$source = [IO.File]::ReadAllText($candidate)
$integrated = $source.Replace('Review358 reference-informed Level 42 egg/crate candidate; not active',
    'Review358 integrated reference-informed Level 42 egg/crate board').Replace(
    'Reference-informed geometry; model, device and human difficulty pending.',
    'Reference-informed geometry; model and isolated Android route passed, human difficulty pending.').Replace(
    'Candidate only; native first Orb/TNT move',
    'Integrated local adaptation; native first Orb/TNT move').Replace(
    'DRAFT_NOT_VALIDATED','MODEL_AND_ANDROID_ROUTE_VALIDATED').Replace(
    'Model and device route pending; no exact reference rule claim',
    'Unity model and isolated LDPlayer checked route; human difficulty and exact reference parity remain unverified')
if ($integrated -eq $source -or $integrated.Contains('candidate; not active')) { throw 'Candidate revision marker missing' }
[IO.File]::WriteAllText($level,$integrated,[Text.UTF8Encoding]::new($false))
Write-Output "Integrated local Level 42; retained prior attempt $priorHash; active $(Hash $level)"
