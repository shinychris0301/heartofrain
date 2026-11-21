$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L048.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level48_VioletEmeraldFloor364.json'
$folder = Join-Path $assets 'Resources\HOTR_LegacyLevels364'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $candidate) -ne '017d0c1da4cf9fb59da78439d3d4cdbee25e79ae7164503bbcdd98f6503f13e7') {
    throw 'Level 48 candidate changed since model preflight'
}
if (Test-Path -LiteralPath $folder) { throw 'Level 48 legacy archive already exists' }
$surface = Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L048_Surface.png'
$mask = Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L048_AlphaMask.png'
if (-not (Test-Path -LiteralPath $surface) -or -not (Test-Path -LiteralPath $mask)) { throw 'Level 48 original graphics missing' }
$priorHash = Hash $level
New-Item -ItemType Directory -Path $folder | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $folder 'C01_L048.json')
$manifest = [ordered]@{ entries = @([ordered]@{
    level=48; config=$priorHash; surface='M48Textures/Live293_C01_L048_Surface';
    mask='M48Textures/Live293_C01_L048_AlphaMask'; width=606; height=606;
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
Meta (Join-Path $folder 'C01_L048.json.meta') $false
Meta (Join-Path $folder 'Graphics.json.meta') $false
if ((Hash (Join-Path $folder 'C01_L048.json')) -ne $priorHash) { throw 'Archived Level 48 hash differs' }
Write-Output "Archived prior Level 48 $priorHash with original 606x606 graphics"
