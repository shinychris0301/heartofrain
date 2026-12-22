using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    [Serializable]
    public sealed class PetalChange : Cell
    {
        public float time;
        public bool placed, swept;
        public int sourceId, sourceX, sourceY;

        internal PetalChange AtTime(float shownTime)
        {
            var copy = (PetalChange)MemberwiseClone();
            copy.time = shownTime;
            return copy;
        }
    }

    public sealed partial class BoardModel
    {
        const int TrellisLayers = 4;
        const int ActiveLantern = 2;
        readonly HashSet<int> petals = new HashSet<int>();
        readonly HashSet<int> authoredPetalCells = new HashSet<int>();
        readonly Dictionary<int, int> reelLengths = new Dictionary<int, int>();
        public IReadOnlyCollection<int> Petals => petals;
        // Prior draft definitions tracked reels and a fixed reserve as two goals.
        // The recorded boards expose the number of petal beds currently on the board.
        bool DynamicPetalGoal => Level.UsesChapterFourReferenceRules && Goals.ContainsKey("petal");
        public static bool HasBlossomReel(IEnumerable<Piece> pieces) => pieces.Any(piece => piece.family == "blossomreel");
        bool AllGoalsComplete => Level.IsRewardRound ? Moves == 0 : Goals.Values.All(count => count == 0) && (!DynamicPetalGoal || !HasBlossomReel(Pieces.Values));

        // The photographed Level 182 lesson has exactly four opening tiles.
        // Its first swap produces three successive matches alongside the reel bases.
        int ReelLessonStage(TurnResult turn)
        {
            if (Level.globalLevel != 182 || !Level.UsesChapterFourReferenceRules || Turn != 1 ||
                turn.steps.Count == 0 || turn.steps[0].kind != "swap") return -1;
            var before = turn.steps[0].before;
            if (before.turn != 0 || before.pieces.Any(p => p.family == "power") ||
                before.pieces.Count(p => p.family == "blossomreel") != 36) return -1;
            var gems = before.pieces.Where(p => p.family == "gem").ToArray();
            if (gems.Length != 4 || gems.Any(p => p.x != 8 || p.y < 6 || p.y > 9 || p.color != (p.y == 8 ? 4 : 2))) return -1;
            var reel = At(7,8);
            return reel?.family == "blossomreel" ? reel.hp : 0;
        }

        static readonly int[,] reelLessonSettled = {
            { 4,4,1,4,2,4,1,2,5 }, // Lower row of the discharged bank.
            { 1,5,2,5,2,2,4,5,1 },
            { 4,4,2,1,4,5,5,1,4 }
        };

        static int ReelLessonRefill(int stage, int x, int y)
        {
            if (stage < 0 || y < 6 || y > 9) return -1;
            if (stage == 0) return y == 9 ? 2 : reelLessonSettled[y-6,x];
            if (x == 8) return stage == 3 ? (y == 9 ? 1 : 4) : (y == 9 ? 5 : 1);
            if (stage == 3 && x == 4) return y == 7 ? 2 : 5;
            if (stage == 2 && x == 5) return y == 6 ? 4 : 5;
            return -1;
        }

        internal static bool ChapterFourFamily(string family) =>
            family == "frosttrellis" || family == "blossomreel" || family == "watchlantern";

        bool TryAddChapterFour(ObstacleCell cell)
        {
            if (!ChapterFourFamily(cell.family)) return false;
            if (!Level.UsesChapterFourObstacles || ((cell.reverse || cell.horizontal) && cell.family != "blossomreel"))
                throw new ArgumentException("Invalid Chapter 4 obstacle orientation or level");
            bool reel = cell.family == "blossomreel";
            bool lantern = cell.family == "watchlantern";
            if (reel ? cell.hp < 2 || cell.hp > (cell.horizontal ? Level.columns : Level.rows) : cell.hp != (lantern ? ActiveLantern : TrellisLayers))
                throw new ArgumentException("Invalid Chapter 4 obstacle opening stage");

            var root = new Piece { family = cell.family, x = cell.x, y = cell.y, hp = cell.hp, horizontal = cell.horizontal, reverse = cell.reverse };
            Add(root);
            if (lantern && !Exits.Any(key => key % Level.columns == cell.x && key / Level.columns < cell.y))
                throw new ArgumentException("Watch Lantern requires an exit below its opening cell");
            if (!reel) return true;

            root.ownerId = root.id;
            reelLengths.Add(Key(root.x, root.y), root.hp);
            authoredPetalCells.Add(Key(root.x, root.y));
            for (int offset = 1; offset < root.hp; offset++)
            {
                var location = ReelCell(root, offset);
                Add(new Piece { family = root.family, x = location.x, y = location.y, hp = root.hp,
                    horizontal = root.horizontal, reverse = root.reverse, ownerId = root.id });
                authoredPetalCells.Add(Key(location.x, location.y));
            }
            if (DynamicPetalGoal)
                foreach (var location in ReelReleaseLane(root)) authoredPetalCells.Add(Key(location.x, location.y));
            return true;
        }

        void InitializeChapterFourFloor()
        {
            if (!Level.UsesChapterFourObstacles)
            {
                if (Level.petalCells?.Length > 0) throw new ArgumentException("Petals require a Chapter 4 board");
                return;
            }
            foreach (var cell in Level.petalCells ?? Array.Empty<Cell>())
            {
                if (cell == null || !Inside(cell.x, cell.y) || !petals.Add(Key(cell.x, cell.y)))
                    throw new ArgumentException("Invalid opening petal cell");
                authoredPetalCells.Add(Key(cell.x, cell.y));
            }
        }

        Cell[] PetalSnapshot() => petals.Count == 0 ? null : petals.OrderBy(key => key)
            .Select(key => new Cell(key % Level.columns, key / Level.columns)).ToArray();

        void RestoreChapterFourFloor(BoardSnapshot snapshot)
        {
            petals.Clear();
            foreach (var cell in snapshot.petalCells ?? Array.Empty<Cell>())
            {
                if (!Level.UsesChapterFourObstacles || cell == null || !Inside(cell.x, cell.y) ||
                    !authoredPetalCells.Contains(Key(cell.x, cell.y)) || !petals.Add(Key(cell.x, cell.y)))
                    throw new InvalidOperationException("Invalid petal checkpoint");
            }
        }

        internal static Cell ReelCell(Piece root, int offset)
        {
            int signed = root.reverse ? -offset : offset;
            return new Cell(root.x + (root.horizontal ? signed : 0), root.y + (root.horizontal ? 0 : signed));
        }

        IEnumerable<Cell> ReelReleaseLane(Piece root)
        {
            int limit = root.horizontal ? Level.columns : Level.rows;
            for (int i = 0; i < limit; i++)
            {
                var cell = ReelCell(root, i);
                if (Inside(cell.x, cell.y)) yield return cell;
                else if (!Level.UsesChapterSixObstacles || cell.x < 0 || cell.x >= Level.columns ||
                    cell.y < 0 || cell.y >= Level.rows) yield break;
            }
        }

        void ValidateChapterFour(Dictionary<string, int> counts)
        {
            int pendingPetals = 0;
            foreach (var piece in Pieces.Values)
            {
                if (!ChapterFourFamily(piece.family)) continue;
                if (!Goals.ContainsKey(piece.family) && !(piece.family == "blossomreel" && DynamicPetalGoal))
                    throw new InvalidOperationException("Missing " + piece.family + " goal");
                if (piece.family == "frosttrellis")
                {
                    if (piece.ownerId != 0 || piece.hp > TrellisLayers || piece.lastTrellisHit < 0 || piece.lastTrellisHit > Turn)
                        throw new InvalidOperationException("Invalid Frost Trellis state");
                }
                if (piece.family == "watchlantern" && (piece.ownerId != 0 || piece.hp > ActiveLantern))
                    throw new InvalidOperationException("Invalid Watch Lantern state");
                if (piece.family != "blossomreel") continue;
                if (piece.ownerId == 0) throw new InvalidOperationException("Blossom Reel requires an anchor");
                if (!piece.IsAnchor) continue;
                if (!reelLengths.TryGetValue(Key(piece.x, piece.y), out int originalLength) || piece.hp > originalLength)
                    throw new InvalidOperationException("Invalid Blossom Reel length");
                if (!DynamicPetalGoal) pendingPetals += originalLength;
                for (int offset = 0; offset < originalLength; offset++)
                {
                    var position = ReelCell(piece, offset);
                    if ((!DynamicPetalGoal && petals.Contains(Key(position.x, position.y))) ||
                        (At(position.x, position.y)?.FootprintOwnerId == piece.id) != (offset < piece.hp))
                        throw new InvalidOperationException("Broken Blossom Reel footprint");
                }
                if (Pieces.Values.Count(member => member.FootprintOwnerId == piece.id) != piece.hp)
                    throw new InvalidOperationException("Unexpected Blossom Reel segment");
            }
            if (!petals.IsSubsetOf(authoredPetalCells)) throw new InvalidOperationException("Petal outside its authored bed");
            int totalPetals = pendingPetals + petals.Count;
            if (totalPetals > 0 && !Goals.ContainsKey("petal")) throw new InvalidOperationException("Missing petal goal");
            counts["petal"] = totalPetals;
        }

        public bool WatchLanternLocksPower(Piece piece)
        {
            if (!Level.UsesChapterFourObstacles || piece?.family != "power") return false;
            foreach (var direction in D)
            {
                var lantern = At(piece.x + direction.x, piece.y + direction.y);
                if (lantern?.family == "watchlantern" && !UnderBlueprint(lantern) && lantern.hp == ActiveLantern &&
                    CanCatchFromLanternOffset(piece.x-lantern.x, piece.y-lantern.y, Level.UsesChapterFourReferenceRules)) return true;
            }
            return false;
        }

        public bool CanActivatePower(Piece piece) =>
            piece?.family == "power" && !piece.CameraBound && !WatchLanternLocksPower(piece);

        internal static bool CanCatchFromLanternOffset(int dx, int dy, bool referenceRule) =>
            Math.Abs(dx) + Math.Abs(dy) == 1 && (!referenceRule || dy == 0);

        bool LanternSuppressesContact(Piece power, BoardStep step, string activation)
        {
            if (WatchLanternLocksPower(power)) return true;
            if (!Level.UsesChapterFourReferenceRules || !Goals.ContainsKey("watchlantern")) return false;
            // A single beam can strike the lantern before it reaches the held power.
            // That beam frees the power. A later activation can then set it off.
            foreach (var hit in step.damage)
                if (hit.family == "watchlantern" && hit.beforeHP == ActiveLantern && hit.afterHP == 1 &&
                    hit.activation == activation && CanCatchFromLanternOffset(power.x-hit.x, power.y-hit.y, true)) return true;
            return false;
        }

        static void ChapterFourDamage(BoardStep step, Piece piece, int before, float time, string activation, float hold = .66f)
        {
            step.damage.Add(new Damage { id = piece.id, x = piece.x, y = piece.y, family = piece.family,
                beforeHP = before, afterHP = piece.hp, time = time, activation = activation });
            step.duration = Math.Max(step.duration, time + hold);
        }

        bool HitChapterFour(Piece piece, BoardStep step, float time, string activation, bool direct)
        {
            switch (piece.family)
            {
                case "watchlantern":
                    if (direct && (piece.hp == ActiveLantern || Level.UsesChapterFourReferenceRules))
                    {
                        int beforeLamp = piece.hp;
                        piece.hp = 1;
                        ChapterFourDamage(step, piece, beforeLamp, time, activation);
                    }
                    return true;
                case "frosttrellis":
                    if (step.kind != "booster" && piece.lastTrellisHit == Turn) return true;
                    piece.lastTrellisHit = Turn;
                    int before = piece.hp--;
                    ChapterFourDamage(step, piece, before, time, activation);
                    if (piece.hp == 0) RetireChapterFour(piece, before, step, time);
                    return true;
                case "blossomreel":
                    RetractReel(piece, step, time, activation);
                    return true;
                default:
                    return false;
            }
        }

        void RetireChapterFour(Piece piece, int before, BoardStep step, float time)
        {
            Pieces.Remove(Key(piece.x, piece.y));
            var retired = piece.Copy();
            retired.hp = before;
            step.removed.Add(new Removed { piece = retired, cause = "obstacle", time = time });
            if (!Goals.ContainsKey(piece.family)) return;
            GoalDelta(piece.family, -1);
            step.collections.Add(new GoalCollection { family = piece.family, x = piece.x, y = piece.y,
                launch = time + .13f, arrival = time + .64f });
        }

        void RetractReel(Piece reel, BoardStep step, float time, string activation)
        {
            int before = reel.hp;
            bool discharge = DynamicPetalGoal && before == 2;
            if (discharge)
            {
                var head = ReelCell(reel, 1);
                var retiredHead = At(head.x, head.y);
                Pieces.Remove(Key(head.x, head.y));
                RevealConcealedGuardian(Key(head.x, head.y),step,activation);
                step.removed.Add(new Removed { piece = retiredHead.Copy(), cause = "reel_retract", time = time });
            }
            reel.hp = discharge ? 0 : before - 1;
            ChapterFourDamage(step, reel, before, time, activation);
            if (reel.hp > 0)
            {
                var tip = ReelCell(reel, reel.hp);
                var removed = At(tip.x, tip.y);
                Pieces.Remove(Key(tip.x, tip.y));
                RevealConcealedGuardian(Key(tip.x, tip.y),step,activation);
                step.removed.Add(new Removed { piece = removed.Copy(), cause = "reel_retract", time = time });
                foreach (var member in Pieces.Values.Where(member => member.FootprintOwnerId == reel.id))
                    member.hp = reel.hp;
                return;
            }

            RetireChapterFour(reel, before, step, time);
            RevealConcealedGuardian(Key(reel.x,reel.y),step,activation);
            if (DynamicPetalGoal)
            {
                ReleasePetalsAlongLane(reel, step, time);
                return;
            }
            int originalLength = reelLengths[Key(reel.x, reel.y)];
            var changes = step.petalChanges ?? (step.petalChanges = new List<PetalChange>());
            var footprint = new HashSet<int>();
            for (int offset = 0; offset < originalLength; offset++)
            {
                var cell = ReelCell(reel, offset);
                int key = Key(cell.x, cell.y);
                footprint.Add(key);
                if (!petals.Add(key)) throw new InvalidOperationException("Blossom Reel deposited the same petal twice");
                changes.Add(new PetalChange { placed = true, x = cell.x, y = cell.y, sourceId = reel.id,
                    sourceX = reel.x, sourceY = reel.y, time = time + .20f + .035f * offset });
            }

            string pulse = ActivationId("blossom_pulse");
            foreach (var direction in D)
            {
                var neighbor = At(reel.x + direction.x, reel.y + direction.y);
                if (neighbor != null && !footprint.Contains(Key(neighbor.x, neighbor.y)) && !neighbor.IsMatchPiece)
                    Hit(neighbor, step, time + .16f, pulse, true, -1);
            }
        }

        void ReleasePetalsAlongLane(Piece reel, BoardStep step, float start)
        {
            var changes = step.petalChanges ?? (step.petalChanges = new List<PetalChange>());
            string pulse = ActivationId("blossom_pulse");
            foreach (var cell in ReelReleaseLane(reel))
            {
                int distance = Math.Abs(cell.x - reel.x) + Math.Abs(cell.y - reel.y);
                float contact = start + .13f + .045f * distance;
                var target = At(cell.x, cell.y);
                Hit(target, step, contact, pulse, true, -1, clearPetal: false);
                // A Coil can charge on contact, but its permanent base has no collectible floor.
                bool placed = target?.family != "coil" && petals.Add(Key(cell.x, cell.y));
                if (placed) GoalDelta("petal", 1);
                changes.Add(new PetalChange { swept = true, placed = placed, x = cell.x, y = cell.y, sourceId = reel.id,
                    sourceX = reel.x, sourceY = reel.y, time = contact + .07f });
                step.duration = Math.Max(step.duration, contact + .60f);
            }
        }

        internal bool CanClearPetal(int x, int y) =>
            Level.UsesChapterFourObstacles && petals.Contains(Key(x, y)) && !ShieldsLowerLayer(At(x, y));

        void ClearSurfaceLayers(int x, int y, BoardStep step, float time, string activation)
        {
            if (snow != null) ClearSnow(x,y,step,time,activation);
            if (!CanClearPetal(x, y)) return;
            int key = Key(x, y);
            if (CoverAtStart(step, activation, key) != 0 ||
                step.petalChanges?.Any(change => change.placed && change.x == x && change.y == y) == true) return;
            petals.Remove(key);
            GoalDelta("petal", -1);
            var changes = step.petalChanges ?? (step.petalChanges = new List<PetalChange>());
            changes.Add(new PetalChange { x = x, y = y, time = time });
            step.collections.Add(new GoalCollection { family = "petal", x = x, y = y,
                launch = time + .08f, arrival = time + .56f });
        }

        void MendChapterFourTrellises(TurnResult result)
        {
            if (!Level.UsesChapterFourObstacles) return;
            var neglected = Pieces.Values.Where(piece => piece.family == "frosttrellis" &&
                piece.hp < TrellisLayers && piece.lastTrellisHit < Turn).OrderBy(piece => piece.id).ToArray();
            if (neglected.Length == 0) return;
            var step = Start("trellisMend", .66f, "Frost Trellis mends");
            foreach (var piece in neglected)
            {
                int before = piece.hp;
                int key = Key(piece.x,piece.y);
                piece.hp = frostWallAt.ContainsKey(key) ? before + 1 : TrellisLayers;
                ChapterFourDamage(step, piece, before, 0, "trellis_mend");
            }
            Finish(step, result);
        }

        void RelightWatchLanterns(TurnResult result)
        {
            if (!Level.UsesChapterFourReferenceRules || !Goals.ContainsKey("watchlantern")) return;
            BoardStep relight = null;
            foreach (var lantern in Pieces.Values.Where(p => p.family == "watchlantern" && p.hp == 1).OrderBy(p => p.id))
            {
                if (result.steps.Any(step => step.damage.Any(hit => hit.id == lantern.id && hit.afterHP == 1))) continue;
                if (relight == null) relight = Start("lanternRelight", .36f, "Watch Lantern relights");
                lantern.hp = ActiveLantern;
                ChapterFourDamage(relight, lantern, 1, 0, "lantern_relight");
            }
            if (relight != null) Finish(relight, result);
        }
    }
}
