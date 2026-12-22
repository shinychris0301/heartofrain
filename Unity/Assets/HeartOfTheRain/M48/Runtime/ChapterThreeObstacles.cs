using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public enum ChapterPayload { Volt, Pod, Seeker, ReservoirCapsule, ReservoirFish, BloomPower, StormBellStrike }

    // A receipt for an actual model event. Coordinates and identity survive
    // chain compilation, including a recipient consumed by the next power.
    [Serializable] public sealed class ChapterEmission
    {
        public ChapterPayload payload;
        public bool verticalTarget,verticalSource;
        public int sourceId, sourceX, sourceY, targetId, x, y, socket;
        public float contact, launch, arrival;

        internal ChapterEmission OnTrack(PlaybackTrack track)
            => AtTimes(BoardPlayback.TrackTime(track, contact), BoardPlayback.TrackTime(track, launch),
                BoardPlayback.TrackTime(track, arrival));

        internal ChapterEmission AtTimes(float contactTime, float launchTime, float arrivalTime)
        {
            var copy = (ChapterEmission)MemberwiseClone();
            copy.contact = contactTime;
            copy.launch = launchTime;
            copy.arrival = arrivalTime;
            return copy;
        }
    }

    public sealed partial class BoardModel
    {
        // This identity is used only for matching collectible Volts. Regular
        // births still use the four entries of RegularTiles402.
        public const int VoltColor = 6;
        int remainingKnightReserve, pendingVolts;
        int[] knightReserveByColumn;
        HashSet<int> knightEntranceKeys;
        readonly HashSet<int> generatedVoltIds = new HashSet<int>();

        public Piece LockerLessonRocket()
        {
            if (!Level.IsChapterThree || Level.globalLevel!=145 || Turn>=2) return null;
            int column=Turn==0?2:6;
            return Pieces.Values.Where(p=>p.family=="power" && p.power==5 && p.x==column)
                .OrderBy(p=>p.id).FirstOrDefault();
        }

        bool CanDisplaceChapterThree(Piece piece) => Level.UsesChapterThreeObstacles && piece != null &&
            (piece.family == "egg" || piece.family == "ironseal");

        bool TryAddChapterThree(ObstacleCell cell)
        {
            int hp;
            switch (cell.family)
            {
                case "coil": case "sculpture": hp = 3; break;
                case "launcher": hp = 4; break;
                case "locker": hp = 1; break;
                default: return false;
            }
            if (!Level.UsesChapterThreeObstacles || cell.hp != hp) throw new ArgumentException("Invalid " + cell.family + " opening");
            var root = new Piece { family = cell.family, x = cell.x, y = cell.y, hp = hp,
                color = cell.family=="coil" ? -1 : cell.color };
            Add(root);
            if (root.family == "launcher")
            {
                root.ownerId = root.id;
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                        if (dx + dy != 0)
                            Add(new Piece { family = root.family, x = root.x + dx, y = root.y + dy,
                                hp = hp, ownerId = root.id, color = root.color });
            }
            return true;
        }

        bool GoalPending(string family) => Goals.TryGetValue(family, out int count) && count > 0;
        int VoltDemand()
        {
            if (Goals.TryGetValue("volt",out int remaining)) return remaining;
            if (!Level.UsesChapterFourReferenceRules || Level.referenceVault?.phases == null ||
                !Level.referenceVault.phases.Any(phase=>phase.color==VoltColor)) return 0;
            return Pieces.Values.Where(p=>p.IsAnchor && p.family=="referencevault" && p.color==VoltColor)
                .Sum(p=>p.hp);
        }
        int UnissuedVolts() => VoltDemand()-pendingVolts-Pieces.Values.Count(p=>p.family=="volt");

        // The only input in the recorded L109 opening is this Rocket. Its wave
        // retracts all nine bars to two cells before the first normal refill.
        void RetractOpeningEmeralds(BoardStep step,Piece origin,string activation,float time)
        {
            if (!Level.IsChapterThree || Level.globalLevel!=109 || Turn!=1 || origin.power!=4 ||
                origin.x!=2 || origin.y!=10) return;
            foreach(var bar in Pieces.Values.Where(p=>p.family=="emerald" && p.IsAnchor).OrderBy(p=>p.id).ToArray())
            {
                for(int stage=bar.hp;stage>2;stage--)
                    Hit(bar,step,time+(7-stage)*.04f,activation+"/opening_bar/"+stage,true,-1);
            }
        }
        bool ChapterThreeTargetNeeded(Piece piece) =>
            piece.family == "coop" ? piece.occupied && GoalPending("goldenegg") :
            piece.family == "locker" ? GoalPending("lockergem") :
            piece.family == "coil" ? piece.color!=0 && VoltDemand()>0 :
            piece.family == "volt" ? VoltDemand()>0 : true;

        static void RecordChapterContact(Piece piece, BoardStep step, float time, string activation, int before, int after)
        {
            step.damage.Add(new Damage { id = piece.id, x = piece.x, y = piece.y, family = piece.family,
                beforeHP = before, afterHP = after, time = time, activation = activation });
            step.duration = Math.Max(step.duration, time + .36f);
        }

        void CollectChapterGoal(string family, Piece source, BoardStep step, float time)
        {
            if (!GoalPending(family)) return;
            GoalDelta(family, -1);
            bool fish = family == "riverfish";
            float lift = fish ? 0f : family == "sculpture" ? .17f : family == "launcher" ? .39f : .045f;
            step.collections.Add(new GoalCollection { family = family, x = source.x, y = source.y,
                offsetX = family == "diamondcase" ? 1f : family == "launcher" ? .5f : 0,
                offsetY = family == "diamondcase" ? 1f : family == "launcher" ? .5f : 0,
                launch = time + lift, arrival = time + lift + (fish ? 1.10f : family == "lockergem" ? .81f : .61f) });
        }

        static ChapterEmission Emit(BoardStep step, ChapterPayload payload, Piece source, Piece target, int socket,
            float contact, float leadIn)
        {
            int dx = target.x - source.x, dy = target.y - source.y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float flight = payload==ChapterPayload.BloomPower ? .30f + Math.Min(.25f,.025f*distance) :
                .34f + Math.Min(.29f,.044f*distance);
            float launch = contact + leadIn;
            var eventData = new ChapterEmission { payload = payload, socket = socket, sourceId = source.id,
                sourceX = source.x, sourceY = source.y, targetId = target.id, x = target.x, y = target.y,
                contact = contact, launch = launch, arrival = launch + flight };
            (step.emissions ?? (step.emissions = new List<ChapterEmission>())).Add(eventData);
            step.duration = Math.Max(step.duration, eventData.arrival + .10f);
            return eventData;
        }

        void CollectVolt(Piece piece, BoardStep step, float time) => CollectChapterGoal("volt",piece,step,time);

        void InitializeKnightReserve()
        {
            if (Level.referenceKnightReserve == 0) return;
            var supply = Level.referenceKnightReserveByColumn;
            if (!Level.UsesChapterThreeObstacles || supply == null || supply.Length != Level.columns ||
                supply.Sum() != Level.referenceKnightReserve || supply.Any(count => count < 0))
                throw new ArgumentException("Invalid Knight lane supply");
            for (int x = 0; x < supply.Length; x++)
                if (supply[x] > 0 && !Spawns.Any(key => key % Level.columns == x))
                    throw new ArgumentException("Knight lane has no refill entrance");
            remainingKnightReserve = Level.referenceKnightReserve;
            knightReserveByColumn = (int[])supply.Clone();
            if (Level.knightRefillEntrances == null) return;
            knightEntranceKeys = new HashSet<int>();
            foreach (var entrance in Level.knightRefillEntrances)
            {
                if (entrance == null || !Inside(entrance.x, entrance.y) || supply[entrance.x] == 0 ||
                    !Spawns.Contains(Key(entrance.x, entrance.y)) || !knightEntranceKeys.Add(Key(entrance.x, entrance.y)))
                    throw new ArgumentException("Knight refill entrance must be a distinct supplied spawn");
            }
            for (int x = 0; x < supply.Length; x++)
                if (supply[x] > 0 && !knightEntranceKeys.Any(key => key % Level.columns == x))
                    throw new ArgumentException("Knight reserve has no designated entrance");
        }

        void RestoreKnightReserve(BoardCheckpoint state)
        {
            remainingKnightReserve = state.remainingKnightReserve;
            if (state.knightReserveByColumn?.Length > 0)
            {
                knightReserveByColumn = (int[])state.knightReserveByColumn.Clone();
                return;
            }
            if (knightReserveByColumn == null) return;
            // Older saves record the remaining total. Allocate it across the
            // authored lanes proportionally without altering saved pieces.
            int capacity = 0, assigned = 0;
            for (int x = 0; x < knightReserveByColumn.Length; x++)
            {
                capacity += Level.referenceKnightReserveByColumn[x];
                int total = (int)((long)remainingKnightReserve * capacity / Level.referenceKnightReserve);
                knightReserveByColumn[x] = total - assigned;
                assigned = total;
            }
        }

        bool HitChapterThree(Piece piece, BoardStep step, float time, string activation, bool direct)
        {
            switch (piece.family)
            {
                case "volt":
                    if (direct) RemoveGem(piece, step, time, "power");
                    return true;
                case "locker":
                    if (!direct || !GoalPending("lockergem")) return true;
                    RecordChapterContact(piece, step, time, activation, 1, 1);
                    CollectChapterGoal("lockergem", piece, step, time);
                    if (piece.color == 1)
                    {
                        piece.color = -1;
                        // The released Seeker is queued with the other power
                        // activations and therefore follows normal targeting.
                        var target = NearestOrdinary(piece);
                        if (target != null)
                        {
                            target.family = "power"; target.color = -1; target.power = 16;
                            step.created.Add(target.Copy());
                            Emit(step, ChapterPayload.Seeker, piece, target, 0, time, .12f);
                            if (queued.Add(target.id)) pending.Enqueue(new Activation { kind=16, originId=target.id });
                        }
                    }
                    return true;
                case "coil":
                    if (piece.color==0 || VoltDemand()==0) return true;
                    int charge = piece.hp;
                    piece.hp = charge == 1 ? 3 : charge - 1;
                    RecordChapterContact(piece, step, time, activation, charge, piece.hp);
                    return true;
                case "sculpture":
                    if (!direct) return true;
                    break;
                case "launcher":
                    break;
                default: return false;
            }
            int before = piece.hp;
            piece.hp--;
            var members = piece.family == "launcher"
                ? Pieces.Values.Where(p => p.FootprintOwnerId == piece.id).ToArray() : new[] {piece};
            foreach (var member in members) member.hp = piece.hp;
            RecordChapterContact(piece, step, time, activation, before, piece.hp);
            if (piece.hp > 0) return true;
            foreach (var member in members) Pieces.Remove(Key(member.x, member.y));
            var retired = piece.Copy(); retired.hp = before;
            step.removed.Add(new Removed { piece = retired, time = time, cause = "obstacle" });
            CollectChapterGoal(piece.family, piece, step, time);
            if (piece.family == "launcher") LaunchSeedPods(piece, step, time, activation);
            return true;
        }

        Piece NearestOrdinary(Piece source) => Pieces.Values.Where(p => p.family == "gem")
            .OrderBy(p => Math.Abs(source.x-p.x) + Math.Abs(source.y-p.y)).ThenBy(p => p.id).FirstOrDefault();

        void LaunchSeedPods(Piece source, BoardStep step, float time, string activation)
        {
            var targets = Pieces.Values.Where(p => p.IsAnchor && p.family != "gem" && p.family != "power" &&
                p.family != "referencevault" && p.family != "launcher" && ChapterThreeTargetNeeded(p))
                .OrderBy(p => p.id).ToList();
            for (int pod = 0; pod < 4 && targets.Count > 0; pod++)
            {
                int pick = Rand(targets.Count);
                var target = targets[pick]; targets.RemoveAt(pick);
                string id = activation + "/pod/" + source.id + "/" + pod;
                float arrival = Emit(step, ChapterPayload.Pod, source, target, pod, time, .09f + .085f * pod).arrival;
                step.obstacleContacts.Add(new Contact { x=target.x, y=target.y, time=arrival, activation=id });
                for (int y=target.y-1;y<=target.y+1;y++)
                    for (int x=target.x-1;x<=target.x+1;x++)
                    {
                        if(!Inside(x,y))continue;
                        Hit(At(x,y),step,arrival,id,true,-1);
                        if (CanClearSoilWithPower) CoverFloor(new[]{Key(x,y)},step,arrival,id);
                    }
            }
        }

        void FinishChapterThreeContacts(BoardStep step)
        {
            // Create after removals so a match cannot collect the same Volts it
            // just generated. Generation itself has no effect on the quota.
            foreach (var hit in step.damage.Where(d => d.family=="coil" && d.beforeHP==1 && d.afterHP==3))
            {
                var coil = At(hit.x, hit.y);
                if (coil == null) continue;
                int count=Math.Min(3,UnissuedVolts());
                pendingVolts+=count;
                int emitted = 0;
                while(pendingVolts>0)
                {
                    var ordinaryTiles=Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.id).ToArray();
                    if(ordinaryTiles.Length==0)break;
                    var ordinary=ordinaryTiles[Rand(ordinaryTiles.Length)];
                    Pieces.Remove(Key(ordinary.x,ordinary.y));
                    var volt = new Piece { x=ordinary.x, y=ordinary.y, family="volt", hp=1, color=VoltColor };
                    Add(volt); pendingVolts--; generatedVoltIds.Add(volt.id); step.created.Add(volt.Copy());
                    var emission = Emit(step, ChapterPayload.Volt, coil, volt, emitted % 3,
                        hit.time, .16f + .14f * (emitted % 3));
                    step.removed.Add(new Removed { piece=ordinary.Copy(), time=emission.arrival, cause="volt_generation" });
                    emitted++;
                }
            }
            // The reference banks stay on the board, with empty wells, once
            // the last outstanding Volts have been issued.
            if (step.damage.Any(d=>d.family=="coil") && UnissuedVolts()==0)
                foreach(var coil in Pieces.Values.Where(p=>p.family=="coil")) { coil.color=0; coil.hp=3; }
            if (!step.damage.Any(d => d.family=="locker")) return;
            var lockers = Pieces.Values.Where(p=>p.family=="locker").OrderBy(p=>p.id).ToArray();
            if (!GoalPending("lockergem"))
            {
                if (Level.UsesChapterFourReferenceRules)
                {
                    // L190's final jewel releases the whole bank before gravity carries
                    // the three Watch Lanterns into the newly opened bottom cells.
                    float release = step.damage.Where(d=>d.family=="locker").Max(d=>d.time);
                    foreach (var locker in lockers)
                    {
                        var contact = step.damage.LastOrDefault(d=>d.id==locker.id && d.time==release);
                        if (contact != null) contact.afterHP = 0;
                        else RecordChapterContact(locker,step,release,"locker_bank_opens",1,0);
                        RemoveGem(locker,step,release,"obstacle");
                    }
                    step.duration = Math.Max(step.duration, release + .65f);
                }
                return;
            }
            if (lockers.Length>0 && !lockers.Any(p=>p.color==1)) lockers[Rand(lockers.Length)].color=1;
        }

        void ValidateSourceGoal(KeyValuePair<string,int> goal)
        {
            var authored = Level.goals.First(g=>g.family==goal.Key);
            if (goal.Value<0 || goal.Value>authored.count) throw new InvalidOperationException("Invalid "+goal.Key+" quota");
        }

        void ValidateChapterThree(Dictionary<string,int> counts)
        {
            if (pendingVolts<0 || UnissuedVolts()<0) throw new InvalidOperationException("Invalid outstanding Volt supply");
            if (remainingKnightReserve<0 || remainingKnightReserve>Level.referenceKnightReserve)
                throw new InvalidOperationException("Invalid Knight reserve");
            if (knightReserveByColumn != null && (knightReserveByColumn.Length != Level.columns ||
                Level.referenceKnightReserveByColumn == null || knightReserveByColumn.Sum() != remainingKnightReserve ||
                knightReserveByColumn.Where((count,x) => count<0 || count>Level.referenceKnightReserveByColumn[x]).Any()))
                throw new InvalidOperationException("Invalid Knight lane supply");
            if (remainingKnightReserve>0)
            {
                counts.TryGetValue("ironseal",out int visible);
                counts["ironseal"]=visible+remainingKnightReserve;
            }
            foreach (var p in Pieces.Values)
            {
                if (p.family=="volt" && (p.color!=VoltColor || p.hp!=1 || p.ownerId!=0) ||
                    (p.family=="coil" || p.family=="sculpture") && (p.hp<1 || p.hp>3 || p.ownerId!=0) ||
                    p.family=="locker" && (p.hp!=1 || p.ownerId!=0) ||
                    p.family=="launcher" && (p.hp<1 || p.hp>4 || p.ownerId==0))
                    throw new InvalidOperationException("Invalid "+p.family+" state");
                if (p.family=="launcher" && p.IsAnchor)
                    for (int dy=0;dy<2;dy++) for (int dx=0;dx<2;dx++)
                        if (At(p.x+dx,p.y+dy)?.FootprintOwnerId!=p.id)
                            throw new InvalidOperationException("Broken launcher footprint");
            }
        }
    }
}
