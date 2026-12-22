using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

// Replay the recorded gestures against the compiled game, independent of the
// editor's scene assets and the verification solvers. No moves are injected.
var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString};
var source=Path.Combine(root,"Unity/Assets/HeartOfTheRain");
var campaign=Path.Combine(root,"Verification/Campaign");
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
var records=new List<(string name,CampaignReplay path)>();
var inputHashes=new SortedDictionary<string,string>();
void Index(string file){
    inputHashes[Path.GetRelativePath(root,file).Replace('\\','/')]=Hash(file);
}
void Check(bool ok,string what){
    if(!ok) throw new InvalidDataException(what);
}
void LoadSet(string file,string tag){
    Index(file);
    foreach(var run in JsonSerializer.Deserialize<CampaignReplaySet>(File.ReadAllText(file),options).runs)
        records.Add((tag,run));
}
void Extract(string tag,string file){
    var full=Path.Combine(campaign,file);
    Index(full);
    using var archive=ZipFile.OpenRead(full);
    foreach(var e in archive.Entries.Where(x=>x.Name.EndsWith(".json"))){
        using var stream=e.Open();
        var run=JsonSerializer.Deserialize<CampaignReplay>(stream,options);
        records.Add((tag,run));
    }
}
for(int level=1;level<=50;level++){
    string file=Path.Combine(campaign,$"Integrated001_100/Stages/L{level:D3}.json");
    Index(file);
    using var doc=JsonDocument.Parse(File.ReadAllText(file));
    var obj=doc.RootElement;
    var run=new CampaignReplay{level=level,seed=unchecked((int)obj.GetProperty("seed").GetUInt32()),
        budget=obj.GetProperty("movesAvailable").GetInt32(),expectedStatus=obj.GetProperty("status").GetString(),
        actions=obj.GetProperty("inputs").EnumerateArray().Select(i=>{
            int[] p=i.GetProperty("cells").EnumerateArray().Select(v=>v.GetInt32()).ToArray();
            return new ReplayMove{kind=i.GetProperty("kind").GetString(),ax=p[0],ay=p[1],bx=p[2],by=p[3]};
        }).ToArray()};
    Check(run.expectedStatus=="Won"&&obj.GetProperty("level").GetInt32()==level,file);
    records.Add(("android-archive",run));
}
LoadSet(Path.Combine(source,"M48/Resources/HOTR_Playtests/Campaign_Replays.json"),"playtest-resource");
// Connected player checks override the resource with a 22-action seed-specific route.
var suite=Path.Combine(source,"Verification/PlayerRegressionSuite.cs");
Index(suite);
var routeCode=File.ReadAllText(suite).Split("static ReplayMove[] Level50Route() => new[] {")[1].Split("};")[0];
var actions=Regex.Matches(routeCode,@"(Swap|Tap)\((\d+), (\d+)(?:, (\d+), (\d+))?\)")
    .Select(match=>new ReplayMove{kind=match.Groups[1].Value.ToLowerInvariant(),
        ax=int.Parse(match.Groups[2].Value),ay=int.Parse(match.Groups[3].Value),
        bx=match.Groups[4].Success?int.Parse(match.Groups[4].Value):0,
        by=match.Groups[5].Success?int.Parse(match.Groups[5].Value):0}).ToArray();
