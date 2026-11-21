$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$previous=Join-Path $root 'Verification\Tools\Review403'
$utf8=[Text.UTF8Encoding]::new($false)
foreach($name in @('BuildDeviceReview.ps1','CampaignDeviceBuild403.cs','FourTileDeviceReview403.cs','CollectDevice.ps1','RunNative.ps1')){
 $text=[IO.File]::ReadAllText((Join-Path $previous $name)).Replace('403','404').Replace('LEVEL1','LEVEL2').Replace('Level 1','Level 2')
 if($name -eq 'BuildDeviceReview.ps1'){$text=$text.Replace('foreach($n in 1..1)','foreach($n in 2..2)')}
 if($name -eq 'FourTileDeviceReview403.cs'){
  $text=$text.Replace('routes.levels[0].level==1','routes.levels[0].level==2').Replace('game.initialLevel=1','game.initialLevel=2')
  $text=$text.Replace('if(active!=null&&active.removed.Any','if((report.actions.Count==1||report.actions.Count==4)&&active!=null&&active.removed.Any')
  $text=$text.Replace('Shot("AfterAction"+report.actions.Count+".png")','if(new[]{2,4,8,12,16}.Contains(report.actions.Count))Shot("AfterAction"+report.actions.Count+".png")')
 }
 if($name -eq 'CollectDevice.ps1'){$text=$text.Replace('level=1;','level=2;').Replace('1..100','1..160')}
 if($name -eq 'RunNative.ps1'){$text=$text.Replace('LevelOneObstacle404Verification','LevelTwoObstacle404Verification')}
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot $name.Replace('403','404')),$text,$utf8)
}
$nativePath=Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Editor\LevelTwoObstacle404Verification.cs'
$native=[IO.File]::ReadAllText((Join-Path $root 'Unity\Assets\HeartOfTheRain\Verification\Editor\LevelOneObstacle403Verification.cs')).Replace('403','404').Replace('LevelOneObstacle','LevelTwoObstacle').Replace('LEVEL1','LEVEL2').Replace('Level 1','Level 2')
$native=$native.Replace('globalLevel==1','globalLevel==2').Replace('level.rows==9&&level.activeCells.Length==81','level.rows==10&&level.activeCells.Length==90').Replace('Full 9-column/9-row mask, 81 active cells','Full 9-column/10-row mask, 90 active cells')
$native=$native.Replace('level.goals[0].count==45','level.goals[0].count==69').Replace('30 moves; one objective: 45 crates','30 moves; one objective: 69 crates')
$native=$native.Replace('level.obstacles.Length==45','level.obstacles.Length==69').Replace('o.y>=0&&o.y<=4','!(o.x>=3&&o.x<=5&&o.y>=3)').Replace('Lower five rows contain only 45 one-hit crates','69 one-hit crates surround the upper central corridor')
$native=$native.Replace('level.initialTiles.Length==36&&level.initialTiles.All(p=>p.y>=5)','level.initialTiles.Length==21&&level.initialTiles.All(p=>p.x>=3&&p.x<=5&&p.y>=3)').Replace('Upper four rows contain 36 regular tiles','Upper central three-column corridor contains 21 regular tiles')
$native=$native.Replace('board.Swap(5,6,5,5)','board.Swap(3,4,3,3)').Replace('Observed first tutorial gesture accepted','Observed first Level 2 gesture accepted')
$native=$native.Replace('board.Moves==29&&board.Goals["crate"]==42','board.Moves==29&&board.Goals["crate"]<69').Replace('Observed first contact matches reference: 30/45 to 29/42','First reference gesture consumes one move and damages crates; reference first goal count is not certified')
$native=$native.Replace('var second=board.Swap(3,4,3,3)','var second=board.Swap(5,6,6,6)').Replace('board.Tap(5,5)','board.Swap(6,6,7,6)')
$native=$native.Replace('new object[]{1,5,1','new object[]{3,5,1').Replace('control.Goals["crate"]==44&&control.At(1,4)==null&&control.At(0,4)!=null&&control.At(2,4)!=null','control.Goals["crate"]==68&&control.At(2,5)==null&&control.At(2,4)!=null&&control.At(2,6)!=null')
$native=$native.Replace('control.Goals["crate"]==44','control.Goals["crate"]==68').Replace('restored.Goals["crate"]==45','restored.Goals["crate"]==69').Replace('p.family=="crate")==45','p.family=="crate")==69')
$native=$native.Replace('columns=9,rows=9','columns=9,rows=10')
$start=$native.IndexOf('board=Open(level);foreach(var cell in new[]{')
$end=$native.IndexOf('var result=cell[2]<0?', $start)
if($start -lt 0 -or $end -lt 0){throw 'Native route insertion points changed'}
$native=$native.Substring(0,$start)+'board=Open(level);var route=JsonUtility.FromJson<CheckedRoute>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("HOTR_REVIEW404_NATIVE_OUTPUT")),"CheckedRoute.json")));foreach(var cell in route.path){'+"`n                    "+$native.Substring($end)
$native=$native.Replace('cell[2]<0?board.Tap(cell[0],cell[1]):board.Swap(cell[0],cell[1],cell[2],cell[3])','cell.kind=="tap"?board.Tap(cell.ax,cell.ay):board.Swap(cell.ax,cell.ay,cell.bx,cell.by)')
$native=$native.Replace('static Report report;','[Serializable] sealed class CheckedMove{public string kind;public int ax,ay,bx,by;} [Serializable] sealed class CheckedRoute{public CheckedMove[] path;} static Report report;')
[IO.File]::WriteAllText($nativePath,$native,$utf8)
if(!(Test-Path -LiteralPath ($nativePath+'.meta'))){[IO.File]::WriteAllText(($nativePath+'.meta'),"fileFormatVersion: 2`nguid: a679282615dd49faa84002607c714404`n",$utf8)}
$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review404'
New-Item -ItemType Directory -Force -Path $out|Out-Null
Copy-Item -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review402\L002_Route.json') -Destination (Join-Path $out 'CheckedRoute.json')
$progress=Get-Content -LiteralPath (Join-Path $root 'Verification\Evidence\GoldenHeart\Review403\LevelReviewProgress.json') -Raw|ConvertFrom-Json
$progress.levels[0].status='OWNER_APPROVED';$progress.levels[0].report='../Review403/Comparison.html'
$progress.levels[1].status='IN_REVIEW';$progress.levels[1].report='Comparison.html'
[IO.File]::WriteAllText((Join-Path $out 'LevelReviewProgress.json'),($progress|ConvertTo-Json -Depth 5),$utf8)
'Prepared Level 2-only QA package, native tests and progress ledger. Level 1 owner approval recorded; no gameplay definitions changed.'
