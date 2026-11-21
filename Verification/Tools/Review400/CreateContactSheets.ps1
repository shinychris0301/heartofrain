param([ValidateSet('Phone','LDPlayer','Combined')][string]$Folder='Phone')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$base=Join-Path $root 'Verification\Evidence\GoldenHeart\Review400'
$directory=if($Folder -eq 'Combined'){$base}else{Join-Path $base $Folder}
function CapturePath($n){
 $name='L{0:D3}_Opening.png' -f $n
 if($Folder -ne 'Combined'){return Join-Path $directory $name}
 $terminal=Join-Path $base ('Phone\L{0:D3}_Terminal.png' -f $n)
 $source=if(Test-Path -LiteralPath $terminal){'Phone'}else{'LDPlayer'}
 Join-Path (Join-Path $base $source) $name
}
$font=New-Object Drawing.Font('Arial',16,[Drawing.FontStyle]::Bold)
try{
 foreach($first in @(1,11,21,31,41)){
  $last=$first+9
  $missing=@($first..$last|Where-Object {!(Test-Path -LiteralPath (CapturePath $_))})
  if($missing.Count -gt 0){continue}
  $sheet=New-Object Drawing.Bitmap(1600,1482)
  $graphics=[Drawing.Graphics]::FromImage($sheet)
  try{
   $graphics.Clear([Drawing.Color]::FromArgb(242,247,250))
   $graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   for($n=$first;$n -le $last;$n++){
    $x=(($n-$first)%5)*320
    $y=[int][Math]::Floor(($n-$first)/5)*741
    $capture=CapturePath $n
    $image=[Drawing.Image]::FromFile($capture)
    try{$graphics.DrawImage($image,$x,$y+28,320,711)}finally{$image.Dispose()}
    $label='Level '+$n
    if($Folder -eq 'Combined'){$label+=' / '+(Split-Path (Split-Path $capture) -Leaf)}
    $graphics.DrawString($label,$font,[Drawing.Brushes]::Black,$x+6,$y+2)
   }
   $path=Join-Path $directory ('Contact_{0:D2}_{1:D2}.jpg' -f $first,$last)
   $sheet.Save($path,[Drawing.Imaging.ImageFormat]::Jpeg)
   Write-Output $path
  }finally{$graphics.Dispose();$sheet.Dispose()}
 }
}finally{$font.Dispose()}

