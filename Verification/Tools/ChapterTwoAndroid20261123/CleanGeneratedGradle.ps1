$ErrorActionPreference = 'Stop'
$generated = [IO.Path]::GetFullPath('E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Library\Bee\Android\Prj\IL2CPP\Gradle')
if ($generated -ne 'E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Library\Bee\Android\Prj\IL2CPP\Gradle') { throw 'Unexpected generated Gradle root.' }
$targets = @((Join-Path $generated '.gradle'),(Join-Path $generated 'build'),(Join-Path $generated 'launcher\build'),(Join-Path $generated 'unityLibrary\build'))
foreach ($module in @(Get-ChildItem -LiteralPath (Join-Path $generated 'unityLibrary') -Directory -Filter '*.androidlib')) {
    $targets += Join-Path $module.FullName 'build'
}
$removed = @()
foreach ($candidate in $targets) {
    $target = [IO.Path]::GetFullPath($candidate)
    if (-not $target.StartsWith($generated + '\', [StringComparison]::OrdinalIgnoreCase) -or
        (-not $target.EndsWith('\build') -and -not $target.EndsWith('\.gradle'))) {
        throw ('Cache cleanup target escaped the explicit generated tree: ' + $target)
    }
    $exists = Test-Path -LiteralPath $target
    $removed += [pscustomobject]@{path=$target;existed=$exists}
    if ($exists) { Remove-Item -LiteralPath $target -Recurse -Force }
}
$output = 'E:\Projects\Heart_of_the_Rain\Verification\Campaign\Chapter2Draft\ReferenceParity\Android\Build051D'
New-Item -ItemType Directory -Force -Path $output | Out-Null
[IO.File]::WriteAllText((Join-Path $output 'GeneratedGradleCacheCleanup.json'), ([pscustomobject]@{
    reason='Copied Gradle dex task state retained absolute paths to the qualified source clone.';
    removed=$removed; retainedAssets=$true; retainedImportedMetadata=$true; retainedBeeNativeBinaries=$true;
    globalGradleDependencyCacheDeleted=$false; canonicalProjectMutated=$false
} | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
'Cleared only bounded generated Gradle task/build caches; retained Assets and Bee native binaries.'
