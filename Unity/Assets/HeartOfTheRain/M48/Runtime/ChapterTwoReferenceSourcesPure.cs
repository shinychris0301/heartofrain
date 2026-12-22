using System;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        // A bottle level may begin with a wholly dry board. Its authored floor
        // goal remains valid before the first bottle creates a source, and after
        // the last bottle has retired. The authored definition is the authority.
        bool ReferenceSourceFloorPending => Level.chapterTwoReferenceVersion == 1 &&
            Goals.ContainsKey("floor") && (Level.obstacles.Any(obstacle => obstacle.family == "syrupbottle") || Level.UsesChapterThreeObstacles && Level.referenceVault?.payload?.Any(p => p.family == "syrupbottle")==true);
        bool TimedSyrupFloor => Level.UsesTimedSyrupDischarge && Level.floorTransportVersion >= 3;

        bool HitReferenceSourceObstacle(Piece obstacle, BoardStep step, float time, string activation, bool direct)
        {
            bool bottle = obstacle.family == "syrupbottle";
            if (!bottle && obstacle.family != "camera") return false;
            if (!bottle && !direct) return true;
            if (!bottle && CameraBindingEnabled && !IsPowerContact(step,activation)) return true;

            var previous = step.damage.LastOrDefault(hit => hit.id == obstacle.id);
            if (previous != null) time = Math.Max(time, previous.time + .16f);
            int before = obstacle.hp;
            var members = Pieces.Values.Where(piece => piece.FootprintOwnerId == obstacle.id).ToArray();
            obstacle.hp--;
            foreach (var member in members) member.hp = obstacle.hp;
            step.damage.Add(new Damage
            {
                id = obstacle.id, x = obstacle.x, y = obstacle.y, family = obstacle.family,
                beforeHP = before, afterHP = obstacle.hp, time = time, activation = activation
            });
            step.duration = Math.Max(step.duration, time + .6f);
            if (obstacle.hp != 0) return true;

            // Hit() resolves footprint aliases and deduplicates activation/owner
            // contacts before this method. One two-cell bottle is one objective.
            if (!bottle && CameraBindingEnabled)
                foreach (var power in Pieces.Values.Where(piece => piece.CameraBindingOwnerId == obstacle.id).OrderBy(piece => piece.id))
                    ReleaseCameraPower(power, step, time, activation);
            foreach (var member in members) Pieces.Remove(Key(member.x, member.y));
            GoalDelta(obstacle.family, -1);
            var retired = obstacle.Copy();
            retired.hp = before;
            step.removed.Add(new Removed { piece = retired, time = time, cause = "obstacle" });
            step.collections.Add(new GoalCollection
            {
                family = obstacle.family, x = obstacle.x, y = obstacle.y,
                launch = time + .10f, arrival = time + .55f
            });

            if (bottle)
            {
                // A bottle hits its full active row or column. Its retired
                // footprint is the source for new floor coverage.
                var footprint = members.Select(member => Key(member.x, member.y));
                if (TimedSyrupFloor && IsPowerContact(step,activation))
                    SeedBottleFloor409(footprint, step, time + .10f);
                else
                    CoverFloor(footprint, step, time + .10f);
                string discharge = "bottle_axis/" + obstacle.id;
                var axis = Active.Where(key => obstacle.horizontal ? key / Level.columns == obstacle.y :
                    key % Level.columns == obstacle.x).OrderBy(key => Math.Abs(obstacle.horizontal ?
                    key % Level.columns - obstacle.x : key / Level.columns - obstacle.y)).ThenBy(key => key);
                foreach (int key in axis)
                {
                    int x = key % Level.columns, y = key / Level.columns;
                    float contactTime = time + .10f + Math.Abs(obstacle.horizontal ? x - obstacle.x : y - obstacle.y) * .025f;
                    step.obstacleContacts.Add(new Contact { x = x, y = y, time = contactTime, activation = discharge });
                    Hit(At(x, y), step, contactTime, discharge, true, -1);
                }
            }
            return true;
        }
    }
}
