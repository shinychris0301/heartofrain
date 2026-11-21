$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$assets=Join-Path $root 'Unity\Assets\HeartOfTheRain'
$level=Join-Path $assets 'M47\Data\Levels\C01_L050.json'
$candidate=Join-Path $assets 'Verification\Candidates\Level50_EggSafeFloor44Moves368.json'
$folder=Join-Path $assets 'Resources\HOTR_LegacyLevels368'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $candidate) -ne 'f98cab99c46aec231138286f26d2461cfb7583fb87579ad5ab48c631eeb41ed1'){
    throw 'Level 50 candidate changed since model preflight'
}
if((Hash $level) -ne '8a76138b73af1ec992ba3981d9898839c8dcad582fa38a1090510fbc7eea64ba'){
    throw 'Active draft Level 50 changed; audit before archiving'
}
if(Test-Path -LiteralPath $folder){throw 'Level 50 legacy archive already exists'}
$surface=Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L050_Surface.png'
$mask=Join-Path $assets 'M48\Resources\M48Textures\Live293_C01_L050_AlphaMask.png'
if(-not (Test-Path -LiteralPath $surface) -or -not (Test-Path -LiteralPath $mask)){throw 'Level 50 original graphics missing'}
$priorHash=Hash $level
New-Item -ItemType Directory -Path $folder|Out-Null
Copy-Item -LiteralPath $level -Destination (Join-Path $folder 'C01_L050.json')
$manifest=[ordered]@{entries=@([ordered]@{
    level=50;config=$priorHash;surface='M48Textures/Live293_C01_L050_Surface';
    mask='M48Textures/Live293_C01_L050_AlphaMask';width=606;height=606;
    surfaceSHA256=(Hash $surface);maskSHA256=(Hash $mask)
})}
[IO.File]::WriteAllText((Join-Path $folder 'Graphics.json'),($manifest|ConvertTo-Json -Depth 6)+"`n",[Text.UTF8Encoding]::new($false))
function Meta([string]$path,[bool]$isFolder){
    $guid=[guid]::NewGuid().ToString('N');$body="fileFormatVersion: 2`nguid: $guid`n"
    if($isFolder){$body+="folderAsset: yes`nDefaultImporter:`n"}else{$body+="TextScriptImporter:`n"}
    $body+="  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
    [IO.File]::WriteAllText($path,$body,[Text.UTF8Encoding]::new($false))
}
Meta ($folder+'.meta') $true
Meta (Join-Path $folder 'C01_L050.json.meta') $false
Meta (Join-Path $folder 'Graphics.json.meta') $false
if((Hash (Join-Path $folder 'C01_L050.json')) -ne $priorHash){throw 'Archived Level 50 hash differs'}
Write-Output "Archived prior Level 50 $priorHash with original 606x606 graphics"
