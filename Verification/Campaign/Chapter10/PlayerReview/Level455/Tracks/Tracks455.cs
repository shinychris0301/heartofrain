using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.M47;

var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
var path=Path.Combine(root,"Verification/Campaign/Chapter10");
var levelFile=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L455.json");
var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(levelFile),options);
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Check(bool ok,string detail) {if(!ok) throw new InvalidDataException(detail);}
float Seconds(Type type,string field,float fallback)
{
    var timing=type.GetField(field,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
    return timing?.IsLiteral==true ? (float)timing.GetRawConstantValue() : fallback;
}
float reservation=Seconds(typeof(BoardPlayback),"BlueprintRollTime",.40f);
float winding=Seconds(typeof(BoardPresentation),"RollInSeconds",.19f);
var workerGeometry=PlaybackPreparationJob79.CaptureGeometry(PlaybackPreparationJob79.CaptureGeometry(level));
int workerMatches=0;
var results=new List<object>();
var contacts=new List<object>();
int earlyContacts=0,underPaperContacts=0;
int opened=0, later=0, pending=0, early=0,underPaper=0;
void Probe(string source,uint seed,IEnumerable<string> commands)
{
    var model=new BoardModel(level,seed);
    foreach(var cmd in commands)
    {
        int[] m=cmd[1..].Split(',').Select(int.Parse).ToArray();
        var action=cmd[0]=='s'?model.Swap(m[0],m[1],m[2],m[3]):model.Tap(m[0],m[1]);
        Check(action.accepted,source+": "+cmd);
        var reveal=action.steps.FirstOrDefault(s=>s.winterChanges?.Any(c=>c.kind=="unroll")==true);
        if(reveal==null) continue;
        var tracks=reveal.after.pieces.Where(p=>p.family=="emerald" && p.IsAnchor).ToArray();
        Check(tracks.Length==10 && tracks.All(p=>p.coverHP==2) && tracks.Sum(p=>p.hp)==34,"Sleeve or tip already damaged");
        Check(!reveal.damage.Any(d=>d.family=="emerald"||d.family=="camera"),"Unpinning wave damaged track or Camera");
        Check(reveal.after.goals.Single(g=>g.family=="emerald").count==10,"Emerald counter");
        float start=0, first=999, roll=-1;
        string activation=""; int row=-1;
        var raw=action.steps.SelectMany(s=>s.damage).Select(d=>(d.id,d.time)).ToArray();
        var playback=BoardPlayback.Build(action.steps,level);
        var worker=BoardPlayback.BuildDetached(action.steps,workerGeometry,false);
        Check(raw.SequenceEqual(action.steps.SelectMany(s=>s.damage).Select(d=>(d.id,d.time))),"Playback changed a model contact");
        Check(playback.Select(s=>s.duration).SequenceEqual(worker.Select(s=>s.duration)) &&
              playback.SelectMany(s=>s.damage).Select(d=>(d.id,d.time)).SequenceEqual(
                worker.SelectMany(s=>s.damage).Select(d=>(d.id,d.time))), "Worker impact times differ");
        workerMatches++;
        foreach(var step in playback)
        {
            if(step.winterChanges!=null)foreach(var e in step.winterChanges.Where(e=>e.kind=="unroll"))roll=start+e.time;
            if(step.playbackTracks!=null && step.winterChanges?.Any(c=>c.kind=="unroll")==true)
            foreach(var tr in step.playbackTracks)
            {
                var s=tr.Shown;
                foreach(var d in s.damage.Where(d=>d.family is "emerald" or "camera" or "syrupbottle"))
                {
                    float at=start+BoardPlayback.TrackTime(tr,d.time);
                    bool within=at+.0005f<roll+reservation;
                    bool duringWinding=at+.0005f<roll+winding;
                    if(within)earlyContacts++;
                    if(duringWinding)underPaperContacts++;
                    contacts.Add(new{source,seed,turn=model.Turn,inputs=commands.Take(model.Turn).ToArray(),
                        d.family,d.id,d.x,d.y,d.activation,parent=s.triggerOriginId,
                        sources=s.removed.Where(r=>r.cause=="source").Select(r=>r.piece.id).ToArray(),
                        kind=s.powerPlan?.kind,begins=start+tr.start,roll,at,delta=at-roll,within,duringWinding});
                }
            }
            foreach(var d in step.damage.Where(d=>d.family=="emerald"))
                if(first>start+d.time){first=start+d.time;activation=d.activation;row=level.rows-1-d.y;}
            start+=step.duration;
        }
        Check(roll>=0,"Missing presentation roll");
        opened++;
        bool touched=first<999;
        if(touched)later++;
        if(touched && first+0.001f<roll+reservation)early++;
        if(touched && first+0.001f<roll+winding)underPaper++;
        results.Add(new {source,seed,turn=model.Turn,cmd,kind=reveal.kind,power=reveal.powerPlan?.kind,
            pinsBefore=reveal.before.blueprintPins.Length,roll,first=touched?(float?)first:null,activation,row,
            finalCovers=model.Pieces.Values.Where(p=>p.family=="emerald" && p.IsAnchor).Sum(p=>p.coverHP),
            finalTargets=model.Goals["emerald"]});
        return;
    }
    pending++;
}
using(var archive=ZipFile.OpenRead(Path.Combine(path,"WinningReplays.zip")))
foreach(var e in archive.Entries.Where(x=>x.Name.StartsWith("Level455")))
{
    using var stream=e.Open();
    var route=JsonSerializer.Deserialize<CampaignReplay>(stream,options);
    Probe(e.Name,(uint)route.seed,route.actions.Select(m=>m.kind=="swap"?$"s{m.ax},{m.ay},{m.bx},{m.by}":$"t{m.ax},{m.ay}"));
}
using(var archive=ZipFile.OpenRead(Path.Combine(path,"PlayerReview/DifficultyTrials.zip")))
{
    using var stream=archive.GetEntry("Level455.json").Open();
    using var doc=JsonDocument.Parse(stream);
    int trial=0;
    foreach(var t in doc.RootElement.GetProperty("trials").EnumerateArray())
       Probe("trial"+trial++,t.GetProperty("seed").GetUInt32(),t.GetProperty("inputs").EnumerateArray().Select(c=>c.GetString()));
}
var receipt=new {host="Managed board and playback clock, no rendered frames",opened,later,pending,early,underPaper,reservation,winding,
    policySha256=Hash(Path.Combine(output,"Tracks455.cs")),levelSha256=Hash(levelFile),
    assemblySha256=Hash(Path.Combine(output,"Assembly-CSharp.dll")),
    primarySha256=Hash(Path.Combine(path,"WinningReplays.zip")),trialsSha256=Hash(Path.Combine(path,"PlayerReview/DifficultyTrials.zip")),
    earlyContacts,underPaperContacts,workerMatches,contacts,results};
File.WriteAllText(Path.Combine(output,"Tracks.json"),JsonSerializer.Serialize(receipt,options)+"\n");
Check(opened==183 && workerMatches==183 && later==72 && contacts.Count==20,"Changed model sequence or missing replay");
if(args.Length<3 || args[2]!="baseline")
    Check(underPaperContacts==0 && underPaper==0,"Follow-up damage started behind the paper");
Console.WriteLine($"Child contacts in release wave={contacts.Count}, before winding completes={underPaperContacts}, within reserved time={earlyContacts}");
Console.WriteLine($"455  opened={opened} laterHits={later} closed={pending} withinReservation={early} beforePaperClears={underPaper}");
