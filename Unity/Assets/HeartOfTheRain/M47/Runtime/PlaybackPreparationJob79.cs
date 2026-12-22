using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.M47 {
    // Managed presentation work only. The caller owns lifecycle/generation,
    // first-camera witness, bank readiness and all model/service callbacks.
    // Raw DTO contents and the published prefix are shared read-only; this job
    // defensively owns their array and the geometry/string-metadata containers.
    public sealed class PlaybackPreparationJob79:IDisposable {
        public enum WorkStage { BeforeBuild,AfterBuild,BeforeResources,AfterResources }
        [Serializable] public struct WorkTiming {
            public int CallerThreadId,WorkerThreadId;
            public long Frequency,QueuedAtTicks,StartedAtTicks,BuildStartedAtTicks,BuildFinishedAtTicks,
                ResourcesStartedAtTicks,ResourcesFinishedAtTicks,FinishedAtTicks;
            public double QueueWaitMs,BuildMs,PrefixValidationMs,ResourceMs,ControlledWorkMs,TotalMs;
        }
        public sealed class Result {
            public readonly List<BoardStep> Queue;
            public readonly CommandResourcePreparation.Plan Resources;
            public readonly WorkTiming Timing;
            public readonly long Generation;
            internal Result(List<BoardStep> queue,CommandResourcePreparation.Plan resources,WorkTiming timing,long generation){Queue=queue;Resources=resources;Timing=timing;Generation=generation;}
        }
        readonly object gate=new object();
        readonly CultureInfo culture;
        readonly bool checkpoint74;
        readonly long generation;
        readonly int callerThreadId;
        readonly Func<bool> cancellation;
        BoardStep[] raw;
        LevelData geometry;
        BoardStep prefix;
        CommandResourcePreparation resources;
        int cancelled;
        bool started,completed,taken;
        Result result;
        Exception error;
        WorkTiming timing;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Native opt-in tests may block/throw at a managed boundary. Hooks run
        // on the worker: they must never invoke Unity or touch live game state.
        [NonSerialized] public Action<WorkStage> VerificationWorkHook;
#endif
        public long Generation=>generation;
        public bool Started {get{lock(gate)return started;}}
        public bool IsCompleted {get{lock(gate)return completed;}}
        public WorkTiming Timing {get{lock(gate)return timing;}}
        public bool Cancelled=>Volatile.Read(ref cancelled)!=0;

        // Exercise the runtime compiler on a private, deterministic board while
        // Android loads the real level. The fixture never reaches the renderer
        // or the live level's move, save, and reward services.
        internal static int WarmPlanner(CommandResourcePreparation context,Func<bool> cancelled){
            const int size=5;
            var colors=new[]{1,2,4,5};
            var cells=new List<Cell>();
            var tiles=new List<GemCell>();
            var spawns=new List<Cell>();
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                cells.Add(new Cell(x,y));
                if(y==size-1)spawns.Add(new Cell(x,y));
                if(x==0&&y==0)continue;
                int color=colors[(x+2*y)%colors.Length];
                if((x==2&&(y==1||y==3))||(x==1&&y==2))color=1;
                if(x==2&&y==2)color=2;
                tiles.Add(new GemCell{x=x,y=y,color=color});
            }
            var level=new LevelData{id="playback-warmup",columns=size,rows=size,movesProposal=10,
                tileSeed=17,tilePaletteVersion=1,activeColors=colors,activeCells=cells.ToArray(),
                spawnPoints=spawns.ToArray(),initialTiles=tiles.ToArray(),
                obstacles=new[]{new ObstacleCell{x=0,y=0,family="stone",hp=3}},
                goals=new[]{new Goal{family="stone",count=1}}};
            var geometry=CaptureGeometry(level);
            int warmed=0;
            foreach(bool combo in new[]{false,true}){
                if(cancelled())break;
                var sample=new BoardModel(level,17);
                if(combo&&(!sample.InjectReviewPower(1,2,4)||!sample.InjectReviewPower(2,2,21)))
                    throw new InvalidOperationException("Warmup pair is unavailable");
                var command=sample.Swap(1,2,2,2);
                if(!command.accepted||!TryCreatePureSwapPrefix(command.steps,out var head))
                    throw new InvalidOperationException("Warmup swap is unavailable");
                var queue=BoardPlayback.BuildDetached(command.steps,geometry,false,cancelled:cancelled);
                if(queue.Count<2||!SameHead(queue[0],head))
                    throw new InvalidOperationException("Warmup compilation changed the swap");
                context.Build(queue);
                warmed++;
            }
            return warmed;
        }

        public PlaybackPreparationJob79(BoardStep[] immutableSteps,LevelData detachedGeometry,BoardStep publishedPrefix,CommandResourcePreparation detachedContext,bool capturedCheckpoint74,long generation){
            if(immutableSteps==null)throw new ArgumentNullException(nameof(immutableSteps));
            if(publishedPrefix==null)throw new ArgumentNullException(nameof(publishedPrefix));
            if(detachedContext==null)throw new ArgumentNullException(nameof(detachedContext));
            BoardStep expected;if(!TryCreatePureSwapPrefix(immutableSteps,out expected)||!SameHead(expected,publishedPrefix))throw new ArgumentException("A matching pure leading swap is required",nameof(publishedPrefix));
            raw=(BoardStep[])immutableSteps.Clone();geometry=CaptureGeometry(detachedGeometry);prefix=publishedPrefix;
            resources=detachedContext.Detach();checkpoint74=capturedCheckpoint74;this.generation=generation;
            callerThreadId=Thread.CurrentThread.ManagedThreadId;
            culture=CultureInfo.ReadOnly((CultureInfo)CultureInfo.CurrentCulture.Clone());
            cancellation=()=>Volatile.Read(ref cancelled)!=0;
        }
        public static LevelData CaptureGeometry(LevelData source){
            if(source==null)return null;
            bool turtle=source.UsesTurtleRoll;
            bool obstacleBasedTurtle=turtle&&source.UsesChapterThreeObstacles;
            // Both the swap handoff and its worker detach this geometry. Preserve
            // the timelines selected by the original level on either pass. The
            // Turtle planner only needs the count, including those inside a vault.
            IEnumerable<ObstacleCell> turtles=obstacleBasedTurtle?source.obstacles:null;
            if(obstacleBasedTurtle&&source.IsChapterTen)
                turtles=turtles.Concat(source.AllReferenceVaults().SelectMany(v=>v.payload??Array.Empty<ObstacleCell>()));
            return new LevelData{columns=source.columns,rows=source.rows,globalLevel=source.globalLevel,
                id=source.id,chapterTwoReferenceVersion=source.chapterTwoReferenceVersion,turtleRollVersion=turtle?1:0,
                chapterThreeReferenceVersion=source.chapterThreeReferenceVersion,
                chapterFourVersion=source.chapterFourVersion,
                chapterFiveVersion=source.chapterFiveVersion,
                chapterSixVersion=source.chapterSixVersion,
                chapterSevenVersion=source.chapterSevenVersion,
                chapterEightVersion=source.chapterEightVersion,
                chapterNineVersion=source.chapterNineVersion,
                chapterTenVersion=source.chapterTenVersion,
                blueprints=source.UsesChapterNineObstacles?source.blueprints?.Select(sheet=>new BlueprintDefinition{
                    x=sheet.x,y=sheet.y,width=sheet.width,height=sheet.height,
                    cells=sheet.cells?.Select(c=>new Cell(c.x,c.y)).ToArray()}).ToArray():null,
                chapterFourReferenceVersion=source.chapterFourReferenceVersion,
                topFedGapTransit=source.topFedGapTransit,
                referenceKnightReserve=source.referenceKnightReserve,
                obstacles=obstacleBasedTurtle?turtles.Where(cell=>cell.family=="millcart")
                    .Select(cell=>new ObstacleCell{x=cell.x,y=cell.y,family=cell.family,hp=cell.hp}).ToArray():null,
                anchoredCrates=source.anchoredCrates,fallingEggs=source.fallingEggs,laserPowerBarriers=source.laserPowerBarriers,guardianRayDirection452=source.guardianRayDirection452,
                spiritRefillVersion=turtle?source.spiritRefillVersion:0,
                activeCells=source.activeCells==null?null:source.activeCells.Select(c=>c==null?null:new Cell(c.x,c.y)).ToArray()};
        }
        public static bool TryCreatePureSwapPrefix(IList<BoardStep> source,out BoardStep head){
            head=null;if(source==null||source.Count<2)return false;var step=source[0];
            if(step==null||step.kind!="swap"||step.before==null||step.after==null||step.powerPlan!=null||step.booster!=null
                ||step.triggerOriginId!=0||step.triggerTime!=0||step.playbackTracks!=null&&step.playbackTracks.Count!=0
                ||step.damage==null||step.damage.Count!=0||step.removed==null||step.removed.Count!=0||step.created==null||step.created.Count!=0
                ||step.collections==null||step.collections.Count!=0||step.motion==null||step.motion.Count!=2
                ||step.motion[0]==null||step.motion[1]==null||step.motion[0].id==step.motion[1].id)return false;
            head=new BoardStep{kind=step.kind,label=step.label,duration=.12f,before=step.before,after=step.after,
                powerPlan=step.powerPlan,powerActivationId=step.powerActivationId,powerSourceSnapshot=step.powerSourceSnapshot,
                turtlePowerTrigger=step.turtlePowerTrigger,turtlePowerContacts=step.turtlePowerContacts,booster=step.booster,removed=step.removed,damage=step.damage,
                created=step.created,collections=step.collections,motion=step.motion};return true;
        }
        static bool SameHead(BoardStep a,BoardStep b)=>a!=null&&b!=null&&a.kind==b.kind&&a.label==b.label&&a.duration==b.duration
            &&a.triggerTime==b.triggerTime&&a.triggerOriginId==b.triggerOriginId&&ReferenceEquals(a.before,b.before)&&ReferenceEquals(a.after,b.after)
            &&ReferenceEquals(a.powerPlan,b.powerPlan)&&ReferenceEquals(a.booster,b.booster)&&ReferenceEquals(a.motion,b.motion)
            &&ReferenceEquals(a.damage,b.damage)&&ReferenceEquals(a.removed,b.removed)&&ReferenceEquals(a.created,b.created)
            &&ReferenceEquals(a.collections,b.collections)&&a.playbackTracks==null&&b.playbackTracks==null;
        static double Milliseconds(long ticks)=>ticks*(1000.0/Stopwatch.Frequency);
        void ThrowIfCancelled(){if(Cancelled)throw new OperationCanceledException("Playback preparation cancelled");}
        public void Start(){
            lock(gate){
                if(started||completed)return;
                started=true;timing=new WorkTiming{CallerThreadId=callerThreadId,Frequency=Stopwatch.Frequency,QueuedAtTicks=Stopwatch.GetTimestamp()};
                try{if(!ThreadPool.QueueUserWorkItem(_=>Run()))Complete(null,new InvalidOperationException("Unable to queue playback preparation"),timing);}
                catch(Exception ex){Complete(null,ex,timing);}
            }
        }
        void Run(){
            WorkTiming measured;BoardStep[] source;LevelData cells;BoardStep head;CommandResourcePreparation context;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Action<WorkStage> hook;
#endif
            lock(gate){measured=timing;source=raw;cells=geometry;head=prefix;context=resources;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                hook=VerificationWorkHook;
#endif
            }
            measured.StartedAtTicks=Stopwatch.GetTimestamp();measured.WorkerThreadId=Thread.CurrentThread.ManagedThreadId;
            measured.QueueWaitMs=Milliseconds(measured.StartedAtTicks-measured.QueuedAtTicks);
            lock(gate)timing=measured;
            var previousCulture=CultureInfo.CurrentCulture;
            Result output=null;Exception failure=null;
            void Boundary(WorkStage stage){ThrowIfCancelled();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if(hook!=null){long began=Stopwatch.GetTimestamp();try{hook(stage);}finally{measured.ControlledWorkMs+=Milliseconds(Stopwatch.GetTimestamp()-began);}}
#endif
                ThrowIfCancelled();}
            try{
                CultureInfo.CurrentCulture=culture;
                if(measured.WorkerThreadId==callerThreadId)throw new InvalidOperationException("Presentation work must run on a separate managed thread");
                Boundary(WorkStage.BeforeBuild);measured.BuildStartedAtTicks=Stopwatch.GetTimestamp();
                var queue=BoardPlayback.BuildDetached(source,cells,checkpoint74,cancelled:cancellation);
                measured.BuildFinishedAtTicks=Stopwatch.GetTimestamp();measured.BuildMs=Milliseconds(measured.BuildFinishedAtTicks-measured.BuildStartedAtTicks);
                lock(gate)timing=measured;
                Boundary(WorkStage.AfterBuild);long prefixAt=Stopwatch.GetTimestamp();
                if(queue.Count==0||!SameHead(queue[0],head))throw new InvalidOperationException("Detached compilation changed the published swap");
                queue[0]=head;measured.PrefixValidationMs=Milliseconds(Stopwatch.GetTimestamp()-prefixAt);
                Boundary(WorkStage.BeforeResources);measured.ResourcesStartedAtTicks=Stopwatch.GetTimestamp();
                var plan=context.Build(queue);
                measured.ResourcesFinishedAtTicks=Stopwatch.GetTimestamp();measured.ResourceMs=Milliseconds(measured.ResourcesFinishedAtTicks-measured.ResourcesStartedAtTicks);
                lock(gate)timing=measured;
                Boundary(WorkStage.AfterResources);ThrowIfCancelled();
                output=new Result(queue,plan,measured,generation);
            }catch(Exception ex){failure=ex;}
            finally{
                CultureInfo.CurrentCulture=previousCulture;measured.FinishedAtTicks=Stopwatch.GetTimestamp();measured.TotalMs=Milliseconds(measured.FinishedAtTicks-measured.StartedAtTicks);
                if(output!=null)output=new Result(output.Queue,output.Resources,measured,generation);
                Complete(output,failure,measured);
            }
        }
        void Complete(Result output,Exception failure,WorkTiming measured){
            lock(gate){
                if(completed)return;
                timing=measured;if(Cancelled){result=null;error=new OperationCanceledException("Playback preparation cancelled");}else{result=output;error=failure;}
                raw=null;geometry=null;prefix=null;resources=null;completed=true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                VerificationWorkHook=null;
#endif
            }
        }
        // The caller must additionally match Generation, board, bank and active
        // head before installing. Taking is once-only even for faults/cancels.
        public bool TryTake(out Result output,out Exception failure){
            lock(gate){output=null;failure=null;if(!completed||taken)return false;taken=true;
                if(Cancelled)failure=new OperationCanceledException("Playback preparation cancelled");else{output=result;failure=error;}
                result=null;error=null;return true;}
        }
        public void Cancel(){
            Interlocked.Exchange(ref cancelled,1);
            lock(gate){
                if(completed){result=null;error=new OperationCanceledException("Playback preparation cancelled");}
                else if(!started)Complete(null,new OperationCanceledException("Playback preparation cancelled"),new WorkTiming{CallerThreadId=callerThreadId,Frequency=Stopwatch.Frequency});
            }
        }
        public void Dispose()=>Cancel();
    }
}
