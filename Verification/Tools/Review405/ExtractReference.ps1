$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$sourceRoot=Join-Path $root 'Verification\Evidence\MatchVillains237'
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review405\Reference'
New-Item -ItemType Directory -Force -Path $out|Out-Null
$recordPath=Join-Path $sourceRoot 'ADBBlueStacks\NativeCampaign\Levels\L003.json'
$record=Get-Content -LiteralPath $recordPath -Raw -Encoding UTF8|ConvertFrom-Json
$ffmpeg=(Get-Command ffmpeg).Source
$assets=@()
foreach($pair in @(@{name='Opening.png';source=$record.opening.evidence},@{name='AfterFirst.png';source=$record.accepted_actions[0].after_evidence},@{name='AfterThird.png';source=$record.accepted_actions[2].after_evidence},@{name='BeforeBandContact.png';source=$record.accepted_actions[3].before_evidence},@{name='AfterBandContact.png';source=$record.accepted_actions[3].after_evidence},@{name='Final.png';source=$record.outcome.terminal_evidence})){
 $path=Join-Path $sourceRoot $pair.source.file;$hash=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()
 if($hash -ne $pair.source.sha256){throw ('Reference hash mismatch: '+$pair.source.file)}
 Copy-Item -LiteralPath $path -Destination (Join-Path $out $pair.name)
 $assets+=[pscustomobject]@{name=$pair.name;source=$pair.source.file;sha256=$hash}
}
foreach($index in @(0,3,4)){
 $action=$record.accepted_actions[$index]
 $session=$record.video_sessions|Where-Object session -eq $action.video_session|Select-Object -First 1
 $leaf=Split-Path $action.source_segment_at_request -Leaf
 $segment=$session.segments|Where-Object {(Split-Path $_.file -Leaf) -eq $leaf}|Select-Object -First 1
 $source=Join-Path $sourceRoot $segment.file
 if((Get-FileHash -LiteralPath $source).Hash.ToLowerInvariant() -ne $segment.sha256){throw 'Source segment hash mismatch'}
 $receipt=Get-Content -LiteralPath (Join-Path $sourceRoot $session.receipt) -Raw|ConvertFrom-Json
 $segments=@($receipt.segments);$part=-1
 for($n=0;$n -lt $segments.Count;$n++){if((Split-Path $segments[$n].file -Leaf) -eq $leaf){$part=$n;break}}
 if($part -lt 0){throw 'Video part missing in session receipt'}
 $start=if($part -eq 0){[DateTimeOffset]::Parse($receipt.started_utc).AddSeconds(1.8)}elseif($part -eq $segments.Count-1 -and $receipt.segment_started_utc){[DateTimeOffset]::Parse($receipt.segment_started_utc)}else{[DateTimeOffset]::Parse($segments[$part-1].ended_utc).AddSeconds(1.5)}
 $offset=[Math]::Max(0,([DateTimeOffset]::Parse($action.dispatch_receipt_utc)-$start).TotalSeconds-1)
 $name=if($index -eq 0){'FirstMatch'}elseif($index -eq 3){'ReinforcedContact'}else{'PowerContact'}
 $clip=Join-Path $out ($name+'.mp4')
 & $ffmpeg -v error -y -ss $offset.ToString('F3',[Globalization.CultureInfo]::InvariantCulture) -i $source -t 7 -an -vf 'fps=24,scale=450:-2' -c:v libx264 -preset fast -crf 20 -movflags +faststart $clip
 if($LASTEXITCODE -ne 0){throw 'Reference clip extraction failed'}
 foreach($second in @(1,2,3)){
  & $ffmpeg -v error -y -ss $second -i $clip -frames:v 1 (Join-Path $out ($name+'_'+$second+'.png'))
  if($LASTEXITCODE -ne 0){throw 'Reference frame extraction failed'}
 }
 $assets+=[pscustomobject]@{name=($name+'.mp4');source=$segment.file;sha256=$segment.sha256;offset=$offset;seconds=7;timing='Approximate host-to-segment alignment; screenshots establish counters';action=$action.observation}
}
$visual=[pscustomobject]@{image='AfterFirst.png';moves=29;crates=35;review='Visually read from hash-verified retained screenshot in Review405; the original action ledger intentionally omitted this intermediate goal count. This snapshot is not proof of universal damage/cascade rules.'}
[pscustomobject]@{record='Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L003.json';recordHash=(Get-FileHash -LiteralPath $recordPath).Hash.ToLowerInvariant();version=7315;opening=$record.opening|Select-Object moves,goals,columns,rows,active_cells,placement;actions=$record.accepted_actions|Select-Object label,before,after,observation;outcome=$record.outcome;additionalVisualReview=$visual;assets=$assets}|ConvertTo-Json -Depth 9|Set-Content -LiteralPath (Join-Path $out 'Index.json') -Encoding UTF8
'Extracted Level 3 reference images and first-match/reinforced-contact clips; source hashes verified.'
