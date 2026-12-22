using System;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        const int StormBellStages = 5;
        const string StormStrike = "stormbell_strike/";

        static bool IsPowerContact(BoardStep step, string activation) =>
            step.kind == "power" || activation.StartsWith(StormStrike, StringComparison.Ordinal);

        bool TryAddStormBell(ObstacleCell cell)
        {
            if (cell.family != "stormbell") return false;
            if (!Level.UsesChapterEightObstacles || cell.hp != StormBellStages || !Goals.ContainsKey(cell.family) ||
                cell.color != -1 || cell.horizontal || cell.reverse)
                throw new ArgumentException("A Storm Bell requires a closed two-by-two cabinet and its goal.");
            var root = new Piece { family=cell.family, hp=cell.hp, x=cell.x, y=cell.y };
            Add(root);
            root.ownerId = root.id;
            for (int dy=0; dy<2; dy++)
                for (int dx=0; dx<2; dx++)
                    if (dx+dy != 0)
                        Add(new Piece { family=root.family, hp=root.hp, x=root.x+dx, y=root.y+dy, ownerId=root.id });
            return true;
        }

        void ValidateStormBell(Piece piece)
        {
            if (!Level.UsesChapterEightObstacles || !Goals.ContainsKey(piece.family) || piece.ownerId <= 0 ||
                piece.hp < 1 || piece.hp > StormBellStages || piece.color != -1 || piece.power != -1 ||
                piece.horizontal || piece.reverse)
                throw new InvalidOperationException("Invalid Storm Bell charge or owner.");
            if (!piece.IsAnchor) return;
            if (Pieces.Values.Count(p => p.ownerId == piece.id) != 4 ||
                At(piece.x+1,piece.y)?.ownerId != piece.id || At(piece.x,piece.y+1)?.ownerId != piece.id ||
                At(piece.x+1,piece.y+1)?.ownerId != piece.id)
                throw new InvalidOperationException("Incomplete Storm Bell footprint.");
        }

        void HitStormBell(Piece root, BoardStep step, float time, string activation)
        {
            int before = root.hp;
            var members = Pieces.Values.Where(p => p.ownerId == root.id).ToArray();
            foreach (var member in members) member.hp--;
            RecordChapterContact(root,step,time,activation,before,root.hp);
            if (root.hp > 0) return;
            foreach (var member in members) Pieces.Remove(Key(member.x,member.y));
            var released = root.Copy();
            released.hp = before;
            step.removed.Add(new Removed { piece=released, time=time, cause="obstacle" });
            GoalDelta(root.family,-1);
        }

        void DischargeStormBells(BoardStep step)
        {
            // A broad attack may open several cabinets. Finish its direct contacts
            // first; the flying bells can then hit and release another charged bell.
            for (int i=0; i<step.removed.Count; i++)
            {
                var released = step.removed[i];
                if (released.piece.family != "stormbell") continue;
                var source = released.piece;
                var target = StormBellTarget(source);
                var flight = Emit(step,ChapterPayload.StormBellStrike,source,target,0,released.time,.10f);
                var activation = StormStrike + source.id;
                BeginLayerContact(step,activation);
                bool carries = !Level.soilMode && Goals.ContainsKey("floor") &&
                    (FloorTime409(Key(source.x,source.y)) <= step.triggerTime+released.time ||
                     FloorTime409(Key(target.x,target.y)) <= step.triggerTime+flight.arrival);
                StrikeStormCell(target.x,target.y,flight.arrival,step,activation,ref carries);
                // Visit the four rays in arrival order so chained powers are
                // queued at the same contacts that start them in playback.
                var rayCarries = D.Select(_ => carries).ToArray();
                for (int n=1; n<Math.Max(Level.columns,Level.rows); n++)
                {
                    for (int ray=0; ray<D.Length; ray++)
                    {
                        var dir = D[ray];
                        int x=target.x+n*dir.x, y=target.y+n*dir.y;
                        if (Inside(x,y)) StrikeStormCell(x,y,flight.arrival+n*.032f,step,activation,ref rayCarries[ray]);
                    }
                }
                step.collections.Add(new GoalCollection { family=source.family, x=target.x, y=target.y,
                    launch=flight.arrival+.26f, arrival=flight.arrival+.87f });
                step.duration = Math.Max(step.duration,flight.arrival+.50f);
            }
        }

        Piece StormBellTarget(Piece source)
        {
            // The observed strike lands on a distant objective. Reuse the board's
            // targetability rules and use the attempt RNG for equal-priority cells.
            var live = new LiveBoardInput(this,source,null,protectedSwapBirths);
            var choices = Pieces.Values.OrderBy(p => p.id)
                .Where(p => p.x < source.x || p.x > source.x+1 || p.y < source.y || p.y > source.y+1)
                .GroupBy(p => live.StormBellTargetPriority(p.x,p.y))
                .Where(group => group.Key > 0)
                .OrderByDescending(group => group.Key).FirstOrDefault()?.ToArray();
            return choices?.Length > 0 ? choices[Rand(choices.Length)] : source;
        }

        void StrikeStormCell(int x, int y, float time, BoardStep step, string activation, ref bool carries)
        {
            int key = Key(x,y);
            step.obstacleContacts.Add(new Contact { x=x, y=y, time=time, activation=activation });
            ClearSurfaceLayers(x,y,step,time,activation);
            Hit(At(x,y),step,time,activation,true,-1,false);
            RaiseSpikeTrap(x,y,step,time,activation);
            if (CanClearSoilWithPower) CoverFloor(new[]{key},step,time,activation);
            else if (!Level.soilMode && Goals.ContainsKey("floor"))
            {
                carries |= FloorTime409(key) <= step.triggerTime+time;
                if (carries) SeedBottleFloor409(new[]{key},step,time);
            }
        }
    }
}
