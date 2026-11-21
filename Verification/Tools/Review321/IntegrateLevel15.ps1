$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets = Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level = Join-Path $assets 'M47\Data\Levels\C01_L015.json'
$candidate = Join-Path $root 'Verification\Campaign\Review321\C01_L015_Candidate.json'
$archive = Join-Path $assets 'Resources\HOTR_LegacyLevels321'
$priorHash = 'c21f3eef813072bd7df886afb094c1b8dfe12714e7ae6b2be341971d877ca46c'
$candidateHash = '4f12224178e0bea9878c110d914c789d7272b9eb0eb55cc32f2cabd932383d0c'
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
if ((Hash $level) -ne $priorHash -or (Hash $candidate) -ne $candidateHash) { throw 'Level 15 changed since the verified preflight' }
if (Test-Path -LiteralPath $archive) { throw 'Legacy Level 15 archive already exists' }
$surface = 'M48Textures/8e5282fd5caa586e91edb5750adbb32f'
$mask = 'M48Textures/afca686b16545eca9d0a5257ce0f6c56'
$surfaceFile = Join-Path $assets ('M48\Resources\' + $surface.Replace('/','\') + '.png')
$maskFile = Join-Path $assets ('M48\Resources\' + $mask.Replace('/','\') + '.png')
if ((Hash $surfaceFile) -ne '042d05f1ea34664ac036d0f0c8afca2ccbc0ce0c92bfb28723290ff4c8dd1e5f' -or
    (Hash $maskFile) -ne 'bd60984ff76f2493d5fb73b24c475b9e50178c2ff0f04968a5bed6c12f3be9dc') {
    throw 'The prior Level 15 graphics changed'
}
function Meta([string]$template,[string]$destination,[string]$guid) {
    $source = [System.IO.File]::ReadAllText($template)
    if ($source -notmatch '(?m)^guid: [0-9a-f]{32}\r?$') { throw "Unexpected meta template $template" }
    $new = [regex]::Replace($source,'(?m)^guid: [0-9a-f]{32}\r?$',('guid: ' + $guid),1)
    [System.IO.File]::WriteAllText($destination,$new,[System.Text.UTF8Encoding]::new($false))
}
New-Item -ItemType Directory -Path $archive | Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $archive 'C01_L015.json')
$graphics = [ordered]@{entries=@([ordered]@{
    level=15;config=$priorHash;surface=$surface;mask=$mask;width=606;height=734
    surfaceSHA256=(Hash $surfaceFile);maskSHA256=(Hash $maskFile)
})}
[System.IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),($graphics | ConvertTo-Json -Depth 5) + "`n",[System.Text.UTF8Encoding]::new($false))
$template = Join-Path $assets 'Resources\HOTR_LegacyLevels292'
Meta ($template + '.meta') ($archive + '.meta') 'c385e191831e44beabd30dc6c60a93ed'
Meta (Join-Path $template 'C01_L014.json.meta') (Join-Path $archive 'C01_L015.json.meta') 'c1c996829f7540a185d6df1193394b19'
Meta (Join-Path $template 'Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta') '1d719425295b4873866f3993b9574510'
Copy-Item -LiteralPath $candidate -Destination $level -Force
if ((Hash (Join-Path $archive 'C01_L015.json')) -ne $priorHash -or (Hash $level) -ne $candidateHash) {
    throw 'Level 15 archive or activation hash mismatch'
}
Write-Output "Integrated local Level 15; retained prior attempt $priorHash; active $candidateHash"
