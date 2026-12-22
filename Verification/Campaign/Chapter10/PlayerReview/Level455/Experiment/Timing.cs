using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L455.json")),options);
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
var trialPath=Path.Combine(output,"..","Player","Trials-0-90","Level455.json");
using var trials=JsonDocument.Parse(File.ReadAllText(trialPath));
var rows=new List<object>();
string assembly=Hash(Path.Combine(output,"Assembly-CSharp.dll"));
if(trials.RootElement.GetProperty("runtime").GetString()!=assembly)throw new InvalidDataException("Stale experiment");
foreach(var t in trials.RootElement.GetProperty("trials").EnumerateArray()){
    uint seed=t.GetProperty("seed").GetUInt32();
    var model=new BoardModel(level,seed);
    int? turn=null;
    foreach(var item in t.GetProperty("inputs").EnumerateArray()){
        string cmd=item.GetString();
        int[] m=cmd[1..].Split(',').Select(int.Parse).ToArray();
        var action=cmd[0]=='s'?model.Swap(m[0],m[1],m[2],m[3]):model.Tap(m[0],m[1]);
        if(!action.accepted)throw new InvalidDataException(cmd);
        if(action.steps.Any(s=>s.winterChanges?.Any(c=>c.kind=="unroll")==true)){
            if(turn!=null)throw new InvalidDataException("Repeated release");
            turn=model.Turn;
        }
    }
    if(CampaignReplayRules.Fingerprint(model)!=t.GetProperty("terminal").GetString()) throw new InvalidDataException("Different final board");
    rows.Add(new{trial=rows.Count,seed,turn,status=model.Status,remaining=model.Snapshot().blueprintPins.Length});
}
if(rows.Count!=180)throw new InvalidDataException("Missing attempts");
File.WriteAllText(Path.Combine(output,"Timing.json"),JsonSerializer.Serialize(new{assembly,source=Hash(Path.Combine(output,"Timing.cs")),rows},options)+Environment.NewLine);
Console.WriteLine("Replayed {0} L455 trials",rows.Count);
