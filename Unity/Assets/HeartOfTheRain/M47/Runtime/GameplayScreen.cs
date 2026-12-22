using System;
using System.Collections;
using HeartOfTheRain.M48;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HeartOfTheRain.M46;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using EnhancedTouchSupport = UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport;
#endif
namespace HeartOfTheRain.M47 {
    [DisallowMultipleComponent]
    public sealed partial class GameplayScreen:MonoBehaviour {
        public GameplayUIAssets uiAssets;[Min(1)]public int initialLevel=1;public bool showLevelIntro=true;public bool boardRecoil=true;public float playbackSpeed=1;
        public Sprite PlayerAvatar {get;set;}
        // Refill seed for the first load; 0 keeps the authored tileSeed (review
        // scenes, fixtures). The connected flow passes the attempt's seed.
        [NonSerialized] public uint initialSeed;
        // Exact authored configuration of a resumable pre-update attempt.
        // Its checkpoint and purchase receipt must retain this geometry.
        [NonSerialized] public LevelData RestoredLevelConfiguration;
        // While a launch or a paid tool's round trip is unresolved, Settings stays shut.
        [NonSerialized] public Func<bool> SettingsBlocked;
        // A server attempt can't release a fault only this device saw. Keep the player's board
        // by snapping to the model's settled state, once; a second fault ends as before.
        [NonSerialized] public bool RecoverFirstPresentationFault;bool presentationFaultRecovered;
        [NonSerialized] public HeartOfTheRain.App.Profile.LegacyLevelGraphics117 RestoredLevelGraphics;
        [NonSerialized] public int[] pendingStartingPowers;
        public string StartingPowerError {get;private set;}
        public bool InitializationComplete {get;private set;}
        int openingBatches;
        public int InitializationProgress=>openingBatches+(bank?.ResourceLoadProgress??0);
        public bool HasStartedWithPowers {get;private set;}
        readonly BoardGestureGate gestureGate=new BoardGestureGate();bool touchFrame;Vector2 pressScreenPoint;
        readonly BoardGestureBuffer pendingGesture=new BoardGestureBuffer();float inputStableAt;bool inputTail;
        bool preparing;Rect fittedSafe;int fittedWidth,fittedHeight;
        bool awaitingPlaybackPose,playbackPoseAnchor;double playbackPoseAt;
        M46Assets assets;GameplayHUD hud;GameplayFeedback feedback;SpriteRenderer backdrop;string uiHint="";bool resultShown;int previousMoves;
        const float FloorRevealSeconds=.22f;
        const float PhaseResourceTimeoutSeconds=8f;
        Material cabinetLightMaterial431;CoveredFloorVisual255 floorVisual;ConnectedSoil443 soil443;readonly HashSet<int> soilCleared443=new HashSet<int>();
        ConnectedFloorSurface407 connectedFloor;ConnectedGrassBed413 grassBed;SafeVisual416 safeVisual;EmeraldColumnVisual417 emeraldVisual;ActiveBoardVisual281 activeBoardVisual;readonly Dictionary<int,SpriteRenderer> floorCells=new Dictionary<int,SpriteRenderer>();
        readonly HashSet<int> floorShownKeys=new HashSet<int>(),floorNextKeys=new HashSet<int>();
        readonly Dictionary<int,float> floorRevealAt=new Dictionary<int,float>();readonly List<int> floorRevealDone=new List<int>();BoardSnapshot shownFloor;
        BoosterInventory inventory=new BoosterInventory();int boosterSelection=-1,sampleKind;BoardModel board;BoardPresentation presentation;M46AtlasBank bank;Camera view;Transform root;Material bodyMaterial,brightBoardMaterial,backdropMaterial;EffectMeshBatcher effects;
        readonly List<SpriteRenderer> pool=new List<SpriteRenderer>();readonly List<BoardStep> queue=new List<BoardStep>();
        sealed class RenderState {public Transform node;public bool enabled;public Sprite sprite;public Texture2D texture;public Material material;public int order=int.MinValue;public SpriteMaskInteraction mask;public Vector3 position,scale;public Quaternion rotation;public float angle=float.NaN;public Color color;public float glow=float.NaN;}
        readonly List<RenderState> renderStates=new List<RenderState>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [NonSerialized] public bool VerificationSkipWarmup;
        [NonSerialized] public bool VerificationSkipFastCache;
        [NonSerialized] public bool VerificationSkipCratePreparation;
        [NonSerialized] public bool VerificationUseLegacyDensityWork;
        // Same-APK control: draw effects through one SpriteRenderer each, as before checkpoint 60.
        [NonSerialized] public bool VerificationUseSpriteRenderersForEffects;
        bool verificationUseCheckpoint77Submission;
        public bool VerificationUseCheckpoint77Submission {
            get=>verificationUseCheckpoint77Submission;
            set {verificationUseCheckpoint77Submission=value;if(effects!=null)effects.VerificationUseCheckpoint77Submission=value;}
        }
        // The next player command throws, as an engine bug would.
        [NonSerialized] public bool VerificationFaultOnNextInput;
        [NonSerialized] public LevelData VerificationLevelOverride;
        [NonSerialized] public int VerificationRendererCapacity;
        [NonSerialized] public bool MeasureFrameCosts;
        [NonSerialized] public bool MeasureDetailedDrawCosts=true;
        [Serializable] public struct FrameCost {public int frame,poolCreated,spriteCreated,draws,crateDraws,meshQuads,meshes,geometryMisses,meshSlotsCreated;public string kind;public float clock,age;public double updateMs,renderMs,sampleMs,bodySampleMs,effectsSampleMs,sortMs,lookupMs,batchAddMs,batchUploadMs,spriteUpdateMs,bankEndMs,updateStartedWall,renderStartedWall,renderFinishedWall,updateFinishedWall;
            // Outer Render spans are disjoint. Legacy sample/per-draw costs are
            // nested inside them and must never be summed into this total again.
            public double outerSetupMs,outerSampleMs,outerBeginMs,outerDrawMs,outerDisableMs,outerUploadMs,outerEndCollectionsMs,outerBankEndMs,outerSelectionMs,outerSpanMs,outerWrapperResidualMs;
            public int gcMaxGeneration,gc0BeforeUpdate,gc1BeforeUpdate,gc2BeforeUpdate,gc0BeforeRender,gc1BeforeRender,gc2BeforeRender,gc0AfterRender,gc1AfterRender,gc2AfterRender,gc0AfterUpdate,gc1AfterUpdate,gc2AfterUpdate;
        }
        public FrameCost LastFrameCost {get;private set;}
        [Serializable] public struct CommandCost {public int frame,phases;public double buildMs,resourcePlanMs,nextMs,dependenciesMs,prefetchMs,totalMs;}
        public CommandCost LastCommandCost {get;private set;}
        public float VerificationPlaybackAge=>clock-started;
        public string VerificationPlaybackKind=>current==null?"idle":current.kind;
        public float VerificationPlaybackClock=>clock;
        public bool VerificationPreparing=>preparing;
        double sampleMilliseconds,lookupMilliseconds,batchAddMilliseconds,batchUploadMilliseconds,spriteUpdateMilliseconds,bankEndMilliseconds;int renderedCrates;
        double outerSetupMilliseconds,outerSampleMilliseconds,outerBeginMilliseconds,outerDrawMilliseconds,outerDisableMilliseconds,outerUploadMilliseconds,outerEndCollectionsMilliseconds,outerBankEndMilliseconds,outerSelectionMilliseconds,outerSpanMilliseconds;
        struct CollectionCounts {public int maximum,g0,g1,g2;}
        static CollectionCounts ReadCollections(){int maximum=GC.MaxGeneration;return new CollectionCounts{maximum=maximum,g0=GC.CollectionCount(0),g1=maximum>=1?GC.CollectionCount(1):-1,g2=maximum>=2?GC.CollectionCount(2):-1};}
        static double CloseOuterSpan(ref long cursor){long end=Stamp();double elapsed=Milliseconds(end-cursor);cursor=end;return elapsed;}
        static long Stamp()=>System.Diagnostics.Stopwatch.GetTimestamp();
        static double Milliseconds(long ticks)=>ticks*1000.0/System.Diagnostics.Stopwatch.Frequency;
#endif
        bool EffectBatchingEnabled {get{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return !VerificationUseSpriteRenderersForEffects;
#else
            return true;
#endif
        }}
        bool PresentationWarmupEnabled {get{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return !VerificationSkipWarmup;
#else
            return true;
#endif
        }}
        public int RendererPoolCount=>pool.Count;
        // Named for the checkpoint-44 crate repair; it now gates the
        // preparation of every obstacle family present on the board.
        bool CratePreparationEnabled {get{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return !VerificationSkipCratePreparation;
#else
            return true;
#endif
        }}
        public static int WarmRendererCapacity(int columns,int rows)=>Math.Max(400,columns*rows*5);
        public static int WarmRendererCapacity(int columns,int rows,BoardSnapshot snapshot)=>WarmRendererCapacity(columns,rows,snapshot,null);
        public static int WarmRendererCapacity(int columns,int rows,BoardSnapshot snapshot,IDictionary<string,DebrisProfile> profiles){
            int target=WarmRendererCapacity(columns,rows);
            // Each surviving layer sheds its fragments plus one accent. Include
            // every layer: successive power waves can overlap before earlier
            // debris leaves the screen. Crates shed four chips per surviving
            // layer and eight on the final one; the other families list their
            // pieces per HP layer in the debris profile.
            foreach(var p in snapshot.pieces){
                if(p.family=="crate"){target+=4*(Math.Max(1,p.hp)+1)+Math.Max(1,p.hp);continue;}
                DebrisProfile profile;if(p.family=="gem"||p.family=="power"||profiles==null||!profiles.TryGetValue(p.family,out profile))continue;
                for(int layer=1;layer<=Math.Max(1,p.hp);layer++){int pieces=0;foreach(var piece in profile.pieces)if(piece.beforeHP==layer)pieces++;target+=pieces+1;}
            }
            return target;
        }
        // 48 native sprites per preparation frame keeps a four-family board
        // (about 1,860 authored frames) under 40 frames behind the launch wait.
        const int ObstacleWarmBatch=48;
        LevelData LevelDataForLoad(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationLevelOverride!=null)return VerificationLevelOverride;
#endif
            if(RestoredLevelConfiguration!=null&&RestoredLevelConfiguration.globalLevel==levelIndex+1)return RestoredLevelConfiguration;
            return JsonUtility.FromJson<LevelData>(assets.levels[levelIndex].text);
        }
        MaterialPropertyBlock lightBlock;
        void Awake(){lightBlock=new MaterialPropertyBlock();}
        SpriteRenderer selection;Texture2D selectionTexture;Sprite selectionSprite;BoardStep current;BoardSnapshot idle;float clock,started,playbackDebt;const float MaxPlaybackDebt=.25f;int levelIndex,queueIndex,inject=-1;Cell selected,pressed;bool pause;string message="Swap adjacent gems. Tap a selected power-up to activate it.";
        bool hintsEnabled=true,startingCreationPending;
        TurnResult openingBloomPlayback;
        readonly HeartOfTheRain.App.Settings.IdleHintGate hintGate=new HeartOfTheRain.App.Settings.IdleHintGate();
        readonly SpriteRenderer[] hintSprites=new SpriteRenderer[2];Cell[] hintCells;
        bool cameraLesson,cameraHintChecked;
        Cell[] cameraHint;
        public void BeginCameraLesson(){cameraLesson=true;ResetHint();}
        public bool HintsEnabled {get{return hintsEnabled;}set{hintsEnabled=value;ResetHint();}}
        void ResetHint(){hintGate.Reset();hintCells=null;cameraHintChecked=false;cameraHint=null;foreach(var sr in hintSprites)if(sr)sr.enabled=false;}
        void UpdateHint()
        {
            bool cartLesson=board.MillCartOpeningPending;
            bool eligible=(hintsEnabled||cartLesson||cameraLesson)&&!EarlyMatchActive&&!board.LaserOpeningPending442&&!board.OpeningAtlasPending&&!board.OpeningHammerPending&&!board.GuidedOpeningRamPending&&!board.GuidedOpeningAxePending&&CanAct&&(cartLesson||selected==null)&&pressed==null&&boosterSelection<0;
            if(!eligible){ResetHint();return;}
            if(cameraLesson&&!cameraHintChecked)
            {
                cameraHint=board.CameraLessonHint();
                cameraHintChecked=true;
                if(cameraHint==null)cameraLesson=false;
            }
            if(cartLesson)hintCells=board.Level.millCartOpeningSwap;
            else if(cameraHint!=null)hintCells=cameraHint;
            else if(hintsEnabled&&hintGate.Tick(Time.unscaledDeltaTime,true))
            {
                var swaps=board.LegalSwaps();
                if(swaps.Count>0)hintCells=swaps[0];
                else {var p=board.Pieces.Values.FirstOrDefault(board.CanActivatePower);if(p!=null)hintCells=new[]{new Cell(p.x,p.y)};}
            }
            if(hintCells==null)return;
            for(int i=0;i<hintCells.Length;i++)
            {
                if(!hintSprites[i]){var sr=Make("Idle hint",14);sr.sprite=selectionSprite;sr.transform.localScale=Vector3.one*(.97f/selectionSprite.bounds.size.x);hintSprites[i]=sr;}
                hintSprites[i].enabled=true;hintSprites[i].transform.localPosition=Position(hintCells[i].x,hintCells[i].y);
                hintSprites[i].color=new Color(1,1,1,.55f+.3f*Mathf.Sin(Time.unscaledTime*4));
            }
        }
        public BoardModel Model=>board;public bool Busy=>current!=null||preparing||StartupPending79||openingBloomPlayback!=null;
        public BoosterInventory SharedToolInventory {get;set;}
        public Action<BoosterKind> ToolPurchaseRequested {get;set;}
        public Func<BoosterKind,int,int,bool> CommitToolSpend {get;set;}
        // The spend went to the server and this tool retries when it confirms. That first
        // refusal is not a failure, so it shows no error text and plays no invalid sound.
        public bool ToolSpendDeferred {get;set;}
        public event Action<TurnResult> ModelTurnAccepted;
        public bool ReviewInputBlocked {get;set;}
        public bool ManualPlaytestProtected {get;set;}
        public uint CurrentSeed {get;private set;}
        public bool Ready=>board!=null&&hud!=null;
        public bool Paused=>pause;
        public bool CanAct=>InteractionGate.CanAct(Ready,Busy,pause,ReviewInputBlocked||(hud!=null&&hud.IsBlocking),board==null?"":board.Status);
        bool CanBuffer=>Ready&&Busy&&!StartupPending79&&current!=null&&(current.kind=="gravity"||current.kind=="powerFall"||current.kind=="settled")&&!preparing&&!pause&&!ReviewInputBlocked&&!hud.IsBlocking&&board.Status=="Playing"&&inputTail&&boosterSelection<0&&inject<0&&!pendingGesture.HasPending&&clock-started>=inputStableAt;
        public int CurrentLevel=>levelIndex+1;
        // Reuse the board bank and its lifetime: introductions show actual obstacles,
        // including unopened pods/cabinets, rather than their collected reward icons.
        public Sprite ObstacleIntroductionSprite(string key)=>key=="soil_cell"&&board!=null&&ConnectedSoil443.EnabledFor(board.Level)?floorVisual?.Tile:key=="emeraldSleeve419"&&emeraldVisual!=null?emeraldVisual.SleeveIcon:key=="emeraldIcon"&&emeraldVisual!=null?emeraldVisual.Icon:key=="safeLocked"&&safeVisual!=null?safeVisual.Preview:key=="violet_1"&&grassBed!=null?grassBed.Icon:key=="coveredFloor"?floorVisual?.Tile:bank==null?null:bank.Get(new DrawSprite{bank="body",key=key});
        public int ActiveSpriteCount {get;private set;}
        public int CachedSpriteCount=>bank==null?0:bank.SpriteCount;
        public int CachedTextureCount=>bank==null?0:bank.TextureCount;
        public long CachedTextureBytes=>bank==null?0:bank.TextureBytes;
        public int SynchronousTextureLoads=>bank==null?0:bank.SynchronousLoads;
        public int HistoryCount=>presentation==null?0:presentation.history.Count;
        public event Action<int> LevelLoaded;
        public event Action<string> LevelLeaving;
        public event Action<PlayerActionRecord> PlayerActionCompleted;
        public Func<bool> BeforePlayerCommand;
        public BoardCheckpoint pendingCheckpoint;
        public bool DeferTerminalPresentation;
        public event Action<BoardStep> StepStarted;
        public event Action<string> TurnSettled;
        void OnEnable(){
            SubscribeStartupCamera79();
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Enable();
#endif
            gestureGate.Interrupt();
        }
        void OnDisable(){UnsubscribeStartupCamera79();pendingGesture.Clear();CancelPointer();if(hud)hud.SetBoosterFocus(-1,null,default);
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Disable();
#endif
        }
        void CancelPointer(){
            ResetHint();pressed=null;selected=null;
            if(boosterSelection>=0)uiHint="";
            boosterSelection=-1;gestureGate.Interrupt();
        }
        void OnApplicationFocus(bool focused){if(!focused){pendingGesture.Clear();CancelPointer();if(Ready&&!ReviewInputBlocked){if(!hud.IsBlocking)hud.ShowPause();else SetPause(true);}}}
        void Start(){Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Screen.orientation=ScreenOrientation.Portrait;assets=uiAssets==null?null:uiAssets.boards;if(assets==null){Debug.LogError("Assign the supplied M46Assets.asset.");enabled=false;return;}bank=new M46AtlasBank(assets);RetainHudTextures();var cameraObject=new GameObject("M46 Review Camera");cameraObject.transform.SetParent(transform,false);view=cameraObject.AddComponent<Camera>();view.orthographic=true;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.055f,.09f,.14f);view.transform.localPosition=new Vector3(0,0,-10);bodyMaterial=new Material(uiAssets.bodyShader!=null?uiAssets.bodyShader:Shader.Find("Sprites/Default"));feedback=gameObject.AddComponent<GameplayFeedback>();feedback.assets=uiAssets;hud=gameObject.AddComponent<GameplayHUD>();hud.assets=uiAssets;hud.feedback=feedback;hud.PlayerAvatar=PlayerAvatar;hud.BoosterPressed=SelectBooster;hud.PauseChanged=SetPause;hud.RetryPressed=()=>Load(levelIndex,0,"retry");hud.ContinuePressed=()=>Load(Mathf.Min(assets.levels.Length-1,levelIndex+1),0,"continue");hud.Build();
            brightBoardMaterial=uiAssets.boardSurfaceShader!=null?new Material(uiAssets.boardSurfaceShader):bodyMaterial;
            backdropMaterial=uiAssets.backdropShader!=null?new Material(uiAssets.backdropShader):bodyMaterial;
            var bg=new GameObject("Courtyard background");bg.transform.SetParent(transform,false);backdrop=bg.AddComponent<SpriteRenderer>();backdrop.sprite=uiAssets.Get("Gameplay_Backdrop");backdrop.sortingOrder=-100;backdrop.sharedMaterial=backdropMaterial;
            var listener=cameraObject.AddComponent<AudioListener>();if(FindObjectsByType<AudioListener>(UnityEngine.FindObjectsSortMode.InstanceID).Length>1)listener.enabled=false;
            Load(initialLevel-1,initialSeed);}
        void RetainHudTextures(){
            if(uiAssets==null||uiAssets.sprites==null)return;
            foreach(var binding in uiAssets.sprites)if(binding!=null&&binding.sprite!=null)bank.RetainExternalTexture(binding.sprite.texture);
            if(PlayerAvatar)bank.RetainExternalTexture(PlayerAvatar.texture);
        }
        public void Load(int index,uint replaySeed=0,string reason="external"){
            LevelLeaving?.Invoke(reason);CancelStartup79(true);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            startupQueue79=Array.Empty<BoardStep>();startupResources79=null;
#endif
            pendingGesture.Clear();cameraLesson=false;lessonFrom=lessonTo=null;hammerStage=0;ResetHint();gestureGate.Interrupt();touchFrame=false;
            StopAllCoroutines();powerPreparationOwner=null;powerPreparationGeometry=null;queuePresentationPrefetches=0;preparing=false;if(root!=null)root.gameObject.SetActive(false);if(board!=null){bank.Dispose();bank=new M46AtlasBank(assets);RetainHudTextures();}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bank.VerificationSkipCachedLookup=VerificationSkipFastCache;
#endif
            feedback.ResetFeedback();hud.Close(false);hud.ResetOpeningAtlasTutorial441();hud.ResetOpeningRamTutorial425();hud.ResetOpeningAxeTutorial432();resultShown=false;uiHint="";
            inventory=SharedToolInventory??new BoosterInventory();boosterSelection=-1;levelIndex=Mathf.Clamp(index,0,assets.levels.Length-1);queue.Clear();queueIndex=0;current=null;clock=0;started=0;playbackDebt=0;pause=false;inject=-1;selected=null;pressed=null;awaitingPlaybackPose=playbackPoseAnchor=false;
            ResetCommandPreparation();
            if(PresentationWarmupEnabled){
                for(int i=0;i<pool.Count;i++){var sr=pool[i];sr.enabled=false;sr.sprite=null;sr.SetPropertyBlock(null);sr.transform.SetParent(transform,false);
                    renderStates[i]=new RenderState{node=sr.transform,position=new Vector3(float.PositiveInfinity,0,0),rotation=new Quaternion(0,0,0,0),mask=(SpriteMaskInteraction)(-1)};}
            }else {pool.Clear();renderStates.Clear();}
            if(effects!=null){effects.Dispose();effects=null;}
            if(soil443!=null){soil443.Dispose();soil443=null;}soilCleared443.Clear();if(connectedFloor!=null){connectedFloor.Dispose();connectedFloor=null;}if(floorVisual!=null){floorVisual.Dispose();floorVisual=null;}if(activeBoardVisual!=null){activeBoardVisual.Dispose();activeBoardVisual=null;}floorCells.Clear();floorShownKeys.Clear();floorNextKeys.Clear();floorRevealAt.Clear();floorRevealDone.Clear();shownFloor=null;hud.CoveredFloorGoalIcon=null;hud.VioletGoalIcon=null;hud.EmeraldGoalIcon=null;hud.GuardianSealGoalIcon442=null;if(emeraldVisual!=null){emeraldVisual.Dispose();emeraldVisual=null;}if(safeVisual!=null){safeVisual.Dispose();safeVisual=null;}if(grassBed!=null){grassBed.Dispose();grassBed=null;}
            if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}root=new GameObject("Live board").transform;root.SetParent(transform,false);
            foreach(var sr in pool)sr.transform.SetParent(root,false);
            var paletteDefinition402=LevelDataForLoad();board=pendingCheckpoint==null?new BoardModel(RegularTiles402.Upgrade(paletteDefinition402),replaySeed):BoardModel.FromGameplayCheckpoint402(paletteDefinition402,pendingCheckpoint);pendingCheckpoint=null;StartingPowerError=null;HasStartedWithPowers=false;openingBloomPlayback=null;if(pendingStartingPowers!=null){string grantError;HasStartedWithPowers=board.TryPlaceStartingPowers(pendingStartingPowers,out grantError,out openingBloomPlayback);if(!HasStartedWithPowers)StartingPowerError=grantError;pendingStartingPowers=null;}CurrentSeed=replaySeed==0?(uint)Math.Max(1,board.Level.tileSeed):replaySeed;idle=openingBloomPlayback?.steps[0].before??board.Snapshot();presentation=new BoardPresentation{columns=board.Level.columns,rows=board.Level.rows,SoilClear443=board.Level.soilClearVersion443==1,EggScatter453=(board.Level.globalLevel==41||board.Level.globalLevel==42||board.Level.globalLevel==43||board.Level.globalLevel==44||board.Level.globalLevel==45||board.Level.globalLevel==49||board.Level.globalLevel==50||board.Level.UsesReferenceCampaign)&&board.Level.fallingEggs,EggBedTransport455=board.Level.eggBedTransportVersion455==1,EmeraldBank451=board.Level.emeraldBankVersion451==1,laserPowerBarriers=board.Level.laserPowerBarriers,GuardianSeal442=board.Level.guardianSealVersion442==1,GuardianRight452=board.Level.guardianRayDirection452==1,EmeraldPayload422=EmeraldColumnVisual417.EnabledPayload422(board.Level),EmeraldVertical421=EmeraldColumnVisual417.EnabledVertical421(board.Level),EmeraldSingleSleeve=board.Level.FloorRevealedByEmerald,EmeraldSlate428=EmeraldColumnVisual417.EnabledSlate428(board.Level),EmeraldMixed419=EmeraldColumnVisual417.EnabledMixed419(board.Level),EmeraldBars418=EmeraldColumnVisual417.EnabledHorizontal418(board.Level),EmeraldReverse440=board.Level.globalLevel==28&&board.Level.floorTransportVersion==2,EmeraldSoilBars444=EmeraldColumnVisual417.EnabledSoilBars444(board.Level),EmeraldColumns417=EmeraldColumnVisual417.EnabledFor(board.Level),CabinetColors431=board.Level.cabinetColorVersion==1,VaultTwenty430=board.Level.globalLevel==20&&SafePresentation416.EnabledFor(board.Level),GrassViolets413=ConnectedGrassBed413.EnabledFor(board.Level),FlowerGrass447=ConnectedGrassBed413.StartsWithFlowers(board.Level),SpiritRefill439=board.Level.spiritRefillVersion==1||board.Level.FloorRevealedByEmerald};if(board.Goals.ContainsKey("floor")||board.Level.obstacles.Any(o=>o.family=="safe")){floorVisual=new CoveredFloorVisual255(board.Level,includeBoardGraphics:false);if(board.Goals.ContainsKey("floor"))hud.CoveredFloorGoalIcon=floorVisual.Tile;}startingCreationPending=openingBloomPlayback==null&&HasStartedWithPowers&&idle.pieces.Any(p=>p.family=="power");foreach(var p in assets.debrisProfiles){var profile=JsonUtility.FromJson<DebrisProfile>(p.metadata.text);foreach(var piece in profile.pieces){if(piece.scaleMultiplier<=0)piece.scaleMultiplier=1;if(piece.spinMultiplier<=0)piece.spinMultiplier=1;}presentation.profiles.Add(p.family,profile);}
            bank.ConfigureChapterTwoReference(board.Level.chapterTwoReferenceVersion==1);
            presentation.ConfigureFrostWalls(board.Level);
            presentation.ConfigureRainKeys(board.Level);
            presentation.ConfigureChapterNine(board.Level);
            presentation.ConfigureBloomBeds(board.Level);
            presentation.WatchLanternReferenceCatch = board.Level.UsesChapterFourReferenceRules;
            presentation.GuardianFacingRight = board.Level.GuardianFacesRight;
            presentation.TurtleRoll51=board.Level.turtleRollVersion==1;
            presentation.RetireShellClearedObstacles = board.Level.globalLevel >= 73 && board.Level.UsesTurtleRoll;
            presentation.TurtleRemovalFamilyAtContact = board.Level.globalLevel switch
            {
                60 => "egg",
                64 => "pumpkin",
                67 => "crate",
                _ => null
            };
            bank.ConfigureTurtle51(presentation.TurtleRoll51);
            presentation.ReferenceChapterTwo=board.Level.chapterTwoReferenceVersion==1;
            presentation.ConfigureGapTransit(board.Level);
            presentation.FallingKnightBank=board.Level.referenceKnightReserve>0;
            presentation.StrongObstacleFeedback=board.Level.UsesChapterFourReferenceRules;
            presentation.ChapterEightGeneratorEffects = board.Level.UsesChapterEightObstacles;
            presentation.CameraBindingPresentationEnabled=board.Level.cameraBindingVersion==1;
            int globalLevel = board.Level.globalLevel;
            presentation.SyrupBottleDischargeEffects = presentation.ReferenceChapterTwo && board.Level.UsesTimedSyrupDischarge;
            presentation.SyrupBottleDamageEffects = presentation.SyrupBottleDischargeEffects && globalLevel >= 72;
            presentation.ConcealedPumpkinReveal69 = presentation.ReferenceChapterTwo && board.Level.globalLevel == 69;
            presentation.ReferenceEmeraldVisual417=EmeraldColumnVisual417.EnabledReference(board.Level);
            if(presentation.ReferenceChapterTwo&&board.Level.obstacles.Any(obstacle=>obstacle.family=="violet"))presentation.EggBedTransport455=true;
            presentation.ReferenceVaultAt = board.Level.VaultAt;
            presentation.ReferenceVaultDoorMesh = SafePresentation416.ReferenceVault(board.Level);
            presentation.ChapterEightVaultEffects = board.Level.UsesChapterEightObstacles && board.Level.obstacles.Any(o => o.family == "referencevault");
            presentation.ChapterEightPumpkinEffects = board.Level.UsesChapterEightObstacles && board.Goals.ContainsKey("pumpkin");
            presentation.ChapterEightReservoirEffects = board.Level.UsesChapterEightObstacles && board.Goals.ContainsKey("riverfish");
            hud.ReferenceObstacleIcons=board.Level.chapterTwoReferenceVersion==1;
            hud.TurtleIcons51=presentation.TurtleRoll51;
            hud.MillCartGoalIcon=presentation.TurtleRoll51?M46AtlasBank.ChapterTwoGoalSprite("turtle_1"):board.Level.chapterTwoReferenceVersion==1?M46AtlasBank.ChapterTwoGoalSprite("armadillo_1"):null;
            if(hud.MillCartGoalIcon)bank.RetainExternalTexture(hud.MillCartGoalIcon.texture);
            foreach(var goal in board.Goals.Keys)
            {
                string artKey=GameplayHUD.GoalSprite(goal);
                if(!M46AtlasBank.ChapterThreeArt(artKey))continue;
                var icon=uiAssets.Get(artKey);
                if(icon)bank.RetainExternalTexture(icon.texture);
            }
            if (board.Goals.ContainsKey("pumpkin")) {
                // The HUD can reuse this icon after a retry resets the board texture cache.
                var pumpkinIcon = uiAssets.Get(GameplayHUD.GoalSprite("pumpkin"));
                if (pumpkinIcon) bank.RetainExternalTexture(pumpkinIcon.texture);
            }
            if (board.Goals.ContainsKey("camera")) {
                // The HUD keeps the intact icon through all four board damage stages.
                var cameraIcon = uiAssets.Get(GameplayHUD.GoalSprite("camera"));
                if (cameraIcon) bank.RetainExternalTexture(cameraIcon.texture);
            }
            if (board.Goals.ContainsKey("syrupbottle")) {
                var bottleIcon = uiAssets.Get(GameplayHUD.GoalSprite("syrupbottle"));
                if (bottleIcon) bank.RetainExternalTexture(bottleIcon.texture);
            }
            if(board.Level.obstacles.Any(o=>o.family=="laser")){
                var laserDebris=Resources.Load<TextAsset>("HOTR_Laser342/Laser_Debris");
                if(laserDebris==null)throw new InvalidOperationException("Laser debris profile is missing");
                presentation.profiles["laser"]=JsonUtility.FromJson<DebrisProfile>(laserDebris.text);
            }
            presentation.PrepareDebrisGeometry();
            // Unmasked collection flights can reach the HUD; keep the effect batch bounds generous for those routes.
            effects=new EffectMeshBatcher(root,assets.effectsMaterial,new Bounds(Vector3.zero,new Vector3(board.Level.columns+16,board.Level.rows+20,2)));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            effects.VerificationUseCheckpoint77Submission=verificationUseCheckpoint77Submission;
            presentation.VerificationUseLegacyDensityWork=VerificationUseLegacyDensityWork;presentation.MeasureSamplingCosts=MeasureFrameCosts;presentation.VerificationUseCheckpoint76Sampling=verificationUseCheckpoint76Sampling;
