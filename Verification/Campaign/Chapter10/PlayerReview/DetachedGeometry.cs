using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;

// Check the two copies made by GameplayStartupPreparation79 and the worker.
string root=args[0], output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
string Digest(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
var path=Path.Combine(root,"Verification/Campaign/Chapter10/WinningReplays.zip");
using var archive=ZipFile.OpenRead(path);
int routes=0,commands=0,swaps=0,matchedTracks=0,matchedFalls=0,matchedFlights=0;
int sheets=0,covered=0,excluded=0,reveals=0,petals=0,changes=0,rolls=0;
foreach(var entry in archive.Entries)
{
    using var input=entry.Open();
    var route=JsonSerializer.Deserialize<CampaignReplay>(input,options);
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{route.level}.json")),options);
    var b=new BoardModel(level,(uint)route.seed);
    void Assert(bool ok,string detail) {
        if(!ok)throw new InvalidDataException($"L{route.level}, seed {route.seed}, turn {b.Turn}, {detail}");
    }
    var handoff=PlaybackPreparationJob79.CaptureGeometry(level);
    var detached=PlaybackPreparationJob79.CaptureGeometry(handoff);
    foreach(var copy in new[]{handoff,detached}){
        Assert(copy.IsChapterTen && copy.IsRewardRound==level.IsRewardRound &&
               copy.UsesTurtleRoll==level.UsesTurtleRoll && copy.UsesTopFedGapPresentation==level.UsesTopFedGapPresentation,
               "Playback lost a campaign flag");
        Assert((level.blueprints?.Length??0)==(copy.blueprints?.Length??0),"Sheet count");
        if(level.blueprints==null) continue;
        for(int i=0;i<level.blueprints.Length;i++){
            var orig=level.blueprints[i]; var item=copy.blueprints[i];
            Assert(!ReferenceEquals(orig,item) && (orig.cells==null || !ReferenceEquals(orig.cells,item.cells)),"Sheet copied by reference");
            if(copy==detached && route.seed==level.tileSeed)sheets++;
            for(int y=0;y<level.rows;y++)
            for(int x=0;x<level.columns;x++){
                bool inside=orig.Contains(x,y);
                Assert(inside==item.Contains(x,y),"Incorrect sheet footprint");
                if(copy==detached && route.seed==level.tileSeed){
                    if(inside)covered++;
                    else if(x>=orig.x&&x<orig.x+orig.width&&y>=orig.y&&y<orig.y+orig.height)excluded++;
                }
            }
        }
    }
    foreach(var move in route.actions) {
        if(!CampaignReplayRules.Apply(b,move,out var turn,out string err))throw new Exception(err);
        commands++;
        if(PlaybackPreparationJob79.TryCreatePureSwapPrefix(turn.steps,out _))swaps++;
        var normal=BoardPlayback.Build(turn.steps,level);
        var worker=BoardPlayback.BuildDetached(turn.steps,detached,false);
        Assert(normal.Count==worker.Count,"Step count");
        for(int i=0;i<normal.Count;i++) {
            var a=normal[i];var c=worker[i];
            Assert(a.kind==c.kind && a.duration==c.duration,"Phase clock");
            Assert(a.motion.Select(m=>(m.id,m.fromX,m.fromY,m.toX,m.toY,m.delay,m.seconds,m.landing,m.spawned))
                .SequenceEqual(c.motion.Select(m=>(m.id,m.fromX,m.fromY,m.toX,m.toY,m.delay,m.seconds,m.landing,m.spawned))),"Fall motion");
            matchedFalls+=a.motion.Count;
            Assert(a.collections.Select(f=>(f.family,f.x,f.y,f.launch,f.arrival))
                .SequenceEqual(c.collections.Select(f=>(f.family,f.x,f.y,f.launch,f.arrival))),"Collection flight");
            matchedFlights+=a.collections.Count;
            if(a.playbackTracks!=null) {
                Assert(a.playbackTracks.Select(t=>(t.start,t.holdAt,t.holdFor,t.leadIn,t.windup))
                    .SequenceEqual(c.playbackTracks.Select(t=>(t.start,t.holdAt,t.holdFor,t.leadIn,t.windup))),"Power track");
                matchedTracks+=a.playbackTracks.Count;
                if(level.globalLevel==480)rolls+=a.playbackTracks.Count(t=>t.Shown.turtleRoll!=null);
            }
            if(a.petalChanges!=null) {
                Assert(a.petalChanges.Select(t=>(t.x,t.y,t.placed,t.swept,t.time))
                    .SequenceEqual(c.petalChanges.Select(t=>(t.x,t.y,t.placed,t.swept,t.time))),"Petal timeline");
                petals+=c.petalChanges.Count;
            }
            if(a.winterChanges!=null) {
                Assert(a.winterChanges.Select(t=>(t.x,t.y,t.kind,t.sheet,t.time))
                    .SequenceEqual(c.winterChanges.Select(t=>(t.x,t.y,t.kind,t.sheet,t.time))),"Snow or Blueprint timeline");
                changes+=c.winterChanges.Count;
                reveals+=c.winterChanges.Count(t=>t.kind=="unroll");
            }
        }
    }
    Assert(b.Status=="Won","Expected winning route");
    routes++;
}
if(routes!=150||commands!=2165||swaps==0||sheets!=11||excluded==0||reveals!=33||petals==0)
    throw new Exception($"Missing geometry coverage {routes}/{commands}/{swaps}/{sheets}/{excluded}/{reveals}/{petals}");
var receipt=new {host="Managed .NET 10 using Assembly-CSharp.dll",routes,commands,swaps,
    matchedTracks,matchedFalls,matchedFlights,sheets,covered,excluded,reveals,petals,changes,level480Rolls=rolls,
    routeArchiveSHA256=Digest(path),assemblySHA256=Digest(Path.Combine(output,"Assembly-CSharp.dll")),
    probeSHA256=Digest(Path.Combine(output,"DetachedGeometry.cs"))};
var report=JsonSerializer.Serialize(receipt,options);
File.WriteAllText(Path.Combine(output,"DetachedGeometry.json"),report+Environment.NewLine);
Console.WriteLine(report);

