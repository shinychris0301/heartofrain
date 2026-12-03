using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HeartOfTheRain.M46 {
    // Pure sampling layer: Unity and the offline review consume these same poses.
    [Serializable] public class DebrisPiece {public string name;public int beforeHP;public float centerX,centerY,spinMultiplier=1,scaleMultiplier=1,angleDegrees,launchDelay;}
    [Serializable] public class DebrisProfile {public DebrisPiece[] pieces;public float gravity,drag,pieceScale,canvasCells,launchSpeed,launchSpeedVariation,lift,finalSpeedMultiplier=1;[NonSerialized]internal string renderFamily,hitAccentKey,clearAccentKey;[NonSerialized]internal string[] pieceKeys;[NonSerialized]internal float[] crateAngles,crateSines,crateCosines,debrisSines,debrisCosines;}
    [Serializable] public class DrawSprite {public string bank,key;public int atlas,order,pieceId;internal int sequence;public float age,visualDuration,x,y,sx=1,sy=1,angle,alpha=1,glow;public bool masked,uiOverlay,gapTransit;public float red=1,green=1,blue=1;public DrawSprite Copy()=>(DrawSprite)MemberwiseClone();}
    public class TimedStep {
        public BoardStep step,group;public float start,expires,leadIn,holdAt,holdFor,windup;
        internal ReviewFx heldPowerLaunch;
        internal TurtlePayloadTiming turtlePayload;
        public float LocalAge(float time)=>BoardPlayback.ClockAge(time-start,leadIn,holdAt,holdFor,windup);
        // Unheld history retains its already elapsed timestamps. The compiler's
        // clamped event clock applies to the new held source tracks only.
        public float EventTime(float rawTime)=>start+(holdFor>0||windup>0?BoardPlayback.ClockTime(rawTime,leadIn,holdAt,holdFor,windup):rawTime-leadIn);
    }
    public sealed partial class BoardPresentation {
        public readonly Dictionary<string,DebrisProfile> profiles=new Dictionary<string,DebrisProfile>();
        public readonly List<TimedStep> history=new List<TimedStep>();
        public int columns,rows;public float bottom=-5,left=-1,right=11;public bool laserPowerBarriers;public bool GuardianRight452,EggScatter453,EggBedTransport455;public bool GrassViolets413,VaultTwenty430,CabinetColors431,SpiritRefill439,GuardianSeal442,SoilClear443,FlowerGrass447;
        Cell[] transitGaps;

        public void ConfigureGapTransit(LevelData level)
        {
            if(!level.UsesTopFedGapPresentation){transitGaps=null;return;}
            // Only holes between two playable parts of the same column can
            // reveal a falling body. The top and outer edges still clip it.
            transitGaps=(from column in level.activeCells.GroupBy(cell=>cell.x)
                let occupied=column.Select(cell=>cell.y).ToHashSet()
                let bottom=occupied.Min()
                from y in Enumerable.Range(bottom+1,Math.Max(0,occupied.Max()-bottom-1))
                where !occupied.Contains(y)
                select new Cell(column.Key,y)).ToArray();
        }

        bool InTransitGap(float x,float y)
        {
            foreach(var cell in transitGaps)
                if(Mathf.Abs(x-cell.x)<.001f&&Mathf.Abs(y-cell.y)<1f)return true;
            return false;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool VerificationUseLegacyDensityWork,MeasureSamplingCosts;
        // Same-APK control of checkpoint77 sampling work only; independent
        // of the older density and effect-transform comparison switches.
        public bool VerificationUseCheckpoint76Sampling;
        public struct SamplingCosts {public double bodiesMs,effectsMs,sortMs;}
        public SamplingCosts LastSamplingCosts {get;private set;}
#endif
        bool OptimizeDensity {get{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return !VerificationUseLegacyDensityWork;
#else
            return true;
#endif
        }}
        bool OptimizeSampling {get{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return !VerificationUseCheckpoint76Sampling;
#else
            return true;
#endif
        }}
        public void PrepareDebrisGeometry(){foreach(var pair in profiles)if(pair.Key=="crate")PrepareCrateGeometry(pair.Value);else PrepareDebrisTrig(pair.Value);}
        static void PrepareDebrisTrig(DebrisProfile profile){
            if(profile.debrisSines!=null&&profile.debrisSines.Length==profile.pieces.Length)return;
            int count=profile.pieces.Length;profile.debrisSines=new float[count];profile.debrisCosines=new float[count];
            for(int i=0;i<count;i++){float angle=profile.pieces[i].angleDegrees*Mathf.Deg2Rad;profile.debrisSines[i]=Mathf.Sin(angle);profile.debrisCosines[i]=Mathf.Cos(angle);}
        }
        static void PrepareCrateGeometry(DebrisProfile profile){
            if(profile.crateAngles!=null&&profile.crateAngles.Length==profile.pieces.Length)return;
            int count=profile.pieces.Length;profile.crateAngles=new float[count];profile.crateSines=new float[count];profile.crateCosines=new float[count];
            for(int i=0;i<count;i++){var p=profile.pieces[i];float angle=Mathf.Atan2(p.centerY,p.centerX)+.24f*Mathf.Sin(i*3.1f);profile.crateAngles[i]=angle;profile.crateSines[i]=Mathf.Sin(angle);profile.crateCosines[i]=Mathf.Cos(angle);}
        }
        public static float CameraHalfHeight(int c,int r,float aspect){return .5f*Mathf.Max(r+6.6f,(c+1.4f)/Mathf.Max(.2f,aspect));}
        static readonly string[] TileKeys={"tile0","tile1","tile2","tile3","tile4","tile5"};
        static readonly string[] TileBreakR1={"Tile_Lantern_Break","Tile_Leaf_Break","Tile_Heart_Break","Tile_Amethyst_Break","Tile_Sun_Break","Tile_WaterDrop_Break"};
        internal const float TileDebrisDuration=.88f;
        internal const float EggShellDuration=.86f;
        internal static readonly string[] EggShellKeys={"eggShell401_1","eggShell401_2","eggShell401_3","eggShell401_4","eggShell401_5","eggShell401_6"};
        // Removed obstacle bodies end at contact + .24s. Their fixed-position
        // impact must end at the same moment; flying fragments continue below.
        internal const float ObstacleClearAccentDuration=.24f;
        internal const float ObstacleHitAccentDuration=.26f;
        internal const float CrateBurstDuration=.52f;
        internal const float GhostBoxBurstDuration=.45f;
        internal const float EmeraldShatterDuration=.55f;
        internal const float VioletPetalDuration=.46f;
        internal const float SafeUnlockDuration=.56f;
        internal static float TileDebrisDrop(float age)=>1.65f*age*age;
        internal static float FragmentDownwardDrift(float age)=>.9f*Mathf.Max(0,age-.18f);
        static readonly Dictionary<string,string[]> BodyKeys=new Dictionary<string,string[]>();
        public static string BodyKey(Piece p){if(p.family=="volt"||p.family=="locker"||p.family=="coil"||p.family=="launcher")return p.family;if(p.family=="referencevault")return "referenceVault416";if(p.family=="swordrack")return p.hp>=11?"swordrack_closed":"swordrack_open";if(p.family=="crystal")return "crystalIcon";if(p.family=="emerald")return "emeraldIcon";if(p.family=="safe")return p.safeWidth>=7?"vaultWideLocked":"safeLocked";if(p.family=="gem")return TileKeys[p.color];if(p.family=="pail")return "pail_Full";if(p.family=="violet"&&p.hp>1)return "violet_1";return BodyHPKey(p.family,p.hp);}
        static string BodyHPKey(string family,int hp){string[] keys;if(!BodyKeys.TryGetValue(family,out keys)){keys=new string[16];for(int i=0;i<keys.Length;i++)keys[i]=family+"_"+i;BodyKeys[family]=keys;}return hp>=0&&hp<keys.Length?keys[hp]:family+"_"+hp;}
        static readonly Dictionary<string,string[]> HitKeys=new Dictionary<string,string[]>();
        static string HitKey(string family,int hp){string[] keys;if(!HitKeys.TryGetValue(family,out keys)){keys=new string[16];string prefix=family+"/"+(family=="pod"?"Pod":Prefix(family))+"_Hit_";for(int i=0;i<keys.Length;i++)keys[i]=prefix+i;HitKeys[family]=keys;}return hp>=0&&hp<keys.Length?keys[hp]:family+"/"+Prefix(family)+"_Hit_"+hp;}
        public static int PowerAtlas(int k){switch(k){case 4:return 9;case 5:return 10;case 7:return 19;case 11:return 29;case 16:return 40;default:return 6;}}
        public static string Idle(int atlas){return atlas==19?"OR_Idle":atlas==29?"RS_Idle":atlas==40?"GS_Idle":"Idle";}
        // M70 body density keeps world size; Seeker FX poses already include their own scale.
        public static float PowerDisplayScale(int atlas)=>atlas==29||atlas==40?1.4f:1f;
        public static string Prefix(string f){switch(f){case "case":return "Case";case "gate":return "Sluice";case "moss":return "Overgrowth";default:return "Stone";}}
        // M70 R2: creation follows a piece across match, gravity and idle.
        sealed class PowerBirth {public int atlas;public float start;}
        readonly Dictionary<int,PowerBirth> powerBirths=new Dictionary<int,PowerBirth>();
        readonly List<int> expiredBirths=new List<int>();
        struct Landing {public Motion motion;public float start;}
        readonly Dictionary<int,Landing> landings=new Dictionary<int,Landing>();
        // A safe early handoff can select a future motion before the previous
        // landing finishes. Retain that old pose until its original expiry.
        readonly Dictionary<int,Landing> priorLandings=new Dictionary<int,Landing>(128);
        readonly List<int> expiredLandings=new List<int>();
        public static string CreationClip(int atlas)=>atlas==19?"OR_Create":atlas==29?"RS_Create":atlas==40?"GS_Create":"Create";
        public static float CreationDuration(int atlas)=>atlas==29||atlas==40?.3f:.6f;
        public static void GeneratedBodyPhase(int atlas,float elapsed,float available,out string key,out float sampleAge){
            float duration=CreationDuration(atlas),window=Mathf.Min(duration,Mathf.Max(0,available));elapsed=Mathf.Max(0,elapsed);
            if(window>0&&elapsed<window){key=CreationClip(atlas);sampleAge=elapsed*duration/window;}
            else {key=Idle(atlas);sampleAge=Mathf.Max(0,elapsed-window);}
        }
        public void RegisterPowerCreation(Piece piece,float start){if(piece.family=="power")powerBirths[piece.id]=new PowerBirth{atlas=PowerAtlas(piece.power),start=start};}
        public void ClearPlayback(){
            history.Clear();powerBirths.Clear();landings.Clear();priorLandings.Clear();
            cachedStep=null;cachedSnapshot=null;
        }
        public void Add(BoardStep step,float start,float leadIn=0)=>AddTrack(step,start,leadIn,step);
        void AddTrack(BoardStep step,float start,float leadIn,BoardStep group,float holdAt=0,float holdFor=0,float windup=0,
            bool simultaneousRelease=false,TurtlePayloadTiming turtlePayload=null){
            foreach(var piece in step.created)
            {
                float born=start;
                if(piece.family=="power" && step.emissions!=null)
                    foreach(var flight in step.emissions)
                        if(flight.payload==ChapterPayload.Seeker && flight.targetId==piece.id)
                            born=start+BoardPlayback.ClockTime(flight.arrival,leadIn,holdAt,holdFor,windup);
                RegisterPowerCreation(piece,born);
            }
            if(step.kind=="gravity"||step.kind=="powerFall")foreach(var m in step.motion)if(m.landing>0){
                float contact=start+m.delay+m.seconds;Landing prior;
                if(landings.TryGetValue(m.id,out prior)&&contact>prior.start+.00001f&&prior.start+prior.motion.landing>start&&m.delay>0&&prior.start+prior.motion.landing<=start+m.delay+.00001f&&prior.motion.toX==m.fromX&&prior.motion.toY==m.fromY)priorLandings[m.id]=prior;
                landings[m.id]=new Landing{motion=m,start=contact};
            }
            if(step.playbackTracks!=null){foreach(var track in step.playbackTracks)AddTrack(track.Shown,start+track.start,track.leadIn,group,track.holdAt,track.holdFor,track.windup,track.simultaneousRelease,track.turtlePayload);return;}
            history.Add(new TimedStep{step=step,group=group,start=start,leadIn=leadIn,holdAt=holdAt,holdFor=holdFor,windup=windup,
                heldPowerLaunch=BoardPlayback.HeldPowerLaunch(step,holdAt,holdFor,simultaneousRelease),
                turtlePayload=turtlePayload,
                expires=start+BoardPlayback.ClockTime(HistoryLifetime(step),leadIn,holdAt,holdFor,windup)});
        }
        public void PruneHistory(float time){
            for(int i=history.Count-1;i>=0;i--)if(time>history[i].expires)history.RemoveAt(i);
            expiredLandings.Clear();foreach(var pair in landings)if(time>=pair.Value.start+pair.Value.motion.landing)expiredLandings.Add(pair.Key);
            foreach(int id in expiredLandings)landings.Remove(id);
            expiredLandings.Clear();foreach(var pair in priorLandings)if(time>=pair.Value.start+pair.Value.motion.landing)expiredLandings.Add(pair.Key);
            foreach(int id in expiredLandings)priorLandings.Remove(id);
        }
        public float HistoryLifetime(BoardStep s){
            float end=Mathf.Max(1.1f,s.duration+.3f);if(GuardianSeal442)foreach(var hit in s.laserInterceptions)end=Mathf.Max(end,hit.time+.72f);
            foreach(var c in s.collections)end=Mathf.Max(end,c.arrival+.3f);
            if(s.emissions!=null)foreach(var flight in s.emissions)end=Mathf.Max(end,flight.arrival+.55f);
            foreach(var d in s.damage)if(d.family=="sculpture" || d.family=="launcher")end=Mathf.Max(end,d.time+.93f);
            foreach(var r in s.removed)if(r.cause=="ghost_release")end=Mathf.Max(end,r.time+GhostBoxBurstDuration+.08f);
            foreach(var r in s.removed)if(r.cause=="safe_open")end=Mathf.Max(end,r.time+SafeUnlockDuration);
            foreach(var d in s.damage)if((ReferenceEmeraldVisual417||EmeraldColumns417||EmeraldBars418||EmeraldMixed419||EmeraldVertical421||EmeraldPayload422||EmeraldSlate428)&&d.family=="emerald")end=Mathf.Max(end,d.time+EmeraldChipSeconds417+.08f);foreach(var d in s.damage)if(GrassViolets413&&d.family=="violet")end=Mathf.Max(end,d.time+.90f);foreach(var d in s.damage)if(d.family=="egg"&&d.afterHP==0)end=Mathf.Max(end,d.time+(EggScatter453?1.08f:EggShellDuration)+.08f);
            if(s.powerPlan!=null){foreach(var f in s.powerPlan.effects??new ReviewFx[0])end=Mathf.Max(end,f.start+f.duration+1);foreach(var b in s.powerPlan.beams??new ReviewBeam[0])end=Mathf.Max(end,b.end+1);foreach(var p in s.powerPlan.powers??new ReviewPower[0])end=Mathf.Max(end,p.end+1);}
            foreach(var d in s.damage){DebrisProfile pr;if(!profiles.TryGetValue(d.family,out pr))continue;
                // A profile without gravity never falls off the board: keep its step
                // for a bounded time instead of for the rest of the level.
                if(pr.gravity<=0){end=Mathf.Max(end,d.time+4);continue;}
                foreach(var p in pr.pieces){float scale=pr.pieceScale*p.scaleMultiplier,half=pr.canvasCells*scale*.5f;
                    // Upper bound includes bomb amplification, variation, lift and launch delay.
                    float up=d.family=="crate"?6:(Mathf.Abs(pr.launchSpeed)+2*Mathf.Abs(pr.launchSpeedVariation))*Mathf.Max(1,Mathf.Abs(pr.finalSpeedMultiplier))*1.5f+Mathf.Abs(pr.lift)+3;
                    float distance=Mathf.Max(0,d.y+Mathf.Abs(p.centerY)+half-bottom);
                    float flight=(up+Mathf.Sqrt(up*up+2*pr.gravity*distance))/pr.gravity;
                    end=Mathf.Max(end,d.time+p.launchDelay+.1f+flight+1);
                }
            }
            return end;
        }
        sealed class DrawBuffer:List<DrawSprite>{public readonly List<DrawSprite> pool=new List<DrawSprite>();}
        readonly DrawBuffer drawBuffer=new DrawBuffer();
        DrawSprite[] sortScratch=Array.Empty<DrawSprite>();readonly int[] orderCounts=new int[256];
        public void ReserveDrawCapacity(int capacity){
            if(drawBuffer.Capacity<capacity)drawBuffer.Capacity=capacity;
            if(drawBuffer.pool.Capacity<capacity)drawBuffer.pool.Capacity=capacity;
            while(drawBuffer.pool.Count<capacity)drawBuffer.pool.Add(new DrawSprite());
            if(sortScratch.Length<capacity)Array.Resize(ref sortScratch,capacity);
        }
        void SortDraws(List<DrawSprite> list){
            if(!OptimizeDensity){for(int i=0;i<list.Count;i++)list[i].sequence=i;list.Sort((a,b)=>{int order=a.order.CompareTo(b.order);return order!=0?order:a.sequence.CompareTo(b.sequence);});return;}
            int min=int.MaxValue,max=int.MinValue;for(int i=0;i<list.Count;i++){var d=list[i];d.sequence=i;min=Math.Min(min,d.order);max=Math.Max(max,d.order);}
            long range=(long)max-min+1;
            if(list.Count<32||range>orderCounts.Length){list.Sort((a,b)=>{int order=a.order.CompareTo(b.order);return order!=0?order:a.sequence.CompareTo(b.sequence);});return;}
            // Stable counting sort retains the exact submission sequence within
            // each layer, without comparing every pair of debris sprites.
            if(sortScratch.Length<list.Count)Array.Resize(ref sortScratch,Math.Max(list.Count,sortScratch.Length*2));
            Array.Clear(orderCounts,0,(int)range);for(int i=0;i<list.Count;i++)orderCounts[list[i].order-min]++;
            int offset=0;for(int i=0;i<range;i++){int count=orderCounts[i];orderCounts[i]=offset;offset+=count;}
            for(int i=0;i<list.Count;i++){var d=list[i];sortScratch[orderCounts[d.order-min]++]=d;}
            for(int i=0;i<list.Count;i++)list[i]=sortScratch[i];
        }
        readonly List<Piece> bodyCache=new List<Piece>();readonly HashSet<int> bodyIds=new HashSet<int>();
        readonly HashSet<int> contactRemovedBodies = new HashSet<int>();
        readonly Dictionary<int, (Piece pumpkin, float time)> concealedPumpkinStarts69 = new Dictionary<int, (Piece, float)>();
        public bool ConcealedPumpkinReveal69;
        internal string TurtleRemovalFamilyAtContact;
        internal bool RetireShellClearedObstacles;
        public bool FallingKnightBank;
        BoardStep cachedStep;BoardSnapshot cachedSnapshot;
        readonly Piece scratch=new Piece();
        readonly Dictionary<int,Removed> removals=new Dictionary<int,Removed>();readonly Dictionary<int,Motion> motions=new Dictionary<int,Motion>();readonly Dictionary<int,Piece> creations=new Dictionary<int,Piece>();
        readonly Dictionary<int,ChapterEmission> issuedBodies=new Dictionary<int,ChapterEmission>();
        readonly Dictionary<int,Piece> shuffledGems=new Dictionary<int,Piece>(128);
        // Current authored boards have at most 121 cells. Reserve before input
        // so the first dense hit cannot grow this per-frame lookup.
        readonly Dictionary<int,Damage> activeDamage=new Dictionary<int,Damage>(128);
        void CacheActiveDamage(BoardStep step,float age){
            activeDamage.Clear();if(step==null||!OptimizeDensity)return;
            foreach(var hit in step.damage){if(!(hit.time<=age))continue;Damage previous;if(!activeDamage.TryGetValue(hit.id,out previous)||hit.time>=previous.time)activeDamage[hit.id]=hit;}
        }
        Damage ActiveDamage(BoardStep step,int id,float age){if(!OptimizeDensity)return LastDamage(step,id,age);Damage hit;activeDamage.TryGetValue(id,out hit);return hit;}
        struct BasicHit {public Damage damage;public float at,age;}
        readonly Dictionary<int,BasicHit> recentBasicHits=new Dictionary<int,BasicHit>();
        void CacheBasicHits(float time){
            recentBasicHits.Clear();
            foreach(var entry in history){if(time<entry.start)continue;float local=entry.LocalAge(time);
                foreach(var damage in entry.step.damage){if(damage.family!="stone"&&damage.family!="moss"&&damage.family!="case"&&damage.family!="gate")continue;float age=local-damage.time;if(age<0||age>=.8f)continue;float at=entry.EventTime(damage.time);BasicHit old;if(!recentBasicHits.TryGetValue(damage.id,out old)||at>=old.at)recentBasicHits[damage.id]=new BasicHit{damage=damage,at=at,age=age};}
            }
        }
        Damage BodyDamage(BoardStep active,int id,float activeAge,float time,out float hitAge){
            var hit=ActiveDamage(active,id,activeAge);hitAge=hit==null?0:activeAge-hit.time;BasicHit recent;
            // Keep the active sample on equal contacts. A later visual phase can
            // retain the newest unfinished hit without retaining an old body.
            if(recentBasicHits.TryGetValue(id,out recent)&&(hit==null||recent.at>time-activeAge+hit.time+.00001f)){hit=recent.damage;hitAge=recent.age;}
            return hit;
        }
        void CacheShellClearedBodies(BoardStep step)
        {
            if (step.turtleRoll != null && step.turtleRoll.actorId > 0)
                foreach (var removal in step.removed)
                    if (removal.cause == "obstacle" &&
                        (RetireShellClearedObstacles || (GrassViolets413 && removal.piece.family == "violet") ||
                         (TurtleRemovalFamilyAtContact != null && removal.piece.family == TurtleRemovalFamilyAtContact)))
                        contactRemovedBodies.Add(removal.piece.id);
            if (step.playbackTracks != null)
                foreach (var track in step.playbackTracks)
                    CacheShellClearedBodies(track.step);
        }

        void CacheConcealedPumpkinStarts69(BoardStep source)
        {
            foreach (var pumpkin in source.created)
            {
                if (pumpkin.family != "pumpkin" || concealedPumpkinStarts69.ContainsKey(pumpkin.id)) continue;
                var cover = source.removed.Find(removal => removal.cause == "obstacle" && removal.piece.family == "violet" &&
                    removal.piece.x == pumpkin.x && removal.piece.y == pumpkin.y);
                if (cover == null || !removals.TryGetValue(cover.piece.id, out var contact)) continue;

                concealedPumpkinStarts69.Add(pumpkin.id, (pumpkin, contact.time));
                contactRemovedBodies.Add(cover.piece.id);
                // A chained power can retire a Pumpkin before the phase's end snapshot.
                if (bodyIds.Add(pumpkin.id)) bodyCache.Add(pumpkin);
            }
            if (source.playbackTracks != null)
                foreach (var track in source.playbackTracks)
                    CacheConcealedPumpkinStarts69(track.step);
        }

        void CacheBodies(BoardStep step,BoardSnapshot snapshot){
            if(step==cachedStep&&snapshot==cachedSnapshot)return;cachedStep=step;cachedSnapshot=snapshot;bodyCache.Clear();bodyIds.Clear();removals.Clear();motions.Clear();creations.Clear();shuffledGems.Clear();
            contactRemovedBodies.Clear();
            issuedBodies.Clear();
            concealedPumpkinStarts69.Clear();
            foreach(var p in snapshot.pieces){bodyCache.Add(p);bodyIds.Add(p.id);}
            if(step!=null){
            foreach(var p in step.after.pieces)if(bodyIds.Add(p.id))bodyCache.Add(p);
            if(step.kind=="shuffle")foreach(var p in step.after.pieces)if(p.family=="gem")shuffledGems[p.id]=p;
            foreach(var r in step.removed)removals[r.piece.id]=r;
            if (TurtleRoll51 && (RetireShellClearedObstacles || GrassViolets413 || TurtleRemovalFamilyAtContact != null)) CacheShellClearedBodies(step);
            if (ConcealedPumpkinReveal69) CacheConcealedPumpkinStarts69(step);
            foreach(var m in step.motion)motions[m.id]=m;
            foreach(var p in step.created)creations[p.id]=p;
            if(step.emissions!=null)foreach(var flight in step.emissions)
            {
                if(flight.payload==ChapterPayload.Pod)continue;
                issuedBodies[flight.targetId]=flight;
                if(creations.TryGetValue(flight.targetId,out var birth) && bodyIds.Add(birth.id))bodyCache.Add(birth);
            }
            // A local refill can be consumed by a later power in this same
            // scoped timeline. Its ID is in neither endpoint snapshot, but its
            // dated spawn/fall route still owns a visible body before that hit.
            if(TurtleRoll51&&TurtleRenderClock51.Applies(step))
                foreach(var removed in step.removed)
                    if(motions.ContainsKey(removed.piece.id)&&bodyIds.Add(removed.piece.id))
                        bodyCache.Add(removed.piece);
            }
            // Only rebuild this set on snapshot/step changes; keep sampling pooled.
            expiredBirths.Clear();foreach(var pair in powerBirths)if(!bodyIds.Contains(pair.Key))expiredBirths.Add(pair.Key);
            foreach(int id in expiredBirths)powerBirths.Remove(id);
        }
        static DrawSprite Draw(List<DrawSprite> list,string bank,string key,float age,float x,float y,int order=10,float scale=1,int atlas=0){
            var buffer=list as DrawBuffer;DrawSprite d;
            if(buffer!=null){while(buffer.pool.Count<=list.Count)buffer.pool.Add(new DrawSprite());d=buffer.pool[list.Count];}else d=new DrawSprite();
            d.bank=bank;d.key=key;d.age=age;d.visualDuration=0;d.x=x;d.y=y;d.order=order;d.sx=d.sy=scale;d.atlas=atlas;d.angle=d.glow=0;d.alpha=d.red=d.green=d.blue=1;d.masked=d.uiOverlay=d.gapTransit=false;d.pieceId=0;d.sequence=list.Count;list.Add(d);return d;
        }
        internal static Damage LastDamage(BoardStep step,int id,float age){Damage hit=null;if(step!=null)foreach(var d in step.damage)if(d.id==id&&d.time<=age&&(hit==null||d.time>=hit.time))hit=d;return hit;}
        static float Ease(float t){return Mathf.SmoothStep(0,1,Mathf.Clamp01(t));}
        // Fit the R2 gem canvases, then keep a five percent visual inset for
        // idle and animated poses without changing cell positions or input.
        static void FitGemToCell(DrawSprite body){
            float sx=Mathf.Abs(body.sx),sy=Mathf.Abs(body.sy),extent;
            if(body.angle==0)extent=Mathf.Max(sx,sy);
            else{float angle=body.angle*Mathf.Deg2Rad,c=Mathf.Abs(Mathf.Cos(angle)),s=Mathf.Abs(Mathf.Sin(angle));extent=Mathf.Max(c*sx+s*sy,s*sx+c*sy);}
            // The larger R2 tile bindings now occupy up to .49 cell radius.
            // Limit animated poses to their originating cell without changing
            // the authored aspect ratio of narrow leaves or water drops.
            const float limit=1f;
            if(extent>limit){float factor=limit/extent;body.sx*=factor;body.sy*=factor;}
            body.sx*=.95f;body.sy*=.95f;
        }
        // The model permutes gem colours in place. Gather visibly toward the
        // centre, exchange artwork only while hidden, and release to the same
        // cells. Fixed obstacles never join this presentation-only motion.
        static void ShufflePose(float age,float duration,int columns,int rows,ref float x,ref float y,ref float scale,out float alpha){
            float u=Mathf.Clamp01(age/Mathf.Max(.001f,duration));
            float gather=Mathf.Sin(u*Mathf.PI);
            float dx=.5f*(columns-1)-x,dy=.5f*(rows-1)-y;
            float distance=Mathf.Sqrt(dx*dx+dy*dy);
            // Stay within the originating active cell even on irregular masks;
            // a long journey could otherwise disappear behind adjacent holes.
            float amount=distance>0?Mathf.Min(.18f,.28f/distance)*gather:0;
            x+=dx*amount;y+=dy*amount;
            scale*=1-.88f*gather;
            alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1,gather));
        }
        // Keep snapshot ownership for offline/review callers. The live renderer
        // consumes SampleLive synchronously and never retains its pooled output.
        public List<DrawSprite> Sample(BoardStep active,BoardSnapshot idle,float time,float stepStart)=>SampleLive(active,idle,time,stepStart).Select(d=>d.Copy()).ToList();
        public List<DrawSprite> SampleLive(BoardStep active,BoardSnapshot idle,float time,float stepStart){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long bodyStamp=MeasureSamplingCosts?System.Diagnostics.Stopwatch.GetTimestamp():0;
#endif
            var list=drawBuffer;list.Clear();float age=time-stepStart;var snapshot=active==null?idle:active.before;CacheBodies(active,snapshot);CacheBasicHits(time);CacheActiveDamage(active,age);
            if(active!=null)foreach(var made in active.created)if(made.family=="power"&&!powerBirths.ContainsKey(made.id))RegisterPowerCreation(made,stepStart);
            foreach(var cached in bodyCache){
                var original = cached;
                issuedBodies.TryGetValue(cached.id,out var issued);
                bool awaitingBirth = issued != null && age < issued.arrival;
                if(awaitingBirth && cached.family!="gem")continue;
                float revealAt = -1f;
                if (ConcealedPumpkinReveal69 && concealedPumpkinStarts69.TryGetValue(cached.id, out var reveal))
                {
                    if (age < reveal.time) continue;
                    original = reveal.pumpkin;
                    revealAt = reveal.time;
                }
                var p=scratch;p.x=original.x;p.y=original.y;p.id=original.id;p.color=original.color;p.hp=original.hp;p.coverHP=original.coverHP;p.power=original.power;p.ownerId=original.ownerId;p.safeCoinCount=original.safeCoinCount;p.safeWidth=original.safeWidth;p.safeRevealEmeralds=original.safeRevealEmeralds;p.family=original.family;p.horizontal=original.horizontal;p.reverse=original.reverse;if(!p.IsAnchor)continue;if(AdvancedBody(list,p,active,age,time))continue;float scale=1,x=p.x,y=p.y,glow=0,landing=0,stretch=0,opacity=1;bool visible=true;string bank="body",key=BodyKey(p);int atlas=0;float sampleAge=time;
                bool gapTransit=false;
                if(active!=null){
                    Removed removed;removals.TryGetValue(p.id,out removed);
                    if (removed != null)
                    {
                        // A replacement can occupy the cleared cell at contact.
                        // Its outgoing body's particles remain independent.
                        bool instantBodyRemoval = contactRemovedBodies.Contains(p.id) || (GuardianSeal442 && removed.cause == "laser_intercept") ||
                            (FallingKnightBank && p.family == "ironseal" && removed.cause == "obstacle");
                        float end = removed.time + (instantBodyRemoval ? 0 : BoardPlayback.RemovalBodyHold(removed));
                        if (age >= end) visible = false;
                    }
                }
                float da;var damage=BodyDamage(active,p.id,age,time,out da);
                    if(damage!=null){if(p.family=="ghostbox"){
                            // A Spirit Box releases a ghost but normally remains on
                            // the board. Show its open, empty window until the
                            // spirit has risen, then close it for the next hit.
                            Removed released;bool finalRelease=removals.TryGetValue(p.id,out released)&&released.cause=="ghost_release";
                            if(da>=.04f&&da<(finalRelease?.8f:.62f))key="ghostbox_open";
                            scale=1+.035f*Mathf.Sin(Mathf.Clamp01(da/.18f)*Mathf.PI);
                        }else if(p.family=="crate"||p.family=="violet"||p.family=="coin"){if(da>=.1f){p.hp=Math.Max(1,damage.afterHP);key=BodyKey(p);}scale=1+.05f*Mathf.Sin(Mathf.Clamp01(da/.18f)*Mathf.PI);}
                        else if(p.family=="egg"){if(da>=.045f)key="eggCracked";scale=1+.08f*Mathf.Sin(Mathf.Clamp01(da/.22f)*Mathf.PI);}
                        else if(p.family=="ironseal"||p.family=="millcart"){p.hp=Math.Max(1,damage.afterHP);key=BodyKey(p);scale=1+.07f*Mathf.Sin(Mathf.Clamp01(da/.18f)*Mathf.PI);}
                        else if(da<.8f&&visible){bank="obstacle";key=HitKey(p.family,damage.beforeHP);sampleAge=da;}
                        else {p.hp=Math.Max(1,damage.afterHP);key=BodyKey(p);}}
                if(active!=null){
                    Removed removed;removals.TryGetValue(p.id,out removed);
                    Motion motion;motions.TryGetValue(p.id,out motion);
                    if(motion!=null){float motionAge;var pose=LocalCascadeContinuation.Segment(motion,age,out motionAge);float seconds=pose.seconds>0?pose.seconds:active.duration,u=Mathf.Clamp01((motionAge-pose.delay)/seconds);bool falling=active.kind=="gravity"||active.kind=="powerFall";
                        // Falling routes already own the exact path sample below.
                        // Do not calculate another easing/path distance whose x/y
                        // would be immediately overwritten, including multileg falls.
                        if(!falling||!OptimizeSampling){float e=active.kind=="reject"?Mathf.Sin(u*Mathf.PI):falling?TileFall.Progress(TileFall.Distance(pose),u):Ease(u);x=pose.fromX+(pose.toX-pose.fromX)*e;y=pose.fromY+(pose.toY-pose.fromY)*e;}
                        if(falling)TileFall.Position(motion,age,out x,out y);
                        bool inMotion=falling&&TileFall.Moving(motion,age);
                        if(inMotion&&(p.family=="gem"||p.family=="power"))stretch=.05f*Mathf.Sin(u*Mathf.PI);
                        gapTransit=transitGaps!=null&&inMotion&&
                            (p.family=="gem"||p.family=="power"||p.family=="millcart")&&InTransitGap(x,y);
                        if(falling&&pose.landing>0){float v=(motionAge-pose.delay-seconds)/pose.landing;if(v>0&&v<1)landing=Mathf.Sin(v*Mathf.PI)*Mathf.Exp(-2*v);y-=.075f*landing;}
                        if(pose.clipSpawn&&(motionAge<pose.delay||y>pose.spawnTop+1))visible=false;
                        if(visible && falling && pose.spawned && p.family=="volt" && TileFall.Moving(motion,age)){
                            var spark=Draw(list,"body","collectionGlint",sampleAge,x,y+.29f,11,.37f);
                            spark.masked=true;ColorEffect(spark,rose,.77f);
                        }
                        if(p.family=="pail"&&falling){bank="obstacle";key="pail/Pail_Fall";sampleAge=Mathf.Max(0,motionAge-pose.delay);}}
                    if(active.kind=="deliver"&&p.family=="pail"&&removed!=null){bank="obstacle";key="pail/Pail_Collect";sampleAge=age;}
                    if (revealAt >= 0)
                    {
                        float sinceContact = age - revealAt;
                        scale *= .65f + .35f * Ease(sinceContact / .22f) + .12f * Mathf.Sin(Mathf.Clamp01(sinceContact / .28f) * Mathf.PI);
                    }
                    else if(!awaitingBirth && creations.TryGetValue(p.id,out var made)){if(active.kind=="grow"){bank="obstacle";key="moss/Overgrowth_Grow";sampleAge=age;}else{p=made;if(issued!=null && p.family=="volt"){key="volt";scale=1+.16f*Mathf.Sin(Mathf.Clamp01((age-issued.arrival)/.20f)*Mathf.PI);}else if(p.family!="power")scale=.65f+.35f*Ease(age/.22f)+.12f*Mathf.Sin(Mathf.Clamp01(age/.28f)*Mathf.PI);}}
                    if(active.kind=="shuffle"&&p.family=="gem"){
                        ShufflePose(age,active.duration,columns,rows,ref x,ref y,ref scale,out opacity);
                        if(age>=active.duration*.5f){Piece shuffled;if(!shuffledGems.TryGetValue(p.id,out shuffled))throw new InvalidOperationException("Gem missing from shuffle snapshot");p=shuffled;key=BodyKey(p);}
                    }
                    if(active.powerPlan!=null&&p.family=="gem"){var tile=active.powerPlan.TileAt(p.x,p.y);if(tile!=null)glow=active.powerPlan.TargetGlow(tile,age);}
                    if(active.playbackTracks!=null&&p.family=="gem"&&motion==null)foreach(var track in active.playbackTracks){if(age<track.start||track.step.powerPlan==null)continue;float a=BoardPlayback.TrackAge(track,age);if(track.turtlePayload!=null)a=track.turtlePayload.TargetAge(p.x,p.y,a);var tile=track.step.powerPlan.TileAt(p.x,p.y);if(tile!=null)glow=Mathf.Max(glow,track.step.powerPlan.TargetGlow(tile,a));}
                }
                // A completed fall no longer blocks the next match. Retain
                // its short landing pose on bodies still at that cell.
                Landing landed=default(Landing);Motion upcoming;
                bool oldLanding=active!=null&&motions.TryGetValue(p.id,out upcoming)&&age<upcoming.delay&&priorLandings.TryGetValue(p.id,out landed);
                if(!oldLanding)oldLanding=(active==null||!motions.ContainsKey(p.id))&&landings.TryGetValue(p.id,out landed);
                if(oldLanding&&p.x==landed.motion.toX&&p.y==landed.motion.toY){float v=(time-landed.start)/landed.motion.landing;if(v>0&&v<1){landing=Mathf.Sin(v*Mathf.PI)*Mathf.Exp(-2*v);y-=.075f*landing;}}
                if(!visible)continue;
                if(p.family=="power"){
                    bank="originalPower";atlas=PowerAtlas(p.power);key=Idle(atlas);sampleAge=time;scale*=PowerDisplayScale(atlas);
                    PowerBirth birth;if(powerBirths.TryGetValue(p.id,out birth)&&birth.atlas==atlas&&time>=birth.start){
                        float bornAge=time-birth.start;GeneratedBodyPhase(atlas,bornAge,CreationDuration(atlas),out key,out sampleAge);
                        if(bornAge<10f/30f)Draw(list,"originalPower","StarCreate",bornAge,x,y,35,1,12).masked=true;
                    }
                    DrawCameraBindingMarker(list,p,damage,time,x,y);
                }
                int bodyOrder=(SpiritRefill439&&p.Swappable||EggBedTransport455&&(p.Swappable||p.family=="egg"||ReferenceChapterTwo&&p.family=="pumpkin"))&&active!=null&&(active.kind=="gravity"||active.kind=="powerFall")&&motions.ContainsKey(p.id)?9:10;
                var body=Draw(list,bank,key,sampleAge,x,y,bodyOrder,scale,atlas);body.pieceId=p.id;body.sx*=1-.5f*stretch+.10f*landing;body.sy*=1+stretch-.14f*landing;body.masked=true;body.gapTransit=gapTransit;body.glow=glow;body.alpha=opacity;
                if (p.family == "ironseal" && p.hp > 1) { body.red = .76f; body.green = .84f; }
                if (TurtleRoll51 && p.family == "millcart") TurtlePose51(body,p,active,age);
                else if (p.family == "millcart" && active?.kind == "cartTravel")
                    body.angle = 4 * Mathf.Sin(Mathf.Clamp01(age / active.duration) * 2 * Mathf.PI);
                if(FlowerGrass447&&p.family=="violet"&&p.hp>1)body.key="flowerBed447";
                if(p.family=="violet"&&p.hp>1&&!FlowerGrass447){
                    // Dense two-hit beds retain the existing blossom art. The
                    // smaller layer disappears on the first hit, so damage is
                    // legible without introducing a missing violet_2 sprite.
                    var dense=Draw(list,"body","violet_1",sampleAge,x-.06f,y+.04f,11,scale*.66f);
                    dense.pieceId=p.id;dense.alpha=opacity*.72f;dense.masked=true;
                }
                if(active!=null&&active.booster!=null)BoosterTimeline.Body(active,p,body,age);
                if(p.family=="gem")FitGemToCell(body);
            }
            // Effects are independent of the settling phase. Fragments survive into refill.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long effectStamp=MeasureSamplingCosts?System.Diagnostics.Stopwatch.GetTimestamp():0;
#endif
            foreach(var entry in history){if(time<entry.start)continue;float t=entry.LocalAge(time);var s=entry.step;
                if(s.powerPlan!=null)PowerEffects(list,entry,t,time);
                if(s.booster!=null)BoosterTimeline.Effects(list,s,t);
                foreach(var r in s.removed){float a=t-r.time;if(r.piece.family=="gem"&&(r.cause=="match"||r.cause=="power"||r.cause=="cart")&&a>=0&&a<TileDebrisDuration){var broken=Draw(list,"animation",TileBreakR1[r.piece.color],a,r.piece.x,r.piece.y-TileDebrisDrop(a),40);broken.visualDuration=TileDebrisDuration;broken.alpha=1-Ease((a-TileDebrisDuration+.22f)/.22f);broken.masked=true;}
                    if(r.piece.family=="volt" && a>=0 && a<.52f)
                        Scatter(list,new Vector2(r.piece.x,r.piece.y),a,r.piece.id,voltChips,5,.94f,.24f,.52f);
                    if(r.cause=="ghost_release"){
                        float releaseAge=a-.026f*((r.piece.x+3*r.piece.y)%4);
                        if(releaseAge>=0&&releaseAge<GhostBoxBurstDuration){
                        // The emitter retires only when its goal is exhausted.
                        // Fade its intact open chest; a broken medallion falsely
                        // suggested destruction on every ordinary release.
                        var burst=Draw(list,"body","ghostbox_open",releaseAge,r.piece.x,r.piece.y,42,1-.07f*Ease(releaseAge/GhostBoxBurstDuration));
                         burst.masked=true;
                        burst.alpha=.9f*(1-Ease((releaseAge-.20f)/.25f));
                        }
                    }
                    if(r.cause=="safe_open"&&a>=0&&a<SafeUnlockDuration){
                        float centerX=r.piece.x+(r.piece.family=="referencevault"?(ReferenceVaultWidth-1)*.5f:r.piece.safeWidth==4?1.5f:r.piece.safeWidth==9?4:r.piece.safeWidth==7?3:2),centerY=r.piece.y+(r.piece.family=="referencevault"?(ReferenceVaultHeight-1)*.5f:r.piece.safeWidth==4?1.5f:r.piece.safeWidth==9?2.5f:2);
                        var unlock=Draw(list,"body","collectionGlint",a,centerX,centerY,42,1.35f+1.3f*Ease(a/.25f));
                         unlock.masked=true;
                        unlock.alpha=1-Ease((a-.25f)/.31f);
                    }
                    if(r.cause=="delivery"&&t<1.1f)Draw(list,"obstacle","pail/Pail_Collection_FX",t,r.piece.x,r.piece.y,35).masked=true;}
                // Density is a property of the wave. Count each family once
                // instead of rescanning the same hits for every fragment source.
                int eggs=0,violets=0,crates=0;
                foreach(var d in s.damage){
                    switch(d.family){
                        case "egg":eggs++;break;
                        case "violet":violets++;break;
                        case "crate":crates++;break;
                    }
                }
                foreach(var d in s.damage)ObstacleEffects(list,d,t-d.time,s,eggs>=8,violets>=8,crates>=5);
                ChapterFlights(list,s,t);
                CollectionEffects(list,s,t);if(SoilClear443)SoilCrumbs443(list,s,t);
                foreach(var hit in s.laserInterceptions){float a=t-hit.time;if(GuardianSeal442){GuardianInterception442(list,hit,a,entry.group);continue;}if(a<0||a>=.18f)continue;var flash=Draw(list,"body","collectionGlint",a,hit.x,hit.y,44,.38f+.55f*Ease(a/.18f));flash.masked=true;flash.red=1;flash.green=GuardianSeal442?.82f:.3f;flash.blue=GuardianSeal442?.38f:.2f;flash.alpha=1-Ease(a/.18f);}
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            long sortStamp=MeasureSamplingCosts?System.Diagnostics.Stopwatch.GetTimestamp():0;
#endif
            SortDraws(list);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(MeasureSamplingCosts){double factor=1000.0/System.Diagnostics.Stopwatch.Frequency;LastSamplingCosts=new SamplingCosts{bodiesMs=(effectStamp-bodyStamp)*factor,effectsMs=(sortStamp-effectStamp)*factor,sortMs=(System.Diagnostics.Stopwatch.GetTimestamp()-sortStamp)*factor};}
#endif
            return list;
        }
        static bool AirbornePowerEffect(ReviewFx effect){
            if(effect.flightMotion>0)return effect.flightMotion!=3; // The ground shadow follows the board mask.
            switch(effect.clip){
                case "RS_Lift":case "GS_Lift":case "GS_Duplicate":case "GS_TwinFlash":
                case "RS_Flight":case "GS_Flight":case "RS_Trail":return true;
                default:return false;
            }
        }
        void PowerEffects(List<DrawSprite> list,TimedStep entry,float t,float time){
            var step=entry.step;
            var plan=step.powerPlan;
            var launch=entry.heldPowerLaunch;
            // The source can launch on time while its outgoing payload waits
            // for clearance from an earlier roll or fall.
            float sourceAge=launch==null?t:BoardPlayback.ClockAge(time-entry.start,entry.leadIn,0,0,entry.windup);
            foreach(var e in plan.effects??Array.Empty<ReviewFx>()){
                float passOpacity=1;
                float effectTime=entry.turtlePayload==null?t:entry.turtlePayload.EffectAge(e,t,out passOpacity);
                if(passOpacity<=0)continue;
                if(launch!=null&&e.x==launch.x&&e.y==launch.y){
                    bool sourcePose=e==launch||e.start<launch.start&&e.atlas==launch.atlas;
                    bool blastBurst=launch.clip=="Flash"&&(e.clip=="Rays"||e.clip=="StarBurst");
                    if(sourcePose||blastBurst)effectTime=sourceAge;
                    if(e==launch&&(e.clip=="OR_Channel"||e.clip=="RS_Lift"||e.clip=="GS_Lift")){
                        // Keep the source visible until its next authored pose
                        // can take over on the payload clock.
                        float handoff=e.start+e.duration;
                        effectTime=t<handoff?Math.Min(sourceAge,handoff-.0005f):t;
                    }
                    if(launch.clip=="Ignition"&&(e.clip=="Flight"||e.clip=="Jet")){
                        // The Rocket leaves its source immediately. While the
                        // lane waits, keep its heads inside the source cell.
                        float exit=launch.start+.45f/(Math.Abs(e.vx)+Math.Abs(e.vy));
                        effectTime=Math.Max(t,Math.Min(sourceAge,exit));
                    }
                }
                float age=effectTime-e.start;if(age<0||age>=e.duration)continue;var pose=plan.EffectTransform(e,age);
                var d=Draw(list,"originalPower",e.clip,age,pose.x,pose.y,e.order,pose.z,e.atlas);d.visualDuration=e.duration;d.angle=plan.EffectAngle(e,age);float opacity=e.ramp>0?Ease(age/e.ramp):1;
                // Flight bodies, payloads and their trails stay above the background
                // when their authored arc crosses an edge or an inactive cell.
                bool seekerEffect=!string.IsNullOrEmpty(e.clip)&&
                    (e.clip.StartsWith("RS_",StringComparison.Ordinal)||e.clip.StartsWith("GS_",StringComparison.Ordinal));
                d.masked=(e.flightMotion>0||seekerEffect)&&!AirbornePowerEffect(e);
                if(e.clip=="OR_Target")opacity*=1-Ease((age-e.duration+.08f)/.08f);
                if(e.clip=="OR_Orbit"||e.clip=="OR_SpinStars"||e.clip=="DO_SpinLight"||e.clip=="DO_SpinStars")opacity*=1-Ease((age-e.duration+.075f)/.075f);
                if(e.fadeIn>0)opacity*=Ease(age/e.fadeIn);if(e.fadeOut>0)opacity*=1-Ease((age-e.duration+e.fadeOut)/e.fadeOut);d.alpha=opacity*passOpacity;
            }
            foreach(var b in plan.beams??Array.Empty<ReviewBeam>()){float beamTime=entry.turtlePayload?.BeamAge(b,t)??t;float a=beamTime-b.start;if(a<0||beamTime>=b.end)continue;float progress=Mathf.Clamp01(a/b.travel);var start=ReviewPlan.BeamPoint(b,0);var end=ReviewPlan.BeamPoint(b,progress);float length=Vector2.Distance(start,end);float angle=Mathf.Atan2(end.y-start.y,end.x-start.x)*Mathf.Rad2Deg;
                if(length>.001f){var d=Draw(list,"originalPower","OR_Link",a,(start.x+end.x)*.5f,(start.y+end.y)*.5f,16,1,20);d.sx=length;d.angle=angle;d.alpha=(1-Ease((a-b.travel-.025f)/.16f))*(1-Ease((beamTime-b.end+.04f)/.04f));}
                if(a<b.travel){var d=Draw(list,"originalPower","OR_Packet",a,end.x,end.y,18,1,20);d.angle=angle;}}
            int sourceCount=0;foreach(var source in step.removed)if(source.cause=="source")sourceCount++;
            foreach(var p in plan.powers??Array.Empty<ReviewPower>()){
                float powerAge=launch!=null&&p.begin==0&&p.x==plan.originX&&p.y==plan.originY?sourceAge:t;
                if(powerAge<p.begin||powerAge>=p.end)continue;float charge=p.charge>0?Mathf.Clamp01((powerAge-p.end+p.charge)/p.charge):0;float appear=p.begin>0?Ease((powerAge-p.begin)/.12f):1;float x=p.x,y=p.y;
                // Approved merge sheets are authored horizontally. A vertical partner
                // moves into that visual pose; its real cell remains reserved by logic.
                bool slidesIntoCombo=p.begin==0&&p.y!=plan.originY&&sourceCount==2&&p.x==plan.originX;
                if(slidesIntoCombo){float u=Ease((powerAge-.15f)/.3f);float side=plan.originX+1<columns?1:-1;x+=(plan.originX+side-x)*u;y+=(plan.originY-y)*u;}
                string bodyKey=charge>0?"Charge":Idle(p.atlas);float bodyAge=charge>0?charge*.4f:powerAge-p.begin;
                float window=p.end-Mathf.Max(0,p.charge)-p.begin;bool forming=p.begin>0&&charge<=0&&window>0;
                if(forming)GeneratedBodyPhase(p.atlas,powerAge-p.begin,window,out bodyKey,out bodyAge);
                float reveal=forming?1:appear;
                var d=Draw(list,"originalPower",bodyKey,bodyAge,x,y,20,PowerDisplayScale(p.atlas)*(1+.13f*charge)*(.15f+.85f*reveal),p.atlas);d.alpha=reveal;
                if(p.atlas==29||p.atlas==40)d.masked=!slidesIntoCombo;
            }
        }
        void ObstacleEffects(List<DrawSprite> list,Damage d,float t,BoardStep step,bool denseEggs,bool denseViolets,bool denseCrates)
        {
            if (d.family == CameraBinding) { CameraBindingEffect(list, d, t, step); return; }
            if(t<0)return;if(GuardianSeal442&&d.family=="laser"){GuardianDebris442(list,d,t);return;}
            if(d.family=="coil" || d.family=="locker" || d.family=="sculpture" || d.family=="launcher" ||
                (FallingKnightBank && d.family=="ironseal" && d.afterHP==0))
            {
                ChapterImpact(list,d,t);
                return;
            }
            if (d.family == "camera" && CameraBindingPresentationEnabled)
            {
                CameraImpact(list, d, t);
                return;
            }
            if (d.family == "syrupbottle" && SyrupBottleDischargeEffects)
            {
                SyrupBottleImpact(list, d, t, step);
                return;
            }
            if (d.family == "ironseal" || d.family == "millcart" || d.family == "pumpkin" || d.family == "swordrack" || d.family == "camera" || d.family == "syrupbottle" || d.family == "referencevault")
            {
                if (t < .38f)
                {
                    var spark = Draw(list, "body", "collectionGlint", t, d.x, d.y + .10f * t, 42, .72f + t);
                    spark.red = 1;
                    spark.green = .78f;
                    spark.blue = .43f;
                    spark.alpha = 1 - Ease(t / .38f);
                    spark.masked = true;
                }
                return;
            }
            if (d.family == "cistern")
            {
                if (t < .28f)
                {
                    var glint = Draw(list, "body", "collectionGlint", t, d.x, d.y, 42, .52f + t);
                    glint.red = .45f;
                    glint.green = .89f;
                    glint.alpha = .92f * (1 - Ease(t / .28f));
                    glint.masked = true;
                }
                if (d.afterHP == 0 && t < .48f)
                    for (int i = 0; i < 6; i++)
                    {
                        float side = i < 3 ? -1 : 1;
                        float speed = 1.6f + (i % 3) * .52f;
                        var bead = Draw(list, "body", TileKeys[5], t, d.x + side * speed * t,
                            d.y + (.8f + (i % 3) * .45f) * t - 4 * t * t, 43, .20f - (i % 3) * .03f);
                        bead.angle = -side * 34;
                        bead.alpha = 1 - Ease((t - .16f) / .32f);
                        bead.masked = true;
                    }
                return;
            }
            if(d.family=="egg"){
                if(t<ObstacleClearAccentDuration){var glint=Draw(list,"body","collectionGlint",t,d.x,d.y,42,.48f+.28f*Ease(t/.16f));
                    glint.alpha=.65f*(1-Ease(t/ObstacleClearAccentDuration));glint.masked=true;}
                if(d.afterHP==0&&t>=.04f&&t<(EggScatter453?1.08f:EggShellDuration)){
                    float age=t-.04f;
                    // Dense cascades retain three readable shell chips per egg;
                    // their independent arcs continue through refill, then fade.
                    // New Level41 keeps larger chips opaque until their wider arcs are readable.
                    int count=denseEggs?3:6;
                    int variant=(d.x*17+d.y*31)%6;
                    for(int i=0;i<count;i++){
                        int part=(i+variant)%6;float side=(i%2==0?-1:1);
                        float vx=side*(EggScatter453?1.15f+.28f*(part%3):.72f+.21f*(part%3));
                        float vy=1.15f+.22f*(part%4);
                        float drag=EggScatter453?1.25f:1.7f;
                        float x=d.x+side*(EggScatter453?.18f:.10f)+vx*(1-Mathf.Exp(-age*drag))/drag;
                        float y=d.y+.05f+vy*age-4.9f*age*age;
                        var shell=Draw(list,"body",EggShellKeys[part],age,x,y,43,EggScatter453?.82f+.08f*(part%3):.70f+.06f*(part%3));
                        shell.angle=side*(22+age*(190+part*21));
                        shell.alpha=1-Ease((age-(EggScatter453?.72f:.52f))/.30f);shell.masked=true;
                    }
                }
                return;
            }
            if(d.family=="violet"){
                if(GrassViolets413){
                    // Individual, visible leaves travel away and fall; no stationary purple halo.
                    const float life=.82f;int leafCount=denseViolets?2:3;if(t<life)for(int i=0;i<leafCount;i++){
                        float side=i==0?-1:i==1?1:.24f,phase=(d.x*7+d.y*11+i)%5;
                        float x=d.x+side*(.07f+(.72f+phase*.06f)*t);
                        float y=d.y+.08f+(1.08f+phase*.10f)*t-3.65f*t*t;
                        bool flowers=FlowerGrass447&&d.beforeHP>1;var leaf=Draw(list,"body",flowers?"flowerPetal447":"grassLeaf413",t,x,y,41,.78f+.10f*(i%2));
                        leaf.angle=side*(20+t*(145+phase*18));leaf.alpha=1-Ease((t-.48f)/.34f);leaf.masked=true;
                    }
                    return;
                }
                if(t<VioletPetalDuration){
                    var petals=Draw(list,"body","violetPetals324",t,d.x,d.y+.08f*Ease(t/VioletPetalDuration),41,.68f+.26f*Ease(t/.18f));
                    petals.masked=true;
                    petals.alpha=1-Ease((t-.22f)/.24f);
                }
                return;
            }
            if(d.family=="ghostbox"){
                if(t<ObstacleHitAccentDuration){var glow=Draw(list,"body","collectionGlint",t,d.x,d.y,32,.75f);glow.alpha=.75f*(1-Ease(t/ObstacleHitAccentDuration));glow.masked=true;}
                return;
            }
            if(d.family=="cabinet"){if(t<ObstacleClearAccentDuration){var star=Draw(list,"obstacle","cabinet/Star_Accent",t,d.x+.5f,d.y+.5f,32,.7f);star.alpha=1-Ease((t-ObstacleClearAccentDuration+.12f)/.12f);star.masked=true;}return;}
            if(d.family=="emerald"){
                if(ReferenceEmeraldVisual417||EmeraldColumns417||EmeraldBars418||EmeraldMixed419||EmeraldVertical421||EmeraldPayload422||EmeraldSlate428){EmeraldChips417(list,d,t);return;}
                if(t<EmeraldShatterDuration){
                    var emerald=step.before==null||step.before.pieces==null?null:step.before.pieces.FirstOrDefault(p=>p.id==d.id);
                    bool horizontal=emerald!=null&&emerald.horizontal;
                    float tipX=d.x+(horizontal?(emerald.reverse?-1:1)*Mathf.Max(0,d.beforeHP-1):0);
                    float tipY=d.y+(horizontal?0:Mathf.Max(0,d.beforeHP-1));
                    if(t>=.08f){
                        var shards=Draw(list,"body",emerald!=null&&emerald.color==3?"amethystShatter324":"emeraldShatter324",t,tipX,tipY+.08f*Ease(t/EmeraldShatterDuration),41,.68f+.28f*Ease((t-.08f)/.2f));
                         shards.masked=true;
                        shards.alpha=1-Ease((t-.33f)/.22f);
                    }
                    if(t<ObstacleHitAccentDuration){
                    var glint=Draw(list,"body","collectionGlint",0,
                        tipX,tipY,42,.45f);
                    glint.alpha=1-Ease(t/ObstacleHitAccentDuration);glint.masked=true;
                    }
                }
                return;
            }
            if(d.family=="crystal"||d.family=="pod")t-=.1f;if(t<0)return;
            DebrisProfile pr;if(!profiles.TryGetValue(d.family,out pr))return;
            if(pr.renderFamily!=d.family||pr.pieceKeys==null||pr.pieceKeys.Length!=pr.pieces.Length){
                pr.renderFamily=d.family;pr.pieceKeys=new string[pr.pieces.Length];for(int i=0;i<pr.pieces.Length;i++)pr.pieceKeys[i]=d.family+"/"+pr.pieces[i].name;
                string hit=d.family=="crate"?"Star_Accent":d.family=="gate"?"Sluice_Hit_Accent":d.family=="crystal"?"Crystal_Impact_Burst":d.family=="pod"?"Pod_Hit_Accent":Prefix(d.family)+"_Hit_Accent";
                string clear=d.family=="crate"?"Star_Accent":d.family=="gate"?"Sluice_Water_Release":d.family=="crystal"?"Crystal_Final_Burst":d.family=="pod"?"Pod_Release_Burst":Prefix(d.family)+"_Clear_Accent";
                pr.hitAccentKey=d.family+"/"+hit;pr.clearAccentKey=d.family+"/"+clear;
            }
            bool clearAccent=d.family=="crystal"||d.family=="pod"?d.afterHP==0:d.beforeHP==1;
            float accentDuration=clearAccent?ObstacleClearAccentDuration:ObstacleHitAccentDuration;
            if(d.family=="crate"&&clearAccent&&t<CrateBurstDuration){
                // Keep a few broad wood pieces visible after the plain crate breaks.
                var burst=Draw(list,"body","crateBurst325",t,d.x,d.y,42,.64f+.16f*Ease(t/.18f));
                 burst.masked=true;
                burst.alpha=1-Ease((t-.27f)/.25f);
            }else if(t<accentDuration){
                string breakClip=GameplayVisualR1.ObstacleBreakClip(d.family);
                var accent=clearAccent&&breakClip!=null?Draw(list,"animation",breakClip,t,d.x,d.y,32):Draw(list,"obstacle",pr.hitAccentKey,t,d.x,d.y,32);
                 accent.masked=true;
                if(clearAccent&&breakClip!=null)accent.visualDuration=accentDuration;
                accent.alpha=1-Ease((t-accentDuration+.10f)/.10f);
            }
            int kind=step.powerPlan==null?-1:step.powerPlan.kind;
            bool bomb=kind==2||kind==3||kind==9||kind==13||kind==18||kind==21,rocket=kind==4||kind==5||kind==6||kind==8||kind==12||kind==17,vertical=step.powerPlan!=null&&(kind==5||step.powerPlan.rocketVertical);
            // A row tool can break many crates in one contact. Three shaped
            // pieces per crate read as debris; eight per crate obscure the row.
            int cratePieceLimit=d.family=="crate"&&denseCrates?3:(d.beforeHP==1?6:4);
            bool cachedCrate=d.family=="crate"&&OptimizeDensity,cachedDebris=d.family!="crate"&&OptimizeDensity&&OptimizeSampling;int variation=(d.x*31+d.y*17)%11;
            float commonAge=t-.012f*(variation%4),commonExp=0;
            bool commonExpReady=cachedCrate;
            if(cachedCrate){PrepareCrateGeometry(pr);commonExp=Mathf.Exp(-commonAge*pr.drag);}else if(cachedDebris)PrepareDebrisTrig(pr);
            int k=0;for(int pieceIndex=0;pieceIndex<pr.pieces.Length;pieceIndex++){var p=pr.pieces[pieceIndex];if(d.family!="crate"&&p.beforeHP!=d.beforeHP)continue;if(d.family=="crate"&&k>=cratePieceLimit)break;int v=(d.x*31+d.y*17)%11;float a=t-p.launchDelay-.012f*(v%4);int i=k++;if(a<0)continue;float theta,speed,vx,vy,lift;
                if(d.family=="crate"){theta=cachedCrate?pr.crateAngles[i]:Mathf.Atan2(p.centerY,p.centerX)+.24f*Mathf.Sin(i*3.1f);speed=(2+.15f*(i%4))*(bomb?1.3f:1);vx=rocket?2.5f+.16f*i:(cachedCrate?pr.crateCosines[i]:Mathf.Cos(theta))*speed;vy=(cachedCrate?pr.crateSines[i]:Mathf.Sin(theta))*(rocket?.9f:speed);lift=.8f;}
                else {theta=p.angleDegrees*Mathf.Deg2Rad;speed=(pr.launchSpeed+pr.launchSpeedVariation*(i%3))*(d.beforeHP==1?pr.finalSpeedMultiplier:1)*(bomb?1.18f:1);vx=rocket?3.4f+.12f*i:(cachedDebris?pr.debrisCosines[pieceIndex]:Mathf.Cos(theta))*speed;vy=(cachedDebris?pr.debrisSines[pieceIndex]:Mathf.Sin(theta))*speed*(rocket?.8f:1);lift=pr.lift;}
                if(rocket&&vertical){vx=(cachedCrate?pr.crateCosines[i]:cachedDebris?pr.debrisCosines[pieceIndex]:Mathf.Cos(theta))*speed*.8f;vy=-1.2f-.09f*i;}vx*=.9f+.02f*v;vy*=.94f+.015f*v;
                float scale=pr.pieceScale*p.scaleMultiplier,half=pr.canvasCells*scale*.5f,x=d.x+p.centerX,y=d.y+p.centerY+(d.family=="crystal"?-.25f:0);
                x=Mathf.Clamp(x,left+half,right-half);vx=Mathf.Clamp(vx,(left+half-x)*pr.drag,(right-half-x)*pr.drag);
                bool common=(cachedCrate||cachedDebris)&&p.launchDelay==0;
                // Only zero-delay pieces have the identical age argument. The
                // first non-crate call evaluates the unchanged expression; later
                // zero-delay pieces reuse that exact float result.
                if(common&&!commonExpReady){commonExp=Mathf.Exp(-a*pr.drag);commonExpReady=true;}
                x+=vx*(1-(common?commonExp:Mathf.Exp(-a*pr.drag)))/pr.drag;y+=(vy+lift)*a-.5f*pr.gravity*a*a-FragmentDownwardDrift(a);
                if(y+half<bottom)continue;
                string fragmentKey=d.family=="crate"&&d.beforeHP>1
                    ?"crate/Strap_Tumble_"+(pieceIndex+1).ToString("00"):pr.pieceKeys[pieceIndex];
                var fragment=Draw(list,"obstacle",fragmentKey,a*p.spinMultiplier*(.86f+.026f*v),x,y,43,scale);
                 fragment.masked=true;
                fragment.alpha=Mathf.Clamp01((y+half-bottom)/.35f);
            }
        }
        Goal[] displayedGoals;readonly HashSet<long> displayedFloor409=new HashSet<long>();
        public bool GoalFlightsPending(float time){foreach(var e in history)foreach(var c in e.step.collections)if(time<e.EventTime(c.arrival))return true;return false;}
        public Goal[] DisplayGoals(BoardStep step,BoardSnapshot idle,float age)=>step==null?idle.goals:DisplayGoalsLive(step,idle,age).Select(g=>new Goal{family=g.family,count=g.count}).ToArray();
        public Goal[] DisplayGoalsLive(BoardStep step,BoardSnapshot idle,float age,float time=float.NaN){
            var source=step==null?idle.goals:step.before.goals;if(displayedGoals==null||displayedGoals.Length!=source.Length){displayedGoals=new Goal[source.Length];for(int i=0;i<source.Length;i++)displayedGoals[i]=new Goal();}var goals=displayedGoals;for(int i=0;i<goals.Length;i++){goals[i].family=source[i].family;goals[i].count=source[i].count;}
            // Later snapshots already contain earlier model deltas. Hold only
            // their unfinished flights in the displayed counter, once, until
            // arrival; the model and durable reward settlement are untouched.
            if(!float.IsNaN(time))foreach(var entry in history)if(!ReferenceEquals(entry.group,step))foreach(var c in entry.step.collections)if(time<entry.EventTime(c.arrival))foreach(var g in goals)if(g.family==c.family){g.count+=c.amount;break;}
            if((EmeraldBars418||EmeraldMixed419||EmeraldVertical421||EmeraldPayload422||EmeraldSlate428)&&goals.Length==2&&goals[0].family!="emerald"){var swap=goals[0];goals[0]=goals[1];goals[1]=swap;}
            if(SoilClear443&&rows==10&&goals.Length==2&&goals.Any(g=>g.family=="ghost")&&goals[0].family!="ghost"){var swap=goals[0];goals[0]=goals[1];goals[1]=swap;}
            if(EggScatter453&&goals.Length==2&&goals[0].family=="crate"&&goals[1].family=="egg"){var first=goals[0];goals[0]=goals[1];goals[1]=first;}
            if(TurtleRoll51&&ReferenceChapterTwo&&rows==11&&goals.Length==3&&goals[0].family=="crate"&&goals[1].family=="egg"&&goals[2].family=="millcart"){var first=goals[0];goals[0]=goals[1];goals[1]=first;}
            if(EggScatter453&&goals.Length==3&&goals[0].family=="crate"&&goals[1].family=="egg"&&goals[2].family=="floor"){
                var egg=goals[1];goals[1]=goals[2];goals[2]=egg;
            }
            if(GuardianRight452&&goals.Length==3){int Rank(string family)=>family==(rows==11?"egg":"crate")?0:family=="laser"?1:2;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(EmeraldVertical421&&goals.Length==3&&goals[1].family=="floor"&&goals[2].family=="violet"){
                var floor=goals[1];goals[1]=goals[2];goals[2]=floor;
            }
            if(EmeraldBank451&&goals.Length==3){int Rank(string family)=>family=="emerald"?0:family=="ghost"?1:2;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(EmeraldReverse440&&goals.Length==3){int Rank(string family)=>family=="emerald"?0:family=="crate"?1:2;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(EmeraldPayload422&&goals.Length==4){int Rank(string family)=>family=="emerald"?0:family=="coin"?1:family=="crate"?2:3;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(VaultTwenty430&&goals.Length==4){int Rank(string family)=>family=="ghost"?0:family=="coin"?1:family=="violet"?2:3;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(CabinetColors431&&goals.Length==2&&(goals[0].family=="crate"||goals[0].family=="egg")&&goals[1].family=="rainlight"){var first=goals[0];goals[0]=goals[1];goals[1]=first;}
            if(CabinetColors431&&TurtleRoll51&&ReferenceChapterTwo&&columns==8&&rows==10&&goals.Length==2&&goals[0].family=="millcart"&&goals[1].family=="rainlight"){var first=goals[0];goals[0]=goals[1];goals[1]=first;}
            if(CabinetColors431&&goals.Length==3){int Rank(string family)=>family=="rainlight"?0:family=="violet"?1:2;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(CabinetColors431&&rows==11&&goals.Length==3&&goals.Any(g=>g.family=="crate")&&goals.Any(g=>g.family=="floor")){int Rank(string family)=>family=="crate"?0:family=="rainlight"?1:2;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(CabinetColors431&&rows==11&&goals.Length==3&&goals.Any(g=>g.family=="ghost")){int Rank(string family)=>family=="ghost"?0:family=="rainlight"?1:2;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(CabinetColors431&&goals.Length==4&&goals.Any(g=>g.family=="violet")){int Rank(string family)=>family=="coin"?0:family=="rainlight"?1:family=="violet"?2:3;for(int i=1;i<goals.Length;i++){var g=goals[i];int j=i-1;while(j>=0&&Rank(goals[j].family)>Rank(g.family)){goals[j+1]=goals[j];j--;}goals[j+1]=g;}}
            if(step==null)return goals;
            if(step.floorChanges!=null&&step.floorChanges.Count>0){
                displayedFloor409.Clear();foreach(var c in step.before.coveredFloorCells??Array.Empty<Cell>())displayedFloor409.Add(((long)c.x<<32)|(uint)c.y);
                int added=0;foreach(var c in step.floorChanges)if(c.time<=age+.00001f&&displayedFloor409.Add(((long)c.x<<32)|(uint)c.y))added++;
                foreach(var g in goals)if(g.family=="floor"){g.count-=added;break;}
            }
            foreach(var r in step.removed){
                string family=r.piece.family;
                if((r.cause!="obstacle"&&r.cause!="delivery")||family=="pod"||family=="cabinet")continue;
                // Chapter Two source obstacles credit the goal when their flight arrives.
                if(ReferenceChapterTwo&&(family=="camera"||family=="syrupbottle")&&step.collections.Any(c=>c.family==family&&c.x==r.piece.x&&c.y==r.piece.y))continue;
                float when=r.time+(r.cause=="obstacle"?.24f:0);
                if(age>=when)foreach(var g in goals)if(g.family==family){g.count--;break;}
            }
            foreach(var c in step.collections)if(age>=c.arrival)foreach(var g in goals)if(g.family==c.family){g.count-=c.amount;break;}
            if(step.kind=="grow"&&age>=.3f)foreach(var g in goals)if(g.family=="moss"){g.count++;break;}return goals;
        }
    }
}