#endif
            var oldGraphics=RestoredLevelGraphics!=null&&RestoredLevelGraphics.level==board.Level.globalLevel?RestoredLevelGraphics:null;
            var surface=Make("Board surface",0);
            var maskObject=new GameObject("Active-cell mask");
            maskObject.transform.SetParent(root,false);
            var mask=maskObject.AddComponent<SpriteMask>();
            if(oldGraphics!=null){
                surface.sprite=bank.BoardSurface(levelIndex,oldGraphics.surface,oldGraphics.width,oldGraphics.height);
                surface.sharedMaterial=brightBoardMaterial;
                mask.sprite=bank.BoardMask(levelIndex,oldGraphics.mask,oldGraphics.width,oldGraphics.height);
            }else{
                activeBoardVisual=new ActiveBoardVisual281(board.Level);
                surface.sprite=activeBoardVisual.Surface;
                surface.sharedMaterial=bodyMaterial;
                mask.sprite=activeBoardVisual.Mask;
            }
            mask.isCustomRangeActive=true;
            mask.frontSortingOrder=60;
            mask.backSortingOrder=5;
            if(EmeraldColumnVisual417.EnabledPayload422(board.Level)){emeraldVisual=new EmeraldColumnVisual417(board.Level,root,false,false,false,true);hud.EmeraldGoalIcon=emeraldVisual.Icon;}
            if(EmeraldColumnVisual417.EnabledSlate428(board.Level)){emeraldVisual=new EmeraldColumnVisual417(board.Level,root,false,false,false,false,true);hud.EmeraldGoalIcon=emeraldVisual.Icon;}
            if(EmeraldColumnVisual417.EnabledVertical421(board.Level)){emeraldVisual=new EmeraldColumnVisual417(board.Level,root,false,false,true);hud.EmeraldGoalIcon=emeraldVisual.Icon;}
            if(EmeraldColumnVisual417.EnabledMixed419(board.Level)){emeraldVisual=new EmeraldColumnVisual417(board.Level,root,false,true);hud.EmeraldGoalIcon=emeraldVisual.Icon;}if(EmeraldColumnVisual417.EnabledHorizontal418(board.Level)){emeraldVisual=new EmeraldColumnVisual417(board.Level,root,true);hud.EmeraldGoalIcon=emeraldVisual.Icon;}if(EmeraldColumnVisual417.EnabledFor(board.Level)){emeraldVisual=new EmeraldColumnVisual417(board.Level,root);hud.EmeraldGoalIcon=emeraldVisual.Icon;}if(SafePresentation416.EnabledFor(board.Level)){safeVisual=new SafeVisual416(board.Level,root);}if(ConnectedGrassBed413.EnabledFor(board.Level)){grassBed=new ConnectedGrassBed413(board.Level,root);hud.VioletGoalIcon=grassBed.Icon;}if(ConnectedFloorSurface407.EnabledFor(board.Level))connectedFloor=new ConnectedFloorSurface407(board.Level,root);
            else if(ConnectedSoil443.EnabledFor(board.Level))soil443=new ConnectedSoil443(board.Level,root);
            else if(board.Goals.ContainsKey("floor"))foreach(int key in board.Active.OrderBy(k=>k)){int x=key%board.Level.columns,y=key/board.Level.columns;var cell=Make("Floor "+x+"/"+y,2);cell.sprite=floorVisual.Tile;cell.sharedMaterial=bodyMaterial;cell.transform.localPosition=Position(x,y);cell.enabled=false;floorCells.Add(key,cell);}
            // These reference meshes share resource textures with the sprite cache,
            // but their direct material draws never touch the cache's LRU clock.
            if(SafePresentation416.ReferenceVault(board.Level))bank.RetainExternalTexture(safeVisual.Preview.texture);
            if(board.Level.chapterTwoReferenceVersion==1&&grassBed!=null)bank.RetainExternalTexture(grassBed.FlowerTexture447);
            foreach(var exit in board.Level.deliveryExits??new Cell[0]){var sr=Make("Jar exit",4);sr.sprite=bank.Whole("exit",assets.exitMarker,.78f,true);sr.transform.localPosition=Position(exit.x,exit.y-.39f);}
            selection=Make("Selected cell",14);selectionSprite=uiAssets.Get("Board_SelectionArt")??uiAssets.Get("Focus_Cell");selection.sprite=selectionSprite;selection.color=Color.white;selection.transform.localScale=Vector3.one*(.94f/selectionSprite.bounds.size.x);selection.enabled=false;
            CreateSafeCounter();
            if(board.Level.guardianSealVersion442==1){
                var guardianIcon=M46AtlasBank.GuardianGoalSprite();
                if(guardianIcon)bank.RetainExternalTexture(guardianIcon.texture);
                hud.GuardianSealGoalIcon442=guardianIcon;
            }
            openingBatches=0;InitializationComplete=false;previousMoves=board.Moves;fittedWidth=-1;Fit();Render();UpdateSafeCounter();UpdateHUD();preparing=true;StartCoroutine(PrepareLevel());
        }
        IEnumerator PrepareLevel(){
            BeginStartupWarmup79();
            yield return bank.Prewarm(bank.CommonResources(idle,board.Level.activeColors));
            if(bank.LoadError==null&&board.Level.guardianSealVersion442==1)yield return bank.Prewarm(new[]{"HOTR_Guardian442/Guardian_HP1","HOTR_Guardian442/Guardian_HP2","HOTR_Guardian442/Guardian_HP3","HOTR_Guardian442/Guardian_Fragment","HOTR_Guardian442/Guardian_AbsorbBurst_R2"});
            if(bank.LoadError==null&&ConnectedGrassBed413.StartsWithFlowers(board.Level))yield return bank.Prewarm(new[]{"HOTR_Flowers447/Petal"});
            if(bank.LoadError==null&&startingCreationPending){var visual=new BoardStep{before=idle,after=idle};visual.created.AddRange(idle.pieces.Where(p=>p.family=="power"));yield return bank.Prewarm(bank.RequiredResources(new[]{visual}));}
            if(bank.LoadError!=null){StartingPowerError=bank.LoadError;uiHint="Unable to load effects. Restart this level.";InitializationComplete=true;hud.ShowPause();yield break;}
            yield return bank.PrewarmPowerReadiness(board);
            if(PresentationWarmupEnabled){
                yield return TrackOpeningBatches(bank.WarmCommonFrames());
                if(CratePreparationEnabled)yield return TrackOpeningBatches(bank.WarmObstacleFrames(idle,ObstacleWarmBatch,board.Level.UsesChapterNineObstacles));
                yield return TrackOpeningBatches(WarmRenderers());
                yield return TrackOpeningBatches(effects.Prepare(bank.CachedEffectSpritesSnapshot(EffectMeshBatcher.PreparedGeometryLimit)));
            }
            preparing=false;InitializationComplete=true;if(showLevelIntro)hud.ShowIntro(board.Level.globalLevel,idle.goals,board.Level.introductionTitle,board.Level.introductionInstruction);LevelLoaded?.Invoke(CurrentLevel);
        }
        // These finite routines yield after preparing a batch of sprites, renderers or mesh geometry.
        // Resource waits report actual request progress separately.
        IEnumerator TrackOpeningBatches(IEnumerator work){
            while(work.MoveNext()){
                openingBatches++;
                yield return work.Current;
            }
            openingBatches++;
        }
        IEnumerator WarmRenderers(){
            int target=CratePreparationEnabled?WarmRendererCapacity(board.Level.columns,board.Level.rows,idle,presentation.profiles):WarmRendererCapacity(board.Level.columns,board.Level.rows),batch=0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            target=Math.Max(target,VerificationRendererCapacity);
#endif
            while(pool.Count<target){var sr=Make("Sampled sprite",10);sr.enabled=false;pool.Add(sr);renderStates.Add(new RenderState{node=sr.transform});if(++batch==16){if(CratePreparationEnabled)presentation.ReserveDrawCapacity(pool.Count);batch=0;yield return null;}}
            if(CratePreparationEnabled)presentation.ReserveDrawCapacity(pool.Count);
        }
        Vector3 Position(float x,float y){return new Vector3(x-(board.Level.columns-1)*.5f,y-(board.Level.rows-1)*.5f,0);}
        SpriteRenderer Make(string label,int order){var go=new GameObject(label);go.transform.SetParent(root,false);var sr=go.AddComponent<SpriteRenderer>();sr.sharedMaterial=assets.effectsMaterial;sr.sortingOrder=order;return sr;}
        void Fit(){var safe=Screen.safeArea;if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,Screen.width,Screen.height);if(safe==fittedSafe&&Screen.width==fittedWidth&&Screen.height==fittedHeight)return;fittedSafe=safe;fittedWidth=Screen.width;fittedHeight=Screen.height;var layout=ReviewLayout.ComputeForGameplay(safe.width,safe.height,board.Level.columns,board.Level.rows);float h=layout.height,cell=layout.cell;float safeHalfHeight=h/(2*cell),aspect=safe.width/safe.height;
            // Clear and paint the whole display without moving the board or its input coordinates.
            var full=FullDisplayBoardView.Compute(Screen.width,Screen.height,safe,safeHalfHeight,20/cell);
            view.rect=new Rect(0,0,1,1);view.orthographicSize=full.halfHeight;view.transform.localPosition=new Vector3(full.center.x,full.center.y,-10);
            // Off-board effects keep their approved safe-area exit bounds.
            presentation.bottom=(board.Level.rows-1)*.5f+20/cell-safeHalfHeight;presentation.left=(board.Level.columns-1)*.5f-safeHalfHeight*aspect;presentation.right=(board.Level.columns-1)*.5f+safeHalfHeight*aspect;
            if(backdrop!=null){backdrop.transform.localPosition=new Vector3(full.center.x,full.center.y,1);backdrop.transform.localScale=new Vector3(2*full.halfHeight*Screen.width/Screen.height/backdrop.sprite.bounds.size.x,2*full.halfHeight/backdrop.sprite.bounds.size.y,1);}}
        void Enqueue(IEnumerable<BoardStep> steps){
            if(TryEnqueueStartup79(ref steps))return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long commandStamp=MeasureFrameCosts?Stamp():0;
#endif
            queue.AddRange(BoardPlayback.Build(steps,board.Level));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            double buildMs=MeasureFrameCosts?Milliseconds(Stamp()-commandStamp):0;long resourcePlanStamp=MeasureFrameCosts?Stamp():0;
#endif
            PrepareCommandResources();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            startupQueue79=queue.ToArray();startupResources79=commandResourcePlan;
            double resourcePlanMs=MeasureFrameCosts?Milliseconds(Stamp()-resourcePlanStamp):0;long nextStamp=MeasureFrameCosts?Stamp():0;
#endif
            awaitingPlaybackPose=queue.Count>queueIndex;playbackPoseAnchor=false;selected=null;pressed=null;Next();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            double nextMs=MeasureFrameCosts?Milliseconds(Stamp()-nextStamp):0;long dependencyStamp=MeasureFrameCosts?Stamp():0;
#endif
            var resources=WholeQueueResources();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            double dependenciesMs=MeasureFrameCosts?Milliseconds(Stamp()-dependencyStamp):0;long prefetchStamp=MeasureFrameCosts?Stamp():0;
#endif
            StartCoroutine(PrefetchQueuePresentation(resources));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)LastCommandCost=new CommandCost{frame=Time.frameCount,phases=queue.Count,buildMs=buildMs,resourcePlanMs=resourcePlanMs,nextMs=nextMs,dependenciesMs=dependenciesMs,prefetchMs=Milliseconds(Stamp()-prefetchStamp),totalMs=Milliseconds(Stamp()-commandStamp)};
