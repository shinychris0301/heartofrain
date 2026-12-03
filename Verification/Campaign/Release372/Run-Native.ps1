param([string]$Work='E:/HOTR_BuildTemp/CampaignRelease372',[switch]$ReviewExisting)
$ErrorActionPreference='Stop'
$repo=(Resolve-Path -LiteralPath "$PSScriptRoot/../../..").Path
if(-not $ReviewExisting){& "$PSScriptRoot/../Integrated001_100/Run-FullApp.ps1" -Output "$Work/Native"}
$campaign=Get-Content -LiteralPath "$Work/Native/FullCampaign.json" -Raw | ConvertFrom-Json
if($campaign.status -ne 'PASS' -or $campaign.levels.Count -ne 100 -or -not $campaign.frontierAt100){throw 'Incomplete native campaign'}
Copy-Item -LiteralPath "$Work/Native/FullCampaign.json" -Destination "$PSScriptRoot/NativeCampaign.json"
$expected=(Get-Content -LiteralPath "$PSScriptRoot/../Integrated001_100/NativeSuites.json" -Raw | ConvertFrom-Json).suites.suite
if(-not $ReviewExisting){& "$repo/.runtime/Release359/RunUnityRegression359.ps1" -Only ($expected -join ',') -RunName 'Release372Features'}
$processes=Get-Content -LiteralPath "$repo/.runtime/Release359/Release372Features/NativeProcesses.json" -Raw | ConvertFrom-Json
if($processes.Count -ne 35 -or (Compare-Object $expected $processes.suite) -or @($processes | Where-Object { $_.exitCode -ne 0 -or $_.timedOut }).Count){throw 'Incomplete feature checks'}
Copy-Item -LiteralPath "$repo/.runtime/Release359/Release372Features/NativeProcesses.json" -Destination "$PSScriptRoot/NativeFeatures.json"
