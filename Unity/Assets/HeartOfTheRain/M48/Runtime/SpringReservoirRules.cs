using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        internal static bool ReservoirFamily(string family) =>
            family == "springreservoir" || family == "fishcapsule" || family == "riverfish";

        internal static bool ReservoirPayload(ChapterPayload payload) =>
            payload == ChapterPayload.ReservoirCapsule || payload == ChapterPayload.ReservoirFish;

        bool TryAddSpringReservoir(ObstacleCell cell)
        {
            if (!ReservoirFamily(cell.family)) return false;
            if (!Level.UsesChapterFiveObstacles || !Goals.ContainsKey("riverfish") || cell.family != "springreservoir" ||
                cell.hp != 4 || cell.horizontal || cell.reverse || cell.color != -1)
                throw new ArgumentException("The reservoir needs a Chapter 5 fish objective and an intact 2×2 source.");

            AddReservoirBody(cell.family, cell.x, cell.y, cell.hp, 2, 2);
            return true;
        }

        Piece AddReservoirBody(string family, int x, int y, int hp, int width, int height)
        {
            var root = new Piece { family = family, x = x, y = y, hp = hp, horizontal = family == "fishcapsule" && width == 2 };
            Add(root);
            if (family == "riverfish") return root;

            root.ownerId = root.id;
            for (int dy = 0; dy < height; dy++)
                for (int dx = 0; dx < width; dx++)
                    if (dx != 0 || dy != 0)
                        Add(new Piece { family = family, x = x + dx, y = y + dy, hp = hp, ownerId = root.id,
                            horizontal = root.horizontal });
            return root;
        }

        bool HitReservoirObstacle(Piece piece, BoardStep step, float time, string activation)
        {
            if (!ReservoirFamily(piece.family)) return false;
            // Simultaneous match groups contact the board before its newly
            // released bodies arrive. The next resolver step can hit them.
            if (step.created.Any(created => created.id == piece.id)) return true;
            float contactTime = time;
            var previousHit = step.damage.LastOrDefault(hit => hit.id == piece.id);
            if (previousHit != null) time = Math.Max(time, previousHit.time + .12f);

            int before = piece.hp;
            int after = before - 1;
            int width = piece.family == "springreservoir" || piece.horizontal ? 2 : 1;
            int height = piece.family == "springreservoir" || piece.family == "fishcapsule" && !piece.horizontal ? 2 : 1;
            for (int dy = 0; dy < height; dy++)
                for (int dx = 0; dx < width; dx++)
                {
                    int x = piece.x + dx, y = piece.y + dy;
                    if (after > 0) At(x, y).hp = after;
                    else Pieces.Remove(Key(x, y));
                }

            RecordChapterContact(piece, step, time, activation, before, after);
            if (after > 0) return true;

            step.removed.Add(new Removed { piece = piece.Copy(), time = time, cause = "obstacle" });
            if (piece.family == "riverfish")
            {
                CollectChapterGoal("riverfish", piece, step, time);
                return true;
            }

            bool releasesCapsules = piece.family == "springreservoir";
            for (int slot = 0; slot < 2; slot++)
            {
                var placement = Level.UsesChapterFiveReferenceRules ? ReservoirLanding(releasesCapsules,step.powerPlan,contactTime) :
                    (piece.x + (releasesCapsules ? 0 : slot),piece.y + (releasesCapsules ? slot : 0),releasesCapsules);
                var (x,y,horizontal) = placement;
                int bodyWidth = releasesCapsules && horizontal ? 2 : 1;
                int bodyHeight = releasesCapsules && !horizontal ? 2 : 1;
                for (int dy=0; dy<bodyHeight; dy++)
                    for (int dx=0; dx<bodyWidth; dx++)
                        if (At(x+dx,y+dy) is Piece gem) RemoveGem(gem,step,time,"reservoir_landing");
                var target = AddReservoirBody(releasesCapsules ? "fishcapsule" : "riverfish",x,y,2,bodyWidth,bodyHeight);
                step.created.Add(target.Copy());
                var flight = Emit(step, releasesCapsules ? ChapterPayload.ReservoirCapsule : ChapterPayload.ReservoirFish,
                    piece, target, slot, time, .15f + slot * .035f);
                flight.verticalSource = piece.family == "fishcapsule" && !piece.horizontal;
                flight.verticalTarget = releasesCapsules && !horizontal;
            }
            return true;
        }

        (int x,int y,bool horizontal) ReservoirLanding(bool capsule,ReviewPlan plan,float time)
        {
            // The tanks and capsules launch into free tile space. The just-cleared source
            // also provides a legal landing on tightly packed boards.
            bool Available(int x,int y) => Inside(x,y) && (At(x,y)==null || At(x,y).family=="gem");
            var choices = new List<(int x,int y,bool horizontal)>();
            for (int y=0; y<Level.rows; y++)
                for (int x=0; x<Level.columns; x++)
                {
                    if (!Available(x,y)) continue;
                    if (!capsule || Available(x+1,y)) choices.Add((x,y,capsule));
                    if (capsule && Available(x,y+1)) choices.Add((x,y,false));
                }
            // Newborn fish cannot be damaged in their creation wave. Keep the
            // whole body clear of pending Seeker impacts when space permits.
            if (plan != null && LivePowerPlan.IsSeeker(plan.kind))
            {
                var incoming = new HashSet<int>();
                void Protect(ReviewFlight flight)
                {
                    // Include simultaneous arrivals. Mono may retain more precision
                    // in the sum than in the stored contact timestamp.
                    if (flight.start+flight.travel >= time-.00001f)
                        incoming.Add(Key(flight.targetX,flight.targetY));
                }
                if (plan.flight != null) Protect(plan.flight);
                else if (plan.flights != null) foreach (var flight in plan.flights) Protect(flight);
                if (incoming.Count > 0)
                {
                    var free = choices.Where(c => !incoming.Contains(Key(c.x,c.y)) &&
                        (!capsule || !incoming.Contains(c.horizontal ? Key(c.x+1,c.y) : Key(c.x,c.y+1)))).ToList();
                    if (free.Count != 0) choices = free;
                }
            }
            return choices[Rand(choices.Count)];
        }

        // Capsules travel as one two-cell body. The ordinary column compactor
        // first vacates the supporting tiles; side feeds wait for the full body.
        bool DropFishCapsules(TurnResult turn, HashSet<int> dirty)
        {
            BoardStep falling = null;
            var capsules = Pieces.Values.Where(p => p.family == "fishcapsule" && p.IsAnchor)
                .OrderBy(p => p.y).ThenBy(p => p.x).ToArray();
            foreach (var anchor in capsules)
            {
                int x = anchor.x, from = anchor.y, to = from;
                bool Empty(int column,int row) => Inside(column,row) && At(column,row)==null;
                while (Empty(x,to-1) && (!anchor.horizontal || Empty(x+1,to-1))) to--;
                if (to == from) continue;

                int otherX = x + (anchor.horizontal ? 1 : 0);
                int otherY = from + (anchor.horizontal ? 0 : 1);
                var member = At(otherX,otherY);
                if (member?.ownerId != anchor.id)
                    throw new InvalidOperationException($"Incomplete falling capsule {anchor.id} at ({x},{from}).");
                if (falling == null) falling = Start("gravity", .2f, "Fish capsules fall");
                Pieces.Remove(Key(x,from));
                Pieces.Remove(Key(otherX,otherY));
                anchor.y = to;
                member.y = otherY + to-from;
                Add(anchor);
                Add(member);
                dirty.Add(anchor.id);
                // Only the anchor renders. Its single route reserves both lanes.
                falling.motion.Add(new Motion { id=anchor.id, fromX=x,fromY=from,toX=x,toY=to });
            }
            if (falling == null) return false;
            Finish(falling,turn);
            return true;
        }

        void ValidateReservoirPiece(Piece piece)
        {
            bool isFish = piece.family == "riverfish";
            int maxHP = piece.family == "springreservoir" ? 4 : 2;
            if (!Level.UsesChapterFiveObstacles || !Goals.ContainsKey("riverfish") || (piece.ownerId == 0) != isFish ||
                piece.hp < 1 || piece.hp > maxHP || (piece.horizontal && piece.family != "fishcapsule" || piece.family == "fishcapsule" && !piece.horizontal && !Level.UsesChapterFiveReferenceRules) || piece.reverse ||
                piece.color != -1 || piece.power != -1)
                throw new InvalidOperationException("Invalid reservoir obstacle stage or orientation.");
        }

        void ValidateReservoirFootprints(Dictionary<int, int> counts)
        {
            foreach (var root in Pieces.Values)
            {
                if (!root.IsAnchor || root.family != "springreservoir" && root.family != "fishcapsule") continue;
                int width = root.family == "springreservoir" || root.horizontal ? 2 : 1;
                int height = root.family == "springreservoir" || !root.horizontal ? 2 : 1;
                if (!counts.TryGetValue(root.id, out int members) || members != width * height)
                    throw new InvalidOperationException("Incomplete reservoir footprint.");
                for (int dy = 0; dy < height; dy++)
                    for (int dx = 0; dx < width; dx++)
                        if (At(root.x + dx, root.y + dy)?.ownerId != root.id)
                            throw new InvalidOperationException("Reservoir footprint escaped its cells.");
            }
        }
    }
}
