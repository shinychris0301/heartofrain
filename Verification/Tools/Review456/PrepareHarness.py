from pathlib import Path
ROOT=Path(__file__).resolve().parents[3];T=Path(__file__).parent
s=(ROOT/'Verification/Tools/Review454/FourTileDeviceReview454.cs').read_text(encoding='utf-8-sig').replace('454','456').replace('LEVEL42','LEVEL44').replace('Level42','Level44').replace('Level 42','Level 44').replace('initialLevel=42','initialLevel=44').replace('level==42','level==44').replace('C01_L042','C01_L044').replace(' 42"',' 44"')
def rep(a,b):
 global s
 assert a in s,a;s=s.replace(a,b)
def section(a,b,new):
 global s
 left=s.index(a);right=s.index(b,left);s=s[:left]+new+'\n  '+s[right:]
rep('firstEggs,firstCrates','firstEggs,firstLights')
rep('eggsRemaining,cratesRemaining,eggs,eggHits,crates,crateHits,eggMotions,createdPowers,firstEggs,firstLights,crateFrames,woodFrames','eggsRemaining,lightsRemaining,eggs,eggHits,lights,cabinetHits,opened,retired,eggMotions,createdPowers,firstEggs,firstLights,closedFrames,openFrames,lightFrames,flightFrames')
rep('report.cratesRemaining=game.Model.Goals["crate"];','report.lightsRemaining=game.Model.Goals["rainlight"];')
section('void Accepted(TurnResult t)', 'IEnumerator Ready()', '''void Accepted(TurnResult t){report.actions++;if(report.actions==1){report.firstEggs=game.Model.Goals["egg"];report.firstLights=game.Model.Goals["rainlight"];}game.Model.Validate();Need(game.Model.Pieces.Count<=80&&game.Model.Pieces.Values.All(p=>game.Model.Inside(p.x,p.y)),"Every live body stays in the80-cell mask");report.eggs+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="egg"));report.eggHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="egg"));report.lights+=t.steps.Sum(s=>s.collections.Where(c=>c.family=="rainlight").Sum(c=>c.amount));report.cabinetHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"));report.opened+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"&&d.beforeHP==5&&d.afterHP==4));report.retired+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="cabinet"));report.eggMotions+=t.steps.Sum(s=>s.motion.Count(m=>s.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")&&(m.fromX!=m.toX||m.fromY!=m.toY)));report.createdPowers+=t.steps.Sum(s=>s.created.Count(p=>p.family=="power"));if(!manual)Need(Stock(),"Ordinary clear spent owned tools");Save();}''')
rep('initialTiles.Length==10','initialTiles.Length==8')
rep('02b7cef743b8f750751e050ae10f9ddc975617257d1b5e67bd1d46086e499198','2cc44990b65048a17ec500413660b3f4058d520ba90820cba3951e9e34c283dd')
rep('Plan(game.Model.Level,41,false,false)','Plan(game.Model.Level,43,false,false)')
rep('game.Model.Moves==16&&game.Model.Goals["egg"]==40&&game.Model.Goals["crate"]==40','game.Model.Moves==19&&game.Model.Goals["egg"]==48&&game.Model.Goals["rainlight"]==24')
rep('Fresh16-move40/40 opening','Fresh19-move48-egg/24-light opening')
a='if(draws.Any(d=>d.key=="crate_1"))report.crateFrames++;var wood=draws.Where(d=>d.bank=="obstacle"&&d.key.StartsWith("crate/")&&d.order==43).ToArray();if(wood.Length>0){report.woodFrames++;Shot("FallingWood.png");}if(wood.Any(d=>!d.masked)||draws.Any(d=>d.key=="crate_2"))report.boundsViolations++;'
b='if(draws.Any(d=>d.key=="cabinetClosed431"))report.closedFrames++;if(draws.Any(d=>d.key=="cabinetFrame431")){report.openFrames++;Shot("CabinetOpen.png");}if(draws.Any(d=>d.key=="cabinetLight431"&&!d.uiOverlay)){report.lightFrames++;Shot("CabinetLights.png");}if(draws.Any(d=>d.key=="cabinetLight431"&&d.uiOverlay)){report.flightFrames++;Shot("LightFlight.png");}if(draws.Any(d=>d.bank=="body"&&d.key.StartsWith("cabinet_")))report.boundsViolations++;'
rep(a,b)
rep('Point(0,10)','Point(7,0)')
rep('game.Model.Moves==15&&report.firstEggs==route.firstEggs&&report.firstCrates==route.firstCrates','game.Model.Moves==18&&report.firstEggs==route.firstEggs&&report.firstLights==route.firstLights')
rep('game.Model.Goals["egg"]==0&&game.Model.Goals["crate"]==0','game.Model.Goals["egg"]==0&&game.Model.Goals["rainlight"]==0')
rep('report.eggs==40&&report.eggHits==40&&report.crates==40&&report.crateHits==40','report.eggs==48&&report.eggHits==48&&report.lights==24&&report.cabinetHits==30&&report.opened==6&&report.retired==6')
rep('All40 eggs and40 plain crates','All48 eggs and24 colored lights')
rep('report.crateFrames>0&&report.woodFrames>0','report.closedFrames>0&&report.openFrames>0&&report.lightFrames>0&&report.flightFrames>0')
rep('Plain crates,crack,fall,wood/scattering,fading','Cabinet stages,colored lights andflights,crack,fall,shell scattering/fading')
rep('game.Model.Pieces.Values.Count(p=>p.family=="egg")==40&&game.Model.Pieces.Values.Count(p=>p.family=="crate"&&p.hp==1)==40','game.Model.Pieces.Values.Count(p=>p.family=="egg")==48&&game.Model.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5&&p.color==15)==6')
rep('clean40-egg/40-plain-crate','clean48-egg/6-cabinet')
s=s.replace('first blue swipe','first ordinary vertical swipe').replace('OS blue opening','OS ordinary opening').replace('Known eggs andcrates','Known eggs andcabinets')
(T/'FourTileDeviceReview456.cs').write_text(s,encoding='utf-8')
p=T/'CollectDevice.ps1';s=p.read_text(encoding='utf-8-sig').replace('level44Started=$false','level45Started=$false').replace('connected beds,covered egg transit,leaves andshell fragments','falling eggs,four-color cabinet stages,goal flights,shell fragments');p.write_text(s,encoding='utf-8')
print('Prepared Level44 device harness for six cabinets,24 lights and48 eggs.')
