// Compare pin events with the row, column or adjacent match that triggered them.
// These are geometric candidates for review, not independent proof of a reference rule.
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using System.Text.Json;
using System.Text.Json.Serialization;
var root=args[0];
var run=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,NumberHandling=JsonNumberHandling.AllowReadingFromString};
var records=new List<object>();
var trials=new List<object>();
foreach (var n in Enumerable.Range(401,100))
{
    var definition=Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:00}_L{n:000}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(definition),options);
    if(level.blueprints==null||level.blueprints.Length==0)continue;
    using var file=JsonDocument.Parse(File.ReadAllText(Path.Combine(run,$"Difficulty/Trials-0-30/Level{n}.json")));
    int runIndex=0;
    foreach(var t in file.RootElement.GetProperty("trials").EnumerateArray())
    {
        uint seed=t.GetProperty("seed").GetUInt32();
        var board=new BoardModel(level,seed);
        int start=board.Snapshot().blueprintPins.Length, lost=0, rolls=0, lastUnroll=0;
        var seen=new HashSet<(int,int)>();
        foreach(var cmd in t.GetProperty("inputs").EnumerateArray().Select(i=>i.GetString()))
        {
            int[] p=cmd[1..].Split(',').Select(int.Parse).ToArray();
            var turn=cmd[0]=='s'?board.Swap(p[0],p[1],p[2],p[3]):board.Tap(p[0],p[1]);
            if(!turn.accepted)throw new InvalidDataException($"{n} {cmd}");
            foreach(var s in turn.steps){
                if(s.winterChanges==null) continue;
                foreach(var e in s.winterChanges){
                    if (e.kind=="unroll"){rolls++;lastUnroll=board.Turn;}
                    if (e.kind!="pin")continue;
                    lost++;
                    if(!seen.Add((e.sheet,e.index)))throw new InvalidDataException("Duplicate pin");
                    var a=s.powerPlan;
                    int? gap=a?.kind switch{
                        4=>Math.Abs(a.originY-e.y),
                        5=>Math.Abs(a.originX-e.x),
                        _=>s.kind=="match"&&s.removed.Count>0?
                            Math.Max(0,s.removed.Min(u=>Math.Abs(u.piece.x-e.x)+Math.Abs(u.piece.y-e.y))-1):null};
                    records.Add(new{level=n,runIndex,turn=board.Turn,cmd,s.kind,power=a?.kind,
                        originX=a?.originX,originY=a?.originY,e.sheet,e.index,e.x,e.y,e.time,gap});
                }
            }
        }
        int left=board.Snapshot().blueprintPins.Length;
        if(start-lost!=left||CampaignReplayRules.Fingerprint(board)!=t.GetProperty("terminal").GetString())
            throw new InvalidDataException($"Inconsistent replay {n} {runIndex}");
        trials.Add(new{level=n,runIndex,seed,start,lost,left,rolls,lastUnroll,board.Status});
        runIndex++;
    }
    if(runIndex!=60)throw new InvalidDataException("Missing trial");
}
File.WriteAllText(Path.Combine(run,"Obstacles","Contacts.json"),JsonSerializer.Serialize(new{records,trials}));
Console.WriteLine($"{trials.Count} attempts checked, {records.Count} distinct pin losses.");
