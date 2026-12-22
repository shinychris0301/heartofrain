// Run from the repository root with the QA player assembly extracted from the built APK.
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
var root = args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,NumberHandling=JsonNumberHandling.AllowReadingFromString};
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Check(bool ok,string detail){if(!ok)throw new InvalidDataException(detail);}
var source=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels");
var routes=Path.Combine(root,"Verification/Campaign/SeekerReview/Routes/VerifiedRoutes.zip");
using var archive=ZipFile.OpenRead(routes);
using var metadata=JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(routes),"VerifiedSummary.json")));
Check(Hash(routes)==metadata.RootElement.GetProperty("sha256").GetString(),"Unexpected route set");
var summary=new List<object>();
int frontier=0;
string previous="start";
int inputs=0,pairs=0;
string runtime=Hash(Path.Combine(output,"Assembly-CSharp.dll"));
string chainDir=Path.Combine(output,"Chain");
Directory.CreateDirectory(chainDir);
for(int n=1;n<=500;n++){
    Check(frontier==n-1,"Earlier level was not cleared");
    var definition=Path.Combine(source,$"C{(n-1)/50+1:00}_L{n:000}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(definition),options);
    using var stream=archive.GetEntry($"Level{n:000}.json").Open();
    var route=JsonSerializer.Deserialize<CampaignReplay>(stream,options);
    Check(route.expectedStatus=="Won"&&route.level==n&&level.globalLevel==n&&level.movesProposal==route.budget,"Identity "+n);
    var b=new BoardModel(level,unchecked((uint)route.seed));
    b.ValidateCampaignOpening();
    string initial=CampaignReplayRules.Fingerprint(b);
    var actions=new List<object>();
    var opening=b.Goals.ToDictionary(x=>x.Key,x=>x.Value);
    var hits=new SortedDictionary<string,int>();
    void Log(string label,int amount=1){hits[label]=hits.GetValueOrDefault(label)+amount;}
    int combos=0;
    foreach(var move in route.actions){
        string key=$"L{n} action {actions.Count+1} {move.kind}";
        int debit=move.kind is "swap" or "tap"?1:0;
        int old=b.Moves, turn=b.Turn;
        Check(b.Status=="Playing" && CampaignReplayRules.Fingerprint(b)==move.before,key+" before");
        Piece p=b.At(move.ax,move.ay),z=b.At(move.bx,move.by);
        bool paired=move.kind=="swap"&&p?.family=="power"&&z?.family=="power";
        int combo=paired?BoardModel.Combo(p.power,z.power):-1;
        string pair=paired?$"{Math.Min(p.power,z.power)}+{Math.Max(p.power,z.power)}":"";
        var t=move.kind switch {
            "swap"=>b.Swap(move.ax,move.ay,move.bx,move.by),
            "tap"=>b.Tap(move.ax,move.ay),
            "hammer"=>b.UseFreeOpeningHammer(move.ax,move.ay),
            "ram"=>b.UseFreeOpeningRam(),
            "axe"=>b.UseFreeOpeningAxe(),
            "atlas"=>b.UseFreeOpeningAtlas(),
            _=>throw new InvalidDataException(key)};
        Check(t.accepted && b.Moves==old-debit && b.Turn==turn+debit,key+" rejected or incorrect cost "+t.reason);
        if(paired){
            Check(t.steps.Any(s=>s.powerPlan?.kind==combo),key+" missing combo "+pair);
            pairs++; combos++; Log("pair/"+pair);
        }
        foreach(var s in t.steps){
            Check(float.IsFinite(s.duration)&&s.duration>=0,key+" duration");
            Log("step/"+s.kind);
            foreach(var d in s.damage){
                Check(float.IsFinite(d.time)&&d.time>=0,key+" damage time "+d.family);
                Log("damage/"+d.family);
                if(d.beforeHP>d.afterHP)Log("hp/"+d.family,d.beforeHP-d.afterHP);
            }
            foreach(var r in s.removed)Log("removed/"+r.piece.family);
            foreach(var r in s.created)Log("created/"+r.family);
            foreach(var r in s.collections){Check(r.amount>=0,key+" collection");Log("collected/"+r.family,r.amount);}
            if(s.winterChanges!=null)foreach(var e in s.winterChanges)Log("winter/"+e.kind);
            if(s.floorChanges.Count>0)Log("floor/cover",s.floorChanges.Count);
            if(s.petalChanges?.Count>0)Log("petal/change",s.petalChanges.Count);
            if(s.emissions?.Count>0)Log("generators/emitted",s.emissions.Count);
            if(s.powerPlan!=null)Log("power/"+s.powerPlan.kind);
        }
        b.Validate();
        Check(CampaignReplayRules.Fingerprint(b)==move.after,key+" after");
        b=BoardModel.FromCheckpoint(level,b.Checkpoint());
        Check(CampaignReplayRules.Fingerprint(b)==move.after,key+" restored state");
        actions.Add(new{move,pair,movesLeft=b.Moves,turn=b.Turn,steps=t.steps.Count,status=b.Status});
        inputs++;
    }
    Check(b.Status=="Won" && b.Turn<=route.budget && b.Moves>=0 && b.Turn+b.Moves==route.budget,"Uncleared "+n);
    Check(level.IsRewardRound ? b.Moves==0&&b.CollectedRewardCoins>0 : b.Goals.All(x=>x.Value==0),"Unmet goal "+n);
    var result=new{level=n,seed=unchecked((uint)route.seed),budget=route.budget,charged=b.Turn,remaining=b.Moves,inputs=actions.Count,combos,
        initial,terminal=CampaignReplayRules.Fingerprint(b),status=b.Status,goals=opening,ending=b.Goals,reward=b.CollectedRewardCoins,
        definition=Hash(definition),previous,hits};
    var path=Path.Combine(chainDir,$"Win{n:000}.json");
    File.WriteAllText(path,JsonSerializer.Serialize(new{result,actions},options));
    previous=Hash(path);
    frontier=n;
    summary.Add(result);
    if(n%25==0)Console.WriteLine($"Cleared 1 to {n}. {inputs} accepted inputs and {pairs} power pairs.");
}
File.WriteAllText(Path.Combine(output,"Clears.json"),JsonSerializer.Serialize(new{runtime,routeHash=Hash(routes),inputs,pairs,frontier,last=previous,summary},options));
