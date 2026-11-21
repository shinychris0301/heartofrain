$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$source=Join-Path $root 'Verification\Evidence\GoldenHeart\Review401\Art\EggShellAtlas_A.png'
$art=Join-Path $root 'Unity\Assets\HeartOfTheRain\Gameplay\Art\Review401\Resources\HOTR_Obstacles401'
New-Item -ItemType Directory -Path $art -Force|Out-Null
$utf8=New-Object Text.UTF8Encoding($false)
$template=[IO.File]::ReadAllText((Join-Path $root 'Unity\Assets\HeartOfTheRain\Gameplay\Art\Review356\Resources\HOTR_Level41\Egg_Intact.png.meta'))
$atlas=[Drawing.Bitmap]::FromFile($source)
try{
 if($atlas.Width -ne 1536 -or $atlas.Height -ne 1024){throw 'Expected uniform 3x2 sheet at 1536x1024'}
 foreach($i in 0..5){
  $x=($i%3)*512;$y=[int][Math]::Floor($i/3)*512
  $tile=$atlas.Clone((New-Object Drawing.Rectangle($x,$y,512,512)),[Drawing.Imaging.PixelFormat]::Format32bppArgb)
  try{
   $path=Join-Path $art ('EggShell_{0:D2}.png' -f ($i+1))
   $tile.Save($path,[Drawing.Imaging.ImageFormat]::Png)
   if(!(Test-Path -LiteralPath ($path+'.meta'))){
    $meta=[regex]::Replace($template,'(?m)^guid: [a-f0-9]+','guid: '+[guid]::NewGuid().ToString('N'))
    $meta=[regex]::Replace($meta,'(?m)^(\s*maxTextureSize:) \d+','$1 128')
    $meta=[regex]::Replace($meta,'(?m)^(\s*spriteID:) [a-f0-9]+','$1 '+[guid]::NewGuid().ToString('N'))
    [IO.File]::WriteAllText($path+'.meta',$meta,$utf8)
   }
  }finally{$tile.Dispose()}
 }
}finally{$atlas.Dispose()}
foreach($folder in @((Split-Path (Split-Path $art)),(Split-Path $art),$art)){
 if(!(Test-Path -LiteralPath ($folder+'.meta'))){[IO.File]::WriteAllText($folder+'.meta',("fileFormatVersion: 2`nguid: "+[guid]::NewGuid().ToString('N')+"`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"),$utf8)}
}
$asset=Join-Path $root 'Unity\Assets\HeartOfTheRain\M48\M48Chapter01Boards.asset'
$text=[IO.File]::ReadAllText($asset)
if(!$text.Contains('key: eggShell401_1')){
 $entries=foreach($i in 1..6){"  - key: eggShell401_$i`n    texture: {fileID: 0}`n    canvasCells: 0.62`n    resource: HOTR_Obstacles401/EggShell_$($i.ToString('D2'))`n    pivotX: 0.5`n    pivotY: 0.5`n"}
 $anchor='  - key: eggCracked'
 if(!$text.Contains($anchor)){throw 'Live egg binding insertion point changed'}
 $text=$text.Replace($anchor,($entries -join '')+$anchor)
 [IO.File]::WriteAllText($asset,$text,$utf8)
}
$candidateDirectory=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Candidates'
$level=Get-Content -LiteralPath (Join-Path $root 'Unity\Assets\HeartOfTheRain\M47\Data\Levels\C01_L041.json') -Raw -Encoding UTF8|ConvertFrom-Json
$level|Add-Member -NotePropertyName fallingEggs -NotePropertyValue $true -Force
$path=Join-Path $candidateDirectory 'Level41_FallingEgg401.json'
[IO.File]::WriteAllText($path,($level|ConvertTo-Json -Depth 12)+"`n",$utf8)
if(!(Test-Path -LiteralPath ($path+'.meta'))){[IO.File]::WriteAllText($path+'.meta',("fileFormatVersion: 2`nguid: "+[guid]::NewGuid().ToString('N')+"`nTextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"),$utf8)}
'Prepared six mechanically sliced shell sprites and an inactive falling-egg candidate; active level JSON files unchanged.'
