#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    // Clone-only development fixture. Startup never automates or advances beyond 52.
    public sealed partial class ChapterTwoAndroidProbe : MonoBehaviour
    {
        public const string Package = "com.hotr.chaptertwo20261123";
        public const string Revision = "level52-turtles-eggs-v1";
        public GameplayUIAssets uiAssets;
        public TextAsset checkedReplays, checkedRetryReplays, checkedTurtleFixtures;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Swap = typeof(GameplayScreen).GetMethod("PlayerSwap", Private);
        static readonly MethodInfo Tap = typeof(GameplayScreen).GetMethod("PlayerTap", Private);
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        static readonly FieldInfo PowerActivation=typeof(BoardStep).GetField("powerActivationId");
        static readonly FieldInfo LiveDrawBuffer=typeof(BoardPresentation).GetField("drawBuffer",Private);
        [Serializable] public sealed class TurtleClockAudit {public string fixture,sourceId;public int seed,actionIndex,actorId;public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;public bool passed;}
        [Serializable] public sealed class EggExpectation {public int actionIndex,rawStepIndex,id,hpBefore,hpAfter;public float fromX,fromY,toX,toY;}
        [Serializable] public sealed class EggWitnessAudit {public string fixture;public int seed;public EggExpectation expected;public bool rawPassed,seenMoving,posePassed;public int observedFrames;}
        [Serializable] public sealed class ActorOpening {public int seed,actorId,x,y;}
        [Serializable] public sealed class ActorDelivery {public string fixture;public int seed,actionIndex,actorId,x,y;}
        [Serializable] public sealed class EggFallAudit {public int seed,actionIndex,id,observedFrames;public float fromX,fromY,toX,toY;public bool seenMoving;}
        [Serializable] public sealed class Command { public string id, command; }
        [Serializable] public sealed class ActionAudit {
            public string kind, before, after, input;
            public int seed, index, moves, eggs, carts;
        }
        [Serializable] public sealed class RouteAudit {
            public int seed, actions, movesLeft;
            public string opening, terminal;
            public bool won, checkpointPassed;
        }
        [Serializable] public sealed class TurtleFixtureSet {
            public int version, level;
            public string definitionSHA256;
            public TurtleFixture[] cases;
        }
        [Serializable] public sealed class TurtleFixture {
            public string name,caseType;
            public bool component;
            public string definitionJson, definitionSHA256;
            public string initialCheckpointJson,initialCheckpointSHA256;
            public CampaignReplay route;
            public TurtleExpectation[] expectations;
            public EggExpectation[] eggExpectations;
            public bool eggCoverageDeclared;
            public ChronologyExpectation[] chronologyExpectations;
            public PowerItemExpectation[] itemExpectations;
        }
        [Serializable] public sealed class ChronologyExpectation {
            public int actionIndex,movingId,color,firstOriginId,secondOriginId,firstClearPieceId;
            public int fromX,fromY,toX,toY,fallRawStepIndex,hitRawStepIndex;
            public string firstSourceId,secondSourceId;
            public float firstContactTime,secondContactTime,firstHitGlobal,fallStart,fallEnd,secondHitGlobal;
        }
        [Serializable] public sealed class FallerSample {
            public int frame;
            public float wall,elapsed,localX,localY;
            public bool visible;
        }
        [Serializable] public sealed class ChronologyAudit {
            public string fixture;
            public ChronologyExpectation expected;
            public bool rawPassed,compiledPassed,seenInitial,seenFalling,seenLane,seenAbsentAfterHit,posePassed;
            public float baseClock=-1,firstHitGlobal,fallStart,fallEnd,secondHitGlobal;
            public List<FallerSample> samples=new List<FallerSample>();
        }
        [Serializable] public sealed class VideoReady {public string runId,commandId,fixture;}
        [Serializable] public sealed class TurtleExpectation {
            public int actionIndex, actorId, row, direction,fromX,toX;
            public string sourceKind,sourceId,clockConvention;
            public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;
            public bool requireTravel = true;
            public int barrierX=-1,barrierY=-1,barrierHpBefore,barrierHpAfter;
            public string barrierFamily;
            public bool barrierContact;
        }
        [Serializable] public sealed class TurtleRollAudit {
            public int seed, actionIndex, actorId, row, direction, fromX, toX;
            public int retractFrames, shellFrames, emergeFrames,rotatedShellFrames;
            public string sourceKind, sourceId, fixture,caseType, shellScreenshot = "";
            public bool contactVerified, directBodyContact, idleAfter,component,posePassed;
            public int barrierX=-1,barrierY=-1,barrierHpBefore,barrierHpAfter;
            public string barrierFamily;
            public bool barrierContact;
            public float maxObservedFrameGapMs;
            public string captureRole="";
            public List<PoseSample> samples=new List<PoseSample>();
            [NonSerialized] public int lastSampleFrame=-1;
        }
        [Serializable] public sealed class PoseSample {
            public int frame;
            public float wall,age,outerAge,localX,localY,angle;
            public string key;
        }
        [Serializable] public sealed class CaptureAudit {
            public string name,fixture,sourceId,role;
            public int frame;
            public float wall,age,localAge,readbackMs,encodeMs,writeMs,totalMs,deferredMs,blockingMs;
            public bool capturedWhileBusy,encodedAfterCommand;
        }
        sealed class PendingCapture {
            public Texture2D texture;
            public TurtleRollAudit selected;
            public CaptureAudit audit;
            public double started,readFinished;
        }
        [Serializable] public sealed class FixtureAudit {
            public string name,definitionSHA256,opening,terminal,status;
            public bool component;
            public int actions,hammerSpent;
        }
        [Serializable] public sealed class Result {
            public string revision = Revision;
            public string status="INITIALIZING", runId, commandId="", commandState="", package, device, unity, error="";
            public string scope="Level52 Turtle/timing review only. Interactive by default. Explicit run52 requires a real OS guided swipe, fresh natural clears, exact-source pose/rotation checks and labelled component contracts. Representative GPU captures include measured overhead. No profile/reward/provider/store/human-balance, owner approval or release claim.";
            public string timeUnits="Pose wall/local age/outer age use seconds; capture and report elapsed fields use milliseconds. Pose localX is the actual SpriteRenderer local coordinate.";
            public string configSHA256, routeSHA256, retrySHA256, fixtureSHA256, fingerprint, mode="manual", screenshot="";
            public int checks, errors, exceptions, currentLevel, moves, eggs, carts, turn, manualActions, automationActions;
            public int frames, materialFaults, boundsFaults, topSpawns, eggsRemoved, deliveries, sweeps;
            public int width, height, fromX, fromY, toX, toY;
            public List<TurtleClockAudit> turtleClocks=new List<TurtleClockAudit>();
            public List<ActorOpening> openingActors=new List<ActorOpening>();
            public List<ActorDelivery> actorDeliveries=new List<ActorDelivery>();
            public List<EggFallAudit> eggFalls=new List<EggFallAudit>();
            public bool multiActorPassed,sharedColumnDeliveryPassed,sharedColumnVideoAcknowledged;
            public int turtleComponentVideos,coverageEggVideos,expectedFixtureCases,eggWitnessesRequired,eggWitnessesValidated;
            public List<EggWitnessAudit> eggWitnesses=new List<EggWitnessAudit>();
            public List<ActorDelivery> componentDeliveries=new List<ActorDelivery>();
            public bool firstOsSwipePassed, retryPassed, continueStayed52, manualFresh, automationPassed;
            public List<ActionAudit> actions=new List<ActionAudit>();
            public List<RouteAudit> routes=new List<RouteAudit>();
            public List<TurtleRollAudit> turtleRolls=new List<TurtleRollAudit>();
            public List<FixtureAudit> fixtures=new List<FixtureAudit>();
            public List<CaptureAudit> captures=new List<CaptureAudit>();
            public List<ChronologyAudit> chronology=new List<ChronologyAudit>();
            public int chronologyRequired,chronologyValidated;
            public List<PowerItemAudit> powerItems=new List<PowerItemAudit>();
            public int powerItemsRequired,powerItemsValidated,powerItemVideos,oneCellVideoHandshakes;
            public int itemPrefixDeferrals,itemFullQueueChecks;
            public string activeFixture="",activeCaseType="";
            public int naturalRepresentativeCaptures,barrierRepresentativeCaptures,shortRepresentativeCaptures;
            public bool oneCellComponentPassed;
            public int reportWrites;
            public int deferredReportRequests,reportWritesDuringCommand,maxPendingCaptures,discardedCaptures;
            public float lastReportWriteMs,maxReportWriteMs;
            public int fixtureActions, fixtureCases, requiredTurtleExpectations;
            public int poseValidatedActivations;
            public int overlappingBodyFaults;
            public int expectedActions, expectedAuthoredActions;
            public string authoredOpening;
            public bool turtleCoveragePassed, lowerRowMatchPassed, directPowerBodyPassed,naturalDirectPowerBodyPassed, leftRollPassed, rightRollPassed, shellArtPassed;
            public List<string> screenshots=new List<string>();
        }
        GameplayScreen game;
        GameplayUIAssets previewAssets;
        Result result;
        CampaignReplay authored;
        string directory, runPrefix="Manual";
        bool automating, ready, saving, showIntroduction, testingFixture,reportSaveRequested;
        string fixtureName = "";
        int requestedActionIndex=-1;
        TurtleFixtureSet turtleFixtures;
        TextAsset authoredDefinition;
        readonly Dictionary<string,TurtleRollAudit> rollAudits=new Dictionary<string,TurtleRollAudit>();
        readonly Dictionary<string,TurtleRollAudit> shellShots=new Dictionary<string,TurtleRollAudit>();
        readonly HashSet<string> capturedRoles=new HashSet<string>();
        readonly HashSet<string> claimedRoles=new HashSet<string>();
        readonly Dictionary<TurtleRollAudit,double> previousPoseWall=new Dictionary<TurtleRollAudit,double>();
        readonly Dictionary<int,string> activeBodySources=new Dictionary<int,string>();
        TurtleRollAudit lastObservedShell;
        M46AtlasBank poseBank;
        Texture2D idleTexture,retractTexture,shellTexture;
        readonly List<SpriteRenderer> poseRenderers=new List<SpriteRenderer>(512);
        readonly List<Renderer> auditRenderers=new List<Renderer>(512);
        readonly List<Material> auditMaterials=new List<Material>(4);
        double sampleEpoch;
        readonly List<ChronologyAudit> activeChronology=new List<ChronologyAudit>();
        static double Wall()=>System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
        uint retrySeed;
        readonly Queue<string> shots=new Queue<string>();
        readonly Queue<PendingCapture> pendingCaptures=new Queue<PendingCapture>();
        readonly HashSet<string> queuedShots=new HashSet<string>(), commandIds=new HashSet<string>();
        GameplayHUD Hud=>game.GetComponent<GameplayHUD>();
        T Read<T>(string name)=>(T)typeof(GameplayScreen).GetField(name,Private).GetValue(game);
        string At(string name)=>Path.Combine(directory,name);
        static string PlayerFiles() {
#if UNITY_ANDROID && !UNITY_EDITOR
            using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var files=activity.Call<AndroidJavaObject>("getFilesDir"))
                return files.Call<string>("getAbsolutePath");
#else
            return Application.persistentDataPath;
#endif
        }
        public static bool ValidCommand(Command command)=>command!=null&&!string.IsNullOrEmpty(command.id)&&
            command.id.Length<=64&&command.id.All(c=>c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9')&&
            new[]{"run52","restart52","status52","capture52"}.Contains(command.command);
        void Need(bool condition,string detail) { result.checks++;if(!condition)throw new InvalidOperationException(detail); }
        void Save() {
            if(result==null||saving)return;
            if(ready&&game&&game.Busy&&result.error.Length==0){reportSaveRequested=true;result.deferredReportRequests++;return;}
            saving=true;
            try {
                if(game&&game.Model!=null) {
                    result.currentLevel=game.CurrentLevel;result.moves=game.Model.Moves;result.turn=game.Model.Turn;
                    result.eggs=game.Model.Goals.TryGetValue("egg",out int eggs)?eggs:0;result.carts=game.Model.Goals.TryGetValue("millcart",out int carts)?carts:0;
                    result.fingerprint=CampaignReplayRules.Fingerprint(game.Model);
                }
                double writeStarted=Wall();result.reportWrites++;
                if(ready&&game&&game.Busy)result.reportWritesDuringCommand++;
                File.WriteAllText(At("ChapterTwoAndroid.json"),JsonUtility.ToJson(result,true));
                result.lastReportWriteMs=(float)((Wall()-writeStarted)*1000);
                result.maxReportWriteMs=Mathf.Max(result.maxReportWriteMs,result.lastReportWriteMs);
                reportSaveRequested=false;
            } finally { saving=false; }
        }
        void Fail(string message) {
            if(result.error.Length==0)result.error=message;
            DiscardPendingCaptures();reportSaveRequested=false;
            result.status="FAIL_LEVEL52_ANDROID";result.commandState="FAILED";
            if(game)game.ReviewInputBlocked=true;Save();
        }
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void OnGUI() {
            if(!testingFixture)return;
            var previous=GUI.color;GUI.color=new Color(1,.9f,.4f);
            var style=new GUIStyle(GUI.skin.box){fontSize=Mathf.Max(18,Screen.width/35),alignment=TextAnchor.MiddleCenter};
            GUI.Box(new Rect(0,Screen.height-64,Screen.width,64),"LEVEL 52 "+(previewAssets.boards.levels[51]==authoredDefinition?"NATURAL COVERAGE":"COMPONENT TEST - NOT REFERENCE BOARD")+"\n"+fixtureName,style);GUI.color=previous;
        }
        void Log(string message,string stack,LogType type) {
            if(result==null||type!=LogType.Exception&&type!=LogType.Error&&type!=LogType.Assert)return;
            if(type==LogType.Exception)result.exceptions++;else result.errors++;Fail(message);
        }
        IEnumerator Start() {
            sampleEpoch=Wall();
            directory=PlayerFiles();Directory.CreateDirectory(directory);
            result=new Result{runId=Guid.NewGuid().ToString("N"),package=Application.identifier,device=SystemInfo.deviceModel,unity=Application.unityVersion};
            // Ignore commands left by an earlier process; launch always stays manual.
            if(File.Exists(At("Level52Command.json")))File.Delete(At("Level52Command.json"));
            StartCoroutine(CaptureShots());yield return Guard(Driver());
        }
        IEnumerator Guard(IEnumerator routine) {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0&&result.error.Length==0) {
                object value=null;bool moved=false;
                try { moved=stack.Peek().MoveNext();if(moved)value=stack.Peek().Current; }
                catch(Exception error) { Fail(error.ToString()); }
                if(result.error.Length>0)yield break;
                if(!moved){stack.Pop();continue;}
                if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator Driver() {
            Need(Application.identifier==Package,"Isolated QA package required.");
            Need(PowerActivation!=null&&LiveDrawBuffer!=null,"Chronology source identity/live draw metadata required.");
            Need(uiAssets&&uiAssets.boards&&uiAssets.boards.levels.Length>=52&&checkedReplays&&checkedRetryReplays&&checkedTurtleFixtures,"Revised Level52 assets, fresh routes and Turtle contact fixtures required.");
            authored=JsonUtility.FromJson<CampaignReplaySet>(checkedReplays.text).runs.Single(r=>r.level==52&&r.seed==52017);
            Need(authored.seed==52017&&authored.budget==40&&authored.expectedStatus=="Won"&&authored.actions!=null&&authored.actions.Length>0&&authored.actions.Length<=40,"Newly qualified authored Turtle route required.");
            var first=authored.actions[0];
            Need(first.kind=="swap"&&((first.ax==0&&first.ay==6&&first.bx==0&&first.by==5)||(first.ax==0&&first.ay==5&&first.bx==0&&first.by==6))&&Swap!=null&&Tap!=null&&Position!=null,"Guided cells or GameplayScreen handlers differ.");
            result.configSHA256=ProfileJson.Hash(uiAssets.boards.levels[51].text);
            authoredDefinition=uiAssets.boards.levels[51];
            result.routeSHA256=ProfileJson.Hash(checkedReplays.text);
            result.retrySHA256=checkedRetryReplays?ProfileJson.Hash(checkedRetryReplays.text):"not supplied";
            result.fixtureSHA256=ProfileJson.Hash(checkedTurtleFixtures.text);
            result.authoredOpening=authored.actions[0].before;result.expectedAuthoredActions=authored.actions.Length;
            turtleFixtures=JsonUtility.FromJson<TurtleFixtureSet>(checkedTurtleFixtures.text);
            Need(turtleFixtures!=null&&turtleFixtures.version==1&&turtleFixtures.level==52&&
                turtleFixtures.definitionSHA256==result.configSHA256&&turtleFixtures.cases!=null&&turtleFixtures.cases.Length>0,
                "Turtle fixtures must qualify the exact current definition.");
            foreach(var fixture in turtleFixtures.cases) {
                if(string.IsNullOrEmpty(fixture.caseType))fixture.caseType=fixture.component?"multi_turtle":"natural";
                fixture.eggExpectations=fixture.eggExpectations??Array.Empty<EggExpectation>();
                fixture.expectations=fixture.expectations??Array.Empty<TurtleExpectation>();
                fixture.chronologyExpectations=fixture.chronologyExpectations??Array.Empty<ChronologyExpectation>();
                fixture.itemExpectations=fixture.itemExpectations??Array.Empty<PowerItemExpectation>();
            }
            result.expectedFixtureCases=turtleFixtures.cases.Length;
            previewAssets=Instantiate(uiAssets);previewAssets.boards=Instantiate(uiAssets.boards);
            previewAssets.boards.levels=uiAssets.boards.levels.Take(52).ToArray();
            Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;GameLocale.Select(0);
            game=new GameObject("Level52 owner review").AddComponent<GameplayScreen>();game.enabled=false;
            game.uiAssets=previewAssets;game.initialLevel=52;game.initialSeed=(uint)authored.seed;game.showLevelIntro=false;
            game.playbackSpeed=1;game.HintsEnabled=true;game.ManualPlaytestProtected=true;game.ReviewInputBlocked=true;game.ModelTurnAccepted+=Accepted;
            game.StepStarted+=ChronologyStepStarted;
            game.LevelLoaded+=number=>{if(number!=52)Fail("This review must never load another level.");};
            game.enabled=true;yield return Ready();BindHud();CheckOpening(authored);
            HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
            yield return null;yield return new WaitForEndOfFrame();
            ready=true;yield return ManualReady();
            while(result.error.Length==0) {
                if(showIntroduction){showIntroduction=false;yield return Ready();yield return ManualReady();}
                if(!File.Exists(At("Level52Command.json"))){yield return null;continue;}
                Command command=null;
                try{command=JsonUtility.FromJson<Command>(File.ReadAllText(At("Level52Command.json")));}
                catch(Exception error){result.commandState="REJECTED: "+error.Message;}
                File.Delete(At("Level52Command.json"));
                if(!ValidCommand(command)){result.commandState="REJECTED_LEVEL52_COMMAND";Save();continue;}
                if(!commandIds.Add(command.id)){result.commandState="DUPLICATE_IGNORED";Save();continue;}
                result.commandId=command.id;result.commandState="RUNNING";Save();
                if(command.command=="run52")yield return Automatic();
                else if(command.command=="restart52"){UseAuthoredDefinition();Reset((uint)authored.seed);yield return Ready();CheckOpening(authored);yield return ManualReady();}
                else if(command.command=="capture52")yield return Shot("HostCapture_"+command.id+".png");
                result.commandState="DONE";Save();
            }
        }
        void BindHud() {
            retrySeed=(uint)authored.seed;
            Hud.RetryPressed=()=>{Reset(retrySeed);if(!automating)showIntroduction=true;};
            Hud.ContinuePressed=()=>{result.continueStayed52=true;Reset((uint)authored.seed);if(!automating)showIntroduction=true;};
        }
        void Reset(uint seed) {
            Hud.Close(false);game.SetPause(false);game.ReviewInputBlocked=true;requestedActionIndex=-1;
            game.DeferTerminalPresentation=automating;game.Load(51,seed,"level52_qa_retry");
        }
        void UseAuthoredDefinition() {previewAssets.boards.levels[51]=authoredDefinition;testingFixture=false;fixtureName="";activeChronology.Clear();activePowerItems.Clear();game.pendingCheckpoint=null;result.activeFixture=result.activeCaseType="";}
        IEnumerator Ready() {
            float until=Time.realtimeSinceStartup+100;
            while((!game.InitializationComplete||game.Model==null||game.Busy||pendingCaptures.Count>0)&&Time.realtimeSinceStartup<until)yield return null;
            Need(game.InitializationComplete&&game.Model!=null&&!game.Busy&&pendingCaptures.Count==0&&string.IsNullOrEmpty(game.StartingPowerError),"Gameplay readiness/animation/capture timeout: "+game.StartingPowerError);
            yield return new WaitForEndOfFrame();
            var currentBank=Read<M46AtlasBank>("bank");
            if(poseBank!=currentBank) {
                poseBank=currentBank;idleTexture=game.ObstacleIntroductionSprite("turtle_1").texture;
                retractTexture=game.ObstacleIntroductionSprite("turtle_retract").texture;shellTexture=game.ObstacleIntroductionSprite("turtle_shell").texture;
            }
        }
        void CheckOpening(CampaignReplay route) {
            var b=game.Model;b.Validate();
            Need(game.CurrentLevel==52&&previewAssets.boards.levels.Length==52&&b.Level.id=="C02_L052"&&
                b.Level.chapterTwoReferenceVersion==1&&b.Level.turtleRollVersion==1&&b.Level.fallingEggs&&
                b.Level.columns==9&&b.Level.rows==9&&b.Active.Count==81&&b.Pieces.Count==81&&
                b.Moves==40&&b.Turn==0&&b.Status=="Playing","Wrong Level52 opening.");
            Need(b.Goals.Count==2&&b.Goals["egg"]==74&&b.Goals["millcart"]==3&&
                b.Pieces.Values.Count(p=>p.family=="egg"&&p.hp==1)==74&&
                b.Pieces.Values.Count(p=>p.family=="millcart")==3&&
                new[]{6,7,8}.All(y=>b.At(1,y)?.family=="millcart")&&
                b.Pieces.Values.Count(p=>p.family=="gem")==4&&
                b.At(0,5)?.color==1&&b.At(0,6)?.color==5&&b.At(0,7)?.color==1&&b.At(0,8)?.color==1&&
                b.Pieces.Values.All(p=>p.family!="power"),"Exact eggs/Turtles/colors or starting powers differ.");
            Need(game.CurrentSeed==(uint)route.seed&&CampaignReplayRules.Fingerprint(b)==route.actions[0].before,"Opening differs from checked route.");
            Need(Stock(),"Opening changed isolated stock.");CheckCheckpoint();CheckHud();CheckConservation();
            game.GetComponentsInChildren(false,poseRenderers);
            foreach(var actor in b.Pieces.Values.Where(p=>p.family=="millcart")) {
                Need(PoseRenderer("turtle_1",actor.id)!=null,"Actor-specific idle Turtle renderer missing: "+actor.id);
                if(!result.openingActors.Any(a=>a.seed==route.seed&&a.actorId==actor.id))
                    result.openingActors.Add(new ActorOpening{seed=route.seed,actorId=actor.id,x=actor.x,y=actor.y});
            }
            var turtle=game.ObstacleIntroductionSprite("turtle_1");
            Need(turtle&&Hud.MillCartGoalIcon&&Hud.MillCartGoalIcon.texture==turtle.texture,"Approved Turtle goal artwork missing.");
            var camera=Read<Camera>("view");var root=Read<Transform>("root");var move=authored.actions[0];
            Vector3 Point(int x,int y)=>camera.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)x,(float)y})));
            var from=Point(move.ax,move.ay);var to=Point(move.bx,move.by);
            result.width=Screen.width;result.height=Screen.height;result.fromX=Mathf.RoundToInt(from.x);
            result.fromY=Screen.height-Mathf.RoundToInt(from.y);result.toX=Mathf.RoundToInt(to.x);result.toY=Screen.height-Mathf.RoundToInt(to.y);
        }
        void CheckConservation() {
            game.Model.Goals.TryGetValue("egg",out int eggGoal);
            Need(eggGoal==game.Model.Pieces.Values.Count(p=>p.family=="egg"),"Egg goal/live-piece conservation failed.");
            Need(game.Model.Goals["millcart"]==game.Model.Pieces.Values.Count(p=>p.family=="millcart"),"Turtle goal/live-actor conservation failed.");
        }
        bool Stock() {var s=Read<BoosterInventory>("inventory");return s.hammer==3&&s.axe==3&&s.ram==3&&s.atlas==3;}
        void CheckCheckpoint() {
            var b=game.Model;var state=b.Checkpoint();
            var restored=BoardModel.FromCheckpoint(b.Level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(state)));
            Need(CampaignReplayRules.Fingerprint(b)==CampaignReplayRules.Fingerprint(restored)&&restored.Checkpoint().random==state.random,"Exact checkpoint/RNG recovery failed.");
        }
        void CheckHud() {
            var moves=(Text)typeof(GameplayHUD).GetField("moves",Private).GetValue(Hud);
            var families=(string[])typeof(GameplayHUD).GetField("goalFamilies",Private).GetValue(Hud);
            var counters=(IList)typeof(GameplayHUD).GetField("goalCounters",Private).GetValue(Hud);
            Need(moves.text==game.Model.Moves.ToString()&&families.Length==game.Model.Goals.Count,"Settled move/goal HUD mismatch.");
            for(int i=0;i<families.Length;i++) {
                int count=game.Model.Goals[families[i]];
                Need(((Text)counters[i]).text==(count==0?"\u2713":count.ToString()),"Settled goal counter mismatch: "+families[i]);
            }
        }
        IEnumerator ManualReady() {
            automating=false;result.mode="manual";runPrefix="Manual";retrySeed=(uint)authored.seed;
            game.DeferTerminalPresentation=false;game.ReviewInputBlocked=false;game.HintsEnabled=true;game.SetPause(false);
            result.manualFresh=game.Model.Turn==0&&game.CurrentLevel==52;
            result.status=result.automationPassed?"PASS_LEVEL52_ANDROID_MANUAL_READY":"MANUAL_LEVEL52_READY";Save();
            yield return Shot(result.automationPassed?"FinalManualOpening.png":"ManualFreshOpening.png");
            var card=ObstacleIntroductionRules.Plan(game.Model.Level,51,false,false).FirstOrDefault(c=>c.Family=="millcart");
            Need(card!=null,"Actual Turtle introduction required.");
            var introduction=game.ObstacleIntroductionSprite(card.ArtKey);
            Need(introduction&&introduction.texture==game.ObstacleIntroductionSprite("turtle_1").texture,"Introduction must display the revised idle Turtle.");
            Hud.ShowObstacleIntroduction(card,()=>game.SetPause(false),introduction);
            yield return Shot(result.automationPassed?"FinalManualIntroduction.png":"ManualIntroduction.png");Save();
        }
        IEnumerator Automatic() {
            Need(checkedRetryReplays,"Freshly qualified retry routes are required for automation.");
            var retries=JsonUtility.FromJson<CampaignReplaySet>(checkedRetryReplays.text).runs.Where(r=>r.level==52&&r.seed!=authored.seed).ToArray();
            Need(retries.Length==2&&retries.Select(r=>r.seed).OrderBy(s=>s).SequenceEqual(new[]{152036,252050})&&
                retries.All(r=>r.expectedStatus=="Won"&&r.actions!=null&&r.actions.Length>0),"Both current retry seeds must be qualified.");
            automating=true;result.mode="auto";result.automationPassed=false;result.manualFresh=false;result.firstOsSwipePassed=false;
            queuedShots.Clear();shots.Clear();shellShots.Clear();rollAudits.Clear();capturedRoles.Clear();claimedRoles.Clear();previousPoseWall.Clear();lastObservedShell=null;
            result.captures.Clear();result.naturalRepresentativeCaptures=result.barrierRepresentativeCaptures=result.shortRepresentativeCaptures=0;
            result.oneCellComponentPassed=false;
            result.screenshots.RemoveAll(name=>name.StartsWith("Authored")||name.StartsWith("Retry")||name.StartsWith("Component_")||name.StartsWith("Coverage_"));
            result.actions.Clear();result.routes.Clear();result.turtleRolls.Clear();result.fixtures.Clear();result.automationActions=result.fixtureActions=result.fixtureCases=result.requiredTurtleExpectations=0;
            result.poseValidatedActivations=0;
            result.overlappingBodyFaults=0;
            result.chronology.Clear();result.chronologyRequired=result.chronologyValidated=0;
            result.powerItems.Clear();activePowerItems.Clear();recordedItemKinds.Clear();queuedItemVideo=heldItemVideo=false;
            result.powerItemsRequired=result.powerItemsValidated=result.powerItemVideos=result.oneCellVideoHandshakes=0;
            result.deferredReportRequests=result.reportWritesDuringCommand=result.maxPendingCaptures=0;reportSaveRequested=false;
            result.itemPrefixDeferrals=result.itemFullQueueChecks=0;
            result.turtleCoveragePassed=result.lowerRowMatchPassed=result.directPowerBodyPassed=result.naturalDirectPowerBodyPassed=result.leftRollPassed=result.rightRollPassed=result.shellArtPassed=false;
            result.eggsRemoved=result.deliveries=result.sweeps=result.topSpawns=0;
            result.eggWitnesses.Clear();result.eggWitnessesRequired=result.eggWitnessesValidated=result.coverageEggVideos=0;result.componentDeliveries.Clear();result.sharedColumnDeliveryPassed=result.sharedColumnVideoAcknowledged=false;result.turtleComponentVideos=0;result.turtleClocks.Clear();result.openingActors.Clear();result.actorDeliveries.Clear();result.eggFalls.Clear();result.multiActorPassed=false;
            result.expectedActions=authored.actions.Length+retries.Sum(r=>r.actions.Length);
            UseAuthoredDefinition();
            runPrefix="Authored";Reset((uint)authored.seed);yield return Ready();CheckOpening(authored);yield return Shot("AuthoredOpening.png");
            requestedActionIndex=0;
            game.ReviewInputBlocked=false;result.status="WAIT_FIRST_OS52";result.commandState="WAIT_FIRST_OS52";Save();
            float until=Time.realtimeSinceStartup+180;
            while(game.Model.Turn==0&&Time.realtimeSinceStartup<until)yield return null;
            game.ReviewInputBlocked=true;
            Need(game.Model.Turn==1&&CampaignReplayRules.Fingerprint(game.Model)==authored.actions[0].after,"Real OS guided swipe missing or differs from checked first action.");
            result.firstOsSwipePassed=true;result.actions.Add(Audit(authored,0,"OS touch"));yield return Ready();CheckHud();CheckCheckpoint();
            CheckTurtleAction(authored.seed,0);
            CheckConservation();
            yield return Shot("AuthoredAfterGuidedSwipe.png");yield return PlayRoute(authored,1);
            foreach(var retry in retries.OrderBy(r=>r.seed)) {
                runPrefix="Retry"+retry.seed;retrySeed=(uint)retry.seed;Hud.RetryPressed.Invoke();
                yield return Ready();CheckOpening(retry);yield return Shot(runPrefix+"Opening.png");yield return PlayRoute(retry,0);
            }
            result.retryPassed=true;
            Need(result.routes.Count==3&&result.routes.All(r=>r.won)&&result.firstOsSwipePassed&&result.sweeps>=9&&
                result.deliveries==9&&result.eggsRemoved==222&&result.automationActions==result.expectedActions&&result.errors==0&&result.exceptions==0,"Three newly qualified routes must really win, sweep and deliver, with unchanged stock and no faults.");
            yield return PlayTurtleFixtures();
            Need(result.turtleCoveragePassed&&result.lowerRowMatchPassed&&result.directPowerBodyPassed&&result.naturalDirectPowerBodyPassed&&result.leftRollPassed&&result.rightRollPassed&&result.shellArtPassed,"Corrected Turtle natural contact/direction/render coverage incomplete.");
            Need(result.chronologyValidated==result.chronologyRequired,"Any supplied chronology proof must complete.");
            Need(result.powerItemsRequired==3&&result.powerItemsValidated==result.powerItemsRequired&&result.itemFullQueueChecks==result.powerItemsRequired,
                "Every supplied power-item source/contact/render proof must complete.");
            Need(result.openingActors.GroupBy(a=>a.seed).All(group=>group.Count()==3&&group.All(actor=>
                result.turtleRolls.Any(a=>!a.component&&a.seed==actor.seed&&a.actorId==actor.actorId&&a.posePassed)&&
                result.actorDeliveries.Count(d=>d.seed==actor.seed&&d.actorId==actor.actorId)==1)),
                "Each initial Turtle needs its own actual pose proof and exactly one delivery.");
            Need(result.eggWitnessesRequired==4&&result.eggWitnessesValidated==result.eggWitnessesRequired&&result.coverageEggVideos==1,
                "Only four explicitly native-qualified retry egg motions require real same-ID fall observations and a before-input retry recording.");
            Need(result.sharedColumnDeliveryPassed&&result.sharedColumnVideoAcknowledged&&result.turtleComponentVideos==1,"Shared-column delivery needs exact actors and a before-input component recording.");
            result.multiActorPassed=true;
            Need(result.reportWritesDuringCommand==0&&pendingCaptures.Count==0&&result.captures.All(c=>c.encodedAfterCommand),"PNG encoding/file/report persistence must wait until command playback has finished.");
            result.automationPassed=true;result.status="PASS_LEVEL52_ANDROID";Save();
            // The exact continuation callback must stay on 52 pending owner approval.
            UseAuthoredDefinition();
            Hud.ContinuePressed.Invoke();yield return Ready();CheckOpening(authored);
            Need(result.continueStayed52&&game.CurrentLevel==52,"Continue escaped Level52.");
            yield return ManualReady();
            File.WriteAllText(At("Level52Device_"+result.runId+"_"+result.commandId+".json"),JsonUtility.ToJson(result,true));
        }
        ActionAudit Audit(CampaignReplay route,int index,string input)=>new ActionAudit{
            seed=route.seed,index=index,input=input,kind=route.actions[index].kind,before=route.actions[index].before,
            after=CampaignReplayRules.Fingerprint(game.Model),moves=game.Model.Moves,eggs=game.Model.Goals.TryGetValue("egg",out int eggs)?eggs:0,carts=game.Model.Goals.TryGetValue("millcart",out int carts)?carts:0
        };
        bool FixtureStock(CampaignReplay route,int actions) {
            int hammers=route.actions.Take(actions).Count(a=>a.kind=="hammer");var stock=Read<BoosterInventory>("inventory");
            return stock.hammer==3-hammers&&stock.axe==3&&stock.ram==3&&stock.atlas==3;
        }
        IEnumerator PlayTurtleFixtures() {
            foreach(var fixture in turtleFixtures.cases) {
                Need(fixture!=null&&!string.IsNullOrEmpty(fixture.name)&&fixture.name.All(c=>char.IsLetterOrDigit(c)||c=='_')&&
                    fixture.route!=null&&fixture.route.level==52&&fixture.route.actions!=null&&fixture.route.actions.Length>0&&
                    fixture.expectations!=null&&(fixture.expectations.Length>0||fixture.caseType=="chronology"&&fixture.chronologyExpectations.Length>0),"Invalid Turtle/chronology fixture case.");
                UseAuthoredDefinition();testingFixture=true;fixtureName=fixture.name;
                result.activeFixture=fixtureName;result.activeCaseType=fixture.caseType??"turtle";
                runPrefix=(fixture.component?"Component_":"Coverage_")+fixture.name;
                if(fixture.component) {
                    Need(!string.IsNullOrEmpty(fixture.definitionJson)&&ProfileJson.Hash(fixture.definitionJson)==fixture.definitionSHA256,"Component definition hash differs.");
                    var level=JsonUtility.FromJson<LevelData>(fixture.definitionJson);
                    Need(level.id=="C02_L052"&&level.globalLevel==52&&level.turtleRollVersion==1&&level.chapterTwoReferenceVersion==1,"Component scenario escaped revised Level52 scope.");
                    previewAssets.boards.levels[51]=new TextAsset(fixture.definitionJson);
                } else Need(string.IsNullOrEmpty(fixture.definitionJson),"Natural coverage must use the authored board.");
                if(!string.IsNullOrEmpty(fixture.initialCheckpointJson)) {
                    Need(fixture.component&&(fixture.caseType=="power_item"||fixture.caseType=="one_cell"||fixture.caseType=="multi_turtle")&&ProfileJson.Hash(fixture.initialCheckpointJson)==fixture.initialCheckpointSHA256,"Only an explicitly labelled power-item/one-cell component may restore its exact qualified sandbox state.");
                    game.pendingCheckpoint=JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson);
                }
                Reset((uint)fixture.route.seed);yield return Ready();
                Need(CampaignReplayRules.Fingerprint(game.Model)==fixture.route.actions[0].before&&Stock(),"Fixture opening diverged or changed sandbox inventory.");
                foreach(var expected in fixture.chronologyExpectations) {
                    Need(fixture.component&&fixture.caseType=="chronology"&&expected.actionIndex==0&&fixture.route.actions.Length==1,
                        "The qualified chronology component must use its single actual handler action.");
                    var audit=new ChronologyAudit{fixture=fixtureName,expected=expected};
                    activeChronology.Add(audit);result.chronology.Add(audit);result.chronologyRequired++;
                }
                foreach(var expected in fixture.itemExpectations) {
                    Need(fixture.component&&(fixture.caseType=="power_item"||fixture.caseType=="one_cell"||fixture.caseType=="multi_turtle")&&expected.actionIndex==0&&fixture.route.actions.Length==1,"Power-item/one-cell components need one actual qualified handler action.");
                    var audit=new PowerItemAudit{fixture=fixtureName,expected=expected};
                    activePowerItems.Add(audit);result.powerItems.Add(audit);result.powerItemsRequired++;
                }
                if(activePowerItems.Count>0){yield return null;yield return new WaitForEndOfFrame();}
                if(!fixture.component||fixture.caseType=="chronology"||fixture.expectations.Any(e=>!string.IsNullOrEmpty(e.barrierFamily)))yield return Shot(runPrefix+"Opening.png");
                if(fixture.caseType=="chronology")yield return WaitChronologyVideo();
                if(activePowerItems.Count>0&&SelectPowerItemVideo(fixture))yield return WaitPowerItemVideo();
                int[] sharedActors=fixture.name=="SharedColumnDelivery"?game.Model.Pieces.Values.Where(p=>p.family=="millcart").Select(p=>p.id).OrderBy(id=>id).ToArray():Array.Empty<int>();
                if(fixture.name=="SharedColumnDelivery"||!fixture.component&&fixture.route.seed==152036&&fixture.eggExpectations.Length>0)yield return WaitTurtleVideo();
                yield return PlayRoute(fixture.route,0);
                if(fixture.name=="SharedColumnDelivery") {
                    var delivered=result.componentDeliveries.Where(d=>d.fixture==fixtureName).Select(d=>d.actorId).OrderBy(id=>id).ToArray();
                    Need(sharedActors.Length==3&&delivered.SequenceEqual(sharedActors)&&game.Model.Goals["millcart"]==0,
                        "Shared-column component must deliver exactly its own three distinct actors.");
                    result.sharedColumnDeliveryPassed=true;
                }
                foreach(var expected in fixture.expectations) {
                    result.requiredTurtleExpectations++;
                    Need(expected.actorId>0&&!string.IsNullOrEmpty(expected.sourceId),"Distinct native sourceId required for every expected activation.");
                    var matches=result.turtleRolls.Where(a=>a.fixture==fixtureName&&a.seed==fixture.route.seed&&a.actionIndex==expected.actionIndex&&
                        a.actorId==expected.actorId&&a.row==expected.row&&a.direction==expected.direction&&a.sourceKind==expected.sourceKind&&a.sourceId==expected.sourceId&&
                        a.fromX==expected.fromX&&a.toX==expected.toX&&a.contactVerified&&
                        (!expected.requireTravel||a.fromX!=a.toX)).ToArray();
                    Need(result.turtleClocks.Count(c=>c.fixture==fixtureName&&c.seed==fixture.route.seed&&c.actionIndex==expected.actionIndex&&c.actorId==expected.actorId&&c.sourceId==expected.sourceId&&c.passed)==1,"Every actor/source needs one exact prepared-queue clock proof.");
                    Need(matches.Length==1,"Expected Turtle activation must match exactly once: "+fixture.name+"/"+expected.actionIndex+"/"+expected.sourceId);
                    var observed=matches.Single();
                    if(!string.IsNullOrEmpty(expected.barrierFamily)) {
                        Need(matches.Any(a=>a.barrierX==expected.barrierX&&a.barrierY==expected.barrierY&&a.barrierFamily==expected.barrierFamily&&
                            a.barrierHpBefore==expected.barrierHpBefore&&a.barrierHpAfter==expected.barrierHpAfter&&a.barrierContact==expected.barrierContact),"Barrier hit/stop contract diverged: "+fixture.name);
                    }
                    Need(observed.retractFrames>0&&observed.shellFrames>0&&observed.emergeFrames>0&&observed.idleAfter&&
                        (!expected.requireTravel||observed.rotatedShellFrames>0)&&
                        (observed.captureRole.Length==0||observed.shellScreenshot.Length>0),"Distinct activation lacks actual retract/rotating-shell/emerge or selected GPU capture: "+fixture.name+"/"+expected.sourceId);
                }
                result.fixtures.Add(new FixtureAudit{name=fixture.name,component=fixture.component,definitionSHA256=fixture.component?fixture.definitionSHA256:result.configSHA256,
                    opening=fixture.route.actions[0].before,terminal=CampaignReplayRules.Fingerprint(game.Model),status=game.Model.Status,
                    actions=fixture.route.actions.Length,hammerSpent=fixture.route.actions.Count(a=>a.kind=="hammer")});
                result.fixtureCases++;Save();
            }
            var audits=result.turtleRolls;
            result.lowerRowMatchPassed=audits.Any(a=>!a.component&&a.sourceKind=="match"&&a.row<8&&a.contactVerified);
            result.directPowerBodyPassed=audits.Any(a=>a.sourceKind=="power"&&a.directBodyContact&&a.contactVerified);
            result.naturalDirectPowerBodyPassed=audits.Any(a=>!a.component&&a.sourceKind=="power"&&a.directBodyContact&&a.contactVerified);
            result.leftRollPassed=audits.Any(a=>!a.component&&a.direction==-1&&a.fromX!=a.toX&&a.contactVerified);
            result.rightRollPassed=audits.Any(a=>!a.component&&a.direction==1&&a.fromX!=a.toX&&a.contactVerified);
            result.shellArtPassed=result.turtleRolls.Where(a=>!a.component&&a.seed==authored.seed&&a.shellScreenshot.Length>0).Select(a=>a.actorId).Distinct().Count()==3&&result.barrierRepresentativeCaptures==
                turtleFixtures.cases.Count(c=>c.component&&c.expectations.Any(e=>!string.IsNullOrEmpty(e.barrierFamily)));
            result.oneCellComponentPassed=new[]{-1,1}.All(direction=>audits.Any(a=>a.component&&a.caseType=="one_cell"&&a.direction==direction&&Math.Abs(a.toX-a.fromX)==1&&
                a.posePassed&&a.retractFrames>0&&a.rotatedShellFrames>0&&a.emergeFrames>0&&a.shellScreenshot.Length>0));
            result.turtleCoveragePassed=result.fixtureCases==turtleFixtures.cases.Length&&result.requiredTurtleExpectations>0&&
                result.poseValidatedActivations==result.turtleRolls.Count;
            UseAuthoredDefinition();Save();
        }
        IEnumerator PlayRoute(CampaignReplay route,int start) {
            result.status="PLAYING_LEVEL52_ROUTE";result.commandState="RUNNING";Save();
            for(int i=start;i<route.actions.Length;i++) {
                var move=route.actions[i];int turn=game.Model.Turn;
                requestedActionIndex=i;
                Need(CampaignReplayRules.Fingerprint(game.Model)==move.before&&(testingFixture?FixtureStock(route,i):Stock()),"Route diverged before action "+i);
                game.ReviewInputBlocked=false;
                try {
                    if(move.kind=="swap")Swap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});
                    else if(move.kind=="tap")Tap.Invoke(game,new object[]{move.ax,move.ay});
                    else if(testingFixture&&move.kind=="hammer")game.UseBooster(BoosterKind.Hammer,move.ax,move.ay);
                    else throw new InvalidOperationException("Only natural swap/tap commands are allowed.");
                } finally {game.ReviewInputBlocked=true;}
                Need(game.Model.Turn==turn+(move.kind=="hammer"?0:1)&&CampaignReplayRules.Fingerprint(game.Model)==move.after,"GameplayScreen command diverged at "+route.seed+"/"+i);
                if(!testingFixture)result.actions.Add(Audit(route,i,"GameplayScreen handler"));yield return Ready();
                game.Model.Validate();CheckHud();CheckCheckpoint();CheckConservation();Need(testingFixture?FixtureStock(route,i+1):Stock(),"Checked route changed sandbox stock unexpectedly.");
                CheckTurtleAction(route.seed,i);CheckChronologyAction();CheckPowerItemAction();CheckEggWitnessAction();
                Save();
            }
            var b=game.Model;
            Need(b.Status==route.expectedStatus&&(route.expectedStatus!="Won"||b.Goals.Values.All(n=>n==0)),"Actual model failed to reach qualified terminal status.");
            if(!testingFixture)result.routes.Add(new RouteAudit{seed=route.seed,actions=route.actions.Length,movesLeft=b.Moves,
                opening=route.actions[0].before,terminal=CampaignReplayRules.Fingerprint(b),won=true,checkpointPassed=true});
            if(!testingFixture||!turtleFixtures.cases.Single(c=>c.name==fixtureName).component||
                turtleFixtures.cases.Single(c=>c.name==fixtureName).caseType=="chronology"||
                turtleFixtures.cases.Single(c=>c.name==fixtureName).expectations.Any(e=>!string.IsNullOrEmpty(e.barrierFamily)))
                yield return Shot(runPrefix+(b.Status=="Won"?"Cleared.png":"Settled.png"));Save();
        }
        void CheckTurtleAction(int seed,int index) {
            foreach(var audit in result.turtleRolls.Where(a=>a.seed==seed&&a.actionIndex==index&&a.fixture==fixtureName)) {
                var actor=game.Model.Pieces.Values.FirstOrDefault(p=>p.id==audit.actorId);
                audit.idleAfter=actor==null||PoseRenderer("turtle_1",audit.actorId)!=null;
                Need(audit.idleAfter&&audit.retractFrames>0&&audit.shellFrames>0&&audit.emergeFrames>0&&
                    (audit.fromX==audit.toX||audit.rotatedShellFrames>0)&&
                    (audit.captureRole.Length==0||audit.shellScreenshot.Length>0),
                    $"Turtle activation {runPrefix}/{seed}/{index}/{audit.sourceId} lacks actual poses/rotation/selected capture: retract={audit.retractFrames}, shell={audit.shellFrames}, rotate={audit.rotatedShellFrames}, emerge={audit.emergeFrames}");
                if(!audit.posePassed){audit.posePassed=true;result.poseValidatedActivations++;}
            }
        }
        public static string PowerSource(BoardStep step)=>PowerActivation?.GetValue(step) as string;
        public static void ValidateChronologyRaw(TurnResult turn,ChronologyExpectation e,Action<bool,string> check) {
            check(PowerActivation!=null&&!string.IsNullOrEmpty(e.firstSourceId)&&!string.IsNullOrEmpty(e.secondSourceId),"Engine-owned power source IDs required.");
            var first=turn.steps.SingleOrDefault(s=>PowerSource(s)==e.firstSourceId);
            var second=turn.steps.SingleOrDefault(s=>PowerSource(s)==e.secondSourceId);
            check(first!=null&&second!=null&&first.kind=="power"&&second.kind=="power","Exact first/second power activations missing.");
            check(first.removed.Any(r=>r.cause=="source"&&r.piece.id==e.firstOriginId&&r.piece.power==4)&&
                second.removed.Any(r=>r.cause=="source"&&r.piece.id==e.secondOriginId&&r.piece.power==4),"Both sources must be the qualified actual horizontal Rockets.");
            check(e.fallRawStepIndex>=0&&e.fallRawStepIndex<turn.steps.Count&&e.hitRawStepIndex>=0&&e.hitRawStepIndex<turn.steps.Count&&
                turn.steps.IndexOf(first)<e.fallRawStepIndex&&e.fallRawStepIndex<e.hitRawStepIndex&&turn.steps[e.hitRawStepIndex]==second,"Raw source/fall/rehit order differs.");
            var initial=first.before.pieces.SingleOrDefault(p=>p.id==e.movingId);
            var fall=turn.steps[e.fallRawStepIndex];
            var move=fall.motion.SingleOrDefault(m=>m.id==e.movingId&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY);
            check(initial!=null&&initial.family=="gem"&&initial.color==e.color&&initial.x==e.fromX&&initial.y==e.fromY&&
                fall.kind=="gravity"&&move!=null&&!move.spawned,"Expected original surviving ordinary gem must really fall; a fresh birth does not qualify.");
            var old=first.removed.SingleOrDefault(r=>r.piece.id==e.firstClearPieceId&&r.cause=="power");
            var hit=second.removed.SingleOrDefault(r=>r.piece.id==e.movingId&&r.cause=="power");
            check(old!=null&&old.piece.x==e.toX&&old.piece.y==e.toY&&Math.Abs(old.time-e.firstContactTime)<.0002f,"First Rocket failed to clear the qualified lane cell.");
            check(hit!=null&&hit.piece.family=="gem"&&hit.piece.color==e.color&&hit.piece.x==e.toX&&hit.piece.y==e.toY&&
                second.before.pieces.Any(p=>p.id==e.movingId&&p.x==e.toX&&p.y==e.toY)&&Math.Abs(hit.time-e.secondContactTime)<.0002f,"Later Rocket must remove that exact fallen gem ID/color at its new lane cell.");
        }
        public static float[] ValidateChronologyCompiled(IList<BoardStep> queue,ChronologyExpectation e,Action<bool,string> check) {
            float first=float.NaN,begin=float.NaN,end=float.NaN,second=float.NaN;int firsts=0,falls=0,seconds=0;
            void Walk(BoardStep step,Func<float,float> clock,float gate) {
                string source=PowerSource(step);
                if(source==e.firstSourceId) {
                    var hit=step.removed.Single(r=>r.piece.id==e.firstClearPieceId&&r.cause=="power");
                    first=Math.Max(gate,clock(hit.time));firsts++;
                }
                if(source==e.secondSourceId) {
                    var hit=step.removed.Single(r=>r.piece.id==e.movingId&&r.cause=="power");
                    second=Math.Max(gate,clock(hit.time));seconds++;
                }
                if(step.kind=="gravity")foreach(var motion in step.motion.Where(m=>m.id==e.movingId&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY)) {
                    begin=clock(motion.delay);end=clock(motion.delay+motion.seconds);falls++;
                }
                if(step.playbackTracks!=null)foreach(var track in step.playbackTracks)
                    Walk(track.step,t=>clock(BoardPlayback.TrackTime(track,t)),Math.Max(gate,clock(track.start)));
            }
            float prefix=0;foreach(var step in queue){float at=prefix;Walk(step,t=>at+t,prefix);prefix+=step.duration;}
            check(firsts==1&&falls==1&&seconds==1&&first<begin&&begin<end&&end<second,"Live compiler must preserve first clear, intermediate fall and later rehit in order.");
            check(Math.Abs(first-e.firstHitGlobal)<.0002f&&Math.Abs(begin-e.fallStart)<.0002f&&Math.Abs(end-e.fallEnd)<.0002f&&Math.Abs(second-e.secondHitGlobal)<.0002f,"Actual compiled chronology differs from fresh native qualification.");
            return new[]{first,begin,end,second};
        }
        IEnumerator WaitChronologyVideo() {
            string path=At("ChronologyVideoReady.json");if(File.Exists(path))File.Delete(path);
            result.status=result.commandState="WAIT_CHRONOLOGY_VIDEO";Save();
            float until=Time.realtimeSinceStartup+120;bool accepted=false;
            while(Time.realtimeSinceStartup<until&&!accepted) {
                if(File.Exists(path)) {
                    var request=JsonUtility.FromJson<VideoReady>(File.ReadAllText(path));File.Delete(path);
                    accepted=request!=null&&request.runId==result.runId&&request.commandId==result.commandId&&request.fixture==fixtureName;
                }
                if(!accepted)yield return null;
            }
            Need(accepted,"Host must record the explicit chronology component before its actual handler runs.");
            result.commandState="RUNNING";Save();
        }
        IEnumerator WaitTurtleVideo() {
            string path=At("TurtleVideoReady.json");if(File.Exists(path))File.Delete(path);
            result.status=result.commandState="WAIT_TURTLE_VIDEO";Save();
            float until=Time.realtimeSinceStartup+120;bool accepted=false;
            while(Time.realtimeSinceStartup<until&&!accepted) {
                if(File.Exists(path)) {
                    var request=JsonUtility.FromJson<VideoReady>(File.ReadAllText(path));File.Delete(path);
                    accepted=request!=null&&request.runId==result.runId&&request.commandId==result.commandId&&request.fixture==fixtureName;
                }
                if(!accepted)yield return null;
            }
            Need(accepted,"Host must record the exact labelled delivery/egg coverage route before its actual handler input.");
            if(testingFixture&&!turtleFixtures.cases.Single(c=>c.name==fixtureName).component)result.coverageEggVideos++;
            else result.turtleComponentVideos++;
            if(fixtureName=="SharedColumnDelivery")result.sharedColumnVideoAcknowledged=true;
            result.commandState="RUNNING";Save();
        }
        public static int ExistingEggMotions(TurnResult turn)=>turn.steps.Sum(step=>step.motion.Count(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY)&&step.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")));
        public static void ValidateEggRaw(TurnResult turn,EggExpectation e,Action<bool,string> check) {
            check(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count&&e.hpBefore==1&&e.hpAfter==1,"Qualified raw HP1 egg step required.");
            var step=turn.steps[e.rawStepIndex];var before=step.before.pieces.SingleOrDefault(p=>p.id==e.id);var after=step.after.pieces.SingleOrDefault(p=>p.id==e.id);
            check(before!=null&&after!=null&&before.family=="egg"&&after.family=="egg"&&before.hp==e.hpBefore&&after.hp==e.hpAfter&&
                before.x==e.fromX&&before.y==e.fromY&&after.x==e.toX&&after.y==e.toY&&e.toY<e.fromY,"Same original HP1 egg identity/endpoints differ.");
            check(step.motion.Count(m=>m.id==e.id&&!m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY)==1,"Existing egg needs one exact nonspawned native motion.");
        }
        void CheckEggWitnessAction() {
            foreach(var audit in result.eggWitnesses.Where(a=>a.fixture==fixtureName&&a.seed==game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex)) {
                Need(audit.rawPassed&&audit.seenMoving,"Qualified original egg lacks its actual fractional renderer position: "+audit.expected.id);
                if(!audit.posePassed){audit.posePassed=true;result.eggWitnessesValidated++;}
            }
        }
        sealed class QualifiedTrack {public BoardStep step;public float start,lead,holdAt,holdFor;}
        static IEnumerable<QualifiedTrack> QualifiedTracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0) {
            yield return new QualifiedTrack{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var track in step.playbackTracks??new List<PlaybackTrack>())
                foreach(var child in QualifiedTracks(track.step,start+BoardPlayback.ClockTime(track.start,lead,holdAt,holdFor),track.leadIn,track.holdAt,track.holdFor))yield return child;
        }
        public static void ValidateTurtleCompiled(IList<BoardStep> queue,TurtleExpectation e,Action<bool,string> check) {
            check(e.actorId>0&&e.clockConvention=="whole_turn","Explicit whole-turn actor/source clocks required.");
            int rolls=0,sources=0;float prefix=0,rollStart=-1,sourceStart=-1,contactTime=-1,contactGlobal=-1;
            foreach(var phase in queue) {
                var tracks=QualifiedTracks(phase).ToArray();
                foreach(var track in tracks) {
                    var step=track.step;var r=step.turtleRoll;
                    if(r!=null&&r.actorId==e.actorId&&r.sourceId==e.sourceId&&r.sourceKind==e.sourceKind&&r.row==e.row&&r.direction==e.direction&&r.fromX==e.fromX&&r.toX==e.toX) {
                        rolls++;rollStart=prefix+track.start;
                    }
                    if(step.kind!=e.sourceKind)continue;
                    var contacts=step.obstacleContacts.Where(c=>c.activation=="turtle_trigger/"+e.sourceId&&
                        step.before.pieces.Any(p=>p.id==e.actorId&&p.x==c.x&&p.y==c.y)).ToArray();
                    if(contacts.Length==0)continue;
                    check(contacts.Length==1,"Actor/source has duplicate actual body contacts.");
                    check(e.sourceKind!="power"||step.powerPlan!=null,"Actual power source plan missing.");
                    sources++;sourceStart=prefix+track.start;contactTime=contacts.Single().time;
                    contactGlobal=sourceStart+BoardPlayback.ClockTime(contactTime,track.lead,track.holdAt,track.holdFor);
                }
                prefix+=phase.duration;
            }
            check(rolls==1&&sources==1,"Prepared queue needs unique actor/source owners.");
            check(Math.Abs(rollStart-e.rollTrackStart)<.0002f&&Math.Abs(sourceStart-e.sourceTrackStart)<.0002f&&
                Math.Abs(contactTime-e.sourceContactLocalTime)<.0002f&&Math.Abs(contactGlobal-e.sourceContactGlobal)<.0002f,
                "Prepared actor/source clocks differ from qualified whole-turn facts.");
        }
        void TurtleClockStepStarted() {
            if(!testingFixture||game.VerificationStartupPending)return;
            foreach(var e in turtleFixtures.cases.Single(c=>c.name==fixtureName).expectations.Where(e=>e.actionIndex==requestedActionIndex)) {
                if(result.turtleClocks.Any(c=>c.fixture==fixtureName&&c.seed==game.CurrentSeed&&c.actionIndex==e.actionIndex&&c.actorId==e.actorId&&c.sourceId==e.sourceId))continue;
                ValidateTurtleCompiled(Read<List<BoardStep>>("queue"),e,Need);
                result.turtleClocks.Add(new TurtleClockAudit{fixture=fixtureName,seed=(int)game.CurrentSeed,actionIndex=e.actionIndex,actorId=e.actorId,sourceId=e.sourceId,
                    rollTrackStart=e.rollTrackStart,sourceTrackStart=e.sourceTrackStart,sourceContactLocalTime=e.sourceContactLocalTime,sourceContactGlobal=e.sourceContactGlobal,passed=true});
            }
        }
        void ChronologyStepStarted(BoardStep step) {
            PowerItemStepStarted();
            TurtleClockStepStarted();
            if(activeChronology.Count==0)return;
            foreach(var audit in activeChronology)if(audit.baseClock<0) {
                audit.baseClock=game.VerificationPlaybackClock;
                var times=ValidateChronologyCompiled(Read<List<BoardStep>>("queue"),audit.expected,Need);
                audit.firstHitGlobal=times[0];audit.fallStart=times[1];audit.fallEnd=times[2];audit.secondHitGlobal=times[3];audit.compiledPassed=true;
            }
        }
        void CheckChronologyAction() {
            foreach(var audit in activeChronology) {
                Need(audit.rawPassed&&audit.compiledPassed&&audit.seenInitial&&audit.seenFalling&&audit.seenLane&&audit.seenAbsentAfterHit,
                    "Chronology component lacks actual existing-gem initial/fall/lane/post-hit render observations: "+audit.fixture);
                if(!audit.posePassed){audit.posePassed=true;result.chronologyValidated++;}
            }
        }
        void Accepted(TurnResult turn) {
            try {
                if(automating){if(testingFixture)result.fixtureActions++;else result.automationActions++;}else result.manualActions++;
                game.Model.Validate();
                foreach(var step in turn.steps) {
                    if(automating&&!testingFixture) {
                        result.eggsRemoved+=step.removed.Count(r=>r.piece.family=="egg");
                        result.deliveries+=step.kind=="cartExit"?step.removed.Count(r=>r.piece.family=="millcart"):0;
                        if(step.kind=="cartExit")foreach(var removed in step.removed.Where(r=>r.piece.family=="millcart")) {
                            Need(!result.actorDeliveries.Any(d=>d.seed==game.CurrentSeed&&d.actorId==removed.piece.id),"Actor delivered twice.");
                            result.actorDeliveries.Add(new ActorDelivery{seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex,actorId=removed.piece.id,x=removed.piece.x,y=removed.piece.y});
                        }
                        foreach(var motion in step.motion.Where(m=>!m.spawned&&m.fromY!=m.toY)) {
                            if(step.before.pieces.Any(p=>p.id==motion.id&&p.family=="egg"))
                                result.eggFalls.Add(new EggFallAudit{seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex,id=motion.id,fromX=motion.fromX,fromY=motion.fromY,toX=motion.toX,toY=motion.toY});
                        }
                        if(step.kind=="cartTravel") {
                            result.sweeps++;
                            
                        }
                    }
                    if(automating&&testingFixture&&step.kind=="cartExit")foreach(var removed in step.removed.Where(r=>r.piece.family=="millcart")) {
                        Need(!result.componentDeliveries.Any(d=>d.fixture==fixtureName&&d.actorId==removed.piece.id),"Component actor delivered twice.");
                        result.componentDeliveries.Add(new ActorDelivery{fixture=fixtureName,seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex,actorId=removed.piece.id,x=removed.piece.x,y=removed.piece.y});
                    }
                    if(automating&&step.turtleRoll!=null)AuditTurtle(turn,step);
                    foreach(var spawn in step.motion.Where(m=>m.spawned)) {
                        if(automating&&!testingFixture)result.topSpawns++;
                        Need(spawn.fromY>=game.Model.Level.rows&&spawn.fromX>=0&&spawn.fromX<game.Model.Level.columns,"Refill spawned below the actual top entry.");
                    }
                }
                if(automating&&testingFixture) {
                    var fixture=turtleFixtures.cases.Single(c=>c.name==fixtureName);
                    if(fixture.eggCoverageDeclared) {
                        var expected=fixture.eggExpectations.Where(e=>e.actionIndex==requestedActionIndex).ToArray();
                        Need(ExistingEggMotions(turn)==expected.Length,"Native-declared egg motion count differs, including explicit authored zero.");
                        foreach(var e in expected) {
                            ValidateEggRaw(turn,e,Need);
                            result.eggWitnesses.Add(new EggWitnessAudit{fixture=fixtureName,seed=(int)game.CurrentSeed,expected=e,rawPassed=true});result.eggWitnessesRequired++;
                        }
                    }
                }
                if(testingFixture)foreach(var audit in activeChronology.Where(a=>a.expected.actionIndex==requestedActionIndex)) {
                    ValidateChronologyRaw(turn,audit.expected,Need);audit.rawPassed=true;
                }
                if(testingFixture)foreach(var audit in activePowerItems.Where(a=>a.expected.actionIndex==requestedActionIndex)) {
                    ValidatePowerItemRaw(turn,audit.expected,Need);audit.rawPassed=true;
                }
                reportSaveRequested=true;
            }catch(Exception error){Fail(error.ToString());}
        }
        void AuditTurtle(TurnResult turn,BoardStep step) {
            var roll=step.turtleRoll;
            Need(step.kind=="cartTravel"&&roll.direction!=0&&roll.row>=0&&roll.row<game.Model.Level.rows&&roll.rollStart>0&&roll.unrollStart>=roll.rollStart,"Turtle roll metadata invalid.");
            var source=turn.steps.TakeWhile(s=>s!=step).LastOrDefault(s=>s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+roll.sourceId&&
                s.before.pieces.Any(p=>p.id==roll.actorId&&p.x==c.x&&p.y==c.y)));
            bool contact=source!=null&&source.kind==roll.sourceKind;
            Need(contact,"Turtle roll lacks its actual earlier body/adjacent contact: "+roll.sourceId);
            Need(step.before.pieces.Any(p=>p.id==roll.actorId&&p.x==roll.fromX&&p.y==roll.row),"Turtle roll origin differs from its own before snapshot.");
            var audit=new TurtleRollAudit{seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex>=0?requestedActionIndex:game.Model.Turn-1,actorId=roll.actorId,row=roll.row,
                direction=roll.direction,fromX=roll.fromX,toX=roll.toX,sourceKind=roll.sourceKind,sourceId=roll.sourceId,
                fixture=fixtureName,component=testingFixture&&turtleFixtures.cases.Single(c=>c.name==fixtureName).component,
                caseType=testingFixture?turtleFixtures.cases.Single(c=>c.name==fixtureName).caseType:"natural_clear",
                contactVerified=contact,directBodyContact=contact&&roll.sourceKind=="power"&&source.powerPlan!=null};
            if(testingFixture) {
                var expected=turtleFixtures.cases.Single(c=>c.name==fixtureName).expectations.SingleOrDefault(e=>e.actionIndex==audit.actionIndex&&e.actorId==audit.actorId&&e.sourceId==audit.sourceId&&e.fromX==audit.fromX&&e.toX==audit.toX&&!string.IsNullOrEmpty(e.barrierFamily));
                if(expected!=null) {
                    var before=step.before.pieces.FirstOrDefault(p=>p.x==expected.barrierX&&p.y==expected.barrierY);
                    var after=step.after.pieces.FirstOrDefault(p=>p.id==before?.id);
                    audit.barrierX=expected.barrierX;audit.barrierY=expected.barrierY;audit.barrierFamily=before?.family;
                    audit.barrierHpBefore=before?.hp??0;audit.barrierHpAfter=after?.hp??0;
                    audit.barrierContact=before!=null&&step.damage.Any(d=>d.id==before.id);
                    Need(roll.direction>0?roll.toX<expected.barrierX||after==null:roll.toX>expected.barrierX||after==null,"Turtle crossed a surviving barrier.");
                }
            }
            string role="";
            if(!testingFixture&&game.CurrentSeed==(uint)authored.seed&&roll.fromX!=roll.toX)
                role="NaturalActor_"+roll.actorId+"_"+roll.sourceKind;
            else if(audit.component&&!string.IsNullOrEmpty(audit.barrierFamily))role="Barrier_"+fixtureName;
            else if(audit.component&&audit.caseType=="one_cell"&&Math.Abs(roll.toX-roll.fromX)==1)role="Short_"+(roll.direction<0?"Left":"Right");
            if(role.Length>0&&claimedRoles.Add(role))audit.captureRole=role;
            result.turtleRolls.Add(audit);rollAudits.Add(RollKey(roll),audit);
        }
        string RollKey(TurtleRollActivation roll)=>game.CurrentSeed+"/"+fixtureName+"/"+requestedActionIndex+"/"+roll.actorId+"/"+roll.sourceId+"/"+roll.row+"/"+roll.fromX+"/"+roll.toX;
        void LateUpdate() {
            if(!ready||!game||!game.InitializationComplete||result.error.Length>0)return;
            try {
                result.frames++;
                if(game.CurrentLevel!=52||game.Model.Pieces.Values.Any(p=>!game.Model.Inside(p.x,p.y))) {
                    result.boundsFaults++;Need(false,"Board or piece escaped Level52 scope/mask.");
                }
                game.GetComponentsInChildren(false,auditRenderers);
                foreach(var renderer in auditRenderers)if(renderer.enabled) {
                    renderer.GetSharedMaterials(auditMaterials);
                    foreach(var material in auditMaterials)if(!material||!material.shader||!material.shader.isSupported) {
                        result.materialFaults++;Need(false,"Missing/unsupported actual Android material.");
                    }
                }
                bool colors=true;foreach(var piece in game.Model.Pieces.Values)if(piece.family=="gem"&&piece.color!=1&&piece.color!=2&&piece.color!=4&&piece.color!=5){colors=false;break;}
                Need(colors,"Reserved regular tile color appeared.");
                game.GetComponentsInChildren(false,poseRenderers);
                if(automating) {
                    if(!testingFixture)Need(Stock(),"Automation changed tool stock.");
                    string kind=game.VerificationPlaybackKind;float age=game.VerificationPlaybackAge;
                    lastObservedShell=null;activeBodySources.Clear();ObserveTurtle(Read<BoardStep>("current"),age);
                    ObserveEggFalls();
                    ObserveChronology();
                    ObservePowerItems();
                    if(!testingFixture&&kind=="cartExit"&&age>.10f&&age<.32f)QueueShot(runPrefix+"TurtleDelivery.png");
                }
                if(reportSaveRequested&&!game.Busy)Save();
            }catch(Exception error){Fail(error.ToString());}
        }
        bool VisibleTurtle(string key) {
            return game.Model.Pieces.Values.Any(p=>p.family=="millcart"&&PoseRenderer(key,p.id)!=null);
        }
        // Match the actual draw identity to one actual SpriteRenderer. Never select
        // another Turtle by texture/angle when multiple actors animate together.
        SpriteRenderer PieceRenderer(int actorId,string key) {
            var draws=(IEnumerable<DrawSprite>)LiveDrawBuffer.GetValue(Read<BoardPresentation>("presentation"));
            var matches=draws.Where(d=>d.pieceId==actorId&&d.bank=="body"&&d.alpha>.1f&&(key==null||d.key==key)).ToArray();
            Need(matches.Length<=1,"Duplicate live body draws for actor "+actorId);
            if(matches.Length==0)return null;
            var draw=matches[0];var sprite=poseBank.Get(draw);
            var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            SpriteRenderer selected=null;
            foreach(var renderer in poseRenderers)if(renderer.enabled&&renderer.sprite&&renderer.color.a>.1f&&
                renderer.sprite.texture==sprite.texture&&renderer.sortingOrder==draw.order&&
                Vector3.Distance(renderer.transform.localPosition,point)<.002f) {
                Need(selected==null,"Ambiguous actual renderer for actor "+actorId);selected=renderer;
            }
            return selected;
        }
        SpriteRenderer PoseRenderer(string key,int actorId)=>PieceRenderer(actorId,key);
        bool FractionalFall(SpriteRenderer body,float fromX,float fromY,float toX,float toY) {
            var from=(Vector3)Position.Invoke(game,new object[]{fromX,fromY});var to=(Vector3)Position.Invoke(game,new object[]{toX,toY});var point=body.transform.localPosition;
            return Vector3.Distance(point,from)>.01f&&Vector3.Distance(point,to)>.01f&&
                point.x>=Mathf.Min(from.x,to.x)-.03f&&point.x<=Mathf.Max(from.x,to.x)+.03f&&point.y>=Mathf.Min(from.y,to.y)-.03f&&point.y<=Mathf.Max(from.y,to.y)+.03f;
        }
        void ObserveEggFalls() {
            if(!testingFixture)foreach(var audit in result.eggFalls.Where(a=>a.seed==game.CurrentSeed&&a.actionIndex==requestedActionIndex&&!a.seenMoving)) {
                var body=PieceRenderer(audit.id,null);if(!body)continue;
                audit.seenMoving=FractionalFall(body,audit.fromX,audit.fromY,audit.toX,audit.toY);if(audit.seenMoving)audit.observedFrames++;
            }
            foreach(var audit in result.eggWitnesses.Where(a=>a.fixture==fixtureName&&a.seed==game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&!a.posePassed)) {
                var e=audit.expected;var body=PieceRenderer(e.id,null);if(!body)continue;
                if(FractionalFall(body,e.fromX,e.fromY,e.toX,e.toY)){audit.seenMoving=true;audit.observedFrames++;}
            }
        }
        void ObserveChronology() {
            if(activeChronology.Count==0)return;
            var draws=(IEnumerable<DrawSprite>)LiveDrawBuffer.GetValue(Read<BoardPresentation>("presentation"));
            foreach(var audit in activeChronology) {
                var e=audit.expected;
                float elapsed=audit.baseClock<0?-1:game.VerificationPlaybackClock-audit.baseClock;
                var draw=draws.FirstOrDefault(d=>d.pieceId==e.movingId&&d.bank=="body"&&d.key=="tile"+e.color&&d.alpha>.1f);
                SpriteRenderer actual=null;
                if(draw!=null) {
                    var sprite=poseBank.Get(draw);var position=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
                    foreach(var renderer in poseRenderers)if(renderer.enabled&&renderer.sprite&&renderer.sprite.texture==sprite.texture&&renderer.color.a>.1f&&
                        renderer.sortingOrder==draw.order&&Vector3.Distance(renderer.transform.localPosition,position)<.002f) {
                        Need(actual==null,"Ambiguous actual renderer for tracked ordinary gem ID.");actual=renderer;
                    }
                }
                bool visible=actual!=null;Vector3 point=visible?actual.transform.localPosition:Vector3.zero;
                var from=(Vector3)Position.Invoke(game,new object[]{(float)e.fromX,(float)e.fromY});
                var to=(Vector3)Position.Invoke(game,new object[]{(float)e.toX,(float)e.toY});
                audit.samples.Add(new FallerSample{frame=Time.frameCount,wall=(float)(Wall()-sampleEpoch),elapsed=elapsed,visible=visible,localX=point.x,localY=point.y});
                audit.seenInitial|=(audit.baseClock<0||elapsed<audit.fallStart)&&visible&&Vector3.Distance(point,from)<.03f;
                audit.seenFalling|=elapsed>=audit.fallStart&&elapsed<audit.fallEnd&&visible&&Mathf.Abs(point.x-to.x)<.03f&&
                    point.y>Mathf.Min(from.y,to.y)+.01f&&point.y<Mathf.Max(from.y,to.y)-.01f;
                audit.seenLane|=elapsed>=audit.fallEnd&&elapsed<audit.secondHitGlobal&&visible&&Vector3.Distance(point,to)<.03f;
                audit.seenAbsentAfterHit|=elapsed>audit.secondHitGlobal+.04f&&!visible;
            }
        }
        void ObserveTurtle(BoardStep step,float age) {
            if(step==null)return;
            if(step.playbackTracks!=null)foreach(var track in step.playbackTracks) {
                float childAge=BoardPlayback.TrackAge(track,age);
                if(age>=track.start&&childAge>=0&&childAge<=track.step.duration)ObserveTurtle(track.step,childAge);
            }
            if(step.turtleRoll==null||!rollAudits.TryGetValue(RollKey(step.turtleRoll),out var audit))return;
            var roll=step.turtleRoll;
            float bodyEnd=Mathf.Min(step.duration,roll.unrollStart+.18f);
            // Compiler body windows are half-open; lingering blocker VFX cannot
            // borrow a later activation's actual Turtle sprite.
            if(age<0||age>=bodyEnd)return;
            string identity=RollKey(roll);
            if(activeBodySources.TryGetValue(roll.actorId,out string other)&&other!=identity) {
                result.overlappingBodyFaults++;Need(false,"Two Turtle body sources overlap in the compiled playback: "+other+" and "+identity);
            }
            activeBodySources[roll.actorId]=identity;
            if(audit.lastSampleFrame==Time.frameCount)return;audit.lastSampleFrame=Time.frameCount;
            SpriteRenderer pose=PoseRenderer("turtle_shell",roll.actorId);string key="turtle_shell";
            if(!pose){pose=PoseRenderer("turtle_retract",roll.actorId);key="turtle_retract";}
            if(!pose){pose=PoseRenderer("turtle_1",roll.actorId);key="turtle_1";}
            if(!pose)key="unobserved";
            double wall=Wall();
            if(previousPoseWall.TryGetValue(audit,out double prior))audit.maxObservedFrameGapMs=Mathf.Max(audit.maxObservedFrameGapMs,(float)((wall-prior)*1000));
            previousPoseWall[audit]=wall;
            float angle=pose?Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z):0;
            audit.samples.Add(new PoseSample{frame=Time.frameCount,wall=(float)(wall-sampleEpoch),age=age,outerAge=game.VerificationPlaybackAge,
                key=key,localX=pose?pose.transform.localPosition.x:0,localY=pose?pose.transform.localPosition.y:0,angle=angle});
            if(age<roll.rollStart&&key=="turtle_retract")audit.retractFrames++;
            if(age>=roll.unrollStart&&key=="turtle_retract")audit.emergeFrames++;
            if(age>=0&&age<=step.duration&&key=="turtle_shell") {
                audit.shellFrames++;
                bool rotating=age>=roll.rollStart&&age<roll.unrollStart&&Mathf.Abs(angle)>8;
                if(rotating)audit.rotatedShellFrames++;
                lastObservedShell=audit;
                // A readback must never preempt a travelling roll's first visible rotation.
                if(audit.captureRole.Length>0&&!capturedRoles.Contains(audit.captureRole)&&
                    audit.shellScreenshot.Length==0&&(audit.fromX==audit.toX||rotating)) {
                    string name=runPrefix+"Turtle_"+audit.captureRole+".png";
                    shellShots[name]=audit;QueueShot(name);
                }
            }
        }
        void QueueShot(string name){if(queuedShots.Add(name))shots.Enqueue(name);}
        IEnumerator Shot(string name) {
            // Explicit captures refresh a filename; transient frame requests stay deduplicated.
            if(!shots.Contains(name)){queuedShots.Remove(name);result.screenshots.Remove(name);QueueShot(name);}
            float until=Time.realtimeSinceStartup+20;
            while(!result.screenshots.Contains(name)&&Time.realtimeSinceStartup<until)yield return null;
            Need(result.screenshots.Contains(name),"Actual GPU screenshot timed out: "+name);
        }
        IEnumerator CaptureShots() {
            while(true) {
                yield return new WaitForEndOfFrame();
                if(result==null)continue;
                if(game&&!game.Busy&&pendingCaptures.Count>0) {
                    bool written=false;
                    while(pendingCaptures.Count>0) {
                        var pending=pendingCaptures.Dequeue();
                        try {WriteCapturedFrame(pending);written=true;}
                        catch(Exception error){Fail(error.ToString());}
                        finally {if(pending.texture)Destroy(pending.texture);}
                    }
                    if(written)Save();
                }
                if(shots.Count==0)continue;
                string name=shots.Dequeue();Texture2D texture=null;
                try {
                    TurtleRollAudit selected=null;
                    if(shellShots.TryGetValue(name,out var roll)) {
                        var pose=PoseRenderer("turtle_shell",roll.actorId);
                        if(!pose||roll.lastSampleFrame!=Time.frameCount||(roll.fromX!=roll.toX&&Mathf.Abs(Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z))<=8))
                            {queuedShots.Remove(name);continue;}
                        selected=roll;
                    }
                    double start=Wall();texture=ScreenCapture.CaptureScreenshotAsTexture();double read=Wall();
                    var audit=new CaptureAudit{name=name,fixture=fixtureName,sourceId=selected?.sourceId??"",role=selected?.captureRole??"",frame=Time.frameCount,
                        wall=(float)(start-sampleEpoch),age=game.VerificationPlaybackKind=="idle"?-1:game.VerificationPlaybackAge,
                        localAge=selected!=null&&selected.samples.Count>0?selected.samples[selected.samples.Count-1].age:-1,
                        readbackMs=(float)((read-start)*1000),capturedWhileBusy=game.Busy};
                    pendingCaptures.Enqueue(new PendingCapture{texture=texture,selected=selected,audit=audit,started=start,readFinished=read});texture=null;
                    result.maxPendingCaptures=Math.Max(result.maxPendingCaptures,pendingCaptures.Count);
                }catch(Exception error){Fail(error.ToString());}
                finally{if(texture)Destroy(texture);}
            }
        }
        void WriteCapturedFrame(PendingCapture pending) {
            Need(game&&!game.Busy,"Captured pixels may be encoded/persisted only after command playback.");
            double encodeStarted=Wall();byte[] png=pending.texture.EncodeToPNG();double encoded=Wall();
            File.WriteAllBytes(At(pending.audit.name),png);double written=Wall();
            var audit=pending.audit;audit.deferredMs=(float)((encodeStarted-pending.readFinished)*1000);
            audit.encodeMs=(float)((encoded-encodeStarted)*1000);audit.writeMs=(float)((written-encoded)*1000);
            audit.blockingMs=audit.readbackMs+audit.encodeMs+audit.writeMs;audit.totalMs=(float)((written-pending.started)*1000);audit.encodedAfterCommand=true;
            result.captures.Add(audit);
            var selected=pending.selected;
            if(selected!=null) {
                selected.shellScreenshot=audit.name;
                if(capturedRoles.Add(selected.captureRole)) {
                    if(selected.captureRole.StartsWith("Natural",StringComparison.Ordinal))result.naturalRepresentativeCaptures++;
                    else if(selected.captureRole.StartsWith("Barrier_",StringComparison.Ordinal))result.barrierRepresentativeCaptures++;
                    else if(selected.captureRole.StartsWith("Short_",StringComparison.Ordinal))result.shortRepresentativeCaptures++;
                }
            }
            result.screenshots.Add(audit.name);result.screenshot=audit.name;
        }
        void DiscardPendingCaptures(){while(pendingCaptures.Count>0){var pending=pendingCaptures.Dequeue();if(pending.texture)Destroy(pending.texture);if(result!=null)result.discardedCaptures++;}}
        void OnDestroy()=>DiscardPendingCaptures();
    }
}
#endif