#endif
        }
        IEnumerator PrepareQueue()=>PreparePhaseResources(null,PhaseResourceTimeoutSeconds);
        IEnumerator PreparePhaseResources(Func<IEnumerator> loadOverride,float timeoutSeconds){
            var owner=board;var resources=bank;preparing=true;uiHint="";
            HashSet<string> paths=null;
            IEnumerator prewarm=null;
            Exception failure=null;
            try{
                if(loadOverride==null){paths=CurrentPhaseResources();prewarm=resources.Prewarm(paths);}
                else prewarm=loadOverride();
            }catch(Exception error){failure=error;}
            float waiting=0;
            try{
                while(failure==null&&owner==board&&resources==bank){
                    bool pending;
                    try{pending=prewarm.MoveNext();}
                    catch(Exception error){failure=error;break;}
                    if(!pending)break;
                    if(waiting>=timeoutSeconds){failure=new TimeoutException("Timed out preparing gameplay effect textures");break;}
                    // Prewarm polls Unity asset requests once per frame. Keep
                    // this owner in charge of the wait and its playing-time budget.
                    yield return null;
                    if(!pause)waiting+=Mathf.Min(Time.unscaledDeltaTime,.25f);
                }
            }finally{
                try{(prewarm as IDisposable)?.Dispose();}
                catch(Exception error){if(failure==null)failure=error;}
            }
            // A late resource completion belongs only to the board/bank that requested it.
            if(owner!=board||resources!=bank)yield break;
            if(failure==null&&resources.LoadError!=null)failure=new InvalidOperationException(resources.LoadError);
            if(failure==null&&paths!=null&&!resources.Ready(paths))failure=new InvalidOperationException("Gameplay effect textures are still unavailable after preparation");
            if(failure!=null){FailTurnPresentation(failure,owner);yield break;}
            preparing=false;
            if(current==null){
                try{Next();}
                catch(Exception error) when(OwnsPendingPresentation(owner)){FailTurnPresentation(error,owner);}
            }
        }
        void Next(){
            var completed=current;
            if(completed!=null){idle=completed.after;RecordAcceptedSwapTransition79(completed);}
            if(queueIndex>=queue.Count){
                if(HoldStartupTail79())return;
                ClearAcceptedSwap79();
                current=null;idle=board.Snapshot();queue.Clear();queueIndex=0;ClearCommandResources();
                if(completed==null||completed.kind!="reject")TurnSettled?.Invoke(board.Status);
                message=board.Status=="Playing"?"Ready Â· "+board.Moves+" moves remaining":board.Status;
                return;
            }
            if(!bank.Ready(CurrentPhaseResources())){
                current=null;if(!preparing)StartCoroutine(PrepareQueue());return;
            }
            current=queue[queueIndex++];
            if(acceptedSwap79!=null&&!ReferenceEquals(current,acceptedSwap79))acceptedPhaseBegan79=true;
            inputStableAt=BoardPlayback.InputStableAt(current);inputTail=true;
            for(int i=queueIndex;i<queue.Count;i++)if(queue[i].kind!="settled"){inputTail=false;break;}
            started=clock;presentation.Add(current,started);message=current.label;
            feedback.Begin(current);feedback.Sample(0);StepStarted?.Invoke(current);
        }
        void Accept(TurnResult result){var owner=board;if(!result.accepted){uiHint=result.reason;feedback.Play("ui_invalid",.65f);return;}ModelTurnAccepted?.Invoke(result);if(owner!=board)return;YieldStartupWarmupToTurn79();uiHint="";
            // The model has already moved. A playback build fault must resync the screen and release
            // input through the presentation-fault path instead of escaping Update with stale steps queued.
            try{Enqueue(result.steps);}catch(Exception error) when(owner==board){FailTurnPresentation(error,owner);}}
        void AcceptPlayer(TurnResult result,string kind,int x,int y,int toX=-1,int toY=-1,int booster=-1){
            var owner=board;PlayerActionCompleted?.Invoke(new PlayerActionRecord{kind=kind,x=x,y=y,toX=toX,toY=toY,booster=booster,accepted=result.accepted,reason=result.reason});
            if(owner==board)Accept(result);
        }
        // Every player command runs through one guard: an exception is an engine
        // fault, diagnosed here and settled by the flow without a life charge
        // instead of leaving a half-mutated board accepting input.
        TurnResult Command(Func<TurnResult> run){
            if(BeforePlayerCommand!=null&&!BeforePlayerCommand())return new TurnResult{reason="Save unavailable"};
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationFaultOnNextInput){VerificationFaultOnNextInput=false;throw new InvalidOperationException("Verification engine fault");}
#endif
            return run();
        }
        void Fault(Exception e,string kind){
            Debug.LogException(e,this);board.RecordFault(kind+": "+e.GetType().Name+": "+e.Message);
            uiHint="";selected=pressed=null;boosterSelection=-1;pendingGesture.Clear();feedback.Play("ui_invalid",.65f);
        }
        void PlayerSwap(int x,int y,int targetX,int targetY){
            if(EarlyMatchActive && (Busy || !LessonSwipe(x,y,targetX,targetY)))return;
            if(Busy){if(CanBuffer&&pendingGesture.Capture(board,x,y,targetX,targetY)){selected=pressed=null;gestureGate.Interrupt();feedback.Play("ui_select",.45f);}return;}
            var commandOwner=board;TurnResult result;try{result=Command(()=>board.Swap(x,y,targetX,targetY));}catch(Exception e){Fault(e,"swap");return;}
            if(result.accepted&&EarlyMatchActive)AdvanceMatchLesson(result);
            AcceptPlayer(result,"swap",x,y,targetX,targetY);
            if(commandOwner!=board)return;
            if(!result.accepted&&result.reason=="No match"){
                var a=board.At(x,y);var b=board.At(targetX,targetY);var snapshot=board.Snapshot();var reject=new BoardStep{kind="reject",label="Invalid swap",duration=.22f,before=snapshot,after=snapshot};
                reject.motion.Add(new HeartOfTheRain.M46.Motion{id=a.id,fromX=x,fromY=y,toX=targetX,toY=targetY});reject.motion.Add(new HeartOfTheRain.M46.Motion{id=b.id,fromX=targetX,fromY=targetY,toX=x,toY=y});Enqueue(new[]{reject});
            }
        }
        void PlayerTap(int x,int y){
            if(EarlyMatchActive && (Busy || lessonTo!=null || lessonFrom.x!=x || lessonFrom.y!=y))return;
            if(board.OpeningHammerPending && hammerStage!=2)return;
            if(Busy){if(CanBuffer&&pendingGesture.Capture(board,x,y)){selected=pressed=null;gestureGate.Interrupt();feedback.Play("ui_select",.45f);}return;}
            TurnResult result;try{result=Command(()=>board.Tap(x,y));}catch(Exception e){Fault(e,"tap");return;}
            if(result.accepted&&EarlyMatchActive)lessonFrom=lessonTo=null;
            AcceptPlayer(result,"tap",x,y);}
        void ConsumeBufferedGesture(){
            if(!pendingGesture.HasPending)return;if(pause||ReviewInputBlocked||hud.IsBlocking||board.Status!="Playing"){pendingGesture.Clear();return;}
            Cell from,to;if(CanAct&&pendingGesture.Take(board,out from,out to)){gestureGate.Interrupt();if(to==null)PlayerTap(from.x,from.y);else PlayerSwap(from.x,from.y,to.x,to.y);}
        }
        public void SelectBooster(int kind){if(EarlyMatchActive||board!=null&&(board.LaserOpeningPending442||board.LockerLessonRocket()!=null||board.MillCartOpeningPending))return;if(board!=null&&board.OpeningAtlasPending){if(kind==3&&CanAct){hud.ExplainOpeningAtlas441();feedback.Play("ui_select",.65f);}return;}if(board!=null&&board.GuidedOpeningAxePending){if(kind==1&&CanAct){if(!hud.OpeningAxeExplanationSeen432)hud.ExplainOpeningAxe432();else boosterSelection=1;feedback.Play("ui_select",.65f);}return;}if(board!=null&&board.GuidedOpeningRamPending){if(kind==2&&CanAct){if(!hud.OpeningRamExplanationSeen425)hud.ExplainOpeningRam425();else boosterSelection=2;feedback.Play("ui_select",.65f);}return;}if(board!=null&&board.OpeningHammerPending){if(kind==0&&CanAct){hammerStage=Math.Min(2,hammerStage+1);feedback.Play("ui_select",.65f);}return;}if(!CanAct||kind<0||kind>3)return;
            if(inventory.Count((BoosterKind)kind)<=0){ToolPurchaseRequested?.Invoke((BoosterKind)kind);return;}
            feedback.Play("ui_select",.65f,"select");if(kind==3){boosterSelection=-1;UseBooster(BoosterKind.Atlas,0,0);return;}
            boosterSelection=boosterSelection==kind?-1:kind;selected=null;uiHint=boosterSelection<0?"":new[]{"Hammer: choose a tile","Axe: choose a column","Ram: choose a row"}[kind];}
        public void UseBooster(BoosterKind kind,int x,int y){if(!CanAct||EarlyMatchActive)return;
            TurnResult result;try{result=Command(()=>board.UseBooster(kind,x,y,inventory,CommitToolSpend==null?(Func<bool>)null:()=>CommitToolSpend(kind,x,y)));}catch(Exception e){Fault(e,"booster");return;}
            if(ToolSpendDeferred){ToolSpendDeferred=false;if(!result.accepted)return;}
            AcceptPlayer(result,"booster",x,y,booster:(int)kind);}
        void PlayFreeOpeningAtlas441(){
            if(!CanAct||!board.OpeningAtlasPending||!hud.OpeningAtlasExplanationSeen441)return;
            TurnResult result;try{result=Command(()=>board.UseFreeOpeningAtlas());}catch(Exception e){Fault(e,"opening_atlas");return;}Accept(result);
        }
        void PlayFreeOpeningRam(){
            TurnResult result;try{result=Command(()=>board.UseFreeOpeningRam());}catch(Exception e){Fault(e,"opening_ram");return;}
            // This scripted tutorial action is neither a paid tool command nor a
            // move. The board checkpoint owns its one-shot receipt.
            Accept(result);
        }
        void PlayFreeOpeningAxe(){
            TurnResult result;try{result=Command(()=>board.UseFreeOpeningAxe());}catch(Exception e){Fault(e,"opening_axe");return;}
            Accept(result);
        }
        public void SetPause(bool value){pause=value;if(value){if(hud!=null){hud.SetLaserOpening442(false,0,Vector2.zero,Vector2.zero,0,false);hud.SetBoosterFocus(-1,null,default);}pendingGesture.Clear();CancelPointer();}else pressed=null;if(feedback!=null)feedback.Pause(value);}
        public void ResumeReview(){if(hud!=null)hud.Close(true);}
        // Same guard as focus loss: while the flow still blocks input (launch
        // window, settlement, celebration) no dialog may open.
        void OnApplicationPause(bool suspended){if(suspended&&Ready&&!ReviewInputBlocked){pressed=null;if(!hud.IsBlocking)hud.ShowPause();else SetPause(true);}}
        void UpdateHUD(){var visible=presentation.DisplayGoalsLive(current,idle,clock-started,clock);int shownMoves=current!=null?current.after.moves:idle.moves;
            var shownBoard=current?.before??idle;
            bool pendingPetals=board.Level.UsesChapterFourObstacles && board.Goals.ContainsKey("petal") &&
                !board.Goals.ContainsKey("blossomreel") && BoardModel.HasBlossomReel(shownBoard.pieces);
            int focus=FocusedBooster();hud.UpdateState(board.Level.globalLevel,shownMoves,visible,inventory,focus,Busy,uiHint,pendingPetals);
            hud.SetBoosterFocus(focus,board,focus>=0?TutorialBoardScreenBounds():default);
            if(shownMoves==5&&previousMoves>5)feedback.Play("moves_low",.7f);previousMoves=shownMoves;
            if(!Busy&&!resultShown&&!DeferTerminalPresentation&&board.Status!="Playing"&&!presentation.GoalFlightsPending(clock)){resultShown=true;hud.ShowResult(board.Status=="Won",board.Level.globalLevel,board.Status);}}
        // Commands can spend a whole frame solving/preparing before Render
        // exposes their first pose. That work belongs to input latency, not
        // visible playback. Discount it once; ongoing phase clocks stay intact.
        float PlaybackOnsetAdvance(float advance,double now,float scale){
            if(awaitingPlaybackPose)return 0;
            if(!playbackPoseAnchor)return advance;
            playbackPoseAnchor=false;return Mathf.Min(advance,(float)Math.Max(0,now-playbackPoseAt)*Mathf.Max(0,scale));
        }
        readonly GuardianImpactClock442 guardianImpact442=new GuardianImpactClock442();
        public int GuardianImpactPauses442=>guardianImpact442.Pauses;public bool GuardianImpactHolding442=>guardianImpact442.Holding;
        void AdvancePlayback(float advance){
            advance=PlaybackOnsetAdvance(advance,Time.realtimeSinceStartupAsDouble,Time.timeScale*playbackSpeed);
            // Pose protection may shorten a stalled frame, but effects share this
            // clock: repay that time gradually so debris never runs slow afterwards.
            float repaid=Mathf.Min(playbackDebt,advance*.5f);
            // Catch-up on a normal frame must not trigger the late-frame guard again.
            if(presentation.TurtleRoll51&&advance<=BoardPlayback.LateFrameThreshold)
                repaid=Mathf.Min(repaid,BoardPlayback.LateFrameThreshold-advance);
            playbackDebt-=repaid;
            advance+=repaid;
            while(current!=null&&advance>0){
                if(presentation.GuardianSeal442){
                    advance=guardianImpact442.Filter(current,clock-started,advance);
                    if(advance<=0)break;
                }
                float age=clock-started;
                float allowed=BoardPlayback.VisibleAdvance(current,advance,age);
                if(allowed>0&&clock+allowed==clock){
                    // A very narrow pose window can be shorter than a clock tick
                    // late in a session. Draw the next representable sample once.
                    float nextClock=BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(clock)+1);
                    allowed=Mathf.Min(advance,nextClock-clock);
                }
                playbackDebt=Mathf.Min(MaxPlaybackDebt,playbackDebt+advance-allowed);
                advance=allowed;
                float remaining=current.duration-age;
                if(advance<remaining){
                    clock+=advance;
                    feedback.Sample(clock-started);
                    advance=0;
                }else{
                    clock+=remaining;
                    feedback.Sample(current.duration);
                    advance-=remaining;
                    Next();
                }
            }
            // A tail still preparing on its worker holds the board pose only. Next
            // anchors that tail to this clock, so flying debris can keep moving.
            if(current==null)clock+=advance;
        }
        // A terminal callback runs after the queue clears. Its exception must
        // not settle the turn again or overwrite an already-published outcome.
        bool OwnsPendingPresentation(BoardModel owner)=>owner==board&&(current!=null||queue.Count!=0||StartupPending79);
        void FailTurnPresentation(Exception error,BoardModel owner){
            presentation.ClearPlayback();playbackDebt=0;
            feedback.ResetFeedback();feedback.Pause(pause);
            FailStartup79(error,owner);
        }
        void Update(){if(board==null)return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var gcBeforeUpdate=MeasureFrameCosts?ReadCollections():default(CollectionCounts);
            long frameStamp=MeasureFrameCosts?Stamp():0;double updateWall=MeasureFrameCosts?Time.realtimeSinceStartupAsDouble:0;int poolBefore=pool.Count,createdBefore=bank.SpriteCreates;
#endif
            var owner=board;
            try{
                PollStartup79();Fit();
                if(openingBloomPlayback!=null && InitializationComplete && !preparing && !pause && !hud.IsBlocking)
                {
                    var opening=openingBloomPlayback;
                    openingBloomPlayback=null;
                    Enqueue(opening.steps);
                }
                if(!pause&&preparing)clock+=Time.deltaTime*playbackSpeed;
                if(!pause&&!preparing)AdvancePlayback(Time.deltaTime*playbackSpeed);
            }catch(Exception error) when(OwnsPendingPresentation(owner)){
                FailTurnPresentation(error,owner);return;
            }
            // A finished board's result dialog pauses input and audio. The last hit's
            // debris has no model effect, so let it land behind the dialog.
            if(pause&&!preparing&&current==null&&!StartupPending79&&board.Status!="Playing")clock+=Time.deltaTime*playbackSpeed;
            if(startingCreationPending&&CanAct){foreach(var piece in idle.pieces)if(piece.family=="power")presentation.RegisterPowerCreation(piece,clock);startingCreationPending=false;}
            if(board.OpeningRamPending&&!board.GuidedOpeningRamPending&&CanAct)PlayFreeOpeningRam();
            if(board.OpeningAxePending&&!board.GuidedOpeningAxePending&&CanAct)PlayFreeOpeningAxe();
            ConsumeBufferedGesture();ReadPointer();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var gcBeforeRender=MeasureFrameCosts?ReadCollections():default(CollectionCounts);
            long renderStamp=MeasureFrameCosts?Stamp():0;double renderWall=MeasureFrameCosts?Time.realtimeSinceStartupAsDouble:0;
#endif
            owner=board;
            try{Render();}
            catch(Exception error) when(OwnsPendingPresentation(owner)){
                FailTurnPresentation(error,owner);return;
            }
            UpdateSafeCounter();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            double renderMs=MeasureFrameCosts?Milliseconds(Stamp()-renderStamp):0;double renderDone=MeasureFrameCosts?Time.realtimeSinceStartupAsDouble:0;
            var gcAfterRender=MeasureFrameCosts?ReadCollections():default(CollectionCounts);
#endif
            UpdateHUD();UpdateOpeningHammer418();UpdateOpeningRam424();UpdateOpeningAxe432();UpdateOpeningAtlas441();UpdateLaserOpening442();UpdateHint();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts){var gcAfterUpdate=ReadCollections();LastFrameCost=new FrameCost{frame=Time.frameCount,kind=VerificationPlaybackKind,clock=clock,age=VerificationPlaybackAge,updateStartedWall=updateWall,renderStartedWall=renderWall,renderFinishedWall=renderDone,updateFinishedWall=Time.realtimeSinceStartupAsDouble,poolCreated=pool.Count-poolBefore,spriteCreated=bank.SpriteCreates-createdBefore,draws=ActiveSpriteCount,crateDraws=renderedCrates,meshQuads=effects==null?0:effects.Quads,meshes=effects==null?0:effects.Meshes,geometryMisses=effects==null?0:effects.GeometryMisses,meshSlotsCreated=effects==null?0:effects.SlotCreates,renderMs=renderMs,sampleMs=sampleMilliseconds,bodySampleMs=presentation.LastSamplingCosts.bodiesMs,effectsSampleMs=presentation.LastSamplingCosts.effectsMs,sortMs=presentation.LastSamplingCosts.sortMs,lookupMs=lookupMilliseconds,batchAddMs=batchAddMilliseconds,batchUploadMs=batchUploadMilliseconds,spriteUpdateMs=spriteUpdateMilliseconds,bankEndMs=bankEndMilliseconds,updateMs=Milliseconds(Stamp()-frameStamp),outerSetupMs=outerSetupMilliseconds,outerSampleMs=outerSampleMilliseconds,outerBeginMs=outerBeginMilliseconds,outerDrawMs=outerDrawMilliseconds,outerDisableMs=outerDisableMilliseconds,outerUploadMs=outerUploadMilliseconds,outerEndCollectionsMs=outerEndCollectionsMilliseconds,outerBankEndMs=outerBankEndMilliseconds,outerSelectionMs=outerSelectionMilliseconds,outerSpanMs=outerSpanMilliseconds,outerWrapperResidualMs=renderMs-outerSpanMilliseconds,
                gcMaxGeneration=gcBeforeUpdate.maximum,gc0BeforeUpdate=gcBeforeUpdate.g0,gc1BeforeUpdate=gcBeforeUpdate.g1,gc2BeforeUpdate=gcBeforeUpdate.g2,gc0BeforeRender=gcBeforeRender.g0,gc1BeforeRender=gcBeforeRender.g1,gc2BeforeRender=gcBeforeRender.g2,gc0AfterRender=gcAfterRender.g0,gc1AfterRender=gcAfterRender.g1,gc2AfterRender=gcAfterRender.g2,gc0AfterUpdate=gcAfterUpdate.g0,gc1AfterUpdate=gcAfterUpdate.g1,gc2AfterUpdate=gcAfterUpdate.g2};}
