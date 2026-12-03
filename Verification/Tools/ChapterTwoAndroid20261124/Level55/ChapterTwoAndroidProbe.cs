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
    // Clone-only development fixture. Startup never automates or advances beyond 55.
    public sealed partial class ChapterTwoAndroidProbe : MonoBehaviour
    {
        public const string Package = "com.hotr.chaptertwo20261123";
        public const string Revision = "level55-vault-turtles-v1";
        public GameplayUIAssets uiAssets;
        public TextAsset checkedReplays, checkedRetryReplays, checkedTurtleFixtures;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo Swap = typeof(GameplayScreen).GetMethod("PlayerSwap", Private);
        static readonly MethodInfo Tap = typeof(GameplayScreen).GetMethod("PlayerTap", Private);
        static readonly MethodInfo Position = typeof(GameplayScreen).GetMethod("Position", Private);
        static readonly FieldInfo PowerActivation=typeof(BoardStep).GetField("powerActivationId");
        static readonly FieldInfo LiveDrawBuffer=typeof(BoardPresentation).GetField("drawBuffer",Private);
        [Serializable] public sealed class TurtleClockAudit {public string fixture,sourceId;public int seed,actionIndex,actorId;public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;public bool passed;}
        [Serializable] public sealed class EggExpectation {public string family="egg";public bool spawned;public int color=-1,actionIndex,rawStepIndex,id,hpBefore,hpAfter,phaseIndex;public float fromX,fromY,toX,toY,motionStart,motionEnd,motionLead,motionHoldAt,motionHoldFor,phasePrefix,ownerTrackStart;public string clockConvention;public EggCompiledLeg[] compiledLegs;public bool allowEndpoint;public int endpointPhaseIndex;public float endpointPhasePrefix,endpointClockAnchorPrefix,endpointStart,endpointEnd,endpointX,endpointY;}
        [Serializable] public sealed class EggCompiledLeg {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] public sealed class SpawnColumnAudit {public int column,topY,count,gapTransits,firstGapTransitId,firstGapTransitRawStep;public float minFromY=float.MaxValue,maxFromY=float.MinValue;}
        [Serializable] public sealed class CabinetStageAudit {public string fixture,activation;public int seed,actionIndex,rawStepIndex,id,x,y,beforeHP,afterHP,beforeMask,afterMask,lightColor=-1;public float contact,launch=-1,arrival=-1;}
        [Serializable] public sealed class EggWitnessAudit {public string fixture,lowerObservationMode="";public int seed,modelTurn;public EggExpectation expected;public bool motionCoverage,gapBirthCoverage,rawPassed,compiledPassed,seenMoving,seenUpperEntry,seenLowerActive,seenLowerMoving,seenLowerEndpoint,endpointFinalPhaseSeen,posePassed;public int observedFrames,lowerMovingFrames,lowerEndpointFrames,firstLowerFrame=-1;public float firstLowerElapsed=-1;[NonSerialized] public HeartOfTheRain.M46.Motion ownerMotion;[NonSerialized] public BoardStep endpointFinalPhase;[NonSerialized] public float ownerLead,ownerHoldAt,ownerHoldFor,endpointWaitSince=float.NaN;}
        [Serializable] public sealed class ActorOpening {public int seed,actorId,x,y;}
        [Serializable] public sealed class ActorDelivery {public string fixture;public int seed,actionIndex,actorId,x,y;}
        [Serializable] public sealed class SiblingStopAudit {public string fixture,sourceKind,sourceId;public int seed,actionIndex,rawStepIndex,actorId,blockerActorId,row,direction,fromX,toX,blockerX,blockerY,beforeHP,afterHP;}
        [Serializable] public sealed class EggFallAudit {public int seed,actionIndex,id,observedFrames;public float fromX,fromY,toX,toY;public bool seenMoving;}
        [Serializable] public sealed class TurtlePairSample {
            public string fixture,phase;public int seed,actionIndex,frame,phaseIndex,actorA,actorB;public float age,xA,yA,xB,yB,localXA,localYA,localXB,localYB,axisClearance;
        }
        [Serializable] public sealed class CellCenter {public int x,y,id,color,hp,screenX,screenY;public string family;}
        [Serializable] public sealed class Command { public string id, command; }
        [Serializable] public sealed class ActionAudit {
            public string kind, before, after, input;
            public int seed, index, moves, eggs, crates, lights, carts;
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
            public bool cabinetCoverageDeclared;
            public CabinetExpectation[] cabinetContacts;
            public bool vaultCoverageDeclared;public VaultContactExpectation[] vaultContacts;public VaultRevealExpectation[] vaultReveals;public VaultNoHitExpectation[] vaultNoHits;public VaultWindowExpected[] vaultRenderWindows;
            public bool cabinetWindowCoverageDeclared;
            public CabinetRenderWindow[] cabinetRenderWindows;
            public bool cornerCoverageDeclared;
            public CornerClearance[] cornerClearances;
        }
        [Serializable] public sealed class TurtleFixture {
            public string name,caseType,videoRole;
            public bool recordVideo;
            public bool component;
            public string definitionJson, definitionSHA256;
            public string initialCheckpointJson,initialCheckpointSHA256;
            public CampaignReplay route;
            public TurtleExpectation[] expectations;
            public EggExpectation[] eggExpectations;
            public bool eggCoverageDeclared;
            public bool motionCoverageDeclared;
            public string motionFamily;
            public EggExpectation[] motionExpectations;
            public EggExpectation[] gapBirthExpectations;
            public bool cabinetCoverageDeclared;
            public CabinetExpectation[] cabinetExpectations;
            public CabinetNoHitExpectation[] cabinetNoHitExpectations;
            public ChronologyExpectation[] chronologyExpectations;
            public PowerItemExpectation[] itemExpectations;
            public bool itemOwnershipDeclared;public ItemOwnershipExpected[] itemOwnershipExpectations;public bool vaultCoverageDeclared;public VaultContactExpectation[] vaultExpectations;public VaultRevealExpectation[] vaultRevealExpectations;public VaultNoHitExpectation[] vaultNoHitExpectations;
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
            public string sourceKind,sourceId,clockConvention;public string sourceActorScope="before";public int sourceActorCreatedIndex=-1,sourceVaultRootId,sourceVaultRemovalIndex=-1;public float sourceActorCreationTime;
            public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;
            public bool requireTravel = true;
            public int barrierX=-1,barrierY=-1,barrierHpBefore,barrierHpAfter,blockerActorId;
            public string barrierFamily;
            public bool barrierContact;
        }
        [Serializable] public sealed class TurtleRollAudit {
            public int seed, actionIndex, actorId, row, direction, fromX, toX;
            public int retractFrames, shellFrames, emergeFrames,rotatedShellFrames;
            public string sourceKind, sourceId, fixture,caseType, shellScreenshot = "";public string sourceActorScope;public int sourceActorCreatedIndex,sourceVaultRootId,sourceVaultRemovalIndex;public float sourceActorCreationTime;
            public bool contactVerified, directBodyContact, idleAfter,component,posePassed;
            public int barrierX=-1,barrierY=-1,barrierHpBefore,barrierHpAfter,blockerActorId;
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
            public bool capturedWhileBusy,encodedAfterCommand,encodedAfterRequiredObservations;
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
            public string scope="Level55 Turtle/timing review only. Interactive by default. Explicit run55 requires a real OS first touch, fresh natural clears, exact-source pose/rotation checks and labelled component contracts. Representative GPU captures include measured overhead. No profile/reward/provider/store/human-balance, owner approval or release claim.";
            public string timeUnits="Pose wall/local age/outer age use seconds; capture and report elapsed fields use milliseconds. Pose localX is the actual SpriteRenderer local coordinate.";
            public string configSHA256, routeSHA256, retrySHA256, fixtureSHA256, fingerprint, mode="manual", screenshot="";
            public int checks, errors, exceptions, currentLevel, moves, eggs, crates, coins, lights, carts, turn, manualActions, automationActions;
            public int worldTurtles,deferredTurtles,worldCoins,deferredCoins,worldCrates,deferredCrates,vaultMembers,coinsCollected;
            public int expectedVaultFacts,vaultFactsRequired,vaultFactsValidated,vaultNoHitsRequired,vaultNoHitsValidated;public List<VaultNoHitWitness> vaultNoHitWitnesses=new List<VaultNoHitWitness>();public List<VaultContactWitness> vaultWitnesses=new List<VaultContactWitness>();
            public List<VaultRawAudit> vaultRaw=new List<VaultRawAudit>(); public List<VaultRevealAudit> vaultReveals=new List<VaultRevealAudit>();
            public SafeReadout safeReadout; public int safeMeshSamples,safeRetentionFaults;
            public List<VaultWindowWitness> vaultWindows=new List<VaultWindowWitness>();public int expectedVaultWindows,vaultWindowsRequired,vaultWindowsValidated,vaultBeforeRequired,vaultBeforeValidated,vaultAfterRequired,vaultAfterValidated,vaultDoorOpenRequired,vaultDoorOpenValidated;
            public int frames, materialFaults, boundsFaults, topSpawns, eggsRemoved, cratesRemoved, deliveries, sweeps;
            public int lightsCollected,cabinetsOpened,cabinetsRemoved;
            public List<CabinetStageAudit> cabinetStages=new List<CabinetStageAudit>();
            public int cabinetContactsRequired,cabinetContactsValidated,cabinetNoHitsRequired,cabinetNoHitsValidated;
            public List<CabinetWitness> cabinetWitnesses=new List<CabinetWitness>();
            public List<CabinetNoHitWitness> cabinetNoHits=new List<CabinetNoHitWitness>();
            public int renderWindowsDeclared,renderWindowsRequired,renderWindowsValidated;
            public int renderBeforeRequired,renderBeforeValidated,renderAfterRequired,renderAfterValidated;
            public List<CabinetWindowWitness> cabinetWindows=new List<CabinetWindowWitness>();
            public int expectedCornerWitnesses,cornerRequired,cornerValidated,cornerPairSamples,cornerFaults;
            public List<CornerWitness> cornerWitnesses=new List<CornerWitness>();
            public string cabinetRenderScope="Every individual raw/source/clock fact is strict. Physical cabinet stage claims apply only to qualified aggregate root/phase windows; intermediate masks within a group are not individually claimed.";
            public List<SpawnColumnAudit> spawnColumns=new List<SpawnColumnAudit>();
            public int turtlePairFrames,turtlePairSamples,turtlePairFaults;
            public float minTurtlePairAxisClearance=99;
            public TurtlePairSample minimumTurtlePair,failedTurtlePair;
            public int width, height, fromX, fromY, toX, toY, columns, rows, activeCells;
            public float boardFirstCellX,boardFirstCellY,boardColumnDX,boardColumnDY,boardRowDX,boardRowDY,columnDX,columnDY,rowDX,rowDY;
            public string firstActionKind;
            public List<CellCenter> cellCenters=new List<CellCenter>();
            public List<string> recordedFixtures=new List<string>();
            public int expectedItemContacts,expectedEggWitnesses,expectedVideoFixtures,expectedMainDeliveries;
            public List<TurtleClockAudit> turtleClocks=new List<TurtleClockAudit>();
            public List<ActorOpening> openingActors=new List<ActorOpening>();
            public List<ActorDelivery> actorDeliveries=new List<ActorDelivery>();
            public List<SiblingStopAudit> siblingStops=new List<SiblingStopAudit>();
            public int siblingUniqueStops,siblingStopExecutions,stationarySiblingUniqueStops,stationarySiblingExecutions;
            public List<EggFallAudit> eggFalls=new List<EggFallAudit>();
            public bool multiActorPassed,siblingNoStrikePassed,sharedColumnDeliveryPassed,sharedColumnVideoAcknowledged;
            public int turtleComponentVideos,naturalCoverageVideos,expectedFixtureCases,eggWitnessesRequired,eggWitnessesValidated;
            public List<EggWitnessAudit> eggWitnesses=new List<EggWitnessAudit>();
            public int expectedMotionWitnesses,motionWitnessesRequired,motionWitnessesValidated;
            public List<EggWitnessAudit> motionWitnesses=new List<EggWitnessAudit>();
            public int expectedGapBirths,gapBirthsRequired,gapBirthsValidated;
            public int gapLowerMovingValidated,gapLowerEndpointValidated;
            public List<EggWitnessAudit> gapBirthWitnesses=new List<EggWitnessAudit>();
            public List<ActorDelivery> componentDeliveries=new List<ActorDelivery>();
            public bool firstOsTouchPassed, retryPassed, continueStayed55, manualFresh, automationPassed;
            public List<ActionAudit> actions=new List<ActionAudit>();
            public List<RouteAudit> routes=new List<RouteAudit>();
            public List<TurtleRollAudit> turtleRolls=new List<TurtleRollAudit>();
            public List<FixtureAudit> fixtures=new List<FixtureAudit>();
            public List<CaptureAudit> captures=new List<CaptureAudit>();
            public List<ChronologyAudit> chronology=new List<ChronologyAudit>();
            public int chronologyRequired,chronologyValidated;
            public List<PowerItemAudit> powerItems=new List<PowerItemAudit>();
            public int powerItemsRequired,powerItemsValidated,powerItemVideos,oneCellVideoHandshakes;
            public int itemPrefixDeferrals,itemFullQueueChecks,powerWorldMotionRequired,powerWorldMotionValidated,expectedPowerWorldMotions,expectedItemCreationFacts;public List<ItemCreationWitness> itemCreationWitnesses=new List<ItemCreationWitness>();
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
            new[]{"run55","restart55","status55","capture55"}.Contains(command.command);
        void Need(bool condition,string detail) { result.checks++;if(!condition)throw new InvalidOperationException(detail); }
        void Save() {
            if(result==null||saving)return;
            if(ready&&game&&(game.Busy||RequiredIdleProofPending())&&result.error.Length==0){reportSaveRequested=true;result.deferredReportRequests++;return;}
            saving=true;
            try {
                if(game&&game.Model!=null) {
                    result.currentLevel=game.CurrentLevel;result.moves=game.Model.Moves;result.turn=game.Model.Turn;
                    result.eggs=game.Model.Goals.TryGetValue("egg",out int eggs)?eggs:0;result.carts=game.Model.Goals.TryGetValue("millcart",out int carts)?carts:0;result.crates=game.Model.Goals.TryGetValue("crate",out int crates)?crates:0;result.lights=game.Model.Goals.TryGetValue("rainlight",out int lights)?lights:0;
                    UpdateDeferredCounts();result.fingerprint=CampaignReplayRules.Fingerprint(game.Model);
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
            result.status="FAIL_LEVEL55_ANDROID";result.commandState="FAILED";
            if(game)game.ReviewInputBlocked=true;Save();
        }
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void OnGUI() {
            if(!testingFixture)return;
            var previous=GUI.color;GUI.color=new Color(1,.9f,.4f);
            var style=new GUIStyle(GUI.skin.box){fontSize=Mathf.Max(18,Screen.width/35),alignment=TextAnchor.MiddleCenter};
            GUI.Box(new Rect(0,Screen.height-64,Screen.width,64),"LEVEL 55 "+(previewAssets.boards.levels[54]==authoredDefinition?"NATURAL COVERAGE":"COMPONENT TEST - NOT REFERENCE BOARD")+"\n"+fixtureName,style);GUI.color=previous;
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
            if(File.Exists(At("Level55Command.json")))File.Delete(At("Level55Command.json"));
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
            Need(VaultQualificationReady,"Level55 native Vault coverage/observation packet is not frozen yet; preparation cannot execute.");
            Need(PowerActivation!=null&&LiveDrawBuffer!=null,"Chronology source identity/live draw metadata required.");
            Need(uiAssets&&uiAssets.boards&&uiAssets.boards.levels.Length>=55&&checkedReplays&&checkedRetryReplays&&checkedTurtleFixtures,"Revised Level55 assets, fresh routes and Turtle contact fixtures required.");
            var authoredLevel=JsonUtility.FromJson<LevelData>(uiAssets.boards.levels[54].text);
            authored=JsonUtility.FromJson<CampaignReplaySet>(checkedReplays.text).runs.Single(r=>r.level==55&&r.seed==authoredLevel.tileSeed);
            Need(authored.budget==authoredLevel.movesProposal&&authored.expectedStatus=="Won"&&authored.actions!=null&&authored.actions.Length>0&&authored.actions.Length<=authored.budget,"Newly qualified authored Turtle route required.");
            var first=authored.actions[0];
            Need((first.kind=="swap"||first.kind=="tap")&&Swap!=null&&Tap!=null&&Position!=null,"Qualified first normal handler action required.");
            result.firstActionKind=first.kind;
            result.configSHA256=ProfileJson.Hash(uiAssets.boards.levels[54].text);
            authoredDefinition=uiAssets.boards.levels[54];
            result.routeSHA256=ProfileJson.Hash(checkedReplays.text);
            result.retrySHA256=checkedRetryReplays?ProfileJson.Hash(checkedRetryReplays.text):"not supplied";
            result.fixtureSHA256=ProfileJson.Hash(checkedTurtleFixtures.text);
            result.authoredOpening=authored.actions[0].before;result.expectedAuthoredActions=authored.actions.Length;
            turtleFixtures=JsonUtility.FromJson<TurtleFixtureSet>(checkedTurtleFixtures.text);
            Need(turtleFixtures!=null&&turtleFixtures.version==1&&turtleFixtures.level==55&&
                turtleFixtures.definitionSHA256==result.configSHA256&&turtleFixtures.cases!=null&&turtleFixtures.cases.Length>0,
                "Turtle fixtures must qualify the exact current definition.");
            foreach(var fixture in turtleFixtures.cases) {
                // Source-bound corner cases get their own before-input clip,
                // including the natural retry; this is an extra QA recording.
                fixture.recordVideo|=turtleFixtures.cornerClearances!=null&&turtleFixtures.cornerClearances.Any(e=>e.fixture==fixture.name);
                if(string.IsNullOrEmpty(fixture.caseType))fixture.caseType=fixture.component?"multi_turtle":"natural";
                fixture.eggExpectations=fixture.eggExpectations??Array.Empty<EggExpectation>();
                fixture.motionExpectations=fixture.motionExpectations??Array.Empty<EggExpectation>();
                fixture.gapBirthExpectations=fixture.gapBirthExpectations??Array.Empty<EggExpectation>();
                fixture.expectations=fixture.expectations??Array.Empty<TurtleExpectation>();
                fixture.chronologyExpectations=fixture.chronologyExpectations??Array.Empty<ChronologyExpectation>();
                fixture.itemExpectations=fixture.itemExpectations??Array.Empty<PowerItemExpectation>();
                fixture.itemOwnershipExpectations=fixture.itemOwnershipExpectations??Array.Empty<ItemOwnershipExpected>();
                Need(fixture.itemOwnershipDeclared&&fixture.itemOwnershipExpectations.Length==fixture.itemExpectations.Length,"Native item lineage must be explicitly declared for every case.");
                fixture.cabinetExpectations=fixture.cabinetExpectations??Array.Empty<CabinetExpectation>();
                fixture.cabinetNoHitExpectations=fixture.cabinetNoHitExpectations??Array.Empty<CabinetNoHitExpectation>();
                
            }
            turtleFixtures.cabinetContacts=turtleFixtures.cabinetContacts??Array.Empty<CabinetExpectation>();
            turtleFixtures.cabinetRenderWindows=turtleFixtures.cabinetRenderWindows??Array.Empty<CabinetRenderWindow>();
            turtleFixtures.cornerClearances=turtleFixtures.cornerClearances??Array.Empty<CornerClearance>();
            result.expectedCornerWitnesses=turtleFixtures.cornerClearances.Length+turtleFixtures.cornerClearances.Count(e=>!e.component);
            Need(turtleFixtures.vaultCoverageDeclared&&turtleFixtures.vaultContacts!=null&&turtleFixtures.vaultReveals!=null,"Final source-bound vault packet is required.");
            Need(turtleFixtures.vaultRenderWindows!=null,"Final native physical Safe observation windows required.");
            result.expectedVaultWindows=turtleFixtures.vaultRenderWindows.Length+turtleFixtures.vaultRenderWindows.Count(w=>!turtleFixtures.cases.Single(c=>c.name==w.fixture).component);
            result.expectedVaultFacts=turtleFixtures.vaultContacts.Length+turtleFixtures.vaultContacts.Count(e=>!turtleFixtures.cases.Single(c=>c.name==e.fixture).component);
            result.expectedMainDeliveries=3*authoredLevel.referenceVault.payload.Count(p=>p.family=="millcart");
            result.expectedFixtureCases=turtleFixtures.cases.Length;
            result.expectedItemContacts=turtleFixtures.cases.Sum(c=>c.itemExpectations.Length);
            result.expectedPowerWorldMotions=turtleFixtures.cases.Sum(c=>c.itemOwnershipExpectations.Sum(o=>(o.worldLegs??Array.Empty<ItemWorldMotion>()).Length));
            result.expectedItemCreationFacts=turtleFixtures.cases.Sum(c=>c.itemOwnershipExpectations.Count(o=>o.promotionActionIndex>=0));
            result.expectedEggWitnesses=turtleFixtures.cases.Sum(c=>c.eggExpectations.Length);
            result.expectedMotionWitnesses=turtleFixtures.cases.Sum(c=>c.motionExpectations.Length);
            result.expectedGapBirths=turtleFixtures.cases.Sum(c=>c.gapBirthExpectations.Length);
            result.expectedVideoFixtures=turtleFixtures.cases.Count(c=>c.recordVideo||c.itemExpectations.Length>0);
            previewAssets=Instantiate(uiAssets);previewAssets.boards=Instantiate(uiAssets.boards);
            previewAssets.boards.levels=uiAssets.boards.levels.Take(55).ToArray();
            Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;GameLocale.Select(0);
            game=new GameObject("Level55 owner review").AddComponent<GameplayScreen>();game.enabled=false;
            game.uiAssets=previewAssets;game.initialLevel=55;game.initialSeed=(uint)authored.seed;game.showLevelIntro=false;
            game.playbackSpeed=1;game.HintsEnabled=true;game.ManualPlaytestProtected=true;game.ReviewInputBlocked=true;game.ModelTurnAccepted+=Accepted;
            game.StepStarted+=ChronologyStepStarted;
            game.LevelLoaded+=number=>{if(number!=55)Fail("This review must never load another level.");};
            game.enabled=true;yield return Ready();BindHud();CheckOpening(authored);
            HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
            yield return null;yield return new WaitForEndOfFrame();
            ready=true;yield return ManualReady();
            while(result.error.Length==0) {
                if(showIntroduction){showIntroduction=false;yield return Ready();yield return ManualReady();}
                if(!File.Exists(At("Level55Command.json"))){yield return null;continue;}
                Command command=null;
                try{command=JsonUtility.FromJson<Command>(File.ReadAllText(At("Level55Command.json")));}
                catch(Exception error){result.commandState="REJECTED: "+error.Message;}
                File.Delete(At("Level55Command.json"));
                if(!ValidCommand(command)){result.commandState="REJECTED_LEVEL55_COMMAND";Save();continue;}
                if(!commandIds.Add(command.id)){result.commandState="DUPLICATE_IGNORED";Save();continue;}
                result.commandId=command.id;result.commandState="RUNNING";Save();
                if(command.command=="run55")yield return Automatic();
                else if(command.command=="restart55"){UseAuthoredDefinition();Reset((uint)authored.seed);yield return Ready();CheckOpening(authored);yield return ManualReady();}
                else if(command.command=="capture55")yield return Shot("HostCapture_"+command.id+".png");
                result.commandState="DONE";Save();
            }
        }
        void BindHud() {
            retrySeed=(uint)authored.seed;
            Hud.RetryPressed=()=>{Reset(retrySeed);if(!automating)showIntroduction=true;};
            Hud.ContinuePressed=()=>{result.continueStayed55=true;Reset((uint)authored.seed);if(!automating)showIntroduction=true;};
        }
        void Reset(uint seed) {
            Hud.Close(false);game.SetPause(false);game.ReviewInputBlocked=true;requestedActionIndex=-1;
            game.DeferTerminalPresentation=automating;game.Load(54,seed,"level55_qa_retry");
        }
        void UseAuthoredDefinition() {previewAssets.boards.levels[54]=authoredDefinition;testingFixture=false;fixtureName="";activeChronology.Clear();activePowerItems.Clear();game.pendingCheckpoint=null;result.activeFixture=result.activeCaseType="";}
        IEnumerator Ready() {
            float until=Time.realtimeSinceStartup+100;
            while((!game.InitializationComplete||game.Model==null||game.Busy||RequiredIdleProofPending()||pendingCaptures.Count>0)&&Time.realtimeSinceStartup<until)yield return null;
            Need(game.InitializationComplete&&game.Model!=null&&!game.Busy&&!RequiredIdleProofPending()&&pendingCaptures.Count==0&&string.IsNullOrEmpty(game.StartingPowerError),"Gameplay readiness/animation/capture timeout: "+game.StartingPowerError);
            yield return new WaitForEndOfFrame();
            var currentBank=Read<M46AtlasBank>("bank");
            if(poseBank!=currentBank) {
                poseBank=currentBank;idleTexture=game.ObstacleIntroductionSprite("turtle_1").texture;
                retractTexture=game.ObstacleIntroductionSprite("turtle_retract").texture;shellTexture=game.ObstacleIntroductionSprite("turtle_shell").texture;
            }
        }
        void CheckOpening(CampaignReplay route) {
            var b=game.Model;b.Validate();
            var declared=JsonUtility.FromJson<LevelData>(authoredDefinition.text);
            Need(game.CurrentLevel==55&&previewAssets.boards.levels.Length==55&&b.Level.id=="C02_L055"&&
                b.Level.chapterTwoReferenceVersion==1&&b.Level.turtleRollVersion==1&&b.Level.columns==9&&b.Level.rows==10&&
                b.Active.Count==90&&b.Pieces.Count==90&&b.Moves==21&&b.Turn==0&&b.Status=="Playing","Wrong Level55 opening.");
            Need(b.Goals.Count==4&&b.Goals["coin"]==18&&b.Goals["crate"]==10&&b.Goals["egg"]==44&&b.Goals["millcart"]==2&&
                b.Pieces.Values.Count(p=>p.family=="referencevault")==30&&b.Pieces.Values.Count(p=>p.family=="referencevault"&&p.IsAnchor&&p.hp==10&&p.color==5)==1&&
                !b.Pieces.Values.Any(p=>p.family=="millcart"||p.family=="coin"||p.family=="crate")&&
                b.Pieces.Values.Count(p=>p.family=="egg"&&p.hp==1)==44&&b.Pieces.Values.Count(p=>p.family=="gem")==16&&b.Pieces.Values.All(p=>p.family!="power"),"Exact deferred vault/eggs/ordinary opening differs.");
            Need(declared.activeCells.Length==90&&declared.activeCells.All(c=>b.Inside(c.x,c.y))&&
                declared.obstacles.All(o=>b.At(o.x,o.y)?.family==o.family&&b.At(o.x,o.y)?.hp==o.hp)&&
                declared.initialTiles.Length==16&&declared.initialTiles.All(t=>b.At(t.x,t.y)?.family=="gem"&&b.At(t.x,t.y)?.color==t.color),"Mask, placements or16 source-qualified colors differ.");
            UpdateDeferredCounts();Need(result.worldTurtles==0&&result.deferredTurtles==2&&result.worldCoins==0&&result.deferredCoins==18&&result.worldCrates==0&&result.deferredCrates==10,"Opening world/deferred counts must remain separate from four HUD goals.");
            Need(game.CurrentSeed==(uint)route.seed&&CampaignReplayRules.Fingerprint(b)==route.actions[0].before,"Opening differs from checked route.");
            Need(Stock(),"Opening changed isolated stock.");CheckCheckpoint();CheckHud();CheckConservation();
            game.GetComponentsInChildren(false,poseRenderers);
            foreach(var actor in b.Pieces.Values.Where(p=>p.family=="millcart")) {
                Need(PoseRenderer("turtle_1",actor.id)!=null,"Actor-specific idle Turtle renderer missing: "+actor.id);
                if(!result.openingActors.Any(a=>a.seed==route.seed&&a.actorId==actor.id))result.openingActors.Add(new ActorOpening{seed=route.seed,actorId=actor.id,x=actor.x,y=actor.y});
            }
            var turtle=game.ObstacleIntroductionSprite("turtle_1");
            Need(turtle&&Hud.MillCartGoalIcon&&Hud.MillCartGoalIcon.texture==turtle.texture,"Approved Turtle goal artwork missing.");
            var camera=Read<Camera>("view");var root=Read<Transform>("root");var move=authored.actions[0];
            Vector3 Point(int x,int y)=>camera.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)x,(float)y})));
            Vector2 ScreenPoint(int x,int y){var point=Point(x,y);return new Vector2(point.x,Screen.height-point.y);}
            var first=ScreenPoint(0,b.Level.rows-1);var column=ScreenPoint(1,b.Level.rows-1)-first;var row=ScreenPoint(0,b.Level.rows-2)-first;
            result.columns=b.Level.columns;result.rows=b.Level.rows;result.activeCells=b.Active.Count;
            result.boardFirstCellX=first.x;result.boardFirstCellY=first.y;result.boardColumnDX=column.x;result.boardColumnDY=column.y;result.boardRowDX=row.x;result.boardRowDY=row.y;result.columnDX=column.x;result.columnDY=column.y;result.rowDX=row.x;result.rowDY=row.y;
            result.cellCenters.Clear();foreach(var piece in b.Pieces.Values){var point=ScreenPoint(piece.x,piece.y);result.cellCenters.Add(new CellCenter{x=piece.x,y=piece.y,id=piece.id,family=piece.family,color=piece.color,hp=piece.hp,screenX=Mathf.RoundToInt(point.x),screenY=Mathf.RoundToInt(point.y)});}
            var from=ScreenPoint(move.ax,move.ay);var to=move.kind=="tap"?from:ScreenPoint(move.bx,move.by);
            result.width=Screen.width;result.height=Screen.height;result.fromX=Mathf.RoundToInt(from.x);result.fromY=Mathf.RoundToInt(from.y);result.toX=Mathf.RoundToInt(to.x);result.toY=Mathf.RoundToInt(to.y);
        }
        void CheckConservation() {
            bool closed=game.Model.Pieces.Values.Any(p=>p.family=="referencevault"&&p.IsAnchor);
            foreach(var goal in game.Model.Goals) {
                int live=game.Model.Pieces.Values.Where(p=>p.IsAnchor&&BoardModel.GoalFamily(p)==goal.Key).Sum(BoardModel.GoalUnits);
                int hidden=closed?(game.Model.Level.referenceVault.payload??Array.Empty<ObstacleCell>()).Count(p=>p.family==goal.Key):0;
                Need(goal.Value==live+hidden,"Goal/live plus exact deferred payload conservation failed: "+goal.Key);
            }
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
            result.manualFresh=game.Model.Turn==0&&game.CurrentLevel==55;
            result.status=result.automationPassed?"PASS_LEVEL55_ANDROID_MANUAL_READY":"MANUAL_LEVEL55_READY";Save();
            yield return Shot(result.automationPassed?"FinalManualOpening.png":"ManualFreshOpening.png");
            var card=ObstacleIntroductionRules.Plan(game.Model.Level,54,false,false).FirstOrDefault(c=>c.Family=="millcart");
            if(card==null){Save();yield break;}
            var introduction=game.ObstacleIntroductionSprite(card.ArtKey);
            Need(introduction&&introduction.texture==game.ObstacleIntroductionSprite("turtle_1").texture,"Introduction must display the revised idle Turtle.");
            Hud.ShowObstacleIntroduction(card,()=>game.SetPause(false),introduction);
            yield return Shot(result.automationPassed?"FinalManualIntroduction.png":"ManualIntroduction.png");Save();
        }
        IEnumerator Automatic() {
            Need(checkedRetryReplays,"Freshly qualified retry routes are required for automation.");
            var retries=JsonUtility.FromJson<CampaignReplaySet>(checkedRetryReplays.text).runs.Where(r=>r.level==55&&r.seed!=authored.seed).ToArray();
            Need(retries.Length==2&&retries.Select(r=>r.seed).OrderBy(s=>s).SequenceEqual(JsonUtility.FromJson<LevelData>(authoredDefinition.text).retryOpeningSeeds.OrderBy(s=>s))&&
                retries.All(r=>r.expectedStatus=="Won"&&r.actions!=null&&r.actions.Length>0),"Both current retry seeds must be qualified.");
            automating=true;result.mode="auto";result.automationPassed=false;result.manualFresh=false;result.firstOsTouchPassed=false;
            queuedShots.Clear();shots.Clear();shellShots.Clear();rollAudits.Clear();capturedRoles.Clear();claimedRoles.Clear();previousPoseWall.Clear();lastObservedShell=null;
            result.captures.Clear();result.naturalRepresentativeCaptures=result.barrierRepresentativeCaptures=result.shortRepresentativeCaptures=0;
            result.oneCellComponentPassed=false;
            result.screenshots.RemoveAll(name=>name.StartsWith("Authored")||name.StartsWith("Retry")||name.StartsWith("Component_")||name.StartsWith("Coverage_"));
            result.actions.Clear();result.routes.Clear();result.turtleRolls.Clear();result.fixtures.Clear();result.automationActions=result.fixtureActions=result.fixtureCases=result.requiredTurtleExpectations=0;
            result.poseValidatedActivations=0;
            result.overlappingBodyFaults=0;result.turtlePairFrames=result.turtlePairSamples=result.turtlePairFaults=0;result.minTurtlePairAxisClearance=99;result.minimumTurtlePair=result.failedTurtlePair=null;
            result.chronology.Clear();result.chronologyRequired=result.chronologyValidated=0;
            result.powerItems.Clear();activePowerItems.Clear();recordedItemKinds.Clear();queuedItemVideo=heldItemVideo=false;
            result.powerItemsRequired=result.powerItemsValidated=result.powerItemVideos=result.oneCellVideoHandshakes=0;
            result.deferredReportRequests=result.reportWritesDuringCommand=result.maxPendingCaptures=0;reportSaveRequested=false;
            result.itemPrefixDeferrals=result.itemFullQueueChecks=0;result.itemCreationWitnesses.Clear();result.powerWorldMotionRequired=result.powerWorldMotionValidated=0;
            result.turtleCoveragePassed=result.lowerRowMatchPassed=result.directPowerBodyPassed=result.naturalDirectPowerBodyPassed=result.leftRollPassed=result.rightRollPassed=result.shellArtPassed=false;
            result.cratesRemoved=result.eggsRemoved=result.deliveries=result.sweeps=result.topSpawns=0;
            result.lightsCollected=result.cabinetsOpened=result.cabinetsRemoved=0;result.coinsCollected=0;result.vaultRaw.Clear();result.vaultReveals.Clear();result.vaultWitnesses.Clear();result.vaultFactsRequired=result.vaultFactsValidated=0;result.vaultNoHitWitnesses.Clear();result.vaultNoHitsRequired=result.vaultNoHitsValidated=0;result.vaultWindows.Clear();vaultWindowClock=null;result.vaultWindowsRequired=result.vaultWindowsValidated=result.vaultBeforeRequired=result.vaultBeforeValidated=result.vaultAfterRequired=result.vaultAfterValidated=result.vaultDoorOpenRequired=result.vaultDoorOpenValidated=0;
            result.cabinetStages.Clear();
            result.cabinetWitnesses.Clear();result.cabinetNoHits.Clear();result.cabinetContactsRequired=result.cabinetContactsValidated=result.cabinetNoHitsRequired=result.cabinetNoHitsValidated=0;
            result.cabinetWindows.Clear();result.renderWindowsDeclared=result.renderWindowsRequired=result.renderWindowsValidated=0;cabinetActionClock=null;
            result.renderBeforeRequired=result.renderBeforeValidated=result.renderAfterRequired=result.renderAfterValidated=0;
            result.cornerWitnesses.Clear();result.cornerRequired=result.cornerValidated=result.cornerPairSamples=result.cornerFaults=0;
            result.motionWitnesses.Clear();result.motionWitnessesRequired=result.motionWitnessesValidated=0;
            result.gapBirthWitnesses.Clear();result.gapBirthsRequired=result.gapBirthsValidated=0;
            result.gapLowerMovingValidated=result.gapLowerEndpointValidated=0;
            result.siblingStops.Clear();
            result.siblingUniqueStops=result.siblingStopExecutions=result.stationarySiblingUniqueStops=result.stationarySiblingExecutions=0;
            result.siblingNoStrikePassed=false;
            result.recordedFixtures.Clear();result.eggWitnesses.Clear();result.eggWitnessesRequired=result.eggWitnessesValidated=result.naturalCoverageVideos=0;result.componentDeliveries.Clear();result.sharedColumnDeliveryPassed=result.sharedColumnVideoAcknowledged=false;result.turtleComponentVideos=0;result.turtleClocks.Clear();result.openingActors.Clear();result.actorDeliveries.Clear();result.eggFalls.Clear();result.multiActorPassed=false;
            result.expectedActions=authored.actions.Length+retries.Sum(r=>r.actions.Length);
            UseAuthoredDefinition();
            runPrefix="Authored";Reset((uint)authored.seed);yield return Ready();CheckOpening(authored);yield return Shot("AuthoredOpening.png");
            requestedActionIndex=0;
            VaultBeforeAction(authored,0);
            CabinetBeforeAction(authored,0);
            game.ReviewInputBlocked=false;result.status="WAIT_FIRST_OS55";result.commandState="WAIT_FIRST_OS55";Save();
            float until=Time.realtimeSinceStartup+180;
            while(game.Model.Turn==0&&Time.realtimeSinceStartup<until)yield return null;
            game.ReviewInputBlocked=true;
            Need(game.Model.Turn==1&&CampaignReplayRules.Fingerprint(game.Model)==authored.actions[0].after,"Real OS guided swipe missing or differs from checked first action.");
            result.firstOsTouchPassed=true;result.actions.Add(Audit(authored,0,"OS touch"));yield return Ready();CheckHud();CheckCheckpoint();
            CheckTurtleAction(authored.seed,0);
            yield return WaitCabinetWindows();
            CheckCabinetAction();CheckVaultAction();yield return WaitVaultWindows();
            CheckConservation();
            yield return Shot("AuthoredAfterGuidedSwipe.png");yield return PlayRoute(authored,1);
            foreach(var retry in retries.OrderBy(r=>r.seed)) {
                runPrefix="Retry"+retry.seed;retrySeed=(uint)retry.seed;Hud.RetryPressed.Invoke();
                yield return Ready();CheckOpening(retry);yield return Shot(runPrefix+"Opening.png");yield return PlayRoute(retry,0);
            }
            result.retryPassed=true;
            Need(result.routes.Count==3&&result.routes.All(r=>r.won)&&result.firstOsTouchPassed&&result.sweeps>0&&
                result.deliveries==3*JsonUtility.FromJson<LevelData>(authoredDefinition.text).goals.Single(g=>g.family=="millcart").count&&result.automationActions==result.expectedActions&&result.errors==0&&result.exceptions==0,"Three newly qualified routes must really win, collect all four goals and deliver every declared hidden actor, with unchanged stock and no faults.");
            yield return PlayTurtleFixtures();
            Need(result.turtleCoveragePassed&&result.shellArtPassed,"Every declared mechanical contact/pose/render fact must complete.");
            Need(result.chronologyValidated==result.chronologyRequired,"Any supplied chronology proof must complete.");
            Need(result.powerItemsRequired==result.expectedItemContacts&&result.powerItemsValidated==result.powerItemsRequired&&result.itemFullQueueChecks==result.powerItemsRequired,
                "Every supplied power-item source/contact/render proof must complete.");
            Need(result.powerWorldMotionRequired==result.expectedPowerWorldMotions&&result.powerWorldMotionValidated==result.powerWorldMotionRequired&&result.itemCreationWitnesses.Count==result.expectedItemCreationFacts&&result.itemCreationWitnesses.All(c=>c.rawPassed&&c.compiledPassed),"Every declared item creation and dated world transport must have actual source/renderer ownership proof.");
            Need(result.openingActors.GroupBy(a=>a.seed).Count()==3&&result.openingActors.GroupBy(a=>a.seed).All(group=>group.Count()==JsonUtility.FromJson<LevelData>(authoredDefinition.text).referenceVault.payload.Count(p=>p.family=="millcart")&&group.All(actor=>
                result.actorDeliveries.Count(d=>d.seed==actor.seed&&d.actorId==actor.actorId)==1)),
                "Each initial Turtle needs its own actual pose proof and exactly one delivery.");
            Need(result.eggWitnessesRequired==result.expectedEggWitnesses&&result.eggWitnessesValidated==result.eggWitnessesRequired,
                "Only native-declared existing egg motions require positive same-ID actual observations.");
            Need(result.motionWitnessesRequired==result.expectedMotionWitnesses&&result.motionWitnessesValidated==result.motionWitnessesRequired,"Every native-declared existing-family dated motion must be physically observed.");
            Need(result.gapBirthsRequired==result.expectedGapBirths&&result.gapBirthsValidated==result.gapBirthsRequired,"Every qualified top-born gap identity must have its own dated actual renderer proof.");
            Need(result.gapLowerMovingValidated+result.gapLowerEndpointValidated==result.gapBirthsValidated,"Each lower gap observation must be reported honestly as motion or retained endpoint.");
            Need(turtleFixtures.cases.Where(c=>c.recordVideo||c.itemExpectations.Length>0).All(c=>result.recordedFixtures.Contains(c.name))&&
                result.recordedFixtures.Count==result.expectedVideoFixtures,"Every declared representative needs its own before-input video handshake.");
            result.multiActorPassed=true;
            Need(result.reportWritesDuringCommand==0&&pendingCaptures.Count==0&&result.captures.All(c=>c.encodedAfterCommand&&c.encodedAfterRequiredObservations),"PNG encoding/file/report persistence must wait until command playback has finished.");
            Need(result.turtlePairSamples>0&&result.turtlePairFaults==0,"Distinct-actor actual body clearance must pass throughout playback.");
            result.siblingStopExecutions=result.siblingStops.Count;result.siblingUniqueStops=result.siblingStops.Select(SiblingKey).Distinct().Count();
            result.stationarySiblingExecutions=result.siblingStops.Count(s=>s.fromX==s.toX);result.stationarySiblingUniqueStops=result.siblingStops.Where(s=>s.fromX==s.toX).Select(SiblingKey).Distinct().Count();
            result.siblingNoStrikePassed=true;
            Need(result.cabinetContactsValidated==result.cabinetContactsRequired&&result.cabinetNoHitsValidated==result.cabinetNoHitsRequired,"Any separately declared cabinet facts must complete.");
            Need(result.renderWindowsValidated==result.renderWindowsRequired&&result.renderBeforeValidated==result.renderBeforeRequired&&result.renderAfterValidated==result.renderAfterRequired,"Any separately declared legacy render obligations must complete.");
            Need(result.cornerRequired==result.expectedCornerWitnesses&&result.cornerValidated==result.cornerRequired&&result.cornerFaults==0,"Any qualified corner controls must complete.");
            CheckVaultCompletion();
            result.automationPassed=true;result.status="PASS_LEVEL55_ANDROID";Save();
            // The exact continuation callback must stay on 55 pending owner approval.
            UseAuthoredDefinition();
            Hud.ContinuePressed.Invoke();yield return Ready();CheckOpening(authored);
            Need(result.continueStayed55&&game.CurrentLevel==55,"Continue escaped Level55.");
            yield return ManualReady();
            File.WriteAllText(At("Level55Device_"+result.runId+"_"+result.commandId+".json"),JsonUtility.ToJson(result,true));
        }
        ActionAudit Audit(CampaignReplay route,int index,string input)=>new ActionAudit{
            seed=route.seed,index=index,input=input,kind=route.actions[index].kind,before=route.actions[index].before,
            after=CampaignReplayRules.Fingerprint(game.Model),moves=game.Model.Moves,eggs=game.Model.Goals.TryGetValue("egg",out int eggs)?eggs:0,crates=game.Model.Goals.TryGetValue("crate",out int crates)?crates:0,lights=game.Model.Goals.TryGetValue("rainlight",out int lights)?lights:0,carts=game.Model.Goals.TryGetValue("millcart",out int carts)?carts:0
        };
        bool FixtureStock(CampaignReplay route,int actions) {
            int hammers=route.actions.Take(actions).Count(a=>a.kind=="hammer");var stock=Read<BoosterInventory>("inventory");
            return stock.hammer==3-hammers&&stock.axe==3&&stock.ram==3&&stock.atlas==3;
        }
        IEnumerator PlayTurtleFixtures() {
            foreach(var fixture in turtleFixtures.cases) {
                Need(fixture!=null&&!string.IsNullOrEmpty(fixture.name)&&fixture.name.All(c=>char.IsLetterOrDigit(c)||c=='_')&&
                    fixture.route!=null&&fixture.route.level==55&&fixture.route.actions!=null&&fixture.route.actions.Length>0&&
                    fixture.expectations!=null&&(fixture.expectations.Length>0||fixture.vaultCoverageDeclared&&((fixture.vaultExpectations?.Length??0)>0||(fixture.vaultRevealExpectations?.Length??0)>0||(fixture.vaultNoHitExpectations?.Length??0)>0)||fixture.caseType=="motion"&&fixture.motionExpectations.Length>0||fixture.caseType=="chronology"&&fixture.chronologyExpectations.Length>0||fixture.caseType=="cabinet"&&fixture.cabinetCoverageDeclared&&(fixture.cabinetExpectations.Length>0||fixture.cabinetNoHitExpectations.Length>0)||fixture.caseType=="gap_refill"&&fixture.gapBirthExpectations.Length>0||fixture.caseType=="corner_clearance"&&turtleFixtures.cornerClearances.Any(e=>e.fixture==fixture.name&&e.component)),"Invalid native Turtle/cabinet/gap/corner/chronology fixture case.");
                UseAuthoredDefinition();testingFixture=true;fixtureName=fixture.name;
                result.activeFixture=fixtureName;result.activeCaseType=fixture.caseType??"turtle";
                runPrefix=(fixture.component?"Component_":"Coverage_")+fixture.name;
                if(fixture.component) {
                    Need(!string.IsNullOrEmpty(fixture.definitionJson)&&ProfileJson.Hash(fixture.definitionJson)==fixture.definitionSHA256,"Component definition hash differs.");
                    var level=JsonUtility.FromJson<LevelData>(fixture.definitionJson);
                    Need(level.id=="C02_L055"&&level.globalLevel==55&&level.turtleRollVersion==1&&level.chapterTwoReferenceVersion==1,"Component scenario escaped revised Level55 scope.");
                    previewAssets.boards.levels[54]=new TextAsset(fixture.definitionJson);
                } else Need(string.IsNullOrEmpty(fixture.definitionJson),"Natural coverage must use the authored board.");
                if(!string.IsNullOrEmpty(fixture.initialCheckpointJson)) {
                    Need(fixture.component&&(fixture.component)&&ProfileJson.Hash(fixture.initialCheckpointJson)==fixture.initialCheckpointSHA256,"Only an explicitly labelled power-item/one-cell component may restore its exact qualified sandbox state.");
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
                    Need(expected.actionIndex>=0&&expected.actionIndex<fixture.route.actions.Length&&fixture.itemOwnershipDeclared&&fixture.itemOwnershipExpectations.Count(o=>o.actionIndex==expected.actionIndex&&o.itemId==expected.itemId&&o.actorId==expected.actorId)==1,"Each natural/component item must belong to its exact qualified action and unique native lineage.");
                    var audit=new PowerItemAudit{fixture=fixtureName,expected=expected,ownership=fixture.itemOwnershipExpectations.Single(o=>o.actionIndex==expected.actionIndex&&o.itemId==expected.itemId),preActionTurn=-1};
                    activePowerItems.Add(audit);result.powerItems.Add(audit);result.powerItemsRequired++;
                }
                if(activePowerItems.Count>0){yield return null;yield return new WaitForEndOfFrame();}
                if(!fixture.component||fixture.caseType=="chronology"||fixture.expectations.Any(e=>!string.IsNullOrEmpty(e.barrierFamily)))yield return Shot(runPrefix+"Opening.png");
                if(fixture.caseType=="chronology")yield return WaitChronologyVideo();
                if(activePowerItems.Count>0&&SelectPowerItemVideo(fixture))yield return WaitPowerItemVideo();
                int[] sharedActors=fixture.name=="SharedColumnDelivery"?game.Model.Pieces.Values.Where(p=>p.family=="millcart").Select(p=>p.id).OrderBy(id=>id).ToArray():Array.Empty<int>();
                if(fixture.recordVideo&&activePowerItems.Count==0)yield return WaitTurtleVideo();
                yield return PlayRoute(fixture.route,0);
                if(fixture.name=="SharedColumnDelivery") {
                    var delivered=result.componentDeliveries.Where(d=>d.fixture==fixtureName).Select(d=>d.actorId).OrderBy(id=>id).ToArray();
                    Need(sharedActors.Length>1&&delivered.SequenceEqual(sharedActors)&&game.Model.Goals["millcart"]==0,
                        "Shared-column component must deliver exactly its own declared distinct actors.");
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
            result.shellArtPassed=result.turtleRolls.All(a=>a.posePassed)&&result.naturalRepresentativeCaptures>0&&result.barrierRepresentativeCaptures==
                turtleFixtures.cases.Count(c=>c.component&&c.expectations.Any(e=>!string.IsNullOrEmpty(e.barrierFamily)));
            result.oneCellComponentPassed=new[]{-1,1}.All(direction=>audits.Any(a=>a.component&&a.caseType=="one_cell"&&a.direction==direction&&Math.Abs(a.toX-a.fromX)==1&&
                a.posePassed&&a.retractFrames>0&&a.rotatedShellFrames>0&&a.emergeFrames>0&&a.shellScreenshot.Length>0));
            result.turtleCoveragePassed=result.fixtureCases==turtleFixtures.cases.Length&&result.requiredTurtleExpectations>0&&
                result.poseValidatedActivations==result.turtleRolls.Count;
            UseAuthoredDefinition();Save();
        }
        IEnumerator PlayRoute(CampaignReplay route,int start) {
            result.status="PLAYING_LEVEL55_ROUTE";result.commandState="RUNNING";Save();
            for(int i=start;i<route.actions.Length;i++) {
                var move=route.actions[i];int turn=game.Model.Turn;
                requestedActionIndex=i;
                Need(CampaignReplayRules.Fingerprint(game.Model)==move.before&&(testingFixture?FixtureStock(route,i):Stock()),"Route diverged before action "+i);
                yield return PreparePowerOwnershipBeforeAction(i);
                VaultBeforeAction(route,i);
                CabinetBeforeAction(route,i);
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
                CheckTurtleAction(route.seed,i);CheckChronologyAction();CheckPowerItemAction();CheckEggWitnessAction();CheckCornerAction();
                yield return WaitCabinetWindows();
                CheckCabinetAction();CheckVaultAction();yield return WaitVaultWindows();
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
            if(testingFixture&&!turtleFixtures.cases.Single(c=>c.name==fixtureName).component)result.naturalCoverageVideos++;
            else result.turtleComponentVideos++;
            if(fixtureName=="SharedColumnDelivery")result.sharedColumnVideoAcknowledged=true;
            result.recordedFixtures.Add(fixtureName);
            result.commandState="RUNNING";Save();
        }
        public static int ExistingEggMotions(TurnResult turn)=>turn.steps.Sum(step=>step.motion.Count(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY)&&step.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")));
        public static int ExistingFamilyMotions(TurnResult turn,string family)=>turn.steps.Sum(step=>step.motion.Count(m=>!m.spawned&&m.fromY>m.toY&&step.before.pieces.Any(p=>p.id==m.id&&p.family==family)));
        static string SiblingKey(SiblingStopAudit s)=>(string.IsNullOrEmpty(s.fixture)?"Natural_"+s.seed:s.fixture)+"/"+s.seed+"/"+s.actionIndex+"/"+s.rawStepIndex+"/"+s.actorId+"/"+s.blockerActorId+"/"+s.sourceId;
        public static List<SiblingStopAudit> ValidateSiblingSafety(TurnResult turn,TurtleExpectation[] expected,Action<bool,string> check,LevelData level=null) {
            var found=new List<SiblingStopAudit>();
            for(int raw=0;raw<turn.steps.Count;raw++) {
                var step=turn.steps[raw];var roll=step.turtleRoll;if(roll==null)continue;
                var siblings=step.before.pieces.Where(p=>p.family=="millcart"&&p.id!=roll.actorId).ToArray();
                foreach(var sibling in siblings) {
                    var after=step.after.pieces.SingleOrDefault(p=>p.id==sibling.id);
                    check(after!=null&&after.family==sibling.family&&after.hp==sibling.hp&&after.x==sibling.x&&after.y==sibling.y&&
                        !step.damage.Any(d=>d.id==sibling.id)&&!step.removed.Any(r=>r.piece.id==sibling.id),"A Turtle roll cannot damage, remove or push a different Turtle.");
                    if(sibling.y==roll.row&&(sibling.x-roll.fromX)*roll.direction>0)check((roll.toX-sibling.x)*roll.direction<0,"A Turtle roll cannot cross a surviving sibling.");
                }
                var blocker=siblings.SingleOrDefault(p=>p.y==roll.row&&p.x==roll.toX+roll.direction);if(blocker==null)continue;
                check(expected.Count(e=>e.actorId==roll.actorId&&e.sourceId==roll.sourceId&&e.sourceKind==roll.sourceKind&&e.row==roll.row&&e.direction==roll.direction&&e.fromX==roll.fromX&&e.toX==roll.toX)==1,"Derived sibling stop must bind one exact qualified actor/source activation.");
                var source=turn.steps.Take(raw).SingleOrDefault(s=>s.kind==roll.sourceKind&&(s.kind!="power"||s.powerPlan!=null)&&s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+roll.sourceId));
                check(source!=null,"Derived sibling stop lacks its actual earlier full-contact source.");var provenance=expected.Single(e=>e.actorId==roll.actorId&&e.sourceId==roll.sourceId);ValidateTurtleSourceActor(level,source,source.obstacleContacts.Single(c=>TurtleSourceContactMatches(source,c,provenance)),provenance,check);
                var retained=step.after.pieces.Single(p=>p.id==blocker.id);
                found.Add(new SiblingStopAudit{rawStepIndex=raw,actorId=roll.actorId,blockerActorId=blocker.id,sourceId=roll.sourceId,sourceKind=roll.sourceKind,row=roll.row,direction=roll.direction,fromX=roll.fromX,toX=roll.toX,blockerX=blocker.x,blockerY=blocker.y,beforeHP=blocker.hp,afterHP=retained.hp});
            }
            return found;
        }
        public static int ValidateSiblingNegativeCases(TurnResult turn,TurtleExpectation[] expected,SiblingStopAudit witness,Action<bool,string> check,LevelData level=null) {
            int count=0;
            foreach(bool changeHP in new[]{false,true}) {
                var bad=JsonUtility.FromJson<TurnResult>(JsonUtility.ToJson(turn));var sibling=bad.steps[witness.rawStepIndex].after.pieces.Single(p=>p.id==witness.blockerActorId);
                if(changeHP)sibling.hp--;else sibling.x++;
                bool rejected=false;try{ValidateSiblingSafety(bad,expected,(ok,detail)=>{if(!ok)throw new InvalidOperationException(detail);},level);}catch(InvalidOperationException){rejected=true;}
                check(rejected,"A pushed or damaged sibling passed the generic no-strike validator.");count++;
            }
            return count;
        }
        public static void ValidateEggRaw(TurnResult turn,EggExpectation e,Action<bool,string> check) {
            check(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count&&!e.spawned&&!e.allowEndpoint&&!string.IsNullOrEmpty(e.family)&&e.hpBefore==e.hpAfter,"Qualified unchanged existing-family raw step required; retained endpoints cannot replace its motion proof.");
            var step=turn.steps[e.rawStepIndex];var before=step.before.pieces.SingleOrDefault(p=>p.id==e.id);var after=step.after.pieces.SingleOrDefault(p=>p.id==e.id);
            check(before!=null&&after!=null&&before.family==e.family&&after.family==e.family&&before.hp==e.hpBefore&&after.hp==e.hpAfter&&
                before.x==e.fromX&&before.y==e.fromY&&after.x==e.toX&&after.y==e.toY&&e.toY<e.fromY,"Same original body family/identity/HP/endpoints differ.");
            check(step.motion.Count(m=>m.id==e.id&&!m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY)==1,"Existing egg needs one exact nonspawned native motion.");
        }
        void CheckEggWitnessAction() {
            foreach(var audit in DatedWitnesses().Where(a=>a.fixture==fixtureName&&a.seed==game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex)) {
                Need(audit.rawPassed&&audit.compiledPassed&&audit.seenMoving,"Qualified original egg lacks its actual fractional renderer position: "+audit.expected.id);
                if(audit.gapBirthCoverage)Need(audit.seenUpperEntry&&audit.seenLowerActive&&(audit.seenLowerMoving||audit.seenLowerEndpoint),"A top-born gap body needs moving upper entry and separately labelled dated lower moving/retained-endpoint proof.");
                if(!audit.posePassed){audit.posePassed=true;if(audit.gapBirthCoverage)result.gapBirthsValidated++;else if(audit.motionCoverage)result.motionWitnessesValidated++;else result.eggWitnessesValidated++;}
            }
        }
        IEnumerable<EggWitnessAudit> DatedWitnesses()=>result.eggWitnesses.Concat(result.motionWitnesses).Concat(result.gapBirthWitnesses);
        public static void ValidateGapBirthRaw(LevelData level,TurnResult turn,EggExpectation e,Action<bool,string> check) {
            check(e.spawned&&e.family=="gem"&&RegularTiles402.Contains(e.color)&&e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Qualified top birth needs its explicit gem/color/raw step.");
            var step=turn.steps[e.rawStepIndex];int x=(int)e.fromX,top=level.activeCells.Where(c=>c.x==x).Max(c=>c.y);
            check(e.fromX==e.toX&&e.fromY>=top+1&&level.spawnPoints.Any(c=>c.x==x&&c.y==top)&&level.activeCells.Any(c=>c.x==e.toX&&c.y==e.toY)&&
                Enumerable.Range((int)e.toY,top-(int)e.toY+1).Any(y=>!level.activeCells.Any(c=>c.x==x&&c.y==y)),"Gap birth must come from the highest declared entry and traverse a real internal void.");
            check(!step.before.pieces.Any(p=>p.id==e.id)&&step.after.pieces.Count(p=>p.id==e.id&&p.family==e.family&&p.color==e.color&&p.x==e.toX&&p.y==e.toY)==1&&
                step.motion.Count(m=>m.id==e.id&&m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY)==1,"Top-born gap identity/source/destination differs from its exact native raw witness.");
        }
        public static void ValidateGapEndpointRaw(TurnResult turn,EggExpectation e,Action<bool,string> check) {
            if(!e.allowEndpoint)return;
            check(e.spawned&&e.family=="gem"&&e.endpointPhaseIndex==-1&&e.endpointX==e.toX&&e.endpointY==e.toY,"Only an explicitly qualified new gap gem may use its retained lower endpoint.");
            var final=turn.steps.Last().after.pieces.SingleOrDefault(p=>p.id==e.id);
            check(final!=null&&final.family=="gem"&&final.color==e.color&&final.x==e.endpointX&&final.y==e.endpointY&&
                !turn.steps.Skip(e.rawStepIndex+1).Any(s=>s.motion.Any(m=>m.id==e.id)||s.removed.Any(r=>r.piece.id==e.id)),"Retained endpoint must preserve the same born identity/color without a later motion/removal in this action.");
        }
        public static void ValidateGapEndpointCompiled(IList<BoardStep> queue,EggExpectation e,Action<bool,string> check) {
            if(!e.allowEndpoint)return;
            check(queue.Count>0&&e.spawned&&e.family=="gem"&&e.endpointPhaseIndex==-1,"Gap endpoint requires its explicit same-action idle owner.");
            float total=queue.Sum(s=>s.duration),anchor=total-queue.Last().duration;
            check(Math.Abs(total-e.endpointPhasePrefix)<.0002f&&Math.Abs(anchor-e.endpointClockAnchorPrefix)<.0002f&&
                e.endpointStart>=total+TileFall.LandingSeconds+.02f-.0002f&&Math.Abs(e.endpointEnd-e.endpointStart-.5f)<.0002f,"Gap endpoint idle boundary/final-phase clock anchor/window differs from native.");
            var final=queue.Last().after.pieces.SingleOrDefault(p=>p.id==e.id);
            check(final!=null&&final.family=="gem"&&final.color==e.color&&final.x==e.endpointX&&final.y==e.endpointY,"Prepared final snapshot does not retain the exact original lower gap body.");
        }
        bool RequiredIdleProofPending()=>VaultIdleProofPending()||CabinetIdleProofPending()||GapEndpointIdleProofPending();
        bool GapEndpointIdleProofPending() {
            if(!automating||!game||game.Model==null||game.Busy)return false;
            return result.gapBirthWitnesses.Any(a=>a.fixture==fixtureName&&a.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&a.modelTurn==game.Model.Turn&&a.expected.allowEndpoint&&!a.seenLowerActive&&!a.posePassed);
        }
        void ObserveGapBirthEndpoints() {
            if(!automating||game.Busy||game.VerificationStartupPending||Read<BoardStep>("current")!=null)return;
            foreach(var audit in result.gapBirthWitnesses.Where(a=>a.fixture==fixtureName&&a.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&a.modelTurn==game.Model.Turn&&a.expected.allowEndpoint&&!a.seenLowerActive&&!a.posePassed)) {
                if(float.IsNaN(audit.endpointWaitSince))audit.endpointWaitSince=Time.realtimeSinceStartup;
                Need(Time.realtimeSinceStartup-audit.endpointWaitSince<8,"Required same-action gap endpoint proof timed out before next input/persistence.");
                var e=audit.expected;var clock=cabinetActionClock;
                Need(audit.compiledPassed&&audit.endpointFinalPhaseSeen&&clock!=null&&clock.fixture==fixtureName&&clock.seed==audit.seed&&clock.actionIndex==requestedActionIndex&&clock.turn==game.Model.Turn&&ReferenceEquals(clock.queue,Read<List<BoardStep>>("queue")),"Gap endpoint cannot borrow another action, queue or unobserved final-phase clock.");
                float elapsed=game.VerificationPlaybackAge+e.endpointClockAnchorPrefix;
                Need(Math.Abs(elapsed-(game.VerificationPlaybackClock-clock.baseClock))<.0002f,"Gap endpoint last-phase anchor disagrees with the actual same-action playback clock.");
                Need(elapsed<e.endpointEnd,"The explicit same-action lower endpoint observation window expired.");if(elapsed<e.endpointStart)continue;
                var retained=game.Model.Pieces.Values.SingleOrDefault(p=>p.id==e.id);
                Need(retained!=null&&retained.family=="gem"&&retained.color==e.color&&retained.x==e.endpointX&&retained.y==e.endpointY,"Live settled model lost the exact retained gap birth identity/color.");
                var body=PieceRenderer(e.id,"tile"+e.color);if(!body)continue;
                var actual=BodyCellPosition(body.transform.localPosition);
                Need(Vector2.Distance(actual,new Vector2(e.endpointX,e.endpointY))<.035f&&game.Model.Inside((int)e.endpointX,(int)e.endpointY),"Actual retained gap body is not at its native-qualified lower active endpoint.");
                audit.seenLowerActive=audit.seenLowerEndpoint=true;audit.lowerEndpointFrames++;audit.lowerObservationMode="same_action_dated_idle_endpoint";audit.firstLowerFrame=Time.frameCount;audit.firstLowerElapsed=elapsed;result.gapLowerEndpointValidated++;
            }
        }
        sealed class QualifiedTrack {public BoardStep step;public float start,lead,holdAt,holdFor;}
        static IEnumerable<QualifiedTrack> QualifiedTracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0) {
            yield return new QualifiedTrack{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var track in step.playbackTracks??new List<PlaybackTrack>())
                foreach(var child in QualifiedTracks(track.step,start+BoardPlayback.ClockTime(track.start,lead,holdAt,holdFor),track.leadIn,track.holdAt,track.holdFor))yield return child;
        }
        public static void ValidateTurtleCompiled(IList<BoardStep> queue,TurtleExpectation e,Action<bool,string> check,LevelData level=null) {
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
                    var contacts=step.obstacleContacts.Where(c=>TurtleSourceContactMatches(step,c,e)).ToArray();
                    if(contacts.Length==0)continue;
                    check(contacts.Length==1,"Actor/source has duplicate actual body contacts.");ValidateTurtleSourceActor(level,step,contacts.Single(),e,check);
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
        sealed class EggOwner {public HeartOfTheRain.M46.Motion motion;public QualifiedTrack track;public int phaseIndex;public float phasePrefix;}
        static List<EggCompiledLeg> MotionLegClocks(HeartOfTheRain.M46.Motion motion,QualifiedTrack track,float prefix) {
            var output=new List<EggCompiledLeg>();
            float At(float raw)=>prefix+track.start+BoardPlayback.ClockTime(raw,track.lead,track.holdAt,track.holdFor);
            if(motion.path!=null&&motion.path.Count>0)foreach(var leg in motion.path)
                output.Add(new EggCompiledLeg{fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY,start=At(leg.delay),end=At(leg.delay+leg.seconds)});
            else output.Add(new EggCompiledLeg{fromX=motion.fromX,fromY=motion.fromY,toX=motion.toX,toY=motion.toY,start=At(motion.delay),end=At(motion.delay+motion.seconds)});
            return output;
        }
        static EggOwner ResolveEggOwner(IList<BoardStep> queue,EggExpectation e,Action<bool,string> check) {
            check(e.clockConvention=="whole_turn"&&e.compiledLegs!=null&&e.compiledLegs.Length>0&&e.motionEnd>e.motionStart,"Qualified per-leg whole-turn egg clocks required.");
            var found=new List<EggOwner>();float prefix=0;
            for(int phaseIndex=0;phaseIndex<queue.Count;phaseIndex++) {
                var tracks=QualifiedTracks(queue[phaseIndex]).ToArray();
                var eligible=tracks;
                foreach(var track in eligible)foreach(var motion in track.step.motion.Where(m=>m.id==e.id&&m.spawned==e.spawned)) {
                    var actual=MotionLegClocks(motion,track,prefix);
                    if(e.compiledLegs.All(expected=>actual.Count(a=>a.fromX==expected.fromX&&a.fromY==expected.fromY&&a.toX==expected.toX&&a.toY==expected.toY&&
                        Math.Abs(a.start-expected.start)<.0002f&&Math.Abs(a.end-expected.end)<.0002f)==1))
                        found.Add(new EggOwner{motion=motion,track=track,phaseIndex=phaseIndex,phasePrefix=prefix});
                }
                prefix+=queue[phaseIndex].duration;
            }
            var gravityOwners=found.Where(o=>o.track.step.kind=="gravity").ToList();if(gravityOwners.Count>0)found=gravityOwners;
            check(found.Count==1,"Each raw egg leg needs one exact compiled gravity owner: "+e.rawStepIndex+"/"+e.id);
            var owner=found.Single();
            check(owner.phaseIndex==e.phaseIndex&&Math.Abs(owner.phasePrefix-e.phasePrefix)<.0002f&&Math.Abs(owner.phasePrefix+owner.track.start-e.ownerTrackStart)<.0002f&&
                Math.Abs(owner.track.lead-e.motionLead)<.0002f&&Math.Abs(owner.track.holdAt-e.motionHoldAt)<.0002f&&Math.Abs(owner.track.holdFor-e.motionHoldFor)<.0002f&&Math.Abs(e.compiledLegs.Min(l=>l.start)-e.motionStart)<.0002f&&Math.Abs(e.compiledLegs.Max(l=>l.end)-e.motionEnd)<.0002f,
                "Actual egg owner/phase/leg clocks differ from native qualification.");
            return owner;
        }
        public static void ValidateEggCompiled(IList<BoardStep> queue,EggExpectation e,Action<bool,string> check)=>ResolveEggOwner(queue,e,check);
        void EggClockStepStarted() {
            if(!testingFixture||game.VerificationStartupPending)return;
            foreach(var audit in DatedWitnesses().Where(a=>a.fixture==fixtureName&&a.seed==game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&!a.compiledPassed)) {
                var owner=ResolveEggOwner(Read<List<BoardStep>>("queue"),audit.expected,Need);
                if(audit.gapBirthCoverage)ValidateGapEndpointCompiled(Read<List<BoardStep>>("queue"),audit.expected,Need);
                audit.ownerMotion=owner.motion;audit.ownerLead=owner.track.lead;audit.ownerHoldAt=owner.track.holdAt;audit.ownerHoldFor=owner.track.holdFor;audit.compiledPassed=true;
                if(audit.gapBirthCoverage&&audit.expected.allowEndpoint)audit.endpointFinalPhase=Read<List<BoardStep>>("queue").Last();
            }
            int phaseIndex=Read<int>("queueIndex")-1;
            foreach(var audit in result.gapBirthWitnesses.Where(a=>a.fixture==fixtureName&&a.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&a.expected.allowEndpoint&&a.compiledPassed))
                if(phaseIndex==Read<List<BoardStep>>("queue").Count-1&&ReferenceEquals(Read<BoardStep>("current"),audit.endpointFinalPhase))audit.endpointFinalPhaseSeen=true;
        }
        void TurtleClockStepStarted() {
            if(!testingFixture||game.VerificationStartupPending)return;
            foreach(var e in turtleFixtures.cases.Single(c=>c.name==fixtureName).expectations.Where(e=>e.actionIndex==requestedActionIndex)) {
                if(result.turtleClocks.Any(c=>c.fixture==fixtureName&&c.seed==game.CurrentSeed&&c.actionIndex==e.actionIndex&&c.actorId==e.actorId&&c.sourceId==e.sourceId))continue;
                ValidateTurtleCompiled(Read<List<BoardStep>>("queue"),e,Need,game.Model.Level);
                result.turtleClocks.Add(new TurtleClockAudit{fixture=fixtureName,seed=(int)game.CurrentSeed,actionIndex=e.actionIndex,actorId=e.actorId,sourceId=e.sourceId,
                    rollTrackStart=e.rollTrackStart,sourceTrackStart=e.sourceTrackStart,sourceContactLocalTime=e.sourceContactLocalTime,sourceContactGlobal=e.sourceContactGlobal,passed=true});
            }
        }
        void ChronologyStepStarted(BoardStep step) {
            ItemOwnershipStepStarted();
            PowerItemStepStarted();
            TurtleClockStepStarted();
            EggClockStepStarted();
            VaultStepStarted();
            VaultWindowsStepStarted();
            CabinetStepStarted();
            CornerStepStarted();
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
        public static List<CabinetStageAudit> ValidateCabinetStages(LevelData level,TurnResult turn,Action<bool,string> check) {
            var audits=new List<CabinetStageAudit>();
            for(int raw=0;raw<turn.steps.Count;raw++) {
                var step=turn.steps[raw];var hits=step.damage.Where(d=>d.family=="cabinet").ToArray();
                if(hits.Length==0)continue;
                check(level.cabinetColorVersion==1&&level.cabinetHitLimitPerTurn==0,"Reviewed cabinets need the approved color-selective uncapped rule.");
                check(hits.Select(h=>h.id+"/"+h.activation).Distinct().Count()==hits.Length,"A cabinet may change once per exact activation identity.");
                int releases=0;
                foreach(var hit in hits) {
                    var anchor=step.before.pieces.SingleOrDefault(p=>p.id==hit.id&&p.family=="cabinet"&&p.IsAnchor);
                    check(anchor!=null&&anchor.x==hit.x&&anchor.y==hit.y&&!string.IsNullOrEmpty(hit.activation),"Cabinet strike must bind its real shared anchor/source.");
                    var previous=step.damage.TakeWhile(d=>!ReferenceEquals(d,hit)).LastOrDefault(d=>d.id==hit.id);
                    check(hit.beforeHP==(previous?.afterHP??anchor.hp)&&hit.beforeColor==(previous?.afterColor??anchor.color)&&hit.afterHP==hit.beforeHP-1,"Cabinet stage/mask chain must change exactly once per hit.");
                    var audit=new CabinetStageAudit{rawStepIndex=raw,id=hit.id,x=hit.x,y=hit.y,activation=hit.activation,beforeHP=hit.beforeHP,afterHP=hit.afterHP,beforeMask=hit.beforeColor,afterMask=hit.afterColor,contact=hit.time};
                    if(hit.beforeHP==5)check(hit.afterHP==4&&hit.beforeColor==15&&hit.afterColor==15,"Opening must expose all four lights without collecting one.");
                    else {
                        int cleared=hit.beforeColor&~hit.afterColor;
                        check(BoardModel.CabinetLights431(hit.beforeColor)==hit.beforeHP&&BoardModel.CabinetLights431(hit.afterColor)==hit.afterHP&&BoardModel.CabinetLights431(cleared)==1,"A cabinet light hit must clear one real colored slot.");
                        int slot=cleared==1?0:cleared==2?1:cleared==4?2:3;
                        var collections=step.collections.Where(c=>c.family=="rainlight"&&c.x==hit.x&&c.y==hit.y&&c.color==BoardModel.CabinetColor431(slot)&&Math.Abs(c.launch-(hit.time+.1f))<.0002f&&Math.Abs(c.arrival-(hit.time+.82f))<.0002f).ToArray();
                        check(collections.Length==1&&collections[0].amount==1,"One exact colored-light collection must follow its actual strike clock.");
                        audit.lightColor=collections[0].color;audit.launch=collections[0].launch;audit.arrival=collections[0].arrival;releases++;
                    }
                    if(hit.afterHP==0)check(!step.after.pieces.Any(p=>p.id==hit.id||p.ownerId==hit.id)&&step.removed.Count(r=>r.piece.id==hit.id&&r.piece.family=="cabinet"&&Math.Abs(r.time-hit.time)<.0002f)==1,"Last light must retire all four shared cells exactly once.");
                    audits.Add(audit);
                }
                int before=step.before.goals.FirstOrDefault(g=>g.family=="rainlight")?.count??0,after=step.after.goals.FirstOrDefault(g=>g.family=="rainlight")?.count??0;
                check(before-after==releases&&step.collections.Where(c=>c.family=="rainlight").Sum(c=>c.amount)==releases,"Cabinet openings must not decrement the light goal; collections must decrement it exactly.");
            }
            return audits;
        }
        public static int ValidateRefillBirths(LevelData level,TurnResult turn,Action<bool,string> check,List<SpawnColumnAudit> totals=null) {
            var active=new HashSet<int>(level.activeCells.Select(c=>c.y*level.columns+c.x));
            int births=0;
            foreach(var step in turn.steps)foreach(var spawn in step.motion.Where(m=>m.spawned)) {
                int x=Mathf.RoundToInt(spawn.fromX),toX=Mathf.RoundToInt(spawn.toX),toY=Mathf.RoundToInt(spawn.toY);
                check(Math.Abs(spawn.fromX-x)<.0001f&&Math.Abs(spawn.toX-toX)<.0001f&&Math.Abs(spawn.toY-toY)<.0001f&&
                    x>=0&&x<level.columns&&x==toX,"Refill must enter its exact source column.");
                var rows=level.activeCells.Where(c=>c.x==x).Select(c=>c.y).ToArray();
                check(rows.Length>0,"Refill source column has no active entrance.");int top=rows.Max();
                check(spawn.fromY>=top+1&&Math.Abs(spawn.fromY-Mathf.RoundToInt(spawn.fromY))<.0001f&&
                    level.spawnPoints.Any(c=>c.x==x&&c.y==top),"Refill must originate above its declared highest active column entry.");
                check(toY>=0&&toY<=top&&active.Contains(toY*level.columns+x)&&
                    !active.Contains(Mathf.RoundToInt(spawn.fromY)*level.columns+x)&&
                    !step.before.pieces.Any(p=>p.id==spawn.id||p.x==x&&p.y==spawn.fromY),"Refill needs a new body outside the active/occupied source and an active destination.");
                check(step.after.pieces.Count(p=>p.id==spawn.id&&p.x==toX&&p.y==toY)==1&&
                    step.motion.Count(m=>m.spawned&&m.fromX==spawn.fromX&&m.fromY==spawn.fromY)==1,
                    "Refill destination identity or unique source occupancy differs.");
                bool crossesGap=false;
                for(int y=toY;y<=top;y++) {
                    if(!active.Contains(y*level.columns+x)){crossesGap=true;continue;}
                    check(!step.before.pieces.Any(p=>p.x==x&&p.y==y&&step.after.pieces.Any(a=>a.id==p.id&&a.x==p.x&&a.y==p.y)&&
                        !step.motion.Any(m=>!m.spawned&&m.id==p.id)),"Refill cannot cross a held existing body.");
                }
                if(totals!=null) {
                    var column=totals.SingleOrDefault(c=>c.column==x);
                    if(column==null){column=new SpawnColumnAudit{column=x,topY=top};totals.Add(column);}
                    check(column.topY==top,"Recorded refill column entrance changed.");column.count++;
                    if(crossesGap){column.gapTransits++;if(column.firstGapTransitId==0){column.firstGapTransitId=spawn.id;column.firstGapTransitRawStep=turn.steps.IndexOf(step);}}
                    column.minFromY=Math.Min(column.minFromY,spawn.fromY);column.maxFromY=Math.Max(column.maxFromY,spawn.fromY);
                }
                births++;
            }
            return births;
        }
        void Accepted(TurnResult turn) {
            try {
                if(automating){if(testingFixture)result.fixtureActions++;else result.automationActions++;}else result.manualActions++;
                game.Model.Validate();
                VaultAccepted(turn);
                RecordItemCreationFacts(turn);
                VaultWindowsAccepted(turn);
                CabinetAccepted(turn);
                CornerAccepted(turn);
                if(automating) {
                    string name=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
                    var expected=turtleFixtures.cases.Single(c=>c.name==name).expectations.Where(e=>e.actionIndex==requestedActionIndex).ToArray();
                    foreach(var sibling in ValidateSiblingSafety(turn,expected,Need,game.Model.Level)){sibling.fixture=fixtureName;sibling.seed=(int)game.CurrentSeed;sibling.actionIndex=requestedActionIndex;result.siblingStops.Add(sibling);}
                }
                foreach(var audit in ValidateCabinetStages(game.Model.Level,turn,Need)) {
                    audit.fixture=fixtureName;audit.seed=(int)game.CurrentSeed;audit.actionIndex=requestedActionIndex;result.cabinetStages.Add(audit);
                }
                ValidateRefillBirths(game.Model.Level,turn,Need,result.spawnColumns);
                foreach(var step in turn.steps) {
                    if(automating&&!testingFixture) {
                        foreach(var actor in step.created.Where(p=>p.family=="millcart")) {
                            Need(!result.openingActors.Any(a=>a.seed==game.CurrentSeed&&a.actorId==actor.id),"Deferred Turtle materialized twice.");
                            result.openingActors.Add(new ActorOpening{seed=(int)game.CurrentSeed,actorId=actor.id,x=actor.x,y=actor.y});
                        }
                        result.coinsCollected+=step.collections.Where(c=>c.family=="coin").Sum(c=>c.amount);
                        result.eggsRemoved+=step.removed.Count(r=>r.piece.family=="egg");
                        result.cratesRemoved+=step.removed.Count(r=>r.piece.family=="crate");
                        result.lightsCollected+=step.collections.Count(c=>c.family=="rainlight");
                        result.cabinetsOpened+=step.damage.Count(d=>d.family=="cabinet"&&d.beforeHP==5&&d.afterHP==4);
                        result.cabinetsRemoved+=step.removed.Count(r=>r.piece.family=="cabinet");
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
                    if(fixture.motionCoverageDeclared) {
                        var expected=fixture.motionExpectations.Where(e=>e.actionIndex==requestedActionIndex).ToArray();
                        Need(ExistingFamilyMotions(turn,fixture.motionFamily)==expected.Length,"Declared existing-family motion count differs, including explicit zeros.");
                        foreach(var e in expected){ValidateEggRaw(turn,e,Need);result.motionWitnesses.Add(new EggWitnessAudit{fixture=fixtureName,seed=(int)game.CurrentSeed,expected=e,motionCoverage=true,rawPassed=true});result.motionWitnessesRequired++;}
                    }
                    foreach(var e in fixture.gapBirthExpectations.Where(e=>e.actionIndex==requestedActionIndex)) {
                        ValidateGapBirthRaw(game.Model.Level,turn,e,Need);ValidateGapEndpointRaw(turn,e,Need);result.gapBirthWitnesses.Add(new EggWitnessAudit{fixture=fixtureName,seed=(int)game.CurrentSeed,modelTurn=game.Model.Turn,expected=e,gapBirthCoverage=true,rawPassed=true});result.gapBirthsRequired++;
                    }
                }
                if(testingFixture)foreach(var audit in activeChronology.Where(a=>a.expected.actionIndex==requestedActionIndex)) {
                    ValidateChronologyRaw(turn,audit.expected,Need);audit.rawPassed=true;
                }
                if(testingFixture)foreach(var audit in activePowerItems.Where(a=>a.expected.actionIndex==requestedActionIndex)) {
                    ValidatePowerItemRaw(turn,audit.expected,Need);
                    var creator=turtleFixtures.cases.Single(c=>c.name==fixtureName).expectations.Single(e=>e.actorId==audit.expected.actorId&&e.sourceId==audit.expected.rollSourceId);
                    audit.lifecycle=ValidatePowerItemLifecycleRaw(turn,audit.expected,creator,Need,audit.ownership);
                    audit.acceptedTurn=game.Model.Turn;audit.worldMotion.Clear();foreach(var m in audit.ownership.worldLegs??Array.Empty<ItemWorldMotion>()){audit.worldMotion.Add(new ItemWorldMotionWitness{expected=m,rawPassed=true});result.powerWorldMotionRequired++;}audit.rawPassed=true;
                }
                reportSaveRequested=true;
            }catch(Exception error){Fail(error.ToString());}
        }
        void AuditTurtle(TurnResult turn,BoardStep step) {
            var roll=step.turtleRoll;
            Need(step.kind=="cartTravel"&&roll.direction!=0&&roll.row>=0&&roll.row<game.Model.Level.rows&&roll.rollStart>0&&roll.unrollStart>=roll.rollStart,"Turtle roll metadata invalid.");
            var name=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
            var sourceExpected=turtleFixtures.cases.Single(c=>c.name==name).expectations.Single(e=>e.actionIndex==requestedActionIndex&&e.actorId==roll.actorId&&e.sourceId==roll.sourceId&&e.fromX==roll.fromX&&e.toX==roll.toX);
            var source=turn.steps.TakeWhile(s=>s!=step).SingleOrDefault(s=>s.kind==roll.sourceKind&&s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+roll.sourceId));
            Need(source!=null,"Original source step is missing.");ValidateTurtleSourceActor(game.Model.Level,source,source.obstacleContacts.Single(c=>TurtleSourceContactMatches(source,c,sourceExpected)),sourceExpected,Need);
            bool contact=source!=null&&source.kind==roll.sourceKind;
            Need(contact,"Turtle roll lacks its actual earlier body/adjacent contact: "+roll.sourceId);
            Need(step.before.pieces.Any(p=>p.id==roll.actorId&&p.x==roll.fromX&&p.y==roll.row),"Turtle roll origin differs from its own before snapshot.");
            var audit=new TurtleRollAudit{seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex>=0?requestedActionIndex:game.Model.Turn-1,actorId=roll.actorId,row=roll.row,
                direction=roll.direction,fromX=roll.fromX,toX=roll.toX,sourceKind=roll.sourceKind,sourceId=roll.sourceId,
                fixture=fixtureName,component=testingFixture&&turtleFixtures.cases.Single(c=>c.name==fixtureName).component,
                caseType=testingFixture?turtleFixtures.cases.Single(c=>c.name==fixtureName).caseType:"natural_clear",
                sourceActorScope=sourceExpected.sourceActorScope,sourceActorCreatedIndex=sourceExpected.sourceActorCreatedIndex,sourceVaultRootId=sourceExpected.sourceVaultRootId,sourceVaultRemovalIndex=sourceExpected.sourceVaultRemovalIndex,sourceActorCreationTime=sourceExpected.sourceActorCreationTime,contactVerified=contact,directBodyContact=contact&&roll.sourceKind=="power"&&source.powerPlan!=null};
            if(testingFixture) {
                var expected=turtleFixtures.cases.Single(c=>c.name==fixtureName).expectations.SingleOrDefault(e=>e.actionIndex==audit.actionIndex&&e.actorId==audit.actorId&&e.sourceId==audit.sourceId&&e.fromX==audit.fromX&&e.toX==audit.toX&&!string.IsNullOrEmpty(e.barrierFamily));
                if(expected!=null) {
                    var contacted=step.before.pieces.FirstOrDefault(p=>p.x==expected.barrierX&&p.y==expected.barrierY);
                    var before=contacted==null?null:contacted.IsAnchor?contacted:step.before.pieces.Single(p=>p.id==contacted.ownerId);
                    var after=step.after.pieces.FirstOrDefault(p=>p.id==before?.id);
                    Need(expected.blockerActorId==0||before?.id==expected.blockerActorId&&after!=null&&after.x==before.x&&after.y==before.y&&after.hp==before.hp,"Collision blocker identity/position must remain unchanged by the shell.");
                    audit.barrierX=expected.barrierX;audit.barrierY=expected.barrierY;audit.barrierFamily=before?.family;
                    audit.barrierHpBefore=before?.hp??0;audit.barrierHpAfter=after?.hp??0;
                    audit.barrierContact=before!=null&&step.damage.Any(d=>d.id==before.id);
                    Need(roll.direction>0?roll.toX<expected.barrierX||after==null:roll.toX>expected.barrierX||after==null,"Turtle crossed a surviving barrier.");
                }
            }
            string role="";
            if(!testingFixture&&game.CurrentSeed==(uint)authored.seed)
                role="NaturalActor_"+roll.actorId+"_"+roll.sourceKind;
            else if(sourceExpected.sourceActorScope=="same_match_vault_created")role="BornSafeActor_"+roll.actorId;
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
                if(game.CurrentLevel!=55||game.Model.Pieces.Values.Any(p=>!game.Model.Inside(p.x,p.y))) {
                    result.boundsFaults++;Need(false,"Board or piece escaped Level55 scope/mask.");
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
                CheckTurtlePairClearance();
                ObserveSafeReadout();
                ObserveVaultWindows();
                if(automating) {
                    if(!testingFixture)Need(Stock(),"Automation changed tool stock.");
                    string kind=game.VerificationPlaybackKind;float age=game.VerificationPlaybackAge;
                    lastObservedShell=null;activeBodySources.Clear();ObserveTurtle(Read<BoardStep>("current"),age);
                    ObserveEggFalls();
                    ObserveGapBirthEndpoints();
                    ObserveChronology();
                    ObservePowerItems();
                    ObserveCabinets();
                    ObserveCornerClearance();
                    if(!testingFixture&&kind=="cartExit"&&age>.10f&&age<.32f)QueueShot(runPrefix+"TurtleDelivery.png");
                }
                if(reportSaveRequested&&!game.Busy&&!RequiredIdleProofPending())Save();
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
                renderer.sprite.texture==sprite.texture&&renderer.sprite.rect==sprite.rect&&renderer.sortingOrder==draw.order&&
                Vector3.Distance(renderer.transform.localPosition,point)<.002f) {
                Need(selected==null,"Ambiguous actual renderer for actor "+actorId);selected=renderer;
            }
            return selected;
        }
        SpriteRenderer PoseRenderer(string key,int actorId)=>PieceRenderer(actorId,key);
        Vector2 BodyCellPosition(Vector3 local) {
            var origin=(Vector3)Position.Invoke(game,new object[]{0f,0f});
            var x=(Vector3)Position.Invoke(game,new object[]{1f,0f})-origin;
            var y=(Vector3)Position.Invoke(game,new object[]{0f,1f})-origin;
            float determinant=x.x*y.y-x.y*y.x;Need(Mathf.Abs(determinant)>.000001f,"Actual board cell basis is singular.");
            var delta=local-origin;return new Vector2((delta.x*y.y-delta.y*y.x)/determinant,(x.x*delta.y-x.y*delta.x)/determinant);
        }
        void CheckTurtlePairClearance() {
            var draws=((IEnumerable<DrawSprite>)LiveDrawBuffer.GetValue(Read<BoardPresentation>("presentation"))).Where(d=>d.bank=="body"&&d.pieceId>0&&d.key!=null&&d.key.StartsWith("turtle_",StringComparison.Ordinal)&&d.alpha>.1f).ToArray();
            Need(draws.Select(d=>d.pieceId).Distinct().Count()==draws.Length,"Duplicate live Turtle body identity.");
            var points=new List<Tuple<int,Vector3,Vector2>>();
            foreach(var draw in draws) {
                var renderer=PieceRenderer(draw.pieceId,draw.key);
                Need(renderer!=null,"Visible Turtle draw lacks its unique actual SpriteRenderer: "+draw.pieceId);
                points.Add(Tuple.Create(draw.pieceId,renderer.transform.localPosition,BodyCellPosition(renderer.transform.localPosition)));
            }
            result.turtlePairFrames++;
            for(int i=0;i<points.Count;i++)for(int j=i+1;j<points.Count;j++) {
                var a=points[i];var b=points[j];float clearance=Mathf.Max(Mathf.Abs(a.Item3.x-b.Item3.x),Mathf.Abs(a.Item3.y-b.Item3.y));
                var sample=new TurtlePairSample{fixture=fixtureName,phase=game.VerificationPlaybackKind,seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex,
                    frame=Time.frameCount,phaseIndex=Read<int>("queueIndex")-1,age=game.VerificationPlaybackAge,actorA=a.Item1,actorB=b.Item1,
                    xA=a.Item3.x,yA=a.Item3.y,xB=b.Item3.x,yB=b.Item3.y,localXA=a.Item2.x,localYA=a.Item2.y,localXB=b.Item2.x,localYB=b.Item2.y,axisClearance=clearance};
                result.turtlePairSamples++;
                if(clearance<result.minTurtlePairAxisClearance){result.minTurtlePairAxisClearance=clearance;result.minimumTurtlePair=sample;}
                if(clearance<.60f-.00001f) {
                    result.turtlePairFaults++;result.failedTurtlePair=sample;
                    Need(false,"Distinct actual Turtle bodies overlap: "+a.Item1+" ("+a.Item3.x+","+a.Item3.y+") vs "+b.Item1+" ("+b.Item3.x+","+b.Item3.y+") phase="+sample.phase+" age="+sample.age);
                }
            }
        }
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
            foreach(var audit in DatedWitnesses().Where(a=>a.fixture==fixtureName&&a.seed==game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&!a.posePassed)) {
                var e=audit.expected;if(!audit.compiledPassed||Read<int>("queueIndex")-1!=e.phaseIndex||!ReferenceEquals(Read<BoardStep>("current"),Read<List<BoardStep>>("queue")[e.phaseIndex]))continue;
                float elapsed=game.VerificationPlaybackAge+e.phasePrefix;
                if(elapsed<e.motionStart||elapsed>=e.motionEnd)continue;
                float ownerAge=BoardPlayback.ClockAge(elapsed-e.ownerTrackStart,audit.ownerLead,audit.ownerHoldAt,audit.ownerHoldFor);
                if(!TileFall.Moving(audit.ownerMotion,ownerAge))continue;
                var body=PieceRenderer(e.id,null);if(!body)continue;
                float x,y;TileFall.Position(audit.ownerMotion,ownerAge,out x,out y);
                var expected=(Vector3)Position.Invoke(game,new object[]{x,y});
                Need(Vector3.Distance(body.transform.localPosition,expected)<.03f,"Actual existing-egg renderer differs from its own dated native motion.");
                if(e.family=="millcart")Need(body.sprite.texture==idleTexture&&Mathf.Abs(Mathf.DeltaAngle(body.transform.localEulerAngles.z,0))<1,"A falling Turtle must retain its own upright idle body.");
                if(e.spawned)Need(((IEnumerable<DrawSprite>)LiveDrawBuffer.GetValue(Read<BoardPresentation>("presentation"))).Count(d=>d.pieceId==e.id&&d.bank=="body"&&d.key=="tile"+e.color&&d.alpha>.1f)==1,"Actual top-born gap body must retain its exact original tile color.");
                if(audit.gapBirthCoverage) {
                    var cell=BodyCellPosition(body.transform.localPosition);float top=game.Model.Level.activeCells.Where(c=>c.x==(int)e.fromX).Max(c=>c.y);
                    audit.seenUpperEntry|=cell.y>top+.05f&&cell.y<top+.45f;
                    bool lower=cell.y>e.toY+.02f&&cell.y<Mathf.Min(1.45f,e.toY+.9f)&&game.Model.Inside((int)e.toX,Mathf.RoundToInt(cell.y));
                    if(lower){audit.seenLowerActive=audit.seenLowerMoving=true;audit.lowerMovingFrames++;if(audit.lowerObservationMode.Length==0){audit.lowerObservationMode="moving_in_own_phase";audit.firstLowerFrame=Time.frameCount;audit.firstLowerElapsed=elapsed;result.gapLowerMovingValidated++;}}
                }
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
                if(game&&!game.Busy&&!RequiredIdleProofPending()&&pendingCaptures.Count>0) {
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
            Need(game&&!game.Busy&&!RequiredIdleProofPending(),"Captured pixels may be encoded/persisted only after playback and required same-action idle observations.");
            double encodeStarted=Wall();byte[] png=pending.texture.EncodeToPNG();double encoded=Wall();
            File.WriteAllBytes(At(pending.audit.name),png);double written=Wall();
            var audit=pending.audit;audit.deferredMs=(float)((encodeStarted-pending.readFinished)*1000);
            audit.encodeMs=(float)((encoded-encodeStarted)*1000);audit.writeMs=(float)((written-encoded)*1000);
            audit.blockingMs=audit.readbackMs+audit.encodeMs+audit.writeMs;audit.totalMs=(float)((written-pending.started)*1000);audit.encodedAfterCommand=true;audit.encodedAfterRequiredObservations=true;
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
