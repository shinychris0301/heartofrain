using System;
using System.Collections.Generic;
using System.Linq;
namespace HeartOfTheRain.M46
{
    [Serializable] public class Cell { public int x,y; public Cell(){} public Cell(int x,int y){this.x=x;this.y=y;} }
    [Serializable] public class GemCell:Cell { public int color; }
    [Serializable] public class OpeningPowerCell:Cell { public int kind; }
    [Serializable] public class ObstacleCell:Cell { public int[] lampColors; public string family; public int hp; public int color=-1,safeCoinCount,safeWidth; public bool horizontal,reverse,safeRevealEmeralds; }
    [Serializable] public class Goal { public string family; public int count; }
    [Serializable] public class GrowthRule {
        // Opt-in for new configurations; legacy level JSON leaves this false.
        public bool enabled,safeSegmentBottom; public int undamagedMoves,maxNewClumps;
        // Older authored levels use the long-form names; preserve those files.
        public int afterConsecutiveMovesWithoutMossDamage,maxNewCellsTotal;
        public int Interval=>undamagedMoves>0?undamagedMoves:afterConsecutiveMovesWithoutMossDamage;
        public int Limit=>undamagedMoves>0?maxNewClumps:maxNewCellsTotal;
    }
    [Serializable] public class LevelData {
        public int tilePaletteVersion;
        public int chapterTwoReferenceVersion, chapterThreeReferenceVersion, chapterFourVersion, referenceKnightReserve;
        public int[] referenceKnightReserveByColumn;
        public int[] pumpkinReserveByColumn;
        public Cell[] knightRefillEntrances, leftFacingGuardians;
        public bool GuardianFacesRight(Cell guardian) => guardianRayDirection452 == 1 &&
            !(leftFacingGuardians?.Any(cell => cell.x == guardian.x && cell.y == guardian.y) ?? false);
        public bool IsChapterThree => chapterThreeReferenceVersion == 1 && globalLevel >= 101 && globalLevel <= 150 && id == $"C03_L{globalLevel:D3}";
        public bool IsChapterFour => chapterFourVersion == 1 && globalLevel >= 151 && globalLevel <= 200 && id == $"C04_L{globalLevel:D3}";
        public int chapterFiveVersion, chapterSixVersion, chapterSevenVersion, chapterEightVersion;
        public DiamondKeyCell[] diamondKeys;
        public Cell[] concealedGuardianCells;
        public bool IsChapterSeven => chapterSevenVersion == 1 && chapterTwoReferenceVersion == 1 &&
            globalLevel >= 301 && globalLevel <= 350 && id == $"C07_L{globalLevel:D3}";
        public bool IsChapterEight => chapterEightVersion == 1 && chapterTwoReferenceVersion == 1 &&
            globalLevel >= 351 && globalLevel <= 400 && id == $"C08_L{globalLevel:D3}";
        public int chapterNineVersion, chapterTenVersion;
        public Cell[] snowCells, snowmanCells;
        public BlueprintDefinition[] blueprints;
        public bool IsChapterNine => chapterNineVersion == 1 && chapterTwoReferenceVersion == 1 &&
            globalLevel >= 401 && globalLevel <= 450 && id == $"C09_L{globalLevel:D3}";
        public bool IsChapterTen => chapterTenVersion == 1 && chapterTwoReferenceVersion == 1 &&
            globalLevel >= 451 && globalLevel <= 500 && id == $"C10_L{globalLevel:D3}";
        public bool IsRewardRound => globalLevel == 500 && IsChapterTen;
        public bool UsesChapterNineObstacles => IsChapterNine || IsChapterTen;
        public bool UsesChapterEightObstacles => IsChapterEight || UsesChapterNineObstacles;
        public bool UsesChapterSevenObstacles => IsChapterSeven || UsesChapterEightObstacles;
        public bool UsesChapterSixObstacles => IsChapterSix || UsesChapterSevenObstacles;
        public int[] mummyReserveByColumn, guardianReserveByColumn;
        public Cell[] concealedMummyCells;
        public bool IsChapterSix => chapterSixVersion == 1 && chapterTwoReferenceVersion == 1 &&
            globalLevel >= 251 && globalLevel <= 300 && id == $"C06_L{globalLevel:D3}";
        public BloomBed[] bloomBeds;
        public bool IsChapterFive => chapterFiveVersion == 1 && globalLevel >= 201 && globalLevel <= 250 && id == $"C05_L{globalLevel:D3}";
        public int chapterFourReferenceVersion;
        public FrostWallDefinition[] frostWalls;
        public Cell[] openingVacancies, concealedKnightCells;
        internal bool EntireSoilBoard => UsesChapterFiveReferenceRules && soilMode && coveredFloorCells?.Length == 0;
        public bool IsChapterFiveReference => IsChapterFive && chapterTwoReferenceVersion == 1;
        public bool UsesChapterFiveReferenceRules => IsChapterFiveReference || UsesChapterSixObstacles;
        public bool UsesChapterFiveObstacles => IsChapterFive || UsesChapterSixObstacles;
        public bool UsesChapterFourObstacles => IsChapterFour || UsesChapterFiveReferenceRules;
        public bool UsesChapterFourReferenceRules => chapterFourReferenceVersion == 1 || UsesChapterFiveReferenceRules;
        public bool UsesChapterThreeObstacles => IsChapterThree || UsesChapterFourObstacles;
        public bool topFedGapTransit;
        public bool UsesTopFedGapPresentation => (globalLevel == 138 || globalLevel == 146) && IsChapterThree ||
            UsesChapterFourObstacles && topFedGapTransit;
        public bool UsesReferenceCampaign => IsChapterTwo || UsesChapterThreeObstacles;
        public ReferenceVaultDefinition[] additionalReferenceVaults;
        internal IEnumerable<ReferenceVaultDefinition> AllReferenceVaults()
        {
            if (referenceVault != null) yield return referenceVault;
            foreach (var vault in additionalReferenceVaults ?? Array.Empty<ReferenceVaultDefinition>())
                if (vault != null) yield return vault;
        }
        public ReferenceVaultDefinition VaultAt(int x,int y) =>
            referenceVault!=null && referenceVault.x==x && referenceVault.y==y ? referenceVault :
            additionalReferenceVaults?.FirstOrDefault(v=>v!=null && v.x==x && v.y==y);
        public int cameraBindingVersion;
        // Levels 71–73 used timed discharge before the flag was serialized.
        public bool timedSyrupDischarge;
        public bool UsesTimedSyrupDischarge => timedSyrupDischarge || globalLevel >= 71 && globalLevel <= 73;
        // Uses the approved flower-to-grass artwork for two-hit garden beds.
        public bool flowerGrassBeds;
        internal LevelData CopyForPalette()=>(LevelData)MemberwiseClone();
        public string id,name,introductionTitle,introductionInstruction; public int columns,rows,globalLevel,movesProposal,tileSeed;
        public bool IsChapterTwo => globalLevel >= 51 && globalLevel <= 100 && id == $"C02_L{globalLevel:D3}";
        public string difficulty;
        public int[] retryOpeningSeeds;
        public string retryOpeningStyle;
        public Cell[] retryPinnedTiles;
        public Cell[] activeCells,spawnPoints,deliveryExits,coveredFloorCells,safeRevealGhostCells,petalCells,spikeTrapCells; public GemCell[] initialTiles; public OpeningPowerCell[] initialPowerUps;
        public Cell[] concealedPumpkinCells;
        public ReferenceVaultDefinition referenceVault;
        public int referenceEggReserve;
        // Soil is a fixed underlay. Unlike spreading floor, a match or power
        // contact clears the touched cell without requiring a covered source.
        public bool soilMode,soilStartsBare;public int soilClearVersion443;
        // Versioned floor transport. Missing in retained attempt definitions:
        // keep their original source-only propagation until the attempt ends.
        public int floorTransportVersion;
        // Level 13: two visible sleeve stages protect the full green bar.
        // Zero preserves the exact rules of historical saved definitions.
        public int emeraldSleeveLayers;public int emeraldBarVersion444;
        public bool FloorRevealedByEmerald=>globalLevel==48&&emeraldSleeveLayers==1;
        public bool FloorRevealedBySafe=>globalLevel==50&&floorTransportVersion==3;
        // Opt-in for reviewed Level37 obstacle visuals; retained definitions omit it.
        public int emeraldVisualVersion449;
        public int emeraldBankVersion451;
        // Level 15 uses Sun then Water Drop locks; zero retains older attempts.
        public int safeLockVersion,safeRevealContactVersion;
        public int safeDoorVisual469;
        public int crateMatchContactVersion;
        // Opt-in for boards where a crate holds its cell until destroyed.
        // Legacy levels keep the existing falling-crate behavior.
        public bool anchoredCrates;
        public bool millCartCrateSweep,millCartEggSweep;
        // Reference courses react to a match below the cart and sweep the full
        // row. Retained definitions keep their original five-cell course.
        public int millCartSweepVersion;
        // Versioned Turtle contacts. Older attempt definitions retain their cart rules.
        public int turtleRollVersion;
        internal int AuthoredTurtleCount => globalLevel switch
        {
            51 or 88 or 90 or 98 => 1,
            55 or 60 or 64 or 76 or 94 => 2,
            52 or 53 or 78 => 3,
            54 or 59 or 67 => 4,
            _ => UsesChapterThreeObstacles ? obstacles.Count(o => o.family == "millcart") + StoredTurtles : 0
        };
        internal int StoredTurtles => IsChapterTen ? AllReferenceVaults().Sum(v => v.payload?.Count(p => p.family=="millcart") ?? 0) : 0;
        public bool UsesTurtleRoll => turtleRollVersion == 1 && AuthoredTurtleCount > 0;
        public bool MillCartSweepCourse=>millCartCrateSweep||millCartEggSweep;
        public Cell[] millCartOpeningSwap;
        // Reference-confirmed falling egg behavior is opt-in. Saved older
        // definitions omit this field and retain their stationary egg rules.
        public bool fallingEggs;
        // Reference-confirmed leftward laser hazard. Old definitions keep their
        // original blocker-only behavior until individually qualified.
        public bool laserPowerBarriers;public bool guidedLaserOpening442;public int guardianSealVersion442;public int guardianRayDirection452;
        // Level 17 opens with a free, fixed-row Ram before board moves begin.
        public bool freeOpeningRam; public int freeOpeningRamRow;public bool guidedOpeningRam;
        // Level 22 opens with a free, fixed-column Axe before board moves begin.
        public bool freeOpeningAxe; public int freeOpeningAxeColumn;public bool guidedOpeningAxe;
        public bool freeOpeningAtlas;
        public bool freeOpeningHammer;public int freeOpeningHammerX,freeOpeningHammerY;
        // Authored boards with fixed banks may refill a sealed segment from
        // immediately behind its ceiling obstacle after a piece is removed.
        public bool refillBelowFixedObstacles;
        // Level 27: top-fed zigzag lanes between Spirit Boxes; grass covers
        // the transit path rather than creating an internal tile source.
        public int spiritRefillVersion;
        // Level43: eggs and tiles travel behind fixed grass beds, with top-edge births only.
        public int eggBedTransportVersion455;
        // Optional pacing for cabinet-heavy boards; zero preserves legacy behavior.
        public int cabinetHitLimitPerTurn,cabinetColorVersion;
        // Zero retains the original six-spirit pacing. Level 33's observed
        // first action releases ten spirits, so its authored limit is higher.
        // Levels 16 and 17 have reviewed chains exceeding six; -1 removes that local cap.
        public int ghostReleaseLimitPerTurn;
        public ObstacleCell[] obstacles; public Goal[] goals; public int[] activeColors; public GrowthRule mossRegrowth;
    }
    [Serializable] public class Piece:Cell {
        public int id,color=-1,hp,power=-1,ownerId,safeCoinCount,safeWidth,coverHP,lastTrellisHit; public string family; public bool horizontal,reverse,safeRevealEmeralds;
        public bool occupied;
        public bool CameraBound => family == "power" && ownerId > 0;
        public bool CameraTargeted => family == "power" && ownerId < 0;
        public int CameraBindingOwnerId => family == "power" && ownerId != int.MinValue ? Math.Abs(ownerId) : 0;
        public int FootprintOwnerId => family == "power" ? 0 : ownerId;
        public bool IsAnchor {get{return FootprintOwnerId==0||FootprintOwnerId==id;}}
        public Piece Copy(){return (Piece)MemberwiseClone();}
        public bool Movable { get {return family=="gem"||family=="power"||family=="crate"||family=="pail";} }
        public bool FallsIn(LevelData level) {return (Movable||family=="coin"&&level?.IsRewardRound==true||family=="volt"||family=="egg"&&level!=null&&level.fallingEggs||family=="pumpkin"&&level!=null&&level.chapterTwoReferenceVersion==1||family=="millcart"&&level!=null&&level.UsesReferenceCampaign||family=="ironseal"&&level!=null&&level.referenceKnightReserve>0||family=="watchlantern"&&level!=null&&level.UsesChapterFourObstacles||family=="riverfish"&&level!=null&&level.UsesChapterFiveObstacles||family=="mummy"&&level!=null&&level.UsesChapterSixObstacles||family=="crownlion"&&level!=null&&level.UsesChapterSevenObstacles)&&!(family=="crate"&&level!=null&&level.anchoredCrates);}
        public bool IsMatchPiece => family=="gem" || family=="volt";
        public bool Swappable {get{return IsMatchPiece||family=="power"&&!CameraBound;}}
    }
    [Serializable] public class BoardSnapshot { public Piece[] pieces; public Goal[] goals; public Cell[] coveredFloorCells,petalCells,spikeTrapCells,diamondKeyCells; public int moves,turn; public string status; public Cell[] snowCells,snowmanCells; public BlueprintPin[] blueprintPins; }
    [Serializable] public class Damage:Cell { public int id,beforeHP,afterHP,beforeCoverHP,afterCoverHP,beforeColor,afterColor; public string family,activation; public float time; }
    [Serializable] public class Removed { public Piece piece; public float time; public string cause; }
    [Serializable] public class LaserInterception {public int powerId,laserId;public float x,y,time;}
    [Serializable] public class FallLeg { public float fromX,fromY,toX,toY,delay,seconds,distance; }
    [Serializable] public class Motion { public int id; public float fromX,fromY,toX,toY,delay,seconds,landing,spawnTop; public bool spawned,clipSpawn; public List<FallLeg> path; }
    [Serializable] public class Contact:Cell { public float time; public string activation; public bool adjacentColorClear; public int color=-1; }
    [Serializable] public class FloorCover:Cell {public float time;}
    [Serializable] public class GoalCollection:Cell {public string family;public int amount=1,color=-1;public float launch,arrival,offsetX,offsetY;}
    [Serializable] public sealed class TurtleRollActivation {
        public int actorId,row,direction,fromX,toX;
        public string sourceKind,sourceId;
        public float rollStart,unrollStart;
    }
    [Serializable] public sealed class TurtlePowerContact:Cell {
        public int actorId,itemId,power;
        public string rollSourceId,powerActivationId;
        public float time;
        public bool alreadyQueued;
    }
    [Serializable] public class BoardStep {
        public string kind,label; public float duration,triggerTime;public int triggerOriginId; public BoardSnapshot before,after; public ReviewPlan powerPlan; public BoosterPlan booster;
        // Trace identity only. Populated from the existing Level51 activation ID.
        public string powerActivationId;
        public Piece powerSourceSnapshot;
        public TurtlePowerContact turtlePowerTrigger;
        public List<TurtlePowerContact> turtlePowerContacts=new List<TurtlePowerContact>();
        [NonSerialized] public List<PlaybackTrack> playbackTracks;
        [NonSerialized] internal Dictionary<string,Dictionary<int,int>> obstacleSurfaces;
        public List<Damage> damage=new List<Damage>(); public List<Removed> removed=new List<Removed>();
        public List<Motion> motion=new List<Motion>(); public List<Piece> created=new List<Piece>();
        public List<GoalCollection> collections=new List<GoalCollection>();
        public List<ChapterEmission> emissions;
        public List<LaserInterception> laserInterceptions=new List<LaserInterception>();
        public List<FloorCover> floorChanges=new List<FloorCover>();
        public List<PetalChange> petalChanges;
        public List<WinterChange> winterChanges;
        public List<Contact> obstacleContacts=new List<Contact>();
        public TurtleRollActivation turtleRoll;
    }
    [Serializable] public class TurnResult { public bool accepted; public string reason; public List<BoardStep> steps=new List<BoardStep>(); }
    public class Activation {
        public int kind,originId,partnerId=-1,color=-1,triggerOriginId; public bool vertical,playerTriggered; public float triggerTime;
        public Piece consumedSource;public ReviewPlan consumedPlan;public LiveBoardInput consumedInput;public TurtlePowerContact turtleContact;
    }
    public sealed partial class BoardModel {
        public readonly LevelData Level;
        public readonly Dictionary<int,Piece> Pieces=new Dictionary<int,Piece>();
        public readonly HashSet<int> Active=new HashSet<int>(),Spawns=new HashSet<int>(),Exits=new HashSet<int>();
        public readonly HashSet<int> CoveredFloor=new HashSet<int>();
        public readonly Dictionary<string,int> Goals=new Dictionary<string,int>();
        public int Moves {get;private set;} public int Turn {get;private set;} public string Status {get;private set;}="Playing";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Explicitly enabled bounded counters only; no event log or saved data.
        // Timings are inclusive and therefore must not be summed as total work.
        [Serializable] public struct ModelWork {
            public int snapshotCalls,copiedPieces,validationCalls,footprintCalls,matchCalls,gravityCalls,verticalCalls,activationCalls,planningCalls,legalQueryCalls;
            public double snapshotMs,validationMs,footprintMs,matchMs,gravityMs,verticalMs,activationMs,planningMs,legalQueryMs;
        }
        enum WorkStage {Snapshot,Validation,Footprint,Match,Gravity,Vertical,Activation,Planning,LegalQuery}
        struct WorkTicks {
            public ModelWork count;
            public long snapshot,validation,footprint,match,gravity,vertical,activation,planning,legal;
        }
        [NonSerialized] public bool VerificationMeasureWork;
        [NonSerialized] public bool VerificationUseLegacySnapshot;
        WorkTicks verificationWork;
        public void VerificationResetWork(){verificationWork=default(WorkTicks);}
        public ModelWork VerificationGetWork(){var value=verificationWork.count;double ms=1000.0/System.Diagnostics.Stopwatch.Frequency;value.snapshotMs=verificationWork.snapshot*ms;value.validationMs=verificationWork.validation*ms;value.footprintMs=verificationWork.footprint*ms;value.matchMs=verificationWork.match*ms;value.gravityMs=verificationWork.gravity*ms;value.verticalMs=verificationWork.vertical*ms;value.activationMs=verificationWork.activation*ms;value.planningMs=verificationWork.planning*ms;value.legalQueryMs=verificationWork.legal*ms;return value;}
        long WorkStart()=>VerificationMeasureWork?System.Diagnostics.Stopwatch.GetTimestamp():0;
        void WorkDone(WorkStage stage,long start){if(start==0)return;long elapsed=System.Diagnostics.Stopwatch.GetTimestamp()-start;switch(stage){case WorkStage.Snapshot:verificationWork.snapshot+=elapsed;verificationWork.count.snapshotCalls++;verificationWork.count.copiedPieces+=Pieces.Count;break;case WorkStage.Validation:verificationWork.validation+=elapsed;verificationWork.count.validationCalls++;break;case WorkStage.Footprint:verificationWork.footprint+=elapsed;verificationWork.count.footprintCalls++;break;case WorkStage.Match:verificationWork.match+=elapsed;verificationWork.count.matchCalls++;break;case WorkStage.Gravity:verificationWork.gravity+=elapsed;verificationWork.count.gravityCalls++;break;case WorkStage.Vertical:verificationWork.vertical+=elapsed;verificationWork.count.verticalCalls++;break;case WorkStage.Activation:verificationWork.activation+=elapsed;verificationWork.count.activationCalls++;break;case WorkStage.Planning:verificationWork.planning+=elapsed;verificationWork.count.planningCalls++;break;case WorkStage.LegalQuery:verificationWork.legal+=elapsed;verificationWork.count.legalQueryCalls++;break;}}
        // Verification only: end the attempt with the terminal status a failed
        // reshuffle or the resolution guard would set, without replaying one.
        public void VerificationForceStatus(string status){
            if(status!="Out of moves"&&status!="No legal moves"&&status!="Resolution limit"&&status!="Engine fault")throw new ArgumentException("Unsupported terminal status: "+status);
            if(Status!="Playing")throw new InvalidOperationException("The board has already ended.");
            Status=status;
        }
#endif
        public string FaultDetail {get;private set;}
        // An exception thrown by a player command is an engine fault, not a
        // player outcome: the board ends like the resolution guard does, so the
        // flow releases the attempt without charge and reopens the pre-level.
        public void RecordFault(string detail){if(Status!="Playing")return;Status="Engine fault";FaultDetail=detail;}
        // Playback can fail after the command has already exhausted moves or
        // legal swaps. Release that attempt as a fault; preserve a model win
        // so durable win settlement and reward recovery retain their outcome.
        public void RecordPresentationFault(string detail){if(Status=="Won"||Status=="Engine fault")return;Status="Engine fault";FaultDetail=detail;}
        public int QuietMoves {get;private set;} public int GrowthUsed {get;private set;}
        uint random; int nextId=1,activationSerial,powerOrigin,seekerBirthCount,ghostsReleasedThisTurn,cabinetHitsThisTurn; bool openingAtlasUsed,usingOpeningAtlas;
        bool mossHit,openingRamUsed,usingOpeningRam,openingAxeUsed,usingOpeningAxe,openingHammerUsed,usingOpeningHammer;float powerStart;
        public bool LaserOpeningPending442=>Level.guidedLaserOpening442&&Turn<2;
        public bool IsLaserOpeningSwap442(int ax,int ay,int bx,int by){int y=Turn==0?5:0,x=Turn==0?2:3;return ay==y&&by==y&&(ax==x&&bx==x+1||ax==x+1&&bx==x);}
        public bool LaserOpeningProtected442(int x,int y)=>Level.guidedLaserOpening442&&(x==3&&y<=6||x==2&&y==5||y==0&&x>=1&&x<=4);
        public bool MillCartOpeningPending=>Level.MillCartSweepCourse&&Turn==0&&Level.millCartOpeningSwap?.Length==2;
        bool IsMillCartOpeningSwap(int ax,int ay,int bx,int by)
        {
            var first=Level.millCartOpeningSwap[0];
            var second=Level.millCartOpeningSwap[1];
            return first.x==ax&&first.y==ay&&second.x==bx&&second.y==by||
                first.x==bx&&first.y==by&&second.x==ax&&second.y==ay;
        }
        public bool OpeningAtlasPending=>Level.freeOpeningAtlas&&!openingAtlasUsed;
        public bool OpeningHammerPending=>Level.freeOpeningHammer&&!openingHammerUsed;
        public bool OpeningRamPending=>Level.freeOpeningRam&&!openingRamUsed;
        public bool GuidedOpeningRamPending=>OpeningRamPending&&Level.guidedOpeningRam;
        public bool OpeningAxePending=>Level.freeOpeningAxe&&!openingAxeUsed;
        public bool GuidedOpeningAxePending=>OpeningAxePending&&Level.guidedOpeningAxe;
        readonly HashSet<string> acceptedDamage=new HashSet<string>();
        // A mixed gem/power swap first earns its match reward. That newborn
        // must survive the source and any existing powers chained by its wave.
        // This reservation ends before gravity and later cascade resolution.
        readonly HashSet<int> protectedSwapBirths=new HashSet<int>();
        // Coins revealed by a Safe cannot be collected by the same wave that
        // opened it. The next accepted command clears this transient guard.
        readonly HashSet<int> protectedSafeCoins=new HashSet<int>();
        // A tile moved off covered floor can carry that floor into the match
        // created by the swap. The floor itself stays at its original cell.
        readonly HashSet<int> floorCarriers=new HashSet<int>();
        readonly Queue<Activation> pending=new Queue<Activation>(); readonly HashSet<int> queued=new HashSet<int>();
        struct SnapshotGoal {public string family;public int count;}
        static readonly Comparer<string> GoalSnapshotOrder=Comparer<string>.Default;
        Piece[] snapshotPieces=new Piece[128],snapshotMerge=new Piece[128];
        readonly Dictionary<int,int> snapshotRanks=new Dictionary<int,int>();
        int[] snapshotRankVisits=new int[128];int snapshotGeneration;bool snapshotRanksReusable;
        readonly HashSet<int> validationIds=new HashSet<int>();
        readonly Dictionary<string,int> validationCounts=new Dictionary<string,int>();
        SnapshotGoal[] snapshotGoals=new SnapshotGoal[16];
        static readonly Cell[] D={new Cell(-1,0),new Cell(1,0),new Cell(0,-1),new Cell(0,1)};
        public BoardModel(LevelData level,uint seed=0){
            if(level==null||level.columns<3||level.rows<3)throw new ArgumentException("Invalid level");
            if(level.tilePaletteVersion<0||level.tilePaletteVersion>1)throw new ArgumentException("Unsupported tile palette");
            if(level.chapterThreeReferenceVersion!=0 && (!level.IsChapterThree || level.chapterTwoReferenceVersion!=1)) throw new ArgumentException("Invalid Chapter 3 definition");
            if(level.chapterFourVersion!=0 && (!level.IsChapterFour || level.chapterTwoReferenceVersion!=1)) throw new ArgumentException("Invalid Chapter 4 definition");
            if(level.chapterTenVersion!=0 && !level.IsChapterTen) throw new ArgumentException("Invalid Chapter 10 definition");
            if(level.chapterNineVersion!=0 && !level.IsChapterNine) throw new ArgumentException("Invalid Chapter 9 definition");
            if(level.chapterEightVersion!=0 && (level.chapterEightVersion!=1 || !level.UsesChapterEightObstacles)) throw new ArgumentException("Invalid Chapter 8 definition");
            if(level.chapterSevenVersion!=0 && !level.IsChapterSeven) throw new ArgumentException("Invalid Chapter 7 definition");
            if(level.chapterSixVersion!=0 && !level.IsChapterSix) throw new ArgumentException("Invalid Chapter 6 definition");
            if(level.chapterFiveVersion!=0 && !level.IsChapterFive) throw new ArgumentException("Invalid Chapter 5 definition");
            if(level.chapterFourReferenceVersion!=0 && (level.chapterFourReferenceVersion!=1 || !level.IsChapterFour))
                throw new ArgumentException("Invalid Chapter 4 reference version");
            if(level.chapterTwoReferenceVersion!=0&&(level.chapterTwoReferenceVersion!=1||!level.UsesReferenceCampaign))
                throw new ArgumentException("Unsupported Chapter 2 reference version");
            if(level.cameraBindingVersion!=0&&(level.cameraBindingVersion!=1||level.chapterTwoReferenceVersion!=1||
                level.obstacles?.Any(piece=>piece.family=="camera")!=true && !(level.UsesChapterSixObstacles && level.AllReferenceVaults().Any(v=>v.payload?.Any(p=>p.family=="camera")==true))))
                throw new ArgumentException("Camera binding requires a reference board with a Camera");
            if(level.MillCartSweepCourse&&(!level.UsesReferenceCampaign||level.chapterTwoReferenceVersion==0&&
                (level.millCartCrateSweep&&level.globalLevel!=51||level.millCartEggSweep&&level.globalLevel!=52)||
                !level.obstacles.Any(o=>o.family=="millcart")&&!(level.chapterTwoReferenceVersion==1&&
                    level.referenceVault?.payload?.Any(o=>o.family=="millcart")==true)))
                throw new ArgumentException("The reinforced Mill Cart requires its authored course");
            if(level.millCartSweepVersion!=0&&(level.millCartSweepVersion!=1||!level.MillCartSweepCourse))
                throw new ArgumentException("Unsupported Mill Cart sweep version");
            if(level.turtleRollVersion!=0&&(!level.UsesTurtleRoll||level.chapterTwoReferenceVersion!=1||!level.UsesReferenceCampaign||
                (level.globalLevel==55?level.obstacles.Any(o=>o.family=="millcart")||level.referenceVault?.payload?.Count(o=>o.family=="millcart")!=2:level.obstacles.Count(o=>o.family=="millcart")+level.StoredTurtles!=level.AuthoredTurtleCount)))
                throw new ArgumentException("Turtle rolling requires a reviewed course with its authored live or deferred actor count");
            var cartLesson=level.millCartOpeningSwap;
            if(cartLesson!=null&&cartLesson.Length>0&&(!level.MillCartSweepCourse||cartLesson.Length!=2||cartLesson.Any(cell=>cell==null)))
                throw new ArgumentException("A Mill Cart lesson requires two opening cells");
            if(level.emeraldBankVersion451!=0&&(level.emeraldBankVersion451!=1||level.globalLevel!=39||level.columns!=9||level.rows!=10||level.activeCells.Length!=84||level.emeraldSleeveLayers!=2||level.obstacles.Count(o=>o.family=="ghostbox")!=30||level.obstacles.Count(o=>o.family=="emerald"&&!o.horizontal&&o.hp==4&&o.y==0)!=9||level.obstacles.Count(o=>o.family=="emerald"&&o.horizontal&&o.hp==3&&o.y==5)!=2||level.obstacles.Count(o=>o.family=="emerald"&&o.horizontal&&o.hp==4&&o.y==4)!=2||level.obstacles.Where(o=>o.family=="emerald").Any(o=>o.color!=3)))throw new ArgumentException("Unsupported mixed pillar bank");
            bool reviewedLevel46 = level.globalLevel == 46 && level.columns == 9 && level.rows == 10 &&
                level.activeCells.Length == 90 && level.obstacles.Length == 11 &&
                level.obstacles.Count(o => o.family == "emerald" && !o.horizontal && !o.reverse &&
                    o.hp == 10 && o.y == 0 && (o.x == 2 || o.x == 5)) == 2 &&
                level.obstacles.Count(o => o.family == "cabinet" && o.hp == 5) == 9 &&
                level.initialPowerUps.Length == 0 && !level.refillBelowFixedObstacles;
            if(reviewedLevel46 && level.emeraldVisualVersion449 == 1 && level.cabinetColorVersion != 1)
                throw new ArgumentException("Level 46 requires color-selective cabinets");
            if(!(reviewedLevel46 && level.emeraldVisualVersion449 == 1) && level.emeraldVisualVersion449!=0&&(level.emeraldVisualVersion449!=1||level.globalLevel!=37||level.columns!=9||level.rows!=11||level.activeCells.Length!=99||level.obstacles.Count(o=>o.family=="emerald"&&!o.horizontal&&!o.reverse&&o.hp==5&&o.y==3)!=5||level.obstacles.Count(o=>o.family=="violet"&&o.hp==1)!=48||level.obstacles.Count(o=>o.family=="crate"&&o.hp==2)!=15))throw new ArgumentException("Unsupported Level37 obstacle review");
            bool level47Soil = level.globalLevel == 47 && level.columns == 9 && level.rows == 10 &&
                level.soilMode && level.soilClearVersion443 == 1;
            bool reviewedLevel47 = level.globalLevel == 47 && level.columns == 9 && level.rows == 11 &&
                level.activeCells.Length == 93 && level.initialPowerUps.Length == 0 &&
                level.anchoredCrates && !level.refillBelowFixedObstacles &&
                level.obstacles.Length == 76 &&
                level.obstacles.Count(o => o.family == "crate" && o.hp == 2) == 32 &&
                level.obstacles.Count(o => o.family == "ghostbox" && o.hp == 1) == 44;
            if(level.floorTransportVersion<0||level.floorTransportVersion>3||
                level.floorTransportVersion==3&&level.globalLevel!=38&&level.globalLevel!=45&&level.globalLevel!=49&&!reviewedLevel47&&!level.FloorRevealedByEmerald&&!level.FloorRevealedBySafe&&!level.UsesReferenceCampaign||
                level.floorTransportVersion>0&&level.soilMode)throw new ArgumentException("Unsupported floor transport rules");
            if(level.eggBedTransportVersion455!=0&&(level.eggBedTransportVersion455!=1||level.globalLevel!=43||level.columns!=9||level.rows!=11||level.activeCells.Length!=99||!level.fallingEggs||level.refillBelowFixedObstacles||level.initialPowerUps.Length!=0||level.obstacles.Length!=72||level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)!=36||level.obstacles.Count(o=>o.family=="violet"&&o.hp==1)!=36))throw new ArgumentException("Unsupported Level43 covered-bed transport");
            if(level.spiritRefillVersion!=0&&(level.spiritRefillVersion!=1||level.globalLevel!=27||level.columns!=9||level.rows!=11||level.refillBelowFixedObstacles||!level.obstacles.Any(o=>o.family=="ghostbox")||level.obstacles.Any(o=>o.family!="ghostbox"&&o.family!="violet")))throw new ArgumentException("Unsupported Spirit Box refill rules");
            if(level.crateMatchContactVersion!=0&&(level.crateMatchContactVersion!=1||level.globalLevel!=15||!level.anchoredCrates))throw new ArgumentException("Unsupported crate match contacts");
            if(level.safeLockVersion!=0&&!(level.safeLockVersion==1&&level.globalLevel==15&&level.obstacles.Any(o=>o.family=="safe"&&o.safeWidth==7&&o.safeRevealEmeralds&&o.safeCoinCount==20&&o.hp==20&&o.color==4)||level.safeLockVersion==2&&level.globalLevel==25&&level.obstacles.Any(o=>o.family=="safe"&&o.safeWidth==4&&o.safeCoinCount==8&&o.hp==12&&o.color==5)))throw new ArgumentException("Unsupported vault lock setup");
            if(level.safeRevealContactVersion!=0&&(level.safeRevealContactVersion!=1||level.globalLevel!=20||!level.obstacles.Any(o=>o.family=="safe"&&o.safeWidth==9)))throw new ArgumentException("Unsupported opening-turn coin contact rules");
            bool finaleSafeCabinet = level.FloorRevealedBySafe &&
                level.obstacles.Count(o => o.family == "safe" && o.safeWidth == 4 && o.safeCoinCount == 12) == 1 &&
                !level.obstacles.Any(o => o.family == "cabinet") &&
                level.goals.Any(g => g.family == "rainlight" && g.count == 4);
            bool chapterTwoCabinets = level.UsesReferenceCampaign && level.obstacles.Any(o => o.family == "cabinet") &&
                level.obstacles.Where(o => o.family == "cabinet").All(o => o.hp == 5);
            if(!((reviewedLevel46 || finaleSafeCabinet || chapterTwoCabinets) && level.cabinetColorVersion == 1 && level.cabinetHitLimitPerTurn == 0) &&
               level.cabinetColorVersion!=0&&(level.cabinetColorVersion!=1||(level.globalLevel!=21&&level.globalLevel!=22&&level.globalLevel!=23&&level.globalLevel!=24&&level.globalLevel!=25&&level.globalLevel!=29&&level.globalLevel!=30&&level.globalLevel!=34&&level.globalLevel!=36&&level.globalLevel!=38&&level.globalLevel!=44)||level.cabinetHitLimitPerTurn!=0||level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)!=(level.globalLevel==38?5:level.globalLevel==36?10:level.globalLevel==29?16:level.globalLevel==30?4:level.globalLevel==25?0:level.globalLevel==24?8:level.globalLevel==23||level.globalLevel==34||level.globalLevel==44?6:4)||level.globalLevel==25&&level.safeLockVersion!=2))throw new ArgumentException("Unsupported color-selective cabinet rules");
            if(level.emeraldBarVersion444!=0&&(level.emeraldBarVersion444!=1||level.globalLevel!=32||!level.soilMode||!level.soilStartsBare||level.columns!=9||level.rows!=9||level.emeraldSleeveLayers!=1||level.obstacles.Length!=2||!level.obstacles.All(o=>o.family=="emerald"&&o.horizontal&&o.hp==9&&o.color==3)||!level.obstacles.Any(o=>o.x==8&&o.y==5&&o.reverse)||!level.obstacles.Any(o=>o.x==0&&o.y==4&&!o.reverse)))throw new ArgumentException("Unsupported covered soil bars");
            if(level.FloorRevealedByEmerald && (level.floorTransportVersion!=3 ||
               !level.goals.Any(g=>g.family=="emerald"&&g.count==1) ||
               level.obstacles.Count(o=>o.family=="emerald"&&o.reverse&&!o.horizontal&&o.color==3&&o.hp==level.rows&&o.y==level.rows-1)!=1))
                throw new ArgumentException("Level 48 requires one top-anchored cased Emerald and timed floor transport");
            if(!(level.chapterTwoReferenceVersion==1&&level.emeraldSleeveLayers==2&&level.obstacles.Any(o=>o.family=="emerald"&&o.color==3))&&!level.FloorRevealedByEmerald&&level.emeraldSleeveLayers!=0&&level.emeraldBarVersion444==0&&level.emeraldBankVersion451==0&&(level.emeraldSleeveLayers!=2||!(level.globalLevel==13&&level.obstacles.Count(o=>o.family=="emerald"&&o.horizontal&&o.reverse&&o.color==3&&o.hp==8)==4||level.globalLevel==14&&level.obstacles.Count(o=>o.family=="emerald"&&!o.horizontal&&o.color==3&&o.hp==11)==2&&level.obstacles.Any(o=>o.family=="emerald"&&o.x==0&&o.y==10&&o.reverse)&&level.obstacles.Any(o=>o.family=="emerald"&&o.x==4&&o.y==0&&!o.reverse)||level.globalLevel==19&&level.obstacles.Count(o=>o.family=="emerald"&&!o.horizontal&&!o.reverse&&o.color==6&&o.hp==7&&o.y==0&&o.x%2==0)==5)))throw new ArgumentException("Unsupported emerald sleeve setup");
            if(level.tilePaletteVersion==1)level=RegularTiles402.Upgrade(level);
            bool referenceGuardian=level.chapterTwoReferenceVersion==1&&level.guardianSealVersion442==1&&
                level.laserPowerBarriers&&(level.guardianRayDirection452==0||level.guardianRayDirection452==1)&&
                (level.obstacles.Any(obstacle=>obstacle.family=="laser") ||
                    level.IsChapterTen && level.AllReferenceVaults().Any(v=>v.payload?.Any(p=>p.family=="laser")==true))&&
                level.obstacles.Where(obstacle=>obstacle.family=="laser").All(obstacle=>obstacle.hp==(level.IsRewardRound?1:3));
            if(level.freeOpeningHammer&&(level.globalLevel!=12||level.freeOpeningRam||level.freeOpeningAxe||level.freeOpeningHammerX!=4||level.freeOpeningHammerY!=9||!level.obstacles.Any(o=>o.family=="crate"&&o.hp==1&&o.x==4&&o.y==9)))throw new ArgumentException("Invalid opening Hammer target");
            if(level.freeOpeningRam&&(level.freeOpeningRamRow<0||level.freeOpeningRamRow>=level.rows))throw new ArgumentException("Invalid opening Ram row");
            if(!referenceGuardian&&(level.guardianRayDirection452!=0&&(level.guardianRayDirection452!=1||level.globalLevel!=40||level.guardianSealVersion442!=1||!level.laserPowerBarriers||!level.anchoredCrates||level.refillBelowFixedObstacles||level.soilClearVersion443!=1||level.columns!=9||level.rows!=10||level.activeCells.Length!=84||level.initialPowerUps.Length!=0||level.obstacles.Length!=30||level.obstacles.Count(o=>o.family=="crate"&&o.hp==2)!=28||level.obstacles.Count(o=>o.family=="laser"&&o.hp==3&&o.x==0&&(o.y==3||o.y==6))!=2))&&!(level.globalLevel==45&&level.guardianRayDirection452==1&&level.guardianSealVersion442==1&&level.laserPowerBarriers&&level.fallingEggs&&level.floorTransportVersion==3&&!level.refillBelowFixedObstacles&&level.rows==11&&(level.columns==9&&level.activeCells.Length==85||level.columns==8&&level.activeCells.Length==83)&&level.initialPowerUps.Length==0&&level.obstacles.Length==65&&level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&level.obstacles.Count(o=>o.family=="laser"&&o.hp==3&&o.x==0&&(o.y==2||o.y==5))==2))throw new ArgumentException("Unsupported rightward Guardian definition");
            if(!referenceGuardian&&(level.guardianSealVersion442!=0&&(level.guardianSealVersion442!=1||!(level.globalLevel==40&&level.guardianRayDirection452==1||level.globalLevel==30&&level.guidedLaserOpening442||level.globalLevel==35&&level.columns==9&&level.rows==10&&level.activeCells.Length==84&&level.initialPowerUps.Length==0&&level.laserPowerBarriers&&level.obstacles.Count(o=>o.family=="violet"&&o.hp==2)==50&&level.obstacles.Count(o=>o.family=="laser"&&o.hp==3)==2&&level.obstacles.Length==52)))&&!(level.globalLevel==45&&level.guardianRayDirection452==1&&level.guardianSealVersion442==1&&level.laserPowerBarriers&&level.fallingEggs&&level.floorTransportVersion==3&&!level.refillBelowFixedObstacles&&level.rows==11&&(level.columns==9&&level.activeCells.Length==85||level.columns==8&&level.activeCells.Length==83)&&level.initialPowerUps.Length==0&&level.obstacles.Length==65&&level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63&&level.obstacles.Count(o=>o.family=="laser"&&o.hp==3&&o.x==0&&(o.y==2||o.y==5))==2))throw new ArgumentException("Unsupported Guardian Seal definition");
            if(level.guidedLaserOpening442&&(level.globalLevel!=30||level.columns!=9||level.rows!=10||!level.laserPowerBarriers||level.cabinetColorVersion!=1||level.initialPowerUps.Length!=0))throw new ArgumentException("Unsupported guided laser opening");
            if(level.freeOpeningAtlas&&(level.globalLevel!=29||level.cabinetColorVersion!=1||level.freeOpeningRam||level.freeOpeningAxe||level.freeOpeningHammer||level.initialPowerUps.Length!=0))throw new ArgumentException("Unsupported free Atlas tutorial");
            if(level.guidedOpeningRam&&(!level.freeOpeningRam||level.globalLevel!=17||level.freeOpeningRamRow!=7))throw new ArgumentException("Unsupported guided Ram opening");
            if(level.freeOpeningAxe&&(level.freeOpeningAxeColumn<0||level.freeOpeningAxeColumn>=level.columns||level.freeOpeningRam))throw new ArgumentException("Invalid opening Axe column");
            if(level.guidedOpeningAxe&&(!level.freeOpeningAxe||level.globalLevel!=22||level.freeOpeningAxeColumn!=4))throw new ArgumentException("Unsupported guided Axe opening");
            if(level.cabinetHitLimitPerTurn<0||level.cabinetHitLimitPerTurn>4||
                level.cabinetHitLimitPerTurn>0&&!level.obstacles.Any(o=>o.family=="cabinet"))
                throw new ArgumentException("Invalid cabinet hit limit");
            Level=level; random=seed==0?(uint)Math.Max(1,level.tileSeed):seed; Moves=level.movesProposal;
            foreach(var c in level.activeCells){if(c.x<0||c.y<0||c.x>=level.columns||c.y>=level.rows||!Active.Add(Key(c.x,c.y)))throw new ArgumentException("Invalid active cells");}
            foreach(var c in level.coveredFloorCells??Array.Empty<Cell>()){
                if(c==null||!Inside(c.x,c.y)||!CoveredFloor.Add(Key(c.x,c.y)))throw new ArgumentException("Invalid covered floor cell");
            }
            foreach(var c in level.spawnPoints??new Cell[0])Spawns.Add(Key(c.x,c.y));
            foreach(var c in level.deliveryExits??new Cell[0])Exits.Add(Key(c.x,c.y));
            foreach(var g in level.goals)Goals.Add(g.family,g.count);
            if(Goals.ContainsKey("floor")!=(HasSoilOrCoveredFloor||ReferenceSourceFloorPending)||
                (Goals.ContainsKey("floor")&&Goals["floor"]!=Active.Count-CoveredFloor.Count))
                throw new ArgumentException("Covered floor goal does not match active cells");
            ValidateCisternOpening();
            ValidateConcealedPumpkins();
            InitializeMummies();
            InitializeDiamondKeys();
            if(level.soilClearVersion443!=0&&!level47Soil&&!(level.chapterTwoReferenceVersion==1&&level.soilMode&&level.soilClearVersion443==1)&&(level.soilClearVersion443!=1||(level.globalLevel!=31&&level.globalLevel!=32&&level.globalLevel!=33&&level.globalLevel!=34&&level.globalLevel!=39&&level.globalLevel!=40)||!level.soilMode||level.columns!=9||level.rows!=(level.globalLevel==33||level.globalLevel==34||level.globalLevel==39||level.globalLevel==40?10:9)||level.globalLevel==31&&level.obstacles.Length!=0||level.globalLevel==32&&level.emeraldBarVersion444!=1||level.globalLevel==33&&(!level.obstacles.All(o=>o.family=="ghostbox")||level.obstacles.Length!=45||level.ghostReleaseLimitPerTurn!=-1||level.refillBelowFixedObstacles)||level.globalLevel==34&&(level.cabinetColorVersion!=1||!level.anchoredCrates||level.obstacles.Count(o=>o.family=="crate"&&o.hp==1)!=24||level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)!=6||level.obstacles.Length!=30||level.refillBelowFixedObstacles)))throw new ArgumentException("Unsupported timed Soil definition");
            if(level.soilMode&&(!Goals.ContainsKey("floor")||Goals["floor"]<1))
                throw new ArgumentException("Soil requires an uncleared floor objective");
            if(level.soilStartsBare&&(!level.soilMode||level.chapterTwoReferenceVersion!=1&&level.globalLevel!=32))
                throw new ArgumentException("Bare Soil is only authored for Level 32");
            if(level.ghostReleaseLimitPerTurn!=0&&!(level.chapterTwoReferenceVersion==1&&level.ghostReleaseLimitPerTurn==-1)&&
               !(level.globalLevel==33&&level.ghostReleaseLimitPerTurn==10)&&
               !((level.globalLevel==16||level.globalLevel==17||level.globalLevel==18||level.globalLevel==19||level.globalLevel==24||level.globalLevel==27||level.globalLevel==36||level.globalLevel==39&&level.emeraldBankVersion451==1||level.globalLevel==33&&level.soilClearVersion443==1||reviewedLevel47||level47Soil)&&level.ghostReleaseLimitPerTurn==-1))
                throw new ArgumentException("Unsupported authored spirit release limit");
            foreach(var g in level.initialTiles)Add(new Piece{x=g.x,y=g.y,color=g.color,family="gem"});
            if(level.IsRewardRound || Goals.ContainsKey(RewardCoin)) ValidateRewardOpening();
            else if((level.initialPowerUps?.Length??0)>6)throw new ArgumentException("Too many authored opening Rockets");
            foreach(var power in level.initialPowerUps??Array.Empty<OpeningPowerCell>()){
                bool eventSeeker=(level.globalLevel>=28&&level.globalLevel<=34)&&power!=null&&(power.kind==11||power.kind==16);
                bool level33Tnt=level.globalLevel==33&&power!=null&&power.kind==7;
                bool level35To39Bomb=(level.globalLevel>=35&&level.globalLevel<=39)&&power!=null&&power.kind==21;
                bool level40Orb=level.globalLevel==40&&power!=null&&power.kind==7;
                bool level42OrbTnt=level.globalLevel==42&&power!=null&&(power.kind==7||power.kind==21);
                bool level44SeekerBomb=level.globalLevel==44&&power!=null&&(power.kind==11||power.kind==16||power.kind==21);
                bool level45Seeker=level.globalLevel==45&&power!=null&&(power.kind==11||power.kind==16);
                bool level46Seeker=level.globalLevel==46&&power!=null&&(power.kind==11||power.kind==16);
                bool level47Seeker=level.globalLevel==47&&power!=null&&(power.kind==11||power.kind==16);
                bool level50Finale=level.globalLevel==50&&power!=null&&(power.kind==7||power.kind==11||power.kind==16||power.kind==21);
                bool chapterFivePower=level.UsesChapterFiveReferenceRules&&power!=null&&(power.kind==7||power.kind==11||power.kind==16);
                bool referenceBomb=level.chapterTwoReferenceVersion==1&&power!=null&&power.kind==21;
                if(power==null||(power.kind!=4&&power.kind!=5&&!eventSeeker&&!level33Tnt&&!level35To39Bomb&&!level40Orb&&!level42OrbTnt&&!level44SeekerBomb&&!level45Seeker&&!level46Seeker&&!level47Seeker&&!level50Finale&&!referenceBomb&&!chapterFivePower))throw new ArgumentException("Only authored Rockets or level-specific opening powers are supported");
                Add(new Piece{x=power.x,y=power.y,family="power",power=power.kind});
            }
            InitializeCoops();
            foreach(var o in level.obstacles)AddObstacle(o);
            InitializeChapterFourFloor();
            InitializeSpikeTraps(level.spikeTrapCells);
            InitializeBloomBeds();
            InitializeFrostWalls();
            InitializeObstacleLayers();
            InitializeConcealedGuardians();
            InitializeKnightReserve();
            InitializeReferenceEggReserve();
            InitializeWinterObstacles();
            if(level.mossRegrowth!=null&&level.mossRegrowth.enabled&&(level.mossRegrowth.Interval<1||level.mossRegrowth.Limit<0))throw new ArgumentException("Invalid moss regrowth rule");
            Validate();
            if(Level.tilePaletteVersion==1)RepairTilePalette402();
            ApplyChapterTwoRetryOpening(seed);
            if(MillCartOpeningPending&&(cartLesson.Any(cell=>At(cell.x,cell.y)?.family!="gem")||LegalSwaps().Count!=1))
                throw new ArgumentException("The Mill Cart lesson must show a legal ordinary swap");
        }
        public int Key(int x,int y){return y*Level.columns+x;}
        public bool Inside(int x,int y){return x>=0&&y>=0&&x<Level.columns&&y<Level.rows&&Active.Contains(Key(x,y));}
        public Piece At(int x,int y){Piece p;return Inside(x,y)&&Pieces.TryGetValue(Key(x,y),out p)?p:null;}
        bool CanFall(Piece p){return p!=null&&p.FallsIn(Level)&&!UnderBlueprint(p)&&
            // A queued source owns its launch cell until it fires. Ordinary
            // carriers and newly earned powers retain their normal gravity.
            p.id!=chargingOrbId && !(TurtleRollEnabled&&p.family=="power"&&queued.Contains(p.id));}
        void Add(Piece p){if(!Inside(p.x,p.y)||At(p.x,p.y)!=null)throw new InvalidOperationException("Occupied or inactive cell");if(p.id==0)p.id=nextId++;Pieces.Add(Key(p.x,p.y),p);}
        int Rand(int max){random^=random<<13;random^=random>>17;random^=random<<5;return (int)(random%(uint)max);}
        int NewColor(){var c=Level.activeColors;return c!=null&&c.Length>0?c[Rand(c.Length)]:Rand(6);}
        public BoardSnapshot Snapshot(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long work=WorkStart();
#endif
            BoardSnapshot snapshot;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationUseLegacySnapshot)snapshot=LegacySnapshot();else
