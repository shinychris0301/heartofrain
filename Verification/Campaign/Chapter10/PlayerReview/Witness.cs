using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

// Keep the published solutions apart from the forward player's decision code.
var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true};
using var archive=ZipFile.OpenRead(Path.Combine(root,"Verification/Campaign/Chapter10/WinningReplays.zip"));
var turns=new List<object>();
string Name(int power)=>power switch {4 or 5=>"Rocket",7=>"Rainbow Orb",11=>"Rain Seeker",16=>"Golden Seeker",21=>"Bomb",_=>throw new InvalidDataException("Power "+power)};
for(int n=451;n<=500;n++)
{
    var definition=Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{n}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(definition),options);
    using var stream=archive.GetEntry($"Level{n}.json").Open();
    var route=JsonSerializer.Deserialize<CampaignReplay>(stream,options);
    var b=new BoardModel(level,(uint)route.seed);
    if(route.seed!=level.tileSeed)throw new InvalidDataException($"Level {n} primary seed");
    foreach(var move in route.actions)
    {
        Piece a=b.At(move.ax,move.ay),z=b.At(move.bx,move.by);
        string pair=move.kind=="swap" && a.family=="power" && z.family=="power" ? Name(a.power)+" + "+Name(z.power) : "";
        var previous=b.Goals.ToDictionary(x=>x.Key,x=>x.Value);
        if(!CampaignReplayRules.Apply(b,move,out var turn,out string reason))
            throw new InvalidDataException($"Level {n}, move {b.Turn}, {reason}");
        if(pair.Length==0)continue;
        var goals=previous.Where(g=>b.Goals[g.Key]!=g.Value).ToDictionary(g=>g.Key,g=>g.Key==BoardModel.RewardCoin ? b.Goals[g.Key]-g.Value : g.Value-b.Goals[g.Key]);
        var effects=turn.steps.Where(s=>s.winterChanges!=null).SelectMany(s=>s.winterChanges)
            .GroupBy(e=>e.kind).ToDictionary(g=>g.Key,g=>g.Count());
        turns.Add(new { level=n,turn=b.Turn,pair,goals,effects,move });
    }
    if(b.Status!="Won" || b.Moves!=level.movesProposal-route.actions.Length)
        throw new InvalidDataException($"Incomplete route {n}");
}
var runtime=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(output,"Assembly-CSharp.dll"))));
File.WriteAllText(Path.Combine(output,"Turns.json"),JsonSerializer.Serialize(new{runtime,turns},options));
Console.WriteLine($"Reproduced all 50 primary routes including {turns.Count} combinations.");
