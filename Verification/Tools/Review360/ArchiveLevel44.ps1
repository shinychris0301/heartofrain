$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L044.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level44_EggCabinet360.json'
$folder = Join-Path $assets 'Resources\HOTR_LegacyLevels360'
$priorHash = 'd04cefeb2b1cefB575939d901a1507e85c70efb71d21e1294ecaa9f999b85126'.ToLowerInvariant()
$candidateHash = '2288859f5e7d2c19ce042bcfc3040bcca10340c28f72a7fd391303047d8b1aa9'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 44 source changed since preflight' }
if (Test-Path -LiteralPath $folder) { throw 'Level 44 archive already exists' }
$surface = Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L044_Surface.png'
$mask = Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L044_AlphaMask.png'
if (-not (Test-Path -LiteralPath $surface) -or -not (Test-Path -LiteralPath $mask)) { throw 'Prior Level 44 artwork missing' }
New-Item -ItemType Directory -Path $folder | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $folder 'C01_L044.json')
$manifest = [ordered]@{ entries = @([ordered]@{
    level=44; config=$priorHash; surface='M48Textures/Live293_C01_L044_Surface';
    mask='M48Textures/Live293_C01_L044_AlphaMask'; width=606; height=606;
    surfaceSHA256=(Hash $surface); maskSHA256=(Hash $mask)
}) }
[IO.File]::WriteAllText((Join-Path $folder 'Graphics.json'), ($manifest | ConvertTo-Json -Depth 6) + "`n", [Text.UTF8Encoding]::new($false))
if ((Hash (Join-Path $folder 'C01_L044.json')) -ne $priorHash) { throw 'Archived Level 44 digest differs' }
Write-Output "Archived prior Level 44 $priorHash with unchanged 606x606 art"
