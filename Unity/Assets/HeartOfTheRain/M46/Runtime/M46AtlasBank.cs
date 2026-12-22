using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using Manifest = HeartOfTheRain.M05.SpriteManifest;
namespace HeartOfTheRain.M46 {
    // M48: references remain compatible with the earlier review scenes.
    // The main gameplay binding uses resource paths so it does not load every atlas at startup.
    public sealed class M46AtlasBank : IDisposable {
        sealed class TextureEntry { public Texture2D texture; public float used; public long bytes; }
        sealed class SpriteEntry { public Sprite sprite; public int frame; public bool pinned; public TextureEntry owner; public SpriteEntry[] slots; public int slot; }
        readonly M46Assets assets;Texture2D soilCrumb443, cameraBindingLatch, cameraBindingGrille, cameraBindingTarget, cameraBindingHalo, cameraBindingFitting;
        readonly Texture2D[] syrupDurability = new Texture2D[4];
        readonly Texture2D[] reservoirPressure = new Texture2D[5], capsulePressure = new Texture2D[3];
        Texture2D coilFill, blueprintRoll, winterParticles;
        readonly Dictionary<(string,int), string> winterNames = new Dictionary<(string,int), string>();
        readonly Dictionary<string,SpriteEntry> sprites=new Dictionary<string,SpriteEntry>();
        readonly Dictionary<string,TextureEntry> textures=new Dictionary<string,TextureEntry>();
        readonly Dictionary<Texture2D,TextureEntry> textureOwners=new Dictionary<Texture2D,TextureEntry>();
        readonly HashSet<Texture2D> externalTextures=new HashSet<Texture2D>();
        readonly HashSet<Texture2D> pinnedTextures=new HashSet<Texture2D>();
        readonly Dictionary<string,ResourceRequest> pending=new Dictionary<string,ResourceRequest>();
        readonly Dictionary<string,BodyAsset> bodies;
        readonly Dictionary<string,ClipAsset> clips;
        readonly Dictionary<string,ClipData> clipData;
        readonly Manifest[] powers;
        readonly Dictionary<string,HeartOfTheRain.M05.SpriteSequence>[] powerClips;
        readonly string[][] powerKeys;readonly Dictionary<string,string[]> obstacleKeys=new Dictionary<string,string[]>();
        readonly SpriteEntry[][] powerFrames;
        readonly Dictionary<string,SpriteEntry[]> obstacleFrames=new Dictionary<string,SpriteEntry[]>();
        const int PowerLookaheadTextureLimit=8;
        const int PowerLookaheadRecipeLimit=4;
        static readonly bool UseR1Visuals=true;
        static readonly string[] R1CommonEffects={"TileStar","ObstacleFlash","BombBurst","RocketPlume","SeekerWake","TargetBeam"};
        readonly List<KeyValuePair<string,SpriteEntry>> spriteCandidates=new List<KeyValuePair<string,SpriteEntry>>();
        readonly List<KeyValuePair<string,TextureEntry>> textureCandidates=new List<KeyValuePair<string,TextureEntry>>();
        readonly List<string> textureSpriteKeys=new List<string>();
        readonly Queue<int> powerPreparationQueue=new Queue<int>();
        readonly bool[] powerPreparationQueued;readonly int[] powerPreparationIndex;
        Action<Sprite> powerGeometryOwner;bool powerPreparationRunning,disposed;
        double powerPreparationBudget;int powerPreparationFrameLimit;
        int frame;float frameTime;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool VerificationSkipCachedLookup;
        public bool VerificationUseLegacyFrameLookup;
        [Serializable] public struct PowerPreparationBatch {
            public int frame,frames,spriteCreates,remainingAtlases;
            public double startedWall,finishedWall,milliseconds;
        }
        public PowerPreparationBatch LastPowerPreparationBatch {get;private set;}
        public int PowerPreparationBatches {get;private set;}
        public int PowerPreparationFrames {get;private set;}
        public int PowerPreparationCreates {get;private set;}
        public int PowerPreparationSkippedAtlases {get;private set;}
        public double PowerPreparationMaxBatchMilliseconds {get;private set;}
#endif
        public bool PowerPreparationPending=>powerPreparationRunning||powerPreparationQueue.Count>0;
        long textureBytes;int pinnedSprites;
        // A full orb/rocket or Golden/Bomb turn uses roughly 1,400 distinct
        // frames. Keep that working set within a fixed cap across idle tails.
        // The pinned authored obstacle set prepared before input is added on
        // top of both caps by WarmObstacleFrames so it never squeezes them.
        public const int WorkingSetSpriteLimit=2048;
        public const long WorkingSetTextureBudget=128L*1024*1024;
        public int SpriteLimit=WorkingSetSpriteLimit;
        public long TextureBudget=WorkingSetTextureBudget;
        public int PinnedSprites=>pinnedSprites;
        public int SpriteCount=>sprites.Count;
        public int TextureCount=>textures.Count;
        public int ResourceLoadProgress {get;private set;}
        public long TextureBytes=>textureBytes;
        // Counter-only diagnostics: no per-frame event lists or logging.
        public int SpriteCreates {get;private set;}
        public int SpriteEvictions {get;private set;}
        public int SpriteHighWaterMark {get;private set;}
        // Explicit diagnostic query; never called from live frame rendering.
        public long CachedSpriteRuntimeBytes {get{long bytes=0;foreach(var e in sprites.Values)bytes+=Profiler.GetRuntimeMemorySizeLong(e.sprite);return bytes;}}
        // Snapshot only frames already owned by this bank. Bodies stay on their
        // masked SpriteRenderers; power/obstacle frames feed the effect meshes.
        // The caller bounds preparation independently of later cache demand.
        public Sprite[] CachedEffectSpritesSnapshot(int maximum=2048){
            var snapshot=new List<Sprite>(Math.Min(Math.Max(0,maximum),sprites.Count));
            foreach(var pair in sprites){
                if(snapshot.Count>=maximum)break;
                if(pair.Key.StartsWith("p/",StringComparison.Ordinal)||pair.Key.StartsWith("o/",StringComparison.Ordinal)||pair.Key.StartsWith(GameplayVisualR1.Root,StringComparison.Ordinal))snapshot.Add(pair.Value.sprite);
            }
            return snapshot.ToArray();
        }
        public int SynchronousLoads { get; private set; }
        public string LoadError { get; private set; }
        static string GuardianPath(int hp)=>"HOTR_Guardian442/Guardian_HP"+hp;
        internal static Sprite GuardianGoalSprite()=>Resources.Load<Sprite>(GuardianPath(3));
        static string CisternPath(int hp) => hp == 1 ? "HOTR_RainwaterCistern/Cistern_Charged" : "HOTR_RainwaterCistern/Cistern_Empty";
        internal static Sprite CisternGoalSprite() => Resources.Load<Sprite>(CisternPath(2));
        const string MillCartPath = "HOTR_ChapterTwoObstacles/MillCart";
        const string IronSealPath = "HOTR_ChapterTwoObstacles/IronSeal";
        const string ArmadilloPath = "HOTR_ChapterTwoObstacles/Armadillo";
        internal const string TurtleIdlePath = "HOTR_Turtle51/Turtle_Idle";
        internal const string TurtleRetractPath = "HOTR_Turtle51/Turtle_Retracting";
        internal const string TurtleShellPath = "HOTR_Turtle51/Turtle_Shell";
        const string KnightPath = "HOTR_ChapterTwoObstacles/Knight";
        const string PumpkinIntactPath = "HOTR_ChapterTwoObstacles/Pumpkin_Intact";
        const string PumpkinDamagedPath = "HOTR_ChapterTwoObstacles/Pumpkin_Damaged";
        const string SwordRackClosedPath = "HOTR_ChapterTwoObstacles/SwordRack_Closed";
        const string SwordRackOpenPath = "HOTR_ChapterTwoObstacles/SwordRack_Open";
        const string SwordPath = "HOTR_ChapterTwoObstacles/Sword";
        const string CameraPath = "HOTR_ChapterTwoObstacles/Camera";
        const string SyrupBottlePath = "HOTR_ChapterTwoObstacles/SyrupBottle";
        static string CameraStagePath(int hp) => hp >= 4 ? CameraPath : CameraPath + "_HP" + hp;
        static string SyrupBottleStagePath(int hp) => hp >= 3 ? SyrupBottlePath : SyrupBottlePath + "_HP" + hp;
        const string CrateHp4Path = "HOTR_ChapterTwoObstacles/Crate_HP4";
        bool turtle51;
        public void ConfigureChapterTwoReference(bool enabled)
        {
            bodies["millcart_1"].resource = enabled ? ArmadilloPath : MillCartPath;
            bodies["ironseal_1"].resource = enabled ? KnightPath : IronSealPath;
            bodies["ironseal_2"].resource = enabled ? KnightPath : IronSealPath;
        }
        public void ConfigureTurtle51(bool enabled)
        {
            turtle51=enabled;
            if(enabled)bodies["millcart_1"].resource=TurtleIdlePath;
        }
        internal static Sprite ChapterTwoGoalSprite(string key)
        {
            switch (key)
            {
                case "millcart_1": return Resources.Load<Sprite>(MillCartPath);
                case "ironseal_1": return Resources.Load<Sprite>(IronSealPath);
                case "armadillo_1": return Resources.Load<Sprite>(ArmadilloPath);
                case "turtle_1": return Resources.Load<Sprite>(TurtleIdlePath);
                case "turtle_retract": return Resources.Load<Sprite>(TurtleRetractPath);
                case "turtle_shell": return Resources.Load<Sprite>(TurtleShellPath);
                case "knight_1": return Resources.Load<Sprite>(KnightPath);
                case "pumpkin_1": return Resources.Load<Sprite>(PumpkinDamagedPath);
                case "pumpkin_2": return Resources.Load<Sprite>(PumpkinIntactPath);
                case "sword_1": return Resources.Load<Sprite>(SwordPath);
                case "swordrack_closed": return Resources.Load<Sprite>(SwordRackClosedPath);
                case "swordrack_open": return Resources.Load<Sprite>(SwordRackOpenPath);
                case "camera_1": return Resources.Load<Sprite>(CameraStagePath(1));
                case "camera_2": return Resources.Load<Sprite>(CameraStagePath(2));
                case "camera_3": return Resources.Load<Sprite>(CameraStagePath(3));
                case "camera_4": return Resources.Load<Sprite>(CameraStagePath(4));
                case "syrupbottle_1": return Resources.Load<Sprite>(SyrupBottleStagePath(1));
                case "syrupbottle_2": return Resources.Load<Sprite>(SyrupBottleStagePath(2));
                case "syrupbottle_3": return Resources.Load<Sprite>(SyrupBottleStagePath(3));
                default: return null;
            }
        }

