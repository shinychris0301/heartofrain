$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L018.json'
$candidate = Join-Path $assets 'Verification\Candidates\Level18_GhostViolet326.json'
$archive = Join-Path $assets 'Resources\HOTR_LegacyLevels326'
$device = Join-Path $root 'Verification\Evidence\Review326\Android\realme\Review326_DeviceChecks.json'
$priorHash = '87bf9f7c1d3f26000f8729d470ef15fe1c75478c3f9d0c99d07ccfd3325be217'
$candidateHash = 'af92760d446385a9338ccea1849052ce241f4015125fe0c729029784c4894745'
$surface = 'M48Textures/b72af46078b8529280c8cd288a69b12e'
$mask = 'M48Textures/db985d6d6af1566986c628ad58ce82dc'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 18 changed since candidate preflight' }
if (Test-Path -LiteralPath $archive) { throw 'Level 18 archive already exists' }
if (-not (Test-Path -LiteralPath $device) -or (Get-Content -LiteralPath $device -Raw | ConvertFrom-Json).status -ne 'PASS_LEVEL18_ANDROID') {
    throw 'Level 18 phone gameplay gate has not passed'
}
$surfaceFile = Join-Path $assets ('M48\Resources\' + $surface.Replace('/','\') + '.png')
$maskFile = Join-Path $assets ('M48\Resources\' + $mask.Replace('/','\') + '.png')
if ((Hash $surfaceFile) -ne '0c6d29adcbbe77214a5b14d06205109dfb9e2d8ba648d2c03af6372a67230e2c' -or
    (Hash $maskFile) -ne 'fa8b2b321bee0314233ee7efdb6aa373f72a137c56f3fe7436388204808069bc') {
    throw 'Retained Level 18 graphics changed'
}
function Meta([string]$template,[string]$destination,[string]$guid) {
    $source = [System.IO.File]::ReadAllText($template)
    if ($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$') { throw "Unexpected meta template $template" }
    $new = [regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: ' + $guid),1)
    [System.IO.File]::WriteAllText($destination,$new,[System.Text.UTF8Encoding]::new($false))
}
New-Item -ItemType Directory -Path $archive | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L018.json')
$graphics = [ordered]@{entries=@([ordered]@{
    level=18;config=$priorHash;surface=$surface;mask=$mask;width=606;height=734
    surfaceSHA256=(Hash $surfaceFile);maskSHA256=(Hash $maskFile)
})}
[System.IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics|ConvertTo-Json -Depth 5)+"`n",[System.Text.UTF8Encoding]::new($false))
$template = Join-Path $assets 'Resources\HOTR_LegacyLevels323'
Meta ($template+'.meta') ($archive+'.meta') '8827611e8f78416eac1ee2e7273b4e1d'
Meta (Join-Path $template 'C01_L017.json.meta') (Join-Path $archive 'C01_L018.json.meta') '15cfc3fb39a24f44ad519f0c0f8c1907'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '842642212dc44bc683d11bc6b38c4748'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if ((Hash (Join-Path $archive 'C01_L018.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash) {
    throw 'Level 18 archive or activation hash mismatch'
}
Write-Output "Integrated local Level 18; retained prior attempt $priorHash; active $candidateHash"
