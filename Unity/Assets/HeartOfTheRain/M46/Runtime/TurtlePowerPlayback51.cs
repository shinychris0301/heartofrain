using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    // Delays use the authored clock. Rocket directions and travelling
    // projectiles retain their own paths to their targets.
    internal sealed class TurtlePayloadTiming
    {
        const float RocketPassFade = .035f;
        readonly Dictionary<(int x, int y), (float time, float delay)> contacts =
            new Dictionary<(int x, int y), (float time, float delay)>();
        readonly List<(ChapterEmission emission, string activation, float delay)> pods =
            new List<(ChapterEmission emission, string activation, float delay)>();
        readonly List<(float start, float contact, float delay)>[] approaches =
        {
            new List<(float start, float contact, float delay)>(), new List<(float start, float contact, float delay)>()
        };
        readonly float[] laneDelay = new float[2];
        readonly ReviewPlan plan;
        readonly int x, y;
        readonly bool rocket, vertical;
        readonly float launch, approach, durationScale;
        internal float DurationAdded { get; private set; }

        internal TurtlePayloadTiming(ReviewPlan plan)
        {
            this.plan = plan;
            durationScale = BoardPlayback.PowerDurationScale(plan);
            x = plan.originX;
            y = plan.originY;
            rocket = plan.kind == 4 || plan.kind == 5;
            vertical = plan.kind == 5;
            launch = plan.primary;
            if (rocket)
            {
                var flight = plan.effects.First(effect => effect.clip == "Flight");
                approach = .5f / (Math.Abs(flight.vx) + Math.Abs(flight.vy));
            }
        }

        int Lane(int cx, int cy)
        {
            if (!rocket || (vertical ? cx != x : cy != y)) return -1;
            int offset = vertical ? cy - y : cx - x;
            return offset == 0 ? -1 : (offset < 0 ? 0 : 1);
        }

        internal void WaitFor(int cx, int cy, float time, float natural, float ready)
        {
            int lane = Lane(cx, cy);
            float previous = lane >= 0 ? laneDelay[lane] : 0;
            float delay = Math.Max(0, (ready - natural) / durationScale - previous);
            if (delay > .00001f && lane >= 0)
            {
                approaches[lane].Add((Math.Max(launch, time - approach), time, delay));
                laneDelay[lane] += delay;
            }
            if (previous + delay <= .00001f) return;
            contacts[(cx, cy)] = (time, previous + delay);
            DurationAdded = Math.Max(DurationAdded, previous + delay);
        }

        float DirectContactTime(int cx, int cy, float rawTime) =>
            contacts.TryGetValue((cx, cy), out var contact) && rawTime >= contact.time - .0005f
                ? rawTime + contact.delay : rawTime;

        internal float ContactTime(int cx, int cy, float rawTime)
        {
            foreach (var pod in pods)
                if (Math.Abs(pod.emission.x - cx) <= 1 && Math.Abs(pod.emission.y - cy) <= 1 &&
                    Math.Abs(pod.emission.arrival - rawTime) < .0005f)
                    return rawTime + pod.delay;
            return DirectContactTime(cx, cy, rawTime);
        }

        internal float TargetAge(int cx, int cy, float rawAge) =>
            contacts.TryGetValue((cx, cy), out var contact) ? rawAge - contact.delay : rawAge;

        float ApproachAge(int cx, int cy, float rawAge, float stop) => rawAge > stop &&
            contacts.TryGetValue((cx, cy), out var contact) ? Math.Max(stop, rawAge - contact.delay) : rawAge;

        internal float BeamAge(ReviewBeam beam, float rawAge) =>
            ApproachAge(beam.targetX, beam.targetY, rawAge, beam.start + .9f * beam.travel);

        internal float EffectAge(ReviewFx effect, float rawAge, out float opacity)
        {
            opacity = 1;
            if (effect.flightMotion > 0)
            {
                var flight = plan.flight ?? plan.flights[effect.flightIndex];
                return ApproachAge(flight.targetX, flight.targetY, rawAge, flight.start + flight.travel - .10f);
            }
            switch (effect.clip)
            {
                case "Flight":
                case "Jet":
                    if (!rocket) return rawAge;
                    int lane = (vertical ? effect.vy : effect.vx) < 0 ? 0 : 1;
                    foreach (var leg in approaches[lane])
                    {
                        float fade = Math.Min(RocketPassFade, leg.delay * .5f);
                        if (rawAge < leg.start)
                        {
                            opacity = Math.Min(opacity, (leg.start - rawAge) / fade);
                            break;
                        }
                        if (rawAge < leg.start + leg.delay)
                        {
                            // End this visible pass before the blocked cell.
                            // The contact clock still waits for that cell.
                            opacity = 0;
                            return rawAge;
                        }
                        // Resume at the same point and at the authored speed.
                        // Jet and Flight share the same fade and travel clock.
                        rawAge -= leg.delay;
                        opacity = Math.Min(opacity, (rawAge - leg.start) / fade);
                    }
                    return rawAge;
                case "Wake0":
                case "Wake1":
                case "Contact":
                case "StarTrail":
                case "OR_Hit":
                case "OR_Stars":
                case "OR_Target":
                case "RS_Impact":
                    return TargetAge((int)effect.x, (int)effect.y, rawAge);
                default:
                    return rawAge;
            }
        }

        internal BoardStep Retimed(BoardStep step, Func<Damage, float> earliestLauncherImpact)
        {
            bool launchesPods = step.emissions?.Any(emission => emission.payload == ChapterPayload.Pod) == true;
            if (DurationAdded == 0 && !launchesPods) return step;
            var damageDelay = new Dictionary<int, float>();
            var lastImpact = new Dictionary<int, (float time, bool delayed)>();
            var anchorDelay = new Dictionary<(int x, int y), float>();
            float ghostDelay = 0;
            var damage = new List<Damage>(step.damage.Count);
            foreach (var hit in step.damage)
            {
                int podImpact = hit.activation == null ? -1 : pods.FindIndex(pod => pod.activation == hit.activation);
                float impact = podImpact < 0 ? DirectContactTime(hit.x, hit.y, hit.time) : hit.time + pods[podImpact].delay;
                if (podImpact < 0)
                    foreach (var part in step.before.pieces)
                        if (part.FootprintOwnerId == hit.id)
                            impact = Math.Max(impact, DirectContactTime(part.x, part.y, hit.time));
                if (podImpact < 0 && plan.kind == 7)
                {
                    // A colored Orb contact also hits adjacent obstacles.
                    // Use the nearby contact that owns this hit, not one
                    // that happened earlier in the wave.
                    float AdjacentImpact(int cx, int cy) =>
                        contacts.TryGetValue((cx, cy), out var contact) && Math.Abs(contact.time - hit.time) < .0005f
                            ? hit.time + contact.delay : hit.time;
                    impact = Math.Max(impact, AdjacentImpact(hit.x - 1, hit.y));
                    impact = Math.Max(impact, AdjacentImpact(hit.x + 1, hit.y));
                    impact = Math.Max(impact, AdjacentImpact(hit.x, hit.y - 1));
                    impact = Math.Max(impact, AdjacentImpact(hit.x, hit.y + 1));
                }
                bool emitsPods = launchesPods && hit.family == "launcher" && hit.afterHP == 0;
                if (emitsPods)
                {
                    float ready = earliestLauncherImpact(hit);
                    if (ready > impact + .0005f) impact = ready;
                }
                if (lastImpact.TryGetValue(hit.id, out var previousHit) && (previousHit.delayed || impact > hit.time))
                    impact = Math.Max(impact, previousHit.time + .001f);
                float delay = impact - hit.time;
                if (emitsPods)
                    foreach (var emission in step.emissions)
                        if (emission.payload == ChapterPayload.Pod && emission.sourceId == hit.id &&
                            Math.Abs(emission.contact - hit.time) < .0005f)
                        {
                            pods.Add((emission, hit.activation + "/pod/" + hit.id + "/" + emission.socket, delay));
                            DurationAdded = Math.Max(DurationAdded, delay);
                        }
                lastImpact[hit.id] = (impact, delay > .00001f);
                damageDelay.TryGetValue(hit.id, out float prev);
                damageDelay[hit.id] = Math.Max(prev, delay);
                anchorDelay.TryGetValue((hit.x, hit.y), out prev);
                anchorDelay[(hit.x, hit.y)] = Math.Max(prev, delay);
                if (hit.family == "ghostbox") ghostDelay = Math.Max(ghostDelay, delay);
                damage.Add(new Damage { id = hit.id, x = hit.x, y = hit.y, family = hit.family, activation = hit.activation,
                    time = impact, beforeHP = hit.beforeHP, afterHP = hit.afterHP, beforeCoverHP = hit.beforeCoverHP,
                    afterCoverHP = hit.afterCoverHP, beforeColor = hit.beforeColor, afterColor = hit.afterColor });
            }
            if (DurationAdded == 0) return step;
            float RemovalTime(Removed removal)
            {
                if (removal.cause == "source") return removal.time;
                damageDelay.TryGetValue(removal.piece.id, out float delay);
                if (removal.cause == "ghost_release") delay = Math.Max(delay, ghostDelay);
                return Math.Max(removal.time + delay, ContactTime(removal.piece.x, removal.piece.y, removal.time));
            }
            GoalCollection Collection(GoalCollection goal)
            {
                anchorDelay.TryGetValue((goal.x, goal.y), out float damageAt);
                float delay = Math.Max(damageAt, ContactTime(goal.x, goal.y, goal.launch) - goal.launch);
                return new GoalCollection { x = goal.x, y = goal.y, family = goal.family, amount = goal.amount,
                    color = goal.color, launch = goal.launch + delay, arrival = goal.arrival + delay,
                    offsetX = goal.offsetX, offsetY = goal.offsetY };
            }
            ChapterEmission Emission(ChapterEmission emission)
            {
                damageDelay.TryGetValue(emission.sourceId, out float damageAt);
                int podIndex = emission.payload == ChapterPayload.Pod
                    ? pods.FindIndex(pod => ReferenceEquals(pod.emission, emission)) : -1;
                float delay = podIndex >= 0 ? pods[podIndex].delay
                    : Math.Max(damageAt, DirectContactTime(emission.sourceX, emission.sourceY, emission.contact) - emission.contact);
                if (delay <= .00001f) return emission;
                return new ChapterEmission { payload = emission.payload, sourceId = emission.sourceId,
                    sourceX = emission.sourceX, sourceY = emission.sourceY, targetId = emission.targetId,
                    x = emission.x, y = emission.y, socket = emission.socket, contact = emission.contact + delay,
                    launch = emission.launch + delay, arrival = emission.arrival + delay };
            }
            return new BoardStep
            {
                kind = step.kind, label = step.label, duration = step.duration + DurationAdded, triggerTime = step.triggerTime,
                triggerOriginId = step.triggerOriginId, before = step.before, after = step.after, powerPlan = step.powerPlan,
                booster = step.booster, powerActivationId = step.powerActivationId, powerSourceSnapshot = step.powerSourceSnapshot,
                turtlePowerTrigger = step.turtlePowerTrigger, turtlePowerContacts = step.turtlePowerContacts,
                turtleRoll = step.turtleRoll, playbackTracks = step.playbackTracks, obstacleSurfaces = step.obstacleSurfaces,
                created = step.created, motion = step.motion, emissions = step.emissions?.Select(Emission).ToList(),
                laserInterceptions = step.laserInterceptions,
                damage = damage,
                removed = step.removed.Select(r => new Removed { piece = r.piece, time = RemovalTime(r), cause = r.cause }).ToList(),
                collections = step.collections.Select(Collection).ToList(),
                floorChanges = step.floorChanges.Select(f => new FloorCover { x = f.x, y = f.y, time = ContactTime(f.x, f.y, f.time) }).ToList(),
                winterChanges = step.winterChanges?.Select(c => c.AtTime(ContactTime(c.x, c.y, c.time))).ToList(),
                petalChanges = step.petalChanges?.Select(p => p.AtTime((p.placed || p.swept) && damageDelay.TryGetValue(p.sourceId, out float delay)
                    ? p.time + delay : ContactTime(p.x, p.y, p.time))).ToList(),
                obstacleContacts = step.obstacleContacts.Select(c => new Contact { x = c.x, y = c.y, activation = c.activation,
                    adjacentColorClear = c.adjacentColorClear, color = c.color, time = ContactTime(c.x, c.y, c.time) }).ToList()
            };
        }
    }

    public static partial class BoardPlayback
    {
        static bool TurtleTimelinePart51(BoardStep step)=>step.kind=="power"||step.turtleRoll!=null||step.kind=="gravity"||step.kind=="cartExit"||step.kind=="deliver";

        internal static ReviewFx PowerLaunchEffect(ReviewPlan plan)
        {
            if (plan?.effects == null) return null;
            string clip;
            switch (plan.kind)
            {
                case 4: case 5: clip = "Ignition"; break;
                case 7: clip = "OR_Channel"; break;
                case 11: clip = "RS_Lift"; break;
                case 16: clip = "GS_Lift"; break;
                case 21: clip = "Flash"; break;
                default: return null;
            }
            return plan.effects.FirstOrDefault(effect => effect.clip == clip);
        }

        static float TurtleItemLead(ReviewPlan plan)
        {
            // The strike replaces the ordinary windup. Keep one authored frame
            // before launch to carry the contact into the outgoing effect.
            return Math.Max(0, (PowerLaunchEffect(plan)?.start ?? 0) - 1f / 30f);
        }

        internal static ReviewFx HeldPowerLaunch(BoardStep step, float holdAt, float holdFor, bool simultaneousRelease)
        {
            bool turtleStrike = step.turtlePowerTrigger?.alreadyQueued == false && (step.powerSourceSnapshot?.id ?? 0) > 0;
            if (holdFor <= 0 || !turtleStrike && !simultaneousRelease)
                return null;
            var launch = PowerLaunchEffect(step.powerPlan);
            return launch != null && holdAt <= launch.start ? launch : null;
        }

        // Reviewed53/54 have multiple actors that can skirt a sibling at
        // the exit. Presentation dates each immutable delivery independently;
        // model paths, goals, command cost and RNG remain unchanged.
        sealed class TurtleDeliverySchedule53
        {
            sealed class Delivery {public Removed removal;public BoardStep finalMovement;public bool arrived;public float arrival;}
            readonly Dictionary<int,Delivery> deliveries=new Dictionary<int,Delivery>();
            public TurtleDeliverySchedule53(List<BoardStep> part){
                var movements=new Dictionary<int,BoardStep>();
                foreach(var step in part){
                    foreach(var motion in step.motion)movements[motion.id]=step;
                    if(step.kind!="cartExit")continue;
                    foreach(var removed in step.removed)if(removed.piece.family=="millcart"){
                        movements.TryGetValue(removed.piece.id,out var movement);
                        deliveries[removed.piece.id]=new Delivery{removal=removed,finalMovement=movement};
                    }
                }
            }
            public void Arrived(BoardStep source,int id,float x,float y,float time){
                if(!deliveries.TryGetValue(id,out var delivery)||!ReferenceEquals(source,delivery.finalMovement))return;
                if(x!=delivery.removal.piece.x||y!=delivery.removal.piece.y)return;
                delivery.arrived=true;delivery.arrival=time;
            }
            public float CornerReady(Motion raw){
                if(raw.fromX==raw.toX)return 0;
                float ready=0;
                foreach(var pair in deliveries){var delivery=pair.Value;var piece=delivery.removal.piece;
                    if(pair.Key==raw.id||!delivery.arrived||piece.x!=raw.fromX||piece.y!=raw.toY)continue;
                    ready=Math.Max(ready,(delivery.arrival+delivery.removal.time)+RemovalBodyHold(delivery.removal));
                }
                return ready;
            }
            public float Arrival(Removed removed,float fallback){
                if(!deliveries.TryGetValue(removed.piece.id,out var delivery))return fallback;
                if(delivery.arrived)return delivery.arrival;
                if(delivery.finalMovement==null)return fallback;
                throw new InvalidOperationException("Turtle delivery has no final owned arrival");
            }
            public bool Delivers(int id)=>deliveries.ContainsKey(id);
        }

        // A diagonal past an upright sibling cuts its visible corner even
        // though the model's two destination cells are distinct. Reviewed54
        // routes that fall through a vacant/routed upper corner instead. The
        // two ordinary legs use the same acceleration and cell reservations.
        static List<(BoardStep fall,Motion raw)> TurtleCornerPlan54(List<BoardStep> falls,LevelData geometry,TurtleDeliverySchedule53 deliveries,out HashSet<long> cornerCells){
            cornerCells=new HashSet<long>();
            var model=new List<(BoardStep fall,Motion raw)>();
            foreach(var fall in falls)foreach(var raw in ModelFallLegs(fall))model.Add((fall,raw));
            var moving=new HashSet<int>(model.Select(v=>v.raw.id));
            var detours=new HashSet<Motion>();var actors=new HashSet<int>();var departing=new HashSet<int>();
            foreach(var entry in model){var raw=entry.raw;
                if(raw.spawned||Math.Abs(raw.fromX-raw.toX)!=1||raw.fromY-raw.toY!=1)continue;
                var actor=entry.fall.before.pieces.FirstOrDefault(p=>p.id==raw.id);
                if(actor==null||actor.family!="millcart")continue;
                if(!geometry.activeCells.Any(c=>c.x==raw.toX&&c.y==raw.fromY))continue;
                var sibling=entry.fall.before.pieces.FirstOrDefault(p=>p.family=="millcart"&&p.id!=raw.id&&p.x==raw.fromX&&p.y==raw.toY);
                if(sibling==null||moving.Contains(sibling.id)||deliveries!=null&&deliveries.Delivers(sibling.id))continue;
                // The first snapshot is the physical run entry. A body born
                // into this corner later yields to its transit reservation.
                var upper=falls[0].before.pieces.FirstOrDefault(p=>p.x==raw.toX&&p.y==raw.fromY);
                if(upper!=null&&upper.id!=raw.id&&!moving.Contains(upper.id))continue;
                if(upper!=null&&upper.id!=raw.id)departing.Add(upper.id);
                detours.Add(raw);actors.Add(raw.id);cornerCells.Add(Key((int)raw.toX,(int)raw.fromY));
            }
            if(detours.Count==0)return model;
            var result=new List<(BoardStep fall,Motion raw)>();
            // Existing upper-corner occupants leave first; the actor reserves
            // its complete elbow before incoming followers are scheduled.
            foreach(var entry in model.OrderBy(v=>departing.Contains(v.raw.id)?0:actors.Contains(v.raw.id)?1:2)){
                var raw=entry.raw;
                if(!detours.Contains(raw)){result.Add(entry);continue;}
                result.Add((entry.fall,new Motion{id=raw.id,fromX=raw.fromX,fromY=raw.fromY,toX=raw.toX,toY=raw.fromY}));
                result.Add((entry.fall,new Motion{id=raw.id,fromX=raw.toX,fromY=raw.fromY,toX=raw.toX,toY=raw.toY}));
            }
            return result;
        }

        static List<BoardStep> BuildTurtleTimeline51(List<BoardStep> steps,LevelData geometry,bool localCascades,bool localContinuations,bool checkpoint74,Func<bool> cancelled)
        {
            var output=new List<BoardStep>();
            for(int index=0;index<steps.Count;){
                ThrowIfCancelled(cancelled);
                int start=index,end=index;
                bool beginning=steps[start].kind=="match"||steps[start].kind=="power"||steps[start].booster!=null&&steps[start].booster.kind!=BoosterKind.Atlas;
                if(beginning)while(end+1<steps.Count&&TurtleTimelinePart51(steps[end+1]))end++;
                var part=steps.GetRange(start,end-start+1);
                if(beginning&&part.Any(step=>step.turtleRoll!=null||step.kind=="power"))output.Add(CompileTurtlePart51(part,geometry,cancelled));
                else output.AddRange(BuildCore(part,geometry,false,false,checkpoint74,cancelled,false));
                index=end+1;
            }
            // Preserve the existing final-goal flight barrier across all parts.
            if(output.Count>0&&output[output.Count-1].kind=="settled"&&output[output.Count-1].after.status=="Won"){
                float start=0,arrival=0;
                foreach(var step in output){
                    foreach(var collection in step.collections)arrival=Math.Max(arrival,start+collection.arrival);
                    if(step==output[output.Count-1])step.duration=Math.Max(step.duration,arrival-start);
                    start+=step.duration;
                }
            }
            return localCascades?(localContinuations?(checkpoint74?LocalCascadeContinuation.ApplyCheckpoint74(output):LocalCascadeContinuation.ApplyCurrent(output)):LocalCascadePlayback.Apply(output)):output;
        }

        static Piece CreatedTurtleSource55(LevelData geometry,BoardStep source,Contact contact){
            if(geometry.globalLevel!=55||geometry.turtleRollVersion!=1||geometry.chapterTwoReferenceVersion!=1||source.kind!="match"||source.before==null||source.after==null||float.IsNaN(contact.time)||float.IsInfinity(contact.time))return null;
            var cell=source.before.pieces.SingleOrDefault(p=>p.x==contact.x&&p.y==contact.y&&p.family=="referencevault");
            if(cell==null)return null;
            var root=source.before.pieces.SingleOrDefault(p=>p.id==cell.ownerId&&p.family=="referencevault"&&p.IsAnchor);
            if(root==null)return null;
            var footprint=source.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==root.id).ToArray();
            if(footprint.Length!=30||footprint.Select(p=>p.id).Distinct().Count()!=30||footprint.Select(p=>Key(p.x,p.y)).Distinct().Count()!=30||
                footprint.Any(p=>p.hp!=root.hp||p.color!=root.color||p.x<root.x||p.x>=root.x+5||p.y<root.y||p.y>=root.y+6))return null;
            var reveals=source.removed.Where(r=>r.cause=="safe_open"&&r.piece.family=="referencevault"&&r.piece.id==root.id).ToArray();
            if(reveals.Length!=1||float.IsNaN(reveals[0].time)||float.IsInfinity(reveals[0].time)||reveals[0].time<0||reveals[0].time>contact.time)return null;
            var retired=new HashSet<int>(footprint.Select(p=>p.id));
            if(source.after.pieces.Any(p=>retired.Contains(p.id)))return null;
            var actors=source.created.Where(p=>p.family=="millcart"&&p.hp==1&&p.ownerId==0&&p.x==contact.x&&p.y==contact.y).ToArray();
            if(actors.Length!=1||actors[0].id<=0||source.before.pieces.Any(p=>p.id==actors[0].id)||source.created.Count(p=>p.id==actors[0].id)!=1)return null;
            return actors[0];
        }

        static BoardStep CompileTurtlePart51(List<BoardStep> part,LevelData geometry,Func<bool> cancelled)
        {
            var first=part[0];
            var simultaneousReleases=SimultaneousPowerReleases(part);
            var deliveries=geometry.globalLevel>=53&&geometry.UsesTurtleRoll?new TurtleDeliverySchedule53(part):null;
            var merged=new BoardStep{kind="powerFall",label="Power contacts, Turtle and local refill",before=first.before,after=first.after,
                booster=first.booster,playbackTracks=new List<PlaybackTrack>()};
            var parents=new Dictionary<int,PowerClock>();
            var sources=new Dictionary<string,float>();
            var released=new Dictionary<long,float>();
            var nonRollReleased=new Dictionary<long,float>();
            var rollStarts=new Dictionary<string,float>();
            var rollReservations=new Dictionary<long,List<(string source,float ready)>>();
            var actorEnds=new Dictionary<int,float>();
            var lastDamage=new Dictionary<int,float>();
            var coverReady=new Dictionary<int,float>();
            var arrivals=new Dictionary<int,float>();
            var routes=new Dictionary<int,Motion>();
            var gravityClearance=new Dictionary<long,float>();
            // Cells a falling tile or a rolling Turtle moves into (doc 486).
            var motionReleased=new Dictionary<long,float>();
            // Multi-actor courses can receive one power at different actor cells.
            // Keep each contact's clock independent; retained51 uses its exact
            // preceding single-actor lookup path.
            bool perActorContacts=geometry.globalLevel!=51;
            string ContactKey(int actor,string source)=>perActorContacts?actor+"/"+source:source;
            var active=new HashSet<int>(geometry.activeCells.Select(cell=>cell.y*geometry.columns+cell.x));
            HashSet<long> authoredActive=null;
            float end=0;
            void Reserve(Dictionary<long,float> table,int x,int y,float time){
                long cell=Key(x,y);float old;table.TryGetValue(cell,out old);table[cell]=Math.Max(old,time);
            }
            void Release(int x,int y,float time){Reserve(released,x,y,time);Reserve(nonRollReleased,x,y,time);end=Math.Max(end,time);}
            void Owner(int id,int x,int y,float time,BoardSnapshot snapshot){
                Release(x,y,time);
                foreach(var member in snapshot.pieces)if(member.ownerId==id)Release(member.x,member.y,time);
            }
            void Events(PlaybackTrack track){
                var step=track.Shown;
                float When(float raw)=>TrackTime(track,raw);
                merged.playbackTracks.Add(track);merged.after=step.after;
                foreach(var removed in step.removed){
                    float time=When(removed.time);
                    merged.removed.Add(new Removed{piece=removed.piece,time=time,cause=removed.cause});
                    float hold=step.kind=="match"||removed.cause=="turtle_power"||removed.cause=="reel_retract"?RemovalBodyHold(removed):removed.cause=="obstacle"?(removed.piece.family=="cabinet"?.8f:.24f):.04f;
                    Owner(removed.piece.id,removed.piece.x,removed.piece.y,time+hold,step.before);
                }
                foreach(var damage in step.damage){
                    float time=When(damage.time);
                    merged.damage.Add(new Damage{id=damage.id,x=damage.x,y=damage.y,family=damage.family,beforeHP=damage.beforeHP,afterHP=damage.afterHP,
                        beforeCoverHP=damage.beforeCoverHP,afterCoverHP=damage.afterCoverHP,beforeColor=damage.beforeColor,afterColor=damage.afterColor,time=time,activation=damage.activation});
                    lastDamage[damage.id]=time;Owner(damage.id,damage.x,damage.y,time+(damage.family=="crystal"?.24f:.12f),step.before);
                    if(damage.beforeCoverHP>0){coverReady[damage.id]=time+.8f;end=Math.Max(end,time+.8f);}
                    if(BoardModel.ChapterFourFamily(damage.family))end=Math.Max(end,time+.66f);
                }
                foreach(var made in step.created)merged.created.Add(made);
                foreach(var collection in step.collections)merged.collections.Add(new GoalCollection{x=collection.x,y=collection.y,family=collection.family,
                    amount=collection.amount,color=collection.color,launch=When(collection.launch),arrival=When(collection.arrival),offsetX=collection.offsetX,offsetY=collection.offsetY});
                foreach(var floor in step.floorChanges)merged.floorChanges.Add(new FloorCover{x=floor.x,y=floor.y,time=When(floor.time)});
                if (step.winterChanges != null) MergeWinterEvents(merged,track,geometry,Release,coverReady,ref end);
                if(step.petalChanges!=null){if(merged.petalChanges==null)merged.petalChanges=new List<PetalChange>();foreach(var change in step.petalChanges){float time=When(change.time);merged.petalChanges.Add(change.AtTime(time));end=Math.Max(end,time+.23f);}}
                foreach(var contact in step.obstacleContacts){
                    float time=When(contact.time);
                    merged.obstacleContacts.Add(new Contact{x=contact.x,y=contact.y,time=time,activation=contact.activation,color=contact.color,adjacentColorClear=contact.adjacentColorClear});
                    if(contact.activation!=null&&contact.activation.StartsWith("turtle_trigger/",StringComparison.Ordinal)){
                        string source=contact.activation.Substring("turtle_trigger/".Length);
                        if(perActorContacts){
                            var actor=step.before.pieces.SingleOrDefault(piece=>piece.family=="millcart"&&piece.x==contact.x&&piece.y==contact.y);
                            if(actor==null)actor=CreatedTurtleSource55(geometry,step,contact);
                            if(actor==null)throw new InvalidOperationException("Turtle contact lost its source actor snapshot");
                            sources[ContactKey(actor.id,source)]=time;
                        }else sources[source]=time;
                    }
                }
                foreach(var contact in step.turtlePowerContacts)merged.turtlePowerContacts.Add(new TurtlePowerContact{
                    actorId=contact.actorId,itemId=contact.itemId,power=contact.power,x=contact.x,y=contact.y,time=When(contact.time),
                    rollSourceId=contact.rollSourceId,powerActivationId=contact.powerActivationId,alreadyQueued=contact.alreadyQueued});
            }
            for(int index=0;index<part.Count;index++){
                ThrowIfCancelled(cancelled);var step=part[index];
                if(step.kind=="gravity"){
                    var run=GravityRun(part,ref index);
                    var falling=new BoardStep{kind="gravity",label="Local gravity between power activations",before=run[0].before,
                        after=run[run.Count-1].after,playbackTracks=new List<PlaybackTrack>()};
                    Fall(falling,run,released,geometry,ref authoredActive,0,cancelled,deliveries);
                    // These compiled tracks retain globally dated fall legs for
                    // actors that can fall, roll, and fall again in one chain.
                    merged.playbackTracks.Add(new PlaybackTrack{step=falling,start=0,leadIn=0});
                    merged.after=falling.after;
                    foreach(var removal in falling.removed)merged.removed.Add(removal);
                    foreach(var interception in falling.laserInterceptions)merged.laserInterceptions.Add(interception);
                    foreach(var move in falling.motion){
                        float arrival=move.delay+move.seconds;arrivals[move.id]=arrival;
                        var legs=move.path??new List<FallLeg>{new FallLeg{fromX=move.fromX,fromY=move.fromY,toX=move.toX,toY=move.toY,
                            delay=move.delay,seconds=move.seconds}};
                        foreach(var leg in legs){
                            var route=new Motion{fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY};
                            float length=TileFall.Distance(leg),origin=TileFall.Duration(leg.distance);
                            foreach(var cell in RouteCells(route)){
                                float time=leg.delay+TileFall.Duration(leg.distance+Math.Min(length,cell.distance+1))-origin;
                                float clearance=time+(cell.distance<length-.001f?.015f:0);
                                float old;released.TryGetValue(cell.key,out old);released[cell.key]=Math.Max(old,clearance);
                                nonRollReleased.TryGetValue(cell.key,out old);nonRollReleased[cell.key]=Math.Max(old,clearance);
                                gravityClearance.TryGetValue(cell.key,out old);gravityClearance[cell.key]=Math.Max(old,clearance);
                                motionReleased.TryGetValue(cell.key,out old);motionReleased[cell.key]=Math.Max(old,clearance);
                            }
                        }
                        Motion joined;
                        if(!routes.TryGetValue(move.id,out joined)){
                            joined=new Motion{id=move.id,fromX=move.fromX,fromY=move.fromY,toX=move.toX,toY=move.toY,delay=move.delay,
                                seconds=move.seconds,landing=move.landing,spawned=move.spawned,clipSpawn=move.clipSpawn,spawnTop=move.spawnTop,
                                path=new List<FallLeg>(legs)};
                            routes.Add(move.id,joined);merged.motion.Add(joined);
                        }else{
                            joined.path.AddRange(legs);joined.toX=move.toX;joined.toY=move.toY;
                            joined.seconds=arrival-joined.delay;joined.landing=move.landing;
                        }
                    }
                    end=Math.Max(end,falling.duration);continue;
                }
                if(step.turtleRoll!=null){
                    var roll=step.turtleRoll;float at;
                    if(!sources.TryGetValue(ContactKey(roll.actorId,roll.sourceId),out at))throw new InvalidOperationException("Turtle timeline has no preceding contact source");
                    float actorEnd;if(actorEnds.TryGetValue(roll.actorId,out actorEnd))at=Math.Max(at,actorEnd);
                    if(arrivals.TryGetValue(roll.actorId,out actorEnd))at=Math.Max(at,actorEnd);
                    var motion=step.motion.First(move=>move.id==roll.actorId);
                    int distance=Math.Abs(roll.toX-roll.fromX);float seconds=distance==0?.12f:motion.seconds/distance;
                    // The raw model sees prior power contacts already resolved.
                    // Keep that causal state on every visited cell, without
                    // waiting for unrelated columns or visual effect tails.
                    for(int cell=0;cell<=distance;cell++){
                        float ready;int x=roll.fromX+roll.direction*cell;
                        if(released.TryGetValue(Key(x,roll.row),out ready))at=Math.Max(at,ready-(roll.rollStart+cell*seconds));
                        // Centre crossings alone permit the approaching shell
                        // to overlap a body still descending through the next
                        // cell. Reserve its local approach as well, while only
                        // prior gravity routes supply this spatial clearance.
                        if(cell>0&&gravityClearance.TryGetValue(Key(x,roll.row),out ready))
                            at=Math.Max(at,ready-(roll.rollStart+Math.Max(0,cell-.60f)*seconds));
                    }
                    foreach(var hit in step.damage){
                        float ready;if(released.TryGetValue(Key(hit.x,hit.y),out ready))at=Math.Max(at,ready-hit.time);
                    }
                    foreach(var removed in step.removed){float ready;if(arrivals.TryGetValue(removed.piece.id,out ready))at=Math.Max(at,ready-removed.time);}
                    string rollKey=roll.actorId+"/"+roll.sourceId;rollStarts[rollKey]=at;
                    Events(new PlaybackTrack{step=step,start=at});
                    float fullEnd=at+step.duration,bodyEnd=at+Math.Min(step.duration,roll.unrollStart+.18f);
                    actorEnds[roll.actorId]=bodyEnd;end=Math.Max(end,fullEnd);
                    if(deliveries!=null)deliveries.Arrived(step,roll.actorId,roll.toX,roll.row,bodyEnd);
                    for(int cell=0;cell<=distance;cell++){
                        int x=roll.fromX+roll.direction*cell;
                        float vacated=cell==distance?bodyEnd:at+roll.rollStart+(cell+1)*seconds;
                        Reserve(released,x,roll.row,vacated);Reserve(motionReleased,x,roll.row,vacated);end=Math.Max(end,vacated);
                        long key=Key(x,roll.row);if(!rollReservations.TryGetValue(key,out var reservations)){reservations=new List<(string source,float ready)>();rollReservations.Add(key,reservations);}
                        reservations.Add((rollKey,vacated));
                    }
                    // Horizontal motion stays in the immutable raw roll track.
                    // Fall owns the actor's single final vertical motion.
                    continue;
                }
                if(deliveries!=null&&step.kind=="cartExit"){
                    foreach(var removed in step.removed){
                        float ready=0,prior;if(arrivals.TryGetValue(removed.piece.id,out prior))ready=Math.Max(ready,prior);
                        if(actorEnds.TryGetValue(removed.piece.id,out prior))ready=Math.Max(ready,prior);
                        ready=deliveries.Arrival(removed,ready);
                        var single=new BoardStep{kind=step.kind,label=step.label,before=step.before,after=step.after,duration=step.duration,
                            removed=new List<Removed>{removed},collections=step.collections.Where(c=>c.family==removed.piece.family&&c.x==removed.piece.x&&c.y==removed.piece.y).ToList()};
                        Events(new PlaybackTrack{step=single,start=ready});end=Math.Max(end,ready+single.duration);
                    }
                    continue;
                }
                bool child=step.kind=="power"&&(step.triggerOriginId!=0||step.triggerTime>0);
                bool simultaneous=simultaneousReleases.TryGetValue(step,out float lead);
                if(!simultaneous)lead=LeadIn(step,child);
                var plan=step.powerPlan;
                float windup=ComboWindup(plan),durationScale=PowerDurationScale(plan),windupScale=ComboWindupScale(plan),atStep=step.kind=="power"?step.triggerTime:0;
                var item=step.turtlePowerTrigger;
                bool consumedItem=step.powerSourceSnapshot?.id>0&&item!=null;
                bool itemCrossing=consumedItem&&!item.alreadyQueued;
                string ownRoll=consumedItem?item.actorId+"/"+item.rollSourceId:null;
                bool followsTurtle=false;
                if(plan!=null&&parents.TryGetValue(step.triggerOriginId,out var parent)){
                    float rawContact=step.triggerTime-parent.model;
                    rawContact=parent.track.turtlePayload?.ContactTime(plan.originX,plan.originY,rawContact)??rawContact;
                    atStep=TrackTime(parent.track,rawContact);
                    followsTurtle=parent.track.turtleChain;
                }
                bool turtleChain=consumedItem||followsTurtle;
                bool crossingStarts=itemCrossing;
                if(consumedItem){
                    if(!rollStarts.TryGetValue(ownRoll,out float rollAt))throw new InvalidOperationException("Consumed power has no preceding Turtle crossing clock");
                    float crossing=rollAt+item.time;
                    crossingStarts|=crossing<atStep-.0002f;
                    if(crossingStarts)atStep=crossing;
                }
                // Expanding a chain already in motion needs only its first
                // launch frame. A queued power still honors the first visible hit.
                if(crossingStarts||followsTurtle)lead=TurtleItemLead(plan);
                bool chainedRocket=child&&(plan?.kind==4||plan?.kind==5);
                bool independent=chainedRocket||turtleChain&&PowerLaunchEffect(plan)!=null;
                var payload=independent?new TurtlePayloadTiming(plan):null;
                if(simultaneous||turtleChain||chainedRocket)
                    foreach(var removed in step.removed)
                        if(removed.cause=="source"&&arrivals.TryGetValue(removed.piece.id,out float ready))
                            atStep=Math.Max(atStep,ready);
                float startupAt=atStep;
                float earliestDelayedContact=float.PositiveInfinity;
                void WaitForContact(float ready,float rawTime,float gap=0){
                    float requiredStart=ready-ClockTime(rawTime,lead,0,0,windup,durationScale,windupScale)+gap;
                    if((turtleChain||simultaneous)&&requiredStart>startupAt)
                        earliestDelayedContact=Math.Min(earliestDelayedContact,rawTime);
                    atStep=Math.Max(atStep,requiredStart);
                }
                // A shared obstacle or a reacting casing no longer holds the whole
                // activation; DeferSharedHits moves only that hit (below).
                if(!independent)
                    foreach(var removed in step.removed){float ready;if(arrivals.TryGetValue(removed.piece.id,out ready))WaitForContact(ready,removed.time);}
                if(step.kind=="cartExit"||step.kind=="deliver"){
                    foreach(var removed in step.removed){
                        float ready;if(arrivals.TryGetValue(removed.piece.id,out ready))atStep=Math.Max(atStep,ready);
                        if(actorEnds.TryGetValue(removed.piece.id,out ready))atStep=Math.Max(atStep,ready);
                    }
                    end=Math.Max(end,atStep+step.duration);
                }
                List<Contact> contacts=null;
                if(plan!=null){
                    var sourcePieces=step.removed.Where(removed=>removed.cause=="source").Select(removed=>removed.piece).ToArray();
                    int partnerPower=sourcePieces.Length>1?sourcePieces[1].power:-1;
                    contacts=LivePowerPlan.Contacts(plan,geometry.columns,geometry.rows,active,partnerPower,"timeline51");
                    foreach(var contact in contacts){
                        long key=Key(contact.x,contact.y);float ready=0;
                        // A blast waits only for a body still moving into the cell. Cells
                        // an earlier blast merely touched do not hold it, as in Build.
                        if((consumedItem?gravityClearance:motionReleased).TryGetValue(key,out float motion))
                            ready=Math.Max(ready,motion);
                        if(consumedItem&&rollReservations.TryGetValue(key,out var reservations))foreach(var reservation in reservations)
                            if(reservation.source!=ownRoll)ready=Math.Max(ready,reservation.ready);
                        var target=step.before.pieces.FirstOrDefault(piece=>piece.x==contact.x&&piece.y==contact.y);
                        if(target!=null&&arrivals.TryGetValue(target.id,out float arrival))ready=Math.Max(ready,arrival);
                        if(independent)payload.WaitFor(contact.x,contact.y,contact.time,startupAt+ClockTime(contact.time,lead,0,0,windup,durationScale,windupScale),ready);
                        else if(ready>0)WaitForContact(ready,contact.time);
                    }
                }
                float holdAt=0,holdFor=0;
                if((turtleChain||simultaneous)&&atStep>startupAt){
                    // Payload contacts wait for sibling rolls and falling tiles.
                    // A shared release or Turtle strike keeps its source launch.
                    holdAt=Math.Max(lead,earliestDelayedContact-.0005f);
                    holdFor=atStep-startupAt;atStep=startupAt;
                }
                if(consumedItem&&item.alreadyQueued){
                    // An earlier valid trigger already owns the charging FX.
                    // Retire only its compiled idle body at that handoff; the
                    // raw crossing/removal fact and physical reservations stay
                    // on the model's original consumption clock.
                    var body=merged.removed.Single(removed=>removed.piece.id==item.itemId&&removed.cause=="turtle_power");
                    body.time=Math.Min(body.time,atStep);
                }
                var track=new PlaybackTrack{step=step,start=atStep,leadIn=lead,holdAt=holdAt,holdFor=holdFor,windup=windup,
                    simultaneousRelease=simultaneous,turtlePayload=payload,turtleChain=turtleChain};
                float EarliestLauncherImpact(Damage hit){
                    float ready=float.NegativeInfinity;
                    if(lastDamage.TryGetValue(hit.id,out float previous))ready=previous+.001f;
                    if(coverReady.TryGetValue(hit.id,out float covered))ready=Math.Max(ready,covered);
                    return TrackAge(track,ready);
                }
                var shown=DeferSharedHits(payload?.Retimed(step,EarliestLauncherImpact)??step,track,lastDamage,coverReady,
                    geometry.IsChapterTen?merged.petalChanges:null);
                if(!ReferenceEquals(shown,step))track.view=shown;
                var clock=new PowerClock{model=step.triggerTime,track=track};
                foreach(var source in step.removed.Where(removed=>removed.cause=="source"))parents[source.piece.id]=clock;
                if(step.powerSourceSnapshot?.id>0)parents[step.powerSourceSnapshot.id]=clock;
                Events(track);
                if(contacts!=null){
                    foreach(var contact in contacts){
                        float when=payload?.ContactTime(contact.x,contact.y,contact.time)??contact.time;
                        Release(contact.x,contact.y,TrackTime(track,when)+.04f);
                    }
                    foreach(var power in plan.powers??new ReviewPower[0])Release(power.x,power.y,TrackTime(track,power.end)+.025f);
                    if(plan.kind==7)Release(plan.originX,plan.originY,TrackTime(track,plan.primary+8f/60));
                    if(plan.kind==11||plan.kind==16)Release(plan.originX,plan.originY,TrackTime(track,32f/30)+.12f);
                    end=Math.Max(end,TrackTime(track,plan.primary)+.04f);
                }else if(step.booster!=null)foreach(var contact in step.booster.contacts)Release(contact.x,contact.y,atStep+contact.time+.04f);
                else if(step.kind=="match"&&step.duration>.28f)end=Math.Max(end,atStep+step.duration);
            }
            if(actorEnds.Count>0)merged.motion.RemoveAll(move=>actorEnds.ContainsKey(move.id));
            merged.duration=Math.Max(.08f,Math.Max(end,merged.duration));return merged;
        }
    }
}