#endif
        }
        void Render(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long outerStart=MeasureFrameCosts?Stamp():0,outerCursor=outerStart;
            presentation.VerificationUseLegacyDensityWork=VerificationUseLegacyDensityWork;presentation.MeasureSamplingCosts=MeasureFrameCosts;renderedCrates=0;
            bool detailedDrawCosts=MeasureFrameCosts&&MeasureDetailedDrawCosts;
            lookupMilliseconds=batchAddMilliseconds=batchUploadMilliseconds=spriteUpdateMilliseconds=bankEndMilliseconds=0;
#endif
            hud.BeginCollections();foreach(var goal in board.Goals.Keys){Vector2 point;if(hud.TryGoalScreenPoint(goal,out point)){var w=view.ScreenToWorldPoint(new Vector3(point.x,point.y,10));w=root.InverseTransformPoint(w);presentation.goalTargets[goal]=new Vector2(w.x+(board.Level.columns-1)*.5f,w.y+(board.Level.rows-1)*.5f);}}
            bank.BeginFrame();presentation.PruneHistory(clock);var kick=BoosterTimeline.BoardKick(presentation.history,clock,boardRecoil?1:0);root.localPosition=new Vector3(kick.x,kick.y,0);
            UpdateFloor(current==null?idle:current.before);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)outerSetupMilliseconds=CloseOuterSpan(ref outerCursor);
            long sampleStamp=MeasureFrameCosts?Stamp():0;
