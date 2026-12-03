#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Model = HeartOfTheRain.Verification.ChapterTwoLevel56Verification;

namespace HeartOfTheRain.Verification {
    // Verification only. Individual ordered source facts remain independent of
    // these aggregate, physically observable initial/final-state intervals.
    public static class ChapterTwoLevel56StageWindows {
        [Serializable] public sealed class StageWindow {
            public string fixture,family,clockConvention="whole_turn";
            public int seed,actionIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP,beforeColor,afterColor;
            public int[] damageIndices,floorIndices,sourceIndices,sourcePhaseIndices;
            public Cell[] beforeCoveredCells,afterCoveredCells;
            public int beforeCoveredCount,afterCoveredCount;
            public bool beforePreInputAllowed=true,requiredBefore=true,requiredAfter=true;
            public bool beforeObservationIdle,afterObservationIdle=true;
            public int beforeObservationPhaseIndex,afterObservationPhaseIndex=-1;
            public float beforeObservationPhasePrefix,beforeStart,beforeEnd;
            public float afterObservationPhasePrefix,afterClockAnchorPrefix,afterStart,afterEnd;
            public float queueEnd,transitionDoneGlobal;
        }
        [Serializable] public sealed class WindowPacket {
            public int version=1,level=56;
            public string definitionSHA256,sourceManifestSHA256,stageCoverageSHA256,coverageSHA256,componentScenariosSHA256;
            public string scope="Aggregate SAME-case/action/root initial and final render windows. All ordered native source/damage/floor indices remain mandatory independently. No per-hit intermediate photograph or actual GPU/Android acceptance claim.";
            public string[] declaredCases;
            public List<StageWindow> windows=new List<StageWindow>();
        }
        [Serializable] sealed class Verification {
            public string status="RUNNING",error="",unity,definitionSHA256,sourceManifestSHA256,stageCoverageSHA256,currentFixture,currentFamily;
            public string scope="Actual Unity model replay, exact immutable compiled-source and full-history BoardPresentation/connected-floor mesh sampler qualification only. No camera readback or actual GameplayScreen/Android proof.";
            public int checks,cases,actions,sources,damageFacts,floorFacts,windows,rootWindows,floorWindows,samplerPoints,currentActionIndex=-1,currentRootId,requiredBefore,requiredAfter;
        }
        [Serializable] sealed class EventSignature {
            public List<Damage> damage;public List<Removed> removed;public List<FloorCover> floorChanges;
            public List<Piece> created;public List<GoalCollection> collections;
        }
        sealed class Track {public BoardStep step;public float start,lead,holdAt,holdFor;}
        sealed class Owner {public Track track;public int phase;public float prefix;}
        static Verification report;
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Native=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level56Review/Native");
        static string Draft=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L056.json");
        static string Hash(string p) {using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(p))).Replace("-","").ToLowerInvariant();}
        static string TextHash(string value) {using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();}
        static void Need(bool ok,string why) {report.checks++;if(!ok)throw new InvalidOperationException(why);}
        static void Near(float a,float b,string why)=>Need(!float.IsNaN(a)&&!float.IsInfinity(a)&&Math.Abs(a-b)<.0002f,why+" actual="+a+" expected="+b);
        static string Signature(BoardStep s)=>TextHash(JsonUtility.ToJson(new EventSignature{damage=s.damage,removed=s.removed,floorChanges=s.floorChanges,created=s.created,collections=s.collections}));
        static IEnumerable<Track> Flatten(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0) {
            yield return new Track{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var child in step.playbackTracks??new List<PlaybackTrack>())
                foreach(var track in Flatten(child.step,start+BoardPlayback.ClockTime(child.start,lead,holdAt,holdFor),child.leadIn,child.holdAt,child.holdFor))yield return track;
        }
        static Owner SourceOwner(IList<BoardStep> queue,BoardStep raw) {
            var result=new List<Owner>();float prefix=0;
            for(int p=0;p<queue.Count;p++) {foreach(var t in Flatten(queue[p]).Where(t=>ReferenceEquals(t.step,raw)))result.Add(new Owner{phase=p,prefix=prefix,track=t});prefix+=queue[p].duration;}
            if(result.Count==0) {
                prefix=0;
                for(int p=0;p<queue.Count;p++) {foreach(var t in Flatten(queue[p]).Where(t=>t.step.kind==raw.kind&&ReferenceEquals(t.step.before,raw.before)&&ReferenceEquals(t.step.after,raw.after)&&ReferenceEquals(t.step.damage,raw.damage)))result.Add(new Owner{phase=p,prefix=prefix,track=t});prefix+=queue[p].duration;}
            }
            Need(result.Count==1,"Raw stage source must have one unique immutable prepared owner, not an alias: "+raw.kind);
            return result.Single();
        }
        static void VerifySource(Model.StageSource s,TurnResult turn,IList<BoardStep> queue) {
            Need(s.clockConvention=="whole_turn"&&s.rawStepIndex>=0&&s.rawStepIndex<turn.steps.Count,"Source convention/raw index differs.");
            var raw=turn.steps[s.rawStepIndex];var owner=SourceOwner(queue,raw);
            Need(raw.kind==s.kind&&TextHash(JsonUtility.ToJson(raw.before))==s.beforeSHA256&&TextHash(JsonUtility.ToJson(raw.after))==s.afterSHA256&&Signature(raw)==s.eventSHA256,"Window source snapshots/ordered event signature differ.");
            Need((raw.powerPlan==null?"":TextHash(JsonUtility.ToJson(raw.powerPlan)))==s.planSHA256,"Window source plan differs.");
            var origin=raw.powerPlan==null?null:raw.before.pieces.SingleOrDefault(p=>p.family=="power"&&p.x==raw.powerPlan.originX&&p.y==raw.powerPlan.originY);
            Need((origin?.id??0)==s.sourceOriginId&&(raw.powerPlan?.kind??-1)==s.powerKind&&raw.triggerOriginId==s.triggerOriginId,"Source origin/power/trigger identity differs.");
            Near(raw.triggerTime,s.triggerTime,"Source trigger clock differs.");Need(owner.phase==s.phaseIndex,"Source owning phase differs.");
            Near(owner.prefix,s.phasePrefix,"Source phase prefix differs.");Near(owner.prefix+owner.track.start,s.trackStart,"Source whole-turn track start differs.");
            Near(owner.track.lead,s.lead,"Source lead differs.");Near(owner.track.holdAt,s.holdAt,"Source hold point differs.");Near(owner.track.holdFor,s.holdFor,"Source hold length differs.");
            Need(Signature(owner.track.step)==s.eventSHA256,"Prepared owner mutated the ordered raw events.");
        }
        static void VerifyDamage(Model.StageDamage f,Model.StageSource s,TurnResult turn) {
            Need(f.rawStepIndex==s.rawStepIndex&&f.rawDamageIndex>=0&&f.rawDamageIndex<turn.steps[f.rawStepIndex].damage.Count,"Damage ordinal/raw owner differs.");
            var d=turn.steps[f.rawStepIndex].damage[f.rawDamageIndex];
            Need((f.family=="emerald"||f.family=="violet")&&d.id==f.rootId&&d.family==f.family&&d.x==f.x&&d.y==f.y&&d.beforeHP==f.beforeHP&&d.afterHP==f.afterHP&&d.beforeCoverHP==f.beforeCoverHP&&d.afterCoverHP==f.afterCoverHP&&d.activation==f.activation,"Window cannot borrow a different individual ordered damage fact.");
            Near(d.time,f.localTime,"Damage local clock differs.");Near(s.trackStart+BoardPlayback.ClockTime(d.time,s.lead,s.holdAt,s.holdFor),f.contactGlobal,"Damage whole-turn clock differs.");
        }
        static void VerifyFloor(Model.StageFloor f,Model.StageSource s,TurnResult turn) {
            Need(f.rawStepIndex==s.rawStepIndex&&f.rawFloorIndex>=0&&f.rawFloorIndex<turn.steps[f.rawStepIndex].floorChanges.Count,"Floor ordinal/raw owner differs.");
            var c=turn.steps[f.rawStepIndex].floorChanges[f.rawFloorIndex];
            Need(c.x==f.x&&c.y==f.y,"Floor fact belongs to a different cell.");Near(c.time,f.localTime,"Floor local clock differs.");
            Near(s.trackStart+BoardPlayback.ClockTime(c.time,s.lead,s.holdAt,s.holdFor),f.contactGlobal,"Floor whole-turn clock differs.");
        }
        static Cell[] Cells(IEnumerable<Cell> cells,int columns)=>cells.Select(c=>c.y*columns+c.x).Distinct().OrderBy(k=>k).Select(k=>new Cell(k%columns,k/columns)).ToArray();
        static bool SameCells(IEnumerable<Cell> a,IEnumerable<Cell> b,int columns)=>Cells(a,columns).Select(c=>c.y*columns+c.x).SequenceEqual(Cells(b,columns).Select(c=>c.y*columns+c.x));
        static BoardPresentation View(LevelData l)=>new BoardPresentation{columns=l.columns,rows=l.rows,bottom=-1.1f,left=-1,right=l.columns,ReferenceEmeraldVisual417=true,EmeraldColumns417=true,GrassViolets413=true,FlowerGrass447=true};
        static void CheckRootDraws(List<DrawSprite> draws,StageWindow w,bool after) {
            int hp=after?w.afterHP:w.beforeHP,cover=after?w.afterCoverHP:w.beforeCoverHP;
            var owned=draws.Where(d=>d.bank=="body"&&d.pieceId==w.rootId&&d.alpha>.001f).ToArray();
            if(w.family=="emerald") {
                var rods=owned.Where(d=>d.key=="emeraldRod417").ToArray();var bases=owned.Where(d=>d.key=="emeraldBase417").ToArray();var sleeves=owned.Where(d=>d.key=="emeraldSleeve419").ToArray();
                Need(rods.Length==(hp>0?1:0)&&bases.Length==(hp>0?1:0)&&sleeves.Length==(hp>0&&cover>0?1:0),"Stable owned Emerald components do not match HP/cover/retirement: "+w.fixture+" A"+w.actionIndex+" root"+w.rootId);
                if(hp==0)return;
                var rod=rods.Single();var socket=bases.Single();float length=hp-.37f,center=w.y-.15f+length*.5f;
                Near(rod.x,w.x,"Stable rod x differs.");Near(rod.y,center,"Stable rod center differs.");Near(rod.sx,.82f,"Stable rod width differs.");Near(rod.sy,length,"Stable rod must retain the actual final length, not endpoint-only HP.");Near(rod.angle,0,"Vertical rod rotated.");Near(rod.alpha,1,"Stable rod is translucent.");
                Near(socket.x,w.x,"Fixed base x differs.");Near(socket.y,w.y-.19f,"Fixed base shifted while rod shortened.");Near(socket.alpha,1,"Stable base is translucent.");
                if(sleeves.Length==1){var shell=sleeves[0];Need(shell.atlas==cover,"Closed/cracked sleeve phase differs.");Near(shell.x,w.x,"Sleeve x differs.");Near(shell.y,center,"Sleeve center differs.");Near(shell.sx,.94f,"Sleeve width differs.");Near(shell.sy,length+.02f,"Sleeve length differs.");Near(shell.alpha,1,"Stable sleeve is translucent.");}
            } else {
                var beds=owned.Where(d=>d.key=="flowerBed447"||d.key=="violet_1").ToArray();Need(beds.Length==(hp>0?1:0),"Stable flower/grass cell must have one actual body or be retired.");
                if(hp==0)return;var bed=beds.Single();Need(bed.key==(hp>1?"flowerBed447":"violet_1"),"Stable flower HP2/grass HP1 stage differs.");Near(bed.x,w.x,"Stationary bed x differs.");Near(bed.y,w.y,"Stationary bed y differs.");Near(bed.alpha,1,"Stable flower/grass cell is translucent.");
            }
        }
        // Match the actual connected-floor caller's prepared-phase coverage:
        // phase.before + dated current.floorChanges. Never substitute a final
        // snapshot for unprocessed contacts when qualifying the after mesh.
        static Cell[] PreparedFloorAt(IList<BoardStep> queue,float wholeTime,int columns) {
            float prefix=0;int selected=queue.Count-1;float selectedPrefix=0;
            for(int i=0;i<queue.Count;i++){selected=i;selectedPrefix=prefix;if(wholeTime<prefix+queue[i].duration-.00001f)break;prefix+=queue[i].duration;}
            var step=queue[selected];float age=wholeTime-selectedPrefix;
            return Cells((step.before.coveredFloorCells??Array.Empty<Cell>()).Concat(step.floorChanges.Where(c=>c.time<=age+.00001f).Select(c=>new Cell(c.x,c.y))),columns);
        }
        static void CheckFloorMesh(LevelData level,Cell[] actual,Cell[] expected,float time) {
            Need(SameCells(actual,expected,level.columns),"Prepared dated floor coverage differs from the complete expected cell set.");
            var parent=new GameObject("Level56 window floor sampler");
            try {using(var floor=new ConnectedFloorSurface407(level,parent.transform)){
                floor.SetCoverage(actual.Select(c=>c.y*level.columns+c.x),time);floor.Tick(time+ConnectedFloorSurface407.RevealSeconds+.01f);
                Need(floor.ActiveCellCount==expected.Length&&floor.RevealingCellCount==0&&floor.Mesh.vertexCount==expected.Length*4,"Stable actual407 mesh did not retain all expected cells.");
                var vertices=floor.Mesh.vertices;var colors=floor.Mesh.colors;
                for(int i=0;i<expected.Length;i++){var c=expected[i];float x=c.x-(level.columns-1)*.5f,y=c.y-(level.rows-1)*.5f;var center=(vertices[i*4]+vertices[i*4+1]+vertices[i*4+2]+vertices[i*4+3])*.25f;Near(center.x,x,"Floor mesh cell x differs.");Near(center.y,y,"Floor mesh cell y differs.");Need(colors.Skip(i*4).Take(4).All(v=>Math.Abs(v.a)<.0002f),"Floor reveal highlight did not finish.");}
            }} finally {UnityEngine.Object.DestroyImmediate(parent);}
        }
        static void QualifyWindow(StageWindow w,LevelData level,BoardSnapshot initial,BoardSnapshot final,IList<BoardStep> queue,BoardPresentation view) {
            report.currentFixture=w.fixture;report.currentActionIndex=w.actionIndex;report.currentRootId=w.rootId;report.currentFamily=w.family;
            Need(w.beforeEnd>w.beforeStart&&w.afterEnd>w.afterStart&&w.afterStart>=w.queueEnd&&w.afterStart>=w.transitionDoneGlobal,"Observer windows must be positive and follow actual transitions.");
            foreach(float f in new[]{0f,.5f,1f}) {
                float before=Mathf.Lerp(w.beforeStart,w.beforeEnd,f),after=Mathf.Lerp(w.afterStart,w.afterEnd,f);
                if(w.family=="floor") {CheckFloorMesh(level,PreparedFloorAt(queue,before,level.columns),w.beforeCoveredCells,before);CheckFloorMesh(level,PreparedFloorAt(queue,after,level.columns),w.afterCoveredCells,after);}
                else {CheckRootDraws(view.Sample(queue[0],initial,before,0),w,false);CheckRootDraws(view.Sample(null,final,after,0),w,true);}
                report.samplerPoints+=2;
            }
        }
        static StageWindow BaseWindow(Model.CurrentCase c,int action,IList<BoardStep> queue,float earliest,float stable,BoardPresentation view) {
            float end=queue.Sum(s=>s.duration),anchor=queue.Take(queue.Count-1).Sum(s=>s.duration);
            float lastHistory=view.history.Count==0?end:view.history.Max(h=>h.expires);
            float ready=Math.Max(Math.Max(end,lastHistory),stable)+TileFall.LandingSeconds+.03f;
            var w=new StageWindow{fixture=c.name,seed=c.seed,actionIndex=action,beforeObservationPhaseIndex=0,beforeStart=0,beforeEnd=Math.Min(earliest,queue[0].duration)*.5f,
                afterObservationPhasePrefix=end,afterClockAnchorPrefix=anchor,afterStart=ready,afterEnd=ready+.5f,queueEnd=end,transitionDoneGlobal=stable};
            Need(w.beforeEnd>0&&w.beforeEnd<earliest,"Before interval must be causal and precede the first contributing contact.");return w;
        }
        public static void Export() {
            string factPath=Path.Combine(Native,"StageCoverage.json"),coveragePath=Path.Combine(Native,"Coverage.json"),componentsPath=Path.Combine(Native,"ComponentScenarios.json");
            var authored=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft));var facts=JsonUtility.FromJson<Model.StagePacket>(File.ReadAllText(factPath));
            var cases=JsonUtility.FromJson<Model.CurrentCases>(File.ReadAllText(coveragePath)).cases.ToList();
            if(File.Exists(componentsPath))cases.AddRange(JsonUtility.FromJson<Model.CurrentCases>(File.ReadAllText(componentsPath)).cases);
            string factSHA=Hash(factPath);report.definitionSHA256=Hash(Draft);report.sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level056DeviceReview/SourceManifest.json"));report.stageCoverageSHA256=factSHA;
            Need(facts!=null&&facts.level==56&&facts.version==1&&facts.definitionSHA256==report.definitionSHA256&&facts.sourceManifestSHA256==report.sourceManifestSHA256,"Window source epoch differs.");
            Need(cases.Count>0&&cases.Select(c=>c.name).Distinct().Count()==cases.Count&&facts.declaredCases.SequenceEqual(cases.Select(c=>c.name)),"Window declarations must retain every case identity/order, including zero contributors.");
            var packet=new WindowPacket{definitionSHA256=report.definitionSHA256,sourceManifestSHA256=report.sourceManifestSHA256,stageCoverageSHA256=factSHA,coverageSHA256=Hash(coveragePath),componentScenariosSHA256=File.Exists(componentsPath)?Hash(componentsPath):"",declaredCases=cases.Select(c=>c.name).ToArray()};
            var sourceSeen=new HashSet<int>();var damageSeen=new HashSet<int>();var floorSeen=new HashSet<int>();
            foreach(var c in cases) {
                Need(c.route!=null&&c.route.level==56&&c.route.seed==c.seed,"Each window case needs its exact level/seed/route.");
                var level=c.component?JsonUtility.FromJson<LevelData>(c.definitionJson):authored;
                if(c.component)Need(TextHash(c.definitionJson)==c.definitionSHA256&&TextHash(c.initialCheckpointJson)==c.initialCheckpointSHA256,"Component initial definition/checkpoint differs.");
                var board=c.component?BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson)):new BoardModel(level,(uint)c.seed);
                for(int action=0;action<c.route.actions.Length;action++) {
                    string cp=JsonUtility.ToJson(board.Checkpoint());board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(cp));Need(cp==JsonUtility.ToJson(board.Checkpoint()),"Exact IDs/RNG restore differs.");
                    Need(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].before,"Window replay before fingerprint differs.");
                    Need(CampaignReplayRules.Apply(board,c.route.actions[action],out var turn,out string error),error);Need(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].after,"Window replay after fingerprint differs.");
                    string settled=JsonUtility.ToJson(board.Checkpoint());var queue=BoardPlayback.Build(turn.steps,level);Need(queue.Count>0&&queue.All(s=>s.duration>0)&&settled==JsonUtility.ToJson(board.Checkpoint()),"Window compile changed the model/RNG or has no positive phase.");
                    var sources=facts.sources.Select((s,i)=>new{s,i}).Where(p=>p.s.fixture==c.name&&p.s.seed==c.seed&&p.s.actionIndex==action).ToArray();
                    foreach(var p in sources){Need(sourceSeen.Add(p.i),"Source reused across case/action owners.");VerifySource(p.s,turn,queue);}
                    var indices=new HashSet<int>(sources.Select(p=>p.i));
                    var damage=facts.damageFacts.Select((d,i)=>new{d,i}).Where(p=>indices.Contains(p.d.sourceIndex)).ToArray();
                    var floor=facts.floorFacts.Select((d,i)=>new{d,i}).Where(p=>indices.Contains(p.d.sourceIndex)).ToArray();
                    foreach(var d in damage)VerifyDamage(d.d,facts.sources[d.d.sourceIndex],turn);
                    foreach(var d in floor)VerifyFloor(d.d,facts.sources[d.d.sourceIndex],turn);
                    var initial=turn.steps.First().before;var final=turn.steps.Last().after;var view=View(level);float prefix=0;foreach(var phase in queue){view.Add(phase,prefix);prefix+=phase.duration;}
                    foreach(var group in damage.GroupBy(p=>p.d.rootId)) {
                        var hits=group.ToArray();var first=hits.First().d;var last=hits.Last().d;
                        var before=initial.pieces.SingleOrDefault(p=>p.id==group.Key&&p.IsAnchor);var after=final.pieces.SingleOrDefault(p=>p.id==group.Key&&p.IsAnchor);
                        Need(before!=null&&before.family==first.family&&before.hp==first.beforeHP&&before.coverHP==first.beforeCoverHP,"Aggregate root must own the exact same-action initial stage.");
                        Need(after==null?last.afterHP==0:after.family==before.family&&after.hp==last.afterHP&&after.coverHP==last.afterCoverHP,"Aggregate terminal root HP/cover differs from the full ordered chain.");
                        int hp=before.hp,cover=before.coverHP;
                        foreach(var h in hits){Need(damageSeen.Add(h.i),"Individual damage fact assigned twice.");Need(h.d.family==before.family&&h.d.beforeHP==hp&&h.d.beforeCoverHP==cover,"Cross-source root stage chain must remain ordered.");hp=h.d.afterHP;cover=h.d.afterCoverHP;}
                        float stable=hits.Max(p=>p.d.contactGlobal+(first.family=="emerald"?BoardPresentation.EmeraldChipSeconds417+.08f:.90f));
                        var w=BaseWindow(c,action,queue,hits.Min(p=>p.d.contactGlobal),stable,view);w.family=before.family;w.rootId=before.id;w.x=before.x;w.y=before.y;
                        w.beforeHP=before.hp;w.afterHP=after?.hp??0;w.beforeCoverHP=before.coverHP;w.afterCoverHP=after?.coverHP??0;w.beforeColor=before.color;w.afterColor=after?.color??-1;
                        w.damageIndices=hits.Select(p=>p.i).ToArray();w.floorIndices=Array.Empty<int>();w.sourceIndices=hits.Select(p=>p.d.sourceIndex).Distinct().ToArray();w.sourcePhaseIndices=w.sourceIndices.Select(i=>facts.sources[i].phaseIndex).Distinct().OrderBy(i=>i).ToArray();
                        QualifyWindow(w,level,initial,final,queue,view);packet.windows.Add(w);report.rootWindows++;
                    }
                    // Every accepted action declares its entire floor region,
                    // including unchanged regions with zero contributing facts.
                    foreach(var f in floor)Need(floorSeen.Add(f.i),"Individual floor fact assigned twice.");
                    var expected=Cells(initial.coveredFloorCells??Array.Empty<Cell>(),level.columns).Concat(floor.Select(p=>new Cell(p.d.x,p.d.y))).ToArray();
                    Need(SameCells(expected,final.coveredFloorCells??Array.Empty<Cell>(),level.columns),"Floor final set cannot substitute for missing or extra bound contributors.");
                    foreach(var cellGroup in floor.GroupBy(p=>p.d.x+","+p.d.y))Need(cellGroup.Count(p=>p.d.earliestForCell)==1&&cellGroup.OrderBy(p=>p.d.contactGlobal).First().d.earliestForCell,"Earliest floor contribution identity differs.");
                    float earliest=floor.Length>0?floor.Min(p=>p.d.contactGlobal):queue[0].duration;
                    float done=floor.Length>0?floor.Max(p=>p.d.contactGlobal)+ConnectedFloorSurface407.RevealSeconds:0;
                    var region=BaseWindow(c,action,queue,earliest,done,view);region.family="floor";region.rootId=0;region.x=region.y=-1;region.damageIndices=Array.Empty<int>();region.floorIndices=floor.Select(p=>p.i).ToArray();
                    region.sourceIndices=floor.Select(p=>p.d.sourceIndex).Distinct().ToArray();region.sourcePhaseIndices=region.sourceIndices.Select(i=>facts.sources[i].phaseIndex).Distinct().OrderBy(i=>i).ToArray();
                    region.beforeCoveredCells=Cells(initial.coveredFloorCells??Array.Empty<Cell>(),level.columns);region.afterCoveredCells=Cells(final.coveredFloorCells??Array.Empty<Cell>(),level.columns);region.beforeCoveredCount=region.beforeCoveredCells.Length;region.afterCoveredCount=region.afterCoveredCells.Length;
                    QualifyWindow(region,level,initial,final,queue,view);packet.windows.Add(region);report.floorWindows++;report.actions++;
                }
                Need(board.Status==c.route.expectedStatus,"Window replay terminal status differs.");report.cases++;
            }
            Need(sourceSeen.Count==facts.sources.Count&&damageSeen.Count==facts.damageFacts.Count&&floorSeen.Count==facts.floorFacts.Count,"Every immutable source/damage/floor fact must have exactly one aggregate owner.");
            Need(Hash(factPath)==factSHA&&Hash(coveragePath)==packet.coverageSHA256&&(!File.Exists(componentsPath)||Hash(componentsPath)==packet.componentScenariosSHA256),"Native source packets changed during window qualification.");
            report.sources=sourceSeen.Count;report.damageFacts=damageSeen.Count;report.floorFacts=floorSeen.Count;report.windows=packet.windows.Count;report.requiredBefore=packet.windows.Count(w=>w.requiredBefore);report.requiredAfter=packet.windows.Count(w=>w.requiredAfter);
            File.WriteAllText(Path.Combine(Native,"StageRenderWindows.json"),JsonUtility.ToJson(packet,true));
        }
        public static void Run() {
            Directory.CreateDirectory(Native);report=new Verification{unity=Application.unityVersion};int exit=1;
            try{Need(Application.unityVersion=="2022.3.62f3","Canonical Unity2022.3.62f3 required.");Export();report.status="PASS_LEVEL56_STAGE_RENDER_WINDOWS_SAMPLER";exit=0;}
            catch(Exception error){report.status="FAIL_LEVEL56_STAGE_RENDER_WINDOWS_SAMPLER";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(Native,"WindowVerification.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
