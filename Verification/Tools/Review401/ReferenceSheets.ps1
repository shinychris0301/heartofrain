$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$dir=Join-Path $root 'Verification\Evidence\GoldenHeart\Review401\Reference'
$font=New-Object Drawing.Font('Arial',13,[Drawing.FontStyle]::Bold)
try{
 foreach($pair in @('crate,egg','ghostbox,cabinet','emerald,violet','safe,laser')){
  $sheet=New-Object Drawing.Bitmap(1680,630);$g=[Drawing.Graphics]::FromImage($sheet)
  try{
   $g.Clear([Drawing.Color]::White);$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   $names=$pair.Split(',')
   for($row=0;$row -lt 2;$row++){
    for($col=0;$col -lt 7;$col++){
     $name=$names[$row];$image=[Drawing.Image]::FromFile((Join-Path $dir ($name+'_'+$col+'.png')))
     try{
      $height=[int](240.0*$image.Height/$image.Width)
      $g.DrawImage($image,$col*240,$row*315+26,240,[Math]::Min(286,$height))
      $g.DrawString(($name+' / '+$col+'s'),$font,[Drawing.Brushes]::Black,$col*240+3,$row*315+2)
     }finally{$image.Dispose()}
    }
   }
   $path=Join-Path $dir ($names[0]+'_'+$names[1]+'_Timeline.jpg')
   $sheet.Save($path,[Drawing.Imaging.ImageFormat]::Jpeg);$path
  }finally{$g.Dispose();$sheet.Dispose()}
 }
}finally{$font.Dispose()}
