using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    [Serializable] public sealed class DiamondKeyCell : Cell
    {
        public int caseX, caseY;
        public Cell[] cells;
    }

    public sealed partial class BoardModel
    {
        public const float DiamondKeyFlightSeconds = .32f;
        Dictionary<int, int> diamondKeyOwners;
        Dictionary<int, int[]> keyFootprints;
        HashSet<int> remainingDiamondKeys, concealedGuardians;
        internal IEnumerable<int> RemainingDiamondKeys => remainingDiamondKeys;
        int[] guardianReserve;
        internal IReadOnlyList<int> RemainingGuardiansByColumn => guardianReserve;

        void InitializeDiamondKeys()
        {
            var keys = Level.diamondKeys;
            if (!Level.UsesChapterSevenObstacles && !(keys?.Length > 0)) return;
            var cases = Level.obstacles.Concat(Level.AllReferenceVaults()
                .SelectMany(vault => vault.payload ?? Array.Empty<ObstacleCell>())).Where(p => p.family == "diamondcase").ToArray();
            if (cases.Length == 0 && !(keys?.Length > 0)) return;
            if (!Level.UsesChapterSevenObstacles || keys == null || !Goals.TryGetValue("diamondcase", out int goal) || cases.Length != goal)
                throw new ArgumentException("Rose Jewel Cases require a case goal and authored keys.");

            var dials = cases.ToDictionary(p => Key(p.x,p.y), p => p.hp);
            diamondKeyOwners = new Dictionary<int, int>();
            keyFootprints = new Dictionary<int, int[]>();
            var occupied = new HashSet<int>();
            foreach (var key in keys)
            {
                if (key == null || !Inside(key.x,key.y) || !Inside(key.caseX,key.caseY) ||
                    !dials.ContainsKey(Key(key.caseX,key.caseY)))
                    throw new ArgumentException("A Rain Key requires an authored case.");
                var cells = key.cells?.Length > 0 ? key.cells : new Cell[] { key };
                foreach (var part in cells)
                    if (part == null || !Inside(part.x,part.y) || !occupied.Add(Key(part.x,part.y)) ||
                        part.x >= key.caseX && part.x < key.caseX+3 && part.y >= key.caseY && part.y < key.caseY+3)
                        throw new ArgumentException("Rain Key footprints must occupy distinct cells outside their own case.");
                bool horizontal = cells.All(p => p.y == key.y);
                bool vertical = cells.All(p => p.x == key.x);
                int min = cells.Min(p => horizontal ? p.x : p.y), max = cells.Max(p => horizontal ? p.x : p.y);
                int end = horizontal ? key.x : key.y;
                if (!horizontal && !vertical || max-min+1 != cells.Length || end != min && end != max)
                    throw new ArgumentException("A Rain Key must form one straight strip ending at its connector.");
                int id = Key(key.x,key.y);
                diamondKeyOwners.Add(id, Key(key.caseX,key.caseY));
                keyFootprints.Add(id, cells.Select(p => Key(p.x,p.y)).ToArray());
            }
            foreach (var dial in dials)
                if (dial.Value != diamondKeyOwners.Values.Count(owner => owner == dial.Key))
                    throw new ArgumentException("Every dial point requires its own Rain Key.");
            remainingDiamondKeys = new HashSet<int>(diamondKeyOwners.Keys);
        }

        void InitializeConcealedGuardians()
        {
            var reserve = Level.guardianReserveByColumn;
            if (reserve?.Length > 0)
            {
                if (!Level.UsesChapterSevenObstacles || reserve.Length != Level.columns || !Goals.TryGetValue("crownlion",out int total) ||
                    reserve.Any(n => n < 0 || n > 999) || reserve.Sum() > total)
                    throw new ArgumentException("Invalid Guardian refill supply.");
                for (int x=0; x<reserve.Length; x++)
                    if (reserve[x] > 0 && !Spawns.Any(k => k%Level.columns == x))
                        throw new ArgumentException("Guardian column has no refill entrance.");
                guardianReserve = (int[])reserve.Clone();
            }
            if (!(Level.concealedGuardianCells?.Length > 0)) return;
            if (!Level.UsesChapterSevenObstacles || !Goals.ContainsKey("crownlion"))
                throw new ArgumentException("Concealed Guardians require a Guardian goal.");
            concealedGuardians = new HashSet<int>();
            foreach (var cell in Level.concealedGuardianCells)
            {
                if (cell == null || !Inside(cell.x,cell.y) || !IsGuardianCover(At(cell.x,cell.y)) ||
                    !concealedGuardians.Add(Key(cell.x,cell.y)))
                    throw new ArgumentException("A concealed Guardian needs a distinct covering cell.");
            }
        }

        bool IsGuardianCover(Piece piece) => piece?.family == "emerald" || piece?.family == "blossomreel" ||
            Level.UsesChapterEightObstacles && piece?.family == "diamondcase";

        void RevealConcealedGuardian(int key, BoardStep step, string activation)
        {
            if (concealedGuardians?.Contains(key) != true) return;
            var guardian = new Piece { family="crownlion", hp=2, x=key%Level.columns, y=key/Level.columns };
            Add(guardian);
            acceptedDamage.Add(activation + "/" + guardian.id);
            step.created.Add(guardian.Copy());
        }

        bool TryAddChapterSeven(ObstacleCell cell)
        {
            if (cell.family != "crownlion" && cell.family != "diamondcase") return false;
            bool isCase = cell.family == "diamondcase";
            if (!Level.UsesChapterSevenObstacles || !Goals.ContainsKey(cell.family) || cell.color != -1 || cell.hp < 1 ||
                cell.hp > (isCase ? 99 : 2) || cell.horizontal || cell.reverse)
                throw new ArgumentException("Invalid Chapter 7 obstacle opening.");
            var root = new Piece { family=cell.family, hp=cell.hp, x=cell.x, y=cell.y };
            Add(root);
            if (!isCase) return true;
            root.ownerId = root.id;
            for (int dy=0; dy<3; dy++)
                for (int dx=0; dx<3; dx++)
                    if (dx+dy != 0)
                        Add(new Piece { family=root.family, hp=root.hp, ownerId=root.id, x=root.x+dx, y=root.y+dy });
            return true;
        }

        void HitCrownedGuardian(Piece guardian, BoardStep step, float time, string activation)
        {
            int before = guardian.hp--;
            RecordChapterContact(guardian,step,time,activation,before,guardian.hp);
            if (guardian.hp > 0) return;
            var retired = guardian.Copy();
            retired.hp = before;
            Pieces.Remove(Key(guardian.x,guardian.y));
            step.removed.Add(new Removed { piece=retired, time=time, cause="obstacle" });
            CollectChapterGoal(guardian.family,guardian,step,time);
        }

        Cell[] DiamondKeySnapshot() => remainingDiamondKeys.OrderBy(k => k)
            .Select(k => new Cell(k%Level.columns,k/Level.columns)).ToArray();

        void RestoreDiamondKeys(Cell[] saved)
        {
            if (remainingDiamondKeys == null)
            {
                if (saved?.Length > 0) throw new InvalidOperationException("Unexpected Rain Key checkpoint.");
                return;
            }
            remainingDiamondKeys.Clear();
            foreach (var cell in saved ?? Array.Empty<Cell>())
                if (cell == null || !Inside(cell.x,cell.y) || !diamondKeyOwners.ContainsKey(Key(cell.x,cell.y)) ||
                    !remainingDiamondKeys.Add(Key(cell.x,cell.y)))
                    throw new InvalidOperationException("Invalid Rain Key checkpoint.");
        }

        void RestoreGuardianReserve(int[] saved)
        {
            if (guardianReserve == null ? saved?.Length > 0 : saved == null || saved.Length != guardianReserve.Length ||
                saved.Where((count,x) => count < 0 || count > Level.guardianReserveByColumn[x]).Any())
                throw new InvalidOperationException("Invalid Guardian refill checkpoint.");
            if (guardianReserve != null) guardianReserve = (int[])saved.Clone();
        }

        void ValidateChapterSevenPiece(Piece piece)
        {
            if (!Level.UsesChapterSevenObstacles || !Goals.ContainsKey(piece.family) || piece.color != -1 ||
                piece.power != -1 || piece.horizontal || piece.reverse ||
                (piece.family == "crownlion" ? piece.ownerId != 0 || piece.hp > 2 : piece.ownerId <= 0))
                throw new InvalidOperationException("Invalid Chapter 7 obstacle stage or owner.");
            if (piece.family != "diamondcase" || !piece.IsAnchor) return;
            for (int y=piece.y; y<piece.y+3; y++)
                for (int x=piece.x; x<piece.x+3; x++)
                    if (At(x,y)?.ownerId != piece.id)
                        throw new InvalidOperationException("Incomplete Rose Jewel Case footprint.");
            if (Pieces.Values.Count(p => p.ownerId == piece.id) != 9 || remainingDiamondKeys == null ||
                remainingDiamondKeys.Count(k => diamondKeyOwners[k] == Key(piece.x,piece.y)) != piece.hp)
                throw new InvalidOperationException("Rose Jewel Case dial differs from its remaining keys.");
        }

        void ValidateChapterSevenCounts(Dictionary<string,int> counts)
        {
            if (concealedGuardians != null || guardianReserve != null)
            {
                counts.TryGetValue("crownlion", out int visible);
                int hidden = concealedGuardians?.Count(k => Pieces.TryGetValue(k,out var p) && IsGuardianCover(p)) ?? 0;
                counts["crownlion"] = visible + hidden + (guardianReserve?.Sum() ?? 0);
            }
            if (remainingDiamondKeys == null) return;
            foreach (var owner in remainingDiamondKeys.Select(k => diamondKeyOwners[k]).Distinct())
                if (!Pieces.TryGetValue(owner,out var p) || p.family != "diamondcase" && p.family != "referencevault")
                    throw new InvalidOperationException("Rain Key has no remaining case.");
            // A colour door can still be hiding an untouched case. Its dial must
            // agree with the checkpoint before the payload is materialised.
            foreach (var vault in Level.AllReferenceVaults())
                if (At(vault.x,vault.y)?.family == "referencevault")
                    foreach (var item in vault.payload ?? Array.Empty<ObstacleCell>())
                        if (item.family == "diamondcase" &&
                            remainingDiamondKeys.Count(k => diamondKeyOwners[k] == Key(item.x,item.y)) != item.hp)
                            throw new InvalidOperationException("Concealed Rose Jewel Case has missing keys.");
        }

        bool KeyPartExposed(int cell)
        {
            return !UnderBlueprint(cell) && snow?.Contains(cell) != true && !petals.Contains(cell) && (!Level.soilMode || CoveredFloor.Contains(cell)) &&
                (!Pieces.TryGetValue(cell,out var p) || !ShieldsLowerLayer(p));
        }

        void ReleaseUncoveredKeys(BoardStep step)
        {
            // Opening one case can uncover part of another key. Resolve until
            // every completely exposed key has been delivered, before refill.
            while (true)
            {
                var exposed = remainingDiamondKeys.Where(key => Pieces.TryGetValue(diamondKeyOwners[key],out var root) &&
                        root.family == "diamondcase" && keyFootprints[key].All(KeyPartExposed))
                    .Select(key => (key,time:KeyRevealTime(keyFootprints[key],step)))
                    .OrderBy(item => item.time).ThenBy(item => item.key).ToArray();
                if (exposed.Length == 0) return;
                foreach (var item in exposed) CollectDiamondKey(item.key,step,item.time);
            }
        }

        float KeyRevealTime(int[] cells, BoardStep step)
        {
            float time = 0;
            foreach (int cell in cells)
            {
                int x = cell%Level.columns, y = cell/Level.columns;
                foreach (var floor in step.floorChanges)
                    if (floor.x == x && floor.y == y) time = Math.Max(time,floor.time);
                if (step.petalChanges != null)
                    foreach (var petal in step.petalChanges)
                        if (!petal.placed && petal.x == x && petal.y == y) time = Math.Max(time,petal.time);
                // Snow can cover a key beneath a gem or on an empty cell.
                // Its last impact must precede the flight even without a body hit.
                if (step.winterChanges != null)
                    foreach (var change in step.winterChanges)
                        if (change.kind == "snow" && change.x == x && change.y == y)
                            time = Math.Max(time,change.time);
                var cover = step.before.pieces.FirstOrDefault(p => p.x == x && p.y == y);
                if (!ShieldsLowerLayer(cover)) continue;
                int owner = cover.ownerId > 0 ? cover.ownerId : cover.id;
                foreach (var hit in step.damage)
                    if (hit.id == owner) time = Math.Max(time,hit.time);
                foreach (var removed in step.removed)
                    if (removed.piece.id == owner || removed.piece.id == cover.id) time = Math.Max(time,removed.time);
                foreach (var motion in step.motion)
                    if (motion.id == cover.id) time = Math.Max(time,motion.landing);
            }
            return time;
        }

        void CollectDiamondKey(int key,BoardStep step,float time)
        {
            var root = Pieces[diamondKeyOwners[key]];
            remainingDiamondKeys.Remove(key);
            string activation = "rain_key_" + key;
            step.damage.Add(new Damage { family="diamondkey", id=root.id, x=key%Level.columns, y=key/Level.columns,
                beforeHP=1, afterHP=0, time=time, activation=activation });
            time += DiamondKeyFlightSeconds;
            var members = Pieces.Values.Where(p => p.ownerId == root.id).ToArray();
            int before = root.hp;
            foreach (var member in members) member.hp--;
            RecordChapterContact(root,step,time,activation,before,root.hp);
            if (root.hp != 0) return;
            foreach (var member in members)
            {
                int position = Key(member.x,member.y);
                Pieces.Remove(position);
                RevealConcealedGuardian(position,step,activation);
            }
            var retired = root.Copy();
            retired.hp = before;
            step.removed.Add(new Removed { piece=retired, cause="obstacle", time=time });
            CollectChapterGoal(root.family,root,step,time);
        }
    }
}
