using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.Verification;

// Use the actual model and an isolated copy of the Editor's beam search.
// No search result is accepted without a new full replay and checkpoints.
var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString};
var source=Path.Combine(root,"Unity/Assets/HeartOfTheRain");
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Check(bool ok,string detail){if(!ok)throw new InvalidDataException(detail);}
var inputs=JsonSerializer.Deserialize<Input[]>(File.ReadAllText(Path.Combine(output,"Inputs.json")),options);
int ms=int.Parse(args[2]);
int threads=int.Parse(args[3]);
string filter=args[4];
string runtime=Hash(Path.Combine(output,"Assembly-CSharp.dll"));
string dest=Path.Combine(output,"Verified-"+runtime.Substring(0,12));
Directory.CreateDirectory(dest);
bool verifyOnly=bool.Parse(args[6]);
string prior=args.Length>7?args[7]:"";
var active=JsonSerializer.Deserialize<CampaignReplay[]>(File.ReadAllText(Path.Combine(output,"ActiveQA.json")),options);
var failures=new System.Collections.Concurrent.ConcurrentBag<string>();
var winners=new System.Collections.Concurrent.ConcurrentBag<Result>();
var selected=(filter=="all"?Enumerable.Range(1,500):filter.Split(',').Select(int.Parse)).ToArray();
bool retries=bool.Parse(args[5]);
var jobs=selected.SelectMany(n=>Enumerable.Range(0,n>=151&&retries?3:1).Select(slot=>(n,slot)));
Parallel.ForEach(jobs,new ParallelOptions{MaxDegreeOfParallelism=threads},job=>{
    var (n,slot)=job;
    var f=Path.Combine(source,$"M47/Data/Levels/C{1+(n-1)/50:D2}_L{n:D3}.json");
    var definition=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(f),options);
    int seed=slot==0?definition.tileSeed:definition.retryOpeningSeeds[slot-1];
    string name=slot==0?$"Level{n:D3}":$"Level{n:D3}-{seed}";
    string file=Path.Combine(dest,name+".json");
    bool required=CampaignValidation.RequiredReplays.Contains(n);
    var routes=inputs.Where(x=>x.path.level==n && (!required||x.source=="playtest-resource"||x.source=="connected-50") && (n<151||seed==x.path.seed))
        .OrderBy(x=>x.path.seed==definition.tileSeed?0:1).ThenBy(x=>x.source=="connected-50"?0:1).ToArray();
    if(required)routes=new[]{new Input("active",active.Single(p=>p.level==n))};
    if(!verifyOnly&&prior!=""&&!required&&File.Exists(Path.Combine(prior,name+".json"))){
        var prev=JsonSerializer.Deserialize<CampaignReplay>(File.ReadAllText(Path.Combine(prior,name+".json")),options);
        if(routes.Any(r=>r.path.seed==prev.seed))routes=routes.Prepend(new Input("cached-gestures",prev)).ToArray();
    }
    Check(routes.Length>0,"Unused level "+n);
    TurnResult Apply(BoardModel b,ReplayMove m)=>m.kind switch{
        "tap"=>b.Tap(m.ax,m.ay),
        "swap"=>b.Swap(m.ax,m.ay,m.bx,m.by),
        "atlas"=>b.UseFreeOpeningAtlas(),
        "ram"=>b.UseFreeOpeningRam(),
        "axe"=>b.UseFreeOpeningAxe(),
        "hammer"=>b.UseFreeOpeningHammer(m.ax,m.ay),
        _=>throw new InvalidDataException("Action "+m.kind)
    };
    BoardModel New(int seed)=>new BoardModel(definition,unchecked((uint)seed));
    void Save(CampaignReplay candidate,string how){
        Check(candidate.level==n&&candidate.expectedStatus=="Won"&&routes.Any(r=>r.path.seed==candidate.seed),"Identity "+name);
        if(required) CampaignValidation.ValidateReplayContract(candidate,definition);
        if(candidate.actions.All(m=>m.kind=="tap"||m.kind=="swap")){
            var direct=New(candidate.seed);
            foreach(var m in candidate.actions){
                bool ok=CampaignReplayRules.Apply(direct,m,out _,out var detail);
                Check(ok,"Replay failure "+name+" "+detail);
            }
            Check(direct.Status=="Won","No direct clear "+name);
        }
        var b=New(candidate.seed);
        b.ValidateCampaignOpening();
        int paired=0,seekers=0;
        foreach(var m in candidate.actions){
            Check(b.Status=="Playing" && CampaignReplayRules.Fingerprint(b)==m.before,"Wrong start "+n);
            if(m.kind=="swap"&&b.At(m.ax,m.ay)?.family=="power"&&b.At(m.bx,m.by)?.family=="power")paired++;
            var t=Apply(b,m);
            Check(t.accepted,"Rejected solution "+n);
            seekers+=t.steps.Count(s=>s.powerPlan is not null && ((s.powerPlan.kind>=11&&s.powerPlan.kind<=20)||s.powerPlan.kind==22));
            b.Validate();
            b=BoardModel.FromCheckpoint(definition,b.Checkpoint());
            Check(CampaignReplayRules.Fingerprint(b)==m.after,"Wrong end "+n);
        }
        Check(b.Status=="Won" && (definition.IsRewardRound ? b.Moves==0&&b.Goals[BoardModel.RewardCoin]>0 : b.Goals.All(kv=>kv.Value==0)),"No win "+n);
        Check(candidate.budget==definition.movesProposal&&b.Turn<=candidate.budget,"Budget "+n);
        if(how!="cached") File.WriteAllText(file,JsonSerializer.Serialize(candidate,options)+"\n");
        winners.Add(new Result(n,candidate.seed,candidate.budget,b.Turn,paired,seekers,Hash(f),Hash(file)));
    }
    if(verifyOnly){
        file=Path.Combine(prior,name+".json");
        Check(File.Exists(file),"No published clear for "+name);
    }
    if(File.Exists(file)){
        Save(JsonSerializer.Deserialize<CampaignReplay>(File.ReadAllText(file),options),"cached");
        return;
    }
    // Try all unchanged inputs first. Search only the levels for which none work.
    var starts=new List<(int seed,BoardCheckpoint state,ReplayMove[] moves)>();
    foreach(var input in routes){
        var b=New(input.path.seed);
        var chosen=new List<ReplayMove>();
        var recent=new List<(int seed,BoardCheckpoint state,ReplayMove[] moves)>();
        foreach(var m in input.path.actions){
            if(b.Status!="Playing")break;
            if(!b.OpeningAtlasPending&&!b.OpeningHammerPending&&!b.OpeningAxePending&&!b.OpeningRamPending)
                recent.Add((input.path.seed,b.Checkpoint(),chosen.ToArray()));
            string before=CampaignReplayRules.Fingerprint(b);
            var t=Apply(b,m);
            if(!t.accepted)break;
            var command=new ReplayMove{kind=m.kind,ax=m.ax,ay=m.ay,bx=m.bx,by=m.by,before=before,after=CampaignReplayRules.Fingerprint(b)};
            chosen.Add(command);
        }
        if(b.Status=="Won"){
            Save(new CampaignReplay{level=n,seed=input.path.seed,budget=definition.movesProposal,expectedStatus="Won",actions=chosen.ToArray()},"retained");
            return;
        }
        if(b.Status=="Playing" && (recent.Count==0||recent.Last().moves.Length!=chosen.Count))
            recent.Add((input.path.seed,b.Checkpoint(),chosen.ToArray()));
        if(recent.Count>0){
            starts.Add(recent.Last());
            if(recent.Count>3)starts.Add(recent[recent.Count-4]);
            starts.Add(recent.First());
            if(ms>30000)starts.AddRange(recent.Where((r,i)=>(recent.Count-i)%2==0));
        }
    }
    var primary=starts.GroupBy(x=>x.seed).FirstOrDefault()?.DistinctBy(s=>s.moves.Length).ToList()??new();
    if(primary.Count>0){
        if(ms>30000)primary=primary.OrderByDescending(r=>r.moves.Length).ToList();
        else if(ms>8000)primary.Reverse();
        var clock=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<primary.Count;i++){
            var item=primary[i];
            var left=BoardModel.FromCheckpoint(definition,item.state);
            int budget=Math.Max(100,(ms-(int)clock.ElapsedMilliseconds)/(primary.Count-i));
            var suffix=ChapterTwoReferenceSolver.FindDeviceClear(left,budget,ms>60000?8:ms>8000?5:3,ms>60000?32:ms>8000?19:14);
            if(suffix==null)continue;
            var win=new CampaignReplay{level=n,seed=item.seed,budget=definition.movesProposal,expectedStatus="Won",actions=item.moves.Concat(suffix).ToArray()};
            Save(win,"solver");
            Console.WriteLine($"L{n} verified {win.actions.Length} actions after {item.moves.Length} retained");
            return;
        }
    }
    failures.Add(name);
    Console.WriteLine("No recovered clear yet "+name);
});
var summary=new{runtime,solver=Hash(Path.Combine(output,"Beam.cs")),replay=Hash(Path.Combine(output,"Solutions.cs")),levels=winners.OrderBy(r=>r.level).ThenBy(r=>r.seed),missing=failures.Order()};
if(filter=="all"&&!verifyOnly) File.WriteAllText(Path.Combine(dest,retries?"Manifest.json":"Primary.json"),JsonSerializer.Serialize(summary,options)+"\n");
Console.WriteLine($"{winners.Count}/{jobs.Count()} verified. Need further search {string.Join(",",summary.missing)}");
if(!failures.IsEmpty)Environment.ExitCode=2;
record Input(string source,CampaignReplay path);
record Result(int level,int seed,int budget,int turn,int pairs,int seekers,string definition,string sha256);