#endif
            if(board.Level.cabinetColorVersion==1&&!cabinetLightMaterial431)cabinetLightMaterial431=new Material(Resources.Load<Shader>("HOTR_Cabinet431/Light")){name="Colored cabinet glass",hideFlags=HideFlags.HideAndDontSave};
            presentation.ChapterFourReducedMotion = OpeningRamReducedMotion425?.Invoke() ?? false;
            float pendingSwapCueAge=acceptedSwap79!=null&&!acceptedPhaseBegan79
                ?clock-acceptedSwapEnds79:-1;
            var draws=presentation.SampleLive(current,idle,clock,started,pendingSwapCueAge);
            FinishAcceptedSwap79();
            emeraldVisual?.SetPoses(draws);safeVisual?.Sample(idle,current,clock-started,clock,presentation.history);if(grassBed!=null)grassBed.SetPoses(draws);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)outerSampleMilliseconds=CloseOuterSpan(ref outerCursor);
#endif
            int count=0,overlays=0;bool batchEffects=EffectBatchingEnabled&&effects!=null;if(effects!=null)effects.Begin();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)sampleMilliseconds=Milliseconds(Stamp()-sampleStamp);
#endif
            bool cacheRotation=true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            cacheRotation=!VerificationUseLegacyDensityWork;
            if(MeasureFrameCosts)outerBeginMilliseconds=CloseOuterSpan(ref outerCursor);