#endif
            snapshot=SnapshotFromScratch();
            // The chapter's target strip follows the surveyed order, including
            // levels with both patterned Eggs and Golden Eggs.
            if (Level.chapterTenVersion==1)
                for (int i=0; i<snapshot.goals.Length; i++)
                {
                    string family=Level.goals[i].family;
                    snapshot.goals[i].family=family;
                    snapshot.goals[i].count=Goals[family];
                }
            if (remainingDiamondKeys != null) snapshot.diamondKeyCells = DiamondKeySnapshot();
            if (Level.UsesChapterNineObstacles) CaptureWinter(snapshot);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Snapshot,work);
            VerificationSnapshot79Observer?.Invoke(snapshot);
#endif
            return snapshot;
        }
        BoardSnapshot SnapshotFromScratch(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(CoveredFloor.Count==0&&VerificationUseCheckpoint77Model78)return SnapshotFromCheckpoint77Model78();
            if(CoveredFloor.Count==0&&VerificationUseCheckpoint78Snapshot79)return SnapshotFromControl78Snapshot79();
#endif
            // Stable merges compare IDs directly, avoiding comparer callbacks
            // and larger sort-entry swaps. Scratch never owns returned bodies.
            int count=Pieces.Count;if(snapshotPieces.Length<count){int capacity=Math.Max(count,snapshotPieces.Length*2);snapshotPieces=new Piece[capacity];snapshotMerge=new Piece[capacity];snapshotRankVisits=new int[capacity];}
            if(snapshotRankVisits.Length<count)snapshotRankVisits=new int[snapshotPieces.Length];
            int generation=unchecked(++snapshotGeneration);if(generation==0){Array.Clear(snapshotRankVisits,0,snapshotRankVisits.Length);generation=++snapshotGeneration;}
            // Public callers can replace, remove/reinsert or change IDs. Scan
            // every live identity before reusing ordering; duplicate IDs fall
            // back to the original stable sort instead of aliasing a slot.
            // A duplicate-ID snapshot has fewer map entries than bodies. Its
            // ranks can contain holes after a later shrink, so never reuse it.
            bool ordered=snapshotRanksReusable&&snapshotRanks.Count==count;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool rankCandidate=ordered;
#endif
            if(ordered)foreach(var piece in Pieces.Values){int rank;if(!snapshotRanks.TryGetValue(piece.id,out rank)||snapshotRankVisits[rank]==generation){ordered=false;break;}snapshotRankVisits[rank]=generation;snapshotPieces[rank]=piece;}
            int index=0;if(!ordered)foreach(var piece in Pieces.Values)snapshotPieces[index++]=piece;
            var source=snapshotPieces;var target=snapshotMerge;
            for(int width=1;!ordered&&width<count;width*=2){
                for(int start=0;start<count;start+=width*2){
                    int middle=Math.Min(start+width,count),end=Math.Min(start+width*2,count),left=start,right=middle,write=start;
                    while(left<middle&&right<end){if(source[left].id<=source[right].id)target[write++]=source[left++];else target[write++]=source[right++];}
                    while(left<middle)target[write++]=source[left++];while(right<end)target[write++]=source[right++];
                }
                var swap=source;source=target;target=swap;
            }
            if(!ordered){snapshotRanks.Clear();for(int i=0;i<count;i++)snapshotRanks[source[i].id]=i;snapshotRanksReusable=snapshotRanks.Count==count;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            VerificationRecordSnapshot79(count,ordered,snapshotRanksReusable,rankCandidate);
#endif
            var pieces=count==0?Array.Empty<Piece>():new Piece[count];for(int i=0;i<count;i++)pieces[i]=source[i].Copy();
            // Do not retain removed live bodies after the snapshot completes.
            Array.Clear(snapshotPieces,0,count);Array.Clear(snapshotMerge,0,count);
            count=Goals.Count;if(snapshotGoals.Length<count)snapshotGoals=new SnapshotGoal[Math.Max(count,snapshotGoals.Length*2)];index=0;
            foreach(var goal in Goals){int at=index++;while(at>0&&GoalSnapshotOrder.Compare(snapshotGoals[at-1].family,goal.Key)>0){snapshotGoals[at]=snapshotGoals[at-1];at--;}snapshotGoals[at]=new SnapshotGoal{family=goal.Key,count=goal.Value};}
            var goals=count==0?Array.Empty<Goal>():new Goal[count];for(int i=0;i<count;i++){var goal=snapshotGoals[i];goals[i]=new Goal{family=goal.family,count=goal.count};}Array.Clear(snapshotGoals,0,count);
            return new BoardSnapshot{pieces=pieces,goals=goals,coveredFloorCells=CoveredFloorSnapshot(),petalCells=PetalSnapshot(),spikeTrapCells=FlatTrapSnapshot(),moves=Moves,turn=Turn,status=Status};
        }
        Cell[] CoveredFloorSnapshot()=>CoveredFloor.Count==0?null:CoveredFloor.OrderBy(k=>k).Select(k=>new Cell(k%Level.columns,k/Level.columns)).ToArray();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Exact checkpoint74 control for matched native measurements only.
        BoardSnapshot LegacySnapshot()=>new BoardSnapshot{pieces=Pieces.Values.OrderBy(p=>p.id).Select(p=>p.Copy()).ToArray(),goals=Goals.OrderBy(p=>p.Key).Select(p=>new Goal{family=p.Key,count=p.Value}).ToArray(),coveredFloorCells=CoveredFloorSnapshot(),petalCells=PetalSnapshot(),spikeTrapCells=FlatTrapSnapshot(),moves=Moves,turn=Turn,status=Status};
#endif
        BoardStep Start(string kind,float duration,string label){return new BoardStep{kind=kind,duration=duration,label=label,before=Snapshot()};}
        void Finish(BoardStep s,TurnResult result){if(Level.UsesChapterEightObstacles && s.removed.Count>0)DischargeStormBells(s);if(Level.UsesChapterThreeObstacles && s.damage.Count>0)FinishChapterThreeContacts(s);if(coveredSheets!=null)UnrollBlueprints(s);if(remainingDiamondKeys?.Count>0)ReleaseUncoveredKeys(s);s.obstacleSurfaces=null;Validate();s.after=Snapshot();result.steps.Add(s);}
        void GoalDelta(string f,int delta){if(Goals.ContainsKey(f))Goals[f]+=delta;}
        bool FloorSpreadAvailable=>(!Level.FloorRevealedByEmerald||Goals["emerald"]==0)&&
            (!Level.FloorRevealedBySafe||!Pieces.Values.Any(p=>p.family=="safe"));
        bool HasSoilOrCoveredFloor => CoveredFloor.Count>0 || Level.EntireSoilBoard;
        internal bool CanClearSoilWithPower => Level.soilMode&&HasSoilOrCoveredFloor&&FloorSpreadAvailable;
        void CoverFloor(IEnumerable<int> keys,BoardStep step=null,float time=0,string activation=null){
            if(!Goals.ContainsKey("floor")||!FloorSpreadAvailable)return;
            foreach(int key in keys){
                if(!Active.Contains(key)||UnderBlueprint(key))continue;
                // Intact obstacles protect the soil underneath.
                Piece body;
                if(Level.soilMode&&(CoverAtStart(step,activation,key)!=0||Pieces.TryGetValue(key,out body)&&ShieldsLowerLayer(body)))continue;
                if(CoveredFloor.Add(key)){GoalDelta("floor",-1);if(step!=null){float visible=time;if(Level.soilClearVersion443==1&&(Level.globalLevel==33||Level.globalLevel==34||Level.globalLevel==47))foreach(var retired in step.removed){if((Level.globalLevel==33||Level.globalLevel==47)&&retired.cause=="ghost_release"&&Key(retired.piece.x,retired.piece.y)==key)visible=Math.Max(visible,retired.time);else if(Level.globalLevel==34&&retired.cause=="obstacle"&&retired.piece.family=="cabinet"&&key%Level.columns>=retired.piece.x&&key%Level.columns<=retired.piece.x+1&&key/Level.columns>=retired.piece.y&&key/Level.columns<=retired.piece.y+1)visible=Math.Max(visible,retired.time+.8f);}if(Level.guardianRayDirection452==1)foreach(var retired in step.removed.Where(p=>p.piece.family=="crate"&&p.cause=="obstacle"&&Key(p.piece.x,p.piece.y)==key))visible=Math.Max(visible,retired.time+.24f);if(Level.emeraldBankVersion451==1)foreach(var damage in step.damage.Where(d=>d.family=="emerald"&&d.beforeCoverHP==0&&d.afterHP<d.beforeHP)){bool h=damage.y>=4;int direction=h&&damage.x==8?-1:1;for(int n=damage.afterHP;n<damage.beforeHP;n++)if(Key(damage.x+(h?direction*n:0),damage.y+(h?0:n))==key)visible=Math.Max(visible,damage.time+(damage.afterHP==0?.36f:.20f));}step.floorChanges.Add(new FloorCover{x=key%Level.columns,y=key/Level.columns,time=visible});}}
            }
        }
        public void Validate(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(CoveredFloor.Count==0&&VerificationUseCheckpoint77Model78){ValidateCheckpoint77Model78();return;}
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long work=WorkStart();
#endif
            var ids=validationIds;var counts=validationCounts;ids.Clear();counts.Clear();
            foreach(var kv in Pieces){var p=kv.Value;if(!Inside(p.x,p.y)||kv.Key!=Key(p.x,p.y)||!ids.Add(p.id))throw new InvalidOperationException("Occupancy invariant failed");
                if(p.family=="gem"&&(p.color<0||p.color>5||Level.tilePaletteVersion==1&&!RegularTiles402.Contains(p.color)))throw new InvalidOperationException("Invalid gem color");
                if(p.family=="mummy") ValidateMummy(p);
                if(p.family=="stormbell") ValidateStormBell(p);
                if(p.family=="crownlion" || p.family=="diamondcase") ValidateChapterSevenPiece(p);
                if(p.family=="cistern"&&(!Level.UsesReferenceCampaign||p.hp>2||p.ownerId!=0))throw new InvalidOperationException("Invalid Rainwater Cistern state");
                if(p.family=="ironseal"&&(!Level.UsesReferenceCampaign||p.hp>2||p.ownerId!=0))throw new InvalidOperationException("Invalid Iron Seal state");
                if(p.family=="millcart"&&(!Level.UsesReferenceCampaign||p.hp!=1||p.ownerId!=0))throw new InvalidOperationException("Invalid Mill Cart state");
                if(p.family=="pumpkin"&&(Level.chapterTwoReferenceVersion!=1||p.hp>2||p.ownerId!=0))throw new InvalidOperationException("Invalid Pumpkin state");
                if(p.family=="swordrack"&&(Level.chapterTwoReferenceVersion!=1||p.hp>11||p.ownerId==0))throw new InvalidOperationException("Invalid Sword Rack state");
                if(p.family=="syrupbottle"&&(Level.chapterTwoReferenceVersion!=1||p.hp>3||p.ownerId==0))throw new InvalidOperationException("Invalid Syrup Bottle state");
                if(p.family=="camera"&&(Level.chapterTwoReferenceVersion!=1||p.hp>4||p.ownerId==0))throw new InvalidOperationException("Invalid Camera state");
                if(ReservoirFamily(p.family)) ValidateReservoirPiece(p);
                if(p.family=="bloom" || p.family=="spiketrap" || p.family=="bloomsoil") ValidateGardenObstacle(p);
                if(p.family!="gem"&&p.family!="power"){if(p.family!="pail"&&p.hp<1)throw new InvalidOperationException("Invalid obstacle HP");if(p.IsAnchor){string family=GoalFamily(p);if(!counts.ContainsKey(family))counts[family]=0;counts[family]+=GoalUnits(p);if(p.family=="safe"&&p.safeRevealEmeralds){if(!counts.ContainsKey("emerald"))counts["emerald"]=0;counts["emerald"]+=3;}}}}
            AddDeferredMummyCounts(counts);
            if(Level.UsesChapterNineObstacles)ValidateWinter(counts);
            if(Level.UsesChapterSevenObstacles) ValidateChapterSevenCounts(counts);
            if(Level.concealedPumpkinCells!=null){
                int deferred=Level.concealedPumpkinCells.Count(cell=>At(cell.x,cell.y)?.family=="violet");
                if(deferred>0){int current;counts.TryGetValue("pumpkin",out current);counts["pumpkin"]=current+deferred;}
            }
            if(Level.UsesChapterThreeObstacles)ValidateChapterThree(counts);
            if(Level.UsesChapterFourObstacles){ValidateChapterFour(counts);CountFrostPayload(counts);}
            if (flatTraps.Count > 0) { counts.TryGetValue("spiketrap",out int raised); counts["spiketrap"]=raised+flatTraps.Count; }
            AddDeferredReferenceVaultGoalCounts(counts);
            AddReferenceEggReserveGoalCounts(counts);
            // Sealed four-column Safes reserve their hidden cabinet bulbs until
            // the last color phase opens: eight in Level 25, four in Level 50.
            if(Pieces.Values.Any(p=>p.family=="safe"&&p.IsAnchor&&p.safeWidth==4)){
                int lights;counts.TryGetValue("rainlight",out lights);counts["rainlight"]=lights+(Level.globalLevel==50?4:8);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long footprint=WorkStart();
#endif
            ValidateFootprints();
            ValidateReferenceVaultState();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Footprint,footprint);
#endif
            if(Goals.ContainsKey("floor")!=(HasSoilOrCoveredFloor||ReferenceSourceFloorPending))throw new InvalidOperationException("Covered floor goal mismatch");
            foreach(int key in CoveredFloor)if(!Active.Contains(key))throw new InvalidOperationException("Covered floor outside board");
            foreach(var g in Goals){
                if(g.Key=="goldenegg"){ValidateCoops(g.Value);continue;}
                if(g.Key==RewardCoin){
                    if(!Level.IsRewardRound || g.Value<0 || g.Value>=nextId)
                        throw new InvalidOperationException("Invalid reward balance");
                    continue;
                }
                if(g.Key=="ghost"){
                    var authored=Level.goals.FirstOrDefault(q=>q.family=="ghost");
                    int boxes=Pieces.Values.Count(q=>q.family=="ghostbox");
                    int deferred=Pieces.Values.Any(q=>q.family=="safe"&&q.IsAnchor&&q.safeWidth==9)?Level.safeRevealGhostCells?.Length??0:0;
                    int stored = Level.IsChapterTen ? VaultGhostBoxes(false) : 0;
                    if (stored > 0) deferred += VaultGhostBoxes(true);
                    if(authored==null||authored.count<1||g.Value<0||g.Value>authored.count||
                       (g.Value==0)!=(boxes+deferred==0)||
                       boxes>stored+Level.obstacles.Count(q=>q.family=="ghostbox")+(Level.safeRevealGhostCells?.Length??0))
                        throw new InvalidOperationException("Ghost collection and box state mismatch");
                    continue;
                }
                if(Level.UsesChapterThreeObstacles && (g.Key=="volt"||g.Key=="lockergem")) { ValidateSourceGoal(g); continue; }
                int n;if(g.Key=="floor")n=Active.Count-CoveredFloor.Count;else counts.TryGetValue(g.Key,out n);
                if(g.Value<0||g.Value!=n)throw new InvalidOperationException("Goal count mismatch: "+g.Key);
            }
            if(Moves<0)throw new InvalidOperationException("Negative move budget");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Validation,work);
#endif
        }
        public bool InjectReviewPower(int x,int y,int kind){
            if(Status!="Playing"||!new[]{4,5,7,11,16,21}.Contains(kind))return false;
            var p=At(x,y);if(p==null||p.family!="gem")return false;p.family="power";p.power=kind;p.color=-1;Validate();return true;
        }
        sealed class Match {public HashSet<int> cells=new HashSet<int>();public int color,maxH,maxV;public bool square;}
        List<Match> Matches(HashSet<int> dirty){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long work=WorkStart();
#endif
            var patterns=new List<Match>();
            foreach(var p in Pieces.Values.Where(p=>p.IsMatchPiece).OrderBy(p=>p.y).ThenBy(p=>p.x)){
                for(int axis=0;axis<2;axis++){var d=D[axis==0?1:3];
                    var prev=At(p.x-d.x,p.y-d.y);if(prev!=null&&prev.IsMatchPiece&&prev.color==p.color)continue;
                    var q=p;int x=p.x,y=p.y,length=0;
                    while(q!=null&&q.IsMatchPiece&&q.color==p.color){length++;x+=d.x;y+=d.y;q=At(x,y);}
                    // Most runs/squares do not match. Allocate pattern storage
                    // only after the color preflight confirms a real match.
                    if(length<3)continue;
                    var run=new Match{color=p.color,maxH=d.x==1?length:0,maxV=d.y==1?length:0};
                    for(int i=0;i<length;i++)run.cells.Add(Key(p.x+d.x*i,p.y+d.y*i));patterns.Add(run);
                }
                if(SameColor(p.x+1,p.y,p.color)&&SameColor(p.x,p.y+1,p.color)&&SameColor(p.x+1,p.y+1,p.color)){
                    var square=new Match{color=p.color,square=true};
                    for(int dy=0;dy<2;dy++)for(int dx=0;dx<2;dx++)square.cells.Add(Key(p.x+dx,p.y+dy));patterns.Add(square);
                }
            }
            for(int i=0;i<patterns.Count;i++)for(int j=i+1;j<patterns.Count;j++)if(patterns[i].color==patterns[j].color&&patterns[i].cells.Overlaps(patterns[j].cells)){
                patterns[i].cells.UnionWith(patterns[j].cells);patterns[i].maxH=Math.Max(patterns[i].maxH,patterns[j].maxH);patterns[i].maxV=Math.Max(patterns[i].maxV,patterns[j].maxV);patterns[i].square|=patterns[j].square;patterns.RemoveAt(j);j=i;
            }
            var matches=patterns.Where(m=>dirty==null||m.cells.Any(k=>dirty.Contains(Pieces[k].id))).ToList();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Match,work);
