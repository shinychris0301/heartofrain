using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
var path=Path.Combine(root,"Verification/Campaign/Chapter10");
using var archive=ZipFile.OpenRead(Path.Combine(path,"WinningReplays.zip"));
var rows=new List<object>();
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
foreach(var n in new[]{455,465,470,480,490,495}){
    var levelFile=Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{n}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(levelFile),options);
    foreach(var e in archive.Entries.Where(x=>x.Name.StartsWith("Level"+n))){
        using var stream=e.Open();
        var route=JsonSerializer.Deserialize<CampaignReplay>(stream,options);
        var board=new BoardModel(level,(uint)route.seed);
        var pins=new List<int>{board.Snapshot().blueprintPins.Length};
        int? divergence=null;
        string rejected=null;
        foreach(var m in route.actions) {
            if(board.Status!="Playing")break;
            var step=m.kind=="tap"?board.Tap(m.ax,m.ay):board.Swap(m.ax,m.ay,m.bx,m.by);
            if(!step.accepted){
                rejected=step.reason;break;
            }
            if(divergence==null && CampaignReplayRules.Fingerprint(board)!=m.after)divergence=board.Turn;
            board.Validate();
            pins.Add(board.Snapshot().blueprintPins.Length);
        }
        rows.Add(new{level=n,route.seed,expected=route.actions.Length,played=board.Turn,pins,board.Status,divergence,rejected});
        Console.WriteLine($"{n} {route.seed}: {board.Status}, {board.Turn}/{route.actions.Length} moves, pins {pins.Last()}");
    }
}
if(rows.Count!=18)throw new InvalidDataException("Expected 18 recordings");
var receipt=new{assembly=Hash(Path.Combine(output,"Assembly-CSharp.dll")),source=Hash(Path.Combine(output,"Routes.cs")),rows};
File.WriteAllText(Path.Combine(output,"Routes.json"),JsonSerializer.Serialize(receipt,options)+Environment.NewLine);
