#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Staged outside Assets. Import only after the device host releases the Editor.
    public static class Level51PowerTimelineAudit
    {
        [Serializable] sealed class Track {
            public int rawIndex,phase,triggerOriginId,powerKind=-1;
            public string kind;
            public float globalStart,leadIn,triggerTime;
            public int[] sourceIds;
            public TurtleRollActivation turtleRoll;
        }
        [Serializable] sealed class Phase {
            public int index;
            public float start,duration;
            public string kind;
            public BoardStep data;
        }
        [Serializable] sealed class ParentClock {
            public int rawIndex,parentRawIndex,phase,parentPhase;
            public float childModelTrigger,actualGlobalStart,parentClockReferenceStart,serialExcess;
            public bool separatedByRoll;
        }
        [Serializable] sealed class Release {
            public int id,x,y,phase;
            public string family,cause;
            public float contact,visibleRelease;
        }
        [Serializable] sealed class Footprint {
            public int rawIndex,phase,x,y;
            public float contact;
            public bool emptyAtSnapshot;
        }
        [Serializable] sealed class ComponentCase { public string name,definitionJson; }
        [Serializable] sealed class ComponentSet { public ComponentCase[] cases; }
        [Serializable] sealed class FallWait {
            public int id,phase;
            public string family;
            public float fromX,fromY,toX,toY,start,end,lastPathRemoval,lastPathVisibleRelease,waitAfterRemoval,waitAfterVisibleRelease,lastPathFootprint,waitAfterLastFootprint;
            public List<Release> pathReleases=new List<Release>();
        }
        [Serializable] sealed class StallSample {
            public int actorId,row;
            public float fromX,toX,duration,age,requested,allowed,nextAge,rollStart,unrollStart;
            public bool skipsRetractWindow,skipsEmergeWindow;
        }
        [Serializable] sealed class HeldSample {
            public int id;
            public float time,x,y;
            public string phase;
            public bool beforeSelectedFall;
        }
        [Serializable] sealed class PoseSample {
            public string sourceId,key;
            public int actorId,row,fromX,toX;
            public float age,x,y,angle,motionSeconds,rollStart,unrollStart;
        }
        [Serializable] sealed class Scenario {
            public string name,definitionJson,definitionSHA256,terminalFingerprint,status;
            public int moves,turn;
            public BoardStep[] raw;
            public List<Phase> phases=new List<Phase>(),optimizedPhases=new List<Phase>();
            public List<Track> tracks=new List<Track>();
            public List<ParentClock> parentClocks=new List<ParentClock>();
            public List<Release> releases=new List<Release>();
            public List<Footprint> powerFootprints=new List<Footprint>();
            public List<FallWait> falls=new List<FallWait>();
            public List<StallSample> stalls=new List<StallSample>();
            public List<HeldSample> heldSamples=new List<HeldSample>();
            public List<PoseSample> poses=new List<PoseSample>();
            public bool detachedParity;
            public bool workerParity,turtleResourcesPrepared;
        }
        [Serializable] sealed class Report {
            public string status="RECORDING",error="",unity,definitionSHA256;
            public string scope="Actual native Unity BoardModel replay and BoardPlayback compilation. Timeline samples are analytical 60Hz samples of the compiled routes, not GPU/device frames. Parent-clock reference times identify rebasing differences, not authorization to overlap dependent actors.";
            public int checks;
            public List<string> files=new List<string>();
        }
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Output=>Environment.GetEnvironmentVariable("HOTR_LEVEL51_TIMING_OUTPUT")??
            Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/TimingBaseline");
        static Report report;
        static void Need(bool good,string detail){report.checks++;if(!good)throw new InvalidOperationException(detail);}
        static int RawIndex(BoardStep step,BoardStep[] raw) {
            for(int i=0;i<raw.Length;i++)
                if(ReferenceEquals(step,raw[i])||step.kind==raw[i].kind&&ReferenceEquals(step.before,raw[i].before)&&ReferenceEquals(step.after,raw[i].after))
                    return i;
            return -1;
        }
        static void Tracks(Scenario output,BoardStep step,float start,float lead,int phase,BoardStep[] raw,LevelData level) {
            if(step.powerPlan!=null||step.turtleRoll!=null)
                output.tracks.Add(new Track{rawIndex=RawIndex(step,raw),phase=phase,kind=step.kind,globalStart=start,leadIn=lead,
                    triggerTime=step.triggerTime,triggerOriginId=step.triggerOriginId,powerKind=step.powerPlan?.kind??-1,
                    sourceIds=step.removed.Where(r=>r.cause=="source").Select(r=>r.piece.id).ToArray(),turtleRoll=step.turtleRoll});
            if(step.powerPlan!=null){
                // Reconstruct only the immutable input snapshot for the existing
                // contact enumerator; never run a second activation or retarget it.
                var view=new BoardModel(level);view.Pieces.Clear();
                foreach(var piece in step.before.pieces)view.Pieces.Add(view.Key(piece.x,piece.y),piece.Copy());
                var sources=step.removed.Where(r=>r.cause=="source").Select(r=>r.piece.id).ToArray();
                var origin=step.before.pieces.Single(p=>p.id==sources[0]);
                var partner=sources.Length>1?step.before.pieces.Single(p=>p.id==sources[1]):null;
                var input=new LiveBoardInput(view,origin,partner);
                foreach(var contact in LivePowerPlan.Contacts(step.powerPlan,input,"diagnostic"))
                    output.powerFootprints.Add(new Footprint{rawIndex=RawIndex(step,raw),phase=phase,x=contact.x,y=contact.y,
                        contact=start+Math.Max(0,contact.time-lead),emptyAtSnapshot=!step.before.pieces.Any(p=>p.x==contact.x&&p.y==contact.y)});
                foreach(var power in step.powerPlan.powers??new ReviewPower[0]){
                    float released=start+Math.Max(0,power.end-lead)+.025f;
                    output.releases.Add(new Release{id=-1,x=power.x,y=power.y,phase=phase,family="power",cause="carrier_reservation",contact=released,visibleRelease=released});
                }
            }
            if(step.playbackTracks!=null)foreach(var track in step.playbackTracks)
                Tracks(output,track.step,start+track.start,track.leadIn,phase,raw,level);
        }
        static List<Phase> Phases(IEnumerable<BoardStep> steps) {
            var result=new List<Phase>();float time=0;foreach(var step in steps){
                result.Add(new Phase{index=result.Count,start=time,duration=step.duration,kind=step.kind,data=step});time+=step.duration;
            }return result;
        }
        static float Hold(Removed removal)=>(float)typeof(BoardPlayback).GetMethod("RemovalBodyHold",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{removal});
        static void Record(string name,LevelData level,BoardModel board,TurnResult turn) {
            var scenario=new Scenario{name=name,definitionJson=JsonUtility.ToJson(level),terminalFingerprint=CampaignReplayRules.Fingerprint(board),
                status=board.Status,moves=board.Moves,turn=board.Turn,raw=turn.steps.ToArray()};
            scenario.definitionSHA256=ProfileJson.Hash(scenario.definitionJson);
            scenario.phases=Phases(BoardPlayback.Build(turn.steps,level,false,false));
            scenario.optimizedPhases=Phases(BoardPlayback.Build(turn.steps,level));
            var detached=BoardPlayback.BuildDetached(turn.steps,PlaybackPreparationJob79.CaptureGeometry(level),false);
            scenario.detachedParity=Signature(detached)==Signature(scenario.optimizedPhases.Select(phase=>phase.data));
            Need(scenario.detachedParity,"Active detached geometry/compilation must match direct compilation.");
            var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            Need(ui&&ui.boards,"Current live resource metadata is required.");
            var resourceContext=new CommandResourcePreparation(ui.boards);
            var directQueue=scenario.optimizedPhases.Select(phase=>phase.data).ToList();
            var directResources=resourceContext.Build(directQueue);
            string[] turtlePaths={"HOTR_Turtle51/Turtle_Idle","HOTR_Turtle51/Turtle_Retracting","HOTR_Turtle51/Turtle_Shell"};
            scenario.turtleResourcesPrepared=turtlePaths.All(path=>directResources.All.Contains(path));
            Need(scenario.turtleResourcesPrepared,"The live resource plan must include idle/retract/shell without relying on warm textures.");
            if(PlaybackPreparationJob79.TryCreatePureSwapPrefix(scenario.raw,out var prefix)){
                using(var job=new PlaybackPreparationJob79(scenario.raw,PlaybackPreparationJob79.CaptureGeometry(level),prefix,resourceContext,false,report.checks)){
                    job.Start();var watch=System.Diagnostics.Stopwatch.StartNew();
                    while(!job.IsCompleted&&watch.Elapsed.TotalSeconds<20)System.Threading.Thread.Sleep(1);
                    Need(job.IsCompleted,"Actual background preparation did not complete.");
                    bool taken=job.TryTake(out var answer,out var failure);Need(taken&&answer!=null,"Actual background result could not be taken.");
                    if(failure!=null)throw failure;
                    scenario.workerParity=Signature(answer.Queue)==Signature(directQueue)&&answer.Resources.All.SetEquals(directResources.All);
                    Need(scenario.workerParity&&answer.Timing.CallerThreadId!=answer.Timing.WorkerThreadId,"Actual worker queue, clock and resource plan diverged from direct compilation.");
                }
            }
            var poseMethod=typeof(BoardPresentation).GetMethod("TurtlePose51",BindingFlags.Instance|BindingFlags.NonPublic);
            var poseView=new BoardPresentation{TurtleRoll51=true,columns=level.columns,rows=level.rows};
            foreach(var step in scenario.raw.Where(step=>step.turtleRoll!=null)){
                var roll=step.turtleRoll;var actor=step.before.pieces.Single(piece=>piece.id==roll.actorId);
                var motion=step.motion.Single(move=>move.id==roll.actorId);
                for(float age=0;age<Math.Min(step.duration,roll.unrollStart+.18f);age+=1f/120){
                    var body=new DrawSprite{x=actor.x,y=actor.y,sx=1,sy=1,alpha=1};
                    poseMethod.Invoke(poseView,new object[]{body,actor,step,age});
                    scenario.poses.Add(new PoseSample{sourceId=roll.sourceId,actorId=roll.actorId,row=roll.row,fromX=roll.fromX,toX=roll.toX,
                        age=age,x=body.x,y=body.y,angle=body.angle,key=body.key,motionSeconds=motion.seconds,rollStart=roll.rollStart,unrollStart=roll.unrollStart});
                }
            }
            foreach(var phase in scenario.phases) {
                Tracks(scenario,phase.data,phase.start,0,phase.index,scenario.raw,level);
                foreach(var removed in phase.data.removed)
                    scenario.releases.Add(new Release{id=removed.piece.id,x=removed.piece.x,y=removed.piece.y,
                        family=removed.piece.family,cause=removed.cause,phase=phase.index,
                        contact=phase.start+removed.time,visibleRelease=phase.start+removed.time+Hold(removed)});
                foreach(var track in scenario.tracks.Where(track=>track.phase==phase.index&&track.turtleRoll!=null)) {
                    var rollStep=scenario.raw[track.rawIndex];var roll=track.turtleRoll;
                    float offset=track.globalStart-phase.start,bodyEnd=Math.Min(rollStep.duration,roll.unrollStart+.18f);
                    foreach(float localAge in new[]{0f,Math.Max(0,roll.unrollStart-.01f)})
                    foreach(float requested in new[]{1f/60,1f/30,.18f,.4f}) {
                        float age=offset+localAge,allowed=BoardPlayback.VisibleAdvance(phase.data,requested,age);
                        scenario.stalls.Add(new StallSample{actorId=roll.actorId,row=roll.row,fromX=roll.fromX,toX=roll.toX,
                            duration=rollStep.duration,age=age,requested=requested,allowed=allowed,nextAge=age+allowed,
                            rollStart=offset+roll.rollStart,unrollStart=offset+roll.unrollStart,
                            skipsRetractWindow=age<offset+roll.rollStart*.22f&&age+allowed>=offset+roll.rollStart*.72f,
                            skipsEmergeWindow=age<offset+roll.unrollStart+(.28f*(bodyEnd-roll.unrollStart))&&
                                age+allowed>=offset+roll.unrollStart+(.78f*(bodyEnd-roll.unrollStart))});
                    }
                }
            }
            foreach(var child in scenario.tracks.Where(t=>t.powerKind>=0&&t.triggerOriginId!=0)) {
                var parent=scenario.tracks.Where(t=>t.powerKind>=0&&t.rawIndex<child.rawIndex&&t.sourceIds.Contains(child.triggerOriginId)).LastOrDefault();
                if(parent==null)continue;
                float reference=parent.globalStart+Math.Max(0,child.triggerTime-parent.triggerTime-parent.leadIn);
                bool roll=scenario.raw.Skip(parent.rawIndex+1).Take(child.rawIndex-parent.rawIndex-1).Any(s=>s.turtleRoll!=null);
                scenario.parentClocks.Add(new ParentClock{rawIndex=child.rawIndex,parentRawIndex=parent.rawIndex,phase=child.phase,parentPhase=parent.phase,
                    childModelTrigger=child.triggerTime,actualGlobalStart=child.globalStart,parentClockReferenceStart=reference,
                    serialExcess=child.globalStart-reference,separatedByRoll=roll});
            }
            foreach(var phase in scenario.phases.Where(phase=>phase.kind=="gravity"||phase.kind=="powerFall"))foreach(var motion in phase.data.motion.Where(m=>!m.spawned&&m.toY<m.fromY&&m.fromX==m.toX)) {
                var piece=phase.data.before.pieces.Concat(phase.data.after.pieces).FirstOrDefault(p=>p.id==motion.id);
                if(piece==null||!piece.FallsIn(level))continue;
                var wait=new FallWait{id=motion.id,phase=phase.index,family=piece.family,fromX=motion.fromX,fromY=motion.fromY,
                    toX=motion.toX,toY=motion.toY,start=phase.start+motion.delay,end=phase.start+motion.delay+motion.seconds,
                    lastPathRemoval=-1,lastPathVisibleRelease=-1};
                wait.pathReleases=scenario.releases.Where(r=>r.x==(int)motion.fromX&&r.y>=motion.toY&&r.y<motion.fromY&&r.contact<=wait.start+.0001f).ToList();
                if(wait.pathReleases.Count>0){
                    wait.lastPathRemoval=wait.pathReleases.Max(r=>r.contact);wait.lastPathVisibleRelease=wait.pathReleases.Max(r=>r.visibleRelease);
                    wait.waitAfterRemoval=wait.start-wait.lastPathRemoval;wait.waitAfterVisibleRelease=wait.start-wait.lastPathVisibleRelease;
                }
                var footprints=scenario.powerFootprints.Where(contact=>contact.x==(int)motion.fromX&&contact.y>=motion.toY&&contact.y<motion.fromY).ToArray();
                wait.lastPathFootprint=footprints.Length==0?-1:footprints.Max(contact=>contact.contact);
                wait.waitAfterLastFootprint=wait.lastPathFootprint<0?0:wait.start-wait.lastPathFootprint;
                scenario.falls.Add(wait);
            }
            var held=scenario.falls.Where(f=>f.pathReleases.Count>0&&f.family=="gem").OrderByDescending(f=>f.waitAfterVisibleRelease).FirstOrDefault();
            if(held!=null)for(float time=Math.Max(0,held.lastPathVisibleRelease);time<held.end;time+=1f/60) {
                var phase=scenario.phases.Last(p=>p.start<=time);
                var body=phase.data.before.pieces.FirstOrDefault(p=>p.id==held.id);
                if(body==null)continue;
                float x=body.x,y=body.y;var move=phase.data.motion.FirstOrDefault(m=>m.id==held.id);
                if(move!=null&&(phase.kind=="gravity"||phase.kind=="powerFall"))TileFall.Position(move,time-phase.start,out x,out y);
                scenario.heldSamples.Add(new HeldSample{id=held.id,time=time,x=x,y=y,phase=phase.kind,beforeSelectedFall=time<held.start});
            }
            string fingerprint=CampaignReplayRules.Fingerprint(board);board.Validate();
            Need(fingerprint==scenario.terminalFingerprint,"Read-only timeline compilation changed model state.");
            if(Environment.GetEnvironmentVariable("HOTR_LEVEL51_TIMING_EXPECT_FIXED")=="1")CheckFixed(scenario);
            string file=name+".json";File.WriteAllText(Path.Combine(Output,file),JsonUtility.ToJson(scenario,true));report.files.Add(file);
        }
        static void CheckFixed(Scenario scenario){
            Need(scenario.stalls.Count>0&&!scenario.stalls.Any(sample=>sample.skipsRetractWindow||sample.skipsEmergeWindow),"Nested composite stall probe skipped a critical Turtle window.");
            Need(scenario.parentClocks.All(clock=>!clock.separatedByRoll||clock.phase==clock.parentPhase),"A roll split a child from its parent's causal clock.");
            var routeCells=typeof(BoardPlayback).GetMethod("RouteCells",BindingFlags.Static|BindingFlags.NonPublic);
            foreach(var phase in scenario.phases.Where(phase=>phase.data.playbackTracks!=null&&phase.data.playbackTracks.Any(track=>track.step.turtleRoll!=null))){
                Need(phase.data.motion.GroupBy(move=>move.id).All(group=>group.Count()==1),"Composite contains duplicate motion owners.");
                var rolls=scenario.tracks.Where(track=>track.phase==phase.index&&track.turtleRoll!=null).OrderBy(track=>track.globalStart).ToArray();
                foreach(var group in rolls.GroupBy(track=>track.turtleRoll.actorId)){
                    float ready=0;
                    foreach(var track in group){
                        Need(track.globalStart+.0001f>=ready,"Same actor body windows overlap.");
                        ready=track.globalStart+Math.Min(scenario.raw[track.rawIndex].duration,track.turtleRoll.unrollStart+.18f);
                    }
                    foreach(var move in phase.data.motion.Where(move=>move.id==group.Key)){
                        Need(move.toY<move.fromY,"Horizontal roll motion must remain only in its raw track.");
                        Need(phase.start+move.delay+.0001f>=ready,"Actor starts falling before its final body roll ends.");
                    }
                }
                foreach(var move in phase.data.motion){
                    float start=phase.start+move.delay;
                    var cells=((IEnumerable<(long key,float distance)>)routeCells.Invoke(null,new object[]{move})).Select(cell=>cell.key).ToHashSet();
                    if(move.fromX!=move.toX)cells.Add(((long)(int)move.fromX<<32)|(uint)(int)move.toY);
                    foreach(var contact in scenario.powerFootprints.Where(contact=>contact.phase==phase.index&&cells.Contains(((long)contact.x<<32)|(uint)contact.y)))
                        Need(start+.0001f>=contact.contact+.04f,"Fall/refill begins before the last damaging contact on its actual route.");
                }
            }
            if(scenario.name=="AuthoredAction4"||scenario.name=="AuthoredAction7"){
                bool overlaps=false;
                foreach(var phase in scenario.phases){
                    float last=scenario.powerFootprints.Where(contact=>contact.phase==phase.index).Select(contact=>contact.contact).DefaultIfEmpty(-1).Max();
                    if(last<0)continue;
                    overlaps|=phase.data.motion.Any(move=>move.toY<move.fromY&&phase.start+move.delay<last-.01f);
                }
                Need(overlaps,"Independent local fall/refill still waits for the entire power batch.");
            }
        }
        public static void Run() {
            report=new Report{unity=Application.unityVersion};int exit=1;Directory.CreateDirectory(Output);
            try {
                Need(Application.unityVersion=="2022.3.62f3","Pinned canonical Unity2022 required for this baseline.");
                string text=File.ReadAllText(Path.Combine(Root,"Verification/Campaign/Chapter2Draft/C02_L051.json"));
                report.definitionSHA256=ProfileJson.Hash(text);var level=JsonUtility.FromJson<LevelData>(text);
                Need(level.globalLevel==51&&level.turtleRollVersion==1,"Current reviewed Level51 required.");
                var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/Native/CurrentReplays.json")));
                var route=routes.runs.Single(r=>r.level==51&&r.seed==51023);
                Need(route.actions.Length==8,"Use the current eight-command route as the diagnostic baseline.");
                var board=new BoardModel(level,51023);
                for(int index=0;index<route.actions.Length;index++){
                    Need(CampaignReplayRules.Apply(board,route.actions[index],out var turn,out string error),error);
                    if(index==4||index==5||index==7)Record("AuthoredAction"+index,level,board,turn);
                }
                var bundle=JsonUtility.FromJson<ComponentSet>(File.ReadAllText(Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle/Final/ComponentScenarios.json")));
                var component=bundle.cases.Single(c=>c.name=="Row4_Right_power");
                var synthetic=JsonUtility.FromJson<LevelData>(component.definitionJson);
                synthetic.initialPowerUps=synthetic.initialPowerUps.Append(new OpeningPowerCell{x=1,y=4,kind=4}).ToArray();
                synthetic.initialTiles=synthetic.initialTiles.Where(tile=>tile.x!=1||tile.y!=4).ToArray();
                var chain=new BoardModel(synthetic,(uint)synthetic.tileSeed);var result=chain.Tap(0,4);
                Need(result.accepted&&result.steps.Count(s=>s.kind=="power")>=2&&result.steps.Any(s=>s.turtleRoll!=null),"Direct-hit synthetic child-power chain missing.");
                Record("SyntheticDirectRocketChain",synthetic,chain,result);
                report.status="RECORDED_LEVEL51_NATIVE_POWER_TIMELINES";exit=0;Debug.Log(report.status);
            }catch(Exception error){report.status="FAIL_LEVEL51_POWER_TIMELINE_AUDIT";report.error=error.ToString();Debug.LogException(error);}
            finally{File.WriteAllText(Path.Combine(Output,"Report.json"),JsonUtility.ToJson(report,true));}
            EditorApplication.Exit(exit);
        }
        static string Signature(IEnumerable<BoardStep> steps){
            var text=new System.Text.StringBuilder();
            void Add(BoardStep step){
                text.Append(JsonUtility.ToJson(step));
                if(step.playbackTracks!=null)foreach(var track in step.playbackTracks){
                    text.Append(track.start.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
                    text.Append(track.leadIn.ToString("R",System.Globalization.CultureInfo.InvariantCulture));Add(track.step);
                }
            }
            foreach(var step in steps)Add(step);return ProfileJson.Hash(text.ToString());
        }
    }
}
#endif
