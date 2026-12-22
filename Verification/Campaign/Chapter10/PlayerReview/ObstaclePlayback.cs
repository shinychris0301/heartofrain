using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

// Managed probe. BoardPlayback.Build composes the power chains and DisplayGoalsLive
// returns the values GameplayHUD.UpdateState receives. No visual frames are rendered.
var root=args[0];
var output=args[1];
bool baseline=args.Skip(2).Contains("--baseline");
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
string Digest(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
var archivePath=Path.Combine(root,"Verification/Campaign/Chapter10/WinningReplays.zip");
using var archive=ZipFile.OpenRead(archivePath);
int passes=0,total=0,moves=0,placements=0,inChain=0,early=0,invalid=0,flightErrors=0;
var faults=new List<object>();
var witnesses=new List<object>();
var order453=Array.Empty<string>();
foreach(var entry in archive.Entries)
{
    using var input=entry.Open();
    var route=JsonSerializer.Deserialize<CampaignReplay>(input,options);
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{route.level}.json")),options);
    var b=new BoardModel(level,(uint)route.seed);
    var p=new BoardPresentation{
        rows=level.rows,columns=level.columns,ReferenceChapterTwo=true,
        SoilClear443=level.soilClearVersion443==1, EggScatter453=level.fallingEggs,
        GuardianRight452=level.guardianRayDirection452==1, GuardianSeal442=level.guardianSealVersion442==1,
        CabinetColors431=level.cabinetColorVersion==1,TurtleRoll51=level.turtleRollVersion==1,
        EmeraldBank451=level.emeraldBankVersion451==1,EmeraldVertical421=level.FloorRevealedByEmerald
    };
    p.ConfigureFrostWalls(level);
    var previous=new Dictionary<string,int>(b.Goals);
    var order=level.goals.Select(g=>g.family).ToArray();
    var opening=p.DisplayGoalsLive(null,b.Snapshot(),0,0).Select(g=>g.family).ToArray();
    if(route.level==453) order453=opening;
    float start=0;
    int badCount=0,badOrder=0,badTimings=0,badFlights=0;
    int minimum=0;
    void Inspect(Goal[] displayed) {
        if(!displayed.Select(g=>g.family).SequenceEqual(order))badOrder++;
        foreach(var g in displayed) {
            if(g.count<0||(g.family==BoardModel.RewardCoin?g.count<previous[g.family]:
               g.count>previous[g.family]&&g.family!="petal"&&g.family!="moss"))badCount++;
            minimum=Math.Min(minimum,g.count);
            previous[g.family]=g.count;
        }
    }
    foreach(var move in route.actions) {
        if(!CampaignReplayRules.Apply(b,move,out var turn,out string err))throw new Exception(err);
        moves++;
        foreach(var step in BoardPlayback.Build(turn.steps,level)){
            p.Add(step,start);
            if(step.petalChanges!=null) {
                var painted=new Dictionary<(int,int),float>();
                var collected=step.collections.Where(c=>c.family=="petal").ToLookup(c=>(c.x,c.y));
                var used=new Dictionary<(int,int),int>();
                foreach(var change in step.petalChanges) {
                    var pos=(change.x,change.y);
                    if(change.placed) { painted[pos]=change.time;placements++;continue; }
                    if(change.swept)continue;
                    int i=used.GetValueOrDefault(pos);
                    var flight=collected[pos].ElementAt(i);
                    used[pos]=i+1;
                    if(!painted.Remove(pos,out var appeared))continue;
                    inChain++;
                    if(appeared+.159f>change.time)badTimings++;
                    if(flight.launch<change.time||flight.arrival<=flight.launch)badFlights++;
                    if(route.seed==454173 && b.Turn==10 && pos==(8,3))
                        witnesses.Add(new {route.seed, turn=b.Turn,x=change.x,y=change.y,
                            placed=appeared,cleared=change.time,flight.launch,flight.arrival});
                }
            }
            for(float age=0;age<step.duration;age+=1/24f) {
                Inspect(p.DisplayGoalsLive(step,null,age,start+age));
                total++;
            }
            start+=step.duration;
            p.PruneHistory(start);
        }
    }
    var end=p.DisplayGoalsLive(null,b.Snapshot(),0,start+3);
    if(b.Status!="Won" || !end.All(g=>b.Goals[g.family]==g.count))throw new Exception(entry.Name);
    invalid+=badCount;early+=badTimings;flightErrors+=badFlights;
    if(badOrder+badCount+badTimings+badFlights==0)passes++;
    else faults.Add(new {route.level,route.seed,badCount,minimum,badOrder,badTimings,badFlights});
}
var receipt=new {host="Managed .NET 10 presentation timeline probe",baseline,
    routeArchiveSHA256=Digest(archivePath),
    assemblySHA256=Digest(Path.Combine(output,"Assembly-CSharp.dll")),
    probeSHA256=Digest(Path.Combine(output,"ObstaclePlayback.cs")),
    passes,moves,samples=total,hz=24,invalid,placements,inChain,early,flightErrors,order453,witnesses,faults};
var report=JsonSerializer.Serialize(receipt,options);
File.WriteAllText(Path.Combine(output,"ObstaclePlayback.json"),report+Environment.NewLine);
Console.WriteLine(report);
if(!baseline && (passes!=150 || witnesses.Count!=1 || !order453.SequenceEqual(new[]{"crate","goldenegg","rainlight"})))
    throw new Exception("Playback validation failed.");

