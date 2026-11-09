param([Parameter(Mandatory = $true)][string]$UnityProject)

$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath($UnityProject)
if (-not (Test-Path -LiteralPath (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -PathType Leaf)) {
    throw 'Unity project root required.'
}

# The official Yandex 8.6.0 import is kept intact until this reviewed overlay is
# applied. Reading the event before clearing it preserves CancelLoading behavior
# and removes the vendor's three CS0414 warnings without suppressing diagnostics.
$rows = @(
    @{ Name='DummyAppOpenAdLoaderClient.cs'; Original='ad0c5faf9b0c38d35a26605ce853586f4ee3ee4d020e93cf1c21c9edef695137'; Patched='042af46e3ce86e619ea21ba6746c626112f04c176816d4bcf2fee3e2d2f7e283' },
    @{ Name='DummyInterstitialAdLoaderClient.cs'; Original='b2bf2526b9cf78879de6a807fba8654abb212707f25b9148a50055e8718b1f92'; Patched='0194c1613a56a5271bc11ad080b5fc93d70c4a76b54699085785025ffe2d69dc' },
    @{ Name='DummyRewardedAdLoaderClient.cs'; Original='b7e38c47be9fb05200205166519d50f28237976975461e0623c00865851d4285'; Patched='953e3d5500f374d13c161630a015774be0b583ac521bc6b9939a406a836babe6' }
)
$utf8 = [System.Text.UTF8Encoding]::new($false, $true)
$sha = [System.Security.Cryptography.SHA256]::Create()
$prepared = @()
try {
    foreach ($row in $rows) {
        $path = Join-Path $root ('Assets\YandexMobileAds\Common\' + $row.Name)
        $bytes = [System.IO.File]::ReadAllBytes($path)
        $current = ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '').ToLowerInvariant()
        if ($current -eq $row.Patched) { continue }
        if ($current -ne $row.Original) { throw "Unknown Yandex source: $($row.Name)" }
        $source = $utf8.GetString($bytes)
        $needle = 'OnAdFailedToLoad = null;'
        if ([regex]::Matches($source, [regex]::Escape($needle)).Count -ne 1) {
            throw "Unexpected cancellation implementation: $($row.Name)"
        }
        $next = $utf8.GetBytes($source.Replace($needle, 'if (OnAdFailedToLoad != null) OnAdFailedToLoad = null;'))
        $digest = ([BitConverter]::ToString($sha.ComputeHash($next))).Replace('-', '').ToLowerInvariant()
        if ($digest -ne $row.Patched) { throw "Patched hash mismatch: $($row.Name)" }
        $prepared += @{ Path=$path; Original=$bytes; Next=$next; Name=$row.Name }
    }
    $written = @()
    try {
        foreach ($item in $prepared) {
            [System.IO.File]::WriteAllBytes($item.Path, $item.Next)
            $written += $item
        }
    } catch {
        foreach ($item in $written) { [System.IO.File]::WriteAllBytes($item.Path, $item.Original) }
        throw
    }
    Write-Output "Yandex dummy-loader overlay verified: $($rows.Count) files; patched now: $($prepared.Count)."
} finally {
    $sha.Dispose()
}
