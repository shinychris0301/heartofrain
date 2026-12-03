#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;
namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoLevel56Verification {
        [Serializable] public sealed class MotionLeg56 {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] public sealed class MotionWitness56 {
            public string family,clockConvention="whole_turn",upperEntryBeforeFamily;
            public int actionIndex,rawStepIndex,id,color,power,hpBefore,hpAfter,phaseIndex,highestActive,upperEntryBeforeOwnerId;
            public float fromX,fromY,toX,toY,phasePrefix,ownerTrackStart,motionLead,motionHoldAt,motionHoldFor,motionStart,motionEnd,actualCompiledSpawnTop;
            public bool spawned,compiledSpawned,clipSpawn,crossesMaskGap;
            public List<MotionLeg56> compiledLegs=new List<MotionLeg56>();
        }
        [Serializable] public sealed class MotionCase56 {
            public string name,motionSelection="bounded_native_selected";public int seed;public bool component;public CampaignReplay route;
            public List<MotionWitness56> motionExpectations=new List<MotionWitness56>(),birthExpectations=new List<MotionWitness56>();
        }
        [Serializable] public sealed class MotionPacket56 {
            public int version=1,level=56;public string definitionSHA256,sourceManifestSHA256,coverageSHA256,componentScenariosSHA256,stageCoverageSHA256,currentReplaysSHA256;
            public string scope="Bounded exact raw/compiled same-ID gravity witnesses: at most one existing gem, one existing power and one actual top-entry birth per declared case. Explicit empty arrays are genuine zero obligations. Existing means present in that raw gravity step.before, not necessarily at turn start. Birth clipping metadata is observed compiler output, not an asserted visible-body proof.";
            public List<MotionCase56> cases=new List<MotionCase56>();
        }
        [Serializable] sealed class MotionReport56 {
            public string status="RUNNING",error="",unity,sourceManifestSHA256,definitionSHA256,packetSHA256;
            public string scope="Actual canonical native replay/CP-RNG/unique compiled-owner qualification of bounded real gem/power motions and top births only. No GPU/camera, actual GameplayScreen, Android or owner acceptance claim.";
            public int checks,cases,actions,existingGemCandidates,existingPowerCandidates,birthCandidates,selectedGems,selectedPowers,selectedBirths;
            public List<string> explicitZeroChannels=new List<string>();
        }
        sealed class MotionTrack56 {public BoardStep step;public float start,lead,holdAt,holdFor;}
        sealed class MotionOwner56 {public MotionTrack56 track;public int phase;public float prefix;public Motion motion;public List<FallLeg> legs;}
        sealed class SelectedMotion56 {public MotionWitness56 witness;public float score;}
        static MotionReport56 motionReport56;
        static void MotionNeed56(bool ok,string why){motionReport56.checks++;if(!ok)throw new InvalidOperationException(why);}
        static IEnumerable<MotionTrack56> MotionTracks56(BoardStep s,float start=0,float lead=0,float holdAt=0,float holdFor=0){
            yield return new MotionTrack56{step=s,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var t in s.playbackTracks??new List<PlaybackTrack>())foreach(var child in MotionTracks56(t.step,start+BoardPlayback.ClockTime(t.start,lead,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return child;
        }
        static void BindMotion56(MotionWitness56 w,IList<BoardStep> queue){
            var found=new List<MotionOwner56>();float prefix=0;
            for(int phase=0;phase<queue.Count;phase++){
                foreach(var track in MotionTracks56(queue[phase]))foreach(var motion in track.step.motion.Where(m=>m.id==w.id)){
                    // A body born in an earlier raw gravity step can already be
                    // an existing body in this step while its joined owner remains spawned.
                    if(w.spawned&&!motion.spawned)continue;
                    var legs=motion.path??new List<FallLeg>{new FallLeg{fromX=motion.fromX,fromY=motion.fromY,toX=motion.toX,toY=motion.toY,delay=motion.delay,seconds=motion.seconds}};
                    for(int first=0;first<legs.Count;first++)if(legs[first].fromX==w.fromX&&legs[first].fromY==w.fromY)
                        for(int last=first;last<legs.Count;last++){
                            if(last>first&&(legs[last-1].toX!=legs[last].fromX||legs[last-1].toY!=legs[last].fromY))break;
                            if(legs[last].toX!=w.toX||legs[last].toY!=w.toY)continue;
                            found.Add(new MotionOwner56{track=track,phase=phase,prefix=prefix,motion=motion,legs=legs.GetRange(first,last-first+1)});break;
                        }
                }prefix+=queue[phase].duration;
            }
            var owners=found.Where(o=>o.track.step.kind=="gravity").ToArray();if(owners.Length==0)owners=found.ToArray();
            MotionNeed56(owners.Length==1,"Selected raw motion requires one unique dated compiled owner: "+w.family+"/"+w.id+"/raw"+w.rawStepIndex);var owner=owners.Single();
            foreach(var leg in owner.legs){float begin=owner.prefix+owner.track.start+BoardPlayback.ClockTime(leg.delay,owner.track.lead,owner.track.holdAt,owner.track.holdFor),end=owner.prefix+owner.track.start+BoardPlayback.ClockTime(leg.delay+leg.seconds,owner.track.lead,owner.track.holdAt,owner.track.holdFor);MotionNeed56(end>begin,"Actual compiled travel interval must be positive.");w.compiledLegs.Add(new MotionLeg56{fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY,start=begin,end=end});}
            w.phaseIndex=owner.phase;w.phasePrefix=owner.prefix;w.ownerTrackStart=owner.prefix+owner.track.start;w.motionLead=owner.track.lead;w.motionHoldAt=owner.track.holdAt;w.motionHoldFor=owner.track.holdFor;w.motionStart=w.compiledLegs.First().start;w.motionEnd=w.compiledLegs.Last().end;w.compiledSpawned=owner.motion.spawned;w.clipSpawn=owner.motion.clipSpawn;w.actualCompiledSpawnTop=owner.motion.spawnTop;
        }
        static bool CrossesGap56(LevelData level,Motion move){if(move.fromX!=move.toX)return false;int x=(int)move.fromX,top=level.activeCells.Where(c=>c.x==x).Max(c=>c.y);for(int y=Math.Max(0,(int)move.toY);y<=Math.Min(top,(int)move.fromY);y++)if(!level.activeCells.Any(c=>c.x==x&&c.y==y))return true;return false;}
        static MotionWitness56 RawMotion56(LevelData level,BoardStep raw,Motion move,int action,int rawIndex,IList<BoardStep> queue){
            var before=raw.before.pieces.SingleOrDefault(p=>p.id==move.id);var after=raw.after.pieces.SingleOrDefault(p=>p.id==move.id);
            MotionNeed56(after!=null&&(after.family=="gem"||after.family=="power")&&after.x==move.toX&&after.y==move.toY,"Selected gravity destination/body identity differs.");
            MotionNeed56(move.spawned?before==null:before!=null&&before.family==after.family&&before.color==after.color&&before.power==after.power&&before.hp==after.hp&&before.x==move.fromX&&before.y==move.fromY,"Existing/body-birth origin must derive from the exact raw before snapshot.");
            var w=new MotionWitness56{family=after.family,actionIndex=action,rawStepIndex=rawIndex,id=move.id,color=after.color,power=after.power,hpBefore=before?.hp??0,hpAfter=after.hp,fromX=move.fromX,fromY=move.fromY,toX=move.toX,toY=move.toY,spawned=move.spawned,crossesMaskGap=CrossesGap56(level,move)};
            if(move.spawned){int x=(int)move.fromX,top=level.activeCells.Where(c=>c.x==x).Max(c=>c.y);var upper=raw.before.pieces.SingleOrDefault(p=>p.x==x&&p.y==top);w.highestActive=top;w.upperEntryBeforeOwnerId=upper?.id??0;w.upperEntryBeforeFamily=upper?.family??"";MotionNeed56(move.fromX==move.toX&&move.fromY>=top+1&&level.spawnPoints.Any(c=>c.x==x&&c.y==top)&&level.activeCells.Any(c=>c.x==move.toX&&c.y==move.toY),"Selected birth must use the actual declared highest-column entry and active destination.");}
            BindMotion56(w,queue);return w;
        }
        public static void RunMotion(){
            var output=Path.Combine(Review,"Native");Directory.CreateDirectory(output);motionReport56=new MotionReport56{unity=Application.unityVersion,definitionSHA256=Hash(Draft(56)),sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level056DeviceReview/SourceManifest.json"))};int exit=1;
            var packet=new MotionPacket56{definitionSHA256=motionReport56.definitionSHA256,sourceManifestSHA256=motionReport56.sourceManifestSHA256};
            try{
                MotionNeed56(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 required.");string coverage=Path.Combine(output,"Coverage.json"),components=Path.Combine(output,"ComponentScenarios.json"),stages=Path.Combine(output,"StageCoverage.json"),routes=Path.Combine(output,"CurrentReplays.json");
                var bindings=new Dictionary<string,string>{{coverage,Hash(coverage)},{components,Hash(components)},{stages,Hash(stages)},{routes,Hash(routes)}};packet.coverageSHA256=bindings[coverage];packet.componentScenariosSHA256=bindings[components];packet.stageCoverageSHA256=bindings[stages];packet.currentReplaysSHA256=bindings[routes];
                var cases=JsonUtility.FromJson<CurrentCases>(File.ReadAllText(coverage)).cases.Concat(JsonUtility.FromJson<CurrentCases>(File.ReadAllText(components)).cases).ToArray();MotionNeed56(cases.Select(c=>c.name).Distinct().Count()==cases.Length,"Unique complete native case declarations required.");
                foreach(var c in cases){
                    var level=JsonUtility.FromJson<LevelData>(c.component?c.definitionJson:File.ReadAllText(Draft(56)));MotionNeed56(level.globalLevel==56&&level.turtleRollVersion==0,"No Turtle opt-in is allowed for56 motion qualification.");if(c.component)MotionNeed56(TextHash(c.definitionJson)==c.definitionSHA256&&TextHash(c.initialCheckpointJson)==c.initialCheckpointSHA256,"Exact component source/checkpoint strings required.");
                    var board=string.IsNullOrEmpty(c.initialCheckpointJson)?new BoardModel(level,(uint)c.seed):BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));var row=new MotionCase56{name=c.name,seed=c.seed,component=c.component,route=c.route};SelectedMotion56 gem=null,power=null,birth=null;
                    for(int action=0;action<c.route.actions.Length;action++){
                        string before=JsonUtility.ToJson(board.Checkpoint());board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(before));MotionNeed56(JsonUtility.ToJson(board.Checkpoint())==before&&CampaignReplayRules.Fingerprint(board)==c.route.actions[action].before,"Exact motion replay checkpoint/IDs/RNG/opening differs.");MotionNeed56(CampaignReplayRules.Apply(board,c.route.actions[action],out var turn,out string why),why);board.Validate();MotionNeed56(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].after,"Selected motion replay terminal differs.");string settled=JsonUtility.ToJson(board.Checkpoint());var queue=BoardPlayback.Build(turn.steps,level);MotionNeed56(JsonUtility.ToJson(board.Checkpoint())==settled&&queue.Count>0,"Motion compilation changed model/RNG.");
                        for(int rawIndex=0;rawIndex<turn.steps.Count;rawIndex++){var raw=turn.steps[rawIndex];if(raw.kind!="gravity")continue;foreach(var move in raw.motion.Where(m=>m.fromY>m.toY)){
                            var body=raw.after.pieces.SingleOrDefault(p=>p.id==move.id);if(body==null||body.family!="gem"&&body.family!="power")continue;bool gap=CrossesGap56(level,move);float distance=TileFall.Distance(move),score=(gap?100:0)+Math.Min(20,distance);
                            if(move.spawned){motionReport56.birthCandidates++;int top=level.activeCells.Where(a=>a.x==move.fromX).Max(a=>a.y);bool free=!raw.before.pieces.Any(p=>p.x==move.fromX&&p.y==top);score+=(free?1000:0);if(birth==null||score>birth.score)birth=new SelectedMotion56{score=score,witness=RawMotion56(level,raw,move,action,rawIndex,queue)};}
                            else if(body.family=="gem"){motionReport56.existingGemCandidates++;if(gem==null||score>gem.score)gem=new SelectedMotion56{score=score,witness=RawMotion56(level,raw,move,action,rawIndex,queue)};}
                            else{motionReport56.existingPowerCandidates++;if(power==null||score>power.score)power=new SelectedMotion56{score=score,witness=RawMotion56(level,raw,move,action,rawIndex,queue)};}
                        }}motionReport56.actions++;
                    }
                    MotionNeed56(board.Status==c.route.expectedStatus,"Motion case terminal status differs.");if(gem!=null){row.motionExpectations.Add(gem.witness);motionReport56.selectedGems++;}else motionReport56.explicitZeroChannels.Add(c.name+"/existing_gem");if(power!=null){row.motionExpectations.Add(power.witness);motionReport56.selectedPowers++;}else motionReport56.explicitZeroChannels.Add(c.name+"/existing_power");if(birth!=null){row.birthExpectations.Add(birth.witness);motionReport56.selectedBirths++;}else motionReport56.explicitZeroChannels.Add(c.name+"/top_birth");packet.cases.Add(row);motionReport56.cases++;
                }
                MotionNeed56(packet.cases.Count==cases.Length&&packet.cases.All(c=>c.motionExpectations.Count<=2&&c.birthExpectations.Count<=1),"Bounded selected channels must preserve every case identity and explicit zeros.");foreach(var p in bindings)MotionNeed56(Hash(p.Key)==p.Value,"Original native packet changed during motion qualification.");
                File.WriteAllText(Path.Combine(output,"MotionCoverage.json"),JsonUtility.ToJson(packet,true));motionReport56.packetSHA256=Hash(Path.Combine(output,"MotionCoverage.json"));motionReport56.status="PASS_LEVEL56_BOUNDED_DATED_MOTION_SOURCES";exit=0;
            }catch(Exception error){motionReport56.status="FAIL_LEVEL56_BOUNDED_DATED_MOTION_SOURCES";motionReport56.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"MotionVerification.json"),JsonUtility.ToJson(motionReport56,true));Debug.Log(motionReport56.status+" checks="+motionReport56.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
