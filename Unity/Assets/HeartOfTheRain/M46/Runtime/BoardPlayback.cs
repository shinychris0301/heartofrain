using System;
using System.Collections.Generic;
using System.Linq;
namespace HeartOfTheRain.M46
{
    public sealed class PlaybackTrack { public BoardStep step; public float start,leadIn,holdAt,holdFor,windup;
        internal bool simultaneousRelease;
        internal bool turtleChain;
        internal TurtlePayloadTiming turtlePayload;
        // Retimed presentation copy of step when a shared hit waits (doc 486).
        // step stays the model step; draw and cue from Shown.
        public BoardStep view; public BoardStep Shown=>view??step; }
    public static class TileFall
    {
        public const float LandingSeconds=.10f;
        public static float Distance(FallLeg m){float x=m.toX-m.fromX,y=m.toY-m.fromY;return (float)Math.Sqrt(x*x+y*y);}
        public static float Distance(Motion m){if(m.path!=null&&m.path.Count>0){float length=0;foreach(var leg in m.path)length+=Distance(leg);return length;}float x=m.toX-m.fromX,y=m.toY-m.fromY;return (float)Math.Sqrt(x*x+y*y);}
        public static void Position(Motion m,float age,out float x,out float y){
            float segmentAge;var segment=LocalCascadeContinuation.Segment(m,age,out segmentAge);
            if(!ReferenceEquals(segment,m)){Position(segment,segmentAge,out x,out y);return;}
            if(m.path!=null&&m.path.Count>0){x=m.fromX;y=m.fromY;foreach(var leg in m.path){if(age<leg.delay)return;float elapsed=Math.Max(0,Math.Min(leg.seconds,age-leg.delay));float span=Distance(leg),travel=Travel(Duration(leg.distance)+elapsed)-leg.distance;float f=span>0?Math.Max(0,Math.Min(1,travel/span)):1;x=leg.fromX+(leg.toX-leg.fromX)*f;y=leg.fromY+(leg.toY-leg.fromY)*f;if(age<leg.delay+leg.seconds)return;}return;}
            float u=Math.Max(0,Math.Min(1,(age-m.delay)/m.seconds)),e=Progress(Distance(m),u);x=m.fromX+(m.toX-m.fromX)*e;y=m.fromY+(m.toY-m.fromY)*e;
        }
        static float Travel(float t){float ramp=TerminalSpeed/Acceleration;return t<=ramp?.5f*Acceleration*t*t:.5f*Acceleration*ramp*ramp+TerminalSpeed*(t-ramp);}
        public static bool Moving(Motion m,float age){float segmentAge;var segment=LocalCascadeContinuation.Segment(m,age,out segmentAge);if(!ReferenceEquals(segment,m))return Moving(segment,segmentAge);if(m.path==null||m.path.Count==0)return age>=m.delay&&age<m.delay+m.seconds;foreach(var leg in m.path)if(age>=leg.delay&&age<leg.delay+leg.seconds)return true;return false;}
        const float Acceleration=100,TerminalSpeed=28;
        public static float Duration(float distance){distance=Math.Abs(distance);float ramp=TerminalSpeed/Acceleration,span=.5f*Acceleration*ramp*ramp;return distance<=span?(float)Math.Sqrt(2*distance/Acceleration):ramp+(distance-span)/TerminalSpeed;}
        public static float Progress(float distance,float fraction){distance=Math.Abs(distance);if(distance<.0001f||fraction>=1)return 1;if(fraction<=0)return 0;float t=fraction*Duration(distance),ramp=TerminalSpeed/Acceleration;float travelled=t<=ramp?.5f*Acceleration*t*t:.5f*Acceleration*ramp*ramp+TerminalSpeed*(t-ramp);return Math.Min(1,travelled/distance);}
    }
    // Presentation only: retain every model snapshot, target and damage operation.
    // Track-local time skips idle anticipation; cells release independently of VFX tails.
    public static partial class BoardPlayback
    {
        internal const float LateFrameThreshold = .10f;
        struct PowerClock {public float model;public PlaybackTrack track;}
        static long Key(int x,int y)=>((long)x<<32)|(uint)y;
        // The standalone Swirl uses the original asset clock and schedules
        // its per-target contacts on that clock.
        internal static float PowerDurationScale(ReviewPlan plan)=>plan?.kind==7?ReviewPlan.RainbowSwirlPlaybackScale:1f;
        // The two Rocket recipes use distinct anticipation times. Later effects run at 1x.
        internal static float ComboWindupScale(ReviewPlan plan)=>plan?.kind==2?.64f:plan?.kind==6?.2f:.5f;
        static float CompressWindup(float time,float windup,float windupScale)=>
            windup>0?time-(1-windupScale)*Math.Min(Math.Max(0,time),windup):time;
        static float ComboWindup(ReviewPlan plan){
            if(plan==null)return 0;
            switch(plan.kind){
                case 2:case 3:case 6:case 10:return plan.primary;
                case 8:case 9:case 15:case 20:return plan.activation;
                case 12:case 13:case 14:
                    return plan.blasts?.Length>0?plan.blasts.Min(blast=>blast.start):
                        plan.effects?.FirstOrDefault(effect=>effect.clip=="RS_Lift")?.start??plan.primary;
                case 17:case 18:case 19:case BoardModel.DoubleGoldenSeekerCombo:return plan.launchTime;
                default:return 0;
            }
        }
        // A source can start at contact while its visible anticipation waits for
        // a causal payload dependency. Zero hold preserves every legacy clock.
        public static float ClockAge(float elapsed,float leadIn,float holdAt,float holdFor,float windup=0,float durationScale=1,float windupScale=.5f){
            float age=elapsed/durationScale+CompressWindup(leadIn,windup,windupScale);
            if(holdFor>0){
                float stop=CompressWindup(holdAt,windup,windupScale);
                if(age>stop)age=Math.Max(stop,age-holdFor/durationScale);
            }
            return windup>0?age+Math.Min(Math.Max(0,age),windupScale*windup)*(1/windupScale-1):age;
        }
        public static float ClockTime(float rawTime,float leadIn,float holdAt,float holdFor,float windup=0,float durationScale=1,float windupScale=.5f){
            return Math.Max(0,CompressWindup(rawTime,windup,windupScale)-CompressWindup(leadIn,windup,windupScale))*durationScale+
                (holdFor>0&&rawTime>holdAt?holdFor:0);
        }
        public static float TrackAge(PlaybackTrack track,float parentAge)=>ClockAge(parentAge-track.start,track.leadIn,track.holdAt,track.holdFor,track.windup,PowerDurationScale(track.step?.powerPlan),ComboWindupScale(track.step?.powerPlan));
        public static float TrackTime(PlaybackTrack track,float rawTime)=>track.start+ClockTime(rawTime,track.leadIn,track.holdAt,track.holdFor,track.windup,PowerDurationScale(track.step?.powerPlan),ComboWindupScale(track.step?.powerPlan));
        internal static float MatchContact(BoardStep step)
        {
            float contact=float.PositiveInfinity;
            foreach(var removal in step.removed)
                if(removal.cause=="match")contact=Math.Min(contact,removal.time);
            return float.IsPositiveInfinity(contact)?0:contact;
        }
        internal static float RemovalBodyHold(Removed removal)
        {
            switch(removal.cause){
                case "volt_generation":return 0;
                case "turtle_power":return 0;
                case "match":case "delivery":return 0;
                case "reel_retract":return .18f;
                case "obstacle":
                    if(removal.piece.family=="cabinet")return .8f;
                    if(removal.piece.family=="emerald")return .36f;
                    return .24f;
                case "safe_open":return .24f;
                default:return .035f;
            }
        }
        // A chained power whose blast reaches an obstacle that an earlier blast
        // in the chain also hit (or whose casing is still reacting) keeps its
        // own start. Its hit on that obstacle, the obstacle's removal and the
        // goal flight from that hit move later on a retimed copy of the step,
        // so HP steps still show in model order. The model step is unchanged.
        static BoardStep DeferSharedHits(BoardStep s,PlaybackTrack track,Dictionary<int,float> lastDamage,Dictionary<int,float> coverReady,List<PetalChange> priorPetals){
            Dictionary<int,float> shift=null;bool ghostShift=false;float ghostDelta=0;
            foreach(var d in s.damage){
                float ready=float.NegativeInfinity,previous;
                if(lastDamage.TryGetValue(d.id,out previous))ready=previous+.001f;
                if(coverReady.TryGetValue(d.id,out previous))ready=Math.Max(ready,previous);
                float delta=ready-TrackTime(track,d.time);if(delta<=.0005f)continue;
                if(shift==null)shift=new Dictionary<int,float>();
                float old;shift[d.id]=shift.TryGetValue(d.id,out old)?Math.Max(old,delta):delta;
                if(d.family=="ghostbox"){ghostShift=true;ghostDelta=Math.Max(ghostDelta,delta);}
            }
            // A child power may reach a cell before the parent's reel has
            // finished painting it. Keep the bed's reveal and its collection
            // flight in order without holding the entire power chain.
            Dictionary<long,float> petalClear=null;
            if(priorPetals!=null && s.petalChanges!=null)
                foreach(var change in s.petalChanges){
                    if(change.placed || change.swept)continue;
                    var bed=priorPetals.FindLast(p=>p.x==change.x&&p.y==change.y&&p.placed);
                    if(bed==null || TrackTime(track,change.time)>=bed.time+.16f)continue;
                    float ready=TrackAge(track,bed.time+.16f);
                    (petalClear??=new Dictionary<long,float>())[Key(change.x,change.y)]=ready;
                }
            if(shift==null&&petalClear==null)return s;
            shift??=new Dictionary<int,float>();
            float Later(float raw,float delta){
                float target=TrackTime(track,raw)+delta,lo=raw,hi=raw+2*delta+.01f;
                while(TrackTime(track,hi)<target)hi+=delta+.01f;
                for(int n=0;n<40;n++){float mid=.5f*(lo+hi);if(TrackTime(track,mid)<target)lo=mid;else hi=mid;}
                return hi;
            }
            var anchors=new Dictionary<long,float>();
            var copy=new BoardStep{kind=s.kind,label=s.label,duration=s.duration,triggerTime=s.triggerTime,triggerOriginId=s.triggerOriginId,before=s.before,after=s.after,powerPlan=s.powerPlan,booster=s.booster,
                powerActivationId=s.powerActivationId,powerSourceSnapshot=s.powerSourceSnapshot,turtlePowerTrigger=s.turtlePowerTrigger,turtlePowerContacts=s.turtlePowerContacts,
                created=s.created,motion=s.motion,floorChanges=s.floorChanges,obstacleContacts=s.obstacleContacts,emissions=s.emissions,turtleRoll=s.turtleRoll,playbackTracks=s.playbackTracks,laserInterceptions=s.laserInterceptions,obstacleSurfaces=s.obstacleSurfaces,
                petalChanges=s.petalChanges?.Select(p=>!p.placed&&!p.swept&&petalClear!=null&&petalClear.TryGetValue(Key(p.x,p.y),out float clear)
                    ?p.AtTime(clear):shift.TryGetValue(p.sourceId,out float delta)?p.AtTime(Later(p.time,delta)):p).ToList()};
            if (s.emissions != null && s.emissions.Any(e => BoardModel.ReservoirPayload(e.payload) && shift.ContainsKey(e.sourceId)))
                copy.emissions = s.emissions.Select(e => BoardModel.ReservoirPayload(e.payload) && shift.TryGetValue(e.sourceId, out float delta)
                    ? e.AtTimes(Later(e.contact, delta), Later(e.launch, delta), Later(e.arrival, delta)) : e).ToList();
            copy.damage=new List<Damage>(s.damage.Count);
            foreach(var d in s.damage){float delta;
                if(!shift.TryGetValue(d.id,out delta)){copy.damage.Add(d);continue;}
                float time=Later(d.time,delta);anchors[Key(d.x,d.y)]=Math.Max(anchors.TryGetValue(Key(d.x,d.y),out float a)?a:0,delta);
                copy.damage.Add(new Damage{x=d.x,y=d.y,id=d.id,family=d.family,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeCoverHP=d.beforeCoverHP,afterCoverHP=d.afterCoverHP,beforeColor=d.beforeColor,afterColor=d.afterColor,time=time,activation=d.activation});
                copy.duration=Math.Max(copy.duration,time+(s.duration-d.time));
            }
            copy.winterChanges=s.winterChanges?.Select(c=>c.kind=="snowman" && anchors.TryGetValue(Key(c.x,c.y),out float delay)
                ? c.AtTime(Later(c.time,delay)) : c).ToList();
            copy.removed=new List<Removed>(s.removed.Count);
            foreach(var r in s.removed){float delta;
                if(r.cause=="ghost_release"&&ghostShift)delta=ghostDelta;
                else if(r.cause=="source"||!shift.TryGetValue(r.cause=="reel_retract"?r.piece.FootprintOwnerId:r.piece.id,out delta)){copy.removed.Add(r);continue;}
                copy.removed.Add(new Removed{piece=r.piece,time=Later(r.time,delta),cause=r.cause});
            }
            copy.collections=new List<GoalCollection>(s.collections.Count);
            foreach(var c in s.collections){float delta;
                if(c.family=="petal"&&petalClear!=null&&petalClear.TryGetValue(Key(c.x,c.y),out float clear)){
                    copy.collections.Add(new GoalCollection{x=c.x,y=c.y,family=c.family,amount=c.amount,color=c.color,launch=clear+.08f,arrival=clear+.56f,offsetX=c.offsetX,offsetY=c.offsetY});
                    continue;
                }
                if(!anchors.TryGetValue(Key(c.x,c.y),out delta)||c.family=="gem"){copy.collections.Add(c);continue;}
                copy.collections.Add(new GoalCollection{x=c.x,y=c.y,family=c.family,amount=c.amount,color=c.color,launch=Later(c.launch,delta),arrival=Later(c.arrival,delta),offsetX=c.offsetX,offsetY=c.offsetY});
            }
            return copy;
        }
        static float LeadIn(BoardStep s,bool hit){
            if(s.powerPlan==null)return 0;
            switch(s.powerPlan.kind){
                // Player-triggered Rockets retain a brief charge after the swap.
                // Chained Rockets keep their existing contact-relative lead-in.
                case 4:case 5:return hit?.72f:.88f;
                case 21:return hit?.90f:.84f;
                case 7:return hit?1.28f:s.powerPlan.activation-ReviewPlan.RainbowSwirlChargeSeconds;
                case 11:case 16:return hit?.95f:.87f;
                default:return 0;
            }
        }
        static Dictionary<BoardStep,float> SimultaneousPowerReleases(IEnumerable<BoardStep> steps)
        {
            var leadIns=new Dictionary<BoardStep,float>();
            var cohorts=steps.Where(step=>step.kind=="power"&&
                (step.triggerOriginId!=0||step.triggerTime>0)&&step.turtlePowerTrigger?.alreadyQueued!=false)
                .GroupBy(step=>(step.triggerOriginId,step.triggerTime));
            foreach(var cohort in cohorts){
                var releases=cohort.Select(step=>(step,fx:PowerLaunchEffect(step.powerPlan)))
                    .Where(source=>source.fx!=null).ToArray();
                if(releases.Length<2)continue;
                // Preserve the first authored release in this wave. Other
                // siblings skip more anticipation without shortening their paths.
                float delay=releases.Min(source=>(source.fx.start-LeadIn(source.step,true))*PowerDurationScale(source.step.powerPlan));
                foreach(var source in releases)leadIns.Add(source.step,source.fx.start-delay/PowerDurationScale(source.step.powerPlan));
            }
            return leadIns;
        }
        // A late frame must not consume the whole input tween or newborn power
        // before intermediate poses reach the renderer. Other phases retain their clock.
        public static float VisibleAdvance(BoardStep step,float advance,float age=0){
            if(step==null)return advance;
            if(TurtleRenderClock51.Applies(step))return TurtleRenderClock51.LimitAdvance(step,advance,age);
            if(step.kind=="swap"){
                // Allow elapsed time through once the moving swap has been sampled.
                // Preserve one intermediate pose if its first frame would skip the tween.
                return age<=0&&step.duration>0&&advance>=step.duration?step.duration/3f:advance;
            }
            if(step.kind=="match"&&step.created.Count>0)return Math.Min(advance,step.duration/3f);
            // Ordinary 15/30/60 Hz frames use real elapsed time. The old
            // per-motion 28 ms cap stretched every fall at 30 Hz (and some
            // shorter route tails even at 60 Hz). Only an exceptional stall
            // needs pose protection; it must not become permanent slow motion.
            if(advance<=LateFrameThreshold)return advance;
            if(step.kind=="gravity"||step.kind=="powerFall")foreach(var m in step.motion){
                // Skip quiet anticipation normally, but sample the flight/settle
                // before a late frame can jump over the complete movement.
                float end=m.delay+m.seconds+m.landing;
                if(end-age>.0005f&&age+advance>m.delay){float next=Math.Min(end,Math.Max(age,m.delay)+Math.Min(1f/30,m.seconds/5));advance=Math.Min(advance,next-age);}
            }
            return advance;
        }
        // The fabric must have cleared a lane before its contents are actionable.
        internal const float BlueprintRollTime = .4f;
        internal const float BlueprintWindingSeconds = .19f;
        static float WinterReadyAt(WinterChange change) => change.time + (change.kind == "unroll" ? BlueprintRollTime : .22f);
        static void ReserveSheet(WinterChange change, LevelData geometry, Action<int,int,float> reserve)
        {
            if (change.kind != "unroll" || geometry?.blueprints == null) return;
            var sheet = geometry.blueprints[change.sheet];
            for (int y = sheet.y; y < sheet.y + sheet.height; y++)
            for (int x = sheet.x; x < sheet.x + sheet.width; x++)
                if (sheet.Contains(x,y)) reserve(x, y, WinterReadyAt(change));
        }
        static void MergeWinterEvents(BoardStep merged, PlaybackTrack track, LevelData geometry,
            Action<int,int,float> reserve, Dictionary<int,float> coverReady, ref float end)
        {
            if (merged.winterChanges == null) merged.winterChanges = new List<WinterChange>();
            foreach (var original in track.Shown.winterChanges)
            {
                var change = original.AtTime(TrackTime(track, original.time));
                if (change.kind == "unroll")
                {
                    // Power tracks overlap. Their last contact in presentation
                    // time may belong to a different track than the final pin.
                    foreach (var pin in merged.winterChanges)
                        if (pin.kind == "pin" && pin.sheet == change.sheet)
                            change.time = Math.Max(change.time, pin.time + .08f);
                    ReserveSheet(change,geometry,reserve);
                    // A child power can start before its parent reaches the last pin.
                    // Keep the hit effects on newly exposed occupants behind the
                    // winding paper. The flight and the model contact stay unchanged.
                    if (geometry?.IsChapterTen == true && geometry.blueprints != null && track.Shown.after?.pieces != null)
                    {
                        var sheet = geometry.blueprints[change.sheet];
                        float ready = change.time + BlueprintWindingSeconds;
                        foreach (var piece in track.Shown.after.pieces)
                        {
                            if (!sheet.Contains(piece.x,piece.y)) continue;
                            int id = piece.IsAnchor ? piece.id : piece.FootprintOwnerId;
                            if (!coverReady.TryGetValue(id,out var prior) || prior < ready)
                                coverReady[id] = ready;
                        }
                    }
                }
                merged.winterChanges.Add(change);
                end = Math.Max(end, WinterReadyAt(change));
            }
        }
        public static float InputStableAt(BoardStep s){
            float ready=0;foreach(var m in s.motion)ready=Math.Max(ready,m.delay+m.seconds);foreach(var d in s.damage)ready=Math.Max(ready,d.time);foreach(var r in s.removed)ready=Math.Max(ready,r.time);
            if(s.emissions!=null)foreach(var flight in s.emissions)ready=Math.Max(ready,flight.arrival);
            if(s.petalChanges!=null)foreach(var change in s.petalChanges)ready=Math.Max(ready,change.time);
            if(s.winterChanges!=null)foreach(var change in s.winterChanges)ready=Math.Max(ready,WinterReadyAt(change));
            if(s.playbackTracks!=null)foreach(var t in s.playbackTracks)if(t.step.powerPlan!=null)ready=Math.Max(ready,TrackTime(t,t.step.powerPlan.primary));
            if(HasTurtleTimeline51(s))ready=Math.Max(ready,TurtleTimelineStable51(s));
            return ready;
        }
        static bool HasTurtleTimeline51(BoardStep step){
            if(step.turtleRoll!=null)return true;
            if(step.playbackTracks!=null)foreach(var track in step.playbackTracks)if(HasTurtleTimeline51(track.step))return true;
            return false;
        }
        static float TurtleTimelineStable51(BoardStep step){
            float ready=0;
            if(step.turtleRoll!=null)ready=Math.Min(step.duration,step.turtleRoll.unrollStart+.18f);
            foreach(var move in step.motion)ready=Math.Max(ready,move.delay+move.seconds);
            if(step.playbackTracks!=null)foreach(var track in step.playbackTracks)
                ready=Math.Max(ready,TrackTime(track,TurtleTimelineStable51(track.step)));
            return ready;
        }
        // Stitch only consecutive gravity snapshots. Delivery, matches and new
        // power contacts remain boundaries owned by the model.
        static void ThrowIfCancelled(Func<bool> cancelled){if(cancelled!=null&&cancelled())throw new OperationCanceledException("Playback preparation cancelled");}
        // Model transit routes can turn into a covered lane before continuing
        // down behind beds. Preserve that elbow when scheduling the fall.
        static IEnumerable<Motion> ModelFallLegs(BoardStep step){
            foreach(var raw in step.motion){
                if(raw.path==null||raw.path.Count==0){yield return raw;continue;}
                for(int i=0;i<raw.path.Count;i++){var leg=raw.path[i];yield return new Motion{id=raw.id,fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY,spawned=raw.spawned&&i==0};}
            }
        }
        static void Fall(BoardStep output,List<BoardStep> falls,Dictionary<long,float> released,LevelData geometry,ref HashSet<long> authoredActive,float firstStart=0,Func<bool> cancelled=null,TurtleDeliverySchedule53 deliveries=null){
            var first=falls[0];var last=falls[falls.Count-1];output.after=last.after;
            var capsuleAxes=geometry?.UsesChapterFiveReferenceRules==true ? first.before.pieces
                .Where(p=>p.family=="fishcapsule" && p.IsAnchor).ToDictionary(p=>p.id,p=>p.horizontal) : null;
            if(geometry!=null&&authoredActive==null)authoredActive=new HashSet<long>(geometry.activeCells.Select(p=>Key(p.x,p.y)));
            var active=geometry==null?new HashSet<long>(first.before.pieces.Concat(last.after.pieces).Select(p=>Key(p.x,p.y))):authoredActive;
            var blockers=new HashSet<long>(last.after.pieces.Where(p=>!p.FallsIn(geometry)).Select(p=>Key(p.x,p.y)));
            var routes=new List<Motion>();var byId=new Dictionary<int,Motion>();
            bool columnEntrance=geometry!=null&&(
                geometry.globalLevel==54&&geometry.turtleRollVersion==1||
                geometry.globalLevel==56&&geometry.chapterTwoReferenceVersion==1||
                geometry.UsesTopFedGapPresentation);
            HashSet<long> cornerCells=null;
            var cornerPlan=geometry!=null&&geometry.globalLevel==54&&geometry.turtleRollVersion==1?TurtleCornerPlan54(falls,geometry,deliveries,out cornerCells):null;
            IEnumerable<(BoardStep fall,Motion raw)> Plan(){
                if(cornerPlan!=null){foreach(var entry in cornerPlan)yield return entry;yield break;}
                foreach(var fall in falls)foreach(var raw in ModelFallLegs(fall))yield return (fall,raw);
            }
            // Preserve first-seen route/leg order without a GroupBy, a second
            // per-owner leg list and another route dictionary traversal.
            foreach(var entry in Plan()){var fall=entry.fall;var raw=entry.raw;
                ThrowIfCancelled(cancelled);
                Motion move;
                if(!byId.TryGetValue(raw.id,out move)){
                    int top=(int)raw.toY,x=(int)raw.toX;while(active.Contains(Key(x,top+1))&&!blockers.Contains(Key(x,top+1)))top++;
                    if(raw.spawned&&geometry!=null&&geometry.spiritRefillVersion==1)top=geometry.rows-1;
                    if(raw.spawned&&columnEntrance)
                        for(int y=geometry.rows-1;y>=0;y--)
                            if(active.Contains(Key((int)raw.fromX,y))){top=y;break;}
                    move=new Motion{id=raw.id,fromX=raw.fromX,fromY=raw.fromY,toX=raw.toX,toY=raw.toY,spawned=raw.spawned,clipSpawn=raw.spawned,spawnTop=top,landing=TileFall.LandingSeconds};
                    byId.Add(raw.id,move);routes.Add(move);
                }else{
                    if(move.path==null)move.path=new List<FallLeg>{new FallLeg{fromX=move.fromX,fromY=move.fromY,toX=move.toX,toY=move.toY}};
                    move.path.Add(new FallLeg{fromX=raw.fromX,fromY=raw.fromY,toX=raw.toX,toY=raw.toY});move.toX=raw.toX;move.toY=raw.toY;
                }
            }
            var tails=new Dictionary<int,FallLeg>();var indices=new Dictionary<int,int>();
            var vacated=new Dictionary<long,float>();var previous=new Dictionary<long,FallLeg>();
            foreach(var entry in Plan()){var fall=entry.fall;var raw=entry.raw;
                ThrowIfCancelled(cancelled);
                var move=byId[raw.id];int index;indices.TryGetValue(raw.id,out index);indices[raw.id]=index+1;
                var leg=move.path==null?new FallLeg{fromX=raw.fromX,fromY=raw.fromY,toX=raw.toX,toY=raw.toY}:move.path[index];
                FallLeg tail;bool continuing=tails.TryGetValue(raw.id,out tail);float earliest=continuing?tail.delay+tail.seconds:firstStart;
                float offset=continuing?tail.distance+TileFall.Distance(tail):0;
                var cells=RouteCells(raw).ToList();
                if(capsuleAxes!=null && capsuleAxes.TryGetValue(raw.id,out bool horizontalCapsule)){
                    int dx=horizontalCapsule?1:0,dy=horizontalCapsule?0:1;
                    var companion=new Motion{fromX=raw.fromX+dx,fromY=raw.fromY+dy,toX=raw.toX+dx,toY=raw.toY+dy};
                    cells.AddRange(RouteCells(companion));
                }
                float ContactReady(){float ready=0;foreach(var cell in cells){float release;if(released.TryGetValue(cell.key,out release))ready=Math.Max(ready,release);}if(raw.fromX!=raw.toX){float release;if(released.TryGetValue(Key((int)raw.fromX,(int)raw.toY),out release))ready=Math.Max(ready,release);}return ready;}
                earliest=Math.Max(earliest,ContactReady());
                if(deliveries!=null)earliest=Math.Max(earliest,deliveries.CornerReady(raw));
                FallLeg ahead;
                // Existing neighbors also stagger; fresh portal feeds retain causal order.
                if(!continuing){int bottom=(int)raw.toY;while(active.Contains(Key((int)raw.fromX,bottom-1))&&!blockers.Contains(Key((int)raw.fromX,bottom-1)))bottom--;long section=Key((int)raw.fromX,bottom);if(previous.TryGetValue(section,out ahead))earliest=Math.Max(earliest,ahead.delay+.035f);previous[section]=leg;}
                float Start(float initial,float distance){
                    float ready=initial,originTime=TileFall.Duration(distance);
                    foreach(var cell in cells){float time;if(!vacated.TryGetValue(cell.key,out time))continue;float contactDistance=cell.distance;
                        if(cornerCells!=null&&cornerCells.Contains(cell.key)){
                            // A corner must be clear when a body approaches,
                            // before its centre reaches the cell. Convert the
                            // same .60-cell axis margin to this leg's distance.
                            float axis=Math.Max(Math.Abs(raw.toX-raw.fromX),Math.Abs(raw.toY-raw.fromY));
                            if(axis>0)contactDistance=Math.Max(0,contactDistance-.60f*TileFall.Distance(raw)/axis);
                        }
                        ready=Math.Max(ready,time-(TileFall.Duration(distance+contactDistance)-originTime));
                    }
                    return ready;
                }
                float start=Start(earliest,offset);
                // Only a tile whose route really needs to yield waits at a cell.
                // Other tiles and columns continue; there is no wave-wide landing barrier.
                if(continuing&&start>tail.delay+tail.seconds+.00001f){offset=0;start=Start(earliest,0);}
                float length=TileFall.Distance(raw),originTime=TileFall.Duration(offset);
                leg.delay=start;leg.distance=offset;leg.seconds=TileFall.Duration(offset+length)-originTime;
                if(deliveries!=null)deliveries.Arrived(fall,raw.id,raw.toX,raw.toY,start+leg.seconds);
                foreach(var cell in cells)if(cell.distance<length-.001f){float ready=start+TileFall.Duration(offset+Math.Min(length,cell.distance+1))-originTime;float prior;vacated.TryGetValue(cell.key,out prior);vacated[cell.key]=Math.Max(prior,ready+.015f);}
                if(!continuing)move.delay=start;move.seconds=start+leg.seconds-move.delay;tails[raw.id]=leg;
            }
            // Landing squash continues in presentation history. A new match
            // can react at contact, without a board-wide decorative pause.
            // Gravity removals are timed at the beam crossing after route
            // stitching, rather than disappearing at the beginning of a fall.
            output.removed=output.removed.Where(r=>r.cause!="laser_intercept").ToList();
            foreach(var fall in falls)foreach(var hit in fall.laserInterceptions){
                var move=byId[hit.powerId];move.landing=0;float contact=move.delay+move.seconds;
                output.laserInterceptions.Add(new LaserInterception{powerId=hit.powerId,laserId=hit.laserId,x=hit.x,y=hit.y,time=contact});
                var raw=fall.removed.First(r=>r.piece.id==hit.powerId&&r.cause=="laser_intercept");
                output.removed.Add(new Removed{piece=raw.piece,time=contact,cause=raw.cause});
            }
            if(output.laserInterceptions.Count>0&&output.playbackTracks!=null)output.playbackTracks.Add(new PlaybackTrack{step=new BoardStep{kind="laserIntercept",before=output.before,after=output.after,laserInterceptions=output.laserInterceptions,duration=output.laserInterceptions.Max(h=>h.time)+.18f}});
            foreach(var move in routes){output.motion.Add(move);output.duration=Math.Max(output.duration,move.delay+move.seconds);}
            output.duration=Math.Max(.08f,output.duration);
        }
        static IEnumerable<(long key,float distance)> RouteCells(Motion move){
            yield return (Key((int)move.fromX,(int)move.fromY),0);float distance=0;
            if(move.path==null||move.path.Count==0){
                int count=Math.Max(1,(int)(move.fromY-move.toY));float length=TileFall.Distance(move);
                for(int i=1;i<=count;i++){float f=(float)i/count;yield return (Key((int)Math.Round(move.fromX+(move.toX-move.fromX)*f),(int)Math.Round(move.fromY+(move.toY-move.fromY)*f)),distance+length*f);}yield break;
            }
            foreach(var leg in move.path){int count=Math.Max(1,(int)(leg.fromY-leg.toY));float length=TileFall.Distance(leg);for(int i=1;i<=count;i++){float f=(float)i/count;yield return (Key((int)Math.Round(leg.fromX+(leg.toX-leg.fromX)*f),(int)Math.Round(leg.fromY+(leg.toY-leg.fromY)*f)),distance+length*f);}distance+=length;}
        }
        static List<BoardStep> GravityRun(List<BoardStep> steps,ref int index){var run=new List<BoardStep>{steps[index]};while(index+1<steps.Count&&steps[index+1].kind=="gravity")run.Add(steps[++index]);return run;}
        static BoardStep PaceBloomCapture(BoardStep step)
        {
            // The mouth, stored piece and disappearance share the visual contact.
            // The model's actual capture and checkpoint remain on their original events.
            const float scale = .72f;
            return new BoardStep
            {
                kind = step.kind, label = step.label, duration = step.duration * scale,
                before = step.before, after = step.after,
                motion = step.motion.Select(bite => new Motion
                {
                    id = bite.id, fromX = bite.fromX, fromY = bite.fromY, toX = bite.toX, toY = bite.toY,
                    seconds = bite.seconds * scale
                }).ToList(),
                removed = step.removed.Select(piece => new Removed
                {
                    piece = piece.piece, cause = piece.cause, time = piece.time * scale
                }).ToList(),
                damage = step.damage.Select(hit => new Damage
                {
                    id = hit.id, x = hit.x, y = hit.y, family = hit.family,
                    beforeHP = hit.beforeHP, afterHP = hit.afterHP,
                    beforeColor = hit.beforeColor, afterColor = hit.afterColor,
                    activation = hit.activation, time = hit.time * scale
                }).ToList()
            };
        }
        public static List<BoardStep> Build(IEnumerable<BoardStep> source,LevelData geometry=null,bool localCascades=true,bool localContinuations=true)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return BuildCore(source,geometry,localCascades,localContinuations,LocalCascadeContinuation.VerificationUseCheckpoint74,null);
#else
            return BuildCore(source,geometry,localCascades,localContinuations,false,null);
#endif
        }
        // Pure managed compilation. Callers capture the development policy on
        // their own thread and own immutable raw DTOs/geometry for this call.
        public static List<BoardStep> BuildDetached(IEnumerable<BoardStep> source,LevelData geometry,bool checkpoint74,bool localCascades=true,bool localContinuations=true,Func<bool> cancelled=null)
            =>BuildCore(source,geometry,localCascades,localContinuations,checkpoint74,cancelled);
        static List<BoardStep> BuildCore(IEnumerable<BoardStep> source,LevelData geometry,bool localCascades,bool localContinuations,bool checkpoint74,Func<bool> cancelled,bool turtleTimeline=true)
        {
            ThrowIfCancelled(cancelled);
            var steps=source.ToList();var output=new List<BoardStep>();HashSet<long> authoredActive=null;
            if(turtleTimeline&&geometry!=null&&geometry.UsesTurtleRoll&&steps.Any(step=>step.turtleRoll!=null||step.kind=="power"))
                return BuildTurtleTimeline51(steps,geometry,localCascades,localContinuations,checkpoint74,cancelled);
            var simultaneousReleases=SimultaneousPowerReleases(steps);
            for(int i=0;i<steps.Count;i++){
                ThrowIfCancelled(cancelled);
                bool tool=steps[i].booster!=null&&steps[i].booster.kind!=BoosterKind.Atlas;
                if(steps[i].kind=="bloomCapture"){
                    output.Add(PaceBloomCapture(steps[i]));
                    continue;
                }
                if(steps[i].kind=="match"&&i+1<steps.Count&&steps[i+1].kind=="gravity"){
                    var s=steps[i];
                    // Keep extended obstacle state transitions on their original
                    // clock while open lanes refill at the match contact.
                    var matched=new BoardStep{kind="powerFall",label="Match and refill",duration=s.duration>.28f?s.duration:0,before=s.before,after=s.after,removed=s.removed,damage=s.damage,created=s.created,collections=s.collections,floorChanges=s.floorChanges,petalChanges=s.petalChanges,winterChanges=s.winterChanges,obstacleContacts=s.obstacleContacts,playbackTracks=new List<PlaybackTrack>{new PlaybackTrack{step=s,start=0}}};
                    var matchReleased=new Dictionary<long,float>();
                    void ReserveMatch(int x,int y,float time){long key=Key(x,y);float prior;matchReleased.TryGetValue(key,out prior);matchReleased[key]=Math.Max(prior,time);}
                    matched.emissions = s.emissions;
                    if(s.winterChanges!=null)foreach(var change in s.winterChanges)
                    {
                        matched.duration=Math.Max(matched.duration,WinterReadyAt(change));
                        if (change.kind == "unroll") ReserveSheet(change,geometry,ReserveMatch);
                    }
                    if (s.emissions != null)
                        foreach (var flight in s.emissions) ReserveMatch(flight.x, flight.y, flight.arrival + .04f);
                    foreach(var r in s.removed){
                        float release=r.time+RemovalBodyHold(r);
                        ReserveMatch(r.piece.x,r.piece.y,release);
                        if(r.piece.ownerId!=0)foreach(var member in s.before.pieces)
                            if(member.FootprintOwnerId==r.piece.id)ReserveMatch(member.x,member.y,release);
                        matched.duration=Math.Max(matched.duration,release);
                    }
                    foreach(var d in s.damage){
                        matched.duration=Math.Max(matched.duration,d.time);
                        ReserveMatch(d.x,d.y,d.time+.12f);
                        // A partial pillar hit releases its outer segment only
                        // after that segment has retracted into the next cell.
                        if(d.afterHP>0&&d.afterHP<d.beforeHP&&(d.family=="crystal"||d.family=="emerald")){
                            var owner=s.before.pieces.First(p=>p.id==d.id);
                            int direction=owner.reverse?-1:1;
                            int dx=owner.horizontal?direction:0,dy=owner.horizontal?0:direction;
                            ReserveMatch(owner.x+dx*d.afterHP,owner.y+dy*d.afterHP,d.time+.24f);
                        }
                    }
                    i++;Fall(matched,GravityRun(steps,ref i),matchReleased,geometry,ref authoredActive,MatchContact(s),cancelled);output.Add(matched);continue;
                }
                if(steps[i].kind!="power"&&!tool){
                    var s=steps[i];var copy=new BoardStep{kind=s.kind,label=s.label,duration=s.kind=="swap"?.12f:s.kind=="gravity"?0:s.kind=="match"?(s.duration>.28f?s.duration:.16f):s.duration,before=s.before,after=s.after,powerPlan=s.powerPlan,powerActivationId=s.powerActivationId,powerSourceSnapshot=s.powerSourceSnapshot,turtlePowerTrigger=s.turtlePowerTrigger,turtlePowerContacts=s.turtlePowerContacts,booster=s.booster,removed=s.removed,damage=s.damage,created=s.created,collections=s.collections,floorChanges=s.floorChanges,petalChanges=s.petalChanges,winterChanges=s.winterChanges,turtleRoll=s.turtleRoll,obstacleContacts=s.obstacleContacts};
                    if(s.kind=="gravity")Fall(copy,GravityRun(steps,ref i),new Dictionary<long,float>(),geometry,ref authoredActive,0,cancelled);else copy.motion=s.motion;
                    copy.emissions = s.emissions;
                    if(s.winterChanges!=null)foreach(var change in s.winterChanges)
                        copy.duration=Math.Max(copy.duration,WinterReadyAt(change));
                    if(s.kind=="match")foreach(var r in s.removed)if(r.cause=="obstacle")copy.duration=Math.Max(copy.duration,r.time+.24f);
                    output.Add(copy);continue;
                }
                var first=steps[i];var merged=new BoardStep{kind="powerFall",label="Power chain and refill",before=first.before,after=first.after,booster=first.booster,playbackTracks=new List<PlaybackTrack>()};
                var released=new Dictionary<long,float>();var lastDamage=new Dictionary<int,float>();var coverReady=new Dictionary<int,float>();var parents=new Dictionary<int,PowerClock>();float end=0;
                Dictionary<int,float> issuedAt = null;
                void Reserve(int x,int y,float time){long key=Key(x,y);float old;released.TryGetValue(key,out old);released[key]=Math.Max(old,time);end=Math.Max(end,time);}
                void ReserveOwner(int id,int x,int y,float time){Reserve(x,y,time);foreach(var member in first.before.pieces)if(member.FootprintOwnerId==id)Reserve(member.x,member.y,time);}
                do{
                    ThrowIfCancelled(cancelled);
                    var s=steps[i];PowerClock parent;bool child=s.kind=="power"&&(s.triggerOriginId!=0||s.triggerTime>0);
                    bool simultaneous=simultaneousReleases.TryGetValue(s,out float lead);
                    if(!simultaneous)lead=LeadIn(s,child);
                    float windup=ComboWindup(s.powerPlan),durationScale=PowerDurationScale(s.powerPlan),windupScale=ComboWindupScale(s.powerPlan);
                    float at=parents.TryGetValue(s.triggerOriginId,out parent)?TrackTime(parent.track,s.triggerTime-parent.model):s.triggerTime;
                    float sourceReady=at,payloadReady=at,firstWait=float.PositiveInfinity;
                    if (issuedAt != null)
                        foreach (var removal in s.removed)
                            if (issuedAt.TryGetValue(removal.piece.id, out float birth)){
                                if(removal.cause=="source")sourceReady=Math.Max(sourceReady,birth);
                                else{
                                    float ready=birth-ClockTime(removal.time,lead,0,0,windup,durationScale,windupScale);
                                    if(ready>at)firstWait=Math.Min(firstWait,removal.time);
                                    payloadReady=Math.Max(payloadReady,ready);
                                }
                            }
                    // Shared-obstacle damage stays causal, but only the shared hit
                    // waits: the struck power fires when the parent reaches it.
                    float holdFor=simultaneous?Math.Max(0,payloadReady-sourceReady):0;
                    at=simultaneous?sourceReady:Math.Max(sourceReady,payloadReady);
                    var track=new PlaybackTrack{step=s,start=at,leadIn=lead,windup=windup,simultaneousRelease=simultaneous,
                        holdAt=holdFor>0?Math.Max(lead,firstWait-.0005f):0,holdFor=holdFor};
                    var shown=DeferSharedHits(s,track,lastDamage,coverReady,geometry?.IsChapterTen==true?merged.petalChanges:null);if(!ReferenceEquals(shown,s))track.view=shown;s=shown;
                    float When(float raw)=>TrackTime(track,raw);
                    foreach(var r in s.removed)if(r.cause=="source")parents[r.piece.id]=new PowerClock{model=s.triggerTime,track=track};
                    merged.playbackTracks.Add(track);merged.after=s.after;
                    if (s.emissions != null)
                    {
                        if (merged.emissions == null) merged.emissions = new List<ChapterEmission>();
                        foreach (var original in s.emissions)
                        {
                            var flight = original.OnTrack(track);
                            merged.emissions.Add(flight);
                            Reserve(flight.x,flight.y,flight.arrival+.04f);
                            if (flight.payload == ChapterPayload.Pod || flight.payload == ChapterPayload.StormBellStrike) continue;
                            if (issuedAt == null) issuedAt = new Dictionary<int,float>();
                            issuedAt[flight.targetId] = flight.arrival;
                            if (BoardModel.ReservoirPayload(flight.payload)) coverReady[flight.targetId] = flight.arrival;
                            var born = s.created.Find(p => p.id == flight.targetId);
                            if (born != null) merged.created.Add(born);
                        }
                    }
                    if (geometry?.UsesChapterFourReferenceRules==true)
                        foreach (var born in s.created)
                            if (born.family=="ironseal" && s.removed.Any(r=>r.cause=="ghost_release" &&
                                r.piece.x==born.x && r.piece.y==born.y))
                                merged.created.Add(born);
                    if (geometry?.UsesChapterSevenObstacles == true)
                        foreach (var born in s.created)
                            if (born.IsAnchor && (born.family=="crownlion" || born.family=="diamondcase" || born.family=="mummy" || born.family=="stormbell"))
                                merged.created.Add(born);
                    foreach(var contact in s.obstacleContacts)merged.obstacleContacts.Add(new Contact{x=contact.x,y=contact.y,time=When(contact.time),activation=contact.activation,color=contact.color,adjacentColorClear=contact.adjacentColorClear});
                    foreach(var r in s.removed){var copy=new Removed{piece=r.piece,time=When(r.time),cause=r.cause};merged.removed.Add(copy);float clearance=r.cause=="reel_retract"?.18f:r.cause!="obstacle"?.04f:r.piece.family=="cabinet"?.8f:.24f;ReserveOwner(r.piece.id,r.piece.x,r.piece.y,copy.time+clearance);}
                    foreach(var d in s.damage){float time=When(d.time);merged.damage.Add(new Damage{x=d.x,y=d.y,id=d.id,family=d.family,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeCoverHP=d.beforeCoverHP,afterCoverHP=d.afterCoverHP,beforeColor=d.beforeColor,afterColor=d.afterColor,time=time,activation=d.activation});lastDamage[d.id]=time;ReserveOwner(d.id,d.x,d.y,time+(d.family=="crystal"?.24f:.12f));
                        // Preserve this actor's crack/reveal reaction across child
                        // powers. Other casings keep their independent clocks.
                        if(d.beforeCoverHP>0&&d.family!="cameraBinding"){coverReady[d.id]=time+.8f;end=Math.Max(end,time+.8f);}
                        if(BoardModel.ChapterFourFamily(d.family))end=Math.Max(end,time+.66f);
                        if(BoardModel.ReservoirFamily(d.family)){coverReady[d.id]=time+.12f;end=Math.Max(end,time+.36f);}
                    }
                    foreach(var c in s.collections){var copy=new GoalCollection{x=c.x,y=c.y,family=c.family,amount=c.amount,color=c.color,launch=When(c.launch),arrival=When(c.arrival),offsetX=c.offsetX,offsetY=c.offsetY};merged.collections.Add(copy);}
                    if(s.floorChanges!=null)foreach(var c in s.floorChanges)merged.floorChanges.Add(new FloorCover{x=c.x,y=c.y,time=When(c.time)});
                    if (s.winterChanges != null) MergeWinterEvents(merged,track,geometry,Reserve,coverReady,ref end);
                    if(s.petalChanges!=null){if(merged.petalChanges==null)merged.petalChanges=new List<PetalChange>();foreach(var c in s.petalChanges){float time=When(c.time);merged.petalChanges.Add(c.AtTime(time));end=Math.Max(end,time+.23f);}}
                    if(s.powerPlan!=null){var plan=s.powerPlan;foreach(var p in plan.powers??new ReviewPower[0])Reserve(p.x,p.y,When(p.end)+.025f);
                        // Orbs/seeker origins have authored bodies but no ReviewPower carrier.
                        if(plan.kind==7)Reserve(plan.originX,plan.originY,When(plan.primary+8f/60));
                        if(plan.kind==11||plan.kind==16)Reserve(plan.originX,plan.originY,When(32f/30)+.12f);
                        end=Math.Max(end,When(plan.primary)+.04f);
                    }else if(s.booster!=null)foreach(var c in s.booster.contacts)Reserve(c.x,c.y,at+c.time+.04f);
                    i++;
                }while(i<steps.Count&&steps[i].kind=="power");
                merged.duration=Math.Max(.08f,end);
                if(i<steps.Count&&steps[i].kind=="gravity"){Fall(merged,GravityRun(steps,ref i),released,geometry,ref authoredActive,0,cancelled);}else i--;
                output.Add(merged);
            }
            // Finish final-goal flights before the win flow takes the board
            // away. Playing turns/cascades never wait for those HUD effects.
            if(output.Count>0&&output[output.Count-1].kind=="settled"&&output[output.Count-1].after.status=="Won"){
                float start=0,arrival=0;foreach(var s in output){foreach(var c in s.collections)arrival=Math.Max(arrival,start+c.arrival);if(s==output[output.Count-1])s.duration=Math.Max(s.duration,arrival-start);start+=s.duration;}
            }
            ThrowIfCancelled(cancelled);
            var compiled=localCascades?(localContinuations?(checkpoint74?LocalCascadeContinuation.ApplyCheckpoint74(output):LocalCascadeContinuation.ApplyCurrent(output)):LocalCascadePlayback.Apply(output)):output;
            ThrowIfCancelled(cancelled);return compiled;
        }
    }
}
