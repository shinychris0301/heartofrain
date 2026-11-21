#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
 public static class LevelSeventeenRam424Verification {
  [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
  [Serializable] public sealed class Row {public int moves,crates,ghosts,boxes;}
  [Serializable] sealed class Route {public Move[] path;}
  [Serializable] sealed class Report {
   public string status="INITIALIZING",error="";public int checks,engineErrors,gpuSamples,routeActions,routeMovesLeft,released,cratesRemoved,reinforcements,maxGhostsInTurn;
   public Row postRam,referenceFirst;public List<Row> actions=new List<Row>();
  }
  static Report r;static uint seed;static string Output=>Environment.GetEnvironmentVariable("HOTR_REVIEW424_NATIVE_OUTPUT");
  static void Need(bool value,string why){r.checks++;if(!value)throw new InvalidOperationException(why);}
  static void Log(string m,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)r.engineErrors++;}
  static Row State(BoardModel b)=>new Row{moves=b.Moves,crates=b.Goals["crate"],ghosts=b.Goals["ghost"],boxes=b.Pieces.Values.Count(p=>p.family=="ghostbox")};
  static TurnResult Apply(BoardModel b,Move m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
  static IEnumerable<Move> Options(BoardModel b){foreach(var p in b.Pieces.Values.Where(p=>p.family=="power"))yield return new Move{kind="tap",ax=p.x,ay=p.y};foreach(var s in b.LegalSwaps())yield return new Move{kind="swap",ax=s[0].x,ay=s[0].y,bx=s[1].x,by=s[1].y};}
  static BoardModel AfterRam(LevelData level){var b=new BoardModel(level,seed);var result=b.Tap(4,7);if(!result.accepted)throw new InvalidOperationException("Guided Ram target rejected");return b;}
  static List<Move> Find(LevelData level){
   for(int trial=0;trial<6;trial++){var b=AfterRam(level);var random=new System.Random(424017+trial);var path=new List<Move>();
    while(b.Status=="Playing"&&path.Count<30){Move best=null;double bestScore=double.NegativeInfinity;var cp=b.Checkpoint();foreach(var move in Options(b)){var test=BoardModel.FromCheckpoint(level,cp);var turn=Apply(test,move);if(!turn.accepted||test.Status=="Engine fault"||test.Status=="Resolution limit"||test.Status=="No legal moves")continue;
     double value=(20-test.Goals["crate"])*120+(36-test.Goals["ghost"])*70+test.Pieces.Values.Count(p=>p.family=="power")*16-test.Pieces.Values.Where(p=>p.family=="crate").Sum(p=>p.hp)*6+random.NextDouble()*(trial%2==0?1:25);if(test.Status=="Won")value+=100000;if(value>bestScore){best=move;bestScore=value;}
    }if(best==null)break;Apply(b,best);path.Add(best);}if(b.Status=="Won")return path;
   }throw new InvalidOperationException("No bounded ordinary clear");
  }
  public static void FindOpeningSeed(){Directory.CreateDirectory(Output);var level=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset").levels[16].text);for(uint n=36002;n<37002;n++){var b=new BoardModel(level,n);var t=b.Tap(4,7);if(t.accepted&&b.Goals["crate"]==20&&b.Goals["ghost"]==36&&b.Pieces.Count==90&&b.LegalSwaps().Count>0){File.WriteAllText(Path.Combine(Output,"OpeningSeed.txt"),n.ToString());EditorApplication.Exit(0);return;}}EditorApplication.Exit(1);}
  static void Opening(LevelData level,M46Assets assets){
   var b=new BoardModel(level,seed);b.ValidateCampaignOpening();Need(b.Active.Count==90&&level.columns==9&&level.rows==10&&b.Moves==30,"Reference geometry and move count");Need(b.Goals["crate"]==29&&b.Goals["ghost"]==36&&b.Pieces.Count==72&&b.Pieces.Values.Count(p=>p.family=="ghostbox")==25,"Reference opening goals, emitters and eighteen empty cells");Need(level.initialTiles.All(t=>b.At(t.x,t.y).family=="gem"&&b.At(t.x,t.y).color==t.color),"All eighteen visible colors survive palette repair");Need(b.Pieces.Values.Count(p=>p.family=="crate"&&p.hp==2)==20&&Enumerable.Range(0,9).All(x=>b.At(x,7).hp==1),"Nine plain row crates and twenty reinforced lower crates");
   Need(b.GuidedOpeningRamPending&&!b.Tap(4,6).accepted&&!b.Swap(0,9,1,9).accepted,"Wrong target and ordinary moves cannot bypass free Ram");var stock=new BoosterInventory();Need(!b.UseBooster(BoosterKind.Ram,4,7,stock).accepted&&stock.ram==3,"Pending tutorial cannot charge player inventory");
   var pending=b.Checkpoint();var restored=BoardModel.FromCheckpoint(level,pending);Need(restored.GuidedOpeningRamPending,"Pending guide survives checkpoint restore");
   var turn=b.Tap(4,7);Need(turn.accepted&&turn.steps.Any(s=>s.booster!=null&&s.booster.kind==BoosterKind.Ram),"Correct target plays the approved row-clearing Ram");r.postRam=State(b);Need(b.Moves==30&&b.Goals["crate"]==20&&b.Goals["ghost"]==36&&b.Pieces.Count==90&&b.LegalSwaps().Count>0,"Free Ram refills a playable board at 30/C20/G36; actual "+JsonUtility.ToJson(r.postRam));Need(stock.ram==3&&!b.OpeningRamPending,"Free Ram is one-shot with no stock cost");Need(turn.steps.Sum(s=>s.removed.Count(v=>v.piece.family=="crate"))==9,"Exactly nine plain row crates removed");r.cratesRemoved=9;
   var cp=b.Checkpoint();restored=BoardModel.FromCheckpoint(level,cp);Need(!restored.UseFreeOpeningRam().accepted&&JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(cp),"Restored checkpoint rejects a second free Ram");
   var old=Resources.Load<TextAsset>("HOTR_LegacyLevels424/C01_L017");var prior=VersionedLevel117.Resolve(assets,17,ProfileJson.Hash(old.text));Need(!prior.guidedOpeningRam&&prior.ghostReleaseLimitPerTurn==0&&JsonUtility.ToJson(prior)==JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(old.text)),"Exact prior automatic/single-layer/capped definition retained");Need(VersionedLevel117.ResolveGraphics(assets,17,ProfileJson.Hash(old.text))==null,"Same physical geometry retains current graphics for old definition");
   var hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);var probe=new BoardModel(level,seed);var step=new BoardStep{before=probe.Snapshot()};foreach(var box in probe.Pieces.Values.Where(p=>p.family=="ghostbox").Take(10).ToArray())hit.Invoke(probe,new object[]{box,step,.1f,"unique-"+box.id,true,-1});Need(probe.Goals["ghost"]==26,"A real ten-emitter contact batch is not capped at six");
  }
  static void Validate(BoardModel b,TurnResult result){
   Need(result.accepted,"Ordinary command accepted");b.Validate();Need(b.Pieces.Count==90&&b.Pieces.Values.All(p=>b.Inside(p.x,p.y)),"No empty or outside active cells after each command");Need(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>RegularTiles402.Contains(p.color)),"Only four approved regular tile colors");int ghosts=result.steps.Sum(s=>s.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount));r.released+=ghosts;r.maxGhostsInTurn=Math.Max(r.maxGhostsInTurn,ghosts);r.cratesRemoved+=result.steps.Sum(s=>s.removed.Count(v=>v.piece.family=="crate"));r.reinforcements+=result.steps.Sum(s=>s.damage.Count(d=>d.family=="crate"&&d.beforeHP==2&&d.afterHP==1));
   var cp=b.Checkpoint();Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,cp).Checkpoint())==JsonUtility.ToJson(cp),"Each action restores exactly with free Ram receipt intact");var view=new BoardPresentation{columns=9,rows=10};float start=0;foreach(var step in BoardPlayback.Build(result.steps,b.Level)){view.Add(step,start);for(float age=0;age<step.duration;age+=.1f){var goals=view.DisplayGoals(step,step.before,age);Need(goals.Length==2&&goals[0].family=="crate"&&goals[1].family=="ghost"&&goals.All(g=>g.count>=0),"Crate/spirit goal order and nonnegative counters");var draws=view.Sample(step,step.before,start+age,start);Need(!draws.Any(d=>d.key=="tile0"||d.key=="tile3"),"No removed regular tile drawings");}start+=step.duration;}r.actions.Add(State(b));
  }
  static void GPU(M46Assets assets){
   var root=new GameObject("Level17 body GPU probe");var camObject=new GameObject("Level17 GPU camera");var cam=camObject.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=1.7f;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;var target=new RenderTexture(384,256,0,RenderTextureFormat.ARGB32);cam.targetTexture=target;var sprites=new List<Sprite>();
   try{int index=0;foreach(var key in new[]{"crate_1","crate_2","ghostbox_1"}){var binding=assets.bodies.Single(x=>x.key==key);var texture=Resources.Load<Texture2D>(binding.resource);Need(texture!=null,"Approved body texture loads: "+key);var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),texture.width);sprites.Add(sprite);var node=new GameObject(key);node.transform.SetParent(root.transform,false);node.transform.localPosition=new Vector3((index++-1)*1.35f,0,0);node.AddComponent<SpriteRenderer>().sprite=sprite;}
    cam.Render();var prior=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(384,256,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,384,256),0,0);image.Apply();RenderTexture.active=prior;File.WriteAllBytes(Path.Combine(Output,"NativeObstacleStages.png"),image.EncodeToPNG());foreach(float x in new[]{-1.35f,0,1.35f}){var p=cam.WorldToScreenPoint(new Vector3(x,0));Need(image.GetPixel(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y)).a>.5f,"GPU obstacle center is opaque");r.gpuSamples++;}UnityEngine.Object.DestroyImmediate(image);
   }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(camObject);foreach(var s in sprites)UnityEngine.Object.DestroyImmediate(s);target.Release();UnityEngine.Object.DestroyImmediate(target);}
  }
  public static void Run(){Directory.CreateDirectory(Output);r=new Report();Application.logMessageReceived+=Log;int exit=1;try{var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var level=JsonUtility.FromJson<LevelData>(assets.levels[16].text);seed=(uint)level.tileSeed;Opening(level,assets);GPU(assets);var path=Find(level);var first=AfterRam(level);Apply(first,path[0]);r.referenceFirst=State(first);var b=AfterRam(level);foreach(var move in path){Validate(b,Apply(b,move));r.routeActions++;}Need(b.Status=="Won"&&r.released==36&&r.cratesRemoved==29&&r.reinforcements==20,"Whole clear collects 36 spirits, removes 29 crates and exposes twenty reinforcement stages exactly once");Need(r.engineErrors==0,"No native engine errors");r.routeMovesLeft=b.Moves;File.WriteAllText(Path.Combine(Output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=path.ToArray()},true));r.status="PASS_LEVEL17_NATIVE424";exit=0;}catch(Exception e){r.status="FAIL_LEVEL17_NATIVE424";r.error=e.ToString();}File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);}
 }
}
#endif