Check(actions.Length==22,"Changed connected route");
records.Add(("connected-50",new CampaignReplay{level=50,seed=467050,budget=24,expectedStatus="Won",actions=actions}));
var live=records.Where(x=>x.name=="playtest-resource"||x.name=="connected-50").ToArray();
if(args[2]=="frozen"){
    // Only the two original QA trajectories can change as a consequence of this fix.
    var original=Path.Combine(campaign,"SeekerReview/Routes/Original50.json");
    Index(original);
    var routes=JsonSerializer.Deserialize<Dictionary<string,CampaignReplay>>(File.ReadAllText(original),options);
    for(int i=0;i<records.Count;i++){
        var row=records[i];
        if(row.path.level==50 && routes.TryGetValue(row.name,out var saved))records[i]=(row.name,saved);
    }
}
LoadSet(Path.Combine(campaign,"Chapter2Draft/CheckedReplays.json"),"chapter2");
for(int chapter=3;chapter<=5;chapter++){
    foreach(string file in Directory.GetFiles(Path.Combine(campaign,$"Chapter{chapter}/Replays"),"Level*.json").OrderBy(p=>p)){
        Index(file);
        records.Add(("chapter"+chapter,JsonSerializer.Deserialize<CampaignReplay>(File.ReadAllText(file),options)));
    }
}
Extract("chapter5","Levels151_250Playtest/Chapter5RetryReplays.zip");
Extract("chapter6","Chapter6/StandardReplays.zip");
Extract("chapter6","Chapter6/RetryReplays.zip");
for(int chapter=7;chapter<=10;chapter++) Extract("chapter"+chapter,$"Chapter{chapter}/WinningReplays.zip");
Check(records.Select(x=>x.path.level).Distinct().Order().SequenceEqual(Enumerable.Range(1,500)),"Missing stages");
Check(records.Count==1206,"Wrong number of routes "+records.Count);
var definitions=Enumerable.Range(1,500).ToDictionary(n=>n,n=>{
    int chapter=1+(n-1)/50;
    string file=Path.Combine(source,$"M47/Data/Levels/C{chapter:D2}_L{n:D3}.json");
    Index(file);
    return File.ReadAllText(file);
});
// Editor and player checks use a two-moves-left connected finale override.
// Rebuild its stamps and call the same first-chapter validation as M48ReviewMenu.
string activeError=null;
try{
    var levels=Enumerable.Range(1,50).Select(n=>JsonSerializer.Deserialize<LevelData>(definitions[n],options)).ToArray();
    var override50=live.Single(x=>x.name=="connected-50").path;
    var finale=new BoardModel(levels[49],(uint)override50.seed);
    foreach(var cmd in override50.actions){
        cmd.before=CampaignReplayRules.Fingerprint(finale);
        var outcome=cmd.kind=="tap"?finale.Tap(cmd.ax,cmd.ay):finale.Swap(cmd.ax,cmd.ay,cmd.bx,cmd.by);
        Check(outcome.accepted,"Rejected connected input "+outcome.reason);
        cmd.after=CampaignReplayRules.Fingerprint(finale);
    }
    Check(finale.Status=="Won"&&finale.Moves==2,"Connected L50 needs two moves left");
    var runs=live.Where(x=>x.name=="playtest-resource").Select(x=>x.path.level==50?override50:x.path).ToArray();
    var validation=CampaignValidation.Run(levels,new CampaignReplaySet{runs=runs});
    Check(validation.errors.Count==0,string.Join(", ",validation.errors));
    File.WriteAllText(Path.Combine(output,"ActiveQA.json"),JsonSerializer.Serialize(runs,options));
}catch(Exception e){activeError=e.Message;}
Console.WriteLine("Active first chapter QA: "+(activeError??"OK"));
// Preserve normalized coordinates in this run's private cache for optional suffix search.
File.WriteAllText(Path.Combine(output,"Inputs.json"),JsonSerializer.Serialize(records.Select(item=>new{source=item.name,path=item.path}),options));
var normalized=Hash(Path.Combine(output,"Inputs.json"));
var rows=new System.Collections.Concurrent.ConcurrentBag<Row>();
var runtime=Hash(Path.Combine(output,"Assembly-CSharp.dll"));
Parallel.ForEach(records,new ParallelOptions{MaxDegreeOfParallelism=2},entry=>{
 var path=entry.path;
 var run=new Row{source=entry.name,level=path.level,seed=unchecked((uint)path.seed),budget=path.budget,expected=path.actions.Length};
 try{
    var definition=JsonSerializer.Deserialize<LevelData>(definitions[run.level],options);
    run.defaultSeed=path.seed==definition.tileSeed;
    run.sameBudget=definition.movesProposal==run.budget;
    var board=new BoardModel(definition,run.seed);
    Check(definition.globalLevel==run.level,"Mismatched level number");
    board.ValidateCampaignOpening();
    string stamp=CampaignReplayRules.Fingerprint(board);
    run.opening=stamp;
    foreach(var cmd in path.actions){
        if(board.Status!="Playing"){run.stop=board.Status;break;}
        if(cmd.before!=null&&cmd.before!=stamp)run.firstDrift??=run.played+1;
        var turn=cmd.kind switch{
            "swap"=>board.Swap(cmd.ax,cmd.ay,cmd.bx,cmd.by),
            "tap"=>board.Tap(cmd.ax,cmd.ay),
            "atlas"=>board.UseFreeOpeningAtlas(),
            "hammer"=>board.UseFreeOpeningHammer(cmd.ax,cmd.ay),
            "ram"=>board.UseFreeOpeningRam(),
            "axe"=>board.UseFreeOpeningAxe(),
            _=>throw new InvalidDataException(cmd.kind)
        };
        if(!turn.accepted){run.stop=turn.reason??"Rejected";break;}
        board.Validate();
        run.played++;
        stamp=CampaignReplayRules.Fingerprint(board);
        if(cmd.after!=null&&cmd.after!=stamp) run.firstDrift??=run.played;
        run.observed.Add(stamp);
        var plans=turn.steps.Where(s=>s.powerPlan is not null).Select(s=>s.powerPlan.kind).ToArray();
        if(plans.Any(k=>k>=11&&k<=20||k==22))run.seekerTurns.Add(run.played);
        if(plans.Length>0)run.plans.Add(run.played,plans);
        var restore=BoardModel.FromCheckpoint(definition,board.Checkpoint());
        Check(stamp==CampaignReplayRules.Fingerprint(restore),"Checkpoint drift");
        board=restore;
    }
    run.status=board.Status;
    run.won=run.status=="Won" && (definition.IsRewardRound ? board.Moves==0&&board.Goals[BoardModel.RewardCoin]>0 : board.Goals.All(kv=>kv.Value==0));
    run.remaining=board.Moves;
 }
 catch(Exception error){run.error=error.Message;}
 rows.Add(run);
});
var ordered=rows.OrderBy(r=>r.level).ThenBy(r=>r.source).ThenBy(r=>r.seed).ToArray();
var result=new{host="Managed .NET 10 replay using Unity-compiled Assembly-CSharp.dll",runtime,probe=Hash(Path.Combine(output,"Routes.cs")),
    inputHashes,normalized,activeError,rows=ordered};
File.WriteAllText(Path.Combine(output,"Routes.json"),JsonSerializer.Serialize(result,options)+"\n");
foreach(var g in ordered.GroupBy(r=>r.source)){
    Console.WriteLine($"{g.Key}: {g.Count()} routes, {g.Count(r=>r.won)} wins, {g.Count(r=>r.firstDrift.HasValue)} fingerprint drifts, {g.Count(r=>r.error!=null)} exceptions, {g.Sum(r=>r.seekerTurns.Count)} Seeker turns.");
    foreach(var r in g.Where(r=>r.error!=null).Take(2))Console.WriteLine($"L{r.level}: {r.error}");
}
record Row {
    public string source,status,stop,opening,error;
    public uint seed;
    public int level,budget,expected,played,remaining;
    public int? firstDrift;
    public bool sameBudget,defaultSeed,won;
    public List<string> observed=new();
    public List<int> seekerTurns=new();
    public Dictionary<int,int[]> plans=new();
}
