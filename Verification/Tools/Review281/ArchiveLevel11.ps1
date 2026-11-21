Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root='E:\Projects\Heart_of_the_Rain\Unity\Assets\HeartOfTheRain'
$source=Join-Path $root 'M47\Data\Levels\C01_L011.json'
$archive=Join-Path $root 'Resources\HOTR_LegacyLevels281'
$surface='b0b938c40bb0504195039a68ac5e34b4'
$mask='5053ab4d6474512dbe29b1181428e000'
$textureRoot=Join-Path $root 'M48\Resources\M48Textures'
$expected='92b9e8428ec065c6f3713c22de9fca6a6121faac8a9ec4e2a2cb9caf84ad0064'
function Hash([string]$path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
if((Hash $source) -ne $expected){throw 'Level 11 changed; archive must be reviewed again'}
if(Test-Path -LiteralPath $archive){throw 'Level 11 archive already exists'}
function Meta([string]$template,[string]$target){
    $content=[IO.File]::ReadAllText($template)
    $guid=[guid]::NewGuid().ToString('N')
    $content=[regex]::Replace($content,'(?m)^guid: [0-9a-f]{32}$',"guid: $guid")
    [IO.File]::WriteAllText($target,$content,[Text.UTF8Encoding]::new($false))
}
New-Item -ItemType Directory -Path $archive | Out-Null
Meta (Join-Path $root 'Resources\HOTR_LegacyLevels280.meta') "$archive.meta"
Copy-Item -LiteralPath $source -Destination (Join-Path $archive 'C01_L011.json')
Meta (Join-Path $root 'Resources\HOTR_LegacyLevels280\C01_L010.json.meta') (Join-Path $archive 'C01_L011.json.meta')
$entry=[ordered]@{
    level=11;config=$expected;surface="M48Textures/$surface";mask="M48Textures/$mask"
    width=606;height=734
    surfaceSHA256=(Hash (Join-Path $textureRoot "$surface.png"))
    maskSHA256=(Hash (Join-Path $textureRoot "$mask.png"))
}
$manifest=@{entries=@($entry)} | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText((Join-Path $archive 'Graphics.json'),$manifest+"`n",[Text.UTF8Encoding]::new($false))
Meta (Join-Path $root 'Resources\HOTR_LegacyLevels280\Graphics.json.meta') (Join-Path $archive 'Graphics.json.meta')
Write-Output "Archived original Level 11 hash $expected and 606x734 art binding"
