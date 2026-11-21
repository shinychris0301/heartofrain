$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L016.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level16_Ghost322.json'
$archive = Join-Path $assets 'Resources\HOTR_LegacyLevels322'
$priorHash = '353d7f6dc490c10d44cbabf3559e21ffeedd25188a2e099d2d5cf536e8f00a95'
$candidateHash = 'b6fd92aad43778159955371d54e4d32260444c533921c0b422cd6154ec536625'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 16 changed since device preflight' }
if (Test-Path -LiteralPath $archive) { throw 'Legacy Level 16 archive already exists' }
$surface = 'M48Textures/8cb25fcd37f65b03b5b1ca97c705b475'
$mask = 'M48Textures/9d7443ebe02e5f95afa2a6e296f4fedd'
$surfaceFile = Join-Path $assets ('M48\Resources\' + $surface.Replace('/','\') + '.png')
$maskFile = Join-Path $assets ('M48\Resources\' + $mask.Replace('/','\') + '.png')
if ((Hash $surfaceFile) -ne 'c420a7f8cfb73140d2718feb119e7ba151146051bdf188ec81cc1f923034d26b' -or
    (Hash $maskFile) -ne '1d0c445b9dad48174cc6b1feb31fef7b58a13d8b192daa9828c9ad17986026bc') {
    throw 'The prior Level 16 graphics changed'
}
function Meta([string]$template,[string]$destination,[string]$guid) {
    $source = [System.IO.File]::ReadAllText($template)
    if ($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$') { throw "Unexpected meta template $template" }
    $new = [regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: ' + $guid),1)
    [System.IO.File]::WriteAllText($destination,$new,[System.Text.UTF8Encoding]::new($false))
}
New-Item -ItemType Directory -Path $archive | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L016.json')
$graphics = [ordered]@{entries=@([ordered]@{
    level=16;config=$priorHash;surface=$surface;mask=$mask;width=606;height=734
    surfaceSHA256=(Hash $surfaceFile);maskSHA256=(Hash $maskFile)
})}
[System.IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics | ConvertTo-Json -Depth 5) + "`n",[System.Text.UTF8Encoding]::new($false))
$template = Join-Path $assets 'Resources\HOTR_LegacyLevels321'
Meta ($template + '.meta') ($archive + '.meta') '75815af1288849c2bd4fb6bf4bb95b82'
Meta (Join-Path $template 'C01_L015.json.meta') (Join-Path $archive 'C01_L016.json.meta') 'f0c266e456914342bcf06b959ecb2fb4'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '611c78ed250a4666961d62df9f739de2'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if ((Hash (Join-Path $archive 'C01_L016.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash) {
    throw 'Level 16 archive or activation hash mismatch'
}
Write-Output "Integrated local Level 16; retained prior attempt $priorHash; active $candidateHash"
