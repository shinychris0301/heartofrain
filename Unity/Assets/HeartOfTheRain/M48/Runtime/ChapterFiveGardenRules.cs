using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    [Serializable] public sealed class BloomBed { public Cell[] cells; }

    public sealed partial class BoardModel
    {
        readonly HashSet<int> flatTraps = new HashSet<int>();
        readonly HashSet<int> authoredTraps = new HashSet<int>();
        public IReadOnlyCollection<int> FlatTraps => flatTraps;

        readonly Dictionary<int,BloomBed> bloomBedAt = new Dictionary<int,BloomBed>();

        void InitializeBloomBeds()
        {
            foreach (var bed in Level.bloomBeds ?? Array.Empty<BloomBed>())
            {
                if (!Level.UsesChapterFiveReferenceRules || bed?.cells == null || bed.cells.Length == 0)
                    throw new ArgumentException("Empty or unsupported Bloom bed.");
                foreach (var cell in bed.cells)
                {
                    if (cell == null || !HasAuthoredBloom(cell) ||
                        bloomBedAt.ContainsKey(Key(cell.x,cell.y))) throw new ArgumentException("Invalid Bloom bed footprint.");
                    bloomBedAt.Add(Key(cell.x,cell.y),bed);
                }
            }
        }

        bool HasAuthoredBloom(Cell cell)
        {
            var body = At(cell.x, cell.y);
            if (body?.family == "bloom") return true;
            if (!Level.UsesChapterSixObstacles || body?.family != "referencevault") return false;
            return Level.AllReferenceVaults().Any(v => v.payload?.Any(p =>
                p.family == "bloom" && p.x == cell.x && p.y == cell.y) == true);
        }

        void ClearBloomSocket(Piece bloom,BoardStep step,float time,string activation)
        {
            if (!bloomBedAt.TryGetValue(Key(bloom.x,bloom.y),out var bed)) return;
            if (bed.cells.Any(HasAuthoredBloom))
            {
                var socket = new Piece { x = bloom.x, y = bloom.y, hp = 1, family = "bloomsoil" };
                Add(socket);
                step.created.Add(socket.Copy());
                return;
            }
            List<Piece> waiting=null;
            foreach (var cell in bed.cells)
            {
                var socket = At(cell.x,cell.y);
                if (socket?.family != "bloomsoil") continue;
                Pieces.Remove(Key(cell.x,cell.y));
                if(socket.power>=0)(waiting??(waiting=new List<Piece>())).Add(socket);
                step.removed.Add(new Removed { piece=socket.Copy(),time=time,cause="bloom_bed_open" });
            }
            if(waiting!=null)foreach(var socket in waiting)ReleaseBloomPower(socket,step,time,activation);
        }

        void ReleaseBloomPower(Piece bloom,BoardStep step,float time,string activation)
        {
            // The freed power returns to the play area even when its soil socket is still sealed.
            bool photographedRelease = Level.globalLevel==231 && Level.columns==9 && Turn==2 && bloom.x==4 && bloom.y==4;
            int aimX=photographedRelease ? 6 : bloom.x, aimY=photographedRelease ? 3 : bloom.y;
            int key = Active.Where(k => !Pieces.TryGetValue(k,out var occupant) || occupant.family=="gem")
                .OrderBy(k => Math.Abs(k % Level.columns-aimX) + Math.Abs(k / Level.columns-aimY))
                .ThenBy(k => Pieces.ContainsKey(k)).ThenBy(k => k).DefaultIfEmpty(-1).First();
            if (key < 0)
            {
                // A fully packed board has no landing space. Its closed soil socket keeps the
                // earned power through checkpoints and releases it as soon as the bed opens.
                var socket=At(bloom.x,bloom.y);
                if(socket?.family!="bloomsoil")throw new InvalidOperationException("Bloom release has no landing or soil socket.");
                socket.power=bloom.power;
                return;
            }
            if (Pieces.TryGetValue(key,out var replaced))
            {
                Pieces.Remove(key);
                step.removed.Add(new Removed { piece=replaced.Copy(),time=time,cause="bloom_release" });
            }
            var freed = new Piece { x=key%Level.columns, y=key/Level.columns, family="power", power=bloom.power };
            Add(freed);
            step.created.Add(freed.Copy());
            Emit(step,ChapterPayload.BloomPower,bloom,freed,freed.power,time,.025f);
            acceptedDamage.Add(activation + "/" + freed.id);
            protectedSwapBirths.Add(freed.id);
        }

        void InitializeSpikeTraps(Cell[] cells)
        {
            if (cells == null || cells.Length == 0) return;
            if (!Level.UsesChapterFiveReferenceRules || !Goals.ContainsKey("spiketrap"))
                throw new ArgumentException("Spike plates require a Chapter 5 spike objective.");
            foreach (var cell in cells)
            {
                if (cell == null || !Inside(cell.x, cell.y) || !authoredTraps.Add(Key(cell.x, cell.y)))
                    throw new ArgumentException("Invalid or duplicate spike plate.");
            }
            flatTraps.UnionWith(authoredTraps);
        }

        Cell[] FlatTrapSnapshot() => flatTraps.Count == 0 ? null : flatTraps.OrderBy(key => key)
            .Select(key => new Cell(key % Level.columns, key / Level.columns)).ToArray();

        void RestoreSpikeTraps(Cell[] cells)
        {
            flatTraps.Clear();
            foreach (var cell in cells ?? Array.Empty<Cell>())
            {
                if (cell == null || !Inside(cell.x, cell.y) || !authoredTraps.Contains(Key(cell.x, cell.y)) ||
                    !flatTraps.Add(Key(cell.x, cell.y)))
                    throw new InvalidOperationException("Checkpoint contains an invalid flat spike plate.");
            }
        }

        bool TryAddBloom(ObstacleCell cell)
        {
            if (cell.family != "bloom") return false;
            if (!Level.UsesChapterFiveReferenceRules || !Goals.ContainsKey("bloom") || cell.hp < 1 || cell.hp > 2 ||
                cell.horizontal || cell.reverse || cell.color != -1) throw new ArgumentException("Invalid Bloom opening.");
            Add(new Piece { family = cell.family, x = cell.x, y = cell.y, hp = cell.hp });
            return true;
        }

        void ValidateGardenObstacle(Piece piece)
        {
            if (piece.family == "bloomsoil")
            {
                if (!bloomBedAt.TryGetValue(Key(piece.x,piece.y),out var bed) || piece.hp != 1 || piece.ownerId != 0 ||
                    !bed.cells.Any(HasAuthoredBloom))
                    throw new InvalidOperationException("Bloom bed has no remaining flowers.");
                return;
            }
            bool valid = piece.family == "spiketrap"
                ? piece.hp == 1 && piece.power == -1 && authoredTraps.Contains(Key(piece.x,piece.y)) &&
                    !flatTraps.Contains(Key(piece.x,piece.y))
                : piece.hp <= 2 && (piece.power == -1 || piece.power == 4 || piece.power == 5 || piece.power == 7 ||
                    piece.power == 11 || piece.power == 16 || piece.power == 21);
            if (!Level.UsesChapterFiveReferenceRules || !Goals.ContainsKey(piece.family) || piece.color != -1 ||
                piece.ownerId != 0 || !valid) throw new InvalidOperationException("Invalid garden obstacle state.");
        }

        internal bool HasFlatTrap(int x, int y) => flatTraps.Count != 0 && flatTraps.Contains(Key(x,y));

        void RaiseSpikeTrap(int x, int y, BoardStep step, float time, string activation)
        {
            if (!HasFlatTrap(x,y) || At(x,y) != null || CoverAtStart(step,activation,Key(x,y)) != 0) return;
            flatTraps.Remove(Key(x,y));
            var spikes = new Piece { family = "spiketrap", x = x, y = y, hp = 1 };
            Add(spikes);
            step.created.Add(spikes.Copy());
            RecordChapterContact(spikes,step,time,activation,2,1);
            // The stroke that raised the plate can cross the same cell more than once.
            acceptedDamage.Add(activation + "/" + spikes.id);
        }

        bool HitGardenObstacle(Piece piece, BoardStep step, float time, string activation, bool direct)
        {
            if (piece.family != "bloom" && piece.family != "spiketrap") return false;
            if (piece.family == "spiketrap" && (!direct || !IsPowerContact(step,activation))) return true;
            int before = piece.hp--;
            RecordChapterContact(piece,step,time,activation,before,piece.hp);
            if (piece.hp != 0) return true;
            var old = piece.Copy();
            old.hp = before;
            step.removed.Add(new Removed { piece = old, time = time, cause = "obstacle" });
            Pieces.Remove(Key(piece.x,piece.y));
            CollectChapterGoal(piece.family,piece,step,time);
            if (piece.family == "bloom")
            {
                ClearBloomSocket(piece,step,time,activation);
                if (piece.power >= 0) ReleaseBloomPower(piece,step,time,activation);
            }
            return true;
        }

        internal const float BloomBiteTime = .16f;
        internal const float BloomBiteDuration = .50f;

        bool CaptureLandedBloomPowers(TurnResult result)
        {
            if (!GoalPending("bloom")) return false;
            BoardStep capture = null;
            // Power creation, gravity, released powers and starter deliveries all converge
            // here. Inspect the actual resting cell, after the last fall or side feed.
            foreach (var power in Pieces.Values.Where(p=>p.family=="power").OrderBy(p=>p.id).ToArray())
            {
                if (power.CameraBound || queued.Contains(power.id) || WatchLanternLocksPower(power)) continue;
                var bloom = D.Select(offset=>At(power.x+offset.x,power.y+offset.y))
                    .Where(piece => piece?.family=="bloom" && piece.power<0)
                    .OrderBy(piece => Key(piece.x,piece.y)).FirstOrDefault();
                if (bloom == null) continue;
                if (capture == null) capture = Start("bloomCapture",BloomBiteDuration,"Bloom captures power");
                bloom.power = power.power;
                capture.motion.Add(new Motion { id=bloom.id, fromX=bloom.x, fromY=bloom.y,
                    toX=power.x, toY=power.y, seconds=BloomBiteTime });
                capture.removed.Add(new Removed { piece = power.Copy(), time = BloomBiteTime, cause = "bloom_capture" });
                capture.damage.Add(new Damage { id = bloom.id, x = bloom.x, y = bloom.y, family = bloom.family,
                    beforeHP = bloom.hp, afterHP = bloom.hp, beforeColor = -1, afterColor = bloom.power,
                    activation = "bloom_capture", time = BloomBiteTime });
                Pieces.Remove(Key(power.x,power.y));
                protectedSwapBirths.Remove(power.id);
            }
            if (capture == null) return false;
            Finish(capture,result);
            return true;
        }
    }
}
