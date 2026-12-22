using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

var root=Path.GetFullPath(args[0]);
var work=Path.Combine(root,".verification-cache/ComboReview301_400");
var results=Path.Combine(work,"FloorAudit/ResultsFinal");
Directory.CreateDirectory(results);
var options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
foreach(string path in Directory.GetFiles(Path.Combine(work,"Paired"),"Level???.json").Order())
{
    int number=int.Parse(Path.GetFileNameWithoutExtension(path)[5..]);
    var file=Path.Combine(results,$"Level{number}.json");
    var defs=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels",$"C{(number-1)/50+1:00}_L{number}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(defs),options);
    if(level.floorTransportVersion<3)continue;
    var hash=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    if(File.Exists(file) && JsonDocument.Parse(File.ReadAllBytes(file)).RootElement.GetProperty("sourceSHA256").GetString()==hash)
        continue;
    var result=JsonDocument.Parse(File.ReadAllBytes(path)).RootElement;
    int inputs=0,trials=0,steps=0,events=0,merges=0;
    var failures=new List<object>();
    foreach(string arm in new[]{"usual","combo"})
    foreach(var trial in result.GetProperty(arm).EnumerateArray())
    {
        var board=new BoardModel(level,trial.GetProperty("seed").GetUInt32());
        var id=trial.GetProperty("attemptId").GetString();
        int Key(Cell c)=>board.Key(c.x,c.y);
        var covered=board.CoveredFloor.ToHashSet();
        void Check(bool ok,string detail,string input,string kind)
        {
            if(!ok && failures.Count<25)
                failures.Add(new{arm,id,turn=board.Turn,input,kind,detail});
        }
        foreach(var cmd in trial.GetProperty("inputs").EnumerateArray())
        {
            var input=cmd.GetString();
            var xy=input[1..].Split(',').Select(int.Parse).ToArray();
            if(input[0]=='s'&&board.At(xy[0],xy[1]).family=="power"&&board.At(xy[2],xy[3]).family=="power")merges++;
            var turn=input[0]=='s'?board.Swap(xy[0],xy[1],xy[2],xy[3]):board.Tap(xy[0],xy[1]);
            Check(turn.accepted,"Rejected command",input,"input");
            inputs++;
            foreach(var step in turn.steps)
            {
                steps++;
                Check(covered.SetEquals((step.before.coveredFloorCells??Array.Empty<Cell>()).Select(Key)), "before", input,step.kind);
                Check(step.before.goals.Single(g=>g.family=="floor").count==board.Active.Count-covered.Count,"before goal",input,step.kind);
                foreach(var c in step.floorChanges)
                {
                    if(!covered.Add(Key(c)))Check(false,$"duplicate ({c.x},{c.y})",input,step.kind);
                    if(!board.Active.Contains(Key(c)) || !float.IsFinite(c.time) || c.time<0)Check(false,"invalid event",input,step.kind);
                    events++;
                }
                Check(covered.SetEquals((step.after.coveredFloorCells??Array.Empty<Cell>()).Select(Key)),"after",input,step.kind);
                Check(step.after.goals.Single(g=>g.family=="floor").count==board.Active.Count-covered.Count,"after goal",input,step.kind);
            }
        }
        trials++;
        if(CampaignReplayRules.Fingerprint(board)!=trial.GetProperty("terminalFingerprint").GetString())
            throw new InvalidDataException($"Replay diverged on level {number}, {id}.");
    }
    File.WriteAllText(file,JsonSerializer.Serialize(new{number,inputs,trials,steps,events,merges,failures,sourceSHA256=hash}));
    Console.WriteLine($"L{number} trials={trials} steps={steps} floorEvents={events} defects={failures.Count}");
}