#endif
            foreach(var d in draws){
                if(startingCreationPending&&d.order==10&&d.bank=="originalPower")continue;
                if(emeraldVisual!=null&&d.bank=="body"&&EmeraldColumnVisual417.MeshKey(d.key))continue;if(safeVisual!=null&&d.bank=="body"&&(d.key=="safeLocked"||d.key=="vaultWideLocked"||d.key=="referenceVault416")&&d.order==10)continue;if(grassBed!=null&&d.bank=="body"&&(d.key=="violet_1"||d.key=="flowerBed447")&&d.order==10)continue;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                long lookupStamp=detailedDrawCosts?Stamp():0;
#endif
                var sprite=emeraldVisual!=null&&d.bank=="body"&&d.key=="emeraldSleeveChip419"?emeraldVisual.SleeveChip:emeraldVisual!=null&&d.bank=="body"&&d.key=="emeraldChip417"?emeraldVisual.Icon:grassBed!=null&&d.bank=="body"&&d.key=="violet_1"?grassBed.Icon:bank.Get(d);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if(detailedDrawCosts)lookupMilliseconds+=Milliseconds(Stamp()-lookupStamp);
#endif
                if(sprite==null||d.alpha<=0)continue;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if(MeasureFrameCosts&&d.bank=="obstacle"&&d.key.StartsWith("crate/",StringComparison.Ordinal))renderedCrates++;
#endif
                if(d.uiOverlay){var point=view.WorldToScreenPoint(root.TransformPoint(Position(d.x,d.y)));float pixels=view.pixelHeight/(2*view.orthographicSize);hud.DrawCollection(sprite,new Vector2(point.x,point.y),new Vector2(sprite.bounds.size.x*d.sx*pixels,sprite.bounds.size.y*d.sy*pixels),d.angle,new Color(d.red,d.green,d.blue,d.alpha),board.Level.cabinetColorVersion==1&&d.key=="cabinetLight431"?cabinetLightMaterial431:null);overlays++;continue;}
                // Masked bodies keep their SpriteRenderer (sprite mask interaction) and glowing
                // tiles keep theirs (per-renderer property block); every other effect is batched.
                // Chapter material cutouts have polygonal silhouettes. The
                // quad batcher would draw the entire rectangular texture crop.
                bool materialCut=d.bank=="chapterCut";
                if(batchEffects&&!d.masked&&d.glow<=0&&!materialCut){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    long batchStamp=detailedDrawCosts?Stamp():0;
#endif
                    effects.Add(sprite,d.order,Position(d.x,d.y),d.angle,d.sx,d.sy,new Color(d.red,d.green,d.blue,d.alpha));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if(detailedDrawCosts)batchAddMilliseconds+=Milliseconds(Stamp()-batchStamp);
#endif
                    continue;
                }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                long spriteStamp=detailedDrawCosts?Stamp():0;
#endif
                if(count>=pool.Count){var added=Make("Sampled sprite",d.order);pool.Add(added);renderStates.Add(new RenderState{node=added.transform});}
                var sr=pool[count];var previous=renderStates[count++];
                if(!previous.enabled){sr.enabled=true;previous.enabled=true;}
                bool spriteChanged=previous.sprite!=sprite;if(spriteChanged){sr.sprite=sprite;previous.sprite=sprite;}
                if(previous.order!=d.order){sr.sortingOrder=d.order;previous.order=d.order;}
                var material=board.Level.cabinetColorVersion==1&&d.bank=="body"&&d.key=="cabinetLight431"?cabinetLightMaterial431:emeraldVisual!=null&&d.bank=="body"&&d.key=="emeraldSleeveChip419"&&emeraldVisual.SlateChipMaterial428!=null?emeraldVisual.SlateChipMaterial428:d.glow>0&&d.key==StormBellArtwork.Bell?StormBellArtwork.Charge:d.glow>0?assets.tileGlowMaterial:d.masked||materialCut?bodyMaterial:assets.effectsMaterial;
                if(previous.material!=material){sr.sharedMaterial=material;previous.material=material;}
                var mask=d.masked&&!d.gapTransit?SpriteMaskInteraction.VisibleInsideMask:SpriteMaskInteraction.None;
                if(previous.mask!=mask){sr.maskInteraction=mask;previous.mask=mask;}
                var position=Position(d.x,d.y);bool moved=previous.position!=position;
                var rotation=previous.rotation;bool turned=false;
                // Sprite-sheet fragments usually keep one angle. Avoid a native
                // Euler conversion for every fragment when that angle is unchanged.
                if(!cacheRotation||previous.angle!=d.angle){rotation=Quaternion.Euler(0,0,d.angle);turned=previous.rotation!=rotation;previous.angle=d.angle;}
                if(cacheRotation&&moved&&turned)previous.node.SetLocalPositionAndRotation(position,rotation);
                else {if(moved)previous.node.localPosition=position;if(turned)previous.node.localRotation=rotation;}
                if(moved)previous.position=position;if(turned)previous.rotation=rotation;
                var scale=new Vector3(d.sx,d.sy,1);if(previous.scale!=scale){previous.node.localScale=scale;previous.scale=scale;}
                var color=new Color(d.red,d.green,d.blue,d.alpha);if(previous.color!=color){sr.color=color;previous.color=color;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if(VerificationUseLegacyDensityWork){
                    if(d.glow>0){if(previous.texture!=sprite.texture||previous.glow!=d.glow){sr.GetPropertyBlock(lightBlock);lightBlock.SetTexture("_MainTex",sprite.texture);lightBlock.SetFloat("_Glow",d.glow);sr.SetPropertyBlock(lightBlock);}}
                    else if(previous.glow>0)sr.SetPropertyBlock(null);previous.texture=sprite.texture;
                }else
#endif
                if(d.glow>0){var texture=spriteChanged||previous.glow<=0?sprite.texture:previous.texture;if(previous.texture!=texture||previous.glow!=d.glow||previous.glow<=0){sr.GetPropertyBlock(lightBlock);lightBlock.SetTexture("_MainTex",texture);lightBlock.SetFloat("_Glow",d.glow);sr.SetPropertyBlock(lightBlock);}previous.texture=texture;}
                else if(previous.glow>0){sr.SetPropertyBlock(null);previous.texture=null;}
                previous.glow=d.glow;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if(detailedDrawCosts)spriteUpdateMilliseconds+=Milliseconds(Stamp()-spriteStamp);
#endif
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)outerDrawMilliseconds=CloseOuterSpan(ref outerCursor);
#endif
            for(int i=count;i<pool.Count;i++)if(renderStates[i].enabled){pool[i].enabled=false;pool[i].sprite=null;renderStates[i].enabled=false;renderStates[i].sprite=null;renderStates[i].texture=null;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)outerDisableMilliseconds=CloseOuterSpan(ref outerCursor);
            long uploadStamp=MeasureFrameCosts?Stamp():0;
#endif
            int batched=0;if(effects!=null){effects.End();batched=effects.Quads;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)batchUploadMilliseconds=Milliseconds(Stamp()-uploadStamp);
            if(MeasureFrameCosts)outerUploadMilliseconds=CloseOuterSpan(ref outerCursor);
#endif
            hud.EndCollections();ActiveSpriteCount=count+overlays+batched;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)outerEndCollectionsMilliseconds=CloseOuterSpan(ref outerCursor);
            long bankEndStamp=MeasureFrameCosts?Stamp():0;
