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
using Proof=HeartOfTheRain.Verification.ChapterTwoTurtle54VisualVerification;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad] public static class ChapterTwoTurtle54ScreenCapture
    {
        const string Session="HOTR.Turtle54.MultiActorScreen";
        static IEnumerator routine;static double deadline;static int lastFrame=-1;
        public static string Output=>Path.Combine(Proof.Output,"GameplayScreen");
        public static bool DiagnosticMode=>SessionState.GetBool(Session+".hp2",false);
        public static bool GapDiagnosticMode=>SessionState.GetBool(Session+".gap",false);
        public static bool TailMode=>SessionState.GetBool(Session+".tail",false);
        public static bool RequireGapEndpointMode=>SessionState.GetBool(Session+".forceEndpoint",false);
        static object Group()=>typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup",Proof.Hidden).Invoke(null,null);
        static EditorWindow GameView=>(EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView",Proof.Hidden).GetValue(null);
        static PropertyInfo Size=>GameView.GetType().GetProperty("selectedSizeIndex",Proof.Hidden|BindingFlags.Public);
        static ChapterTwoTurtle54ScreenCapture(){if(SessionState.GetBool(Session,false)){deadline=EditorApplication.timeSinceStartup+900;EditorApplication.update+=Tick;}}
        public static void RunHp2Brake(){SessionState.SetBool(Session+".hp2",true);Run();}
        public static void RunGapScreen(){SessionState.SetBool(Session+".gap",true);Run();}
        public static void RunTail(){SessionState.SetBool(Session+".tail",true);Run();}
        public static void RunGapEndpointProof(){SessionState.SetBool(Session+".forceEndpoint",true);SessionState.SetBool(Session+".gap",true);Run();}
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Native batchmode with graphics required.");
            Directory.CreateDirectory(Output);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var group=Group();var editor=typeof(Editor).Assembly;
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1600,"Level54 multi-actor"},null);
            int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);SessionState.SetInt(Session+".previous",(int)Size.GetValue(GameView));SessionState.SetInt(Session+".added",index);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});Size.SetValue(GameView,index);GameView.Repaint();
            SessionState.SetBool(Session,true);deadline=EditorApplication.timeSinceStartup+900;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            try{if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Level54 real-screen proof timed out.");if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;routine=routine??Capture();if(!routine.MoveNext())Finish(null);}
            catch(Exception e){Finish(e);}
        }
        static IEnumerator Capture()
        {
            bool hp2=SessionState.GetBool(Session+".hp2",false),gap=GapDiagnosticMode,tail=TailMode;int rate=60;if(hp2&&!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HOTR_TURTLE54_DIAGNOSTIC_HZ")))rate=int.Parse(Environment.GetEnvironmentVariable("HOTR_TURTLE54_DIAGNOSTIC_HZ"));if(rate!=30&&rate!=60&&rate!=120)throw new InvalidOperationException("Diagnostic frame rate must be30,60or120.");Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=rate;
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)throw new InvalidOperationException("Actual graphics device required.");
            var prior=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L051.json")));
            var prior52=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L052.json")));
            var prior53=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L053.json")));var level=Proof.Definition();var game=(GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen",Proof.Hidden).Invoke(null,new object[]{new[]{prior,prior52,prior53,level},54});
            var falls=JsonUtility.FromJson<ChapterTwoTurtle54ScreenObserver.FallSet>(File.ReadAllText(Path.Combine(Proof.Native,"MotionCoverage.json")));
            if(falls.level!=54||falls.definitionSHA256!=ProfileJson.Hash(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L054.json"))))throw new InvalidOperationException("Fresh source-bound54 motion coverage required.");
            game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            var observer=game.gameObject.AddComponent<ChapterTwoTurtle54ScreenObserver>();observer.game=game;
            while(!game.InitializationComplete||game.Busy||Screen.width!=720||Screen.height!=1600)yield return null;Application.targetFrameRate=rate;observer.LoadCabinetFacts();
            var hud=game.GetComponent<GameplayHUD>();hud.ContinuePressed=()=>game.Load(53,(uint)level.tileSeed,"review54");hud.RetryPressed=()=>game.Load(53,(uint)level.tileSeed,"review54");
            observer.Need(game.CurrentLevel==54&&game.uiAssets.boards.levels.Length==54,"Factory must remain exactly Level54; approved51/52 are passive bank entries.");
            observer.Opening();observer.Queue("Opening",null,0,"opening");while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
            foreach(var route in Proof.Routes().Where(r=>!hp2&&!gap&&!tail).OrderBy(r=>r.seed==level.tileSeed?0:1)){
                observer.context="Natural";observer.action=-1;game.Load(53,(uint)route.seed,"review54");do{yield return null;}while(!game.InitializationComplete||game.Busy);observer.Opening();observer.BindFalls(falls.cases.Single(c=>!c.component&&c.route.seed==route.seed));
                for(int i=0;i<route.actions.Length;i++){
                    observer.BeginAction(i);observer.Need(game.ReviewReplayMove(route.actions[i],out string error),error);
                    do{observer.ThrowIfFaulted();yield return null;}while(game.Busy||observer.CabinetActionPending||observer.EndpointActionPending);while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
                    observer.ValidateAction();observer.Need(CampaignReplayRules.Fingerprint(game.Model)==route.actions[i].after,"Actual54 route fingerprint diverged.");
                }
                observer.Need(game.Model.Status=="Won"&&game.Model.Moves==18-route.actions.Length&&game.Model.Goals.Values.All(x=>x==0),"Actual54 natural route failed18-move clear.");observer.report.clears++;
            }
            var original=game.uiAssets.boards.levels[53];var components=JsonUtility.FromJson<Proof.Bundle>(File.ReadAllText(Path.Combine(Proof.Native,"ComponentScenarios.json")));
            observer.BindFalls(null);
            foreach(var c in components.cases.Where(c=>tail?new[]{"GapTopEntry","CornerStandard","CornerMirrored","CornerMovingUpper"}.Contains(c.name):gap?c.name=="GapTopEntry":!hp2||c.name=="HP1Crate"||c.name=="HP2Brake")){
                observer.action=-1;observer.context=c.name;game.uiAssets.boards.levels[53]=new TextAsset(c.definitionJson);game.pendingCheckpoint=string.IsNullOrEmpty(c.initialCheckpointJson)?null:JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson);game.Load(53,(uint)c.seed,"component54");do{yield return null;}while(!game.InitializationComplete||game.Busy);
                observer.BeginCase(c);observer.currentComponent=c;observer.BindFalls(falls.cases.Single(m=>m.name==c.name));observer.BindGapFalls(c);observer.Queue(c.name+"_Before",null,0,"component_before");while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
                for(int i=0;i<c.route.actions.Length;i++){observer.BeginAction(i);observer.Need(game.ReviewReplayMove(c.route.actions[i],out string error),error);do{observer.ThrowIfFaulted();yield return null;}while(game.Busy||observer.CabinetActionPending||observer.EndpointActionPending);while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}observer.ValidateAction();}observer.CompleteCase(c);
            }
            game.uiAssets.boards.levels[53]=original;
            if(tail){observer.Need(observer.caseCompletions.Count==4&&observer.caseCompletions.Select(c=>c.name).Distinct().Count()==4&&observer.report.gapBirths==2&&observer.report.actorFallSamples==3,"Tail requires four complete cases, two witnessed births and all three strictly moving corner actor legs.");observer.report.status="PASS_LEVEL54_FOUR_CASE_SCREEN_TAIL";observer.Save();yield break;}
            if(gap){if(RequireGapEndpointMode)observer.Need(observer.fallWitnesses.Count==2&&observer.fallWitnesses.All(w=>w.entrySeen&&w.endpointSeen),"Explicit endpoint branch proof requires two separately dated actual landed body observations.");observer.Need(observer.report.gapBirths==2&&observer.fallWitnesses.All(w=>w.rawPassed&&w.compiledPassed&&w.entrySeen&&(w.seenMoving||w.endpointSeen)),"Focused gap needs exact top-entry and same-action lower witnesses for both identities.");observer.report.status=RequireGapEndpointMode?"PASS_LEVEL54_GAP_EXPLICIT_ENDPOINT_SCREEN":"PASS_LEVEL54_GAP_REAL_SCREEN";observer.Save();yield break;}
            if(hp2){observer.Need(observer.report.rolls>0,"Focused HP1/HP2 scenes must execute actual Turtle activations.");observer.report.status="PASS_LEVEL54_HP1_HP2_ROTATION_DIAGNOSTIC";observer.Save();yield break;}
            observer.Need(observer.report.clears==3&&observer.report.pulses>=3&&observer.fallWitnesses.All(e=>e.rawPassed&&e.compiledPassed&&(e.expected.spawned?e.entrySeen&&(e.seenMoving||e.endpointSeen):e.seenMoving))&&observer.CabinetComplete,"Fresh natural, dated actor fall, multi-actor power and colored cabinet screen coverage incomplete.");
            observer.Need(observer.report.gapBirths>=2&&observer.report.actorFallSamples==falls.cases.Sum(c=>c.motionExpectations.Length),"Positive dated actor falls and two top-born gap entries required.");observer.report.status="PASS_LEVEL54_MULTI_ACTOR_GAMEPLAY_SCREEN";observer.Save();Debug.Log(observer.report.status+" checks="+observer.report.checks+" frames="+observer.report.screenFrames);
        }
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;SessionState.EraseBool(Session);SessionState.EraseBool(Session+".hp2");SessionState.EraseBool(Session+".gap");SessionState.EraseBool(Session+".tail");SessionState.EraseBool(Session+".forceEndpoint");var observer=UnityEngine.Object.FindFirstObjectByType<ChapterTwoTurtle54ScreenObserver>();
            if(error!=null){if(observer){observer.report.status="FAIL_LEVEL54_MULTI_ACTOR_GAMEPLAY_SCREEN";observer.report.error=error.ToString();observer.Save();}Debug.LogException(error);}
            try{Size.SetValue(GameView,SessionState.GetInt(Session+".previous",0));Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(),new object[]{SessionState.GetInt(Session+".added",0)});}catch(Exception restore){Debug.LogWarning(restore.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }
    public sealed partial class ChapterTwoTurtle54ScreenObserver:MonoBehaviour
    {
        public GameplayScreen game;public int action=-1;public string context="Natural";public Proof.Report report=new Proof.Report();
        [Serializable] public sealed class FallCase {public string name;public bool component;public CampaignReplay route;public Proof.FallExpectation[] motionExpectations;}
        [Serializable] public sealed class FallSet {public int version,level;public string definitionSHA256;public FallCase[] cases;}
        public sealed class FallOwner {public Proof.Track track;public HeartOfTheRain.M46.Motion motion;public List<HeartOfTheRain.M46.FallLeg> legs;public BoardStep phase;public int phaseIndex;public float prefix;}
        [Serializable] public sealed class FallWitness {public int seed;public Proof.FallExpectation expected;public bool rawPassed,compiledPassed,seenMoving,entrySeen,endpointSeen;public float endpointWholeTurn,endpointX,endpointY;public string lowerObservationMode,endpointFrame;public int endpointObservedPhaseIndex=-2;public float age,x,y,elapsedWholeTurn,actualPhaseStartedClock;public string frame;[NonSerialized]public FallOwner owner;}
        [Serializable] public sealed class FallReport {public List<FallWitness> witnesses;}
        public readonly List<FallWitness> fallWitnesses=new List<FallWitness>();FallWitness[] activeFalls=Array.Empty<FallWitness>();
        [Serializable] public sealed class RotationMismatch {
            public string context,fingerprint,renderer,parent;public int seed,actionIndex,frame,actorId;public float age,expectedAngle,actualEuler,deltaAngle,quaternionAngle;
            public bool unityQuaternionEqual;public Quaternion actualRotation,expectedRotation;public Vector3 actualPosition,actualScale;public DrawSprite expectedDraw;public BoardStep phase;public List<Proof.Track> tracks;
            public bool cacheFound,cachedEqualsRequested,cachedEqualsActual;public int poolIndex=-1;public float cachedAngle;public Quaternion cachedRotation;public Vector3 cachedPosition;public DrawSprite[] fullDraws;public TurnResult rawTurn;
        }
        bool rotationFaultPending;
        [Serializable] public sealed class RotationDelta {public string context,key;public int frame,actorId,targetHz;public float age,expected,actual,delta,frameDelta,scaledFrameDelta;public bool unityEqual;}
        [Serializable] public sealed class RotationTrace {public int requestedHz,effectiveTargetHz;public List<RotationDelta> samples;}
        readonly List<RotationDelta> rotationDeltas=new List<RotationDelta>();
        [Serializable] public sealed class CaseCompletion {
            public string name,definitionSHA256,initialCheckpointSHA256,expectedBefore,expectedAfter,actualAfter,expectedStatus,actualStatus,checkpointSHA256;
            public int seed,actions,moves,turn,rolls,cabinetContacts,cabinetWindows,actorMovingWitnesses,birthWitnesses,screenFrames;
            public bool completed,checkpointExact,allOwnMotionObligations;
        }
        [Serializable] public sealed class CaseCompletionSet {public string scope="Completed actual GameplayScreen component cases only; failed earlier cohorts remain separate.";public List<CaseCompletion> cases;}
        public readonly List<CaseCompletion> caseCompletions=new List<CaseCompletion>();int caseRolls,caseContacts,caseWindows,caseFalls,caseBirths,caseFrames;
        public void BeginCase(Proof.Component c){caseRolls=report.rolls;caseContacts=report.cabinetContacts;caseWindows=report.cabinetWindows;caseFalls=report.actorFallSamples;caseBirths=report.gapBirths;caseFrames=report.screenFrames;}
        public void CompleteCase(Proof.Component c){
            ThrowIfFaulted();string actual=CampaignReplayRules.Fingerprint(game.Model),checkpoint=JsonUtility.ToJson(game.Model.Checkpoint());var definition=JsonUtility.FromJson<LevelData>(c.definitionJson);var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(checkpoint));
            Need(actual==c.route.actions.Last().after&&game.Model.Status==c.route.expectedStatus,"Completed component must preserve exact qualified final status/fingerprint.");
            Need(JsonUtility.ToJson(restored.Checkpoint())==checkpoint&&CampaignReplayRules.Fingerprint(restored)==actual,"Actual component checkpoint must preserve complete RNG/IDs/state exactly.");
            bool motions=activeFalls.All(w=>w.rawPassed&&w.compiledPassed&&(w.expected.spawned?w.entrySeen&&(w.seenMoving||w.endpointSeen):w.seenMoving));Need(motions,"Component cannot complete without every own dated motion/endpoint obligation.");
            caseCompletions.Add(new CaseCompletion{name=c.name,seed=c.seed,definitionSHA256=ProfileJson.Hash(c.definitionJson),initialCheckpointSHA256=string.IsNullOrEmpty(c.initialCheckpointJson)?"":ProfileJson.Hash(c.initialCheckpointJson),expectedBefore=c.route.actions.First().before,expectedAfter=c.route.actions.Last().after,actualAfter=actual,expectedStatus=c.route.expectedStatus,actualStatus=game.Model.Status,actions=c.route.actions.Length,moves=game.Model.Moves,turn=game.Model.Turn,rolls=report.rolls-caseRolls,cabinetContacts=report.cabinetContacts-caseContacts,cabinetWindows=report.cabinetWindows-caseWindows,actorMovingWitnesses=report.actorFallSamples-caseFalls,birthWitnesses=report.gapBirths-caseBirths,screenFrames=report.screenFrames-caseFrames,checkpointSHA256=ProfileJson.Hash(checkpoint),completed=true,checkpointExact=true,allOwnMotionObligations=motions});
        }
        sealed class Counts {public int retract,rotation,emerge;}
        sealed class Request {public Proof.Frame row;public Texture2D pixels;}
        readonly Dictionary<string,Counts> poses=new Dictionary<string,Counts>();readonly HashSet<string> queued=new HashSet<string>();readonly HashSet<string> naturalRoles=new HashSet<string>();readonly Queue<Request> shots=new Queue<Request>();readonly Queue<Request> pending=new Queue<Request>();
        readonly List<SpriteRenderer> sprites=new List<SpriteRenderer>();TurnResult accepted;int acceptedModelTurn;double endpointWaitSince=-1;Exception fault;Texture2D idle,retract,shell;
        static readonly FieldInfo Current=typeof(GameplayScreen).GetField("current",Proof.Hidden),Presentation=typeof(GameplayScreen).GetField("presentation",Proof.Hidden),Draws=typeof(BoardPresentation).GetField("drawBuffer",Proof.Hidden);
        static readonly MethodInfo Position=typeof(GameplayScreen).GetMethod("Position",Proof.Hidden);
        public bool HasPending=>shots.Count>0||pending.Count>0;
        public bool EndpointActionPending=>accepted!=null&&activeFalls.Any(w=>w.expected.actionIndex==action&&w.expected.spawned&&w.expected.allowEndpoint&&(!w.seenMoving||ChapterTwoTurtle54ScreenCapture.RequireGapEndpointMode)&&!w.endpointSeen);
        void ObserveBornEndpoints(){
            if(!EndpointActionPending||game.Busy||game.VerificationStartupPending)return;
            if(endpointWaitSince<0)endpointWaitSince=Time.realtimeSinceStartupAsDouble;Need(Time.realtimeSinceStartupAsDouble-endpointWaitSince<2,"Same-action born-tile endpoint proof timed out before next input.");
            Need(game.Model.Turn==acceptedModelTurn&&preparedCabinetPhases.Length>0,"Born endpoint cannot borrow a later action or unqualified history.");
            float actualPrefix=preparedCabinetPhases.Take(preparedCabinetPhases.Length-1).Sum(p=>p.duration),end=preparedCabinetPhases.Sum(p=>p.duration);
            var presentation=(BoardPresentation)Presentation.GetValue(game);var all=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).ToArray();game.GetComponentsInChildren(false,sprites);
            foreach(var witness in activeFalls.Where(w=>w.expected.actionIndex==action&&w.expected.spawned&&w.expected.allowEndpoint&&(!w.seenMoving||ChapterTwoTurtle54ScreenCapture.RequireGapEndpointMode)&&!w.endpointSeen)){
                var e=witness.expected;Need(witness.rawPassed&&witness.compiledPassed&&witness.owner!=null&&witness.seed==(int)game.CurrentSeed,"Born endpoint needs its own qualified raw/compiled owner and seed.");
                Need(e.endpointPhaseIndex==-1&&Math.Abs(e.endpointPhasePrefix-end)<.0002f&&Math.Abs(e.endpointClockAnchorPrefix-actualPrefix)<.0002f&&Math.Abs(e.endpointStart-(end+TileFall.LandingSeconds+.02f))<.0002f&&Math.Abs(e.endpointEnd-e.endpointStart-.5f)<.0002f&&e.endpointX==e.toX&&e.endpointY==e.toY,"Born endpoint needs its exact native-qualified same-action idle owner/window.");float whole=game.VerificationPlaybackAge+e.endpointClockAnchorPrefix;if(whole<e.endpointStart)continue;Need(whole<e.endpointEnd,"Born endpoint same-action observation interval expired.");
                Need(!accepted.steps.Skip(e.rawStepIndex+1).Any(step=>step.motion.Any(m=>m.id==e.id)||step.removed.Any(r=>r.piece.id==e.id)),"Endpoint cannot borrow a later movement or retirement of the same ID.");var final=accepted.steps.Last().after.pieces.SingleOrDefault(p=>p.id==e.id);Need(final!=null&&final.family=="gem"&&final.color==e.color&&final.x==e.toX&&final.y==e.toY,"Endpoint fallback requires the same ID/color at the full command's exact retained destination.");
                var cell=game.Model.At((int)e.toX,(int)e.toY);Need(cell!=null&&cell.id==e.id&&cell.family=="gem"&&cell.color==e.color,"Born endpoint model changed before its actual observation.");
                var body=all.SingleOrDefault(d=>d.pieceId==e.id&&d.bank=="body"&&d.alpha>.1f&&d.key==BoardPresentation.BodyKey(new Piece{family="gem",color=e.color}));if(body==null)continue;
                Need(Math.Abs(body.x-e.toX)<.015f&&Math.Abs(body.y-e.toY)<.015f,"Born endpoint actual draw has not completed its own landing.");ActualFallBody(body);
                witness.endpointSeen=true;witness.endpointWholeTurn=whole;witness.endpointX=body.x;witness.endpointY=body.y;witness.endpointObservedPhaseIndex=-1;witness.lowerObservationMode=witness.seenMoving?"moving_lower_and_dated_endpoint":"moving_upper_and_landed_lower";witness.endpointFrame="Gap_"+e.id+"_Landed_Step"+e.rawStepIndex;
                if(!witness.seenMoving)report.gapBirths++;Queue(witness.endpointFrame,null,game.VerificationPlaybackAge,"top_born_landed_endpoint",body);
            }
        }
        public void Need(bool pass,string message)=>Proof.Need(report,pass,message);
        public void ThrowIfFaulted(){if(fault!=null&&!rotationFaultPending)throw new InvalidOperationException("Actual54 observer failed.",fault);}
        void Start(){idle=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle");retract=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Retracting");shell=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Shell");game.ModelTurnAccepted+=Accepted;StartCoroutine(CaptureShots());}
        void Accepted(TurnResult turn){accepted=turn;acceptedModelTurn=game.Model.Turn;CabinetAccepted(turn);foreach(var witness in activeFalls.Where(w=>w.expected.actionIndex==action)){
            var e=witness.expected;Need(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Qualified fall rawstep missing.");var s=turn.steps[e.rawStepIndex];var before=s.before.pieces.SingleOrDefault(p=>p.id==e.id);var after=s.after.pieces.SingleOrDefault(p=>p.id==e.id);
            Need((e.spawned?before==null:before!=null&&before.family==e.family&&before.hp==e.hpBefore)&&after!=null&&after.family==e.family&&(e.spawned?after.color==e.color:after.hp==e.hpAfter)&&s.motion.Any(m=>m.id==e.id&&m.spawned==e.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY),"Existing-actor or top-born ID/HP/rawmotion differs from qualified source.");witness.rawPassed=true;
        }}
        public void BindFalls(FallCase c){activeFalls=c==null?Array.Empty<FallWitness>():(c.motionExpectations??Array.Empty<Proof.FallExpectation>()).Select(e=>new FallWitness{seed=c.route.seed,expected=e}).ToArray();fallWitnesses.AddRange(activeFalls);}
        void BindCompiledFalls()
        {
            if(game.VerificationStartupPending)return;var queue=(List<BoardStep>)typeof(GameplayScreen).GetField("queue",Proof.Hidden).GetValue(game);
            foreach(var witness in activeFalls.Where(w=>w.expected.actionIndex==action&&w.rawPassed&&!w.compiledPassed)){
                var e=witness.expected;Need(e.clockConvention=="whole_turn"&&e.compiledLegs!=null&&e.compiledLegs.Count>0,"Explicit per-rawstep whole-turn fall leg windows required.");
                var qualified=Proof.FindFallOwner(queue,e,Need);var owner=new FallOwner{track=qualified.Item1,motion=qualified.Item2,phase=qualified.Item3,phaseIndex=e.phaseIndex,prefix=e.phasePrefix};
                Need(Math.Abs(e.motionStart-e.compiledLegs[0].start)<.0002f&&Math.Abs(e.motionEnd-e.compiledLegs[e.compiledLegs.Count-1].end)<.0002f,"Qualified fall window bounds differ.");witness.owner=owner;witness.compiledPassed=true;
            }
        }
        public void BeginAction(int index){action=index;accepted=null;endpointWaitSince=-1;poses.Clear();CabinetBeforeAction();}
        public void Save(){File.WriteAllText(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));File.WriteAllText(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,"FallWitnesses.json"),JsonUtility.ToJson(new FallReport{witnesses=fallWitnesses},true));if(ChapterTwoTurtle54ScreenCapture.DiagnosticMode){int requested=60;int.TryParse(Environment.GetEnvironmentVariable("HOTR_TURTLE54_DIAGNOSTIC_HZ")??"60",out requested);File.WriteAllText(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,"RotationDeltas.json"),JsonUtility.ToJson(new RotationTrace{requestedHz=requested,effectiveTargetHz=Application.targetFrameRate,samples=rotationDeltas},true));}SaveCabinets();File.WriteAllText(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,"CaseCompletions.json"),JsonUtility.ToJson(new CaseCompletionSet{cases=caseCompletions},true));}
        public void Opening()
        {
            Need(game.CurrentLevel==54&&game.Model.Moves==18&&game.Model.Active.Count==76&&game.Model.Pieces.Values.Count(p=>p.family=="millcart")==4&&game.Model.Pieces.Values.Count(p=>p.family=="gem")==40&&game.Model.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5)==8&&game.Model.Pieces.Values.All(p=>p.family!="egg"),"Opening76/40/fourTurtles/eightclosedcabinets changed.");
            Need(new[]{6,7,8,9}.All(y=>game.Model.At(7,y)?.family=="millcart")&&Enumerable.Range(2,4).All(y=>!game.Model.Inside(7,y)),"Original right-stack anchors/notch differ.");
            foreach(var tile in Proof.Definition().initialTiles)Need(game.Model.At(tile.x,tile.y)?.color==tile.color,"All40 source colors required.");
            var families=(string[])typeof(GameplayHUD).GetField("goalFamilies",Proof.Hidden).GetValue(game.GetComponent<GameplayHUD>());Need(families.SequenceEqual(new[]{"rainlight","millcart"}),"Source light/Turtle HUD order differs.");
            var snapshot=game.Model.Snapshot();var pose=new BoardPresentation{columns=8,rows=10,ReferenceChapterTwo=true,TurtleRoll51=true,CabinetColors431=true};
            var visible=pose.Sample(null,snapshot,0,0).Where(Proof.IsTurtle).ToArray();Need(visible.Length==4&&visible.All(d=>d.key=="turtle_1"),"Four approved idle poses required.");
            foreach(var d in visible)ActualBody(d);
            Need(game.Model.Goals["rainlight"]==32&&game.Model.Goals["millcart"]==4,"Opening must retain all32 lights and four animal goals.");
            var presentation=(BoardPresentation)Presentation.GetValue(game);var draws=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).ToArray();game.GetComponentsInChildren(false,sprites);
            foreach(var p in game.Model.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor))Need(CabinetActualState(draws,p.id,p.x,p.y,p.hp,p.color),"Opening cabinet root does not own its approved closed SpriteRenderer.");
            foreach(var d in pose.Sample(null,snapshot,0,0).Where(d=>d.bank=="body"&&d.key.StartsWith("tile",StringComparison.Ordinal)))ActualFallBody(d);
        }
        SpriteRenderer ActualBody(DrawSprite draw)
        {
            game.GetComponentsInChildren(false,sprites);Texture2D expected=draw.key=="turtle_shell"?shell:draw.key=="turtle_retract"?retract:idle;
            var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            var matching=sprites.Where(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==expected&&s.sortingOrder==draw.order&&Vector3.Distance(s.transform.localPosition,point)<.002f).ToArray();
            Need(matching.Length==1,"Actual renderer missing/duplicates exact actor pose: "+draw.pieceId+" "+draw.key+" @"+draw.x+","+draw.y);
            float delta=Math.Abs(Mathf.DeltaAngle(matching[0].transform.localEulerAngles.z,draw.angle));
            if(ChapterTwoTurtle54ScreenCapture.DiagnosticMode&&delta>.00001f)rotationDeltas.Add(new RotationDelta{context=context,key=draw.key,frame=Time.frameCount,actorId=draw.pieceId,age=game.VerificationPlaybackAge,expected=draw.angle,actual=matching[0].transform.localEulerAngles.z,delta=delta,frameDelta=Time.unscaledDeltaTime,scaledFrameDelta=Time.deltaTime,targetHz=Application.targetFrameRate,unityEqual=matching[0].transform.localRotation==Quaternion.Euler(0,0,draw.angle)});
            if(delta>=.1f&&!rotationFaultPending){var actual=matching[0];var expectedQuat=Quaternion.Euler(0,0,draw.angle);var phase=(BoardStep)Current.GetValue(game);
                var diagnostic=new RotationMismatch{context=context,seed=(int)game.CurrentSeed,actionIndex=action,frame=Time.frameCount,actorId=draw.pieceId,age=game.VerificationPlaybackAge,expectedAngle=draw.angle,actualEuler=actual.transform.localEulerAngles.z,deltaAngle=delta,quaternionAngle=Quaternion.Angle(actual.transform.localRotation,expectedQuat),unityQuaternionEqual=actual.transform.localRotation==expectedQuat,actualRotation=actual.transform.localRotation,expectedRotation=expectedQuat,actualPosition=actual.transform.localPosition,actualScale=actual.transform.localScale,renderer=actual.name,parent=actual.transform.parent?actual.transform.parent.name:"",fingerprint=CampaignReplayRules.Fingerprint(game.Model),expectedDraw=draw.Copy(),phase=phase,tracks=phase==null?new List<Proof.Track>():Proof.Tracks(phase).ToList()};
                diagnostic.rawTurn=accepted;var presentation=(BoardPresentation)Presentation.GetValue(game);diagnostic.fullDraws=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).Select(d=>d.Copy()).ToArray();
                var pool=(List<SpriteRenderer>)typeof(GameplayScreen).GetField("pool",Proof.Hidden).GetValue(game);int poolIndex=pool.IndexOf(actual);diagnostic.poolIndex=poolIndex;
                if(poolIndex>=0){var states=(IList)typeof(GameplayScreen).GetField("renderStates",Proof.Hidden).GetValue(game);var state=states[poolIndex];var flags=Proof.Hidden|BindingFlags.Public;var type=state.GetType();diagnostic.cacheFound=true;diagnostic.cachedAngle=(float)type.GetField("angle",flags).GetValue(state);diagnostic.cachedRotation=(Quaternion)type.GetField("rotation",flags).GetValue(state);diagnostic.cachedPosition=(Vector3)type.GetField("position",flags).GetValue(state);diagnostic.cachedEqualsRequested=diagnostic.cachedRotation==expectedQuat;diagnostic.cachedEqualsActual=diagnostic.cachedRotation==actual.transform.localRotation;}
                File.WriteAllText(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,"RotationMismatch.json"),JsonUtility.ToJson(diagnostic,true));rotationFaultPending=true;StartCoroutine(CaptureRotationFault());
            }
            Need(delta<.1f,"Actual renderer rotation disagrees with owned actor draw: actor="+draw.pieceId+" expected="+draw.angle+" actual="+matching[0].transform.localEulerAngles.z+" delta="+delta);return matching[0];
        }
        IEnumerator CaptureRotationFault(){yield return new WaitForEndOfFrame();Texture2D pixels=null;try{pixels=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,"RotationMismatch.png"),pixels.EncodeToPNG());}finally{if(pixels)UnityEngine.Object.Destroy(pixels);rotationFaultPending=false;}}
        void ActualFallBody(DrawSprite draw){var bank=(M46AtlasBank)typeof(GameplayScreen).GetField("bank",Proof.Hidden).GetValue(game);var sprite=bank.Get(draw);var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});Need(sprites.Count(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sprite.rect==sprite.rect&&s.sortingOrder==draw.order&&Vector3.Distance(s.transform.localPosition,point)<.002f)==1,"Existing actor fall lacks its exact actual renderer.");}
        public void Queue(string label,TurtleRollActivation roll,float local,string phase,DrawSprite draw=null)
        {
            string name=context+"_Seed"+game.CurrentSeed+"_A"+action+"_"+label;if(!queued.Add(name))return;
            shots.Enqueue(new Request{row=new Proof.Frame{name=name,context=context,seed=(int)game.CurrentSeed,actionIndex=action,actorId=roll?.actorId??0,sourceId=roll?.sourceId??"",age=game.VerificationPlaybackAge,x=draw?.x??0,y=draw?.y??0,angle=draw?.angle??0,key=draw?.key??phase}});
        }
        void LateUpdate()
        {
            if(!game||!game.InitializationComplete||action<0||fault!=null)return;
            try{
                Need(game.CurrentLevel==54,"Actual observer escaped Level54.");var phase=(BoardStep)Current.GetValue(game);if(phase==null){ObserveCabinetsIdle();ObserveBornEndpoints();return;}
                float age=game.VerificationPlaybackAge;BindCompiledFalls();BindCompiledCabinets();game.GetComponentsInChildren(false,sprites);var presentation=(BoardPresentation)Presentation.GetValue(game);var all=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).ToArray();var draws=all.Where(Proof.IsTurtle).ToArray();
                Need(draws.Select(d=>d.pieceId).Distinct().Count()==draws.Length,"Actual renderer duplicate owned Turtle body.");
                foreach(var d in draws)ActualBody(d);
                for(int i=0;i<draws.Length;i++)for(int j=i+1;j<draws.Length;j++){Need(Math.Abs(draws[i].x-draws[j].x)>=.60f||Math.Abs(draws[i].y-draws[j].y)>=.60f,"Actual different Turtle bodies overlap.");report.actorPairSamples++;}
                ObserveCabinets(phase,age,all);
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
                foreach(var witness in activeFalls.Where(w=>w.expected.actionIndex==action&&w.rawPassed&&w.compiledPassed&&(!w.seenMoving||w.expected.spawned&&!w.entrySeen))){
                    var e=witness.expected;if(!ReferenceEquals(phase,witness.owner.phase))continue;float elapsed=age+e.phasePrefix;if(elapsed<e.motionStart||elapsed>=e.motionEnd)continue;
                    var leg=e.compiledLegs.SingleOrDefault(l=>elapsed>=l.start&&elapsed<l.end);if(leg==null)continue;
                    var body=all.SingleOrDefault(d=>d.pieceId==e.id&&d.bank=="body"&&d.alpha>.1f&&(e.family=="millcart"?d.key=="turtle_1":d.key==BoardPresentation.BodyKey(new Piece{family="gem",color=e.color})));if(body==null)continue;
                    float dx=leg.toX-leg.fromX,dy=leg.toY-leg.fromY,length=dx*dx+dy*dy;float progress=((body.x-leg.fromX)*dx+(body.y-leg.fromY)*dy)/length;if(progress<=.02f||progress>=.98f)continue;
                    if(Vector2.Distance(new Vector2(body.x,body.y),new Vector2(leg.fromX+dx*progress,leg.fromY+dy*progress))>.03f)continue;
                    float local=BoardPlayback.TrackAge(Proof.Playback(witness.owner.track),elapsed);if(!TileFall.Moving(witness.owner.motion,local))continue;
                    TileFall.Position(witness.owner.motion,local,out float ex,out float ey);Need(Math.Abs(body.x-ex)<.015f&&Math.Abs(body.y-ey)<.015f,"Actual fall pose differs from its own dated compiled owner.");
                    ActualFallBody(body);if(e.family=="millcart")Need(Math.Abs(body.angle)<.001f,"Falling Turtle must be upright.");
                    if(e.spawned&&!witness.entrySeen&&body.y>9.05f&&body.y<9.45f){witness.entrySeen=true;Queue("Gap_"+e.id+"_TopEntry",null,age,"top_entry_birth",body);}
                    if(e.spawned&&!(body.y>e.toY+.02f&&body.y<Math.Min(1.45f,e.toY+.9f)))continue;
                    if(witness.seenMoving)continue;witness.seenMoving=true;witness.age=age;witness.elapsedWholeTurn=elapsed;witness.actualPhaseStartedClock=game.VerificationPlaybackClock-age;witness.x=body.x;witness.y=body.y;witness.frame=(e.spawned?"Gap_":"ExistingActor_")+e.id+"_Step"+e.rawStepIndex;
                    if(e.spawned){report.gapBirths++;witness.lowerObservationMode="moving_lower";}else report.actorFallSamples++;Queue(witness.frame,null,age,e.spawned?"top_born_lower_fall":"existing_actor_falling",body);
                }
            }catch(Exception e){fault=e;report.error=e.ToString();Save();}
        }
        public void ValidateAction()
        {
            ThrowIfFaulted();Need(accepted!=null,"Actual model acceptance event absent.");ValidateCabinetAction();
            var raw=accepted.steps.Where(s=>s.turtleRoll!=null).ToArray();foreach(var s in raw){string key=Proof.Key(s.turtleRoll);Need(poses.TryGetValue(key,out var n)&&n.retract>0&&n.rotation>0&&n.emerge>0,"Real screen skipped exact actor/source pose: "+key);report.rolls++;}
            foreach(var witness in activeFalls.Where(w=>w.expected.actionIndex==action))Need(witness.rawPassed&&witness.compiledPassed&&(witness.expected.spawned?witness.entrySeen&&(witness.seenMoving||witness.endpointSeen):witness.seenMoving),"Qualified same-ID/rawstep/window fall motion lacks its positive actual moving renderer: "+witness.expected.id);
        }
        IEnumerator CaptureShots()
        {
            while(true){yield return new WaitForEndOfFrame();
                while(shots.Count>0){var request=shots.Dequeue();request.pixels=ScreenCapture.CaptureScreenshotAsTexture();pending.Enqueue(request);}
                if(game.Busy||CabinetActionPending||EndpointActionPending)continue;
                while(pending.Count>0){var request=pending.Dequeue();try{File.WriteAllBytes(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,request.row.name+".png"),request.pixels.EncodeToPNG());report.frames.Add(request.row);report.screenFrames++;}finally{UnityEngine.Object.Destroy(request.pixels);}}
            }
        }
        void OnGUI(){if(context=="Natural")return;GUI.Box(new Rect(0,Screen.height-54,Screen.width,54),"LEVEL54 CONTROLLED COMPONENT / NOT REFERENCE OPENING\n"+context);}
        void OnDestroy(){if(game)game.ModelTurnAccepted-=Accepted;foreach(var p in pending)if(p.pixels)UnityEngine.Object.Destroy(p.pixels);}
    }
}
#endif
