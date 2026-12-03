[CmdletBinding()]
param([ValidateSet('Plan','Execute')][string]$Mode='Plan',[string]$ExpectedPlanSHA256='')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$cacheRoot='E:\HOTR_BuildTemp\Release319\Game\Library\Bee\artifacts\Android\d8kzr'
$reviewRoot='E:\Projects\Heart_of_the_Rain\Verification\Campaign\Chapter2Draft\ReferenceParity\Android\Build055B\CacheMaintenance\LegacyRelease319Objects'
$utf8=[Text.UTF8Encoding]::new($false)
$resolved=[IO.Path]::GetFullPath($cacheRoot)
if($resolved -cne $cacheRoot -or -not $resolved.StartsWith('E:\HOTR_BuildTemp\Release319\Game\Library\',[StringComparison]::Ordinal)) {throw 'Unexpected generated-cache target.'}
$ancestor=Get-Item -LiteralPath $resolved -Force
while($ancestor){if(($ancestor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Reparse point in cache ancestry.'};$ancestor=$ancestor.Parent}
if(@(Get-CimInstance Win32_Process | Where-Object {$_.Name -in @('Unity.exe','bee_backend.exe','clang++.exe','il2cpp.exe','java.exe','dotnet.exe','aapt2.exe') -and $_.CommandLine -like '*Release319*'}).Count){throw 'Legacy workspace build process is active.'}
New-Item -ItemType Directory -Path $reviewRoot -Force | Out-Null
$planPath=Join-Path $reviewRoot 'Plan.json'
$receiptPath=Join-Path $reviewRoot 'Execute.json'
function Save-Json([string]$path,$value){[IO.File]::WriteAllText($path,($value|ConvertTo-Json -Depth 15),$utf8)}
if($Mode -eq 'Plan'){
 if(Test-Path -LiteralPath $planPath){throw 'Plan already exists; preserve it.'}
 $objects=@(Get-ChildItem -LiteralPath $resolved -File -Filter '*.o' -Force)
 if($objects.Count -ne 1270){throw 'Expected exact 1270 legacy object files.'}
 $rows=@(foreach($file in $objects){
  if($file.DirectoryName -cne $resolved -or $file.Extension -cne '.o' -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Unexpected object target.'}
  [pscustomobject]@{path=$file.FullName;bytes=$file.Length;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
 })
 $protected=@(Get-ChildItem -LiteralPath $resolved -File -Force | Where-Object {$_.Extension -ne '.o'} | ForEach-Object {[pscustomobject]@{path=$_.FullName;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})
 Save-Json $planPath ([ordered]@{status='PLANNED_GENERATED_LEGACY_OBJECT_CACHE_ONLY';utc=[DateTime]::UtcNow.ToString('o');target=$resolved;scope='Regenerable native objects in an inactive older release-build workspace. These may belong to that old workspace build graph and will need recompilation if it is reused. No current ChapterTwo cache, source, Assets, metadata, libraries, APKs, logs or verification evidence are deletion targets.';freeBytesBefore=(Get-PSDrive E).Free;files=$rows;protectedNonObjectFiles=$protected})
 Write-Output ([pscustomobject]@{plan=$planPath;sha256=(Get-FileHash -LiteralPath $planPath -Algorithm SHA256).Hash.ToLowerInvariant();files=$rows.Count;bytes=($rows|Measure-Object bytes -Sum).Sum}|ConvertTo-Json)
 exit 0
}
if(Test-Path -LiteralPath $receiptPath){throw 'Execution receipt already exists.'}
if($ExpectedPlanSHA256 -notmatch '^[0-9a-f]{64}$' -or (Get-FileHash -LiteralPath $planPath -Algorithm SHA256).Hash.ToLowerInvariant() -cne $ExpectedPlanSHA256){throw 'Exact reviewed plan hash required.'}
$plan=Get-Content -LiteralPath $planPath -Raw -Encoding UTF8 | ConvertFrom-Json
if($plan.target -cne $resolved -or @($plan.files).Count -ne 1270){throw 'Unexpected plan target/count.'}
foreach($row in $plan.files){
 $full=[IO.Path]::GetFullPath([string]$row.path)
 if([IO.Path]::GetDirectoryName($full) -cne $resolved -or [IO.Path]::GetExtension($full) -cne '.o'){throw 'Object escaped exact cache directory.'}
 $file=Get-Item -LiteralPath $full -Force
 if(($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or $file.Length -ne $row.bytes -or (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant() -cne $row.sha256){throw 'Object changed since plan.'}
}
$freeBefore=(Get-PSDrive E).Free
foreach($row in $plan.files){Remove-Item -LiteralPath ([string]$row.path) -Force}
foreach($row in $plan.files){if(Test-Path -LiteralPath ([string]$row.path)){throw 'Planned object remains.'}}
foreach($row in $plan.protectedNonObjectFiles){if((Get-FileHash -LiteralPath ([string]$row.path) -Algorithm SHA256).Hash.ToLowerInvariant() -cne $row.sha256){throw 'Protected cache library/configuration changed.'}}
$receipt=[ordered]@{status='PASS_GENERATED_LEGACY_OBJECT_CACHE_REMOVAL';utc=[DateTime]::UtcNow.ToString('o');target=$resolved;planSHA256=$ExpectedPlanSHA256;removedFiles=@($plan.files).Count;removedLogicalBytes=($plan.files|Measure-Object bytes -Sum).Sum;protectedNonObjectFiles=@($plan.protectedNonObjectFiles).Count;freeBytesBefore=$freeBefore;freeBytesAfter=(Get-PSDrive E).Free;scope=$plan.scope;scriptSHA256=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()}
Save-Json $receiptPath $receipt
Copy-Item -LiteralPath $PSCommandPath -Destination (Join-Path $reviewRoot 'ExecutedCleanup.ps1')
$receipt|ConvertTo-Json
