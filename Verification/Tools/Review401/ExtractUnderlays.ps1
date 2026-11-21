$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$reference=Join-Path $root 'Verification\Evidence\MatchVillains237'
$output=Join-Path $root 'Verification\Evidence\GoldenHeart\Review401\Reference'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$ffmpeg=(Get-Command ffmpeg).Source
$cases=@(
 @{family='floor';level=4;crop='820:830:40:455'},
 @{family='soil';level=31;crop='730:910:85:405'}
)
$rows=@(foreach($case in $cases){
 $recordRelative='ADBBlueStacks/NativeCampaign/Levels/L{0:D3}.json' -f $case.level
 $record=Get-Content -LiteralPath (Join-Path $reference $recordRelative) -Raw -Encoding UTF8|ConvertFrom-Json
 $action=$record.accepted_actions[0]
 $source=Join-Path $reference $action.source_segment_at_request
 $boot=[regex]::Match($action.source_segment_at_request,'^(ADBBlueStacks/Boot_[^/]+)/').Groups[1].Value
 $sessionPath=Join-Path $reference ($boot+'/VideoSessions/'+$action.video_session+'.json')
 $session=Get-Content -LiteralPath $sessionPath -Raw -Encoding UTF8|ConvertFrom-Json
 $segments=@($session.segments);$name=Split-Path $source -Leaf;$index=-1
 for($i=0;$i -lt $segments.Count;$i++){if((Split-Path $segments[$i].file -Leaf) -eq $name){$index=$i;break}}
 if($index -lt 0){throw ('Source video segment missing from session '+$case.family)}
 $segmentStart=if($index -eq $segments.Count-1 -and $session.segment_started_utc){[DateTimeOffset]::Parse($session.segment_started_utc)}elseif($index -eq 0){[DateTimeOffset]::Parse($session.started_utc).AddSeconds(1.8)}else{[DateTimeOffset]::Parse($segments[$index-1].ended_utc).AddSeconds(1.5)}
 $dispatch=[DateTimeOffset]::Parse($action.dispatch_receipt_utc)
 $offset=[Math]::Max(0,($dispatch-$segmentStart).TotalSeconds-1)
 $clip=Join-Path $output ($case.family+'.mp4')
 $filter='crop='+$case.crop+',scale=480:-2,fps=12'
 & $ffmpeg -v error -y -ss $offset.ToString('F3',[Globalization.CultureInfo]::InvariantCulture) -i $source -t 7 -vf $filter -an -c:v libx264 -preset fast -crf 22 -movflags +faststart $clip
 if($LASTEXITCODE -ne 0){throw ('Reference clip extraction failed '+$case.family)}
 foreach($t in @(0,1,2,3,4,5,6)){
  & $ffmpeg -v error -y -ss $t -i $clip -frames:v 1 (Join-Path $output ($case.family+'_'+$t+'.png'))
  if($LASTEXITCODE -ne 0){throw 'Reference frame extraction failed'}
 }
 [pscustomobject]@{family=$case.family;level=$case.level;record=$recordRelative;source=$action.source_segment_at_request;sha256=(Get-FileHash -LiteralPath $source).Hash.ToLowerInvariant();action=$action;clipStartSeconds=$offset;crop=$case.crop;timingScope='Approximate host dispatch-to-segment alignment. Visual frames must be inspected before deriving contact or timing rules.';derivedClip=($case.family+'.mp4')}
})
$rows|ConvertTo-Json -Depth 9|Set-Content -LiteralPath (Join-Path $output 'UnderlayIndex.json') -Encoding UTF8
'Extracted two underlay reference action windows; timing remains qualified until visual inspection.'
