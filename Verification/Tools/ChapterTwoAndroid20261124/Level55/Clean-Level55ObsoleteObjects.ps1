param([switch]$Execute)
$ErrorActionPreference='Stop'
$taskWorkspace='E:\HOTR_BuildTemp\ChapterTwo20261123\Game'
$taskTarget=[IO.Path]::GetFullPath((Join-Path $taskWorkspace 'Library\Bee\artifacts\Android\d8kzr'))
$taskManifest='E:/HOTR_BuildTemp/ChapterTwo20261123/GSourceCheck/Level55CurrentGraphObjectCandidates.json'
$taskManifestHash='c86f8dca4810c1a4c7aea18bb90eb057657f0dfef9cf27f074c7f982da56f46a'
$taskOutput='E:/Projects/Heart_of_the_Rain/Verification/Campaign/Chapter2Draft/ReferenceParity/Android/Build055A/CacheMaintenance/ObsoleteObjects'
if($taskWorkspace -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game' -or $taskTarget -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Library\Bee\artifacts\Android\d8kzr'){throw 'Unexpected isolated target.'}
if((Get-FileHash -LiteralPath $taskManifest).Hash.ToLowerInvariant() -ne $taskManifestHash){throw 'Reviewed exact candidate manifest changed.'}
foreach($taskUnity in @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'")) {
    if(-not $taskUnity.CommandLine -or $taskUnity.CommandLine -match [regex]::Escape($taskWorkspace)){throw 'Clone Unity process active or unidentifiable. No cache deletion.'}
}
$taskAncestor=Get-Item -LiteralPath $taskTarget -Force
while($taskAncestor -and $taskAncestor.FullName.StartsWith('E:\HOTR_BuildTemp\ChapterTwo20261123',[StringComparison]::OrdinalIgnoreCase)) {
    if(($taskAncestor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Reparse ancestor is not allowed.'}
    $taskAncestor=$taskAncestor.Parent
}
$taskData=Get-Content -LiteralPath $taskManifest -Encoding UTF8 -Raw|ConvertFrom-Json
if($taskData.target -ne $taskTarget -or $taskData.candidateCount -ne 1594 -or $taskData.candidateBytes -ne 3557060368 -or @($taskData.candidates).Count -ne 1594 -or @($taskData.retainedCurrentObjectFiles).Count -ne 351){throw 'Reviewed candidate count/size/target mismatch.'}
foreach($taskBinding in @($taskData.activeGraph)+@($taskData.activeResponses)+@($taskData.historicalGraphReceipts)) {
    if((Get-FileHash -LiteralPath $taskBinding.path).Hash.ToLowerInvariant() -ne $taskBinding.sha256){throw 'Reviewed current/historical DAG or linker input changed.'}
}
$taskProtectedNames=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach($taskKeep in $taskData.retainedCurrentObjectFiles){[void]$taskProtectedNames.Add([IO.Path]::GetFullPath($taskKeep.path))}
$taskCandidateNames=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$taskTotal=[long]0
foreach($taskCandidate in $taskData.candidates) {
    $taskFull=[IO.Path]::GetFullPath($taskCandidate.path)
    if([IO.Path]::GetDirectoryName($taskFull) -ne $taskTarget -or [IO.Path]::GetExtension($taskFull) -ne '.o' -or $taskProtectedNames.Contains($taskFull) -or -not $taskCandidateNames.Add($taskFull)){throw 'Candidate escaped exact explicit object-file scope.'}
    $taskFile=Get-Item -LiteralPath $taskFull -Force
    if($taskFile.PSIsContainer -or ($taskFile.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or $taskFile.Length -ne $taskCandidate.bytes){throw 'Candidate type/reparse/size changed.'}
    $taskTotal+=$taskFile.Length
}
if($taskTotal -ne 3557060368){throw 'Candidate total changed.'}
$taskApks=@(
    @{path='E:/HOTR_BuildTemp/ChapterTwo20261123/GoldenHeart_Level054_Build054C.apk';sha256='3c57be775d70eed6b4b23a8637ad6bf695aebb7ba04c3622b990ec66ebd1e1fe'},
    @{path='E:/HOTR_BuildTemp/ChapterTwo20261123/GoldenHeart_Level054_Build054B.apk';sha256='6413550bf432529d12e9ce03e0e5d65256cd17a4f652c1dcb1902ceb9f9888a0'},
    @{path='E:/HOTR_BuildTemp/ChapterTwo20261123/GoldenHeart_Level053_Build053D.apk';sha256='3fbbce823a239a3ecfd01c34ac69b77806734fd82e14d3d678d007c140fe5415'}
)
$taskProtectedBefore=@()
foreach($taskProtected in @($taskData.retainedCurrentObjectFiles)+@($taskData.protectedSharedLibraries)+$taskApks) {
    $taskInfo=Get-Item -LiteralPath $taskProtected.path -Force
    $taskHash=(Get-FileHash -LiteralPath $taskInfo.FullName).Hash.ToLowerInvariant()
    if($taskProtected.sha256 -and $taskProtected.sha256 -ne $taskHash){throw 'Protected library/APK changed before maintenance.'}
    $taskProtectedBefore+=[pscustomobject]@{path=$taskInfo.FullName;bytes=$taskInfo.Length;sha256=$taskHash}
}
New-Item -ItemType Directory -Path $taskOutput -Force|Out-Null
$taskLabel=if($Execute){'Execute'}else{'DryRun'}
$taskFreeBefore=(Get-PSDrive E).Free
$taskDeleted=0
$taskFault=''
try {
    if($Execute){foreach($taskPath in $taskCandidateNames){Remove-Item -LiteralPath $taskPath -ErrorAction Stop;$taskDeleted++}}
} catch {$taskFault=$_.Exception.Message;throw} finally {
    $taskProtectedAfter=@()
    foreach($taskProtected in $taskProtectedBefore) {
        $taskInfo=Get-Item -LiteralPath $taskProtected.path -Force
        $taskHash=(Get-FileHash -LiteralPath $taskInfo.FullName).Hash.ToLowerInvariant()
        $taskProtectedAfter+=[pscustomobject]@{path=$taskInfo.FullName;bytes=$taskInfo.Length;sha256=$taskHash;unchanged=($taskHash -eq $taskProtected.sha256 -and $taskInfo.Length -eq $taskProtected.bytes)}
    }
    $taskReceipt=[pscustomobject]@{status=if($taskFault){'FAIL_PRESERVED_PARTIAL_RECEIPT'}elseif($Execute){'PASS_EXACT_OBSOLETE_OBJECT_CLEAN'}else{'PASS_EXACT_OBSOLETE_OBJECT_DRY_RUN'};executed=[bool]$Execute;operation='Native PowerShell Remove-Item -LiteralPath for explicit reviewed files only; no Recurse';project=$taskWorkspace;target=$taskTarget;candidateManifest=$taskManifest;candidateManifestSHA256=$taskManifestHash;candidateCount=1594;candidateBytes=$taskTotal;deleted=$taskDeleted;freeBefore=$taskFreeBefore;freeAfter=(Get-PSDrive E).Free;protectedBefore=$taskProtectedBefore;protectedAfter=$taskProtectedAfter;protectedFilesUnchanged=(@($taskProtectedAfter|Where-Object {-not $_.unchanged}).Count -eq 0);noReparse=$true;noSourceAssetsMetadataEvidenceDependencyCacheOrApkTargets=$true;limitation='Candidates are unreferenced by qualified Build054C current Player DAG/linker. They remain referenced by older retained configuration DAGs and would regenerate if those configurations are built.';error=$taskFault;utc=[DateTime]::UtcNow.ToString('o')}
    [IO.File]::WriteAllText(($taskOutput+'/'+$taskLabel+'.json'),($taskReceipt|ConvertTo-Json -Depth 5),[Text.UTF8Encoding]::new($false))
}
if(-not $taskReceipt.protectedFilesUnchanged){throw 'Protected current objects/library/APKs differ after maintenance.'}
if($Execute -and (@($taskCandidateNames|Where-Object {Test-Path -LiteralPath $_}).Count -ne 0 -or $taskDeleted -ne 1594)){throw 'Exact reviewed cleanup incomplete.'}
Copy-Item -LiteralPath $taskManifest -Destination ($taskOutput+'/ReviewedCandidates.json')
Copy-Item -LiteralPath $PSCommandPath -Destination ($taskOutput+'/ExecutedWrapper.ps1')
[pscustomobject]@{status=$taskReceipt.status;deleted=$taskDeleted;candidateBytes=$taskTotal;freeBefore=$taskFreeBefore;freeAfter=$taskReceipt.freeAfter;protectedFiles=$taskProtectedAfter.Count;unchanged=$taskReceipt.protectedFilesUnchanged;receipt=($taskOutput+'/'+$taskLabel+'.json')}|ConvertTo-Json
