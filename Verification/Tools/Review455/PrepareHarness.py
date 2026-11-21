from pathlib import Path
ROOT=Path(__file__).resolve().parents[3];T=Path(__file__).parent
s=(ROOT/'Verification/Tools/Review454/FourTileDeviceReview454.cs').read_text(encoding='utf-8-sig').replace('454','455').replace('LEVEL42','LEVEL43').replace('Level42','Level43').replace('Level 42','Level 43').replace('initialLevel=42','initialLevel=43').replace('level==42','level==43').replace('C01_L042','C01_L043').replace(' 42"',' 43"')
for a,b in [('firstCrates','firstBeds'),('cratesRemaining','bedsRemaining'),('crateHits','bedHits'),('crates','beds'),('crateFrames','bedFrames'),('woodFrames','leafFrames'),('crate','violet'),('Crates','Beds')]:s=s.replace(a,b)
def rep(a,b):
 global s
 assert a in s,a;s=s.replace(a,b)
rep('introFrames,hudMismatchFrames','introFrames,meshFaultFrames,coveredEggFrames,coveredEggRoutes,hudMismatchFrames')
rep('game.Model.Pieces.Count<=90','game.Model.Pieces.Count==99');rep('All live bodies stay inside90-cell board;sealed pockets may remain empty','All99 active cells fill with in-mask bodies')
rep('report.createdPowers+=t.steps.Sum', 'report.coveredEggRoutes+=t.steps.Sum(s=>s.motion.Count(m=>s.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")&&s.before.pieces.Any(p=>p.family=="violet"&&p.x==m.fromX&&p.y<m.fromY&&p.y>m.toY)));report.createdPowers+=t.steps.Sum')
rep('initialTiles.Length==10','initialTiles.Length==27')
rep('02b7cef743b8f750751e050ae10f9ddc975617257d1b5e67bd1d46086e499198','60f3f0421a0a8eb68e0c930b284d06c9b1d6c44b76fd23693d5bf38c6d5e3539')
rep('Plan(game.Model.Level,41,false,false)','Plan(game.Model.Level,42,false,false)')
rep('game.Model.Goals["egg"]==40','game.Model.Goals["egg"]==36');rep('game.Model.Goals["violet"]==40','game.Model.Goals["violet"]==36')
rep('Fresh16-move40/40 opening','Fresh16-move36/36 opening')
a='var wood=draws.Where(d=>d.bank=="obstacle"&&d.key.StartsWith("violet/")&&d.order==43).ToArray();if(wood.Length>0){report.leafFrames++;Shot("FallingWood.png");}if(wood.Any(d=>!d.masked)||draws.Any(d=>d.key=="violet_2"))report.boundsViolations++;'
b='var leaves=draws.Where(d=>d.key=="grassLeaf413").ToArray();if(leaves.Length>0){report.leafFrames++;Shot("FallingLeaves.png");}if(leaves.Any(d=>!d.masked)||draws.Any(d=>d.key=="violetPetals324"||d.key=="flowerBed447"))report.boundsViolations++;var bed=(ConnectedGrassBed413)typeof(GameplayScreen).GetField("grassBed",Private).GetValue(game);if(bed==null||bed.VisibleCells!=draws.Count(d=>d.bank=="body"&&d.key=="violet_1"&&d.order==10&&d.alpha>0))report.meshFaultFrames++;if(draws.Any(d=>d.order==9&&game.Model.Pieces.Values.Any(p=>p.id==d.pieceId&&p.family=="egg")))report.coveredEggFrames++;'
rep(a,b)
rep('Point(0,10)','Point(0,11)')
rep('report.eggs==40&&report.eggHits==40&&report.beds==40&&report.bedHits==40','report.eggs==36&&report.eggHits==36&&report.beds==36&&report.bedHits==36&&report.coveredEggRoutes>0&&report.coveredEggFrames>0')
rep('All40 eggs and40 plain beds','All36 eggs and36 connected beds')
rep('Plain beds,crack,fall,wood/scattering,fading','Connected beds,crack,covered fall,leaf/scattering,fading')
rep('report.errors==0&&report.exceptions==0&&report.hudMismatchFrames==0','report.errors==0&&report.exceptions==0&&report.meshFaultFrames==0&&report.hudMismatchFrames==0')
rep('p.family=="egg")==40','p.family=="egg")==36');rep('p.family=="violet"&&p.hp==1)==40','p.family=="violet"&&p.hp==1)==36')
rep('clean40-egg/40-plain-violet','clean36-egg/36-connected-bed') if 'clean40-egg/40-plain-violet' in s else None
s=s.replace('clean40-egg/40-plain-violet','clean36-egg/36-connected-bed').replace('clean40-egg/40-plain-bed','clean36-egg/36-connected-bed')
s=s.replace('first blue swipe','first clean vertical swipe').replace('OS blue opening','OS clean opening').replace('Level43 falling rainstone eggs','Level43 falling eggs and covered grass transit')
(T/'FourTileDeviceReview455.cs').write_text(s,encoding='utf-8')
p=T/'CollectDevice.ps1';s=p.read_text(encoding='utf-8-sig').replace('level43Started=$false','level44Started=$false').replace('plain fixed crates,falling eggs,wood andshell fragments','connected beds,covered egg transit,leaves andshell fragments');p.write_text(s,encoding='utf-8')
print('Prepared Level43 device harness with covered-transit and mesh audits.')