#endif
            bank.EndFrame(!Busy);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts)bankEndMilliseconds=Milliseconds(Stamp()-bankEndStamp);
            if(MeasureFrameCosts)outerBankEndMilliseconds=CloseOuterSpan(ref outerCursor);
#endif
            StartupPoseSubmitted79();
            selection.enabled=pendingGesture.HasPending||selected!=null&&!Busy;if(selection.enabled)selection.transform.localPosition=pendingGesture.HasPending?Position(pendingGesture.FromX,pendingGesture.FromY):Position(selected.x,selected.y);
            if(awaitingPlaybackPose&&current!=null){awaitingPlaybackPose=false;playbackPoseAnchor=true;playbackPoseAt=Time.realtimeSinceStartupAsDouble;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureFrameCosts){outerSelectionMilliseconds=CloseOuterSpan(ref outerCursor);outerSpanMilliseconds=Milliseconds(outerCursor-outerStart);}
#endif
        }
        void UpdateFloor(BoardSnapshot state){
            if(floorVisual==null)return;
            if(soil443!=null){soilCleared443.Clear();foreach(var c in state.coveredFloorCells??Array.Empty<Cell>())soilCleared443.Add(board.Key(c.x,c.y));if(current!=null)foreach(var c in current.floorChanges)if(c.time<=clock-started+.00001f)soilCleared443.Add(board.Key(c.x,c.y));soil443.SetCoverage(board.Active.Where(k=>!soilCleared443.Contains(k)),clock);soil443.Tick(clock);return;}
            if(connectedFloor!=null){
                bool floorHidden = board.Level.FloorRevealedByEmerald && state.goals.Any(g=>g.family=="emerald"&&g.count>0) ||
                    board.Level.FloorRevealedBySafe && state.pieces.Any(p=>p.family=="safe"&&p.IsAnchor);
                if(floorHidden){
                    shownFloor=null;
                    return;
                }
                bool changed=!ReferenceEquals(shownFloor,state);
                if(changed){floorNextKeys.Clear();if(state?.coveredFloorCells!=null)foreach(var c in state.coveredFloorCells)if(c!=null)floorNextKeys.Add(board.Key(c.x,c.y));shownFloor=state;}
                if(current?.floorChanges!=null)foreach(var c in current.floorChanges)if(c.time<=clock-started+.00001f)changed|=floorNextKeys.Add(board.Key(c.x,c.y));
                if(changed)connectedFloor.SetCoverage(floorNextKeys,clock);
                connectedFloor.Tick(clock);return;
            }
            if(!ReferenceEquals(shownFloor,state)){
                floorNextKeys.Clear();
                if(state!=null&&state.coveredFloorCells!=null)foreach(var covered in state.coveredFloorCells)
                    if(covered!=null)floorNextKeys.Add(board.Key(covered.x,covered.y));
                if(board.Level.soilMode){
                    foreach(int key in board.Active)if(!floorNextKeys.Contains(key))floorNextKeys.Add(key);
                    if(state!=null&&state.coveredFloorCells!=null)foreach(var covered in state.coveredFloorCells)
                        if(covered!=null)floorNextKeys.Remove(board.Key(covered.x,covered.y));
                }
                foreach(int key in floorShownKeys)if(!floorNextKeys.Contains(key)){
                    SpriteRenderer removed;if(floorCells.TryGetValue(key,out removed))removed.enabled=false;
                    floorRevealAt.Remove(key);
                }
                foreach(int key in floorNextKeys)if(!floorShownKeys.Contains(key)){
                    SpriteRenderer added;if(!floorCells.TryGetValue(key,out added))continue;
                    added.enabled=true;
                    // The opening seed is already visible. Only new coverage
                    // fades in; model state and HUD goals update immediately.
                    if(shownFloor==null)added.color=Color.white;
                    else {added.color=new Color(1,1,1,0);floorRevealAt[key]=clock;}
                }
                floorShownKeys.Clear();foreach(int key in floorNextKeys)floorShownKeys.Add(key);
                shownFloor=state;
            }
            floorRevealDone.Clear();foreach(var reveal in floorRevealAt){
                SpriteRenderer cell;if(!floorCells.TryGetValue(reveal.Key,out cell)){floorRevealDone.Add(reveal.Key);continue;}
                float t=Mathf.Clamp01((clock-reveal.Value)/FloorRevealSeconds);
                cell.color=new Color(1,1,1,t*t*(3-2*t));
                if(t>=1)floorRevealDone.Add(reveal.Key);
            }
            foreach(int key in floorRevealDone)floorRevealAt.Remove(key);
        }
        Cell ScreenCell(Vector2 screen){var w=view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,10));w=root.InverseTransformPoint(w);int x=Mathf.RoundToInt(w.x+(board.Level.columns-1)*.5f),y=Mathf.RoundToInt(w.y+(board.Level.rows-1)*.5f);return board.Inside(x,y)?new Cell(x,y):null;}
        bool OverControls(Vector2 p){var safe=Screen.safeArea;float s=safe.width/720;return p.y>safe.yMax-240*s||p.y<safe.y+200*s||!safe.Contains(p)||hud.IsBlocking;}
        void ReadPointer(){
            if(!CanAct&&!CanBuffer){CancelPointer();return;}
            if(board.OpeningAtlasPending){CancelPointer();return;}
            if(board.GuidedOpeningRamPending&&boosterSelection!=2){CancelPointer();return;}
            if(board.GuidedOpeningAxePending&&boosterSelection!=1){CancelPointer();return;}
            int contacts=0,id=-1;bool isTouch=false,endedAlso=false;GesturePhase phase=GesturePhase.None;Vector2 position=default(Vector2);
#if ENABLE_INPUT_SYSTEM
            // EnhancedTouch retains transitions that low-level Touchscreen polling can miss.
            var touches=EnhancedTouch.activeTouches;
            if(touches.Count>0){
                contacts=touches.Count;isTouch=true;var contact=touches[0];id=contact.touchId;position=contact.screenPosition;
                var state=contact.phase;
                phase=state==UnityEngine.InputSystem.TouchPhase.Began?GesturePhase.Began:state==UnityEngine.InputSystem.TouchPhase.Ended?GesturePhase.Ended:state==UnityEngine.InputSystem.TouchPhase.Canceled?GesturePhase.Canceled:GesturePhase.Held;
            }else if(!touchFrame&&Mouse.current!=null){
                var button=Mouse.current.leftButton;endedAlso=button.wasPressedThisFrame&&button.wasReleasedThisFrame;position=Mouse.current.position.ReadValue();
                contacts=button.isPressed||button.wasPressedThisFrame||button.wasReleasedThisFrame?1:0;
                phase=button.wasPressedThisFrame?GesturePhase.Began:button.wasReleasedThisFrame?GesturePhase.Ended:button.isPressed?GesturePhase.Held:GesturePhase.None;
            }
#else
            if(Input.touchCount>0){
                contacts=Input.touchCount;isTouch=true;var contact=Input.GetTouch(0);id=contact.fingerId;position=contact.position;
                phase=contact.phase==TouchPhase.Began?GesturePhase.Began:contact.phase==TouchPhase.Ended?GesturePhase.Ended:contact.phase==TouchPhase.Canceled?GesturePhase.Canceled:GesturePhase.Held;
            }else if(!touchFrame){
                position=Input.mousePosition;bool began=Input.GetMouseButtonDown(0),ended=Input.GetMouseButtonUp(0),held=Input.GetMouseButton(0);
                endedAlso=began&&ended;contacts=began||ended||held?1:0;phase=began?GesturePhase.Began:ended?GesturePhase.Ended:held?GesturePhase.Held:GesturePhase.None;
            }
#endif
            HandleBoardPointer(contacts,id,isTouch,phase,position,endedAlso);
        }
