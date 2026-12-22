// Seek a no-item solution to L431 on a normal attempt seed. Fixed prefixes and search
// never count toward the separate 60-attempt difficulty sample.
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.IO.Compression;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.Verification;
var root=args[0];
var work=args[1];
var options=new JsonSerializerOptions{IncludeFields=true};
var path=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C09_L431.json");
var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(path),options);
var dest=Path.Combine(work,"Inputs500/Level431.json");
var starts=new List<(string id,double merit,ReplayMove[] moves)>();
using var archive=ZipFile.OpenRead(Path.Combine(root,"Verification/Campaign/SeekerReview/Routes/VerifiedRoutes.zip"));
foreach(var entry in archive.Entries.Where(x=>x.Name.StartsWith("Level431"))){
    using var stream=entry.Open();
    var route=JsonSerializer.Deserialize<CampaignReplay>(stream,options);
    for(int i=0;i<850;i++){
        var id=Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes("candidate425/431/"+entry.Name+"/"+i)).AsSpan(0,16));
        var b=new BoardModel(level,ProfileService.AttemptSeed(id));
        var moves=new List<ReplayMove>();
        double best=-999;
        foreach(var m in route.actions.Take(12)){
           var before=CampaignReplayRules.Fingerprint(b);
           var t=m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
           if(!t.accepted)break;
           moves.Add(new ReplayMove{kind=m.kind,ax=m.ax,ay=m.ay,bx=m.bx,by=m.by,before=before,after=CampaignReplayRules.Fingerprint(b)});
           if(b.Turn<1)continue;
           double pulse=b.Pieces.Values.Sum(p=>p.family!="power"?0:p.power==7?10:p.power==21?4:2);
           double pair=0;
           foreach(var p in b.Pieces.Values.Where(p=>p.family=="power")){
             foreach(var q in new[]{b.At(p.x+1,p.y),b.At(p.x,p.y+1)})if(q?.family=="power")pair=Math.Max(pair,(p.power==7||q.power==7)?24:4);
           }
           double score=(80-b.Goals["sword"])*1.5+(54-b.Goals["snow"])*2+(.8*pulse)+pair+(20-(b.Snapshot().snowmanCells?.Length??0))*.85-5*b.Turn;
           if(score>best){
            starts.Add((id,score,moves.ToArray()));best=score;
           }
        }
        if(i%50==0&&File.Exists(dest))return 0;
    }
}
var ranked=starts.OrderByDescending(c=>c.merit).DistinctBy(x=>x.id).Take(100).ToArray();
object gate=new object();
int win=0;
Parallel.ForEach(Enumerable.Range(0,ranked.Length),new ParallelOptions{MaxDegreeOfParallelism=2},(i,loop)=>{
 if(Volatile.Read(ref win)!=0){loop.Stop();return;}
 var prefix=ranked[i];
 uint seed=ProfileService.AttemptSeed(prefix.id);
 var board=new BoardModel(level,seed);
 foreach(var m in prefix.moves)if(!CampaignReplayRules.Apply(board,m,out _,out var detail))throw new InvalidDataException(detail);
 int width=new[]{7,4,9,5}[i%4];
 var suffix=ChapterTwoReferenceSolver.FindDeviceClear(board,11000,width,18);
 Console.WriteLine($"Case {i}, merit {prefix.merit:F1}, prefix {prefix.moves.Length}, width {width}, success {suffix!=null}");
 if(suffix==null)return;
 var full=prefix.moves.Concat(suffix).ToArray();
 var b=new BoardModel(level,seed);
 foreach(var m in full)if(!CampaignReplayRules.Apply(b,m,out _,out var message))throw new InvalidDataException(message);
 b.Validate();
 if(b.Status!="Won" || b.Moves<0 || b.Turn+b.Moves!=level.movesProposal)throw new InvalidDataException("431");
 lock(gate){
  if(!File.Exists(dest)){
   var payload=new{level=431,seed=unchecked((int)seed),budget=level.movesProposal,attempt=prefix.id,source="search",prefix=prefix.moves.Length,remaining=b.Moves,expectedStatus="Won",actions=full};
   File.WriteAllText(dest+".tmp",JsonSerializer.Serialize(payload,options));
   File.Move(dest+".tmp",dest);
  }
  win=1;
 }
 loop.Stop();
});
return File.Exists(dest)?0:1;