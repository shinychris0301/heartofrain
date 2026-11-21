from pathlib import Path
import json

root=Path(__file__).resolve().parents[3]
tools=Path(__file__).parent
source=root/'Verification/Tools/Review456/FourTileDeviceReview456.cs'
body=source.read_text(encoding='utf-8-sig')
body=body.replace('456','459').replace('Level44','Level46').replace('LEVEL44','LEVEL46').replace('Level 44','Level 46')
body=body.replace('initialLevel=44','initialLevel=46').replace('level==44','level==46').replace('C01_L044','C01_L046').replace(' 44"',' 46"')
body=body.replace('firstEggs','firstPillars').replace('eggsRemaining','pillarsRemaining').replace('Goals["egg"]','Goals["emerald"]')
body=body.replace('first ordinary vertical swipe','first ordinary horizontal swipe')
body=body.replace('eggs,eggHits','pillars,sections').replace('eggMotions','rodFrames')
body=body.replace('intactFrames,crackedFrames,shellFrames,lateShellFrames,fallingEggFrames','baseFrames,shardFrames,lateShardFrames')
body=body.replace('Level46 falling rainstone eggs','Level46 emerald pillars and cabinets').replace('Plan(game.Model.Level,43','Plan(game.Model.Level,45')
body=body.replace('Known eggs andcabinets','Known pillars and cabinets')
body=body.replace('<=80','<=90').replace('the80-cell','the 90-cell')
body=body.replace('report.eggs+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="egg"));report.eggHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="egg"));',
                  'report.pillars+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="emerald"));report.sections+=t.steps.Sum(s=>s.damage.Where(d=>d.family=="emerald").Sum(d=>d.beforeHP-d.afterHP));')
start=body.index('report.rodFrames+=t.steps')
end=body.index('report.createdPowers',start)
body=body[:start]+body[end:]
body=body.replace('initialTiles.Length==8','initialTiles.Length==34').replace('&&game.Model.Level.fallingEggs','&&EmeraldColumnVisual417.EnabledFor(game.Model.Level)&&game.Model.Level.cabinetColorVersion==1')
body=body.replace('Correct clean opening with falling eggs','Correct clean opening with two pillars and nine colored cabinets')
prior=json.loads((root/'Verification/Evidence/GoldenHeart/Review459/Baseline.json').read_text(encoding='utf-8'))
body=body.replace('2cc44990b65048a17ec500413660b3f4058d520ba90820cba3951e9e34c283dd',prior['level46SHA256'])
body=body.replace('Moves==19','Moves==24').replace('Moves==18','Moves==23').replace('Goals["emerald"]==48','Goals["emerald"]==2').replace('Goals["rainlight"]==24','Goals["rainlight"]==36')
body=body.replace('Fresh19-move48-egg/24-light opening','Fresh 24-move opening with two pillars and 36 lights')
start=body.index('if(draws.Any(d=>d.key=="egg_1"))')
end=body.index('if(draws.Any(d=>d.key=="tile0"',start)
body=body[:start]+'''var visual=(EmeraldColumnVisual417)typeof(GameplayScreen).GetField("emeraldVisual",Private).GetValue(game);
   if(visual!=null&&visual.VisibleQuads>0){report.rodFrames++;if(visual.VisibleBases>0)report.baseFrames++;}
   var shards=draws.Where(d=>d.key=="emeraldChip417").ToArray();
   if(shards.Length>0){report.shardFrames++;Shot("PillarShards.png");}
   if(shards.Any(d=>d.alpha>0&&d.alpha<.7f)){report.lateShardFrames++;Shot("FallingShards.png");}
   if(shards.Any(d=>!d.masked)||draws.Any(d=>d.key=="emeraldMiddle"||d.key=="emeraldTop"))report.boundsViolations++;
   var rods=draws.Where(d=>d.key=="emeraldRod417").ToArray();
   if(rods.Any(d=>!d.masked||d.y-d.sy*.5f<-.501f||d.y+d.sy*.5f>9.501f))report.boundsViolations++;
   '''+body[end:]
body=body.replace('Point(7,0)','Point(8.58f,9)').replace('Vector3 Point(int x,int y)','Vector3 Point(float x,float y)').replace('90-cell mask','90-cell mask')
body=body.replace('report.eggs==48&&report.eggHits==48&&report.lights==24&&report.cabinetHits==30&&report.opened==6&&report.retired==6','report.pillars==2&&report.sections==20&&report.lights==36&&report.cabinetHits==45&&report.opened==9&&report.retired==9')
body=body.replace('All48 eggs and24 colored lights clear once with observed falling andno tools','Two pillars and 36 lights clear once without tools')
body=body.replace('report.intactFrames>0&&report.crackedFrames>0&&report.shellFrames>0&&report.lateShellFrames>0&&report.fallingEggFrames>0','report.baseFrames>0&&report.shardFrames>0&&report.lateShardFrames>0')
body=body.replace('Cabinet stages,colored lights andflights,crack,fall,shell scattering/fading andearned powers were rendered','Cabinet stages, colored lights and flights, pillar fragments and earned powers were rendered')
body=body.replace('game.Model.Pieces.Values.Count(p=>p.family=="egg")==48&&game.Model.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5&&p.color==15)==6','game.Model.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor&&p.hp==10)==2&&game.Model.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5&&p.color==15)==9')
body=body.replace('clean48-egg/6-cabinet','clean two-pillar and nine-cabinet')
assert not any(x in body for x in ['egg','shellFrames','48&&','45Test'])
(tools/'FourTileDeviceReview459.cs').write_text(body,encoding='utf-8')
