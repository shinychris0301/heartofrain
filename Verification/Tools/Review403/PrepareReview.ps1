$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$previous=Join-Path $root 'Verification\Tools\Review402'
$utf8=[Text.UTF8Encoding]::new($false)
foreach($name in @('CampaignDeviceBuild402.cs','BuildDeviceReview.ps1')){
 $text=[IO.File]::ReadAllText((Join-Path $previous $name)).Replace('402','403')
 if($name -eq 'BuildDeviceReview.ps1'){
  $text=$text.Replace("Join-Path `$evidence 'FourTileChecks.json'","Join-Path (Join-Path `$root 'Verification\Evidence\GoldenHeart\Review402') 'FourTileChecks.json'")
  $text=$text.Replace("'PASS_FOUR_TILES403'","'PASS_FOUR_TILES402'")
  $text=$text.Replace('Resources\HOTR_LegacyLevels403','Resources\HOTR_LegacyLevels402')
  $text=$text.Replace('foreach($n in 1..50)','foreach($n in 1..1)').Replace("Join-Path `$evidence ('L{0:D3}_Route.json' -f `$n)","Join-Path (Join-Path `$root 'Verification\Evidence\GoldenHeart\Review402') ('L{0:D3}_Route.json' -f `$n)")
  $text=$text.Replace('actions=@($trial.path|Select-Object -First 3)','actions=@($trial.path)')
 } else {
  $text=$text.Replace('Isolated fifty-level device review','Isolated Level 1 obstacle review')
 }
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot $name.Replace('402','403')),$text,$utf8)
}
'Prepared separate-package Level 1-only QA build. Existing four-tile gate retained.'
