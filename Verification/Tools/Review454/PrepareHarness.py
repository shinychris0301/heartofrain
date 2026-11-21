from pathlib import Path
ROOT=Path(__file__).resolve().parents[3];T=Path(__file__).parent
s=(ROOT/'Verification/Tools/Review453/FourTileDeviceReview453.cs').read_text(encoding='utf-8-sig').replace('453','454').replace('Level41','Level42').replace('LEVEL41','LEVEL42').replace('initialLevel=41','initialLevel=42').replace('level==41','level==42').replace('C01_L041','C01_L042').replace(' 41"',' 42"')
def rep(a,b):
 global s
 assert a in s,a;s=s.replace(a,b)
def section(start,end,new):
 global s
 a=s.index(start);b=s.index(end,a);s=s[:a]+new+'\n'+s[b:]
rep('movesLeft,firstEggs;','movesLeft,firstEggs,firstCrates;')
rep('eggsRemaining,eggs,eggHits,eggMotions','eggsRemaining,cratesRemaining,eggs,eggHits,crates,crateHits,eggMotions')
rep('createdPowers,firstEggs,intactFrames','createdPowers,firstEggs,firstCrates,crateFrames,woodFrames,intactFrames')
rep('Real egg introduction is shown with model input blocked. ','Known obstacle families do not repeat tutorials. ')
rep('report.eggsRemaining=game.Model.Goals["egg"];','report.eggsRemaining=game.Model.Goals["egg"];report.cratesRemaining=game.Model.Goals["crate"];')
rep('if(report.actions==1)report.firstEggs=game.Model.Goals["egg"];','if(report.actions==1){report.firstEggs=game.Model.Goals["egg"];report.firstCrates=game.Model.Goals["crate"];}')
rep('game.Model.Pieces.Count==81','game.Model.Pieces.Count==90');rep('All81 live cells','All90 live cells')
rep('report.eggHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="egg"));','report.eggHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="egg"));report.crates+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="crate"));report.crateHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="crate"));')
rep('initialTiles.Length==18','initialTiles.Length==10')
rep('cf951b1a43e8714f61e246ab1e64cad87ce4d489ec4191acdeb48aa477200234','02b7cef743b8f750751e050ae10f9ddc975617257d1b5e67bd1d46086e499198')
section('   var cards=ObstacleIntroductionRules.Plan(', '  Vector3 Point(', '''   Need(ObstacleIntroductionRules.Plan(game.Model.Level,41,false,false).Length==0,"Known eggs andcrates do not repeat tutorials");game.ReviewInputBlocked=false;yield return Ready();opening=false;Need(game.Model.Moves==16&&game.Model.Goals["egg"]==40&&game.Model.Goals["crate"]==40&&Stock(),"Fresh16-move40/40 opening andstock retained");Shot("Opening.png");
  }''')
rep('shown.Length!=1||counters.Count!=1','shown.Length!=2||counters.Count!=2')
rep('else if(counters[0].text!=(shown[0].count==0?"\\u2713":shown[0].count.ToString()))report.hudMismatchFrames++;','else for(int i=0;i<2;i++)if(counters[i].text!=(shown[i].count==0?"\\u2713":shown[i].count.ToString()))report.hudMismatchFrames++;')
rep('if(draws.Any(d=>d.key=="egg_1"))','if(draws.Any(d=>d.key=="crate_1"))report.crateFrames++;var wood=draws.Where(d=>d.bank=="obstacle"&&d.key.StartsWith("crate/")&&d.order==43).ToArray();if(wood.Length>0){report.woodFrames++;Shot("FallingWood.png");}if(wood.Any(d=>!d.masked)||draws.Any(d=>d.key=="crate_2"))report.boundsViolations++;if(draws.Any(d=>d.key=="egg_1"))')
rep('game.Model.Moves==17&&report.firstEggs==route.firstEggs','game.Model.Moves==15&&report.firstEggs==route.firstEggs&&report.firstCrates==route.firstCrates')
rep('game.Model.Goals["egg"]==0;','game.Model.Goals["egg"]==0&&game.Model.Goals["crate"]==0;')
rep('report.eggs==63&&report.eggHits==63','report.eggs==40&&report.eggHits==40&&report.crates==40&&report.crateHits==40')
rep('All63 eggs clear once','All40 eggs and40 plain crates clear once')
rep('report.outsideBlockedPassed&&report.introPassed&&report.introFrames>0&&','report.outsideBlockedPassed&&report.crateFrames>0&&report.woodFrames>0&&')
rep('Introduction,crack,fall,scattering,fading andearned powers','Plain crates,crack,fall,wood/scattering,fading andearned powers')
rep('game.Model.Moves==18&&game.Model.Goals["egg"]==63&&game.Model.Pieces.Values.Count(p=>p.family=="egg")==63','game.Model.Moves==16&&game.Model.Goals["egg"]==40&&game.Model.Goals["crate"]==40&&game.Model.Pieces.Values.Count(p=>p.family=="egg")==40&&game.Model.Pieces.Values.Count(p=>p.family=="crate"&&p.hp==1)==40')
rep('Retry restores original63-egg opening without repeat tutorial','Retry restores clean40-egg/40-plain-crate opening without repeated tutorial')
(T/'FourTileDeviceReview454.cs').write_text(s,encoding='utf-8')
p=T/'CollectDevice.ps1';s=p.read_text(encoding='utf-8-sig').replace('first blue swipe','first clean vertical swipe').replace('falling eggs,cracking,scattering shell fragments','plain fixed crates,falling eggs,wood andshell fragments').replace('level42Started=$false','level43Started=$false');p.write_text(s,encoding='utf-8')
print('Level42 device harness prepared.')