#if UNITY_EDITOR
        public bool VerificationPlayerGesture(Vector2 from,Vector2 to){
            if(!CanAct)return false;
            int turn=board.Turn;
            HandleBoardPointer(0,1,true,GesturePhase.None,from,false);
            HandleBoardPointer(1,1,true,GesturePhase.Began,from,false);
            HandleBoardPointer(1,1,true,GesturePhase.Ended,to,false);
            return board.Turn==turn+1;
        }
#endif
        void HandleBoardPointer(int contacts,int id,bool isTouch,GesturePhase phase,Vector2 position,bool endedAlso){
            if((board.LaserOpeningPending442||board.LockerLessonRocket()!=null||EarlyMatchActive)&&phase!=GesturePhase.None&&!hud.AllowsLaserOpeningPoint442(position)){CancelPointer();return;}
            if(board.GuidedOpeningRamPending&&phase!=GesturePhase.None&&!hud.AllowsOpeningRamTarget425(position)){
                // A footer click is also present in the raw touch stream. Drain
                // its gesture without undoing the Ram just armed by that click.
                ResetHint();pressed=selected=null;gestureGate.Interrupt();touchFrame=isTouch;return;
            }
            if(board.GuidedOpeningAxePending&&phase!=GesturePhase.None&&!hud.AllowsOpeningAxeTarget432(position)){
                ResetHint();pressed=selected=null;gestureGate.Interrupt();touchFrame=isTouch;return;
            }
            // Drain the first no-touch frame before accepting a mouse stream.
            touchFrame=isTouch;if(phase!=GesturePhase.None)ResetHint();
            var decision=gestureGate.Advance(contacts,id,isTouch,phase,true);
            if(decision==GestureDecision.Cancel){CancelPointer();return;}
            bool down=decision==GestureDecision.Begin,up=decision==GestureDecision.Commit;
            if(down&&endedAlso)up=gestureGate.Advance(1,id,isTouch,GesturePhase.Ended,true)==GestureDecision.Commit;
            if(down)pressed=null;
            if(down&&!OverControls(position)){pressed=ScreenCell(position);pressScreenPoint=position;if(boosterSelection>=0)selected=pressed;}
            // Commit a directional drag at a quarter-cell threshold, rather than
            // waiting for finger-up (which adds the rest of the swipe duration).
            if(!up&&phase==GesturePhase.Held&&pressed!=null&&boosterSelection<0&&inject<0&&!OverControls(position)){
                var w=view.ScreenToWorldPoint(new Vector3(position.x,position.y,10));var origin=view.ScreenToWorldPoint(new Vector3(pressScreenPoint.x,pressScreenPoint.y,10));var delta=w-origin;
                if(Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.y))>=.26f){var target=new Cell(pressed.x+(Mathf.Abs(delta.x)>=Mathf.Abs(delta.y)?(delta.x>0?1:-1):0),pressed.y+(Mathf.Abs(delta.y)>Mathf.Abs(delta.x)?(delta.y>0?1:-1):0));
                    var from=pressed;pressed=null;gestureGate.Interrupt();if(board.Inside(target.x,target.y))PlayerSwap(from.x,from.y,target.x,target.y);return;}
            }
            if(up&&pressed!=null){var from=pressed;pressed=null;if(OverControls(position))return;var to=ScreenCell(position);if(to==null)return;
                if(board.OpeningHammerPending){if(from.x==to.x&&from.y==to.y)PlayerTap(to.x,to.y);return;}
                if(board.GuidedOpeningRamPending){if(boosterSelection==2&&from.x==to.x&&from.y==to.y){PlayerTap(to.x,to.y);if(!board.GuidedOpeningRamPending)boosterSelection=-1;}return;}
                if(board.GuidedOpeningAxePending){if(boosterSelection==1&&from.x==to.x&&from.y==to.y){PlayerTap(to.x,to.y);if(!board.GuidedOpeningAxePending)boosterSelection=-1;}return;}
                if(boosterSelection>=0){var kind=(BoosterKind)boosterSelection;boosterSelection=-1;UseBooster(kind,to.x,to.y);return;}
                if(inject>=0){if(ManualPlaytestProtected){inject=-1;return;}if(board.InjectReviewPower(to.x,to.y,inject)){idle=board.Snapshot();message="Review placement: "+ReviewScenario.Name(inject);inject=-1;}else message="Place a review power-up on an ordinary gem.";return;}
                if(Math.Abs(from.x-to.x)+Math.Abs(from.y-to.y)==1){PlayerSwap(from.x,from.y,to.x,to.y);return;}
                if(selected!=null&&Math.Abs(selected.x-to.x)+Math.Abs(selected.y-to.y)==1){PlayerSwap(selected.x,selected.y,to.x,to.y);selected=null;return;}
                if(from.x==to.x&&from.y==to.y&&board.At(to.x,to.y)?.family=="power"){PlayerTap(to.x,to.y);return;}var piece=board.At(to.x,to.y);selected=board.SwapEndpoint(piece)?to:null;
            }
        }
        public bool ReviewObstacleHit(string family){
            if(ManualPlaytestProtected||!CanAct)return false;var p=board.Pieces.Values.FirstOrDefault(q=>q.IsAnchor&&q.family==family);if(p==null)return false;
            // Development drawer only: a staged hit retains the player's booster stock.
            var stock=new BoosterInventory();Accept(board.UseBooster(BoosterKind.Hammer,p.x,p.y,stock));return true;
        }
        public bool ReviewNaturalMove(){if(ManualPlaytestProtected||!CanAct)return false;var moves=board.LegalSwaps();if(moves.Count==0)return false;var p=moves[0];Accept(board.Swap(p[0].x,p[0].y,p[1].x,p[1].y));return true;}
        public bool ReviewReplayMove(ReplayMove move,out string error){
            error="Replay is waiting for the board.";if(ManualPlaytestProtected){error="End manual logging before starting a replay.";return false;}
            // The replay owns ReviewInputBlocked while player input is disabled.
            if(!InteractionGate.CanAct(Ready,Busy,pause,hud!=null&&hud.IsBlocking,board==null?"":board.Status))return false;
            TurnResult result;bool verified=CampaignReplayRules.Apply(board,move,out result,out error);if(result!=null&&result.accepted)Accept(result);return verified;
        }
        public bool ReviewActivate(int first,int second=-1){
            if(ManualPlaytestProtected||!CanAct)return false;
            var p=board.Pieces.Values.Where(q=>q.family=="gem"&&(second<0||board.At(q.x+1,q.y)?.family=="gem"))
                .OrderBy(q=>Math.Abs(q.x-board.Level.columns/2)+Math.Abs(q.y-board.Level.rows/2)).FirstOrDefault();
            if(p==null)return false;int x=p.x,y=p.y;
            if(!board.InjectReviewPower(x,y,first))return false;
            if(second>=0&&!board.InjectReviewPower(x+1,y,second))return false;
            idle=board.Snapshot();Accept(second<0?board.Tap(x,y):board.Swap(x,y,x+1,y));return true;
        }
        [ContextMenu("Show tutorial")] public void ReviewTutorial(){if(!ManualPlaytestProtected&&hud!=null)hud.ShowTutorial();}
        [ContextMenu("Preview success UI")] public void ReviewSuccess(){if(!ManualPlaytestProtected&&hud!=null)hud.ShowResult(true,board.Level.globalLevel);}
        [ContextMenu("Preview loss UI")] public void ReviewLoss(){if(!ManualPlaytestProtected&&hud!=null)hud.ShowResult(false,board.Level.globalLevel);}
        void OnDestroy(){if(cabinetLightMaterial431)Destroy(cabinetLightMaterial431);Camera.onPostRender-=StartupCameraRendered79;CancelStartup79(true);if(effects!=null)effects.Dispose();if(connectedFloor!=null)connectedFloor.Dispose();if(floorVisual!=null)floorVisual.Dispose();if(activeBoardVisual!=null)activeBoardVisual.Dispose();if(grassBed!=null)grassBed.Dispose();if(safeVisual!=null)safeVisual.Dispose();if(emeraldVisual!=null)emeraldVisual.Dispose();if(bank!=null)bank.Dispose();if(brightBoardMaterial!=null&&brightBoardMaterial!=bodyMaterial)Destroy(brightBoardMaterial);if(backdropMaterial!=null&&backdropMaterial!=bodyMaterial)Destroy(backdropMaterial);if(bodyMaterial!=null)Destroy(bodyMaterial);if(selectionTexture!=null)Destroy(selectionTexture);}
    }
}
