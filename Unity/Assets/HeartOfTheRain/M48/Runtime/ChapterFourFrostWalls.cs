using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    [Serializable]
    public sealed class FrostWallDefinition
    {
        public Cell[] cells;
        public Cell[] insetBombs;
        public ObstacleCell[] payload;
    }

    public sealed partial class BoardModel
    {
        readonly Dictionary<int, FrostWallDefinition> frostWallAt = new Dictionary<int, FrostWallDefinition>();
        Piece pendingFrostContact;

        static readonly int[] firstIceLessonRefill = {1,2,4};
        static readonly int[] secondIceLessonRefill = {4,1,1};

        int[] IceLessonRefill(TurnResult turn)
        {
            if(Level.globalLevel!=161 || !Level.UsesChapterFourReferenceRules ||
                Turn<1 || Turn>2 || turn.steps.Count==0 || turn.steps[0].kind!="swap" ||
                turn.steps.Any(step=>step.kind=="gravity")) return null;
            int row=Turn==1?7:8;
            if(!turn.steps[0].motion.Any(move=>move.fromX==6 && move.toX==5 && move.fromY==row && move.toY==row)) return null;
            return Turn==1?firstIceLessonRefill:secondIceLessonRefill;
        }

        void InitializeFrostWalls()
        {
            foreach (var wall in Level.frostWalls ?? Array.Empty<FrostWallDefinition>())
            {
                if (!Level.UsesChapterFourObstacles || wall?.cells == null || wall.cells.Length == 0)
                    throw new ArgumentException("Empty or misplaced frost wall");
                foreach (var cell in wall.cells)
                {
                    if (cell == null || !Inside(cell.x, cell.y) || frostWallAt.ContainsKey(Key(cell.x, cell.y)) ||
                        !(At(cell.x, cell.y)?.family == "frosttrellis" || At(cell.x, cell.y)?.family == "referencevault"))
                        throw new ArgumentException("Frost wall cells must occupy distinct trellis or vault positions");
                    frostWallAt.Add(Key(cell.x, cell.y), wall);
                }
                var hidden = new HashSet<int>();
                var insets = new HashSet<int>();
                foreach (var cell in wall.insetBombs ?? Array.Empty<Cell>())
                {
                    if (cell==null || !Inside(cell.x,cell.y) || At(cell.x,cell.y)?.power!=21 ||
                        !insets.Add(Key(cell.x,cell.y))) throw new ArgumentException("Invalid inset Bomb");
                }
                foreach (var item in wall.payload ?? Array.Empty<ObstacleCell>())
                    if (item == null || !Inside(item.x,item.y) || !hidden.Add(Key(item.x,item.y)) ||
                        (!frostWallAt.TryGetValue(Key(item.x,item.y), out var owner) || owner != wall) &&
                        !insets.Contains(Key(item.x,item.y)))
                        throw new ArgumentException("Invalid concealed frost wall occupant");
            }
        }

        void ReleaseEmbeddedFrostWall(TurnResult result)
        {
            if (pendingFrostContact == null) return;
            var contact = pendingFrostContact;
            pendingFrostContact = null;
            var wall = frostWallAt[Key(contact.x,contact.y)];
            var step = Start("frostRelease", .82f, "Frost wall breaks");
            BreakFrostWall(wall, contact, step, 0, "frost_release");
            Finish(step, result);
        }

        bool HitFrostWall(Piece struck, BoardStep step, float time, string activation)
        {
            if (struck.family != "frosttrellis" || !frostWallAt.TryGetValue(Key(struck.x,struck.y), out var wall))
                return false;
            // Hit deduplicates by piece and activation. Damage is local to the struck
            // pane, including a different match or power later in the same cascade.
            if (pendingFrostContact != null &&
                frostWallAt[Key(pendingFrostContact.x, pendingFrostContact.y)] == wall) return true;
            var blast = step.powerPlan;
            bool insetChain = blast?.kind == 21 && wall.insetBombs?.Any(cell =>
                cell.x == blast.originX && cell.y == blast.originY) == true;
            if (wall.insetBombs?.Length > 0 && (insetChain || struck.hp == 1))
            {
                pendingFrostContact = struck;
                foreach (var cell in wall.insetBombs)
                {
                    var bomb = At(cell.x,cell.y);
                    if (bomb?.family == "power" && bomb.power == 21 && queued.Add(bomb.id))
                        pending.Enqueue(new Activation { kind=21, originId=bomb.id,
                            triggerTime=powerStart+time, triggerOriginId=powerOrigin });
                }
                return true;
            }
            if (struck.hp == 1) BreakFrostWall(wall, struck, step, time, activation);
            else
            {
                int before = struck.hp--;
                struck.lastTrellisHit = Turn;
                ChapterFourDamage(step, struck, before, time, activation);
            }
            return true;
        }

        void BreakFrostWall(FrostWallDefinition wall, Piece struck, BoardStep step, float time, string activation)
        {
            var distances = FrostShatterDistances(wall, struck);
            int farthest = distances.Values.Max();
            float interval = Math.Min(.054f, .67f / Math.Max(1, farthest));
            float spread = farthest * interval;
            // These are presentation times. All panes still retire in the same model step.
            float revealTime = wall.payload?.Length > 0 ? .39f : .24f;
            step.duration = Math.Max(step.duration, time + Math.Max(.66f, spread + revealTime));
            foreach (var cell in wall.cells)
            {
                int key = Key(cell.x, cell.y);
                var member = At(cell.x, cell.y);
                if (member?.family != "frosttrellis") throw new InvalidOperationException("Split frost wall");
                Pieces.Remove(key);
                var retired = member.Copy();
                int before = member.hp;
                member.hp = 0;
                float shatter = time + distances[key] * interval;
                step.removed.Add(new Removed { piece=retired, time=shatter, cause="obstacle" });
                if (member == struck || wall.cells.Length <= 10 || (cell.x + 2 * cell.y) % 4 == 0)
                    ChapterFourDamage(step, member, before, shatter, activation, .24f);
            }

            GoalDelta("frosttrellis", -wall.cells.Length);
            float collect = time + Math.Max(.18f, spread * .67f);
            step.collections.Add(new GoalCollection { family="frosttrellis", x=struck.x, y=struck.y,
                amount=wall.cells.Length, launch=collect, arrival=collect+.52f });
            foreach (var item in wall.payload ?? Array.Empty<ObstacleCell>())
            {
                if (item.family=="gem") Add(new Piece{family="gem",x=item.x,y=item.y,color=item.color});
                else AddObstacle(item);
                var exposed = At(item.x,item.y);
                acceptedDamage.Add(activation + "/" + exposed.id);
                step.created.Add(exposed.Copy());
            }
        }

        Dictionary<int, int> FrostShatterDistances(FrostWallDefinition wall, Piece struck)
        {
            int origin = Key(struck.x, struck.y);
            var distances = new Dictionary<int, int>(wall.cells.Length) { [origin] = 0 };
            var frontier = new Queue<int>();
            frontier.Enqueue(origin);
            while (frontier.Count > 0)
            {
                int current = frontier.Dequeue();
                int x = current % Level.columns, y = current / Level.columns;
                int nextDistance = distances[current] + 1;
                void Visit(int nx, int ny)
                {
                    if (!Inside(nx, ny)) return;
                    int next = Key(nx, ny);
                    if (!frostWallAt.TryGetValue(next, out var owner) || owner != wall || distances.ContainsKey(next)) return;
                    distances.Add(next, nextDistance);
                    frontier.Enqueue(next);
                }
                Visit(x - 1, y);
                Visit(x + 1, y);
                Visit(x, y - 1);
                Visit(x, y + 1);
            }
            foreach (var cell in wall.cells)
            {
                int key = Key(cell.x, cell.y);
                if (!distances.ContainsKey(key))
                    distances.Add(key, Math.Abs(cell.x - struck.x) + Math.Abs(cell.y - struck.y));
            }
            return distances;
        }

        void CountFrostPayload(Dictionary<string,int> counts)
        {
            foreach (var wall in Level.frostWalls ?? Array.Empty<FrostWallDefinition>())
            {
                var first = wall.cells[0];
                var body = At(first.x,first.y);
                bool present = body?.family == "frosttrellis";
                foreach (var cell in wall.cells)
                {
                    var p = At(cell.x,cell.y);
                    if ((p?.family == "frosttrellis") != present)
                        throw new InvalidOperationException("Inconsistent frost wall checkpoint");
                }
                if (!present) continue;
                foreach (var item in wall.payload ?? Array.Empty<ObstacleCell>())
                {
                    var p = new Piece { family=item.family, hp=item.hp };
                    string family = GoalFamily(p);
                    counts.TryGetValue(family, out int visible);
                    counts[family] = visible + GoalUnits(p);
                }
            }
            if (Level.concealedKnightCells != null)
            {
                counts.TryGetValue("ironseal", out int visible);
                counts["ironseal"] = visible + Level.concealedKnightCells.Count(c => At(c.x,c.y)?.family == "ghostbox");
            }
        }
    }
}
