using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    [Serializable] public sealed class BlueprintDefinition : Cell
    {
        public int width, height;
        public Cell[] pins, cells;
        public bool Contains(int column,int row)
        {
            if (column<x || column>=x+width || row<y || row>=y+height) return false;
            if (!(cells?.Length>0)) return true;
            foreach (var c in cells)
                if (c!=null && c.x==column && c.y==row) return true;
            return false;
        }
        public bool OnEdge(Cell p,string edge) => edge switch {
            "left" => !Contains(p.x-1,p.y), "right" => !Contains(p.x+1,p.y),
            "bottom" => !Contains(p.x,p.y-1), "top" => !Contains(p.x,p.y+1),
            _ => false
        };
        public string pinEdge;
        public string[] pinEdges;
    }

    [Serializable] public sealed class BlueprintPin : Cell
    {
        public int sheet, index;
        internal BlueprintPin Copy() => (BlueprintPin)MemberwiseClone();
    }

    [Serializable] public sealed class WinterChange : Cell
    {
        public string kind;
        public int sheet = -1, index = -1;
        public float time;

        public WinterChange AtTime(float value)
        {
            var copy = (WinterChange)MemberwiseClone();
            copy.time = value;
            return copy;
        }
    }

    public sealed partial class BoardModel
    {
        // Flat Snow is ground. A raised Snowman is an additional solid body.
        // Blueprint pins belong to the whole sheet, including stacked pins at one cell.
        HashSet<int> snow;
        Dictionary<int,int> coveredSheets;
        List<BlueprintPin>[] sheetPins;
        HashSet<int> revealedGems;
        HashSet<int> lockerInlets;

        // A temporary inlet supplies the pocket below a Locker. Once the bank
        // opens, the upper column must feed the pocket and carry Lanterns through.
        HashSet<int> sculptureInlets;

        bool ReferenceInlet(int x,int y)
        {
            int key = Key(x,y);
            if (!Spawns.Contains(key)) return false;
            if (sculptureInlets?.Contains(key) == true) return At(x,y+1)?.family=="sculpture";
            return lockerInlets?.Contains(key) != true || GoalPending("lockergem");
        }

        internal string WinterFingerprint()
        {
            string fields = snow == null ? "" : string.Join(",",snow.OrderBy(k=>k));
            string pins = sheetPins == null ? "" : string.Join(",",sheetPins.SelectMany(list=>list)
                .Select(p=>p.sheet+"."+p.index));
            return "|snow:"+fields+"|pins:"+pins;
        }

        internal bool UnderBlueprint(Piece piece) =>
            coveredSheets != null && piece != null && UnderBlueprint(Key(piece.x,piece.y));
        bool UnderBlueprint(int key) => coveredSheets?.ContainsKey(key) == true;

        void InitializeWinterObstacles()
        {
            var fields = Level.snowCells;
            var men = Level.snowmanCells;
            var sheets = Level.blueprints;
            if (!Level.UsesChapterNineObstacles)
            {
                if (fields?.Length > 0 || men?.Length > 0 || sheets?.Length > 0 || Goals.ContainsKey("snow"))
                    throw new ArgumentException("Winter obstacles require Chapter 9.");
                return;
            }

            foreach (var locker in Level.obstacles.Where(o=>o.family=="locker" && o.y>0))
            {
                int below = Key(locker.x,locker.y-1);
                if (Spawns.Contains(below)) (lockerInlets ??= new HashSet<int>()).Add(below);
            }

            // A sculpture above a flower bed cuts off the upper entrance.
            // Rejoin that column as soon as the sculpture is removed.
            if (Level.IsChapterTen)
                foreach (var piece in Level.obstacles.Where(o=>o.family=="sculpture" && o.y>0))
                {
                    int below = Key(piece.x,piece.y-1);
                    if (Spawns.Contains(below)) (sculptureInlets ??= new HashSet<int>()).Add(below);
                }

            bool hasSnow = fields?.Length > 0;
            if (hasSnow != Goals.TryGetValue("snow",out int total) || hasSnow && total != fields.Length ||
                !hasSnow && men?.Length > 0 || Goals.ContainsKey("blueprint"))
                throw new ArgumentException("Snow needs one target per cell. Blueprint pins have no separate target.");
            if (hasSnow)
            {
                snow = new HashSet<int>();
                foreach (var cell in fields)
                    if (cell == null || !Inside(cell.x,cell.y) || !snow.Add(Key(cell.x,cell.y)))
                        throw new ArgumentException("Snow requires distinct active cells.");
                foreach (var cell in men ?? Array.Empty<Cell>())
                {
                    if (cell == null || !Inside(cell.x,cell.y) || !snow.Contains(Key(cell.x,cell.y)) || At(cell.x,cell.y) != null)
                        throw new ArgumentException("A Snowman requires a free Snow cell.");
                    Add(new Piece { family="snow", hp=2, x=cell.x, y=cell.y });
                }
            }

            if (!(sheets?.Length > 0)) return;
            coveredSheets = new Dictionary<int,int>();
            sheetPins = new List<BlueprintPin>[sheets.Length];
            for (int i=0; i<sheets.Length; i++)
            {
                var sheet = sheets[i];
                if (sheet == null || sheet.width < 1 || sheet.height < 1 ||
                    sheet.width > Level.columns || sheet.height > Level.rows || sheet.x < 0 || sheet.y < 0 ||
                    sheet.x+sheet.width>Level.columns || sheet.y+sheet.height>Level.rows ||
                    sheet.cells?.Length>0 && (!Level.IsChapterTen ||
                        sheet.cells.Any(c=>c==null || !Inside(c.x,c.y) || !sheet.Contains(c.x,c.y)) ||
                        sheet.cells.Select(c=>Key(c.x,c.y)).Distinct().Count()!=sheet.cells.Length) ||
                    !(sheet.pins?.Length > 0) || sheet.pinEdge == "mixed" && sheet.pinEdges?.Length != sheet.pins.Length)
                    throw new ArgumentException("Invalid Blueprint rectangle or pins.");
                for (int y=sheet.y; y<sheet.y+sheet.height; y++)
                for (int x=sheet.x; x<sheet.x+sheet.width; x++)
                {
                    if (!sheet.Contains(x,y)) continue;
                    int key = Key(x,y);
                    if (!Inside(x,y) || UnderBlueprint(key)) throw new ArgumentException("Blueprints require disjoint active rectangles.");
                    coveredSheets.Add(key,i);
                    // Covered gems cannot participate in gravity, starting powers,
                    // colour collection, automatic matches or shuffle until unrolled.
                    var body = At(x,y);
                    if (body == null) Add(new Piece { family="blueprint", hp=1, x=x, y=y });
                    else if (body.family == "gem") { body.family="blueprint"; body.hp=1; }
                    else if (body.family == "power" || body.IsMatchPiece)
                        throw new ArgumentException("Unsupported active tile beneath Blueprint.");
                }
                var pins = sheetPins[i] = new List<BlueprintPin>();
                for (int j=0; j<sheet.pins.Length; j++)
                {
                    var p = sheet.pins[j];
                    string edge = sheet.pinEdge == "mixed" ? sheet.pinEdges[j] : sheet.pinEdge;
                    if (p == null || !Inside(p.x,p.y) || !coveredSheets.TryGetValue(Key(p.x,p.y),out int owner) ||
                        owner != i || !sheet.OnEdge(p,edge))
                        throw new ArgumentException("Blueprint pin outside its authored edge.");
                    pins.Add(new BlueprintPin { sheet=i, index=j, x=p.x, y=p.y });
                }
            }
        }

        static void WinterEvent(BoardStep step,string kind,Cell at,float time,int sheet=-1,int index=-1)
        {
            (step.winterChanges ??= new List<WinterChange>()).Add(new WinterChange {
                kind=kind, x=at.x, y=at.y, time=time, sheet=sheet, index=index });
            step.duration = Math.Max(step.duration,time+(kind == "unroll" ? .40f : .22f));
        }

        internal bool CanClearSnow(int x,int y) => snow != null && Inside(x,y) && snow.Contains(Key(x,y)) &&
            !UnderBlueprint(Key(x,y)) && !ShieldsLowerLayer(At(x,y));

        void ClearSnow(int x,int y,BoardStep step,float time,string activation)
        {
            if (!CanClearSnow(x,y) || CoverAtStart(step,activation,Key(x,y)) != 0) return;
            snow.Remove(Key(x,y));
            WinterEvent(step,"snow",new Cell(x,y),time);
            GoalDelta("snow",-1);
            step.collections.Add(new GoalCollection { family="snow", x=x, y=y, launch=time+.08f, arrival=time+.56f });
        }

        void HitSnowman(Piece p,BoardStep step,float time,string activation)
        {
            Pieces.Remove(Key(p.x,p.y));
            RecordChapterContact(p,step,time,activation,2,1);
            step.removed.Add(new Removed { piece=p.Copy(), time=time, cause="obstacle" });
            WinterEvent(step,"snowman",p,time);
        }

        void GrowSnowmen(TurnResult result)
        {
            if (snow.Count == 0) return;
            bool Free(int key) => !UnderBlueprint(key) && (!Pieces.TryGetValue(key,out var p) || p.family=="gem");
            var free = new HashSet<int>(snow.Where(Free));
            if (free.Count == 0) return;

            // Resolve one wave against the settled board. New Snowmen are never
            // sources for another wave in the same move. Powers keep their place.
            var sites = new List<int>();
            foreach (var source in Pieces.Values.Where(p => p.family=="snow" && !UnderBlueprint(p)).OrderBy(p=>p.id))
            {
                var choices = D.Where(d=>Inside(source.x+d.x,source.y+d.y))
                    .Select(d=>Key(source.x+d.x,source.y+d.y)).Where(free.Contains).ToArray();
                if (choices.Length == 0) continue;
                int key = choices[Rand(choices.Length)];
                sites.Add(key);
                free.Remove(key);
            }
            if (sites.Count == 0)
            {
                // A separated patch can start a new group. A lone Snowman hit
                // this turn must leave a window to clear its exposed Snow.
                var old = result.steps[0].before;
                var blocked = new HashSet<int>(old.pieces.Where(ShieldsLowerLayer).Select(p => Key(p.x,p.y)));
                var open = free.Where(key=>!blocked.Contains(key)).OrderBy(k=>k).ToArray();
                if (open.Length == 0) return;
                sites.Add(open[Rand(open.Length)]);
            }

            var step = Start("grow",.36f,"Snowmen appear");
            foreach (int key in sites)
            {
                if (Pieces.TryGetValue(key,out var gem))
                {
                    Pieces.Remove(key);
                    step.removed.Add(new Removed { piece=gem.Copy(), cause="growth" });
                }
                var body = new Piece { family="snow", hp=2, x=key%Level.columns, y=key/Level.columns };
                Add(body);
                step.created.Add(body.Copy());
                WinterEvent(step,"grow",body,0);
            }
            Finish(step,result);
        }

        internal int PinsAt(Piece piece)
        {
            if (coveredSheets == null || !coveredSheets.TryGetValue(Key(piece.x,piece.y),out int sheet)) return -1;
            int count = 0;
            foreach (var pin in sheetPins[sheet]) if (pin.x == piece.x && pin.y == piece.y) count++;
            return count;
        }

        void HitBlueprint(Piece piece,BoardStep step,float time,string activation,bool direct)
        {
            int sheet = coveredSheets[Key(piece.x,piece.y)];
            var pins = sheetPins[sheet];
            if (pins.Count == 0) return;

            // A Seeker and its payload share a child activation. Each contacted
            // stack loses one pin, even if the arriving Rocket also crosses it.
            // Do not redirect a hit on bare paper to a different stack.
            if (direct && LivePowerPlan.IsSeeker(step.powerPlan?.kind ?? -1) &&
                !activation.StartsWith(StormStrike,StringComparison.Ordinal))
            {
                var fastener = pins.FirstOrDefault(p => p.x == piece.x && p.y == piece.y);
                if (fastener == null || !acceptedDamage.Add(activation+"/sheet/"+sheet+"/"+Key(piece.x,piece.y))) return;
                pins.Remove(fastener);
                WinterEvent(step,"pin",fastener,time,sheet,fastener.index);
                return;
            }

            // One line passing through an entire sheet is one strike. Parallel
            // Rocket lanes, distinct adjacent tiles and separate projectile
            // arrivals can each remove a pin. Count contacts before owner lookup.
            int contact = Key(piece.x,piece.y);
            if (direct)
            {
                var plan = step.powerPlan;
                // A straight Rocket can only dislodge a pin it reaches. Skip bare
                // paper before claiming this activation's one hit on the sheet.
                if ((plan?.kind == 4 || plan?.kind == 5) && step.booster == null &&
                    !activation.StartsWith(StormStrike,StringComparison.Ordinal) &&
                    !pins.Any(p=>p.x == piece.x && p.y == piece.y)) return;
                if (plan?.kind == 2 || plan?.kind == 6)
                {
                    int radius = plan.kind == 2 ? 1 : 0;
                    contact = Math.Abs(piece.x-plan.originX) <= radius ? piece.x : Level.columns+piece.y;
                }
                else if (step.booster != null || plan?.kind == 4 || plan?.kind == 5 || plan?.kind == 8 ||
                    activation.StartsWith(StormStrike,StringComparison.Ordinal))
                    contact = 0;
            }
            if (!acceptedDamage.Add(activation+"/sheet/"+sheet+"/"+contact)) return;
            var pin = pins.OrderBy(p=>Math.Abs(piece.x-p.x)+Math.Abs(piece.y-p.y)).ThenBy(p=>p.index).First();
            pins.Remove(pin);
            WinterEvent(step,"pin",pin,time,sheet,pin.index);
        }

        void UnrollBlueprints(BoardStep step)
        {
            if (step.winterChanges == null) return;
            // Keep the entire footprint covered until the end of the contact
            // wave. Its final pin cannot also damage the contents underneath.
            for (int i=0; i<sheetPins.Length; i++)
            {
                if (sheetPins[i].Count != 0) continue;
                var sheet = Level.blueprints[i];
                var first = sheet.cells?.Length>0 ? sheet.cells[0] : sheet;
                if (!UnderBlueprint(Key(first.x,first.y))) continue;
                float start = step.winterChanges.Where(c=>c.kind=="pin" && c.sheet==i).Max(c=>c.time)+.08f;
                WinterEvent(step,"unroll",sheet,start,i);
                for (int y=sheet.y; y<sheet.y+sheet.height; y++)
                for (int x=sheet.x; x<sheet.x+sheet.width; x++)
                {
                    if (!sheet.Contains(x,y)) continue;
                    int key = Key(x,y);
                    coveredSheets.Remove(key);
                    var piece = At(x,y);
                    if (piece?.family != "blueprint") continue;
                    if (piece.color < 0) Pieces.Remove(key);
                    else
                    {
                        piece.family="gem";
                        piece.hp=0;
                        (revealedGems ??= new HashSet<int>()).Add(piece.id);
                    }
                }
            }
        }

        void CaptureWinter(BoardSnapshot snapshot)
        {
            if (snow != null)
            {
                snapshot.snowCells = snow.OrderBy(k=>k).Select(k=>new Cell(k%Level.columns,k/Level.columns)).ToArray();
                snapshot.snowmanCells = snapshot.snowCells.Where(c=>At(c.x,c.y)?.family=="snow")
                    .Select(c=>new Cell(c.x,c.y)).ToArray();
            }
            if (sheetPins != null)
                snapshot.blueprintPins = sheetPins.SelectMany(list=>list).Select(p=>p.Copy()).ToArray();
        }

        void RestoreWinter(BoardSnapshot snapshot)
        {
            var cells = snapshot.snowCells ?? Array.Empty<Cell>();
            var men = snapshot.snowmanCells ?? Array.Empty<Cell>();
            var pins = snapshot.blueprintPins ?? Array.Empty<BlueprintPin>();
            if (!Level.UsesChapterNineObstacles && (cells.Length != 0 || men.Length != 0 || pins.Length != 0))
                throw new InvalidOperationException("Unexpected winter checkpoint.");
            if (!Level.UsesChapterNineObstacles) return;
            var remaining = new HashSet<int>();
            foreach (var cell in cells)
                if (cell == null || !Inside(cell.x,cell.y) || snow?.Contains(Key(cell.x,cell.y)) != true ||
                    !remaining.Add(Key(cell.x,cell.y)))
                    throw new InvalidOperationException("Invalid checkpoint Snow.");
            if (snow != null) snow = remaining;
            var raised = new HashSet<int>();
            foreach (var cell in men)
                if (cell == null || !Inside(cell.x,cell.y) || !remaining.Contains(Key(cell.x,cell.y)) ||
                    !raised.Add(Key(cell.x,cell.y)))
                    throw new InvalidOperationException("Invalid checkpoint Snowman.");
            foreach (var p in snapshot.pieces)
                if (p?.family=="snow" && !raised.Remove(Key(p.x,p.y)))
                    throw new InvalidOperationException("Unregistered Snowman body.");
            if (raised.Count != 0) throw new InvalidOperationException("Missing Snowman body.");

            var retained = new HashSet<(int sheet,int index)>();
            foreach (var pin in pins)
            {
                if (pin == null || sheetPins == null || pin.sheet < 0 || pin.sheet >= sheetPins.Length ||
                    pin.index < 0 || pin.index >= sheetPins[pin.sheet].Count || !retained.Add((pin.sheet,pin.index)))
                    throw new InvalidOperationException("Invalid Blueprint pin identity.");
                var original = sheetPins[pin.sheet][pin.index];
                if (pin.x != original.x || pin.y != original.y) throw new InvalidOperationException("Moved Blueprint pin.");
            }
            if (sheetPins == null) return;
            foreach (var list in sheetPins) list.RemoveAll(pin=>!retained.Contains((pin.sheet,pin.index)));
            foreach (int key in coveredSheets.Keys.Where(key=>sheetPins[coveredSheets[key]].Count==0).ToArray())
                coveredSheets.Remove(key);
        }

        void ValidateWinter(Dictionary<string,int> counts)
        {
            if (Goals.ContainsKey("snow") != (snow != null)) throw new InvalidOperationException("Lost Snow target.");
            if (snow != null) counts["snow"] = snow.Count;
            foreach (var p in Pieces.Values)
            {
                if (p.family=="snow" && (snow?.Contains(Key(p.x,p.y)) != true || p.ownerId != 0 || p.hp != 2 ||
                    p.color != -1 || p.power != -1))
                    throw new InvalidOperationException("Invalid Snowman.");
                if (p.family=="blueprint" && (!UnderBlueprint(p) || p.ownerId != 0 || p.hp != 1 || p.power != -1 ||
                    p.color != -1 && !RegularTiles402.Contains(p.color)))
                    throw new InvalidOperationException("Invalid Blueprint cover.");
            }
            if (coveredSheets != null)
                foreach (int key in coveredSheets.Keys)
                    if (!Pieces.TryGetValue(key,out var p) || p.IsMatchPiece || p.family=="power")
                        throw new InvalidOperationException("Exposed cell under a pinned Blueprint.");
        }
    }
}