        public static bool ChapterThreeArt(string key) => key=="coil" || key=="volt" || key=="launcher" ||
            key=="locker" || key=="lockergem" || key=="sculpture_1" || key=="sculpture_2" || key=="sculpture_3";
        public static Sprite ChapterThreeSprite(string key) => Resources.Load<Sprite>("HOTR_ChapterThreeObstacles/"+key);
        public M46AtlasBank(M46Assets a, bool referenceObstacles = false) {
            assets=a;
            powers=a.powerManifests.Select(m=>JsonUtility.FromJson<Manifest>(m.text)).ToArray();
            powerPreparationQueued=new bool[powers.Length];powerPreparationIndex=new int[powers.Length];
            powerClips=powers.Select(m=>m.clips.ToDictionary(c=>c.name)).ToArray();powerKeys=new string[powers.Length][];powerFrames=new SpriteEntry[powers.Length][];
            for(int i=0;i<powers.Length;i++){powerKeys[i]=Enumerable.Range(0,powers[i].frames.Length).Select(n=>"p/"+i+"/"+n).ToArray();powerFrames[i]=new SpriteEntry[powers[i].frames.Length];}
            bodies=a.bodies.ToDictionary(b=>b.key);bodies["flowerBed447"]=new BodyAsset{key="flowerBed447",resource="HOTR_Flowers447/Flowers",canvasCells=1,pivotX=.5f,pivotY=.5f};bodies["flowerPetal447"]=new BodyAsset{key="flowerPetal447",resource="HOTR_Flowers447/Petal",canvasCells=.34f,pivotX=.5f,pivotY=.5f};bodies["grassLeaf413"]=new BodyAsset{key="grassLeaf413",resource="HOTR_Grass413/Leaf",canvasCells=.34f,pivotX=.5f,pivotY=.5f};
            bodies["cabinetClosed431"]=new BodyAsset{key="cabinetClosed431",resource="HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_Closed",canvasCells=2.20888f,pivotX=.5032f,pivotY=.5654f};bodies["cabinetFrame431"]=new BodyAsset{key="cabinetFrame431",resource="HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_OpenEmpty",canvasCells=2.26499f,pivotX=.5004f,pivotY=.5275f};bodies["cabinetLight431"]=new BodyAsset{key="cabinetLight431",resource="HOTR_GameplayR2/Obstacles/Obstacle_Rainlight_Child",canvasCells=.92f,pivotX=.4988f,pivotY=.51635f};
            // Level 30's narrow two-cell lock uses its own staged source art.
            // Keep the authored UI asset banks unchanged for earlier boards.
            for(int hp=1;hp<=3;hp++){
                string key="laser_"+hp;
                if(!bodies.ContainsKey(key))bodies.Add(key,new BodyAsset{key=key,resource="HOTR_Laser342/Laser_HP"+hp,canvasCells=1});
            }
            for(int hp=1;hp<=3;hp++)bodies["guardian_"+hp]=new BodyAsset{key="guardian_"+hp,resource=GuardianPath(hp),canvasCells=1};
            bodies["guardianAbsorbR2"]=new BodyAsset{key="guardianAbsorbR2",resource="HOTR_Guardian442/Guardian_AbsorbBurst_R2",canvasCells=1};
            bodies["guardianShard442"]=new BodyAsset{key="guardianShard442",resource="HOTR_Guardian442/Guardian_Fragment",canvasCells=.42f};
            bodies["cistern_1"] = new BodyAsset { key = "cistern_1", resource = CisternPath(1), canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["cistern_2"] = new BodyAsset { key = "cistern_2", resource = CisternPath(2), canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["millcart_1"] = new BodyAsset { key = "millcart_1", resource = referenceObstacles ? ArmadilloPath : MillCartPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["armadillo_1"] = new BodyAsset { key = "armadillo_1", resource = ArmadilloPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["turtle_1"] = new BodyAsset { key = "turtle_1", resource = TurtleIdlePath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["turtle_retract"] = new BodyAsset { key = "turtle_retract", resource = TurtleRetractPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["turtle_shell"] = new BodyAsset { key = "turtle_shell", resource = TurtleShellPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["referenceVault416"] = new BodyAsset { key = "referenceVault416", resource = "HOTR_Safe416/Safe", canvasCells = 5, pivotX = .5f, pivotY = .5f };
            bodies["ironseal_1"] = new BodyAsset { key = "ironseal_1", resource = referenceObstacles ? KnightPath : IronSealPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["ironseal_2"] = new BodyAsset { key = "ironseal_2", resource = referenceObstacles ? KnightPath : IronSealPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["knight_1"] = new BodyAsset { key = "knight_1", resource = KnightPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["pumpkin_1"] = new BodyAsset { key = "pumpkin_1", resource = PumpkinDamagedPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["pumpkin_2"] = new BodyAsset { key = "pumpkin_2", resource = PumpkinIntactPath, canvasCells = 1, pivotX = .5f, pivotY = .5f };
            bodies["crate_4"] = new BodyAsset { key = "crate_4", resource = CrateHp4Path, canvasCells = 1.16f, pivotX = .5f, pivotY = .5f };
            bodies["swordrack_closed"] = new BodyAsset { key = "swordrack_closed", resource = SwordRackClosedPath, canvasCells = 2, pivotX = .5f, pivotY = .5f };
            bodies["swordrack_open"] = new BodyAsset { key = "swordrack_open", resource = SwordRackOpenPath, canvasCells = 2, pivotX = .5f, pivotY = .5f };
            bodies["sword_1"] = new BodyAsset { key = "sword_1", resource = SwordPath, canvasCells = .74f, pivotX = .5f, pivotY = .5f };
            for(int hp=1;hp<=4;hp++)bodies["camera_"+hp]=new BodyAsset{key="camera_"+hp,resource=CameraStagePath(hp),canvasCells=2,pivotX=.5f,pivotY=.5f};
            for(int hp=1;hp<=3;hp++)bodies["syrupbottle_"+hp]=new BodyAsset{key="syrupbottle_"+hp,resource=SyrupBottleStagePath(hp),canvasCells=2,pivotX=.5f,pivotY=.5f};
            foreach(var key in new[]{"coil","volt","launcher","locker","lockergem","sculpture_1","sculpture_2","sculpture_3"})
                bodies[key]=new BodyAsset {key=key, resource="HOTR_ChapterThreeObstacles/"+key, canvasCells=key=="launcher"?2:1,pivotX=.5f,pivotY=.5f};
            clips=a.obstacleClips.ToDictionary(c=>c.key);
            clipData=a.obstacleClips.ToDictionary(c=>c.key,c=>JsonUtility.FromJson<ClipData>(c.metadata.text));
            foreach(var c in clipData){obstacleKeys[c.Key]=Enumerable.Range(0,c.Value.frames.Length).Select(n=>"o/"+c.Key+"/"+n).ToArray();obstacleFrames[c.Key]=new SpriteEntry[c.Value.frames.Length];}
        }
        // Gameplay HUD sprites can share the same Resources texture as a body.
        // A bank reset must not unload artwork still owned by that HUD.
        public void RetainExternalTexture(Texture2D texture){if(texture!=null)externalTextures.Add(texture);}
        static string PathAt(string[] paths,int i)=>paths!=null&&i<paths.Length?paths[i]:null;
        Texture2D Texture(Texture2D direct,string path) {
            if(direct!=null)return direct;
            if(string.IsNullOrEmpty(path))throw new InvalidOperationException("Texture reference and resource path are both missing");
            TextureEntry entry;
            if(!textures.TryGetValue(path,out entry)) {
                var texture=Resources.Load<Texture2D>(path);
                if(texture==null)throw new InvalidOperationException("Missing texture resource: "+path);
                Store(path,texture);entry=textures[path];SynchronousLoads++;
            }
            entry.used=Time.unscaledTime;return entry.texture;
        }
        void Store(string path,Texture2D texture) {
            TextureEntry previous;if(textures.TryGetValue(path,out previous))textureBytes-=previous.bytes;
            var entry=new TextureEntry{texture=texture,used=Time.unscaledTime,bytes=Profiler.GetRuntimeMemorySizeLong(texture)};textures[path]=entry;textureBytes+=entry.bytes;
            textureOwners[texture]=entry;
        }
        public IEnumerator Prewarm(IEnumerable<string> paths)=>LoadResources(paths,true);
        public IEnumerator PrewarmAcceptedOpening(IEnumerable<BoardStep> steps)
        {
            var missing=RequiredResources(steps).Where(path=>!textures.ContainsKey(path))
                .Take(PowerLookaheadTextureLimit).ToArray();
            if(missing.Length>0)yield return LoadResources(missing,false);
        }
        IEnumerator LoadResources(IEnumerable<string> paths,bool required) {
            if(required)LoadError=null;
            // Issue every missing request before waiting on any of them so the
            // loads overlap. Waiting on each request before issuing the next
            // cost at least one frame per page at the playback gate.
            var wanted=new List<string>();
            foreach(var path in paths.Where(p=>!string.IsNullOrEmpty(p)).Distinct()) {
                if(textures.ContainsKey(path)){textures[path].used=Time.unscaledTime;continue;}
                if(!pending.ContainsKey(path))pending[path]=Resources.LoadAsync<Texture2D>(path);
                wanted.Add(path);
            }
            foreach(var path in wanted) {
                ResourceRequest request;
                // Another coroutine may have completed and stored this path meanwhile.
                if(!pending.TryGetValue(path,out request)){if(textures.ContainsKey(path))continue;request=Resources.LoadAsync<Texture2D>(path);pending[path]=request;}
                // A ResourceRequest can only be yielded by one coroutine. Poll
                // completion so the prefetcher and foreground gate can share it.
                float lastProgress=0;
                while(!request.isDone&&!disposed){
                    float progress=request.progress;
                    if(progress>lastProgress){lastProgress=progress;ResourceLoadProgress++;}
                    yield return null;
                }
                if(disposed)yield break;
                ResourceLoadProgress++;
                var texture=request.asset as Texture2D;
                if(texture==null){
                    pending.Remove(path);
                    if(!required)continue;
                    LoadError="Missing texture resource: "+path;Debug.LogError(LoadError);yield break;
                }
                if(!textures.ContainsKey(path))Store(path,texture);pending.Remove(path);
            }
        }
        // Warm the next plausible effects with the same dependency finder that
        // gates playback. The read-only plan excludes review-only artwork;
        // targeting and settlement still belong to the accepted command.
        HashSet<string> PowerRecipeResources(BoardModel board,int kind,bool vertical,Piece origin,Piece partner){
            var sample=LivePowerPlan.Build(board,new Activation{kind=kind,vertical=vertical,color=-1},new LiveBoardInput(board,origin,partner));
            var empty=new BoardSnapshot{pieces=Array.Empty<Piece>()};
            return RequiredResources(new[]{new BoardStep{before=empty,after=empty,powerPlan=sample}});
        }
        public IEnumerator PrewarmPowerReadiness(BoardModel board){
            if(disposed||board.Status!="Playing"||TextureBytes>=TextureBudget)yield break;
            var powersOnBoard=board.Pieces.Values.Where(p=>p.family=="power"&&board.SwapEndpoint(p)).OrderBy(p=>p.y).ThenBy(p=>p.x).ToArray();
            if(powersOnBoard.Length==0)yield break;
            var recipes=new List<(int kind,bool vertical,Piece origin,Piece partner)>();
            var seen=new HashSet<(int,bool)>();
            void Pair(Piece power,Piece neighbor){
                if(neighbor?.family!="power"||!board.SwapEndpoint(neighbor))return;
                int kind=BoardModel.Combo(power.power,neighbor.power);
                if(kind<0)return;
                var recipe=(kind,vertical:(kind==12||kind==17)&&(power.power==5||neighbor.power==5));
                if(seen.Add(recipe))recipes.Add((recipe.kind,recipe.vertical,power,neighbor));
            }
            foreach(var power in powersOnBoard){
                Pair(power,board.At(power.x+1,power.y));
                Pair(power,board.At(power.x,power.y+1));
            }
            foreach(var power in powersOnBoard)if(seen.Add((power.power,false)))recipes.Add((power.power,false,power,null));

            // Adjacent combinations go first. Cap planning even when their
            // textures are already cached on a crowded board.
            var missing=recipes.Take(PowerLookaheadRecipeLimit)
                .SelectMany(recipe=>PowerRecipeResources(board,recipe.kind,recipe.vertical,recipe.origin,recipe.partner)).Where(path=>!textures.ContainsKey(path))
                .Distinct().Take(PowerLookaheadTextureLimit).ToArray();
            if(missing.Length>0)yield return LoadResources(missing,false);
        }
        public bool Ready(IEnumerable<string> paths){foreach(var path in paths)if(!string.IsNullOrEmpty(path)&&!textures.ContainsKey(path))return false;return true;}
        // A bank has one geometry owner for its lifetime. Overlapping requests
        // coalesce by atlas into this single worker; they never add another
        // per-frame preparation budget. Textures must already be resident from
        // the normal dependency prefetch. Demand lookup remains the fallback.
        public IEnumerator WarmPowerFrames(IEnumerable<string> resourcePaths,Action<Sprite> prepareGeometry,double budgetMilliseconds=1,int maxFramesPerBatch=16){
            if(disposed)yield break;
            if(prepareGeometry!=null){
                if(powerGeometryOwner!=null&&!powerGeometryOwner.Equals(prepareGeometry))throw new InvalidOperationException("A power atlas bank has one geometry preparation owner");
                powerGeometryOwner=prepareGeometry;
            }
            var wanted=new HashSet<string>(resourcePaths??Array.Empty<string>(),StringComparer.Ordinal);
            for(int atlas=0;atlas<powers.Length;atlas++){
                var path=PathAt(assets.powerResources,atlas);
                if(string.IsNullOrEmpty(path)||!wanted.Contains(path)||!textures.ContainsKey(path)||powerPreparationQueued[atlas])continue;
                powerPreparationQueued[atlas]=true;powerPreparationIndex[atlas]=0;powerPreparationQueue.Enqueue(atlas);
            }
            if(powerPreparationQueue.Count==0)yield break;
            double budget=Math.Max(.1,budgetMilliseconds);int limit=Math.Max(1,maxFramesPerBatch);
            if(powerPreparationRunning){powerPreparationBudget=Math.Min(powerPreparationBudget,budget);powerPreparationFrameLimit=Math.Min(powerPreparationFrameLimit,limit);yield break;}
            powerPreparationRunning=true;powerPreparationBudget=budget;powerPreparationFrameLimit=limit;
            try{
                // Starting this coroutine during Accept must not create native
                // sprites or inspect quad geometry in the command-start span.
                yield return null;
                while(!disposed&&powerPreparationQueue.Count>0){
                    long stamp=System.Diagnostics.Stopwatch.GetTimestamp();int work=0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    int created=SpriteCreates;double startedWall=Time.realtimeSinceStartupAsDouble;
#endif
                    while(!disposed&&powerPreparationQueue.Count>0){
                        int atlas=powerPreparationQueue.Peek();var path=PathAt(assets.powerResources,atlas);TextureEntry resident;
                        if(!textures.TryGetValue(path,out resident)||!resident.texture){
                            powerPreparationQueue.Dequeue();powerPreparationQueued[atlas]=false;powerPreparationIndex[atlas]=0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                            PowerPreparationSkippedAtlases++;
#endif
                            continue;
                        }
                        var manifest=powers[atlas];var texture=resident.texture;
                        if(texture.width!=manifest.atlasWidth||texture.height!=manifest.atlasHeight)throw new InvalidOperationException("Power atlas dimensions differ from the manifest: "+atlas+". Reimport at authored resolution.");
                        resident.used=Time.unscaledTime;
                        int index=powerPreparationIndex[atlas];var f=manifest.frames[index];
                        var sprite=Frame(powerKeys[atlas][index],texture,new Rect(f.x,f.y,f.width,f.height),manifest.pixelsPerUnit);
                        powerGeometryOwner?.Invoke(sprite);work++;if(disposed)break;powerPreparationIndex[atlas]=index+1;
                        if(index+1==manifest.frames.Length){powerPreparationQueue.Dequeue();powerPreparationQueued[atlas]=false;powerPreparationIndex[atlas]=0;}
                        if(work>=powerPreparationFrameLimit||(System.Diagnostics.Stopwatch.GetTimestamp()-stamp)*1000.0/System.Diagnostics.Stopwatch.Frequency>=powerPreparationBudget)break;
                    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    double elapsed=(System.Diagnostics.Stopwatch.GetTimestamp()-stamp)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    LastPowerPreparationBatch=new PowerPreparationBatch{frame=Time.frameCount,frames=work,spriteCreates=SpriteCreates-created,remainingAtlases=powerPreparationQueue.Count,startedWall=startedWall,finishedWall=Time.realtimeSinceStartupAsDouble,milliseconds=elapsed};
                    PowerPreparationBatches++;PowerPreparationFrames+=work;PowerPreparationCreates+=SpriteCreates-created;PowerPreparationMaxBatchMilliseconds=Math.Max(PowerPreparationMaxBatchMilliseconds,elapsed);
#endif
                    if(!disposed&&powerPreparationQueue.Count>0)yield return null;
                }
            }finally{powerPreparationRunning=false;}
        }
        // Newly imported frames use individual, transparent textures. Prepare
        // their native Sprite and effect-mesh geometry in bounded batches after
        // async prefetch, before the effect normally reaches its visible phase.
        public IEnumerator WarmR1Frames(IEnumerable<string> resourcePaths,Action<Sprite> prepareGeometry,double budgetMilliseconds=1,int maxFramesPerBatch=16){
            int count=0;long stamp=System.Diagnostics.Stopwatch.GetTimestamp();
            foreach(var path in resourcePaths){
                if(disposed)yield break;
                if(path==null||!path.StartsWith(GameplayVisualR1.Root,StringComparison.Ordinal)||path.Contains("/ObstacleStates/"))continue;
                TextureEntry resident;if(!textures.TryGetValue(path,out resident))continue;
                SpriteEntry existing;Sprite sprite;
                if(sprites.TryGetValue(path,out existing))sprite=existing.sprite;
                else sprite=Frame(path,resident.texture,new Rect(0,0,resident.texture.width,resident.texture.height),resident.texture.width/GameplayVisualR1.CanvasCellsForPath(path));
                prepareGeometry?.Invoke(sprite);
                count++;
                if(count>=Math.Max(1,maxFramesPerBatch)||(System.Diagnostics.Stopwatch.GetTimestamp()-stamp)*1000.0/System.Diagnostics.Stopwatch.Frequency>=Math.Max(.1,budgetMilliseconds)){
                    count=0;stamp=System.Diagnostics.Stopwatch.GetTimestamp();yield return null;
                }
            }
        }
        // These atlases are already loaded for every board. Prepare their
        // native sprite objects before input, in bounded batches, without
        // loading another texture or changing the authored frame geometry.
        public IEnumerator WarmCommonFrames(int batch=16){
            if(UseR1Visuals){
                int prepared=0;
                var tileBreaks=textures.Keys.Where(path=>path.StartsWith(GameplayVisualR1.Root+"Frames/Tile_",StringComparison.Ordinal)).ToArray();
                foreach(var path in R1CommonEffects.Select(effect=>GameplayVisualR1.Root+"Effects/"+effect).Concat(tileBreaks)){
                    TextureEntry resident;
                    if(!textures.TryGetValue(path,out resident))throw new InvalidOperationException("Common R1 effect was not prefetched: "+path);
                    Frame(path,resident.texture,new Rect(0,0,resident.texture.width,resident.texture.height),resident.texture.width/GameplayVisualR1.CanvasCellsForPath(path));
                    if(++prepared>=Math.Max(1,batch)){prepared=0;yield return null;}
                }
                yield break;
            }
            int work=0;
            foreach(int atlas in new[]{2,3,4,12}){
                var texture=Texture(assets.powerAtlases[atlas],PathAt(assets.powerResources,atlas));var manifest=powers[atlas];
                if(texture.width!=manifest.atlasWidth||texture.height!=manifest.atlasHeight)throw new InvalidOperationException("Power atlas dimensions differ from the manifest: "+atlas+". Reimport at authored resolution.");
                for(int index=0;index<manifest.frames.Length;index++){
                    var f=manifest.frames[index];Frame(powerKeys[atlas][index],texture,new Rect(f.x,f.y,f.width,f.height),manifest.pixelsPerUnit);
                    if(++work>=Math.Max(1,batch)){work=0;yield return null;}
                }
            }
        }
        // Obstacle families present on this board. Gems and powers draw from
        // the power atlases; every other family owns clip pages and bodies.
        static List<string> ObstacleFamilies(BoardSnapshot snapshot){
            var families=new List<string>();
            foreach(var p in snapshot.pieces)if(p.family!="gem"&&p.family!="power"&&!families.Contains(p.family))families.Add(p.family);
            return families;
        }
        static bool HasFamilyPrefix(string key,List<string> families){
            int slash=key.IndexOf('/');if(slash<0)return false;
            foreach(var f in families)if(slash==f.Length&&string.CompareOrdinal(key,0,f,0,slash)==0)return true;
            return false;
        }
        // Bodies a family can reveal during play: every surviving layer, plus
        // the spirit/rainlight and shared glint that pod and cabinet
        // collections draw the first time one clears.
        List<string> ObstacleBodyKeys(BoardSnapshot snapshot,List<string> families){
            var keys=new List<string>();
            foreach(var family in families){
                int hp=0;foreach(var p in snapshot.pieces)if(p.family==family)hp=Math.Max(hp,p.hp);
                for(int i=1;i<=Math.Max(1,hp);i++){var key=BoardPresentation.BodyKey(new Piece{family=family,hp=i});if(bodies.ContainsKey(key)&&!keys.Contains(key))keys.Add(key);}
            }
            if(families.Contains("crate")&&bodies.ContainsKey("crateBurst325"))keys.Add("crateBurst325");
            if(families.Contains("coil")&&!keys.Contains("volt"))keys.Add("volt");
            if(turtle51&&families.Contains("millcart"))keys.AddRange(new[]{"turtle_1","turtle_retract","turtle_shell"});
            if(snapshot.pieces.Any(p=>p.family=="cabinet"&&p.color>0))keys.AddRange(new[]{"cabinetClosed431","cabinetFrame431","cabinetLight431"});
            if(families.Contains("ghostbox"))foreach(var key in new[]{"ghostbox_open","ghostBoxBurst325","ghostSpirit325"})if(bodies.ContainsKey(key))keys.Add(key);
            if(families.Contains("violet")){if(bodies.ContainsKey("violetPetals324"))keys.Add("violetPetals324");keys.Add("grassLeaf413");}
            if(families.Contains("egg")){
                foreach(var key in BoardPresentation.EggShellKeys)if(bodies.ContainsKey(key))keys.Add(key);
                foreach(var key in new[]{"eggCracked","collectionGlint"})if(bodies.ContainsKey(key))keys.Add(key);
            }
            if(families.Contains("emerald"))foreach(var key in new[]{"emeraldShatter324","amethystShatter324"})
                if(bodies.ContainsKey(key))keys.Add(key);
            if(families.Contains("pod")||families.Contains("ghostbox")||families.Contains("cabinet")||families.Contains("emerald")||families.Contains("safe")||families.Contains("laser")){
                foreach(var key in new[]{"collectionGlint",families.Contains("pod")?"waterSpirit":null,families.Contains("cabinet")?"rainlight":null})
                    if(key!=null&&bodies.ContainsKey(key)&&!keys.Contains(key))keys.Add(key);
            }
            return keys;
        }
        // Fragments, hit accents and lower-HP bodies are one shared set per
        // family, not one sprite set per piece, and many pieces can break in
        // the same power wave. Prepare every family on the board before input
        // rather than creating native sprites mid-burst. Checkpoint 44 did this
        // for crates only; the first hit on any other family still created its
        // frames on the frame the debris appeared.
        public IEnumerator WarmObstacleFrames(BoardSnapshot snapshot,int batch=16,bool chapterNine=false){
            var families=ObstacleFamilies(snapshot);
            if(snapshot.petalCells?.Length>0)families.Add("petal");
            bool coops = families.Contains("coop") || snapshot.goals?.Any(g=>g.family=="goldenegg")==true;
            if (coops)
            {
                // A vault can contain the entire coop bank, with none on the opening board.
                foreach (string key in CoopArt.Bodies) CoopArt.Get(key);
                foreach (string key in CoopArt.Cuts) ChapterCut(key);
            }
            if (chapterNine || coops || snapshot.snowCells?.Length > 0 || snapshot.blueprintPins?.Length > 0)
                for (int i=0; i<WinterArt.Names.Length; i++) WinterFrame(i);
            if(snapshot.snowCells?.Length>0)
            {
                ChapterNineArtwork.Get("snow_figure");
                foreach(var key in BoardPresentation.SnowmanChips) ChapterCut(key);
            }
            if(snapshot.blueprintPins?.Length>0)
            {
                ChapterNineArtwork.Get("blueprint_pin");
                Get(new DrawSprite { bank="primitive", key=ChapterNineArtwork.Roller });
            }
            if(snapshot.spikeTrapCells?.Length>0)families.Add(ChapterFiveArtwork.Plate);
            if(families.Count==0)yield break;
            ChapterFourArtwork.Warm(families);
            ChapterSevenArtwork.Warm(families);
            if(families.Contains(StormBellArtwork.Family))
            {
                StormBellArtwork.Get(StormBellArtwork.Closed);
                StormBellArtwork.Get(StormBellArtwork.Niche);
                StormBellArtwork.Get(StormBellArtwork.Bell);
                ChapterCut(StormBellArtwork.LeftDoor);
                ChapterCut(StormBellArtwork.RightDoor);
                foreach(string chip in BoardPresentation.StormBellChips) ChapterCut(chip);
                foreach(string side in BoardPresentation.StormBellCorners) ChapterCut(side);
                foreach(string chip in BoardPresentation.StormFrameChips) ChapterCut(chip);
            }
            if(families.Contains(ChapterSevenArtwork.Guardian))
            {
                ChapterFourArtwork.Get("woodSplinter");
                ChapterFourArtwork.Get("blossomPetal");
            }
            if(families.Contains(ChapterSevenArtwork.Guardian) || families.Contains(ChapterSevenArtwork.Case))
                ChapterFourArtwork.Get("brassChip");
            if(families.Contains(LinenSproutArtwork.Family))LinenSproutArtwork.Warm();
            if(families.Contains(ChapterFiveArtwork.Bloom))ChapterFiveArtwork.WarmBloomLayers();
            if(families.Contains(ChapterFiveArtwork.Plate))
                foreach(string fragment in BoardPresentation.BriarLidChips) ChapterCut(fragment);
            if (families.Any(BoardPresentation.ChapterFiveObstacle))
            {
                ChapterFiveArtwork.Warm();
                for (int hp=1; hp<=4; hp++) Get(new DrawSprite { bank="primitive", key=BoardPresentation.ReservoirPressureKey, atlas=hp });
                for (int hp=1; hp<=2; hp++) Get(new DrawSprite { bank="primitive", key=BoardPresentation.CapsulePressureKey, atlas=hp });
            }
            int work=0;
            if(!UseR1Visuals)foreach(var pair in clipData){
                if(!HasFamilyPrefix(pair.Key,families))continue;
                var clip=clips[pair.Key];var meta=pair.Value;
                for(int index=0;index<meta.frames.Length;index++){
                    var f=meta.frames[index];var texture=Texture(clip.pages[f.page],PathAt(clip.pageResources,f.page));
                    // Keep this fixed working set for the board's lifetime;
                    // unrelated combos must not evict it before a later hit.
                    Frame(obstacleKeys[pair.Key][index],texture,new Rect(f.x,f.y,f.w,f.h),meta.pixelsPerUnit,true);
                    if(++work>=Math.Max(1,batch)){
                        // Render/EndFrame runs between batches. Give the pinned
                        // frames their separate budget before it can evict the
                        // common unpinned sprites prepared just before this pass.
                        SpriteLimit=Math.Max(SpriteLimit,WorkingSetSpriteLimit+pinnedSprites);
                        work=0;yield return null;
                    }
                }
            }
            foreach(var key in ObstacleBodyKeys(snapshot,families)){
                Get(new DrawSprite{bank="body",key=key});
                if(++work>=Math.Max(1,batch)){work=0;yield return null;}
            }
            if (families.Contains("coil"))
                for (int i = 0; i < RainCoilArtwork.StageCount; i++)
                    Get(new DrawSprite { bank = "primitive", key = RainCoilArtwork.FillKey, atlas = i });
            // The pinned authored set is never evicted; keep the bounded
            // working set for powers and tiles the same size on top of it.
            SpriteLimit=Math.Max(SpriteLimit,WorkingSetSpriteLimit+pinnedSprites);
            long pinnedBytes=0;foreach(var t in pinnedTextures){TextureEntry e;if(textureOwners.TryGetValue(t,out e))pinnedBytes+=e.bytes;}
            TextureBudget=Math.Max(TextureBudget,WorkingSetTextureBudget+pinnedBytes);
        }
        public HashSet<string> CommonResources(BoardSnapshot snapshot,int[] refillColors=null){
            var needed=new HashSet<string>();if(!UseR1Visuals)foreach(int i in new[]{2,3,4,12}){var path=PathAt(assets.powerResources,i);if(!string.IsNullOrEmpty(path))needed.Add(path);}
            foreach(var p in snapshot.pieces){
                if(p.family=="power"){
                    int atlas=BoardPresentation.PowerAtlas(p.power);
                    var path=PathAt(assets.powerResources,atlas);
                    if(!string.IsNullOrEmpty(path))needed.Add(path);
                    string idleKey=GameplayRefreshArt.IdleBody(atlas);
                    if(idleKey!=null&&bodies.TryGetValue(idleKey,out var idleBody)&&!string.IsNullOrEmpty(idleBody.resource))needed.Add(idleBody.resource);
                    continue;
                }
                BodyAsset b;if(bodies.TryGetValue(BoardPresentation.BodyKey(p),out b)&&!string.IsNullOrEmpty(b.resource))needed.Add(b.resource);
            }
            // Every refill color is known before the first move.
            foreach(int i in refillColors??new[]{0,1,2,3,4,5}){
                BodyAsset b;if(bodies.TryGetValue("tile"+i,out b)&&!string.IsNullOrEmpty(b.resource))needed.Add(b.resource);
                // Matches and power hits break the same four ordinary tiles.
                // Load that fixed working set before the first swipe.
                if(UseR1Visuals&&RegularTiles402.Contains(i))GameplayVisualR1.AddFrames(needed,GameplayVisualR1.TileBreakClip(i));
            }
            // Every obstacle family on the board: its clip pages and the bodies
            // of each layer it can reveal. Loading these during preparation
            // keeps the first hit of each family off the playback gate.
            var families=ObstacleFamilies(snapshot);
            if(families.Contains("safe")){BodyAsset coin;if(bodies.TryGetValue("coin_1",out coin)&&!string.IsNullOrEmpty(coin.resource))needed.Add(coin.resource);}
            if(!UseR1Visuals)foreach(var c in clips.Values)if(HasFamilyPrefix(c.key,families))foreach(var path in c.pageResources??Array.Empty<string>())if(!string.IsNullOrEmpty(path))needed.Add(path);
            foreach(var key in ObstacleBodyKeys(snapshot,families)){BodyAsset b;if(bodies.TryGetValue(key,out b)&&!string.IsNullOrEmpty(b.resource))needed.Add(b.resource);}
            if(families.Contains("crystal"))foreach(var key in new[]{"crystalBase","crystalMiddle","crystalTop","crystalBaseDamaged","crystalMiddleDamaged","crystalTopDamaged"}){
                BodyAsset b;if(bodies.TryGetValue(key,out b)&&!string.IsNullOrEmpty(b.resource))needed.Add(b.resource);
            }
            if(families.Contains("emerald"))foreach(var key in new[]{"emeraldMiddle","emeraldTop","emeraldSocket","amethystMiddle","amethystTop","steelMiddle354","steelTop354"}){
                BodyAsset b;if(bodies.TryGetValue(key,out b)&&!string.IsNullOrEmpty(b.resource))needed.Add(b.resource);
            }
            // New creation and collection effects can appear on the first move.
            foreach(var effect in R1CommonEffects)
                needed.Add(GameplayVisualR1.Root+"Effects/"+effect);
            return needed;
        }
        public HashSet<string> RequiredResources(IEnumerable<BoardStep> steps) {
            steps=steps.SelectMany(s=>s.playbackTracks==null?new[]{s}:new[]{s}.Concat(s.playbackTracks.Select(t=>t.step))).ToArray();
            var needed=new HashSet<string>();
            Action<int> power=i=>{var p=PathAt(assets.powerResources,i);if(!string.IsNullOrEmpty(p))needed.Add(p);};
            Action<string> body=key=>{BodyAsset b;if(bodies.TryGetValue(key,out b)&&!string.IsNullOrEmpty(b.resource))needed.Add(b.resource);};
            Action<string> family=f=>{if(!UseR1Visuals)foreach(var c in clips.Values.Where(c=>c.key.StartsWith(f+"/",StringComparison.Ordinal)))foreach(var p in c.pageResources??new string[0])if(!string.IsNullOrEmpty(p))needed.Add(p);};
            var plan=HeartOfTheRain.M48.EffectResources.ForSteps(steps);
            foreach(var p in plan.originalPowers)power(p);foreach(var b in plan.bodies)body(b);foreach(var f in plan.obstacleFamilies)family(f);
            GameplayVisualR1.AddStepResources(needed,steps);
            return needed;
        }
        public void BeginFrame(){frame++;frameTime=Time.unscaledTime;}
        bool Cached(string key,out Sprite sprite){
            sprite=null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationSkipCachedLookup)return false;
#endif
            SpriteEntry entry;if(!sprites.TryGetValue(key,out entry))return false;
            entry.frame=frame;if(entry.owner!=null)entry.owner.used=frame==0?Time.unscaledTime:frameTime;
            sprite=entry.sprite;return true;
        }
        // These slots refer only to entries owned by sprites. Removal clears
        // the slot before destruction; a slot never extends an evicted lifetime.
        bool CachedFrame(string key,SpriteEntry[] slots,int index,out Sprite sprite){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationUseLegacyFrameLookup)return Cached(key,out sprite);
            if(VerificationSkipCachedLookup){sprite=null;return false;}
#endif
            var entry=slots[index];
            if(entry==null){
                if(!sprites.TryGetValue(key,out entry)){sprite=null;return false;}
                entry.slots=slots;entry.slot=index;slots[index]=entry;
            }
            entry.frame=frame;if(entry.owner!=null)entry.owner.used=frame==0?Time.unscaledTime:frameTime;
            sprite=entry.sprite;return true;
        }
        Sprite Frame(string key,Texture2D texture,Rect rect,float ppu,bool pinned=false,Vector2? pivot=null,
            SpriteMeshType meshType=SpriteMeshType.FullRect) {
            SpriteEntry e;
            if(!sprites.TryGetValue(key,out e)) {
                if(rect.x<0||rect.y<0||rect.xMax>texture.width||rect.yMax>texture.height)
                    throw new InvalidOperationException("Atlas was resized during import: "+key);
                var s=Sprite.Create(texture,rect,pivot??new Vector2(.5f,.5f),ppu,0,meshType);s.name=key;
                TextureEntry owner;textureOwners.TryGetValue(texture,out owner);
                e=new SpriteEntry{sprite=s,owner=owner};sprites.Add(key,e);
                SpriteCreates++;SpriteHighWaterMark=Math.Max(SpriteHighWaterMark,sprites.Count);
            }
            e.frame=frame;if(pinned){if(!e.pinned){e.pinned=true;pinnedSprites++;}pinnedTextures.Add(texture);}return e.sprite;
        }
        public Sprite Whole(string key,Texture2D texture,float cells,bool pinned=false)=>Frame(key,texture,new Rect(0,0,texture.width,texture.height),texture.width/cells,pinned);
        Sprite WholeBody(string key,BodyAsset body){var texture=Texture(body.texture,body.resource);var pivot=body.pivotX==0&&body.pivotY==0?new Vector2(.5f,.5f):new Vector2(body.pivotX,body.pivotY);return Frame(key,texture,new Rect(0,0,texture.width,texture.height),texture.width/body.canvasCells,false,pivot);}
        public Sprite BoardSurface(int i){var t=Texture(assets.surfaces[i],PathAt(assets.surfaceResources,i));return Whole("surface/"+i,t,t.width/64f,true);}
        public Sprite BoardMask(int i){var t=Texture(assets.masks[i],PathAt(assets.maskResources,i));return Whole("mask/"+i,t,t.width/64f,true);}
        public Sprite BoardSurface(int i,string resource,int width,int height){var t=Texture(null,resource);if(t.width!=width||t.height!=height)throw new InvalidOperationException("Saved board surface dimensions differ");return Whole("surface/"+i+"/"+resource,t,t.width/64f,true);}
        public Sprite BoardMask(int i,string resource,int width,int height){var t=Texture(null,resource);if(t.width!=width||t.height!=height)throw new InvalidOperationException("Saved board mask dimensions differ");return Whole("mask/"+i+"/"+resource,t,t.width/64f,true);}
        Texture2D SoilCrumbTexture443(){if(soilCrumb443)return soilCrumb443;const int size=24;var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Soil pebble shape",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var pixels=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++){float dx=(x+.5f)*2/size-1,dy=(y+.5f)*2/size-1;float edge=Mathf.Min(.86f-Mathf.Abs(dx),.77f-Mathf.Abs(dy),1.13f-Mathf.Abs(dx*.72f+dy*.70f),1.05f-Mathf.Abs(dx*.85f-dy*.48f));float shade=.75f+.20f*(dy+.8f)/1.6f;pixels[y*size+x]=new Color(shade,shade,shade,Mathf.Clamp01(edge*12));}tex.SetPixels(pixels);tex.Apply(false,true);return soilCrumb443=tex;}
        // Sprite rects are in bottom-left texture space. The meshes reuse the
        // imported textures and the same eviction lifecycle as other board art.
        static readonly Dictionary<string,(string source,Rect rect)> chapterCuts = new Dictionary<string,(string,Rect)> {
            {"coopRoof",("coop",new Rect(.043f,.695f,.914f,.305f))},
            {"coopBeam",("coop",new Rect(.074f,.17f,.141f,.53f))},
            {"coopStraw",("coop",new Rect(.21875f,.164f,.5625f,.113f))},
            {"coopLip",("coop",new Rect(0,0,1,.17578125f))},
            {"winterHat",("snow_figure",new Rect(.25f,.53125f,.515625f,.46875f))},
            {"winterMitten",("snow_figure",new Rect(.0703125f,.37890625f,.19921875f,.203125f))},
            {"winterCarrot",("snow_figure",new Rect(.48046875f,.55078125f,.1171875f,.08203125f))},
            {"snowScarf",("snow_figure",new Rect(.31f,.29f,.19f,.17f))},
            {StormBellArtwork.LeftDoor,(StormBellArtwork.Closed,new Rect(.108f,.117f,.391f,.743f))},
            {StormBellArtwork.RightDoor,(StormBellArtwork.Closed,new Rect(.502f,.117f,.391f,.743f))},
            {"bellEnamel",(StormBellArtwork.Closed,new Rect(.15f,.25f,.31f,.42f))},
            {"bellRivet",(StormBellArtwork.Closed,new Rect(.01f,.76f,.19f,.20f))},
            {"bellBrace",(StormBellArtwork.Closed,new Rect(.72f,.06f,.23f,.22f))},
            {"bellLowerLeft",(StormBellArtwork.Niche,new Rect(0f,0f,.5f,.5f))},
            {"bellLowerRight",(StormBellArtwork.Niche,new Rect(.5f,0f,.5f,.5f))},
            {"bellUpperLeft",(StormBellArtwork.Niche,new Rect(0f,.5f,.5f,.5f))},
            {"bellUpperRight",(StormBellArtwork.Niche,new Rect(.5f,.5f,.5f,.5f))},
            {"bellLining",(StormBellArtwork.Niche,new Rect(.31f,.10f,.22f,.13f))},
            {"bellRail",(StormBellArtwork.Niche,new Rect(.34f,.90f,.29f,.08f))},
            {"pumpkinRind",("pumpkin_1",new Rect(.12f,.33f,.18f,.25f))},
            {"pumpkinLeftShell",("pumpkin_1",new Rect(.04f,.02f,.51f,.69f))},
            {"pumpkinRightShell",("pumpkin_1",new Rect(.45f,.02f,.51f,.69f))},
            {"pumpkinCrown",("pumpkin_1",new Rect(.28f,.71f,.55f,.29f))},
            {"pumpkinTrim",("pumpkin_1",new Rect(.33f,.19f,.15f,.23f))},
            {"vaultLatchChip",(ReferenceVaultPanels.Body,new Rect(.39f,.41f,.083f,.15f))},
            {"vaultWoodChip",(ReferenceVaultPanels.Body,new Rect(.20f,.36f,.14f,.15f))},
            {"briarLidEnamel",(ChapterFiveArtwork.Plate,new Rect(.26f,.39f,.35f,.31f))},
            {"briarLidBronze",(ChapterFiveArtwork.Plate,new Rect(.13f,.64f,.30f,.24f))},
            {"briarLidTrim",(ChapterFiveArtwork.Plate,new Rect(.47f,.12f,.34f,.23f))},
            {"sandstoneEdge",("sculpture_3",new Rect(.20f,.53f,.28f,.28f))},
            {"sandstoneFace",("sculpture_2",new Rect(.44f,.30f,.26f,.25f))},
            {"sandstoneGrain",("sculpture_3",new Rect(.54f,.67f,.22f,.23f))},
            {"podBrass",("launcher",new Rect(.15f,.72f,.25f,.18f))},
            {"podEnamel",("launcher",new Rect(.36f,.10f,.29f,.23f))},
            {"podLip",("launcher",new Rect(.59f,.47f,.26f,.18f))},
            {"knightCrown",("knight_1",new Rect(.26f,.58f,.16f,.10f))},
            {"knightTrim",("knight_1",new Rect(.31f,.55f,.15f,.065f))},
            {"knightPlate",("knight_1",new Rect(.44f,.14f,.15f,.15f))},
            {"voltFacet",("volt",new Rect(.43f,.51f,.18f,.24f))},
            {"voltEdge",("volt",new Rect(.47f,.34f,.17f,.19f))},
            {"jewelFacet",("lockergem",new Rect(.22f,.47f,.24f,.28f))},
            {"lockerBrass",("locker",new Rect(.83f,.21f,.09f,.18f))},
            {"lockerEnamel",("locker",new Rect(.28f,.61f,.13f,.14f))},
            {"lockerWood",("locker",new Rect(.14f,.38f,.08f,.24f))},
            {"spiritChestRim",("ghostbox_1",new Rect(.28f,.61f,.22f,.13f))},
            {"spiritChestPanel",("ghostbox_1",new Rect(.37f,.30f,.24f,.16f))},
            {"spiritChestCorner",("ghostbox_1",new Rect(.68f,.42f,.17f,.20f))},
            {"cameraLens",("camera_3",new Rect(.43f,.51f,.18f,.18f))},
            {"cameraFrame",("camera_3",new Rect(.29f,.22f,.21f,.14f))},
            {"cameraCorner",("camera_3",new Rect(.59f,.69f,.18f,.16f))},
            {"jewelEdge",("lockergem",new Rect(.50f,.36f,.25f,.23f))},
            {"podCollar",("launcher",new Rect(.115f,.67f,.335f,.30f))},
            {"lockerDoor",("locker",new Rect(.20f,.14f,.60f,.70f))}
        };
        static readonly ushort[] cutTriangles = {0,1,2,0,2,3,0,3,4};
        static readonly ushort[] shutterTriangles = {0,1,2,0,2,3,0,3,4,0,4,5};
        // Pairs trace the outside of the lower-left rail and its ragged inner lining.
        // Mirroring this strip onto the other quadrants keeps each rivet on its own rails.
        static readonly Vector2[] stormFrameStrip = {
            new Vector2(1f, 0),     new Vector2(.95f, .35f),
            new Vector2(.53f, 0),   new Vector2(.55f, .31f),
            new Vector2(.21f, 0),   new Vector2(.42f, .47f),
            new Vector2(0, .22f),   new Vector2(.30f, .40f),
            new Vector2(0, .55f),   new Vector2(.34f, .58f),
            new Vector2(0, .96f),   new Vector2(.26f, 1f)
        };
        static readonly ushort[] stormFrameTriangles = {0,2,1,2,3,1,2,4,3,4,5,3,4,6,5,6,7,5,6,8,7,8,9,7,8,10,9,10,11,9};
        Sprite ChapterCut(string key)
        {
            if(Cached(key,out Sprite cached))return cached;
            var cut=chapterCuts[key];
            var texture=cut.source==ChapterFiveArtwork.Plate ? ChapterFiveArtwork.Get(cut.source).texture :
                StormBellArtwork.Has(cut.source) ? StormBellArtwork.Get(cut.source).texture :
                ChapterNineArtwork.Has(cut.source) ? ChapterNineArtwork.Get(cut.source).texture :
                CoopArt.Has(cut.source) ? CoopArt.Get(cut.source).texture :
                Texture(null,bodies[cut.source].resource);
            var r=Rect.MinMaxRect(Mathf.Round(cut.rect.xMin*texture.width),Mathf.Round(cut.rect.yMin*texture.height),
                Mathf.Round(cut.rect.xMax*texture.width),Mathf.Round(cut.rect.yMax*texture.height));
            // The Launcher may draw occupied sockets during the screen's initial
            // load, when Unity rejects runtime geometry replacement. The collar
            // uses the tight mesh generated from the source alpha.
            if(key=="podCollar")
                return Frame(key,texture,r,r.width,meshType:SpriteMeshType.Tight);
            var sprite=Frame(key,texture,r,r.width);
            if(key==StormBellArtwork.LeftDoor || key==StormBellArtwork.RightDoor)
            {
                float w=r.width,h=r.height;
                // Bevel the two exterior corners while retaining the straight meeting edge.
                bool left=key==StormBellArtwork.LeftDoor;
                sprite.OverrideGeometry(new[]{new Vector2(0,left ? .15f*h : 0),new Vector2(0,left ? .85f*h : h),
                    new Vector2((left ? .19f : .81f)*w,h),new Vector2(w,left ? h : .85f*h),
                    new Vector2(w,left ? 0 : .15f*h),new Vector2((left ? .19f : .81f)*w,0)}, shutterTriangles);
            }
            else if (cut.source == StormBellArtwork.Niche && cut.rect.width == .5f)
            {
                bool right = cut.rect.x > 0, upper = cut.rect.y > 0;
                var vertices = new Vector2[stormFrameStrip.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    var p = stormFrameStrip[i];
                    // Reversing the strip after a single reflection preserves winding.
                    vertices[right != upper ? i ^ 1 : i] = new Vector2(
                        (right ? 1f - p.x : p.x) * r.width, (upper ? 1f - p.y : p.y) * r.height);
                }
                sprite.OverrideGeometry(vertices, stormFrameTriangles);
            }
            else if (key == "pumpkinLeftShell" || key == "pumpkinRightShell")
            {
                // Both shell faces meet at the same jagged seam in the painted amber core.
                bool left = key == "pumpkinLeftShell";
                float w = r.width, h = r.height;
                var seams = new[] { .50f, .46f, .52f, .48f, .50f };
                var vertices = new Vector2[seams.Length * 2];
                for (int i = 0; i < seams.Length; i++)
                {
                    float split = (seams[i] - cut.rect.x) / cut.rect.width * w;
                    float y = i * h / (seams.Length - 1);
                    vertices[2*i] = new Vector2(left ? 0 : split, y);
                    vertices[2*i+1] = new Vector2(left ? split : w, y);
                }
                sprite.OverrideGeometry(vertices, new ushort[] {0,2,1,1,2,3,2,4,3,3,4,5,4,6,5,5,6,7,6,8,7,7,8,9});
            }
            else if (key=="coopLip" || key=="coopRoof" || key=="coopBeam") return sprite;
            else if (key == "winterHat")
            {
                // Follow the curved knitted brim. No face pixels travel with the hat.
                float w = r.width, h = r.height;
                float[] edge = { 0, .08f, .26f, .33f, .355f, .34f, .25f, .08f, 0 };
                var vertices = new Vector2[edge.Length*2];
                var triangles = new ushort[6*(edge.Length-1)];
                for (int i=0;i<edge.Length;i++)
                {
                    float x = w*i/(edge.Length-1);
                    vertices[2*i] = new Vector2(x,edge[i]*h);
                    vertices[2*i+1] = new Vector2(x,h);
                    if (i==0) continue;
                    int at=(i-1)*6;
                    ushort j=(ushort)(2*(i-1));
                    triangles[at]=j;
                    triangles[at+1]=(ushort)(j+1);
                    triangles[at+2]=(ushort)(j+2);
                    triangles[at+3]=(ushort)(j+1);
                    triangles[at+4]=(ushort)(j+3);
                    triangles[at+5]=(ushort)(j+2);
                }
                sprite.OverrideGeometry(vertices,triangles);
            }
            else if (key=="winterMitten" || key=="winterCarrot") return sprite;
            else if(key!="lockerDoor" && key!="pumpkinCrown")
            {
                float w=r.width,h=r.height;
                sprite.OverrideGeometry(new[]{new Vector2(.02f*w,.60f*h),new Vector2(.37f*w,.98f*h),
                    new Vector2(.98f*w,.76f*h),new Vector2(.77f*w,.15f*h),new Vector2(.24f*w,.02f*h)},cutTriangles);
            }
            return sprite;
        }
        Sprite WinterFrame(int index)
        {
            string key = WinterArt.Names[index];
            if (Cached(key,out var sprite)) return sprite;
            if (!winterParticles) winterParticles = WinterArt.Create();
            int s = WinterArt.Size;
            return Frame(key,winterParticles,new Rect(index*s,0,s,s),s);
        }

        public Sprite Get(DrawSprite d) {
            if (d.bank == WinterArt.Bank) return WinterFrame(d.atlas);
            if (d.bank == ChapterNineArtwork.CropBank)
            {
                var id = (d.key,d.atlas);
                if (!winterNames.TryGetValue(id,out var name)) winterNames[id] = name = d.key + "/" + d.atlas;
                if (Cached(name,out var slice)) return slice;
                var source = ChapterNineArtwork.Get(d.key).texture;
                var uv = ChapterNineArtwork.CropRect(d.atlas);
                return Frame(name,source,new Rect(uv.x*source.width,uv.y*source.height,
                    uv.width*source.width,uv.height*source.height),source.width);
            }
            if (d.bank == "primitive" && d.key == ChapterNineArtwork.Roller)
            {
                if (Cached(d.key,out var roll)) return roll;
                if (!blueprintRoll) blueprintRoll = ChapterNineArtwork.CreateRoller();
                return Whole(d.key,blueprintRoll,1f);
            }
            if (d.bank == ReferenceVaultPanels.Bank)
            {
                string name = ReferenceVaultPanels.Name(d.atlas);
                if (Cached(name, out var panel)) return panel;
                var body = bodies[ReferenceVaultPanels.Body];
                var panelTexture = Texture(body.texture, body.resource);
                var uv = ReferenceVaultPanels.UV(d.atlas);
                var rect = new Rect(uv.x * panelTexture.width, uv.y * panelTexture.height,
                    uv.width * panelTexture.width, uv.height * panelTexture.height);
                return Frame(name, panelTexture, rect, panelTexture.width / body.canvasCells);
            }
            if(d.bank==BoardPresentation.ApprovedPowerShaderBank||d.bank==BoardPresentation.RefreshSeekerWakeBank||
                d.bank==BoardPresentation.RefreshSeekerImpactBank)return null;
            if(d.bank=="body" && ChapterFourArtwork.Has(d.key))return ChapterFourArtwork.Get(d.key);
            if(d.bank=="body" && StormBellArtwork.Has(d.key))return StormBellArtwork.Get(d.key);
            if(d.bank=="body" && CoopArt.Has(d.key))return CoopArt.Get(d.key);
            if(d.bank=="body" && ChapterNineArtwork.Has(d.key))return ChapterNineArtwork.Get(d.key);
            if(d.bank=="body" && ChapterSevenArtwork.Has(d.key))return ChapterSevenArtwork.Get(d.key);
            if(d.bank=="body" && LinenSproutArtwork.Has(d.key))return LinenSproutArtwork.Get(d.key);
            if(d.bank=="body" && ChapterFiveArtwork.Has(d.key))return ChapterFiveArtwork.Get(d.key);
            if(d.bank=="chapterCut")return ChapterCut(d.key);
            Sprite cached;if(d.bank=="primitive"&&d.key=="soilCrumb443"){if(Cached(d.key,out cached))return cached;var tex=SoilCrumbTexture443();return Frame(d.key,tex,new Rect(0,0,tex.width,tex.height),tex.width);}
            if (d.bank == "primitive" && d.key == RainCoilArtwork.FillKey)
            {
                string key = d.key + "/" + d.atlas;
                if (Cached(key, out cached)) return cached;
                if (!coilFill) coilFill = RainCoilArtwork.Create();
                int size = RainCoilArtwork.Size;
                return Frame(key, coilFill, new Rect(0, d.atlas * size, size, size), size);
            }
            if (d.bank == "primitive" && d.key == BoardPresentation.CameraBindingGrilleKey)
            {
                if (Cached(d.key,out cached)) return cached;
                if (!cameraBindingGrille) cameraBindingGrille = CameraBindingArtwork.CreateMarker(false, grille: true);
                return Whole(d.key,cameraBindingGrille,1f);
            }
            if (d.bank == "primitive" && (d.key == BoardPresentation.CameraBindingLatchKey || d.key == BoardPresentation.CameraBindingTargetKey))
            {
                if (Cached(d.key, out cached)) return cached;
                bool targeted = d.key == BoardPresentation.CameraBindingTargetKey;
                if (targeted && !cameraBindingTarget) cameraBindingTarget = CameraBindingArtwork.CreateMarker(true);
                if (!targeted && !cameraBindingLatch) cameraBindingLatch = CameraBindingArtwork.CreateMarker(false);
                return Whole(d.key, targeted ? cameraBindingTarget : cameraBindingLatch, 1f);
            }
            if (d.bank == "primitive" && (d.key == BoardPresentation.CameraBindingHaloKey || d.key == BoardPresentation.CameraBindingFittingKey))
            {
                if (Cached(d.key, out cached)) return cached;
                bool halo = d.key == BoardPresentation.CameraBindingHaloKey;
                if (halo && !cameraBindingHalo) cameraBindingHalo = CameraBindingArtwork.CreateHalo();
                if (!halo && !cameraBindingFitting) cameraBindingFitting = CameraBindingArtwork.CreateFitting();
                return Whole(d.key, halo ? cameraBindingHalo : cameraBindingFitting, 1f);
            }
            if (d.bank == "primitive" && d.key == BoardPresentation.SyrupDurabilityKey)
            {
                string key = d.key + "/" + d.atlas;
                if (Cached(key, out cached)) return cached;
                if (!syrupDurability[d.atlas]) syrupDurability[d.atlas] = SyrupDurabilityArtwork.Create(d.atlas);
                return Whole(key, syrupDurability[d.atlas], .68f);
            }
            if (d.bank == "primitive" && (d.key == BoardPresentation.ReservoirPressureKey || d.key == BoardPresentation.CapsulePressureKey))
            {
                string key = d.key + "/" + d.atlas;
                if (Cached(key,out cached)) return cached;
                bool large = d.key == BoardPresentation.ReservoirPressureKey;
                var textures = large ? reservoirPressure : capsulePressure;
                if (!textures[d.atlas]) textures[d.atlas] = SyrupDurabilityArtwork.Create(d.atlas, textures.Length - 1);
                return Whole(key, textures[d.atlas], large ? .98f : .52f);
            }
            if(d.bank=="primitive"&&(d.key=="laserBeam401"||d.key=="guardianThread442"||d.key==BoardPresentation.CameraBindingBeamKey||d.key==BoardPresentation.SyrupStreamKey)){if(Cached(d.key,out cached))return cached;var white=Texture2D.whiteTexture;return Frame(d.key,white,new Rect(0,0,white.width,white.height),white.width);}
            if(d.bank=="body"||d.bank==BoardPresentation.RefreshSeekerRigBank){if(Cached(d.key,out cached))return cached;return WholeBody(d.key,bodies[d.key]);}
            GameplayVisualR1.Spec replacement;
            if(GameplayVisualR1.TryResolve(d,out replacement)){
                if(replacement.bodyKey!=null){
                    if(Cached(replacement.bodyKey,out cached))return cached;
                    return WholeBody(replacement.bodyKey,bodies[replacement.bodyKey]);
                }
                string path=GameplayVisualR1.ResourceFor(d,replacement);
                if(Cached(path,out cached))return cached;
                var replacementTexture=Texture(null,path);
                return Frame(path,replacementTexture,new Rect(0,0,replacementTexture.width,replacementTexture.height),replacementTexture.width/replacement.canvasCells);
            }
            if(d.bank=="originalPower") {
                var m=powers[d.atlas];HeartOfTheRain.M05.SpriteSequence c;
                if(!powerClips[d.atlas].TryGetValue(d.key,out c))throw new InvalidOperationException("Missing clip "+d.atlas+"/"+d.key);
                int n=Mathf.Max(0,Mathf.FloorToInt(d.age*c.fps));
                if(c.loop)n%=c.count;else if(n>=c.count){if(c.endBehavior=="hide")return null;n=c.count-1;}
                n+=c.start;if(CachedFrame(powerKeys[d.atlas][n],powerFrames[d.atlas],n,out cached))return cached;
                var f=m.frames[n];var t=Texture(assets.powerAtlases[d.atlas],PathAt(assets.powerResources,d.atlas));
                if(t.width!=m.atlasWidth||t.height!=m.atlasHeight)throw new InvalidOperationException("Power atlas dimensions differ from the manifest: "+d.atlas+". Reimport at authored resolution.");
                return Frame(powerKeys[d.atlas][n],t,new Rect(f.x,f.y,f.width,f.height),m.pixelsPerUnit);
            }
            var meta=clipData[d.key];int index=Mathf.Max(0,Mathf.FloorToInt(d.age*meta.fps));
            if(meta.loop)index%=meta.frames.Length;else if(index>=meta.frames.Length){if(!meta.holdLast)return null;index=meta.frames.Length-1;}
            if(CachedFrame(obstacleKeys[d.key][index],obstacleFrames[d.key],index,out cached))return cached;
            var cf=meta.frames[index];var clip=clips[d.key];var texture=Texture(clip.pages[cf.page],PathAt(clip.pageResources,cf.page));
            return Frame(obstacleKeys[d.key][index],texture,new Rect(cf.x,cf.y,cf.w,cf.h),meta.pixelsPerUnit);
        }
        public void EndFrame(bool mayEvictTextures) {
            // Hysteresis: over the cap, evict down to 7/8 of it so a burst that creates
            // a frame per frame does not rebuild and sort the candidate list every frame.
            int remove=sprites.Count>SpriteLimit?sprites.Count-Math.Max(0,SpriteLimit-SpriteLimit/8):0;
            if(remove>0){spriteCandidates.Clear();foreach(var pair in sprites)if(!pair.Value.pinned&&pair.Value.frame!=frame)spriteCandidates.Add(pair);spriteCandidates.Sort((a,b)=>a.Value.frame.CompareTo(b.Value.frame));for(int i=0;i<remove&&i<spriteCandidates.Count;i++)RemoveSprite(spriteCandidates[i].Key);spriteCandidates.Clear();}
            if(!mayEvictTextures||TextureBytes<=TextureBudget)return;
            textureCandidates.Clear();foreach(var pair in textures)textureCandidates.Add(pair);textureCandidates.Sort((a,b)=>a.Value.used.CompareTo(b.Value.used));
            foreach(var pair in textureCandidates) {
                if(TextureBytes<=TextureBudget)break;
                var t=pair.Value.texture;
                if(pinnedTextures.Contains(t)||externalTextures.Contains(t)||Time.unscaledTime-pair.Value.used<2)continue;
                bool visible=false;textureSpriteKeys.Clear();foreach(var sprite in sprites)if(sprite.Value.sprite.texture==t){textureSpriteKeys.Add(sprite.Key);if(sprite.Value.frame==frame)visible=true;}if(visible)continue;
                foreach(var key in textureSpriteKeys)RemoveSprite(key);
                textureOwners.Remove(t);Resources.UnloadAsset(t);textureBytes-=pair.Value.bytes;textures.Remove(pair.Key);
            }
            textureCandidates.Clear();textureSpriteKeys.Clear();
        }
        static void ReleaseSprite431(Sprite sprite){if(Application.isPlaying)UnityEngine.Object.Destroy(sprite);else UnityEngine.Object.DestroyImmediate(sprite);}
        void RemoveSprite(string key){var entry=sprites[key];if(entry.slots!=null)entry.slots[entry.slot]=null;ReleaseSprite431(entry.sprite);sprites.Remove(key);SpriteEvictions++;}
        public void Dispose(){
            DestroyRuntimeTexture(ref cameraBindingLatch);
            DestroyRuntimeTexture(ref cameraBindingGrille);
            DestroyRuntimeTexture(ref cameraBindingTarget);
            DestroyRuntimeTexture(ref cameraBindingHalo);
            DestroyRuntimeTexture(ref cameraBindingFitting);
            DestroyRuntimeTexture(ref coilFill);
            DestroyRuntimeTexture(ref blueprintRoll);
            DestroyRuntimeTexture(ref winterParticles);
            for (int hp = 0; hp < syrupDurability.Length; hp++) DestroyRuntimeTexture(ref syrupDurability[hp]);
            for (int hp = 0; hp < reservoirPressure.Length; hp++) DestroyRuntimeTexture(ref reservoirPressure[hp]);
            for (int hp = 0; hp < capsulePressure.Length; hp++) DestroyRuntimeTexture(ref capsulePressure[hp]);
            if(soilCrumb443){if(Application.isPlaying)UnityEngine.Object.Destroy(soilCrumb443);else UnityEngine.Object.DestroyImmediate(soilCrumb443);soilCrumb443=null;}disposed=true;powerPreparationQueue.Clear();Array.Clear(powerPreparationQueued,0,powerPreparationQueued.Length);Array.Clear(powerPreparationIndex,0,powerPreparationIndex.Length);powerGeometryOwner=null;powerPreparationRunning=false;foreach(var e in sprites.Values){if(e.slots!=null)e.slots[e.slot]=null;ReleaseSprite431(e.sprite);}sprites.Clear();pinnedTextures.Clear();pinnedSprites=0;foreach(var e in textures.Values)if(!externalTextures.Contains(e.texture))Resources.UnloadAsset(e.texture);textures.Clear();textureOwners.Clear();externalTextures.Clear();textureBytes=0;}
        static void DestroyRuntimeTexture(ref Texture2D texture)
        {
            if (!texture) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
            else UnityEngine.Object.DestroyImmediate(texture);
            texture = null;
        }
    }
}
