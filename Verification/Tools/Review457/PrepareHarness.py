from pathlib import Path
R=Path(__file__).resolve().parents[3]; T=Path(__file__).parent
s=(R/'Verification/Tools/Review456/FourTileDeviceReview456.cs').read_text(encoding='utf-8-sig').replace('456','457').replace('LEVEL44','LEVEL45').replace('Level44','Level45').replace('Level 44','Level 45').replace('initialLevel=44','initialLevel=45').replace('level==44','level==45').replace('C01_L044','C01_L045').replace(' 44"',' 45"')
def rep(a,b):
 global s
 assert a in s,a
 s=s.replace(a,b)
def section(a,b,new):
 global s
 l=s.index(a);r=s.index(b,l);s=s[:l]+new+'\n  '+s[r:]
rep('firstEggs,firstLights','firstEggs,firstFloor')
rep('eggsRemaining,lightsRemaining,eggs,eggHits,lights,cabinetHits,opened,retired,eggMotions,createdPowers,firstEggs,firstFloor,closedFrames,openFrames,lightFrames,flightFrames','eggsRemaining,wardsRemaining,floorRemaining,eggs,eggHits,wards,wardHits,floorCells,eggMotions,createdPowers,interceptions,firstEggs,firstFloor,wardFrames,threadFrames,retirementFrames,absorbFrames,pauseFrames,floorFrames,terrainMismatchFrames')
rep('report.lightsRemaining=game.Model.Goals["rainlight"];','report.wardsRemaining=game.Model.Goals["laser"];report.floorRemaining=game.Model.Goals["floor"];')
section('void Accepted(TurnResult t)','IEnumerator Ready()', '''void Accepted(TurnResult t){report.actions++;if(report.actions==1){report.firstEggs=game.Model.Goals["egg"];report.firstFloor=game.Model.Goals["floor"];}game.Model.Validate();Need(game.Model.Pieces.Count<=85&&game.Model.Pieces.Values.All(p=>game.Model.Inside(p.x,p.y)),"Every live body stays in the85-cell mask");report.eggs+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="egg"));report.eggHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="egg"));report.wards+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="laser"));report.wardHits+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="laser"));report.floorCells+=t.steps.Sum(s=>s.floorChanges.Count);report.interceptions+=t.steps.Sum(s=>s.laserInterceptions.Count);report.eggMotions+=t.steps.Sum(s=>s.motion.Count(m=>s.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")&&(m.fromX!=m.toX||m.fromY!=m.toY)));report.createdPowers+=t.steps.Sum(s=>s.created.Count(p=>p.family=="power"));if(!manual)Need(Stock(),"Ordinary clear spent owned tools");Save();}''')
rep('initialTiles.Length==8','initialTiles.Length==16')
rep('2cc44990b65048a17ec500413660b3f4058d520ba90820cba3951e9e34c283dd','e73503e407e804b7446b0b305ead4553a6eb67cbb10a60aa0e7406065ad20674')
rep('Plan(game.Model.Level,43,false,false)','Plan(game.Model.Level,44,false,false)')
rep('Known eggs andcabinets','Known eggs,seals andfloor')
rep('game.Model.Moves==19&&game.Model.Goals["egg"]==48&&game.Model.Goals["rainlight"]==24','game.Model.Moves==20&&game.Model.Goals["egg"]==63&&game.Model.Goals["laser"]==2&&game.Model.Goals["floor"]==81')
rep('Fresh19-move48-egg/24-light opening','Fresh20-move63-egg/2-seal/81-floor opening')
rep('shown.Length!=2||counters.Count!=2','shown.Length!=3||counters.Count!=3')
rep('for(int i=0;i<2;i++)','for(int i=0;i<3;i++)')
section('if(draws.Any(d=>d.key=="cabinetClosed431"))','if(draws.Any(d=>d.key=="egg_1"))', '''if(draws.Any(d=>d.key.StartsWith("guardian_")))report.wardFrames++;if(draws.Any(d=>d.key=="guardianThread442"&&d.order==18)){report.threadFrames++;Shot("RightwardThreads.png");}if(draws.Any(d=>d.key=="guardianShard442")){report.retirementFrames++;Shot("WardDestruction.png");}if(draws.Any(d=>d.key=="guardianAbsorbR2")){report.absorbFrames++;Shot("PowerAbsorption.png");}var hold=(GuardianImpactClock442)typeof(GameplayScreen).GetField("guardianImpact442",Private).GetValue(game);if(hold.Holding)report.pauseFrames++;if(draws.Any(d=>d.key.StartsWith("laser_")||d.key=="laserBeam401"||d.key.StartsWith("guardian")&&!d.masked))report.boundsViolations++;
   if(step!=null&&step.floorChanges.Count>0){report.floorFrames++;Shot("FloorSpread.png");}var floor=(ConnectedFloorSurface407)typeof(GameplayScreen).GetField("connectedFloor",Private).GetValue(game);var before=step==null?idle:step.before;var covered=new HashSet<int>((before.coveredFloorCells??Array.Empty<Cell>()).Select(c=>game.Model.Key(c.x,c.y)));if(step!=null)foreach(var c in step.floorChanges)if(c.time<=clock-start+.00001f)covered.Add(game.Model.Key(c.x,c.y));if(floor==null||floor.ActiveCellCount!=covered.Count||floor.Mesh.vertexCount!=covered.Count*4)report.terrainMismatchFrames++;else{var mat=(Material)typeof(ConnectedFloorSurface407).GetField("material",Private).GetValue(floor);if(mat==null||!mat.shader.isSupported||mat.shader.name!="Hidden/HOTR/ConnectedFloor407")report.materialFaultFrames++;foreach(var p in floor.Mesh.vertices)if(Math.Abs(p.x)>4.501f||Math.Abs(p.y)>5.501f)report.boundsViolations++;}
   ''')
