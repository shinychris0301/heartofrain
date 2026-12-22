using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;

// Stress the live board rules without a Unity player. No frames are rendered here.
var root = args[0];
var output = args[1];
var options = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
var shuffle = typeof(BoardModel).GetMethod("Shuffle", BindingFlags.NonPublic | BindingFlags.Instance)
    ?? throw new MissingMethodException("BoardModel.Shuffle");
const int Attempts = 27;
var rows = new List<string> {
    "Level,Opening tools accepted,Opening tools refused,Covered board trials,Stress actions,Power pairs,Winter events,Mid-run restores"
};
var definitions = new Dictionary<int,string>();
for (int n=401; n<=450; n++)
{
    string source = Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C09_L{n}.json");
    definitions[n] = Hash(source);
    var level = JsonSerializer.Deserialize<LevelData>(File.ReadAllText(source),options);
    int accepted=0, refused=0, coverTrials=0, actions=0, pairs=0, events=0, restores=0;
    var seeds = level.retryOpeningSeeds.Prepend(level.tileSeed).ToArray();
    void Check(bool ok,string detail)
    {
        if (!ok) throw new InvalidDataException($"L{n} {detail}");
    }
    BoardModel Restore(BoardModel b) => BoardModel.FromCheckpoint(level,b.Checkpoint());
    bool Covered(BoardSnapshot s,Piece p) => s.blueprintPins?.Any(pin => {
        var sheet = level.blueprints[pin.sheet];
        return p.x>=sheet.x && p.x<sheet.x+sheet.width && p.y>=sheet.y && p.y<sheet.y+sheet.height;
    }) == true;
    string Content(Piece p) => p==null ? "empty" : $"{p.id}/{p.family}/{p.x}/{p.y}/{p.color}/{p.hp}/{p.power}";
    string Hidden(BoardModel board)
    {
        var snapshot = board.Snapshot();
        var hidden = snapshot.pieces.Where(p => Covered(snapshot,p)).OrderBy(p=>p.id).ToArray();
        Check(hidden.Length>0 && !hidden.Any(p=>p.Swappable || board.CanActivatePower(p) || board.SwapEndpoint(p)),
            "A covered piece is playable.");
        return string.Join(";",hidden.Select(Content));
    }
    void Inspect(BoardModel board,TurnResult turn)
    {
        foreach (var step in turn.steps)
        {
            var changes = step.winterChanges;
            int snow = changes?.Count(c=>c.kind=="snow") ?? 0;
            int pins = changes?.Count(c=>c.kind=="pin") ?? 0;
            events += changes?.Count ?? 0;
            Check((step.before.snowCells?.Length??0)-(step.after.snowCells?.Length??0)==snow &&
                step.collections.Count(c=>c.family=="snow")==snow, "Snow contacts and collections disagree.");
            Check((step.before.blueprintPins?.Length??0)-(step.after.blueprintPins?.Length??0)==pins,
                "Pin event mismatch.");
            if (step.before.blueprintPins?.Length>0)
                foreach (var p in step.before.pieces.Where(p=>Covered(step.before,p)&&Covered(step.after,p)))
                    Check(Content(p)==Content(step.after.pieces.FirstOrDefault(q=>q.id==p.id)), "Sealed piece changed.");
            foreach (var key in step.damage.Where(d=>d.family=="diamondkey"))
            {
                var cells = level.diamondKeys.Single(q=>q.x==key.x && q.y==key.y).cells;
                Check(changes?.Any(c=>c.kind=="snow" && c.time>key.time &&
                    cells.Any(q=>q.x==c.x && q.y==c.y))!=true, "Rain Key left before the Snow cleared.");
            }
        }
        Check(board.Status!="No legal moves" && board.Status!="Resolution limit",board.Status);
        board.Validate();
    }

    var opening = new BoardModel(level);
    // Each opening action has its own inventory and untouched board.
    foreach (var tool in Enum.GetValues<BoosterKind>())
    {
        var targets = level.activeCells.DistinctBy(c=>tool switch {
            BoosterKind.Hammer => c.x+c.y*level.columns, BoosterKind.Axe => c.x, BoosterKind.Ram => c.y, _ => 0 });
        foreach (var c in targets)
        {
            var b = Restore(opening);
            var inventory = new BoosterInventory();
            var turn = b.UseBooster(tool,c.x,c.y,inventory);
            Check(b.Moves==opening.Moves && b.Turn==opening.Turn && inventory.Count(tool)==(turn.accepted?2:3),
                "Tool charged the wrong move or item count.");
            if (!turn.accepted) { refused++; continue; }
            accepted++;
            Check(!turn.steps.Any(s=>s.winterChanges?.Any(e=>e.kind=="grow")==true), "Snowman grew on a tool action.");
            Inspect(b,turn);
            Restore(b);
        }
    }
    if (level.blueprints?.Length>0)
        foreach (int seed in seeds)
        foreach (var grant in new[] { Array.Empty<int>(),new[]{4},new[]{21},new[]{7},new[]{16},new[]{4,21,7,16} })
        {
            var b = new BoardModel(level,(uint)seed);
            string start = Hidden(b);
            Check(b.TryPlaceStartingPowers(grant,out var issue) && Hidden(b)==start, "Starting power placement " + issue);
            Check(b.UseBooster(BoosterKind.Atlas,0,0,new BoosterInventory()).accepted && Hidden(b)==start,
                "Atlas altered a Blueprint.");
            shuffle.Invoke(b,new object[] { new TurnResult() });
            Check(Hidden(b)==start && Hidden(Restore(b))==start, "Shuffle or restore altered a Blueprint.");
            coverTrials++;
        }

    // Exercise branches and interruptions. These attempts measure integrity, not difficulty.
    for (int k=0; k<Attempts; k++)
    {
        var b = new BoardModel(level,(uint)seeds[k%seeds.Length]);
        var random = new Random(n*100000+k);
        var inventory = new BoosterInventory();
        if (k%3!=0)
        {
            var grant = new[] {4,21,7,16}.Where(_=>random.Next(2)==0).ToArray();
            Check(b.TryPlaceStartingPowers(grant,out var issue),issue);
        }
        int count=0;
        while (b.Status=="Playing")
        {
            Check(++count<=64,"Unsettled stress attempt "+k);
            var swaps = b.LegalSwaps().ToArray();
            var powers = b.Pieces.Values.Where(b.CanActivatePower).ToArray();
            var combos = swaps.Where(pair=>pair.All(c=>b.At(c.x,c.y).family=="power")).ToArray();
            TurnResult turn;
            if (random.Next(7)==0)
            {
                var cell = level.activeCells[random.Next(level.activeCells.Length)];
                turn = b.UseBooster((BoosterKind)random.Next(4),cell.x,cell.y,inventory);
                if (!turn.accepted) continue;
            }
            else if (combos.Length==0 && powers.Length>0 && (swaps.Length==0 || random.Next(3)==0))
            {
                var p = powers[random.Next(powers.Length)];
                turn = b.Tap(p.x,p.y);
            }
            else
            {
                Check(swaps.Length>0,"No move in active state.");
                var pool = combos.Length>0 && random.Next(5)>0 ? combos : swaps;
                var pair = pool[random.Next(pool.Length)];
                if (random.Next(2)==1) Array.Reverse(pair);
                if (pair.All(c=>b.At(c.x,c.y).family=="power")) pairs++;
                turn = b.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
            }
            Check(turn.accepted,turn.reason);
            actions++;
            Inspect(b,turn);
            if (random.Next(5)==0) { b=Restore(b); restores++; }
        }
        Check(b.Status=="Won" || b.Status=="Out of moves","Unexpected end "+b.Status);
    }
    rows.Add($"{n},{accepted},{refused},{coverTrials},{actions},{pairs},{events},{restores}");
    Console.WriteLine(rows.Last());
}
var csv = Path.Combine(output,"ObstacleContacts.csv");
File.WriteAllLines(csv,rows);
File.WriteAllText(Path.Combine(output,"ObstacleChecks.json"),JsonSerializer.Serialize(new {
    host="Managed .NET board tests", runtime=Environment.Version.ToString(), levels=definitions.Count,
    attemptsPerLevel=Attempts, resultsSha256=Hash(csv), assemblySha256=Hash(Path.Combine(output,"Assembly-CSharp.dll")),
    probeSha256=Hash(Path.Combine(output,"ObstacleContacts.cs")), levelSha256=definitions
},options)+Environment.NewLine);
