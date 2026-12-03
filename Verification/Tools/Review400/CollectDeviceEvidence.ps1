param([switch]$IncludePng,[string]$Serial='0O65604F32201CFE',[ValidateSet('Phone','LDPlayer','LDPlayerRecheck')][string]$Folder='Phone',[ValidateSet('com.heartoftherain.review400','com.heartoftherain.review400fresh')][string]$Package='com.heartoftherain.review400')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$adb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$remote='/sdcard/Android/data/'+$Package+'/files'
$output=Join-Path $root ('Verification\Evidence\GoldenHeart\Review400\'+$Folder)
New-Item -ItemType Directory -Force -Path $output | Out-Null
function PullFile($source,$target){
 $previous=$ErrorActionPreference
 try{
  # ADB writes successful transfer statistics to stderr on Windows.
  $ErrorActionPreference='Continue'
  & $adb -s $serial pull $source $target 2>&1 | Out-Null
  $code=$LASTEXITCODE
 }finally{$ErrorActionPreference=$previous}
 if($code -ne 0){throw ('Device transfer failed: '+$source)}
}
PullFile "$remote/Review400_Device.json" (Join-Path $output 'DeviceChecks.json')
$report=Get-Content -LiteralPath (Join-Path $output 'DeviceChecks.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if($IncludePng){
 $names=@(& $adb -s $serial shell ls $remote | ForEach-Object {$_.Trim()} | Where-Object {$_ -match '^L\d{3}_(Opening|Terminal|Intro_[a-z]+)\.png$'})
 $pulled=0
 foreach($name in $names){
  $target=Join-Path $output $name
  if(!(Test-Path -LiteralPath $target)){
   PullFile "$remote/$name" $target
   $pulled++
  }
 }
 Write-Output ('Native PNGs pulled: '+$pulled+'; available on device: '+$names.Count)
}
$report | Select-Object status,levelsComplete,errors,exceptions | ConvertTo-Json -Compress

