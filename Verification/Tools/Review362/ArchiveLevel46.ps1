$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L046.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level46_EmeraldCabinet362.json'
$folder = Join-Path $assets 'Resources\HOTR_LegacyLevels362'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $candidate) -ne '25bb30cd916e9f35d18f8066f5aba79865b9f72d49ffe13d3e299146720373ec') {
    throw 'Level 46 candidate changed since model preflight'
}
if (Test-Path -LiteralPath $folder) { throw 'Level 46 legacy archive already exists' }
$surface = Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L046_Surface.png'
$mask = Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L046_AlphaMask.png'
if (-not (Test-Path -LiteralPath $surface) -or -not (Test-Path -LiteralPath $mask)) { throw 'Level 46 original graphics missing' }
$priorHash = Hash $level
New-Item -ItemType Directory -Path $folder | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $folder 'C01_L046.json')
$manifest = [ordered]@{ entries = @([ordered]@{
    level=46; config=$priorHash; surface='M48Textures/Live293_C01_L046_Surface';
    mask='M48Textures/Live293_C01_L046_AlphaMask'; width=606; height=606;
    surfaceSHA256=(Hash $surface); maskSHA256=(Hash $mask)
}) }
[IO.File]::WriteAllText((Join-Path $folder 'Graphics.json'),($manifest|ConvertTo-Json -Depth 6)+"`n",[Text.UTF8Encoding]::new($false))
function Meta([string]$path,[bool]$isFolder) {
    $guid=[guid]::NewGuid().ToString('N')
    $body="fileFormatVersion: 2`nguid: $guid`n"
    if($isFolder){$body+="folderAsset: yes`nDefaultImporter:`n"}else{$body+="TextScriptImporter:`n"}
    $body+="  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
    [IO.File]::WriteAllText($path,$body,[Text.UTF8Encoding]::new($false))
}
Meta ($folder+'.meta') $true
Meta (Join-Path $folder 'C01_L046.json.meta') $false
Meta (Join-Path $folder 'Graphics.json.meta') $false
if ((Hash (Join-Path $folder 'C01_L046.json')) -ne $priorHash) { throw 'Archived Level 46 hash differs' }
Write-Output "Archived prior Level 46 $priorHash with original 606x606 graphics"
