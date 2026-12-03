#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Proof=HeartOfTheRain.Verification.ChapterTwoTurtle53VisualVerification;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad] public static class ChapterTwoTurtle53ScreenCapture
    {
        const string Session="HOTR.Turtle53.MultiActorScreen";
        static IEnumerator routine;static double deadline;static int lastFrame=-1;
        public static string Output=>Path.Combine(Proof.Output,"GameplayScreen");
        static object Group()=>typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup",Proof.Hidden).Invoke(null,null);
        static EditorWindow GameView=>(EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView",Proof.Hidden).GetValue(null);
        static PropertyInfo Size=>GameView.GetType().GetProperty("selectedSizeIndex",Proof.Hidden|BindingFlags.Public);
        static ChapterTwoTurtle53ScreenCapture(){if(SessionState.GetBool(Session,false)){deadline=EditorApplication.timeSinceStartup+900;EditorApplication.update+=Tick;}}
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Native batchmode with graphics required.");
            Directory.CreateDirectory(Output);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var group=Group();var editor=typeof(Editor).Assembly;
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1600,"Level53 multi-actor"},null);
            int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);SessionState.SetInt(Session+".previous",(int)Size.GetValue(GameView));SessionState.SetInt(Session+".added",index);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});Size.SetValue(GameView,index);GameView.Repaint();
            SessionState.SetBool(Session,true);deadline=EditorApplication.timeSinceStartup+900;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            try{if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Level53 real-screen proof timed out.");if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;routine=routine??Capture();if(!routine.MoveNext())Finish(null);}
            catch(Exception e){Finish(e);}
        }
        static IEnumerator Capture()
        {
            Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)throw new InvalidOperationException("Actual graphics device required.");
            var prior=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L051.json")));
            var prior52=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L052.json")));
            var level=Proof.Definition();var game=(GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen",Proof.Hidden).Invoke(null,new object[]{new[]{prior,prior52,level},53});
            var eggs=JsonUtility.FromJson<ChapterTwoTurtle53ScreenObserver.EggSet>(File.ReadAllText(Path.Combine(Proof.Native,"EggCoverage.json")));
            if(eggs.level!=53||eggs.definitionSHA256!=ProfileJson.Hash(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L053.json"))))throw new InvalidOperationException("Fresh source-bound53 egg coverage required.");
            game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            var observer=game.gameObject.AddComponent<ChapterTwoTurtle53ScreenObserver>();observer.game=game;
            while(!game.InitializationComplete||game.Busy||Screen.width!=720||Screen.height!=1600)yield return null;
            var hud=game.GetComponent<GameplayHUD>();hud.ContinuePressed=()=>game.Load(52,(uint)level.tileSeed,"review53");hud.RetryPressed=()=>game.Load(52,(uint)level.tileSeed,"review53");
            observer.Need(game.CurrentLevel==53&&game.uiAssets.boards.levels.Length==53,"Factory must remain exactly Level53; approved51/52 are passive bank entries.");
            observer.Opening();observer.Queue("Opening",null,0,"opening");while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
            foreach(var route in Proof.Routes().OrderBy(r=>r.seed==level.tileSeed?0:1)){
                observer.context="Natural";observer.action=-1;game.Load(52,(uint)route.seed,"review53");do{yield return null;}while(!game.InitializationComplete||game.Busy);observer.Opening();observer.BindEggs(eggs.cases.Single(c=>!c.component&&c.route.seed==route.seed));
                for(int i=0;i<route.actions.Length;i++){
                    observer.BeginAction(i);observer.Need(game.ReviewReplayMove(route.actions[i],out string error),error);
                    do{observer.ThrowIfFaulted();yield return null;}while(game.Busy);while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
                    observer.ValidateAction();observer.Need(CampaignReplayRules.Fingerprint(game.Model)==route.actions[i].after,"Actual53 route fingerprint diverged.");
                }
                observer.Need(game.Model.Status=="Won"&&game.Model.Moves==18-route.actions.Length&&game.Model.Goals.Values.All(x=>x==0),"Actual53 natural route failed18-move clear.");observer.report.clears++;
            }
            var original=game.uiAssets.boards.levels[52];var components=JsonUtility.FromJson<Proof.Bundle>(File.ReadAllText(Path.Combine(Proof.Native,"ComponentScenarios.json")));
            observer.BindEggs(null);
            foreach(var c in components.cases){
                observer.action=-1;observer.context=c.name;game.uiAssets.boards.levels[52]=new TextAsset(c.definitionJson);game.pendingCheckpoint=string.IsNullOrEmpty(c.initialCheckpointJson)?null:JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson);game.Load(52,(uint)c.seed,"component53");do{yield return null;}while(!game.InitializationComplete||game.Busy);
                observer.Queue(c.name+"_Before",null,0,"component_before");while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
                for(int i=0;i<c.route.actions.Length;i++){observer.BeginAction(i);observer.Need(game.ReviewReplayMove(c.route.actions[i],out string error),error);do{observer.ThrowIfFaulted();yield return null;}while(game.Busy);while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}observer.ValidateAction();}
            }
            game.uiAssets.boards.levels[52]=original;
            observer.Need(observer.report.clears==3&&observer.report.pulses>=3&&observer.eggWitnesses.All(e=>e.rawPassed&&e.compiledPassed&&e.seenMoving)&&observer.delivery.beforeRetirement&&observer.delivery.afterRetirement&&observer.delivery.diagonalMoving,"Fresh natural, same-ID egg, multi-actor power and diagonal-delivery screen coverage incomplete.");
            observer.report.status="PASS_LEVEL53_MULTI_ACTOR_GAMEPLAY_SCREEN";observer.Save();Debug.Log(observer.report.status+" checks="+observer.report.checks+" frames="+observer.report.screenFrames);
        }
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;SessionState.EraseBool(Session);var observer=UnityEngine.Object.FindFirstObjectByType<ChapterTwoTurtle53ScreenObserver>();
            if(error!=null){if(observer){observer.report.status="FAIL_LEVEL53_MULTI_ACTOR_GAMEPLAY_SCREEN";observer.report.error=error.ToString();observer.Save();}Debug.LogException(error);}
            try{Size.SetValue(GameView,SessionState.GetInt(Session+".previous",0));Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(),new object[]{SessionState.GetInt(Session+".added",0)});}catch(Exception restore){Debug.LogWarning(restore.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }
    public sealed class ChapterTwoTurtle53ScreenObserver:MonoBehaviour
    {
        public GameplayScreen game;public int action=-1;public string context="Natural";public Proof.Report report=new Proof.Report();
        [Serializable] public sealed class EggLeg {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] public sealed class EggExpectation {public int actionIndex,rawStepIndex,id,hpBefore,hpAfter,phaseIndex;public float fromX,fromY,toX,toY,phasePrefix,ownerTrackStart,motionStart,motionEnd,motionLead;public string clockConvention;public List<EggLeg> compiledLegs;}
        [Serializable] public sealed class EggCase {public string name;public bool component;public CampaignReplay route;public EggExpectation[] eggExpectations;}
        [Serializable] public sealed class EggSet {public int version,level;public string definitionSHA256;public EggCase[] cases;}
        public sealed class EggOwner {public Proof.Track track;public HeartOfTheRain.M46.Motion motion;public List<FallLeg> legs;public BoardStep phase;public int phaseIndex;public float prefix;}
        [Serializable] public sealed class EggWitness {public int seed;public EggExpectation expected;public bool rawPassed,compiledPassed,seenMoving;public float age,x,y,elapsedWholeTurn,actualPhaseStartedClock;public string frame;[NonSerialized]public EggOwner owner;}
        [Serializable] public sealed class EggReport {public List<EggWitness> witnesses;}
        [Serializable] public sealed class DeliveryWitness {public int seed=253060,actionIndex=4,cornerActorId=91,movingActorId=92;public float retirement,diagonalStart,diagonalEnd,beforeAge,afterAge,movingAge,movingX,movingY;public bool beforeRetirement,afterRetirement,diagonalMoving;}
        public readonly DeliveryWitness delivery=new DeliveryWitness();
        public readonly List<EggWitness> eggWitnesses=new List<EggWitness>();EggWitness[] activeEggs=Array.Empty<EggWitness>();
        sealed class Counts {public int retract,rotation,emerge;}
        sealed class Request {public Proof.Frame row;public Texture2D pixels;}
        readonly Dictionary<string,Counts> poses=new Dictionary<string,Counts>();readonly HashSet<string> queued=new HashSet<string>();readonly HashSet<string> naturalRoles=new HashSet<string>();readonly Queue<Request> shots=new Queue<Request>();readonly Queue<Request> pending=new Queue<Request>();
        readonly List<SpriteRenderer> sprites=new List<SpriteRenderer>();TurnResult accepted;Exception fault;Texture2D idle,retract,shell;
        static readonly FieldInfo Current=typeof(GameplayScreen).GetField("current",Proof.Hidden),Presentation=typeof(GameplayScreen).GetField("presentation",Proof.Hidden),Draws=typeof(BoardPresentation).GetField("drawBuffer",Proof.Hidden);
        static readonly MethodInfo Position=typeof(GameplayScreen).GetMethod("Position",Proof.Hidden);
        public bool HasPending=>shots.Count>0||pending.Count>0;
        public void Need(bool pass,string message)=>Proof.Need(report,pass,message);
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Actual53 observer failed.",fault);}
        void Start(){idle=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle");retract=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Retracting");shell=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Shell");game.ModelTurnAccepted+=Accepted;StartCoroutine(CaptureShots());}
        void Accepted(TurnResult turn){accepted=turn;foreach(var witness in activeEggs.Where(w=>w.expected.actionIndex==action)){
            var e=witness.expected;Need(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Qualified egg rawstep missing.");var s=turn.steps[e.rawStepIndex];var before=s.before.pieces.SingleOrDefault(p=>p.id==e.id);var after=s.after.pieces.SingleOrDefault(p=>p.id==e.id);
            Need(before!=null&&after!=null&&before.family=="egg"&&after.family=="egg"&&before.hp==e.hpBefore&&after.hp==e.hpAfter&&s.motion.Any(m=>m.id==e.id&&!m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY),"Existing-egg ID/HP/rawmotion differs from qualified source.");witness.rawPassed=true;
        }}
        public void BindEggs(EggCase c){activeEggs=c==null?Array.Empty<EggWitness>():(c.eggExpectations??Array.Empty<EggExpectation>()).Select(e=>new EggWitness{seed=c.route.seed,expected=e}).ToArray();eggWitnesses.AddRange(activeEggs);}
        void BindCompiledEggs()
        {
            if(game.VerificationStartupPending)return;var queue=(List<BoardStep>)typeof(GameplayScreen).GetField("queue",Proof.Hidden).GetValue(game);
            foreach(var witness in activeEggs.Where(w=>w.expected.actionIndex==action&&w.rawPassed&&!w.compiledPassed)){
                var e=witness.expected;Need(e.clockConvention=="whole_turn"&&e.compiledLegs!=null&&e.compiledLegs.Count>0,"Explicit per-rawstep whole-turn egg leg windows required.");
                var candidates=new List<EggOwner>();float prefix=0;
                for(int index=0;index<queue.Count;index++){var phase=queue[index];foreach(var t in Proof.Tracks(phase))foreach(var m in t.step.motion.Where(m=>m.id==e.id&&!m.spawned)){
                    var legs=m.path??new List<FallLeg>{new FallLeg{fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,delay=m.delay,seconds=m.seconds}};
                    for(int first=0;first<legs.Count;first++)if(legs[first].fromX==e.fromX&&legs[first].fromY==e.fromY)for(int last=first;last<legs.Count;last++){
                        if(last>first&&(legs[last-1].toX!=legs[last].fromX||legs[last-1].toY!=legs[last].fromY))break;
                        if(legs[last].toX!=e.toX||legs[last].toY!=e.toY)continue;
                        candidates.Add(new EggOwner{phase=phase,phaseIndex=index,prefix=prefix,track=new Proof.Track{step=t.step,start=prefix+t.start,lead=t.lead,holdAt=t.holdAt,holdFor=t.holdFor},motion=m,legs=legs.GetRange(first,last-first+1)});break;
                    }
                }prefix+=phase.duration;}
                var dated=candidates.Where(c=>c.track.step.kind=="gravity").ToArray();if(dated.Length==0)dated=candidates.ToArray();Need(dated.Length==1,"Existing egg needs exactly one compiled owner for its own rawstep/path.");var owner=dated[0];
                Need(owner.phaseIndex==e.phaseIndex&&Math.Abs(owner.prefix-e.phasePrefix)<.0002f&&Math.Abs(owner.track.start-e.ownerTrackStart)<.0002f&&Math.Abs(owner.track.lead-e.motionLead)<.0002f&&owner.legs.Count==e.compiledLegs.Count,"Prepared egg owner/prefix/lead differs from qualified native window.");
                for(int i=0;i<owner.legs.Count;i++){var a=owner.legs[i];var b=e.compiledLegs[i];float begin=BoardPlayback.TrackTime(Proof.Playback(owner.track),a.delay),end=BoardPlayback.TrackTime(Proof.Playback(owner.track),a.delay+a.seconds);Need(a.fromX==b.fromX&&a.fromY==b.fromY&&a.toX==b.toX&&a.toY==b.toY&&Math.Abs(begin-b.start)<.0002f&&Math.Abs(end-b.end)<.0002f,"Prepared egg leg geometry/clock differs from qualified rawstep.");}
                Need(Math.Abs(e.motionStart-e.compiledLegs[0].start)<.0002f&&Math.Abs(e.motionEnd-e.compiledLegs[e.compiledLegs.Count-1].end)<.0002f,"Qualified egg window bounds differ.");witness.owner=owner;witness.compiledPassed=true;
            }
        }
        public void BeginAction(int index){action=index;accepted=null;poses.Clear();}
        public void Save(){File.WriteAllText(Path.Combine(ChapterTwoTurtle53ScreenCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));File.WriteAllText(Path.Combine(ChapterTwoTurtle53ScreenCapture.Output,"EggWitnesses.json"),JsonUtility.ToJson(new EggReport{witnesses=eggWitnesses},true));File.WriteAllText(Path.Combine(ChapterTwoTurtle53ScreenCapture.Output,"DeliveryWitness.json"),JsonUtility.ToJson(delivery,true));}
        public void Opening()
        {
            Need(game.CurrentLevel==53&&game.Model.Moves==18&&game.Model.Active.Count==93&&game.Model.Pieces.Values.Count(p=>p.family=="egg")==48&&game.Model.Pieces.Values.Count(p=>p.family=="crate"&&p.hp==3)==21&&game.Model.Pieces.Values.Count(p=>p.family=="millcart")==3&&game.Model.Pieces.Values.Count(p=>p.family=="gem")==21,"Opening count/budget changed.");
            Need(game.Model.Pieces.Values.Where(p=>p.family=="egg").All(p=>p.hp==1),"Opening eggs must be one-hit.");
            Need(new[]{6,7,8}.All(x=>game.Model.At(x,10)?.family=="millcart")&&Enumerable.Range(0,6).All(x=>!game.Model.Inside(x,10)),"Original same-row roof anchors/notch differ.");
            foreach(var tile in Proof.Definition().initialTiles)Need(game.Model.At(tile.x,tile.y)?.color==tile.color,"Recovered21-color opening differs.");
            var families=(string[])typeof(GameplayHUD).GetField("goalFamilies",Proof.Hidden).GetValue(game.GetComponent<GameplayHUD>());Need(families.SequenceEqual(new[]{"egg","crate","millcart"}),"Source egg/crate/Turtle HUD order differs.");
            var snapshot=game.Model.Snapshot();var pose=new BoardPresentation{columns=9,rows=11,ReferenceChapterTwo=true,TurtleRoll51=true};
            var visible=pose.Sample(null,snapshot,0,0).Where(Proof.IsTurtle).ToArray();Need(visible.Length==3&&visible.All(d=>d.key=="turtle_1"),"Three approved idle poses required.");
            foreach(var d in visible)ActualBody(d);
        }
        SpriteRenderer ActualBody(DrawSprite draw)
        {
            game.GetComponentsInChildren(false,sprites);Texture2D expected=draw.key=="turtle_shell"?shell:draw.key=="turtle_retract"?retract:idle;
            var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            var matching=sprites.Where(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==expected&&s.sortingOrder==draw.order&&Vector3.Distance(s.transform.localPosition,point)<.002f).ToArray();
            Need(matching.Length==1,"Actual renderer missing/duplicates exact actor pose: "+draw.pieceId+" "+draw.key+" @"+draw.x+","+draw.y);
            Need(Math.Abs(Mathf.DeltaAngle(matching[0].transform.localEulerAngles.z,draw.angle))<.1f,"Actual renderer rotation disagrees with owned actor draw.");return matching[0];
        }
        void ActualEggBody(DrawSprite draw){var bank=(M46AtlasBank)typeof(GameplayScreen).GetField("bank",Proof.Hidden).GetValue(game);var sprite=bank.Get(draw);var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});Need(sprites.Count(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sortingOrder==draw.order&&Vector3.Distance(s.transform.localPosition,point)<.002f)==1,"Existing egg lacks its exact actual renderer.");}
        public void Queue(string label,TurtleRollActivation roll,float local,string phase,DrawSprite draw=null)
        {
            string name=context+"_Seed"+game.CurrentSeed+"_A"+action+"_"+label;if(!queued.Add(name))return;
            shots.Enqueue(new Request{row=new Proof.Frame{name=name,context=context,seed=(int)game.CurrentSeed,actionIndex=action,actorId=roll?.actorId??0,sourceId=roll?.sourceId??"",age=game.VerificationPlaybackAge,x=draw?.x??0,y=draw?.y??0,angle=draw?.angle??0,key=draw?.key??phase}});
        }
        void LateUpdate()
        {
            if(!game||!game.InitializationComplete||action<0||fault!=null)return;
            try{
                Need(game.CurrentLevel==53,"Actual observer escaped Level53.");var phase=(BoardStep)Current.GetValue(game);if(phase==null)return;
                float age=game.VerificationPlaybackAge;BindCompiledEggs();game.GetComponentsInChildren(false,sprites);var presentation=(BoardPresentation)Presentation.GetValue(game);var all=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).ToArray();var draws=all.Where(Proof.IsTurtle).ToArray();
                Need(draws.Select(d=>d.pieceId).Distinct().Count()==draws.Length,"Actual renderer duplicate owned Turtle body.");
                foreach(var d in draws)ActualBody(d);
                for(int i=0;i<draws.Length;i++)for(int j=i+1;j<draws.Length;j++){Need(Math.Abs(draws[i].x-draws[j].x)>=.60f||Math.Abs(draws[i].y-draws[j].y)>=.60f,"Actual different Turtle bodies overlap.");report.actorPairSamples++;}
                ObserveDelivery(phase,age,draws);
                foreach(var t in Proof.Tracks(phase)){
                    var r=t.step.turtleRoll;if(r==null)continue;float local=age-t.start;if(local<0||local>=Math.Min(t.step.duration,r.unrollStart+.18f))continue;
                    var own=draws.Where(d=>d.pieceId==r.actorId).ToArray();Need(own.Length==1,"Live exact activation has no rendered actor.");var body=own[0];string key=Proof.Key(r);if(!poses.TryGetValue(key,out var count)){count=new Counts();poses.Add(key,count);}
                    string tag="A"+r.actorId+"_"+r.sourceId.Replace('/','_');
                    if(local<r.rollStart&&body.key=="turtle_retract"){count.retract++;if(context!="Natural"||naturalRoles.Add(game.CurrentSeed+"/"+r.actorId+"/retract"))Queue(tag+"_Retract",r,local,"retract",body);}
                    if(local>=r.rollStart&&local<r.unrollStart&&body.key=="turtle_shell"&&(r.fromX==r.toX||Math.Abs(Mathf.DeltaAngle(0,body.angle))>8)){count.rotation++;if(context!="Natural"||naturalRoles.Add(game.CurrentSeed+"/"+r.actorId+"/shell"))Queue(tag+"_Shell",r,local,"rotation",body);}
                    if(local>=r.unrollStart&&body.key=="turtle_retract"){count.emerge++;if(context!="Natural"||naturalRoles.Add(game.CurrentSeed+"/"+r.actorId+"/emerge"))Queue(tag+"_Emerge",r,local,"emerge",body);}
                }
                foreach(var t in Proof.Tracks(phase).Where(t=>t.step.kind=="power"&&t.step.powerPlan!=null))foreach(var c in t.step.obstacleContacts){
                    if(c.activation==null||!c.activation.StartsWith("turtle_trigger/",StringComparison.Ordinal))continue;float elapsed=BoardPlayback.TrackAge(Proof.Playback(t),age)-c.time;if(elapsed<.025f||elapsed>.14f)continue;
                    var actor=t.step.before.pieces.FirstOrDefault(p=>p.family=="millcart"&&p.x==c.x&&p.y==c.y);if(actor==null)continue;var own=draws.Where(d=>d.pieceId==actor.id).ToArray();Need(own.Length==1,"Body pulse has no owned actual renderer.");
                    Need(Math.Abs(own[0].x-c.x)<.03f&&Math.Abs(own[0].y-c.y)<.03f,"Body pulse appears at another actor/source position.");
                    string label="Pulse_"+actor.id+"_"+c.activation.Replace('/','_');string unique=context+"_Seed"+game.CurrentSeed+"_A"+action+"_"+label;if(!queued.Contains(unique)){var roll=Proof.Tracks(phase).Select(q=>q.step.turtleRoll).Single(q=>q!=null&&q.actorId==actor.id&&q.sourceId==c.activation.Substring("turtle_trigger/".Length));report.pulses++;Queue(label,roll,elapsed,"body_pulse",own[0]);}
                }
                foreach(var witness in activeEggs.Where(w=>w.expected.actionIndex==action&&w.rawPassed&&w.compiledPassed&&!w.seenMoving)){
                    var e=witness.expected;if(!ReferenceEquals(phase,witness.owner.phase))continue;float elapsed=age+e.phasePrefix;if(elapsed<e.motionStart||elapsed>=e.motionEnd)continue;
                    var leg=e.compiledLegs.SingleOrDefault(l=>elapsed>=l.start&&elapsed<l.end);if(leg==null)continue;
                    var body=all.SingleOrDefault(d=>d.pieceId==e.id&&d.bank=="body"&&d.alpha>.1f&&d.key.StartsWith("egg_",StringComparison.Ordinal));if(body==null)continue;
                    float dx=leg.toX-leg.fromX,dy=leg.toY-leg.fromY,length=dx*dx+dy*dy;float progress=((body.x-leg.fromX)*dx+(body.y-leg.fromY)*dy)/length;if(progress<=.02f||progress>=.98f)continue;
                    if(Vector2.Distance(new Vector2(body.x,body.y),new Vector2(leg.fromX+dx*progress,leg.fromY+dy*progress))>.03f)continue;
                    float local=BoardPlayback.TrackAge(Proof.Playback(witness.owner.track),elapsed);if(!TileFall.Moving(witness.owner.motion,local))continue;
                    TileFall.Position(witness.owner.motion,local,out float ex,out float ey);Need(Math.Abs(body.x-ex)<.015f&&Math.Abs(body.y-ey)<.015f,"Actual egg pose differs from its own dated compiled owner.");
                    ActualEggBody(body);witness.seenMoving=true;witness.age=age;witness.elapsedWholeTurn=elapsed;witness.actualPhaseStartedClock=game.VerificationPlaybackClock-age;witness.x=body.x;witness.y=body.y;witness.frame="ExistingEgg_"+e.id+"_Step"+e.rawStepIndex;Queue(witness.frame,null,age,"existing_egg_falling",body);
                }
            }catch(Exception e){fault=e;report.error=e.ToString();Save();}
        }
        void ObserveDelivery(BoardStep phase,float age,DrawSprite[] draws)
        {
            if(context!="Natural"||game.CurrentSeed!=253060||action!=4)return;
            var legs=Proof.Tracks(phase).Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==92).SelectMany(m=>(m.path??new List<FallLeg>()).Where(l=>l.fromX==0&&l.fromY==1&&l.toX==1&&l.toY==0).Select(l=>new{t,l}))).ToArray();
            if(legs.Length==0)return;Need(legs.Length==1,"Actual delivery needs one exact actor92 diagonal owner.");var leg=legs[0];var removed=phase.removed.Single(r=>r.piece.id==91&&r.cause=="obstacle");
            float hold=(float)typeof(BoardPlayback).GetMethod("RemovalBodyHold",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{removed});
            delivery.retirement=removed.time+hold;delivery.diagonalStart=BoardPlayback.TrackTime(Proof.Playback(leg.t),leg.l.delay);delivery.diagonalEnd=BoardPlayback.TrackTime(Proof.Playback(leg.t),leg.l.delay+leg.l.seconds);
            Need(delivery.diagonalStart>=delivery.retirement-.0002f,"Actual actor92 diagonal begins before corner91 retires.");
            var a=draws.SingleOrDefault(d=>d.pieceId==91);var b=draws.SingleOrDefault(d=>d.pieceId==92);
            if(!delivery.beforeRetirement&&age>=delivery.retirement-.12f&&age<delivery.retirement){Need(a!=null&&b!=null&&Math.Abs(a.x)<.015f&&Math.Abs(a.y)<.015f&&Math.Abs(b.x)<.015f&&Math.Abs(b.y-1)<.015f,"Actual pre-delivery bodies must remain separately owned at(0,0)/(0,1).");delivery.beforeRetirement=true;delivery.beforeAge=age;Queue("Delivery_Before91Retirement",null,age,"delivery_boundary",b);}
            if(!delivery.afterRetirement&&age>=delivery.retirement&&age<delivery.diagonalEnd){Need(a==null&&b!=null,"Actor91 must be absent and actor92 retained after the authoritative retirement.");delivery.afterRetirement=true;delivery.afterAge=age;Queue("Delivery_After91Retirement",null,age,"delivery_boundary",b);}
            if(!delivery.diagonalMoving&&age>=delivery.diagonalStart&&age<delivery.diagonalEnd&&b!=null&&b.x>.03f&&b.x<.97f){Need(a==null&&b.key=="turtle_1"&&Math.Abs(b.angle)<.001f&&Math.Abs(b.x+b.y-1)<.015f,"Actual actor92 must follow its own upright diagonal after91 has gone.");delivery.diagonalMoving=true;delivery.movingAge=age;delivery.movingX=b.x;delivery.movingY=b.y;Queue("Delivery_92DiagonalMoving",null,age,"delivery_diagonal",b);}
        }
        public void ValidateAction()
        {
            ThrowIfFaulted();Need(accepted!=null,"Actual model acceptance event absent.");
            var raw=accepted.steps.Where(s=>s.turtleRoll!=null).ToArray();foreach(var s in raw){string key=Proof.Key(s.turtleRoll);Need(poses.TryGetValue(key,out var n)&&n.retract>0&&n.rotation>0&&n.emerge>0,"Real screen skipped exact actor/source pose: "+key);report.rolls++;}
            foreach(var witness in activeEggs.Where(w=>w.expected.actionIndex==action))Need(witness.rawPassed&&witness.compiledPassed&&witness.seenMoving,"Qualified same-ID/rawstep/window egg motion lacks its positive actual moving renderer: "+witness.expected.id);
        }
        IEnumerator CaptureShots()
        {
            while(true){yield return new WaitForEndOfFrame();
                while(shots.Count>0){var request=shots.Dequeue();request.pixels=ScreenCapture.CaptureScreenshotAsTexture();pending.Enqueue(request);}
                if(game.Busy)continue;
                while(pending.Count>0){var request=pending.Dequeue();try{File.WriteAllBytes(Path.Combine(ChapterTwoTurtle53ScreenCapture.Output,request.row.name+".png"),request.pixels.EncodeToPNG());report.frames.Add(request.row);report.screenFrames++;}finally{UnityEngine.Object.Destroy(request.pixels);}}
            }
        }
        void OnGUI(){if(context=="Natural")return;GUI.Box(new Rect(0,Screen.height-54,Screen.width,54),"LEVEL53 CONTROLLED COMPONENT / NOT REFERENCE OPENING\n"+context);}
        void OnDestroy(){if(game)game.ModelTurnAccepted-=Accepted;foreach(var p in pending)if(p.pixels)UnityEngine.Object.Destroy(p.pixels);}
    }
}
#endif
