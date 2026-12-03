#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
namespace HeartOfTheRain.Verification {
 // Doc 486: re-check the recorded play-throughs of the Turtle levels after the
 // chained-power refill rule changed. Verifies each current recording under the
 // live model; with HOTR_RECHECK_SOLVE=1 it re-solves each seed that no longer
 // reproduces and reports the new route next to the old one.
 public static class TurtleChainRecheck486 {
  static readonly int[] Levels={59,60,64,67,76,78,88,90,94,98,108,114,126,133,138,146};
  [Serializable] public class RouteRow {public int level,seed,budget,actions;public string source,status,error;public int failedAction=-1;}
  [Serializable] public class SolveRow {public int level,seed,budget,oldActions,newActions,oldMovesLeft,newMovesLeft;public string status,diagnostic;public CampaignReplay route;}
  [Serializable] public class Report {public string status,utc,mode;public List<RouteRow> routes=new List<RouteRow>();public List<SolveRow> solved=new List<SolveRow>();public List<string> errors=new List<string>();}
  static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
  static string LiveLevel(int n)=>Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C0"+(n>100?3:2)+"_L"+n.ToString("D3")+".json");
  static IEnumerable<(string source,CampaignReplay route)> Recordings(int n){
   var sets=new List<string>{"Verification/Campaign/Chapter2Reference/TurtleChainRecheck486/Routes.json"};
   if(n<=100){
    sets.Add("Verification/Campaign/Chapter2Draft/CheckedReplays.json");
    sets.Add("Verification/Campaign/Chapter2Draft/Level"+n.ToString("D3")+"DeviceReview/Native/CurrentReplays.json");
    sets.Add("Verification/Campaign/Chapter2Reference/LateModelReview/Replays.json");
    sets.Add("Verification/Campaign/Chapter2Draft/AssetReview074_100/GameplayReplays.json");
   }
   foreach(var rel in sets){var p=Path.Combine(Project,rel);if(!File.Exists(p))continue;var set=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(p));foreach(var r in set.runs??new CampaignReplay[0])if(r.level==n)yield return (rel,r);}
   if(n>100)foreach(var rel in new[]{"Verification/Campaign/Chapter3/Replays/Level"+n+".json","Verification/Campaign/Chapter3/PlayerReview/Build378Routes/Level"+n+".json"}){
    var p=Path.Combine(Project,rel);if(!File.Exists(p))continue;var r=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(p));if(r!=null&&r.level==n)yield return (rel,r);}
  }
  // Same rules as ChapterTwoReferenceSolver.Verify: restore after every move,
  // one move per action, and a win that clears every goal.
  static string Check(LevelData level,CampaignReplay replay,out int failed){
   failed=-1;
   try{
    var board=new BoardModel(level,(uint)replay.seed);
    for(int i=0;i<replay.actions.Length;i++){
     failed=i;int before=board.Moves;
     if(!CampaignReplayRules.Apply(board,replay.actions[i],out var turn,out var error))return error;
     if(board.Moves!=before-1)return "Action used a free or extra-cost move.";
     board=BoardModel.FromCheckpoint(level,board.Checkpoint());
    }
    failed=-1;
    if(board.Status!="Won"||board.Goals.Values.Any(v=>v!=0))return "Route ends without clearing every goal ("+board.Status+").";
    return null;
   }catch(Exception e){return e.GetType().Name+": "+e.Message;}
  }
  // Diagnostic: replay a route's taps/swaps under the live rule without the
  // fingerprint gate and log Turtles, goals and status after each move.
  public static void Trace(){
   var lines=new List<string>();
   try{
    int n=int.Parse(Environment.GetEnvironmentVariable("HOTR_RECHECK_TRACE_LEVEL"));
    var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Environment.GetEnvironmentVariable("HOTR_RECHECK_TRACE_ROUTE")));
    var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(LiveLevel(n)));var board=new BoardModel(level,(uint)route.seed);
    string State(){return "moves="+board.Moves+" status="+board.Status+" goals="+string.Join(",",board.Goals.OrderBy(g=>g.Key).Select(g=>g.Key+":"+g.Value))+" turtles="+string.Join(";",board.Pieces.Values.Where(p=>p.family=="millcart").Select(p=>p.id+"@"+p.x+","+p.y))+" exits="+string.Join(";",board.Exits.Select(k=>(k%level.columns)+","+(k/level.columns)))+" legalSwaps="+board.LegalSwaps().Count()+" powers="+board.Pieces.Values.Count(p=>p.family=="power");}
    lines.Add("start "+State());
    for(int i=0;i<route.actions.Length;i++){var a=route.actions[i];TurnResult t=a.kind=="tap"?board.Tap(a.ax,a.ay):board.Swap(a.ax,a.ay,a.bx,a.by);
     lines.Add("A"+i+" "+a.kind+" "+a.ax+","+a.ay+(a.kind=="swap"?">"+a.bx+","+a.by:"")+" accepted="+t.accepted+" reason="+t.reason+" chainRefills="+t.steps.Count(st=>st.kind=="gravity")+" rolls="+t.steps.Count(st=>st.turtleRoll!=null)+" exits="+t.steps.Count(st=>st.kind=="cartExit")+" | "+State());if(!t.accepted)break;}
   }catch(Exception e){lines.Add(e.ToString());}
   var folder=Path.Combine(Project,".runtime/ChainAudit/TurtleRecheck");Directory.CreateDirectory(folder);
   File.WriteAllLines(Path.Combine(folder,(Environment.GetEnvironmentVariable("HOTR_RECHECK_NAME")??"trace")+".txt"),lines);EditorApplication.Exit(0);
  }
  public static void Run(){
   bool solve=Environment.GetEnvironmentVariable("HOTR_RECHECK_SOLVE")=="1",solveAll=Environment.GetEnvironmentVariable("HOTR_RECHECK_SOLVE_ALL")=="1";
   int ms=int.TryParse(Environment.GetEnvironmentVariable("HOTR_RECHECK_MS"),out int m)?m:45000;
   var only=(Environment.GetEnvironmentVariable("HOTR_RECHECK_LEVELS")??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
   var r=new Report{utc=DateTime.UtcNow.ToString("o"),mode=solve?"verify+solve":"verify"};
   try{
    foreach(int n in only.Length>0?only:Levels){
     var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(LiveLevel(n)));
     var failedSeeds=new Dictionary<int,int>();
     foreach(var (source,route) in Recordings(n)){
      string error=Check(level,route,out int failed);
      if(error!=null&&failed==0&&error.Contains("differs before"))error=Check(RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(File.ReadAllText(LiveLevel(n)))),route,out failed)??null;
      r.routes.Add(new RouteRow{level=n,seed=route.seed,budget=route.budget,actions=route.actions.Length,source=source,status=error==null?"REPRODUCES":"DIVERGES",error=error,failedAction=error==null?-1:failed});
      if((error!=null||solveAll)&&!failedSeeds.ContainsKey(route.seed))failedSeeds[route.seed]=route.actions.Length;
     }
     var extra=(Environment.GetEnvironmentVariable("HOTR_RECHECK_SEEDS")??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse);
     foreach(int seed in extra)if(!failedSeeds.ContainsKey(seed))failedSeeds[seed]=0;
     if(!solve&&!solveAll)continue;
     foreach(var kv in failedSeeds){
      var row=new SolveRow{level=n,seed=kv.Key,budget=level.movesProposal,oldActions=kv.Value,oldMovesLeft=level.movesProposal-kv.Value};
      try{var route=ChapterTwoReferenceSolver.FindVerifiedRoute(level,kv.Key,ms,out string diagnostic);row.diagnostic=diagnostic;
       if(route==null)row.status="NO_ROUTE_FOUND";else{row.status="WON";row.route=route;row.newActions=route.actions.Length;row.newMovesLeft=level.movesProposal-route.actions.Length;}}
      catch(Exception e){row.status="SOLVER_ERROR";row.diagnostic=e.GetType().Name+": "+e.Message;}
      r.solved.Add(row);
     }
    }
    r.status=r.solved.Any(s=>s.status!="WON")?"RECHECK_NEEDS_ATTENTION":"RECHECK_DONE";
   }catch(Exception e){r.status="FAIL";r.errors.Add(e.ToString());}
   var folder=Path.Combine(Project,".runtime/ChainAudit/TurtleRecheck");Directory.CreateDirectory(folder);
   File.WriteAllText(Path.Combine(folder,(Environment.GetEnvironmentVariable("HOTR_RECHECK_NAME")??"report")+".json"),JsonUtility.ToJson(r,true));
   Debug.Log("TURTLE_RECHECK "+r.status+" routes="+r.routes.Count+" diverging="+r.routes.Count(x=>x.status!="REPRODUCES")+" solved="+r.solved.Count);
   EditorApplication.Exit(r.status=="FAIL"?1:0);
  }
 }
}
#endif
