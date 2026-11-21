#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.PreLevel;
namespace HeartOfTheRain.Verification {
 public static class LevelThirtyThree445Verification {
  [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
  [Serializable] sealed class Route {public Move[] path;}
  [Serializable] sealed class Report {public string status="RUNNING",error="";public int checks,engineErrors,gpuSamples,routeActions,routeMovesLeft,cleared,spirits,retired,createdPowers,topSpawns,firstGhosts,maxTurnSpirits;}
  static Report r;static string Output=>Environment.GetEnvironmentVariable("HOTR_REVIEW445_NATIVE_OUTPUT");
  static void Need(bool good,string why){r.checks++;if(!good)throw new InvalidOperationException(why);}
  static BoardPresentation View()=>new BoardPresentation{columns=9,rows=10,SoilClear443=true,left=-.5f,right=8.5f,bottom=-.5f};
  static Move First()=>new Move{kind="swap",ax=1,ay=9,bx=2,by=9};
  static TurnResult Apply(BoardModel b,Move m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
  static IEnumerable<Move> Choices(BoardModel b){foreach(var p in b.Pieces.Values.Where(p=>p.family=="power"))yield return new Move{kind="tap",ax=p.x,ay=p.y};foreach(var a in b.LegalSwaps())yield return new Move{kind="swap",ax=a[0].x,ay=a[0].y,bx=a[1].x,by=a[1].y};}
  static void CP(BoardModel b){b.Validate();var cp=b.Checkpoint();Need(cp.version==2&&JsonUtility.ToJson(cp)==JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,cp).Checkpoint()),"Exact Spirit/soil checkpoint and RNG restore");}
  static void Rules(M46Assets assets,LevelData l){
   var b=new BoardModel(l);var box=b.Pieces.Values.First(p=>p.family=="ghostbox");var step=new BoardStep{before=b.Snapshot()};
   var hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);var cover=typeof(BoardModel).GetMethod("CoverFloor",BindingFlags.Instance|BindingFlags.NonPublic);Need(hit!=null&&cover!=null,"Live model contact and terrain entry points exist");
   var boxes=b.Pieces.Values.Where(p=>p.family=="ghostbox").ToArray();
   cover.Invoke(b,new object[]{new[]{b.Key(box.x,box.y)},step,.01f});Need(b.Goals["floor"]==45&&step.floorChanges.Count==0,"Soil under an intact box cannot be cleared through the body");
   for(int i=0;i<25;i++)hit.Invoke(b,new object[]{boxes[i],step,.02f*i,"batch",true,-1});
   Need(b.Goals["ghost"]==75&&step.collections.Sum(c=>c.amount)==25&&b.Pieces.Values.Count(p=>p.family=="ghostbox")==45,"Distinct contacts release25 spirits without an invented ten-per-command ceiling");
   hit.Invoke(b,new object[]{boxes[0],step,.6f,"batch",true,-1});Need(b.Goals["ghost"]==75,"The same activation cannot double-count a box");CP(b);
   for(int i=0;i<75;i++)hit.Invoke(b,new object[]{boxes[i%45],step,.7f+.02f*i,"next"+i,true,-1});
   Need(b.Goals["ghost"]==0&&step.collections.Sum(c=>c.amount)==100&&step.removed.Count(p=>p.cause=="ghost_release")==45&&!b.Pieces.Values.Any(p=>p.family=="ghostbox"),"Final spirit retires the complete shared bank exactly once");
   cover.Invoke(b,new object[]{new[]{b.Key(box.x,box.y)},step,.1f});Need(b.Goals["floor"]==44&&step.floorChanges.Single().time>=step.removed.Single(p=>p.piece.id==box.id).time,"Soil visibility waits for its box retirement beat");CP(b);
   var old=Resources.Load<TextAsset>("HOTR_LegacyLevels445/C01_L033");Need(old!=null,"Exact predecessor JSON retained");var legacy=VersionedLevel117.Resolve(assets,33,ProfileJson.Hash(old.text));
   Need(legacy.ghostReleaseLimitPerTurn==10&&legacy.soilClearVersion443==0&&legacy.initialPowerUps.Length==6&&legacy.refillBelowFixedObstacles,"Historical ten-cap,starters,terrain and refill rules recover unchanged");CP(new BoardModel(legacy));Need(VersionedLevel117.ResolveGraphics(assets,33,ProfileJson.Hash(old.text))==null,"Previous full-board geometry recovers without wrong old mask");
   var t=Apply(new BoardModel(l),First());Need(t.accepted,"Ordinary first match needs no unearned power");b=new BoardModel(l);Apply(b,First());r.firstGhosts=b.Goals["ghost"];Need(r.firstGhosts<100&&b.Goals["floor"]==45&&b.Pieces.Values.Count(p=>p.family=="ghostbox")==45,"First ordinary contact releases spirits while bank/soil remain intact");
   b=new BoardModel(l);var stock=new BoosterInventory();t=b.UseBooster(BoosterKind.Ram,8,0,stock);Need(t.accepted&&b.Moves==20&&stock.ram==2&&b.Goals["ghost"]==91&&b.Goals["floor"]==45,"Row tool contacts nine emitters,spends one stock,no move,and leaves protected soil intact");CP(b);
   using(var floor=new CoveredFloorVisual255(l))Need(floor.Tile==Resources.Load<Sprite>("HOTR_Soil443/Soil_Icon_R2")&&floor.Surface.texture.width==606&&floor.Mask.texture.height==670,"Approved soil icon and full ten-row mask");
   Need(ObstacleIntroductionRules.Plan(l,32,false,false).Length==0,"Known Spirit Boxes and soil do not repeat first-encounter tutorials");
  }
  static List<Move> Find(LevelData l){
   for(int trial=0;trial<50;trial++){var b=new BoardModel(l);var path=new List<Move>{First()};Apply(b,path[0]);var random=new System.Random(445033+trial*71);
    while(b.Status=="Playing"&&path.Count<20){var cp=b.Checkpoint();Move best=null;double high=double.NegativeInfinity;
     foreach(var m in Choices(b)){var next=BoardModel.FromCheckpoint(l,cp);var t=Apply(next,m);if(!t.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
      double score=(100-next.Goals["ghost"])*18+(45-next.Goals["floor"])*100+next.Pieces.Values.Count(p=>p.family=="power")*24+random.NextDouble()*(trial%2==0?1:45)+(next.Status=="Won"?100000:0);
      if(score>high){high=score;best=m;}
     }if(best==null)break;Apply(b,best);path.Add(best);
    }if(b.Status=="Won")return path;
   }throw new InvalidOperationException("No bounded ordinary no-stock clear within20 moves");
  }
  static Texture2D Read(Camera cam,RenderTexture rt){cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=old;return im;}
  static void GPU(M46Assets assets,LevelData l){
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var parent=new GameObject("Triangular Murom Spirit Box bank");var node=new GameObject("Ten-row camera");var cam=node.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=5.5f;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;var rt=new RenderTexture(720,880,24,RenderTextureFormat.ARGB32);cam.targetTexture=rt;
   try{var b=new BoardModel(l);using(var soil=new ConnectedSoil443(l,parent.transform))using(var bank=new M46AtlasBank(assets)){
    var region=b.Active.Where(k=>!b.CoveredFloor.Contains(k)).ToArray();soil.SetCoverage(region,0);Need(soil.ActiveCellCount==45&&soil.Mesh.vertexCount==180,"Connected45-cell triangular soil region has no detached per-cell quads");
    var tool=b.UseBooster(BoosterKind.Ram,8,0,new BoosterInventory());var step=tool.steps.First(s=>s.collections.Count>0);var view=View();view.Add(step,0);
    foreach(float age in new[]{0,.3f,.65f}){var draws=age==0?view.Sample(null,step.before,0,0):view.Sample(step,step.before,age,0);var nodes=new List<GameObject>();
     foreach(var d in draws.Where(d=>d.bank=="body"&&!d.uiOverlay&&d.order<40)){var sprite=bank.Get(d);if(!sprite)continue;var go=new GameObject(d.key);nodes.Add(go);go.transform.SetParent(parent.transform,false);go.transform.localPosition=new Vector3(d.x-4,d.y-4.5f);go.transform.localScale=new Vector3(d.sx,d.sy,1);go.transform.localRotation=Quaternion.Euler(0,0,d.angle);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=new Color(d.red,d.green,d.blue,d.alpha);sr.sortingOrder=d.order;}
     var im=Read(cam,rt);Need(im.GetPixels32().Any(c=>c.a>240)&&!im.GetPixels32().Any(c=>c.r>245&&c.b>245&&c.g<10&&c.a>240),"Actual GPU renders approved chest artwork without missing-material magenta");
     File.WriteAllBytes(Path.Combine(Output,"NativeSpiritBank"+(age==0?"Opening":age<.5f?"Open":"Closing")+".png"),im.EncodeToPNG());UnityEngine.Object.DestroyImmediate(im);foreach(var go in nodes)UnityEngine.Object.DestroyImmediate(go);r.gpuSamples++;
    }
    var rising=Enumerable.Range(1,25).SelectMany(i=>view.Sample(step,step.before,i*.04f,0).Where(d=>d.key=="ghostSpirit325")).ToArray();Need(rising.Length>9&&rising.All(d=>d.uiOverlay)&&rising.Any(d=>d.sx>1&&d.y>0),"Staggered,row-wide spirits grow visibly and rise toward the header counter");
    soil.SetCoverage(region.Skip(1),.1f);Need(soil.ActiveCellCount==44&&soil.Mesh.vertexCount==176,"Cleared cell alone leaves the soil mesh");
   }}finally{cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(node);UnityEngine.Object.DestroyImmediate(parent);}
  }
  static void Validate(BoardModel b,TurnResult turn){
   Need(turn.accepted,"Checked ordinary action accepts");CP(b);Need(b.Pieces.Count==90&&b.Pieces.Values.All(p=>b.Inside(p.x,p.y))&&b.Pieces.Values.Where(p=>p.family=="gem").All(p=>RegularTiles402.Contains(p.color)),"Ninety cells stay occupied by approved tile colors or fixed boxes");
   int spirits=turn.steps.SelectMany(s=>s.collections).Where(c=>c.family=="ghost").Sum(c=>c.amount);r.spirits+=spirits;r.maxTurnSpirits=Math.Max(r.maxTurnSpirits,spirits);r.retired+=turn.steps.SelectMany(s=>s.removed).Count(p=>p.cause=="ghost_release");r.cleared+=turn.steps.Sum(s=>s.floorChanges.Count);r.createdPowers+=turn.steps.Sum(s=>s.created.Count(p=>p.family=="power"));
   Need(b.Goals["ghost"]==0||b.Goals["floor"]==45&&b.Pieces.Values.Count(p=>p.family=="ghostbox")==45,"Intact shared bank protects every soil target");
   foreach(var m in turn.steps.SelectMany(s=>s.motion).Where(m=>m.spawned)){Need(m.fromY>=10,"Births originate above authored top edge,not under the Spirit bank");r.topSpawns++;}
   foreach(var step in turn.steps)foreach(var c in step.floorChanges){var retired=step.removed.FirstOrDefault(x=>x.cause=="ghost_release"&&x.piece.x==c.x&&x.piece.y==c.y);Need(retired==null||c.time>=retired.time,"Terrain clear cannot precede its own box disappearance");}
   foreach(bool local in new[]{false,true}){var view=View();float clock=0;int prior=turn.steps[0].before.goals.Single(g=>g.family=="floor").count;
    foreach(var s in BoardPlayback.Build(turn.steps,b.Level,local,local)){view.Add(s,clock);for(float age=0;age<s.duration;age+=.07f){var goals=view.DisplayGoalsLive(s,s.before,age,clock+age);int soil=goals.Single(g=>g.family=="floor").count;Need(soil>=0&&soil<=prior,"Soil HUD follows contact events monotonically");prior=soil;Need(goals.Select(g=>g.family).SequenceEqual(new[]{"ghost","floor"}),"Spirit/soil header order matches the reference");var draws=view.Sample(s,s.before,clock+age,clock);Need(draws.All(d=>!float.IsNaN(d.x)&&!float.IsNaN(d.y)&&!float.IsInfinity(d.sx)),"Body,spirit and debris poses remain finite");Need(draws.Where(d=>d.key=="soilCrumb443").All(d=>d.masked),"Soil fragments remain clipped to the full ten-row mask");}clock+=s.duration;}
   }
  }
  public static void Run(){Directory.CreateDirectory(Output);r=new Report();Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)r.engineErrors++;};int exit=1;
   try{var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var l=JsonUtility.FromJson<LevelData>(assets.levels[32].text);var b=new BoardModel(l);b.ValidateCampaignOpening();Need(l.columns==9&&l.rows==10&&b.Active.Count==90&&b.Pieces.Count==90&&l.initialTiles.Length==45&&l.initialPowerUps.Length==0&&b.Moves==20&&b.Goals["ghost"]==100&&b.Goals["floor"]==45,"Exact nine-by-ten opening,20 moves,100 spirits,45 soil and no unearned starters");Need(l.initialTiles.All(c=>b.At(c.x,c.y).color==c.color)&&l.obstacles.Count(o=>o.family=="ghostbox")==45,"All45 pre-event colors and triangular emitters retained without palette repair");Rules(assets,l);GPU(assets,l);var path=Find(l);b=new BoardModel(l);foreach(var m in path){Validate(b,Apply(b,m));r.routeActions++;}Need(b.Status=="Won"&&r.spirits==100&&r.retired==45&&r.cleared==45&&r.createdPowers>0,"All100 spirits,45 emitters and45 soil settle once using normally earned powers");Need(r.engineErrors==0,"Zero native engine errors");r.routeMovesLeft=b.Moves;File.WriteAllText(Path.Combine(Output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=path.ToArray()},true));r.status="PASS_LEVEL33_NATIVE445";exit=0;
   }catch(Exception e){r.status="FAIL_LEVEL33_NATIVE445";r.error=e.ToString();}File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
  }
 }
}
#endif