rep('Point(7,0)','Point(0,10)')
rep('game.Model.Moves==18&&report.firstEggs==route.firstEggs&&report.firstLights==route.firstLights','game.Model.Moves==19&&report.firstEggs==route.firstEggs&&report.firstFloor==route.firstFloor')
rep('game.Model.Goals["egg"]==0&&game.Model.Goals["rainlight"]==0','game.Model.Goals.Values.All(v=>v==0)')
rep('report.eggs==48&&report.eggHits==48&&report.lights==24&&report.cabinetHits==30&&report.opened==6&&report.retired==6','report.eggs==63&&report.eggHits==63&&report.wards==2&&report.wardHits==6&&report.floorCells==81&&game.Model.CoveredFloor.Count==85')
rep('All48 eggs and24 colored lights','All63 eggs,two seals and81 new floor cells')
rep('report.closedFrames>0&&report.openFrames>0&&report.lightFrames>0&&report.flightFrames>0','report.wardFrames>0&&report.threadFrames>0&&report.retirementFrames>0&&report.absorbFrames>0&&report.pauseFrames>0&&report.interceptions>0&&report.floorFrames>0')
rep('Cabinet stages,colored lights andflights,crack,fall,shell scattering/fading','Seals,red rays,absorption,hit pause,retirement,floor spread,crack,fall,shell scattering/fading')
rep('report.boundsViolations==0&&report.materialFaultFrames==0','report.boundsViolations==0&&report.terrainMismatchFrames==0&&report.materialFaultFrames==0')
rep('game.Model.Pieces.Values.Count(p=>p.family=="egg")==48&&game.Model.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5&&p.color==15)==6','game.Model.Pieces.Count==83&&game.Model.Pieces.Values.Count(p=>p.family=="egg")==63&&game.Model.Pieces.Values.Count(p=>p.family=="laser"&&p.IsAnchor&&p.hp==3)==2&&game.Model.CoveredFloor.Count==4&&game.Model.At(0,0)==null&&game.Model.At(0,1)==null')
rep('clean48-egg/6-cabinet','clean63-egg/2-seal/4-covered-cell')
(T/'FourTileDeviceReview457.cs').write_text(s,encoding='utf-8')
p=T/'CollectDevice.ps1';c=p.read_text(encoding='utf-8-sig').replace('level45Started=$false','level46Started=$false').replace('falling eggs,four-color cabinet stages,goal flights,shell fragments','falling eggs,Guardian Seal rays,power absorption,retirement,purple floor,shell fragments');p.write_text(c,encoding='utf-8')
print('Prepared Level45 harness.')
