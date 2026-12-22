using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        int remainingEggReserve;
        int[] pumpkinReserve;
        internal IReadOnlyList<int> RemainingPumpkinsByColumn => pumpkinReserve;
        public int RemainingEggReserve => remainingEggReserve;

        // The retained Level98 entry shows51 eggs but a101-egg goal. Later
        // settled frames contain new eggs after refills. Keep the additional
        // supply in model state: entering an egg never collects its goal.
        void InitializeReferenceEggReserve()
        {
            if (Level.referenceEggReserve < 0 || Level.referenceEggReserve > 9999 ||
                Level.referenceEggReserve > 0 &&
                (Level.chapterTwoReferenceVersion != 1 || !Level.fallingEggs || !Goals.ContainsKey("egg")))
                throw new ArgumentException("Invalid finite reference egg supply");
            remainingEggReserve = Level.referenceEggReserve;
            var pumpkins = Level.pumpkinReserveByColumn;
            if (pumpkins != null && pumpkins.Length > 0)
            {
                if (!Level.UsesChapterFiveObstacles || !Goals.ContainsKey("pumpkin") || pumpkins.Length != Level.columns ||
                    pumpkins.Any(n => n < 0 || n > 999) || pumpkins.Sum() > Goals["pumpkin"])
                    throw new ArgumentException("Invalid pumpkin refill supply");
                pumpkinReserve = (int[])pumpkins.Clone();
            }
        }

        void AddReferenceEggReserveGoalCounts(Dictionary<string, int> counts)
        {
            if (remainingEggReserve < 0 || remainingEggReserve > Level.referenceEggReserve)
                throw new InvalidOperationException("Invalid remaining reference egg supply");
            if (pumpkinReserve != null)
            {
                counts.TryGetValue("pumpkin", out int pumpkins);
                counts["pumpkin"] = pumpkins + pumpkinReserve.Sum();
            }
            if (remainingEggReserve == 0) return;
            int visible;
            counts.TryGetValue("egg", out visible);
            counts["egg"] = visible + remainingEggReserve;
        }

        Piece NewReferenceRefillPiece(int x, int y, int entranceY)
        {
            if (Level.IsRewardRound) return RewardRefill(x, y);
            if (guardianReserve != null && guardianReserve[x] > 0)
            {
                guardianReserve[x]--;
                return new Piece { id=nextId++, x=x, y=y, family="crownlion", hp=2 };
            }
            if (mummyReserve != null && mummyReserve[x] > 0 && mummyEntrances.Contains(Key(x, entranceY)))
            {
                mummyReserve[x]--;
                return new Piece { id = nextId++, x = x, y = y, family = "mummy", hp = MummyStages };
            }
            if (pumpkinReserve != null && pumpkinReserve[x] > 0)
            {
                pumpkinReserve[x]--;
                return new Piece { id = nextId++, x = x, y = y, family = "pumpkin", hp = 2 };
            }
            if (knightReserveByColumn != null && knightReserveByColumn[x] > 0 &&
                (knightEntranceKeys == null || knightEntranceKeys.Contains(Key(x, entranceY))))
            {
                knightReserveByColumn[x]--;
                remainingKnightReserve--;
                return new Piece { id = nextId++, x = x, y = y, family = "ironseal", hp = 1 };
            }
            // A large blast may leave no regular tile for a Coil to convert.
            // Deliver its already-earned supply at the next refill.
            if (pendingVolts>0)
            {
                pendingVolts--;
                return new Piece {id=nextId++,x=x,y=y,family="volt",hp=1,color=VoltColor};
            }
            bool egg = remainingEggReserve > 0 &&
                (!Pieces.Values.Any(piece => piece.family == "egg") || Rand(3) == 0);
            if (egg)
            {
                remainingEggReserve--;
                return new Piece { id = nextId++, x = x, y = y, family = "egg", hp = 1 };
            }
            return new Piece { id = nextId++, x = x, y = y, family = "gem", color = NewColor() };
        }

        void RestoreReferenceEggReserve(BoardCheckpoint state)
        {
            if (state.remainingEggReserve < 0 || state.remainingEggReserve > Level.referenceEggReserve)
                throw new InvalidOperationException("Invalid reference egg supply checkpoint");
            remainingEggReserve = state.remainingEggReserve;
            var saved = state.pumpkinReserveByColumn;
            if (pumpkinReserve == null ? saved?.Length > 0 :
                saved == null || saved.Length != pumpkinReserve.Length ||
                saved.Where((count, i) => count < 0 || count > Level.pumpkinReserveByColumn[i]).Any())
                throw new InvalidOperationException("Invalid remaining pumpkin supply");
            if (pumpkinReserve != null) pumpkinReserve = (int[])saved.Clone();
        }

        IEnumerable<int> EggLaneNeighbors(int key)
        {
            foreach (var direction in D)
            {
                var piece = At(key % Level.columns + direction.x, key / Level.columns + direction.y);
                if (piece != null && (piece.family == "gem" || piece.family == "egg"))
                    yield return Key(piece.x, piece.y);
            }
        }

        Dictionary<int,int> EggLanePaths(int start, out List<int> reachable)
        {
            var previous = new Dictionary<int,int> { { start, start } };
            reachable = new List<int>();
            var queue = new Queue<int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                reachable.Add(current);
                foreach (int next in EggLaneNeighbors(current))
                    if (!previous.ContainsKey(next)) { previous.Add(next, current); queue.Enqueue(next); }
            }
            return previous;
        }

        // Existing eggs can split the eight-cell starting room on level 98. In that
        // position even a perfect permutation of ordinary colors cannot make a move.
        // Keep the normal reshuffle first. Its fallback operates in one connected
        // lane of movable pieces and keeps the finite egg supply and every actor ID.
        bool TryRecoverEggRefill(TurnResult result)
        {
            if (Level.globalLevel != 98 || Level.referenceEggReserve <= 0) return false;
            int[] best = null;
            HashSet<int> bestLane = null;
            int fewestEggs = 5;
            var visited = new HashSet<int>();
            foreach (var gem in Pieces.Values.Where(p => p.family == "gem").OrderBy(p => p.id))
            {
                int start = Key(gem.x, gem.y);
                if (visited.Contains(start)) continue;
                EggLanePaths(start, out var reachable);
                var lane = new HashSet<int>(reachable);
                visited.UnionWith(lane);
                if (lane.Count(k => Pieces[k].family == "gem") < 4) continue;
                foreach (int center in lane.OrderBy(k => k))
                {
                    int x = center % Level.columns, y = center / Level.columns;
                    foreach (var axis in new[] { new Cell(1,0), new Cell(0,1) })
                    {
                        var left = At(x-axis.x,y-axis.y); var right = At(x+axis.x,y+axis.y);
                        if (left == null || right == null) continue;
                        int a = Key(left.x,left.y), c = Key(right.x,right.y);
                        if (!lane.Contains(a) || !lane.Contains(c)) continue;
                        var line = new[] { a, center, c };
                        // Swap the fourth tile into any position in the line.
                        foreach (int pivot in line)
                            foreach (int donor in EggLaneNeighbors(pivot).Where(k => !line.Contains(k)))
                            {
                                var slots = new[] { line.First(k => k != pivot), pivot, line.Last(k => k != pivot), donor };
                                int eggs = slots.Count(k => Pieces[k].family == "egg");
                                if (eggs >= fewestEggs) continue;
                                best = slots; bestLane = lane; fewestEggs = eggs;
                            }
                    }
                }
            }
            if (best == null) return false;
            foreach (int target in best.Where(k => Pieces[k].family == "egg"))
            {
                var paths = EggLanePaths(target, out var reachable);
                // The breadth-first queue finds the nearest donor outside the four
                // reserved cells. Every intermediate piece returns to its own cell.
                int donor = reachable.First(k => !best.Contains(k) && Pieces[k].family == "gem");
                var path = new List<int> { donor };
                while (path.Last() != target) path.Add(paths[path.Last()]);
                for (int i = 1; i < path.Count; i++) ExchangeEggLaneCells(path[i-1], path[i], result);
                for (int i = path.Count-2; i > 0; i--) ExchangeEggLaneCells(path[i-1], path[i], result);
            }

            var shuffle = Start("shuffle", .45f, "Reshuffle");
            var gems = bestLane.OrderBy(k => k).Select(k => Pieces[k]).Where(p => p.family == "gem").ToArray();
            var colors = gems.Select(p => p.color).ToArray();
            for (int attempt = 0; attempt < 100; attempt++)
            {
                for (int i = colors.Length-1; i > 0; i--)
                {
                    int j = Rand(i+1), held = colors[i]; colors[i] = colors[j]; colors[j] = held;
                }
                for (int i = 0; i < gems.Length; i++) gems[i].color = colors[i];
                if (Matches(null).Count == 0 && HasLegalSwap()) { Finish(shuffle,result); return true; }
            }
            // A very small surviving color inventory can have fewer than three of
            // every color. Deal a settled local pattern using the active palette.
            var palette = Level.activeColors;
            foreach (var piece in gems) piece.color = palette[2 + (piece.x + piece.y) % 2];
            for (int i = 0; i < best.Length; i++) Pieces[best[i]].color = palette[i == 1 ? 1 : 0];
            if (Matches(null).Count != 0 || !HasLegalSwap())
                throw new InvalidOperationException("Failed to deal the recovered egg lane.");
            Finish(shuffle,result);
            return true;
        }

        void ExchangeEggLaneCells(int first, int second, TurnResult result)
        {
            var a = Pieces[first]; var b = Pieces[second];
            var step = Start("swap", .12f, "Reshuffle");
            step.motion.Add(new Motion { id=a.id, fromX=a.x, fromY=a.y, toX=b.x, toY=b.y });
            step.motion.Add(new Motion { id=b.id, fromX=b.x, fromY=b.y, toX=a.x, toY=a.y });
            Exchange(a,b);
            Finish(step,result);
        }
    }
}
