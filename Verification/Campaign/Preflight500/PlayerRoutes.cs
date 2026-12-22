// Make a second, player-seeded route set for the live GameplayScreen.
// Use visible-board wins first. Any look-ahead on a losing trial is a separate solvability test only.
using System.Text.Json;
using System.Text.Json.Serialization;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.Verification;
var root=args[0];
var work=args[1];
var trials=Path.Combine(work,"Difficulty","Trials-0-30");
var dest=Path.Combine(work,"Inputs500");
Directory.CreateDirectory(dest);
var options=new JsonSerializerOptions{IncludeFields=true,NumberHandling=JsonNumberHandling.AllowReadingFromString};
void Check(bool ok,string label){if(!ok)throw new InvalidDataException(label);}
ReplayMove Parse(string action) {
 var p=action[1..].Split(',').Select(int.Parse).ToArray();
 return new ReplayMove{kind=p.Length==2?"tap":"swap",ax=p[0],ay=p[1],bx=p.Length==2?0:p[2],by=p.Length==2?0:p[3]};
}
bool Produce(int n,string output,string study){
 var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:00}_L{n:000}.json")),options);
 var trials=JsonSerializer.Deserialize<Batch>(File.ReadAllText(study),options).trials;
 Check(trials.Length==60&&trials.All(x=>x.error==null),"trial exception "+n);
 (BoardModel b,List<ReplayMove> moves,Lessons tips) Play(Trial t,int len,ReplayMove[] suffix=null){
   uint seed=ProfileService.AttemptSeed(t.attemptId);
   Check(t.seed==seed,"Seed "+n);
   var board=new BoardModel(level,seed);
   board.ValidateCampaignOpening();
   var moves=new List<ReplayMove>();
   var guidance=new Lessons(board);
   var tool=board.OpeningHammerPending?new ReplayMove{kind="hammer",ax=level.freeOpeningHammerX,ay=level.freeOpeningHammerY}
     :board.OpeningAxePending?new ReplayMove{kind="axe",ax=level.freeOpeningAxeColumn,ay=5}
     :board.OpeningRamPending?new ReplayMove{kind="ram",ax=4,ay=level.freeOpeningRamRow}
     :board.OpeningAtlasPending?new ReplayMove{kind="atlas"}:null;
   var steps=t.inputs.Take(len).Select(Parse).Concat(suffix??Array.Empty<ReplayMove>());
   if(tool!=null)steps=steps.Prepend(tool);
   foreach(var move in steps){
      if(guidance.Guide() is {} g)
        Check(g.x==move.ax&&g.y==move.ay&&(move.kind=="tap"?g.x==g.u&&g.y==g.v:g.u==move.bx&&g.v==move.by),"Lesson "+n);
      move.before=CampaignReplayRules.Fingerprint(board);
      Check(board.Status=="Playing","Premature terminal "+n);
      var r=move.kind switch {
         "swap"=>board.Swap(move.ax,move.ay,move.bx,move.by),"tap"=>board.Tap(move.ax,move.ay),
         "hammer"=>board.UseFreeOpeningHammer(move.ax,move.ay),"ram"=>board.UseFreeOpeningRam(),
         "atlas"=>board.UseFreeOpeningAtlas(),"axe"=>board.UseFreeOpeningAxe(),_=>throw new InvalidDataException()};
      Check(r.accepted,"Rejected "+n+" "+r.reason);
      board.Validate(); guidance.Next(r);
      move.after=CampaignReplayRules.Fingerprint(board);
      moves.Add(move);
   }
   return(board,moves,guidance);
 }
 bool Save(Trial t,int len,ReplayMove[] more=null){
   var r=Play(t,len,more);
   Check(r.b.Status=="Won"&&r.b.Turn+r.b.Moves==level.movesProposal&&r.b.Moves>=0,"No win "+n);
   var payload=new{level=n,seed=unchecked((int)t.seed),budget=level.movesProposal,attempt=t.attemptId,
       source=more==null?"visible":"search",prefix=len,remaining=r.b.Moves,expectedStatus="Won",actions=r.moves};
   File.WriteAllText(output+".tmp",JsonSerializer.Serialize(payload,options));
   File.Move(output+".tmp",output);
   Console.WriteLine($"L{n} {payload.source} {len}+{more?.Length??0} inputs");
   return true;
 }
 var winner=trials.Where(t=>t.status=="Won").OrderByDescending(t=>t.pairs.Count>0).ThenByDescending(t=>t.movesLeft).ThenByDescending(t=>t.pairs.Count).FirstOrDefault();
 if(winner!=null)return Save(winner,winner.inputs.Length);
 var best=trials.OrderBy(t=>t.objectives.Values.Sum()).ThenByDescending(t=>t.pairs.Count).DistinctBy(t=>t.seed).Take(12).ToArray();
 int scale=int.Parse(args[2]);
 foreach(var row in new[]{(5,3,14,2),(9,4,16,2),(99,5,17,5),(99,8,22,10)})
 foreach(var t in best.Take(row.Item4)){
   int len=Math.Max(3,t.inputs.Length-row.Item1);
   var r=Play(t,len);
   if(r.tips.Guide()!=null || r.b.Status!="Playing")continue;
   var suffix=ChapterTwoReferenceSolver.FindDeviceClear(r.b,scale*(row.Item1<6?1300:row.Item1==9?2250:7200),row.Item2,row.Item3);
   if(suffix!=null)return Save(t,len,suffix);
 }
 return false;
}
int[] allowed=args.Length>3?args[3].Split(',').Select(int.Parse).ToArray():Enumerable.Range(1,500).ToArray();
var failed=new HashSet<int>();
var deadline=DateTime.UtcNow.AddMinutes(75);
while(true){
 var missing=allowed.Where(n=>!failed.Contains(n)&&!File.Exists(Path.Combine(dest,$"Level{n:000}.json"))).ToArray();
 if(missing.Length==0)break;
 var next=missing.Select(n=>(n,path:Path.Combine(trials,"Level"+n+".json"))).FirstOrDefault(x=>File.Exists(x.path)&&File.GetLastWriteTimeUtc(x.path)<DateTime.UtcNow.AddSeconds(-1));
 if(next.n==0){if(DateTime.UtcNow>deadline)throw new TimeoutException();Thread.Sleep(2500);continue;}
 if(!Produce(next.n,Path.Combine(dest,$"Level{next.n:000}.json"),next.path)){failed.Add(next.n);Console.WriteLine("Unsolved "+next.n);}
}
return failed.Count==0?0:1;
#pragma warning disable CS0649
class Batch{public Trial[] trials;}
class Trial{public string status,attemptId,error;public uint seed;public string[] inputs;public int movesLeft;public Dictionary<int,string> pairs;public Dictionary<string,int> objectives;}
