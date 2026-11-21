$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L017.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level17_GhostRam323.json'
$archive = Join-Path $assets 'Resources\HOTR_LegacyLevels323'
$priorHash = '72033a91ff820de7577d52222d627b90fd89d13054d0a2125d019040dd58c1e6'
$candidateHash = 'fa126804ce00eba97b30bcf6eab0f22874be386b8e2c615c5184ad13601009f5'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 17 source changed since device preflight' }
if (Test-Path -LiteralPath $archive) { throw 'Legacy Level 17 archive already exists' }
$surface = 'M48Textures/dd596a05a6de5123828e7da1afa287c7'
$mask = 'M48Textures/f56403e04d0251479a57f541126f4837'
$surfaceFile = Join-Path $assets ('M48\Resources\' + $surface.Replace('/','\') + '.png')
$maskFile = Join-Path $assets ('M48\Resources\' + $mask.Replace('/','\') + '.png')
if ((Hash $surfaceFile) -ne '99dfc9a789d5421466ab0785a9c1ae650b33ebbcddaeab83a0b2a1cc4bf5e0f7' -or
    (Hash $maskFile) -ne 'bb3ee42b0d596279d66dbf9b260c508c71f128b41b88a3ebcf98fcd0c0eb8d25') {
    throw 'The prior Level 17 graphics changed'
}
function Meta([string]$template,[string]$destination,[string]$guid) {
    $source = [System.IO.File]::ReadAllText($template)
    if ($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$') { throw "Unexpected meta template $template" }
    $new = [regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: ' + $guid),1)
    [System.IO.File]::WriteAllText($destination,$new,[System.Text.UTF8Encoding]::new($false))
}
New-Item -ItemType Directory -Path $archive | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L017.json')
$graphics = [ordered]@{entries=@([ordered]@{
    level=17;config=$priorHash;surface=$surface;mask=$mask;width=606;height=734
    surfaceSHA256=(Hash $surfaceFile);maskSHA256=(Hash $maskFile)
})}
[System.IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics | ConvertTo-Json -Depth 5) + "`n",[System.Text.UTF8Encoding]::new($false))
$template = Join-Path $assets 'Resources\HOTR_LegacyLevels321'
Meta ($template + '.meta') ($archive + '.meta') '03a0a92ad6964a1f9f81e769a1f9a217'
Meta (Join-Path $template 'C01_L015.json.meta') (Join-Path $archive 'C01_L017.json.meta') 'eb0108f313bc4d9287c3907768384913'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '5723e612824c46f59a6ba534a32867f7'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if ((Hash (Join-Path $archive 'C01_L017.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash) {
    throw 'Level 17 archive or activation hash mismatch'
}
Write-Output "Integrated local Level 17; retained prior attempt $priorHash; active $candidateHash"
