using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

var root = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
Directory.CreateDirectory(output);
var options = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
var summaries = new List<object>();
var missing = new List<int>();
using var previous = ZipFile.OpenRead(Path.Combine(root,"Verification/Campaign/PlayerReview301_400/DifficultyTrials.zip"));
for (int chapter = 7; chapter <= 8; chapter++)
{
    using var routes = ZipFile.OpenRead(Path.Combine(root,$"Verification/Campaign/Chapter{chapter}/WinningReplays.zip"));
    foreach (int number in Enumerable.Range(1 + 50 * (chapter - 1), 50))
    {
        string file = Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{chapter:00}_L{number}.json");
        var level = JsonSerializer.Deserialize<LevelData>(File.ReadAllText(file),options);
        var results = new List<Witness>();
        foreach (var entry in routes.Entries.Where(e => e.Name == $"Level{number}.json" || e.Name.StartsWith($"Level{number}-")))
            results.Add(Check(level, ReadReplay(entry), $"Chapter{chapter}/WinningReplays.zip/{entry.Name}"));
        foreach (var entry in previous.Entries.Where(e => e.FullName.EndsWith($"/Replays/Level{number}.json")))
            results.Add(Check(level, ReadReplay(entry), $"DifficultyTrials.zip/{entry.FullName}"));
        var eligible = results.Where(w => w.comboCount > 0 && w.firstVisitGuideSatisfied != false);
        var winner = eligible.OrderByDescending(w => w.combos.Select(c=>c.kind).Distinct().Count())
            .ThenByDescending(w => w.comboCount).ThenBy(w => w.actions.Length).FirstOrDefault();
        if (winner == null)
            missing.Add(number);
        else
        {
            winner.definitionSHA256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
            string path = Path.Combine(output,$"L{number}.json");
            File.WriteAllText(path+".tmp",JsonSerializer.Serialize(winner,options));
            File.Move(path+".tmp",path,true);
        }
        summaries.Add(new { level=number, runs=results.Select(w=>new{w.seed,w.source,w.comboCount,w.firstVisitGuideSatisfied,actions=w.actions.Length,combos=w.combos}) });
    }
}
var summaryOptions = new JsonSerializerOptions(options) { IgnoreReadOnlyProperties = false };
File.WriteAllText(Path.Combine(output,"RunSummary.json"),JsonSerializer.Serialize(summaries,summaryOptions));
Console.WriteLine($"Positive winning routes: {100-missing.Count}/100; remaining: {string.Join(",",missing)}");

CampaignReplay ReadReplay(ZipArchiveEntry entry)
{
    using var stream = entry.Open();
    return JsonSerializer.Deserialize<CampaignReplay>(stream,options);
}

Witness Check(LevelData level, CampaignReplay replay, string source)
{
    var board = new BoardModel(level, unchecked((uint)replay.seed));
    var witness = new Witness { level=level.globalLevel, seed=unchecked((uint)replay.seed), budget=level.movesProposal,
        actions=replay.actions, source=source };
    if (replay.level != level.globalLevel || replay.budget != level.movesProposal || replay.expectedStatus != "Won")
        throw new InvalidDataException(source);
    if (replay.level == 305)
        witness.firstVisitGuideSatisfied = replay.actions.Length >= 2 &&
            SameSwap(replay.actions[0],4,9,5,9) && SameSwap(replay.actions[1],5,10,5,9);
    foreach (var action in replay.actions)
    {
        var a = board.At(action.ax,action.ay);
        var b = board.At(action.bx,action.by);
        int kind = action.kind=="swap" && a?.family=="power" && b?.family=="power" ? BoardModel.Combo(a.power,b.power) : -1;
        int first = a?.power ?? -1, second = b?.power ?? -1;
        int before = board.Moves;
        if (!CampaignReplayRules.Apply(board,action,out var turn,out string error) || board.Moves != before-1)
            throw new InvalidDataException($"{source} move {board.Turn}: {error}");
        if (kind >= 0)
        {
            var activation = turn.steps.FirstOrDefault(s=>s.powerPlan != null);
            if (Math.Abs(action.ax-action.bx)+Math.Abs(action.ay-action.by)!=1 || activation?.powerPlan.kind != kind)
                throw new InvalidDataException($"{source} move {board.Turn}: mismatched activation, expected {kind}.");
            var plan = activation.powerPlan;
            if (kind == BoardModel.DoubleGoldenSeekerCombo &&
                (plan.createdSeekers != 5 || (plan.flights?.Length ?? 0) + plan.unassignedSeekers != 5))
                throw new InvalidDataException($"{source} move {board.Turn}: expected five Golden Seeker launches.");
            witness.combos.Add(new Pair { turn=board.Turn, ax=action.ax, ay=action.ay, bx=action.bx, by=action.by, powerA=first,
                powerB=second, kind=kind, createdSeekers=plan.createdSeekers, unassignedSeekers=plan.unassignedSeekers,
                directDamage=activation.damage.Select(d=>d.family).Distinct().Order().ToArray() });
        }
        var checkpoint = board.Checkpoint();
        board = BoardModel.FromCheckpoint(level,checkpoint);
        if (CampaignReplayRules.Fingerprint(board)!=action.after ||
            JsonSerializer.Serialize(checkpoint,options)!=JsonSerializer.Serialize(board.Checkpoint(),options))
            throw new InvalidDataException($"{source} move {board.Turn}: checkpoint restore.");
    }
    if (board.Status != "Won" || board.Goals.Any(g=>g.Value!=0) || board.Moves != replay.budget-replay.actions.Length)
        throw new InvalidDataException(source+" failed settlement.");
    witness.comboCount=witness.combos.Count;
    return witness;
}

static bool SameSwap(ReplayMove action,int x1,int y1,int x2,int y2) =>
    action.kind=="swap" && action.ax==x1 && action.ay==y1 && action.bx==x2 && action.by==y2;

sealed class Witness
{
    public int level,budget,comboCount;
    public uint seed;
    public string source,definitionSHA256;
    public ReplayMove[] actions;
    public bool? firstVisitGuideSatisfied;
    public int[] startingPowers = Array.Empty<int>();
    public List<Pair> combos = new();
}

sealed class Pair
{
    public int turn,ax,ay,bx,by,powerA,powerB,kind,createdSeekers,unassignedSeekers;
    public string[] directDamage;
}
