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
using HeartOfTheRain.App.PreLevel;

namespace HeartOfTheRain.Verification {
 public static class LevelSixteenSpirit423Verification {
  [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
  [Serializable] public sealed class Row {public int moves,ghosts,boxes;}
  [Serializable] sealed class Route {public Move[] path;}
  [Serializable] sealed class Report {
   public string status="INITIALIZING",error="";
   public int checks,engineErrors,gpuSamples,routeActions,routeMovesLeft,released,boxesRemoved,maxGhostsInTurn,aidedFirstGhosts;
   public Row referenceFirst;public List<Row> actions=new List<Row>();
  }
  static Report r;static uint seed;static string Output=>Environment.GetEnvironmentVariable("HOTR_REVIEW423_NATIVE_OUTPUT");
  static void Need(bool value,string why){r.checks++;if(!value)throw new InvalidOperationException(why);}
  static Row State(BoardModel b)=>new Row{moves=b.Moves,ghosts=b.Goals["ghost"],boxes=b.Pieces.Values.Count(p=>p.family=="ghostbox")};
  static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)r.engineErrors++;}
  static TurnResult Apply(BoardModel b,Move m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
  static IEnumerable<Move> Options(BoardModel b){foreach(var p in b.Pieces.Values.Where(p=>p.family=="power"))yield return new Move{kind="tap",ax=p.x,ay=p.y};foreach(var s in b.LegalSwaps())yield return new Move{kind="swap",ax=s[0].x,ay=s[0].y,bx=s[1].x,by=s[1].y};}
  static List<Move> Find(LevelData level){
   for(int trial=0;trial<4;trial++){var b=new BoardModel(level,seed);var random=new System.Random(423016+trial);var path=new List<Move>();
    while(b.Status=="Playing"&&path.Count<25){Move best=null;double score=double.NegativeInfinity;var cp=b.Checkpoint();foreach(var move in Options(b)){
     var test=BoardModel.FromCheckpoint(level,cp);var result=Apply(test,move);if(!result.accepted||test.Status=="Engine fault"||test.Status=="Resolution limit"||test.Status=="No legal moves")continue;
     double value=(55-test.Goals["ghost"])*100+test.Pieces.Values.Count(p=>p.family=="power")*8+random.NextDouble();if(test.Status=="Won")value+=100000;if(value>score){best=move;score=value;}
    }if(best==null)break;Apply(b,best);path.Add(best);}if(b.Status=="Won")return path;
   }throw new InvalidOperationException("No bounded ordinary clear");
  }
  static void Contacts(LevelData level){
   var old=Resources.Load<TextAsset>("HOTR_LegacyLevels423/C01_L016");var prior=VersionedLevel117.Resolve(AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset"),16,ProfileJson.Hash(old.text));
   Need(prior.ghostReleaseLimitPerTurn==0&&JsonUtility.ToJson(prior)==JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(old.text)),"Exact previous saved definition retained");
   var hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);
   foreach(var definition in new[]{prior,level}){var b=new BoardModel(definition,seed);var s=new BoardStep{kind="match",before=b.Snapshot()};var boxes=b.Pieces.Values.Where(p=>p.family=="ghostbox").OrderBy(p=>p.id).ToArray();
    for(int i=0;i<10;i++)hit.Invoke(b,new object[]{boxes[i],s,.1f*i,"different-activation-"+i,true,-1});
    Need(b.Goals["ghost"]==(definition.ghostReleaseLimitPerTurn<0?45:49),"Only new version removes the six-spirit ceiling");Need(b.Pieces.Values.Count(p=>p.family=="ghostbox")==23,"Emitters persist while quota remains");
    var cp=b.Checkpoint();Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(definition,cp).Checkpoint())==JsonUtility.ToJson(cp),"Quota and emitter checkpoint round trip");
   }
   var otherLevel=JsonUtility.FromJson<LevelData>(AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset").levels[32].text);var other=new BoardModel(otherLevel);int otherStart=other.Goals["ghost"];var otherStep=new BoardStep();foreach(var target in other.Pieces.Values.Where(p=>p.family=="ghostbox").Take(14).ToArray())hit.Invoke(other,new object[]{target,otherStep,.1f,"level33-"+target.id,true,-1});Need(other.Goals["ghost"]==otherStart-10,"Level 33 retains its separate ten-spirit ceiling");
   var model=new BoardModel(level,seed);var box=model.Pieces.Values.First(p=>p.family=="ghostbox");var step=new BoardStep{kind="power",before=model.Snapshot()};
   hit.Invoke(model,new object[]{box,step,.1f,"one-power",true,-1});hit.Invoke(model,new object[]{box,step,.2f,"one-power",true,-1});Need(model.Goals["ghost"]==54&&step.collections.Count==1,"One power cannot hit the same emitter twice");
   for(int i=1;i<55;i++){box=model.Pieces.Values.First(p=>p.family=="ghostbox");hit.Invoke(model,new object[]{box,step,.2f+i*.02f,"next-wave-"+i,true,-1});if(i<54)Need(model.Pieces.Values.Count(p=>p.family=="ghostbox")==23,"Ordinary releases do not destroy a box");}
   step.after=model.Snapshot();Need(model.Goals["ghost"]==0&&step.collections.Sum(c=>c.amount)==55&&step.removed.Count(v=>v.cause=="ghost_release")==23,"Quota is exact and final retirement removes all emitters once");
   hit.Invoke(model,new object[]{box,step,2,"late-hit",true,-1});Need(step.collections.Sum(c=>c.amount)==55,"Late contacts cannot over-credit the quota");
   var view=new BoardPresentation{columns=9,rows=9};view.Add(step,0);var open=view.Sample(step,step.before,1.4f,0);Need(open.Any(d=>d.key=="ghostbox_open")&&open.Any(d=>d.key=="ghostSpirit325"),"Open lid and rising spirit are distinct visible objects");
   var final=view.Sample(step,step.before,4,0);Need(!final.Any(d=>d.key=="ghostbox_1"||d.key=="ghostbox_open"||d.key=="ghostSpirit325"),"Retired emitters and flight effects expire");
   foreach(int bad in new[]{-2,1,6}){var wrong=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(level));wrong.ghostReleaseLimitPerTurn=bad;bool refused=false;try{new BoardModel(wrong,seed);}catch(ArgumentException){refused=true;}Need(refused,"Unsupported release revision rejected");}
  }
  static void GPU(M46Assets assets){
   var root=new GameObject("Spirit texture GPU probe");var cameraObject=new GameObject("Spirit camera");var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.7f;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;var target=new RenderTexture(384,256,0,RenderTextureFormat.ARGB32);camera.targetTexture=target;var sprites=new List<Sprite>();
   try{int n=0;foreach(string key in new[]{"ghostbox_1","ghostbox_open","ghostSpirit325"}){var binding=assets.bodies.Single(b=>b.key==key);var texture=Resources.Load<Texture2D>(binding.resource);Need(texture!=null,"Bound spirit texture loads: "+key);var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),texture.width);sprites.Add(sprite);var node=new GameObject(key);node.transform.SetParent(root.transform,false);node.transform.localPosition=new Vector3((n++-1)*1.35f,0,0);node.AddComponent<SpriteRenderer>().sprite=sprite;}
    camera.Render();var before=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(384,256,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,384,256),0,0);image.Apply();RenderTexture.active=before;File.WriteAllBytes(Path.Combine(Output,"NativeSpiritBodies.png"),image.EncodeToPNG());
    foreach(float x in new[]{-1.35f,0,1.35f}){var p=camera.WorldToScreenPoint(new Vector3(x,0));Need(image.GetPixel(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y)).a>.5f,"GPU center is opaque for each spirit role");r.gpuSamples++;}UnityEngine.Object.DestroyImmediate(image);
   }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cameraObject);foreach(var s in sprites)UnityEngine.Object.DestroyImmediate(s);target.Release();UnityEngine.Object.DestroyImmediate(target);}
  }
  static void Validate(BoardModel b,TurnResult result){
   Need(result.accepted,"Ordinary action accepted");b.Validate();Need(b.Pieces.Count==79&&b.Pieces.Values.All(p=>b.Inside(p.x,p.y)),"All active cells refill inside mask");Need(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>RegularTiles402.Contains(p.color)),"Four approved tile colors only");
   int released=result.steps.Sum(s=>s.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount));r.released+=released;r.maxGhostsInTurn=Math.Max(r.maxGhostsInTurn,released);r.boxesRemoved+=result.steps.Sum(s=>s.removed.Count(v=>v.cause=="ghost_release"));
   var cp=b.Checkpoint();Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,cp).Checkpoint())==JsonUtility.ToJson(cp),"Every action checkpoint restores exactly");
   var view=new BoardPresentation{columns=9,rows=9};float start=0;foreach(var s in BoardPlayback.Build(result.steps,b.Level)){view.Add(s,start);for(float age=0;age<s.duration;age+=.08f){var draws=view.Sample(s,s.before,start+age,start);Need(draws.Where(d=>d.bank=="body"&&(d.key=="ghostbox_1"||d.key=="ghostbox_open")&&d.order==10).All(d=>d.x>=0&&d.x<=8&&d.y>=0&&d.y<=8),"All box bodies stay within board cells");var goal=view.DisplayGoals(s,s.before,age);Need(goal.Length==1&&goal[0].family=="ghost"&&goal[0].count>=0&&goal[0].count<=55,"Goal display is bounded and independent of live box count");}start+=s.duration;}
   r.actions.Add(State(b));
  }
  public static void Run(){
   Directory.CreateDirectory(Output);r=new Report();Application.logMessageReceived+=Log;int exit=1;
   try{var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var level=JsonUtility.FromJson<LevelData>(assets.levels[15].text);seed=(uint)level.tileSeed;var b=new BoardModel(level,seed);b.ValidateCampaignOpening();
    Need(level.globalLevel==16&&level.columns==9&&level.rows==9&&b.Active.Count==79&&b.Moves==25,"Reference geometry and moves");Need(b.Pieces.Values.Count(p=>p.family=="ghostbox")==23&&b.Goals["ghost"]==55&&level.initialTiles.Length==56,"Twenty-three persistent boxes, fifty-five spirits and fifty-six ordinary slots");Need(level.initialTiles.All(t=>b.At(t.x,t.y).family=="gem"&&b.At(t.x,t.y).color==t.color),"All authored opening colors survive palette repair without recoloring");Need(level.ghostReleaseLimitPerTurn==-1,"Reference chain release is uncapped");Need(ObstacleIntroductionRules.Plan(level,15,false,false).Single(c=>c.Family=="ghostbox").ReadSeconds==7,"Readable first Spirit Box introduction");
    Contacts(level);GPU(assets);var path=Find(level);var first=new BoardModel(level,seed);Apply(first,path[0]);r.referenceFirst=State(first);
    var aided=new BoardModel(level,seed);Need(aided.InjectReviewPower(1,7,21)&&aided.InjectReviewPower(2,5,5)&&aided.InjectReviewPower(1,2,7),"Separate observed three-starter diagnostic fixture");Apply(aided,new Move{kind="tap",ax=2,ay=5});r.aidedFirstGhosts=aided.Goals["ghost"];
    b=new BoardModel(level,seed);foreach(var move in path){Validate(b,Apply(b,move));r.routeActions++;}Need(b.Status=="Won"&&r.released==55&&r.boxesRemoved==23,"Whole ordinary route collects fifty-five spirits and retires twenty-three boxes once");Need(r.maxGhostsInTurn>6,"A real ordinary chain is no longer truncated at six");Need(r.engineErrors==0,"No native engine errors");r.routeMovesLeft=b.Moves;File.WriteAllText(Path.Combine(Output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=path.ToArray()},true));r.status="PASS_LEVEL16_NATIVE423";exit=0;
   }catch(Exception e){r.status="FAIL_LEVEL16_NATIVE423";r.error=e.ToString();}File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
  }
 }
}
#endif