#endif
            return matches;
        }
        static int CreatedKind(Match m){if(Math.Max(m.maxH,m.maxV)>=5)return 7;if(m.maxH>=3&&m.maxV>=3)return 21;if(m.maxH>=4)return 4;if(m.maxV>=4)return 5;if(m.square)return 11;return -1;}
        void Exchange(Piece a,Piece b){int x=a.x,y=a.y;a.x=b.x;a.y=b.y;b.x=x;b.y=y;Pieces[Key(a.x,a.y)]=a;Pieces[Key(b.x,b.y)]=b;}
        public const int DoubleGoldenSeekerCombo = 22;
        public static int Combo(int a,int b){
            bool ar=a==4||a==5,br=b==4||b==5;
            if(ar&&br)return 6;if((ar&&b==21)||(br&&a==21))return 2;if(a==21&&b==21)return 3;
            if(a==7&&b==7)return 10;if((a==7&&br)||(b==7&&ar))return 8;if((a==7&&b==21)||(b==7&&a==21))return 9;
            if((a==11&&br)||(b==11&&ar))return 12;if((a==11&&b==21)||(b==11&&a==21))return 13;if(a==11&&b==11)return 14;
            if(a==16&&b==16)return DoubleGoldenSeekerCombo;
            if((a==7&&b==11)||(b==7&&a==11))return 15;if((a==16&&br)||(b==16&&ar))return 17;if((a==16&&b==21)||(b==16&&a==21))return 18;
            if((a==16&&b==11)||(b==16&&a==11))return 19;if((a==16&&b==7)||(b==16&&a==7))return 20;return -1;
        }
        public List<Cell[]> LegalSwaps(){
            var result=new List<Cell[]>();if(LockerLessonRocket()!=null)return result;foreach(var a in Pieces.Values.OrderBy(p=>p.y).ThenBy(p=>p.x).ToArray())if(SwapEndpoint(a))for(int axis=0;axis<2;axis++){var d=D[axis==0?1:3];
                var b=At(a.x+d.x,a.y+d.y);if(!CanSwapPair(a,b))continue;
                if(MillCartOpeningPending&&!IsMillCartOpeningSwap(a.x,a.y,b.x,b.y))continue;
                if(a.family=="power"||b.family=="power"){if(a.family!="power"||b.family!="power"||Combo(a.power,b.power)>=0)result.Add(new[]{new Cell(a.x,a.y),new Cell(b.x,b.y)});continue;}
                Exchange(a,b);bool ok=HasMatchAt(a)||HasMatchAt(b);Exchange(a,b);if(ok)result.Add(new[]{new Cell(a.x,a.y),new Cell(b.x,b.y)});
            }return result;
        }
        public bool SwapEndpoint(Piece piece)=>piece!=null&&!UnderBlueprint(piece)&&!WatchLanternLocksPower(piece)&&(piece.Swappable||CanDisplaceChapterThree(piece)||Level.chapterTwoReferenceVersion==1&&piece.family=="coin");
        bool CanSwapPair(Piece a,Piece b)=>a!=null&&b!=null&&!UnderBlueprint(a)&&!UnderBlueprint(b)&&!WatchLanternLocksPower(a)&&!WatchLanternLocksPower(b)&&(a.Swappable&&b.Swappable||CanDisplaceChapterThree(a)&&b.Swappable||CanDisplaceChapterThree(b)&&a.Swappable||
            Level.chapterTwoReferenceVersion==1&&(a.family=="power"&&a.Swappable&&b.family=="coin"||a.family=="coin"&&b.family=="power"&&b.Swappable));
        // Settlement only asks whether a swap exists. Keep the public ordered
        // list for hints/replays, but stop this probe at its first legal pair.
        bool HasLegalSwap(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long work=WorkStart();
#endif
            for(int y=0;y<Level.rows;y++)for(int x=0;x<Level.columns;x++){
                var a=At(x,y);if(!SwapEndpoint(a))continue;
                for(int axis=0;axis<2;axis++){
                    var d=D[axis==0?1:3];var b=At(x+d.x,y+d.y);if(!CanSwapPair(a,b))continue;
                    if(a.family=="power"||b.family=="power"){
                        if(a.family!="power"||b.family!="power"||Combo(a.power,b.power)>=0){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                            WorkDone(WorkStage.LegalQuery,work);
#endif
                            return true;
                        }
                        continue;
                    }
                    Exchange(a,b);bool ok=HasMatchAt(a)||HasMatchAt(b);Exchange(a,b);
                    if(ok){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                        WorkDone(WorkStage.LegalQuery,work);
#endif
                        return true;
                    }
                }
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.LegalQuery,work);
#endif
            return false;
        }
        bool SameColor(int x,int y,int color){var p=At(x,y);return p!=null&&p.IsMatchPiece&&p.color==color;}
        bool HasMatchAt(Piece p){
            if(!p.IsMatchPiece)return false;
            int horizontal=1,vertical=1;
            for(int x=p.x-1;SameColor(x,p.y,p.color);x--)horizontal++;
            for(int x=p.x+1;SameColor(x,p.y,p.color);x++)horizontal++;
            if(horizontal>=3)return true;
            for(int y=p.y-1;SameColor(p.x,y,p.color);y--)vertical++;
            for(int y=p.y+1;SameColor(p.x,y,p.color);y++)vertical++;
            if(vertical>=3)return true;
            for(int y=p.y-1;y<=p.y;y++)for(int x=p.x-1;x<=p.x;x++)
                if(SameColor(x,y,p.color)&&SameColor(x+1,y,p.color)&&SameColor(x,y+1,p.color)&&SameColor(x+1,y+1,p.color))return true;
            return false;
        }
        public TurnResult Swap(int ax,int ay,int bx,int by){
            var result=new TurnResult();var a=At(ax,ay);var b=At(bx,by);
            if(LockerLessonRocket()!=null || LaserOpeningPending442&&!IsLaserOpeningSwap442(ax,ay,bx,by)||MillCartOpeningPending&&!IsMillCartOpeningSwap(ax,ay,bx,by)){result.reason="Use the highlighted tutorial swap";return result;}
            if(OpeningAtlasPending||OpeningRamPending||OpeningAxePending||OpeningHammerPending){result.reason="Use the free opening tool first";return result;}
            if(Status!="Playing"||Moves==0||!CanSwapPair(a,b)||Math.Abs(ax-bx)+Math.Abs(ay-by)!=1){result.reason="Choose adjacent gems or power-ups";return result;}
            int combo=a.family=="power"&&b.family=="power"?Combo(a.power,b.power):-1;
            if(a.family=="power"&&b.family=="power"&&combo<0){result.reason="This combination has no approved rule";return result;}
            bool aOnFloor=FloorSpreadAvailable&&CoveredFloor.Contains(Key(ax,ay)),bOnFloor=FloorSpreadAvailable&&CoveredFloor.Contains(Key(bx,by));
            bool mergingRocket=combo==8 && Level.UsesChapterFourReferenceRules;
            var step=Start("swap",.18f,"Swap");
            if(!mergingRocket || a.power==7)Exchange(a,b);
            var dirty=new HashSet<int>{a.id,b.id};var groups=Matches(dirty);
            if(a.family!="power"&&b.family!="power"&&groups.Count==0){Exchange(a,b);result.reason="No match";return result;}
            BeginTurn(result);if(aOnFloor)floorCarriers.Add(a.id);if(bOnFloor)floorCarriers.Add(b.id);
            step.motion.Add(new Motion{id=a.id,fromX=ax,fromY=ay,toX=bx,toY=by});
            step.motion.Add(new Motion{id=b.id,fromX=bx,fromY=by,toX=mergingRocket?bx:ax,toY=mergingRocket?by:ay});Finish(step,result);
            if(combo>=0){var source=a;var partner=b;if(combo==2&&source.power!=21){source=b;partner=a;}else if((combo==8||combo==9||combo==10||combo==15||combo==20)&&source.power!=7){source=b;partner=a;}else if(combo>=17&&combo<=19&&source.power!=16){source=b;partner=a;}else if(combo>=12&&combo<=14&&source.power!=11){source=b;partner=a;}
                pending.Enqueue(new Activation{kind=combo,originId=source.id,partnerId=partner.id,vertical=a.power==5||b.power==5,playerTriggered=true});queued.Add(a.id);queued.Add(b.id);}
            else if(a.family=="power"||b.family=="power"){
                var p=a.family=="power"?a:b;var other=p==a?b:a;
                // Capture the swapped gem's color before its match can create
                // a power. Resolve that match before activation clears it and
                // reserve its reward until the originating power wave ends.
                // Eggs, Knights and Coins carry no tile color (0 is the reserved Lantern ID), so an
                // Orb swapped with one would clear nothing; it picks a color as when it is tapped.
                pending.Enqueue(new Activation{kind=p.power,originId=p.id,color=other.IsMatchPiece?other.color:-1,playerTriggered=true});queued.Add(p.id);
                ResolveMatches(groups,result,a.id,b.id,ax!=bx?4:5,true);
            }
            else ResolveMatches(groups,result,a.id,b.id,ax!=bx?4:5);
            Settle(result,dirty);return result;
        }
        public TurnResult Tap(int x,int y){var guided=LockerLessonRocket();if(guided!=null&&(guided.x!=x||guided.y!=y))return new TurnResult{reason="Tap the highlighted Rocket"};if(LaserOpeningPending442||MillCartOpeningPending)return new TurnResult{reason="Use the highlighted tutorial swap"};if(OpeningHammerPending)return UseFreeOpeningHammer(x,y);
            if(GuidedOpeningRamPending)return Inside(x,y)&&y==Level.freeOpeningRamRow?UseFreeOpeningRam():new TurnResult{reason="Tap the highlighted row with the free Ram"};
            if(GuidedOpeningAxePending)return Inside(x,y)&&x==Level.freeOpeningAxeColumn?UseFreeOpeningAxe():new TurnResult{reason="Tap the highlighted column with the free Axe"};
            if(OpeningAtlasPending||OpeningRamPending||OpeningAxePending||OpeningHammerPending)return new TurnResult{reason="Use the free opening tool first"};
            var result=new TurnResult();var p=At(x,y);if(Status!="Playing"||Moves==0||p==null||p.family!="power"){result.reason="Tap a power-up";return result;}
            if(p.CameraBound){result.reason="This power-up is bound by the Camera";return result;}
            if(WatchLanternLocksPower(p)){result.reason="This power-up is held by a Watch Lantern";return result;}
            bool onFloor=FloorSpreadAvailable&&CoveredFloor.Contains(Key(x,y));BeginTurn(result);if(onFloor)floorCarriers.Add(p.id);
            pending.Enqueue(new Activation{kind=p.power,originId=p.id});queued.Add(p.id);Settle(result,new HashSet<int>());return result;
        }
        void BeginTurn(TurnResult result){result.accepted=true;Moves--;Turn++;mossHit=false;activationSerial=0;ghostsReleasedThisTurn=0;cabinetHitsThisTurn=0;acceptedDamage.Clear();pending.Clear();pendingTurtleRolls.Clear();queued.Clear();protectedSwapBirths.Clear();protectedSafeCoins.Clear();floorCarriers.Clear();ResetFloorWaves409();}
        string ActivationId(string label){return "turn_"+Turn+"_"+label+"_"+(++activationSerial);}
        void RemoveGem(Piece p,BoardStep step,float time,string cause){
            Pieces.Remove(Key(p.x,p.y));step.removed.Add(new Removed{piece=p.Copy(),time=time,cause=cause});
            // A Safe counts collected gems, including power clears. Its state is
            // held by the board pieces so an interrupted attempt restores it.
            if(p.family=="volt"){CollectVolt(p,step,time);if(Level.UsesChapterFourReferenceRules)CollectSafeColor(VoltColor,step,time);}
            if(p.family=="gem"&&(cause=="match"||cause=="power"))CollectSafeColor(p.color,step,time);
        }
        bool IgnoresObstacleHit(Piece p)=>p.family=="diamondcase"||p.family=="bloomsoil"||p.family=="safe"||p.family=="referencevault"||p.family=="pail"||ProtectedMillCart(p)||
            p.family=="coin"&&protectedSafeCoins.Contains(p.id);

        internal bool PowerAlreadyQueued(int id)=>queued.Contains(id);

        internal bool SeekerCanRoll(Piece p){
            if(!TurtleRollEnabled || p.family!="millcart")return false;
            return TurtleRun(p,-1,out var left,out _)>0 || left!=null ||
                   TurtleRun(p,1,out var right,out _)>0 || right!=null;
        }

        internal bool CanCarryFloor(Piece origin,Piece partner) =>
            !Level.soilMode && FloorSpreadAvailable && GoalPending("floor") && HasSoilOrCoveredFloor &&
            (CoveredFloor.Contains(Key(origin.x,origin.y)) || floorCarriers.Contains(origin.id) ||
             partner!=null && (CoveredFloor.Contains(Key(partner.x,partner.y)) || floorCarriers.Contains(partner.id)));

        // Some generators have a shared per-turn limit or disappear together.
        internal int SeekerHitLimit(string family){
            switch(family){
                case "coop":return Goals.TryGetValue("goldenegg",out int eggs)?eggs:0;
                case "locker":return Goals.TryGetValue("lockergem",out int jewels)?jewels:0;
                case "ghostbox":
                    if(!CanReleaseGhost)return 0;
                    if(Level.globalLevel==39&&Level.emeraldBankVersion451==0)return 1;
                    return Math.Min(Goals["ghost"],GhostReleaseLimit-ghostsReleasedThisTurn);
                case "cabinet":
                    if(Level.cabinetColorVersion!=1&&Level.cabinetHitLimitPerTurn>0)
                        return Level.cabinetHitLimitPerTurn-cabinetHitsThisTurn;
                    break;
            }
            return int.MaxValue;
        }

        internal FrostWallDefinition SeekerWall(Piece p) =>
            p.family=="frosttrellis"&&frostWallAt.TryGetValue(Key(p.x,p.y),out var wall)?wall:null;

        internal int SeekerHitCapacity(Piece p,int color){
            if(!CanDamageSeekerObstacle(p,color))return 0;
            switch(p.family){
                case "frosttrellis":
                    var wall=SeekerWall(p);
                    if(wall==null&&p.lastTrellisHit==Turn ||
                       wall!=null&&pendingFrostContact!=null&&SeekerWall(pendingFrostContact)==wall)return 0;
                    break;
                case "ghostbox":case "coop":case "locker":case "coil":return int.MaxValue;
                case "snow":case "watchlantern":return 1;
                case "blossomreel":if(DynamicPetalGoal)return p.hp-1;break;
                case "cabinet":
                    if(Level.cabinetColorVersion==1&&CabinetBit431(color)!=0)
                        return (p.hp==5?1:0)+CabinetLights431(AvailableCabinetSlots(p.color,color));
                    break;
            }
            return Math.Max(1,p.hp+p.coverHP);
        }

        internal bool CanDamageSeekerObstacle(Piece p,int color){
            if(UnderBlueprint(p))return PinsAt(p)>0;
            if(IgnoresObstacleHit(p) || Level.UsesChapterThreeObstacles && !ChapterThreeTargetNeeded(p) ||
                p.family=="watchlantern"&&p.hp==1)return false;
            if(p.family=="ghostbox")return CanReleaseGhost;
            if(p.family!="cabinet")return true;
            if(Level.cabinetColorVersion!=1)return CanHitLegacyCabinet;
            return p.hp==5 || CabinetBit431(color)==0 || AvailableCabinetSlots(p.color,color)!=0;
        }

        void Hit(Piece p,BoardStep step,float time,string activation,bool direct,int color,bool clearPetal=true){
            BeginLayerContact(step,activation);
            if(p==null)return;
            if(UnderBlueprint(p)){HitBlueprint(p,step,time,activation,direct);return;}
            if(direct && clearPetal)ClearSurfaceLayers(p.x,p.y,step,time,activation);
            int cover=CoverAtStart(step,activation,Key(p.x,p.y));
            if(cover!=0&&cover!=(p.FootprintOwnerId==0?p.id:p.FootprintOwnerId))return;
            if(p.ownerId!=0&&!p.IsAnchor)p=Pieces.Values.FirstOrDefault(q=>q.id==p.ownerId);
            if(p==null)return;
            if(p.family=="gem"){if(direct)RemoveGem(p,step,time,"power");return;}
            if(p.family=="power"){
                if(p.CameraBound){
                    if(direct?IsPowerContact(step,activation):step.kind=="match")ReleaseCameraPower(p,step,time,activation);
                    return;
                }
                if(direct&&!LanternSuppressesContact(p,step,activation)&&!protectedSwapBirths.Contains(p.id)&&(!CameraBindingEnabled||!acceptedDamage.Contains(activation+"/"+p.id))&&queued.Add(p.id))
                    pending.Enqueue(new Activation{kind=p.power,originId=p.id,triggerTime=powerStart+time,triggerOriginId=powerOrigin});
                return;
            }
            if(TurtleRollEnabled&&p.family=="millcart"){
                if(direct)QueueTurtleBodyContact(p,step,time,activation);
                return; // A body hit activates the shell, never its objective or HP.
            }
            if(IgnoresObstacleHit(p)||(!direct&&(p.family=="case"||p.family=="camera"||p.family=="laser"||p.family=="ironseal"||p.family=="millcart"||(p.family=="gate"&&color!=5))))return;
            if(!direct && (p.family=="stormbell" || p.family=="crownlion" && p.hp==2))return;
            if(!acceptedDamage.Add(activation+"/"+p.id))return;
            if(Level.UsesChapterFourObstacles && (HitFrostWall(p,step,time,activation) || HitChapterFour(p,step,time,activation,direct)))return;
            if(Level.UsesChapterFiveObstacles && (HitReservoirObstacle(p,step,time,activation) || HitGardenObstacle(p,step,time,activation,direct)))return;
            if(p.family=="coop"){HitCoop(p,step,time);return;}
            if(p.family=="snow"){HitSnowman(p,step,time,activation);return;}
            if(p.family=="stormbell"){HitStormBell(p,step,time,activation);return;}
            if(p.family=="crownlion"){HitCrownedGuardian(p,step,time,activation);return;}
            if(p.family=="mummy"){HitMummy(p,step,time,activation);return;}
            if(Level.UsesChapterThreeObstacles && HitChapterThree(p,step,time,activation,direct))return;
            if(HitAdvanced(p,step,time,activation,direct,color))return;
            if(p.family=="crate"&&Level.crateMatchContactVersion==1){var prior=step.damage.LastOrDefault(d=>d.id==p.id);if(prior!=null)time=Math.Max(time,prior.time+.16f);step.duration=Math.Max(step.duration,time+.24f);}
            int hp=p.hp;p.hp--;if(p.family=="moss")mossHit=true;
            step.damage.Add(new Damage{x=p.x,y=p.y,id=p.id,family=p.family,beforeHP=hp,afterHP=p.hp,time=time,activation=activation});
            if(p.hp==0){
                Pieces.Remove(Key(p.x,p.y));
                if(Level.IsRewardRound && p.family=="coin") CollectRewardCoin(p,step,time);
                else GoalDelta(p.family,-1);
                var old=p.Copy();old.hp=hp;step.removed.Add(new Removed{piece=old,time=time,cause="obstacle"});RevealConcealedPumpkin(p,step,activation);RevealConcealedMummy(p,step,activation);}
        }
        void Adjacent(int x,int y,int color,string id,float time,BoardStep step,List<MillCartContact> carts=null){
            foreach(var offset in D){
                var p=At(x+offset.x,y+offset.y);
                // Retained courses leave a match underneath the cart to gravity.
                if(carts!=null&&p?.family=="millcart"&&(!Level.MillCartSweepCourse||Level.chapterTwoReferenceVersion==1||Level.millCartSweepVersion==1||offset.y!=1)){
                    carts.Add(new MillCartContact(p,offset.x,"match",id,step));
                    if(TurtleRollEnabled&&!step.obstacleContacts.Any(contact=>contact.x==p.x&&contact.y==p.y&&contact.activation=="turtle_trigger/"+id))
                        step.obstacleContacts.Add(new Contact{x=p.x,y=p.y,time=time,activation="turtle_trigger/"+id});
                }
                Hit(p,step,time,Level.crateMatchContactVersion==1&&p!=null&&p.family=="crate"?id+"/cell_"+Key(x,y):id,false,color);
            }
        }
        void ResolveMatches(List<Match> groups,TurnResult result,int preferred=-1,int secondary=-1,int swapRocket=-1,bool protectCreated=false,HashSet<int> landed=null){
            if(groups.Count==0)return;var step=Start("match",.28f,"Match and obstacle contact");
            var carts=Goals.TryGetValue("millcart",out int remainingCarts)&&remainingCarts>0?new List<MillCartContact>():null;
            // Decide every group against the floor state at phase start. A
            // simultaneous neighboring match must not gain coverage just
            // because another group in this same phase spread first.
            bool[] spreads=!HasSoilOrCoveredFloor||!FloorSpreadAvailable?null:groups.Select(m=>Level.soilMode||m.cells.Any(k=>CoveredFloor.Contains(k)||Pieces.ContainsKey(k)&&floorCarriers.Contains(Pieces[k].id))).ToArray();
            int groupIndex=0;
            foreach(var m in groups){string id=ActivationId("match");int kind=m.color==VoltColor?-1:CreatedKind(m);if((kind==4||kind==5)&&swapRocket>=0)kind=swapRocket;
                // The reward round's three-wide center forms horizontal Rockets
                // from falling vertical fours, reaching both coin wings.
                if(Level.IsRewardRound && swapRocket<0 && kind==5)kind=4;
                BeginLayerContact(step,id);
                // The dragged tile now occupies the gesture destination. If only
                // its partner matches, use that matching endpoint instead.
                // A Pod fired by an earlier group can clear or replace every member of this group.
                int keep=m.cells.Where(k=>Pieces.TryGetValue(k,out var piece)&&piece.IsMatchPiece&&piece.color==m.color)
                    .OrderBy(k=>Pieces[k].id==preferred?0:Pieces[k].id==secondary?1:landed?.Contains(Pieces[k].id)==true?2:3).ThenBy(k=>k).DefaultIfEmpty(-1).First();
                if(keep<0){groupIndex++;continue;}
                foreach(int k in m.cells.OrderBy(k=>k)){Piece p;if(!Pieces.TryGetValue(k,out p)||!p.IsMatchPiece||p.color!=m.color)continue;Adjacent(p.x,p.y,m.color,id,.05f,step,carts);
                    if(Level.UsesChapterThreeObstacles && (!Pieces.TryGetValue(k,out var survivor)||survivor!=p||!p.IsMatchPiece))continue;
                    ClearSurfaceLayers(p.x,p.y,step,.05f,id);
                    if(k==keep&&kind>=0){
                        // Square matches alternate Rain and Golden seekers within
                        // this attempt. Count only a power that was actually born.
                        int bornKind=kind==11?(seekerBirthCount++%2==0?11:16):kind;
                        CollectSafeColor(p.color,step,.05f);
                        p.family="power";p.power=bornKind;p.color=-1;step.created.Add(p.Copy());
                        if(protectCreated)protectedSwapBirths.Add(p.id);
                    }
                    else RemoveGem(p,step,.05f,"match");}
                if(spreads!=null&&spreads[groupIndex])CoverFloor(m.cells,(Level.soilMode?Level.soilClearVersion443>0:Level.floorTransportVersion>=1)?step:null,.05f,id);
                groupIndex++;
            }Finish(step,result);
            if(carts!=null)RollMillCarts(carts,result);
        }
        int chargingOrbId;
        void MergeRocketIntoOrb(Piece orb,Piece rocket,TurnResult result,HashSet<int> dirty){
            var merge=Start("orbRocketMerge",.24f,"Rocket joins Rainbow Orb");
            string activation=ActivationId("orb_merge");
            ClearSurfaceLayers(rocket.x,rocket.y,merge,0,activation);
            RemoveGem(rocket,merge,0,"source");
            RaiseSpikeTrap(rocket.x,rocket.y,merge,0,activation);
            merge.powerSourceSnapshot=orb.Copy();
            Finish(merge,result);
            chargingOrbId=orb.id;
            try{
                // The Orb stays at the gesture destination as the partner's lane
                // refills. A match made by that fall can earn a power before conversion.
                var landed=Gravity(result);
                dirty.UnionWith(landed);
                var matches=Matches(landed);
                if(matches.Count==0)return;
                ResolveMatches(matches,result,landed:landed);
                dirty.UnionWith(Gravity(result));
            }finally{chargingOrbId=0;}
        }

        void ResolveActivation(Activation request,TurnResult result,HashSet<int> dirty){
            bool detached=TurtleRollEnabled&&request.consumedSource!=null;
            var origin=detached?request.consumedSource:Pieces.Values.FirstOrDefault(p=>p.id==request.originId);if(origin==null||origin.family!="power"||origin.CameraBound)return;
            if(!detached&&!request.playerTriggered&&WatchLanternLocksPower(origin)){queued.Remove(origin.id);return;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long work=WorkStart();
#endif
            var partner=Pieces.Values.FirstOrDefault(p=>p.id==request.partnerId);if(partner!=null&&partner.CameraBound)return;
            bool spreadsFloor=HasSoilOrCoveredFloor&&
                (Level.soilMode||CoveredFloor.Contains(Key(origin.x,origin.y))||floorCarriers.Contains(origin.id)||
                 partner!=null&&(CoveredFloor.Contains(Key(partner.x,partner.y))||floorCarriers.Contains(partner.id)));
            bool mergedRocket=request.kind==8 && request.playerTriggered && partner!=null && Level.UsesChapterFourReferenceRules;
            if(mergedRocket)MergeRocketIntoOrb(origin,partner,result,dirty);
            var step=Start("power",1,"Power-up activation");step.triggerTime=request.triggerTime;step.triggerOriginId=request.triggerOriginId;powerStart=request.triggerTime;powerOrigin=origin.id;string id=ActivationId("power");
            if(TurtleRollEnabled)step.powerActivationId=id;
            if(detached){
                step.powerSourceSnapshot=origin.Copy();step.turtlePowerTrigger=request.turtleContact;
                request.turtleContact.powerActivationId=id;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long planning=WorkStart();
#endif
            var live=request.consumedInput??new LiveBoardInput(this,origin,partner,protectedSwapBirths,mergedRocket);
            var plan=request.consumedPlan??LivePowerPlan.Build(this,request,live);step.powerPlan=plan;
            var contacts=LivePowerPlan.Contacts(plan,live,id);step.duration=Math.Max(.5f,Math.Max(plan.settleAfter,contacts.Count>0?contacts.Max(c=>c.time)+.26f:plan.primary+.4f));
            var refillColumns=BombMummyRefillColumns(request,contacts);
            List<(Piece reel,Contact contact)> delayedReels=null;
            if(FloorSpreadAvailable&&Goals.ContainsKey("floor")&&!Level.soilMode&&Level.floorTransportVersion>=1)RegisterFloorWave409(step,contacts,origin,partner);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Planning,planning);
#endif
            // A passed item has already lost its world body at the crossing.
            // Its detached source/plan may fire from a cell now owned by the
            // Turtle; never remove that new occupant by the old coordinate.
            if(!detached){ClearSurfaceLayers(origin.x,origin.y,step,0,id);RemoveGem(origin,step,0,"source");RaiseSpikeTrap(origin.x,origin.y,step,0,id);}if(partner!=null&&!mergedRocket){ClearSurfaceLayers(partner.x,partner.y,step,0,id);RemoveGem(partner,step,0,"source");RaiseSpikeTrap(partner.x,partner.y,step,0,id);}
            // Converted bodies are owned by the power-up timeline. Their cells
            // remain visually reserved until all carriers/payloads finish.
            var conversions=(plan.tiles??new ReviewTile[0]).Where(t=>t.convertedAt>=0&&live.CanConvert(t.x,t.y)).ToArray();
            var operations=new List<Tuple<float,int,object>>();foreach(var t in conversions)operations.Add(Tuple.Create(t.convertedAt,0,(object)t));foreach(var c in contacts)operations.Add(Tuple.Create(c.time,1,(object)c));
            foreach(var op in operations.OrderBy(q=>q.Item1).ThenBy(q=>q.Item2)){
                if(op.Item2==0){var t=(ReviewTile)op.Item3;var p=At(t.x,t.y);if(p!=null&&p.family=="gem")RemoveGem(p,step,t.convertedAt,"convert");continue;}
                var c=(Contact)op.Item3;var piece=At(c.x,c.y);int sharedOwner=live.SharedOwnerAt(c.x,c.y);
                BeginLayerContact(step,c.activation);
                ClearSurfaceLayers(c.x,c.y,step,c.time,c.activation);
                // Later child projectiles retain their obstacle reservation even
                // when an earlier child has already released its targeted top cell.
                if(sharedOwner!=0)piece=Pieces.Values.FirstOrDefault(q=>q.id==sharedOwner);
                if(c.adjacentColorClear&&piece!=null&&piece.family=="gem"){
                    Adjacent(c.x,c.y,c.color,c.activation,c.time,step);
                    // A neighboring reservoir can replace this gem with a capsule or a fish.
                    // The finishing color clear belongs only to the gem present at contact.
                    if(Level.UsesChapterFiveReferenceRules && At(c.x,c.y)!=piece)piece=null;
                }
                var delayed=ReelAfterMummyRefill(piece,c.activation,refillColumns);
                if(delayed==null)Hit(piece,step,c.time,c.activation,true,c.color);
                else {
                    if(delayedReels==null)delayedReels=new List<(Piece,Contact)>();
                    if(!delayedReels.Any(entry=>entry.reel.id==delayed.id))delayedReels.Add((delayed,c));
                }
                RaiseSpikeTrap(c.x,c.y,step,c.time,c.activation);
                if(spreadsFloor&&Level.soilMode&&Level.soilClearVersion443>0)CoverFloor(new[]{Key(c.x,c.y)},step,c.time,c.activation);
            }
            RetractOpeningEmeralds(step,origin,id,step.duration);
            if(spreadsFloor&&(Level.soilMode?Level.soilClearVersion443==0:Level.floorTransportVersion==0))CoverFloor(contacts.Select(c=>Key(c.x,c.y)));
            Finish(step,result);
            if(delayedReels!=null)DischargeReelsAfterMummyRefill(delayedReels,refillColumns,result,dirty);
            FlushTurtleBodyContacts(result);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Activation,work);
#endif
        }
        HashSet<int> Gravity(TurnResult result){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long work=WorkStart();
#endif
            var dirty=new HashSet<int>();
            var crystalLanes=new HashSet<int>(Pieces.Values.Where(p=>p.family=="crystal"||p.family=="emerald"&&!p.horizontal).Select(p=>p.x));
            // Compact and refill vertically before choosing side feeds. A fixed
            // obstacle is a ceiling, not a permanent seal on its lower section.
            // Separate snapshots retain the elbow in each path for playback.
            while(true){
                VerticalGravity(result,dirty);
                if(Level.UsesChapterFiveReferenceRules && Goals.ContainsKey("riverfish") && DropFishCapsules(result,dirty))continue;
                BoardStep slide=null;var used=new HashSet<int>();
                // Newly vacated sources belong to the next vertical pass, not
                // this wave. Otherwise upstream bodies can move before the hit
                // that opens the original vacancy has completed on screen.
                var vacancies=new HashSet<int>(Active.Where(k=>!Pieces.ContainsKey(k)));
                for(int y=0;y<Level.rows-1;y++)for(int x=0;x<Level.columns;x++){
                    if(!vacancies.Contains(Key(x,y))||At(x,y)!=null)continue;
                    for(int side=0;side<2;side++){
                        int sx=x+(side==0?-1:1),entry=y;
                        if((Level.spiritRefillVersion==1||Level.eggBedTransportVersion455==1||Level.chapterTwoReferenceVersion==1))while(Inside(x,entry+1)&&At(x,entry+1)?.family=="violet")entry++;
                        var source=At(sx,entry+1);var corner=At(sx,entry);
                        // The Chapter 6 cabinet maze feeds diagonally around
                        // the corners of its two-cell furniture (level 266).
                        bool spiritCorner=corner!=null&&((Level.spiritRefillVersion==1||Level.eggBedTransportVersion455==1)&&(corner.family=="ghostbox"||corner.family=="violet")||Level.chapterTwoReferenceVersion==1&&corner.family=="violet");
                        bool cabinetCorner=corner?.family=="cabinet"&&At(x,entry+1)?.family=="cabinet"&&Level.UsesChapterSixObstacles;
                        if(!CanFall(source)||used.Contains(source.id)||!Inside(sx,entry)||(corner!=null&&!CanFall(corner)&&!spiritCorner&&!cabinetCorner)||(source.family=="pail"&&Exits.Contains(Key(sx,entry+1)))||source.family=="watchlantern")continue;
                        if(crystalLanes.Contains(x)&&source.family!="gem"&&source.family!="power")continue;
                        if(slide==null)slide=Start("gravity",.2f,"Slide beneath obstacles");
                        Pieces.Remove(Key(sx,entry+1));used.Add(source.id);
                        if(InterceptFallingPower(source,sx,entry+1,x,y,slide))break;
                        source.x=x;source.y=y;Pieces.Add(Key(x,y),source);dirty.Add(source.id);
                        var route=new Motion{id=source.id,fromX=sx,fromY=entry+1,toX=x,toY=y};
                        if(entry!=y)route.path=new List<FallLeg>{new FallLeg{fromX=sx,fromY=entry+1,toX=x,toY=entry},new FallLeg{fromX=x,fromY=entry,toX=x,toY=y}};
                        slide.motion.Add(route);break;
                    }
                }
                if(slide==null)break;
                Finish(slide,result);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Gravity,work);
#endif
            return dirty;
        }
        void VerticalGravity(TurnResult result,HashSet<int> dirty){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long work=WorkStart();
#endif
            if(Level.chapterTwoReferenceVersion==1){
                ReferenceVerticalGravity(result,dirty);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                WorkDone(WorkStage.Vertical,work);
#endif
                return;
            }
            if(Level.spiritRefillVersion==1||Level.eggBedTransportVersion455==1||Level.FloorRevealedByEmerald){
                SpiritVerticalGravity439(result,dirty);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                WorkDone(WorkStage.Vertical,work);
#endif
                return;
            }
            BoardStep step=null;
            for(int x=0;x<Level.columns;x++){
                int y=0;while(y<Level.rows){var at=At(x,y);if(!Inside(x,y)||(at!=null&&!CanFall(at))){y++;continue;}
                    int bottom=y;while(y<Level.rows&&Inside(x,y)&&(At(x,y)==null||CanFall(At(x,y))))y++;int top=y-1;
                    // Earlier unchanged segments still remove/reinsert below,
                    // preserving dictionary order. Snapshot only before the
                    // first segment that will actually move or create a body.
                    bool refill=Spawns.Contains(Key(x,top))||
                        (Level.refillBelowFixedObstacles&&top+1<Level.rows&&
                         At(x,top+1)!=null&&!CanFall(At(x,top+1)));
                    if(step==null){int target=bottom;bool changes=false;for(int yy=bottom;yy<=top;yy++){var p=At(x,yy);if(p==null)continue;if(yy!=target)changes=true;target++;}if(changes||target<=top&&refill)step=Start("gravity",.62f,"Fall and refill");}
                    var movable=new List<Piece>();for(int yy=bottom;yy<=top;yy++){var p=At(x,yy);if(p!=null){movable.Add(p);Pieces.Remove(Key(x,yy));}}
                    int dest=bottom;foreach(var p in movable){int from=p.y;if(from!=dest&&InterceptFallingPower(p,x,from,x,dest,step))continue;p.y=dest++;Pieces[Key(x,p.y)]=p;if(from!=p.y){step.motion.Add(new Motion{id=p.id,fromX=x,fromY=from,toX=x,toY=p.y});dirty.Add(p.id);}}
                    if(refill)for(int offset=0;dest<=top;offset++,dest++){
                        var p=new Piece{id=nextId++,x=x,y=dest,family="gem",color=NewColor()};Pieces.Add(Key(x,dest),p);step.motion.Add(new Motion{id=p.id,fromX=x,fromY=top+1+offset,toX=x,toY=dest,spawned=true});dirty.Add(p.id);
                    }
                }
            }
            if(step!=null)Finish(step,result);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            WorkDone(WorkStage.Vertical,work);
#endif
        }
        // The two recorded Rain Key swaps have scripted refills. Match the actual
        // cleared line before substituting the photographed colors on this turn.
        int RainKeyLessonRefillStage(TurnResult turn)
        {
            if (Level.globalLevel != 305 || !Level.IsChapterSeven || Turn < 1 || Turn > 2 ||
                turn.steps.Count == 0 || turn.steps[0].kind != "swap" || turn.steps.Any(s => s.kind == "gravity")) return 0;
            int sx = Turn == 1 ? 4 : 5, sy = Turn == 1 ? 9 : 10;
            if (!turn.steps[0].motion.Any(m => m.fromX == sx && m.fromY == sy && m.toX == 5 && m.toY == 9)) return 0;
            var cleared = turn.steps.SelectMany(s => s.removed).Select(r => r.piece).Where(p => p.family == "gem").ToArray();
            if (cleared.Length != 3) return 0;
            if (Turn == 1 && cleared.All(p => p.color == 4 && p.x == 5 && p.y >= 8 && p.y <= 10)) return 1;
            if (Turn == 2 && cleared.All(p => p.color == 5 && p.y == 9 && p.x >= 3 && p.x <= 5)) return 2;
            return 0;
        }

        // A mask gap is empty space in a reference column, while a fixed
        // obstacle blocks it. New pieces still originate above its top entrance.
        void ReferenceVerticalGravity(TurnResult result,HashSet<int> dirty,HashSet<int> selectedColumns=null){
            BoardStep step=null;
            int reelLessonStage=ReelLessonStage(result);
            var iceLessonRefill=IceLessonRefill(result);
            int rainKeyLesson=RainKeyLessonRefillStage(result);
            for(int x=0;x<Level.columns;x++){
                if(selectedColumns!=null&&!selectedColumns.Contains(x))continue;
                var rows=Active.Where(key=>key%Level.columns==x).Select(key=>key/Level.columns).OrderBy(y=>y).ToArray();
                if(rows.Length==0)continue;
                int entrance=rows[rows.Length-1],segmentTop=-1;
                var slots=new List<int>();
                void Compact(){
                    if(slots.Count==0)return;
                    var pieces=slots.Select(y=>At(x,y)).Where(piece=>piece!=null).ToArray();
                    bool refill=Level.IsChapterThree || Level.UsesChapterFourReferenceRules ? ReferenceInlet(x,segmentTop) :
                        segmentTop==entrance&&Spawns.Contains(Key(x,entrance));
                    bool changed=refill&&pieces.Length<slots.Count;
                    for(int i=0;i<pieces.Length;i++)if(pieces[i].y!=slots[i])changed=true;
                    if(!changed){slots.Clear();return;}
                    if(step==null)step=Start("gravity",.62f,"Fall through board openings");
                    foreach(var piece in pieces)Pieces.Remove(Key(x,piece.y));
                    int target=0;
                    foreach(var piece in pieces){
                        int from=piece.y,to=slots[target];
                        if(from!=to&&InterceptFallingPower(piece,x,from,x,to,step))continue;
                        target++;piece.y=to;Pieces.Add(Key(x,to),piece);
                        if(from!=to){step.motion.Add(new Motion{id=piece.id,fromX=x,fromY=from,toX=x,toY=to});dirty.Add(piece.id);}
                    }
                    if(refill)for(int offset=0;target<slots.Count;target++,offset++){
                        int to=slots[target];var piece=NewReferenceRefillPiece(x,to,segmentTop);
                        if(reelLessonStage>=0){int color=ReelLessonRefill(reelLessonStage,x,to);if(color>=0)piece.color=color;}
                        if(iceLessonRefill!=null && to==10 && x>=3 && x<=5)piece.color=iceLessonRefill[x-3];
                        if(rainKeyLesson==1 && x==5 && to>=8)piece.color=to==10?5:to==9?1:4;
                        if(rainKeyLesson==2 && to==10 && x>=3 && x<=5)piece.color=x==4?5:2;
                        Pieces.Add(Key(x,to),piece);
                        step.motion.Add(new Motion{id=piece.id,fromX=x,fromY=segmentTop+1+offset,toX=x,toY=to,spawned=true});dirty.Add(piece.id);
                    }
                    slots.Clear();
                }
                foreach(int y in rows){
                    if((Level.IsChapterThree || Level.UsesChapterFourReferenceRules) && segmentTop>=0 && ReferenceInlet(x,segmentTop)){
                        Compact();segmentTop=-1;
                    }
                    var piece=At(x,y);
                    if(piece!=null&&!CanFall(piece)&&piece.family!="violet"){Compact();segmentTop=-1;}
                    else {segmentTop=y;if(piece==null||CanFall(piece))slots.Add(y);}
                }
                Compact();
            }
            if(step!=null)Finish(step,result);
        }
        bool Deliver(TurnResult result){
            var arrivals=Pieces.Values.Where(p=>(p.family=="pail"||p.family=="watchlantern")&&Exits.Contains(Key(p.x,p.y))&&!UnderBlueprint(p)).ToArray();if(arrivals.Length==0)return false;
            bool lanternDelivery=arrivals.Any(p=>p.family=="watchlantern");
            var step=Start("deliver",lanternDelivery?1.30f:.8f,lanternDelivery?"Watch Lantern delivered":"Restoration jar delivered");
            foreach(var p in arrivals){
                RemoveGem(p,step,.7f,"delivery");GoalDelta(p.family,-1);
                if(p.family=="watchlantern")step.collections.Add(new GoalCollection{family=p.family,x=p.x,y=p.y,launch=.70f,arrival=1.30f});
            }
            Finish(step,result);return true;
        }
        static bool SingleRocket(Activation a)=>a.partnerId<0&&(a.kind==4||a.kind==5);
        static bool RefillsBetweenChainedPowers(Activation resolved,Activation next,TurnResult result,int firstStep){
            // A Rocket struck by the Rocket that just resolved (the reference chain).
            if(SingleRocket(resolved)&&SingleRocket(next)&&next.triggerOriginId==resolved.originId)return true;
            if(resolved.consumedSource!=null||next.consumedSource!=null)return true;
            for(int i=firstStep;i<result.steps.Count;i++)if(result.steps[i].turtleRoll!=null||result.steps[i].kind=="cartExit")return true;
            return false;
        }
        void Settle(TurnResult result,HashSet<int> dirty,bool advanceThreatClock=true){
            int waves=0;while(true){if(++waves>128){Status="Resolution limit";break;}
                FlushTurtleBodyContacts(result);
                while(pending.Count>0){
                    var resolving=pending.Dequeue();int firstStep=result.steps.Count;
                    ResolveActivation(resolving,result,dirty);
                    if(result.steps.Count>512){Status="Resolution limit";break;}
                    // Level 51's retained two-Rocket chain lets an existing
                    // survivor enter the cleared lane before the child strikes.
                    // Match discovery still waits for the whole power chain.
                    // Owner decision (doc 486): other chains refill once after
                    // the whole chain so their power-ups fire together, unless
                    // a Turtle rolled or the next power is a Turtle crossing.
                    if(TurtleRollEnabled&&pending.Count>0&&RefillsBetweenChainedPowers(resolving,pending.Peek(),result,firstStep)){
                        dirty.UnionWith(Gravity(result));
                        Deliver(result);DeliverMillCarts(result);
                    }
                }FinishFloorWaves409(result);powerStart=0;powerOrigin=0;protectedSwapBirths.Clear();
                ReleaseEmbeddedFrostWall(result);
                if(Status!="Playing")break;
                // Collection is a separate phase so new gems cannot enter a jar
                // cell while its approved collection sprite still occupies it.
                if(Deliver(result)||DeliverMillCarts(result))continue;
                dirty.UnionWith(Gravity(result));if(Deliver(result)||DeliverMillCarts(result))continue;
                if(CaptureLandedBloomPowers(result))continue;
                if(revealedGems?.Count>0){dirty.UnionWith(revealedGems);revealedGems.Clear();}
                if(generatedVoltIds.Count!=0){dirty.UnionWith(generatedVoltIds);generatedVoltIds.Clear();}
                var matches=Matches(dirty);
                if(matches.Count==0){
                    if(deferredStartingPowers!=null && GoalPending("bloom")){
                        DeliverDeferredStartingPowers(result);
                        if(CaptureLandedBloomPowers(result))continue;
                    }
                    break;
                }
                ResolveMatches(matches,result);dirty.Clear();
            }
            if(Status=="Playing"){
                if(advanceThreatClock)MendChapterFourTrellises(result);
                if(advanceThreatClock)RelightWatchLanterns(result);
                if(advanceThreatClock && coopPeriod>0)RotateCoops(result);
                if(advanceThreatClock && snow!=null)GrowSnowmen(result);
                DeliverDeferredStartingPowers(result);
                if(AllGoalsComplete)Status="Won";
                else if(Moves==0)Status="Out of moves";
                else {if(advanceThreatClock){Regrow(result);AdvanceCameraBinding(result);}if(!Pieces.Values.Any(CanActivatePower)&&!HasLegalSwap())Shuffle(result);}
            }
            var end=Start("settled",.06f,Status);Finish(end,result);
        }
        void Regrow(TurnResult result){
            bool enabled=Level.mossRegrowth!=null?Level.mossRegrowth.enabled:Level.globalLevel>=27;
            int interval=Level.mossRegrowth==null?2:Level.mossRegrowth.Interval,limit=Level.mossRegrowth==null?3:Level.mossRegrowth.Limit;
            if(!enabled)return;if(mossHit){QuietMoves=0;return;}QuietMoves=Math.Min(interval,QuietMoves+1);if(QuietMoves<interval||GrowthUsed>=limit)return;
            var options=new HashSet<int>();foreach(var p in Pieces.Values.Where(p=>p.family=="moss"))foreach(var d in D){var q=At(p.x+d.x,p.y+d.y);if(q!=null&&q.family=="gem"&&!Exits.Contains(Key(q.x,q.y))&&(Level.mossRegrowth==null||!Level.mossRegrowth.safeSegmentBottom||!Inside(q.x,q.y-1)))options.Add(Key(q.x,q.y));}
            if(options.Count==0)return;int key=options.OrderBy(k=>k/Level.columns).ThenBy(k=>k%Level.columns).First();var step=Start("grow",.6f,"Overgrowth spreads");var old=Pieces[key];RemoveGem(old,step,0,"growth");var growth=new Piece{x=old.x,y=old.y,family="moss",hp=1};Add(growth);GoalDelta("moss",1);step.created.Add(growth.Copy());GrowthUsed++;QuietMoves=0;Finish(step,result);
        }
        void Shuffle(TurnResult result){
            var step=Start("shuffle",.45f,"Reshuffle");var gems=Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.id).ToArray();var original=gems.Select(p=>p.color).ToArray();
            for(int attempt=0;attempt<100;attempt++){
                var colors=(int[])original.Clone();for(int i=colors.Length-1;i>0;i--){int j=Rand(i+1),v=colors[i];colors[i]=colors[j];colors[j]=v;}
                for(int i=0;i<gems.Length;i++)gems[i].color=colors[i];
                if(Matches(null).Count==0&&HasLegalSwap()){Finish(step,result);return;}
            }
            for(int i=0;i<gems.Length;i++)gems[i].color=original[i];
            if(TryRecoverEggRefill(result))return;
            Status="No legal moves";
        }
    }
}
