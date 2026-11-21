param(
    [string]$Root='E:\Projects\Heart_of_the_Rain',
    [string]$Clone='E:\HOTR_BuildTemp\Review268\Unity'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if (-not $Root.StartsWith('E:\',[StringComparison]::OrdinalIgnoreCase) -or
    -not $Clone.StartsWith('E:\HOTR_BuildTemp\Review268\',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'Only the disposable E-drive Review268 clone may be modified.'
}
$source=Join-Path $Root 'Verification\Tools\Review269'
$target=Join-Path $Clone 'Assets\HeartOfTheRain\Verification\Review264'
$probe=Join-Path $target 'FullFlowProbe269.cs'
Copy-Item -LiteralPath (Join-Path $source 'FullFlowProbe269.cs.txt') -Destination $probe -Force
[System.IO.File]::WriteAllText($probe+'.meta',"fileFormatVersion: 2`nguid: 8d5d46f628eb4148a65c8cd9d918f62f`nMonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData:`n  assetBundleName:`n  assetBundleVariant:`n",[System.Text.UTF8Encoding]::new($false))
$builder=Join-Path $target 'Editor\FullFlowBuild269.cs'
Copy-Item -LiteralPath (Join-Path $source 'FullFlowBuild269.cs.txt') -Destination $builder -Force
[System.IO.File]::WriteAllText($builder+'.meta',"fileFormatVersion: 2`nguid: 5a059f5344b845bb974a51e6db6d35d0`nMonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData:`n  assetBundleName:`n  assetBundleVariant:`n",[System.Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath (Join-Path $Root 'Unity\ProjectSettings\EditorBuildSettings.asset') -Destination (Join-Path $Clone 'ProjectSettings\EditorBuildSettings.asset') -Force
$guardFiles=@(
    'App\Advertising\Editor\AdvertisingBuild107.cs',
    'App\ServerGameplay\Editor\StagingServerBuild104.cs',
    'App\ServerGameplay\Editor\SdkCheckoutBuild125.cs'
)
foreach($relative in $guardFiles){
    $file=Join-Path $Clone ('Assets\HeartOfTheRain\'+$relative)
    $value=[System.IO.File]::ReadAllText($file)
    $old='PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)=="com.heartoftherain.integration268"'
    $new='(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)=="com.heartoftherain.integration268" || PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)=="com.heartoftherain.integration269")'
    if(-not $value.Contains($new)){
        if(-not $value.Contains($old)){throw "Review268 clone guard missing: $file"}
        $value=$value.Replace($old,$new)
        [System.IO.File]::WriteAllText($file,$value,[System.Text.UTF8Encoding]::new($false))
    }
}
Write-Output 'Full Home-flow test scene and development-only memory probe staged in E clone.'
