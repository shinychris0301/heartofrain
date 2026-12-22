using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

var root=args[0];
var work=args[1];
var options = new JsonSerializerOptions { IncludeFields=true, WriteIndented=true };
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
string Folder = Path.Combine(root,"Verification/Campaign/Chapter10");
using var archive = ZipFile.OpenRead(Path.Combine(Folder,"WinningReplays.zip"));
var rows = new List<object>();
void Check(bool ok,string detail) { if (!ok) throw new InvalidDataException(detail); }

void Spend(BoardModel board, int seed, BoosterInventory stock, BoosterKind kind, int x, int y)
{
    int n = board.Level.globalLevel, turn = board.Turn, moves = board.Moves;
    int before = stock.Count(kind);
    var goalsBefore = new Dictionary<string,int>(board.Goals);
    var result = board.UseBooster(kind,x,y,stock);
    Check(result.accepted && stock.Count(kind)==before-1 && board.Moves==moves && board.Turn==turn,
        $"L{n} {kind} {result.reason} or wrong debit");
    var hit = result.steps.Single(s=>s.kind=="booster");
    var ice = hit.damage.Where(d=>d.family=="frosttrellis").ToArray();
    if (kind==BoosterKind.Atlas)
    {
        Check(hit.motion.Count>0 && goalsBefore.All(kv=>board.Goals[kv.Key]==kv.Value),
            $"L{n} Atlas changed a counter");
        foreach (var piece in hit.before.pieces.Where(p=>!p.Swappable))
            Check(board.At(piece.x,piece.y)?.id==piece.id,$"L{n} Atlas moved fixed {piece.family}");
    }
    else
    {
        int direct=kind==BoosterKind.Ram ? 4 : kind==BoosterKind.Axe ? 2 : 1;
        Check(ice.Length==direct && ice.All(d=>d.beforeHP-d.afterHP==1 && d.afterHP>0) &&
            (kind==BoosterKind.Ram ? ice.All(d=>d.y==y) : ice.All(d=>d.x==x)), $"L{n} {kind} pane damage");
        Check(board.Goals["frosttrellis"]==8, "Unexpected ice credit");
        if (kind==BoosterKind.Hammer)
            Check(board.At(8,1)?.hp==1, "The last hit should leave one layer on the corner pane");
    }
    board.Validate();
    Check(CampaignReplayRules.Fingerprint(board)==CampaignReplayRules.Fingerprint(
        BoardModel.FromCheckpoint(board.Level,board.Checkpoint())), $"L{n} {kind} checkpoint");
    rows.Add(new { level=n, seed, turn, moves, tool=kind.ToString(), x,y,
        before, after=stock.Count(kind), ice=ice.Select(d=>new { d.x,d.y,d.beforeHP,d.afterHP }),
        motion=hit.motion.Count, goalsBefore, goalsAfter=new Dictionary<string,int>(board.Goals) });
}
foreach (int n in new[]{476,495})
{
    string source = Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{n}.json");
    var level = JsonSerializer.Deserialize<LevelData>(File.ReadAllText(source),options);
    foreach (int seed in level.retryOpeningSeeds.Prepend(level.tileSeed))
    {
        string suffix = seed==level.tileSeed ? "" : "-"+seed;
        using var stream = archive.GetEntry($"Level{n}{suffix}.json").Open();
        var route = JsonSerializer.Deserialize<CampaignReplay>(stream,options);
        var board = new BoardModel(level,(uint)seed);
        foreach (var action in route.actions)
        {
            if ((n==476 && board.Goals["floor"] is >0 and <=20) || (n==495 && board.At(8,1)?.family=="frosttrellis"))
            {
                var stock=new BoosterInventory { hammer=1, axe=1, ram=1, atlas=1 };
                if (n==495)
                {
                    Spend(board,seed,stock,BoosterKind.Ram,6,1);
                    Spend(board,seed,stock,BoosterKind.Axe,8,4);
                    Spend(board,seed,stock,BoosterKind.Hammer,8,1);
                }
                Spend(board,seed,stock,BoosterKind.Atlas,0,0);
                break;
            }
            if (!CampaignReplayRules.Apply(board,action,out _,out var issue))
                throw new InvalidDataException($"L{n} {issue}");
        }
    }
}
Check(rows.Count==15,"Incomplete tool cases");
File.WriteAllText(Path.Combine(work,"ToolExamples.json"),JsonSerializer.Serialize(new {
    host="Stand-alone .NET", runtime=Environment.Version.ToString(),
    assemblySHA256=Hash(Path.Combine(work,"Assembly-CSharp.dll")),
    replaySHA256=Hash(Path.Combine(Folder,"WinningReplays.zip")),
    scriptSHA256=Hash(Path.Combine(work,"ToolExamples.cs")), examples=rows
},options)+Environment.NewLine);
Console.WriteLine("Passed 5 additional tool uses on 3 seeds each for 476 and 495.");
