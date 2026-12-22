#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification {
    public static class Level51DoubleRocketOrderingVerification {
        [Serializable] sealed class Result {
            public string name,scope,fingerprint,status;
            public int yellowId,initialDropId,checks;
            public bool yellowHitByChild,yellowSurvived,initialDropRemoved;
            public bool checkpointExact,queuedSourcePinned,intermediateGravity;
            public bool playbackExact,workerExact;
            public List<CompiledPhase> compiled=new List<CompiledPhase>();
            public BoardStep[] steps;
        }
        [Serializable] sealed class CompiledTrack {public float start,leadIn;public BoardStep data;}
        [Serializable] sealed class CompiledPhase {public float start;public BoardStep data;public List<CompiledTrack> tracks=new List<CompiledTrack>();}
        [Serializable] sealed class ChronologyExpectation {
            public int actionIndex,movingId,color,firstOriginId,secondOriginId,firstClearPieceId,fromX,fromY,toX,toY,fallRawStepIndex,hitRawStepIndex;
            public string firstSourceId,secondSourceId;
            public float firstContactTime,secondContactTime,firstHitGlobal,fallStart,fallEnd,secondHitGlobal;
        }
        [Serializable] sealed class ChronologyCase {
            public string name="Chronology_TwoHorizontalRockets",caseType="chronology",definitionJson,definitionSHA256;
            public bool component=true;
            public CampaignReplay route;
            public ChronologyExpectation[] chronologyExpectations;
        }
        [Serializable] sealed class ChronologyBundle {
            public int version=1,level=51;
            public string definitionSHA256;
            public ChronologyCase[] cases;
        }
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",unity;
            public string reference="ReferencePowerTiming51/TwoHorizontalRockets/DoubleRocketFallingRehit.json";
            public List<Result> results=new List<Result>();
        }
        static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static ChronologyCase chronologyCase;
        static object Call(BoardModel model,string name,params object[] args)=>typeof(BoardModel).GetMethod(name,Flags).Invoke(model,args);
        static void Need(Result result,bool good,string why){result.checks++;if(!good)throw new InvalidOperationException(why);}
        static LevelData Definition(bool enabled) {
            var cells=Enumerable.Range(0,81).Select(k=>new Cell(k%9,k/9)).ToArray();
            var obstacles=new[]{new ObstacleCell{x=0,y=7,family="millcart",hp=1},
                new ObstacleCell{x=0,y=6,family="crate",hp=2},new ObstacleCell{x=8,y=3,family="crate",hp=2}};
            var powers=new[]{new OpeningPowerCell{x=7,y=4,kind=4},new OpeningPowerCell{x=2,y=4,kind=4}};
            int[] colors={1,2,4,5};
            return new LevelData{id="C02_L051",globalLevel=51,columns=9,rows=9,tileSeed=51023,movesProposal=23,
                tilePaletteVersion=1,chapterTwoReferenceVersion=1,turtleRollVersion=enabled?1:0,millCartCrateSweep=true,millCartSweepVersion=1,
                anchoredCrates=true,activeColors=colors,activeCells=cells,spawnPoints=Array.Empty<Cell>(),
                initialPowerUps=powers,obstacles=obstacles,mossRegrowth=new GrowthRule{enabled=false},
                goals=new[]{new Goal{family="millcart",count=1},new Goal{family="crate",count=2}},
                initialTiles=cells.Where(c=>!obstacles.Any(o=>o.x==c.x&&o.y==c.y)&&!powers.Any(p=>p.x==c.x&&p.y==c.y))
                    .Select(c=>new GemCell{x=c.x,y=c.y,color=c.x==8&&c.y==5?4:c.x==8&&c.y==4?5:colors[(c.x+2*c.y)%4]}).ToArray()};
        }
        static Result Record(string name,bool prototype,bool enabled,bool pinned=false,bool swapped=false,bool playback=false) {
            var definition=Definition(enabled);
            if(pinned){
                definition.initialPowerUps=new[]{new OpeningPowerCell{x=2,y=7,kind=5},new OpeningPowerCell{x=2,y=4,kind=4}};
                definition.initialTiles=definition.initialTiles.Where(c=>!(c.x==2&&c.y==7)).Concat(new[]{new GemCell{x=7,y=4,color=1}}).ToArray();
            }
            if(swapped){
                definition.initialPowerUps[0].x=6;
                definition.initialTiles=definition.initialTiles.Where(c=>c.x!=6||c.y!=4).Append(new GemCell{x=7,y=4,color=1}).ToArray();
            }
            var board=new BoardModel(definition);int yellow=board.At(8,5).id,drop=board.At(8,4).id;
            int child=board.At(2,4).id;
            string opening=CampaignReplayRules.Fingerprint(board);
            TurnResult turn;
            if(!prototype)turn=swapped?board.Swap(6,4,7,4):board.Tap(pinned?2:7,pinned?7:4);
            else {
                // A verification-only hypothesis: finish one activation, compact,
                // then resolve its queued child against the actual moved pieces.
                // This is not the live scheduler and is labelled accordingly.
                turn=new TurnResult();Call(board,"BeginTurn",turn);
                var pending=(Queue<Activation>)typeof(BoardModel).GetField("pending",Flags).GetValue(board);
                var dirty=new HashSet<int>();
                Call(board,"ResolveActivation",new Activation{kind=4,originId=board.At(7,4).id},turn,dirty);
                dirty.UnionWith((HashSet<int>)Call(board,"Gravity",turn));
                while(pending.Count>0){Call(board,"ResolveActivation",pending.Dequeue(),turn,dirty);dirty.UnionWith((HashSet<int>)Call(board,"Gravity",turn));}
                Call(board,"Settle",turn,dirty,true);
            }
            var result=new Result{name=name,scope=prototype?"Native Unity fixture-only private API hypothesis; not live scheduler behavior.":"Native Unity live BoardModel.Tap; reference-shaped component, not authored level.",
                fingerprint=CampaignReplayRules.Fingerprint(board),status=board.Status,yellowId=yellow,initialDropId=drop,steps=turn.steps.ToArray()};
            result.yellowHitByChild=turn.steps.Where(s=>s.kind=="power"&&s.triggerOriginId!=0).Any(s=>s.removed.Any(r=>r.piece.id==yellow&&r.cause=="power"));
            result.yellowSurvived=board.Pieces.Values.Any(p=>p.id==yellow);result.initialDropRemoved=!board.Pieces.Values.Any(p=>p.id==drop);
            var powers=turn.steps.Where(s=>s.kind=="power").ToArray();
            int first=turn.steps.IndexOf(powers[0]),second=turn.steps.IndexOf(powers[1]);
            result.intermediateGravity=turn.steps.Skip(first+1).Take(second-first-1).Any(s=>s.kind=="gravity");
            var launch=powers[1].before.pieces.Single(p=>p.id==child);
            result.queuedSourcePinned=launch.x==2&&launch.y==4;
            result.checkpointExact=CampaignReplayRules.Fingerprint(BoardModel.FromCheckpoint(definition,board.Checkpoint()))==result.fingerprint;
            if(!turn.accepted||!result.initialDropRemoved||turn.steps.Count(s=>s.kind=="power")!=2)throw new InvalidOperationException("Two-Rocket component did not resolve the two real activations.");
            if(!result.checkpointExact||!result.queuedSourcePinned)throw new InvalidOperationException("Queued launch location or settled checkpoint was not preserved.");
            result.checks=5;
            if(playback)CheckPlayback(result,board,definition,turn,pinned,swapped,opening);
            return result;
        }
        static string Signature(IEnumerable<BoardStep> steps){
            var text=new System.Text.StringBuilder();
            void Add(BoardStep step){text.Append(JsonUtility.ToJson(step));if(step.playbackTracks!=null)foreach(var track in step.playbackTracks){
                text.Append(track.start.ToString("R",System.Globalization.CultureInfo.InvariantCulture));text.Append(track.leadIn.ToString("R",System.Globalization.CultureInfo.InvariantCulture));Add(track.step);
            }}foreach(var step in steps)Add(step);return ProfileJson.Hash(text.ToString());
        }
        static void CheckPlayback(Result result,BoardModel board,LevelData definition,TurnResult turn,bool pinned,bool swapped,string opening){
            var compiled=BoardPlayback.Build(turn.steps,definition,false,false);float cursor=0;
            foreach(var phase in compiled){
                var view=new CompiledPhase{start=cursor,data=phase};
                if(phase.playbackTracks!=null)foreach(var track in phase.playbackTracks)view.tracks.Add(new CompiledTrack{start=track.start,leadIn=track.leadIn,data=track.step});
                result.compiled.Add(view);cursor+=phase.duration;
                Need(result,phase.motion.GroupBy(move=>move.id).All(group=>group.Count()==1),"One top motion route must own each ordinary piece ID.");
            }
            Need(result,Signature(compiled)==Signature(BoardPlayback.BuildDetached(turn.steps,PlaybackPreparationJob79.CaptureGeometry(definition),false,false,false)),"Direct and detached active geometry compiler must agree.");
            Need(result,CampaignReplayRules.Fingerprint(board)==result.fingerprint,"Playback compilation must not change the settled model.");
            if(pinned){result.playbackExact=true;return;}
            var primary=compiled.Single(phase=>phase.playbackTracks!=null&&phase.playbackTracks.Count(track=>track.step.powerPlan!=null)==2);
            var powers=primary.playbackTracks.Where(track=>track.step.powerPlan!=null).ToArray();
            var child=powers[1];var first=powers[0];
            var hit=child.step.removed.Single(removal=>removal.piece.id==result.yellowId);
            var initial=first.step.removed.SingleOrDefault(removal=>removal.piece.id==result.initialDropId);
            var falls=primary.playbackTracks.Where(track=>track.step.kind=="gravity").ToArray();
            Need(result,falls.Length>=2&&falls.All(track=>track.start==0&&track.leadIn==0),"Intermediate and later gravity need globally dated child tracks.");
            var yellow=primary.motion.Single(move=>move.id==result.yellowId);
            float childHit=child.start+Math.Max(0,hit.time-child.leadIn);
            float arrival=yellow.delay+yellow.seconds;
            Need(result,yellow.toX==8&&yellow.toY==4&&arrival<=childHit+.0001f,"The actual yellow survivor must arrive in the child lane before the child hits it.");
            TileFall.Position(yellow,childHit,out float x,out float y);
            Need(result,Math.Abs(x-8)<.0001f&&Math.Abs(y-4)<.0001f,"The rendered yellow route must occupy the later contact cell.");
            if(!pinned){
                float firstHit=first.start+Math.Max(0,initial.time-first.leadIn);
                Need(result,yellow.delay>=firstHit+.035f-.0001f,"The survivor must wait for the original blue tile's clearing contact.");
                Need(result,yellow.delay<childHit-.05f,"The survivor may fall before the later Rocket contact; future rays must not reserve it away.");
                int nextBlue=first.step.before.pieces.Single(piece=>piece.x==8&&piece.y==6).id;
                var following=primary.motion.Single(move=>move.id==nextBlue);
                Need(result,following.path!=null&&following.path.Count>=2,"The next original body must retain its two separate fall legs.");
                Need(result,following.path[1].delay>=childHit+.035f-.0001f,"The next blue body must wait until the yellow is hit and vacates.");
                TileFall.Position(following,childHit-.001f,out x,out y);
                Need(result,y>=5-.0001f,"The next body must remain above the occupied yellow cell until the later strike.");
                if(!swapped){
                    int parentId=first.step.removed.Single(removal=>removal.cause=="source").piece.id;
                    int childId=child.step.removed.Single(removal=>removal.cause=="source").piece.id;
                    var rawFall=turn.steps.FindIndex(step=>step.kind=="gravity"&&step.motion.Any(move=>move.id==result.yellowId));
                    var expectation=new ChronologyExpectation{actionIndex=0,movingId=result.yellowId,color=4,firstOriginId=parentId,secondOriginId=childId,firstClearPieceId=result.initialDropId,
                        fromX=8,fromY=5,toX=8,toY=4,fallRawStepIndex=rawFall,hitRawStepIndex=turn.steps.IndexOf(child.step),
                        firstSourceId=first.step.powerActivationId,secondSourceId=child.step.powerActivationId,
                        firstContactTime=initial.time,secondContactTime=hit.time,firstHitGlobal=firstHit,fallStart=yellow.delay,fallEnd=arrival,secondHitGlobal=childHit};
                    string json=JsonUtility.ToJson(definition);
                    Need(result,!string.IsNullOrEmpty(expectation.firstSourceId)&&!string.IsNullOrEmpty(expectation.secondSourceId)&&expectation.firstSourceId!=expectation.secondSourceId,
                        "Two gem-only activations need their distinct engine-owned identities.");
                    chronologyCase=new ChronologyCase{definitionJson=json,definitionSHA256=ProfileJson.Hash(json),chronologyExpectations=new[]{expectation},
                        route=new CampaignReplay{level=51,seed=definition.tileSeed,budget=23,expectedStatus=board.Status,actions=new[]{new ReplayMove{kind="tap",ax=7,ay=4,before=opening,after=result.fingerprint}}}};
                }
            }
            if(swapped){
                var raw=turn.steps.ToArray();Need(result,PlaybackPreparationJob79.TryCreatePureSwapPrefix(raw,out var prefix),"Real swap activation must use the active background path.");
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                var resources=new CommandResourcePreparation(ui.boards);
                var direct=BoardPlayback.Build(raw,definition);var needed=resources.Build(direct);
                using(var job=new PlaybackPreparationJob79(raw,PlaybackPreparationJob79.CaptureGeometry(definition),prefix,resources,false,51)){
                    job.Start();var timer=System.Diagnostics.Stopwatch.StartNew();while(!job.IsCompleted&&timer.Elapsed.TotalSeconds<20)System.Threading.Thread.Sleep(1);
                    Need(result,job.IsCompleted,"Background compilation timed out.");
                    Need(result,job.TryTake(out var answer,out var failure)&&answer!=null&&failure==null,"Background compilation failed.");
                    Need(result,Signature(answer.Queue)==Signature(direct)&&answer.Resources.All.SetEquals(needed.All)&&answer.Timing.WorkerThreadId!=answer.Timing.CallerThreadId,"Actual worker must preserve direct chronology/resources on its own thread.");
                    result.workerExact=true;
                }
            }
            result.playbackExact=true;
        }
        static Result CheckFrameGuard(){
            var result=new Result{name="DatedGravityFrameGuard",scope="Native Unity pure playback-clock assertions; no GPU/device-frame claim."};
            var early=new Motion{id=51,fromX=8,fromY=5,toX=8,toY=4,delay=.4f,seconds=.14f};
            var late=new Motion{id=52,fromX=8,fromY=5,toX=8,toY=4,delay=9,seconds=.14f};
            var composite=new BoardStep{kind="powerFall",duration=10,playbackTracks=new List<PlaybackTrack>{
                new PlaybackTrack{step=new BoardStep{kind="power",powerActivationId="clock_test"}},
                new PlaybackTrack{step=new BoardStep{kind="gravity",duration=.54f,motion=new List<Motion>{early}}},
                new PlaybackTrack{step=new BoardStep{kind="gravity",duration=9.14f,motion=new List<Motion>{late}}}},
                motion=new List<Motion>{new Motion{id=52,fromX=8,fromY=6,toX=8,toY=4,delay=.4f,seconds=8.74f}}};
            Need(result,Math.Abs(BoardPlayback.VisibleAdvance(composite,.4f,2)-.4f)<.00001f,"A stitched route's quiet inter-activation gap must not become slow motion.");
            foreach(float requested in new[]{.18f,.4f})foreach(var move in new[]{early,late}){
                float age=move.delay-.05f,advance=BoardPlayback.VisibleAdvance(composite,requested,age);
                Need(result,advance>0&&age+advance>move.delay&&age+advance<move.delay+move.seconds,"A late frame must render an intermediate local-fall pose.");
            }
            var roll=new BoardStep{kind="cartTravel",duration=.48f,turtleRoll=new TurtleRollActivation{actorId=1,row=4,fromX=0,toX=1,direction=1,rollStart=.18f,unrollStart=.3f}};
            composite.playbackTracks.Add(new PlaybackTrack{step=roll});
            Need(result,BoardPlayback.InputStableAt(composite)>=9.14f-.0001f,"Input must wait for child gravity even when the actor has no top motion.");
            var ordinary=new BoardStep{kind="powerFall",duration=10,motion=composite.motion};
            Need(result,BoardPlayback.VisibleAdvance(ordinary,.4f,2)<.4f,"Unversioned playback must retain its existing frame guard.");
            result.playbackExact=true;return result;
        }
        static Result CheckDeliveryBoundary(){
            var definition=Definition(true);
            definition.obstacles=new[]{new ObstacleCell{x=8,y=1,family="millcart",hp=1},new ObstacleCell{x=8,y=0,family="crate",hp=1}};
            definition.goals=new[]{new Goal{family="millcart",count=1},new Goal{family="crate",count=1}};
            definition.initialPowerUps=new[]{new OpeningPowerCell{x=7,y=0,kind=4},new OpeningPowerCell{x=2,y=0,kind=4}};
            int[] colors={1,2,4,5};
            definition.initialTiles=definition.activeCells.Where(c=>!definition.obstacles.Any(o=>o.x==c.x&&o.y==c.y)&&!definition.initialPowerUps.Any(p=>p.x==c.x&&p.y==c.y))
                .Select(c=>new GemCell{x=c.x,y=c.y,color=colors[(c.x+2*c.y)%4]}).ToArray();
            var board=new BoardModel(definition);int actor=board.At(8,1).id;
            var turn=board.Tap(7,0);
            var result=new Result{name="DeliveryBetweenParentAndChild",scope="Native Unity actual command on separate Level51 component; no device claim.",steps=turn.steps.ToArray(),
                fingerprint=CampaignReplayRules.Fingerprint(board),status=board.Status};
            var powers=turn.steps.Where(step=>step.powerPlan!=null).ToArray();
            int exit=turn.steps.FindIndex(step=>step.kind=="cartExit"),second=turn.steps.IndexOf(powers[1]);
            Need(result,turn.accepted&&powers.Length==2&&exit>0&&exit<second,"The model must deliver between the completed parent and the still-pending child.");
            Need(result,board.Goals["millcart"]==0&&turn.steps.Count(step=>step.kind=="cartExit")==1,"Intermediate delivery must collect once.");
            var compiled=BoardPlayback.Build(turn.steps,definition,false,false);
            var primary=compiled.Single(phase=>phase.playbackTracks!=null&&phase.playbackTracks.Count(track=>track.step.powerPlan!=null)==2);
            var parent=primary.playbackTracks.Single(track=>ReferenceEquals(track.step,powers[0]));
            var child=primary.playbackTracks.Single(track=>ReferenceEquals(track.step,powers[1]));
            var delivery=primary.playbackTracks.Single(track=>track.step.kind=="cartExit");
            var fall=primary.playbackTracks.Where(track=>track.step.kind=="gravity").SelectMany(track=>track.step.motion).Single(move=>move.id==actor);
            float arrival=fall.delay+fall.seconds;
            var removal=primary.removed.Single(item=>item.piece.id==actor);
            Need(result,delivery.start+.0001f>=arrival&&Math.Abs(removal.time-(delivery.start+.12f))<.0001f,"Delivery must retain its own contact offset after the actual actor arrival.");
            Need(result,child.step.triggerOriginId==parent.step.removed.Single(item=>item.cause=="source").piece.id,"The child must retain its parent origin across delivery.");
            var historical=new BoardModel(definition);historical.Pieces.Clear();
            foreach(var piece in child.step.before.pieces)historical.Pieces.Add(historical.Key(piece.x,piece.y),piece.Copy());
            var source=child.step.removed.Single(item=>item.cause=="source").piece;
            var contacts=LivePowerPlan.Contacts(child.step.powerPlan,new LiveBoardInput(historical,historical.Pieces.Values.Single(piece=>piece.id==source.id),null),child.step.powerActivationId);
            float crossing=child.start+Math.Max(0,contacts.Single(contact=>contact.x==8&&contact.y==0).time-child.leadIn);
            Need(result,crossing+.0001f>=removal.time+.24f,"A later child may not pass through a Turtle still occupying its delivery cell.");
            Need(result,Signature(compiled)==Signature(BoardPlayback.BuildDetached(turn.steps,PlaybackPreparationJob79.CaptureGeometry(definition),false,false,false)),"Delivery-chain detached preparation must preserve its clocks.");
            Need(result,CampaignReplayRules.Fingerprint(BoardModel.FromCheckpoint(definition,board.Checkpoint()))==result.fingerprint,"The intermediate-delivery result must checkpoint exactly.");
            float cursor=0;foreach(var phase in compiled){var view=new CompiledPhase{start=cursor,data=phase};if(phase.playbackTracks!=null)foreach(var track in phase.playbackTracks)view.tracks.Add(new CompiledTrack{start=track.start,leadIn=track.leadIn,data=track.step});result.compiled.Add(view);cursor+=phase.duration;}
            result.playbackExact=true;return result;
        }
        public static void Run()=>RunCore(false);
        public static void RunAfter()=>RunCore(true);
        static void RunCore(bool after) {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
            string output=Environment.GetEnvironmentVariable("HOTR_LEVEL51_DOUBLE_ROCKET_OUTPUT")??Path.Combine(root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/DoubleRocketBefore");
            Directory.CreateDirectory(output);var report=new Report{unity=Application.unityVersion};int code=0;
            try {
                report.results.Add(Record("CurrentFlag51",false,true,playback:after));
                report.results.Add(Record("LegacyControl",false,false));
                if(after){
                    report.results.Add(Record("QueuedOriginPinnedAboveVacancy",false,true,true,playback:true));
                    report.results.Add(Record("RealSwapBackgroundPath",false,true,swapped:true,playback:true));
                    report.results.Add(CheckFrameGuard());
                    report.results.Add(CheckDeliveryBoundary());
                    if(!report.results[0].yellowHitByChild||report.results[0].yellowSurvived||!report.results[0].intermediateGravity||
                        report.results[1].yellowHitByChild||!report.results[1].yellowSurvived||!report.results[2].queuedSourcePinned||!report.results[2].intermediateGravity)
                        throw new InvalidOperationException("Flagged falling re-hit, legacy control, or queued-origin pin regression.");
                    report.status="PASS_LEVEL51_ACTIVATION_BOUNDARY_GRAVITY";
                    string authored=File.ReadAllText(Path.Combine(root,"Verification/Campaign/Chapter2Draft/C02_L051.json"));
                    File.WriteAllText(Path.Combine(output,"ChronologyScenarios.json"),JsonUtility.ToJson(new ChronologyBundle{definitionSHA256=ProfileJson.Hash(authored),cases=new[]{chronologyCase}},true));
                }else{
                    report.results.Add(Record("ActivationBoundaryGravityHypothesis",true,true));
                    if(report.results[0].yellowHitByChild||!report.results[0].yellowSurvived||report.results[1].yellowHitByChild||!report.results[2].yellowHitByChild||report.results[2].yellowSurvived)
                        throw new InvalidOperationException("Expected current failure and proposed boundary-gravity distinction were not reproduced.");
                    report.status="REPRODUCED_CURRENT_FAILURE_AND_BOUNDARY_HYPOTHESIS";
                }
                Debug.Log(report.status);
            }catch(Exception error){report.status="FAILED";report.error=error.ToString();Debug.LogException(error);code=1;}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(code);
        }
    }
}
#endif
