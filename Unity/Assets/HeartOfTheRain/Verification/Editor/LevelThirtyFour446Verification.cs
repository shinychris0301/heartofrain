#if UNITY_EDITOR
using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Reflection;
using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
using HeartOfTheRain.M46;using HeartOfTheRain.M47;using HeartOfTheRain.App.Profile;using HeartOfTheRain.App.PreLevel;
namespace HeartOfTheRain.Verification {
 public static class LevelThirtyFour446Verification {
  [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
  [Serializable] sealed class Route {public Move[] path;}
  [Serializable] sealed class Report {public string status="RUNNING",error="";public int checks,engineErrors,gpuSamples,routeActions,routeMovesLeft,cleared,lights,opened,retired,crates,createdPowers,topSpawns,firstCrates;}
  static Report r;static string Output=>Environment.GetEnvironmentVariable("HOTR_REVIEW446_NATIVE_OUTPUT");
  static void Need(bool good,string why){r.checks++;if(!good)throw new InvalidOperationException(why);}
  static BoardPresentation View()=>new BoardPresentation{columns=9,rows=10,SoilClear443=true,CabinetColors431=true,left=-.5f,right=8.5f,bottom=-.5f};
  static Move First()=>new Move{kind="swap",ax=3,ay=7,bx=4,by=7};
  static TurnResult Apply(BoardModel b,Move m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
  static IEnumerable<Move> Choices(BoardModel b){foreach(var p in b.Pieces.Values.Where(p=>p.family=="power"))yield return new Move{kind="tap",ax=p.x,ay=p.y};foreach(var s in b.LegalSwaps())yield return new Move{kind="swap",ax=s[0].x,ay=s[0].y,bx=s[1].x,by=s[1].y};}
  static void CP(BoardModel b){b.Validate();var cp=b.Checkpoint();Need(cp.version==(b.Level.cabinetColorVersion==1?8:2)&&JsonUtility.ToJson(cp)==JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,cp).Checkpoint()),"Exact cabinet color/soil checkpoint and RNG restore");}
  static Piece[] Cabinets(BoardModel b)=>b.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor).ToArray();
  static void Rules(M46Assets assets,LevelData l){
   var b=new BoardModel(l);var cabinet=Cabinets(b).First(p=>p.x==3&&p.y==0);var step=new BoardStep{before=b.Snapshot()};
   var hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);var cover=typeof(BoardModel).GetMethod("CoverFloor",BindingFlags.Instance|BindingFlags.NonPublic);
   var cells=new[]{b.Key(3,0),b.Key(4,0),b.Key(3,1),b.Key(4,1)};
   cover.Invoke(b,new object[]{cells,step,.01f});Need(b.Goals["floor"]==24&&step.floorChanges.Count==0,"Intact four-cell cabinet protects all four soil cells");
   hit.Invoke(b,new object[]{cabinet,step,.1f,"open",false,1});Need(cabinet.hp==4&&cabinet.color==15&&b.Goals["rainlight"]==24,"Opening reveals all four colors without collecting a light");
   hit.Invoke(b,new object[]{cabinet,step,.2f,"leaf",false,1});Need(cabinet.hp==3&&cabinet.color==14&&b.Goals["rainlight"]==23,"Leaf match removes only the matching green light");CP(b);
   hit.Invoke(b,new object[]{cabinet,step,.3f,"duplicateLeaf",false,1});Need(cabinet.hp==3&&b.Goals["rainlight"]==23,"Already-collected color cannot collect another light");
   foreach(int color in new[]{5,2,4})hit.Invoke(b,new object[]{cabinet,step,.4f,"color"+color,false,color});
   Need(Cabinets(b).Length==5&&b.Goals["rainlight"]==20&&step.collections.Count==4&&step.collections.Select(c=>c.color).SequenceEqual(new[]{1,5,2,4}),"Four distinct matching contacts retire only their own cabinet");
   cover.Invoke(b,new object[]{cells,step,.1f});var retired=step.removed.Single(p=>p.piece.family=="cabinet");Need(b.Goals["floor"]==20&&step.floorChanges.Count==4&&step.floorChanges.All(c=>c.time>=retired.time+.8f),"Exposed soil clear waits for the full cabinet fade,not just its model removal");CP(b);
   var old=Resources.Load<TextAsset>("HOTR_LegacyLevels446/C01_L034");var legacy=VersionedLevel117.Resolve(assets,34,ProfileJson.Hash(old.text));Need(legacy.cabinetColorVersion==0&&legacy.soilClearVersion443==0&&legacy.initialPowerUps.Length==5&&legacy.refillBelowFixedObstacles,"Prior fixed-order cabinet,starter,refill and soil rules recover by exact hash");CP(new BoardModel(legacy));Need(VersionedLevel117.ResolveGraphics(assets,34,ProfileJson.Hash(old.text))==null,"Previous75-cell mask remains recoverable");
   b=new BoardModel(l);Need(Apply(b,First()).accepted,"Ordinary first swap works without an event power");r.firstCrates=b.Goals["crate"];Need(r.firstCrates<24&&b.Goals["rainlight"]==24&&b.Goals["floor"]==24,"First normal match breaks crates while lights and concealed soil remain protected");
   using(var floor=new CoveredFloorVisual255(l))Need(floor.Tile==Resources.Load<Sprite>("HOTR_Soil443/Soil_Icon_R2")&&floor.Surface.texture.width==606&&floor.Mask.texture.height==670,"Approved soil icon and notched ten-row mask");
   Need(ObstacleIntroductionRules.Plan(l,33,false,false).Length==0,"Known crates,cabinets and soil need no invented first-encounter tutorial");
  }
  static List<Move> Find(LevelData l){for(int trial=0;trial<70;trial++){var b=new BoardModel(l);var path=new List<Move>{First()};Apply(b,path[0]);var random=new System.Random(446034+trial*37);
   while(b.Status=="Playing"&&path.Count<26){var cp=b.Checkpoint();Move best=null;double high=double.NegativeInfinity;
    foreach(var m in Choices(b)){var next=BoardModel.FromCheckpoint(l,cp);var t=Apply(next,m);if(!t.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
     double score=(24-next.Goals["crate"])*24+(24-next.Goals["rainlight"])*45+(24-next.Goals["floor"])*100+(30-Cabinets(next).Sum(p=>p.hp))*7+next.Pieces.Values.Count(p=>p.family=="power")*23+random.NextDouble()*(trial%2==0?1:60)+(next.Status=="Won"?100000:0);
     if(score>high){high=score;best=m;}
    }if(best==null)break;Apply(b,best);path.Add(best);
   }if(b.Status=="Won")return path;
  }throw new InvalidOperationException("No bounded no-stock clear within26 moves");}
  static Texture2D Read(Camera cam,RenderTexture rt){cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=old;return im;}
  static void GPU(M46Assets assets,LevelData l){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("Notched six-cabinet soil board");var node=new GameObject("Cabinet camera");var cam=node.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=5.5f;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;var rt=new RenderTexture(720,880,24,RenderTextureFormat.ARGB32);cam.targetTexture=rt;
   try{var b=new BoardModel(l);using(var soil=new ConnectedSoil443(l,root.transform))using(var bank=new M46AtlasBank(assets)){soil.SetCoverage(b.Active.Where(k=>!b.CoveredFloor.Contains(k)),0);Need(soil.ActiveCellCount==24&&soil.Mesh.vertexCount==96,"All24 soil cells form the lower six-column bank");
    foreach(int phase in new[]{5,4,2}){var snapshot=b.Snapshot();foreach(var p in snapshot.pieces.Where(p=>p.family=="cabinet")){p.hp=phase;p.color=phase==2?12:15;}var draws=View().Sample(null,snapshot,0,0);var nodes=new List<GameObject>();
     Need(draws.Count(d=>d.key=="cabinetClosed431")== (phase==5?6:0)&&draws.Count(d=>d.key=="cabinetLight431")== (phase==5?0:phase==4?24:12),"Six closed frames and individually colored four-light phases are visible");
     foreach(var d in draws.Where(d=>d.bank=="body"&&!d.uiOverlay&&d.order<40)){var sprite=bank.Get(d);if(!sprite)continue;var go=new GameObject(d.key);nodes.Add(go);go.transform.SetParent(root.transform,false);go.transform.localPosition=new Vector3(d.x-4,d.y-4.5f);go.transform.localScale=new Vector3(d.sx,d.sy,1);go.transform.localRotation=Quaternion.Euler(0,0,d.angle);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=new Color(d.red,d.green,d.blue,d.alpha);sr.sortingOrder=d.order;}
     var im=Read(cam,rt);Need(im.GetPixels32().Any(c=>c.a>240)&&!im.GetPixels32().Any(c=>c.r>245&&c.b>245&&c.g<10&&c.a>240),"Actual GPU renders approved crate/cabinet art without missing materials");File.WriteAllBytes(Path.Combine(Output,"NativeCabinetsHP"+phase+".png"),im.EncodeToPNG());UnityEngine.Object.DestroyImmediate(im);foreach(var go in nodes)UnityEngine.Object.DestroyImmediate(go);r.gpuSamples++;
    }
   }}finally{cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(node);UnityEngine.Object.DestroyImmediate(root);}
  }
  static void Validate(BoardModel b,TurnResult turn){Need(turn.accepted,"Checked ordinary input accepts");CP(b);Need(b.Pieces.Count<=75&&b.Pieces.Values.All(p=>b.Inside(p.x,p.y))&&b.Pieces.Values.Where(p=>p.family=="gem").All(p=>RegularTiles402.Contains(p.color)),"Tiles and fixed bodies stay inside75-cell mask with four regular colors");
   r.cleared+=turn.steps.Sum(s=>s.floorChanges.Count);r.lights+=turn.steps.SelectMany(s=>s.collections).Where(c=>c.family=="rainlight").Sum(c=>c.amount);r.opened+=turn.steps.SelectMany(s=>s.damage).Count(d=>d.family=="cabinet"&&d.beforeHP==5&&d.afterHP==4);r.retired+=turn.steps.SelectMany(s=>s.removed).Count(p=>p.piece.family=="cabinet");r.crates+=turn.steps.SelectMany(s=>s.removed).Count(p=>p.piece.family=="crate");r.createdPowers+=turn.steps.Sum(s=>s.created.Count(p=>p.family=="power"));
   foreach(var m in turn.steps.SelectMany(s=>s.motion).Where(m=>m.spawned)){Need(m.fromY>=10,"Births start above the authored top edge,never inside a crate bank");r.topSpawns++;}
   foreach(var step in turn.steps)foreach(var c in step.floorChanges)foreach(var retired in step.removed.Where(p=>p.piece.family=="cabinet"))if(c.x>=retired.piece.x&&c.x<=retired.piece.x+1&&c.y>=retired.piece.y&&c.y<=retired.piece.y+1)Need(c.time+.00001f>=retired.time+.8f,"Soil display waits for cabinet fade:cell "+c.x+","+c.y+" floor="+c.time+" retired="+retired.time+" step="+step.kind);
   foreach(bool local in new[]{false,true}){var view=View();float clock=0;int prior=turn.steps[0].before.goals.Single(g=>g.family=="floor").count;
    foreach(var s in BoardPlayback.Build(turn.steps,b.Level,local,local)){view.Add(s,clock);for(float age=0;age<s.duration;age+=.07f){var goals=view.DisplayGoalsLive(s,s.before,age,clock+age);int soil=goals.Single(g=>g.family=="floor").count;Need(soil>=0&&soil<=prior,"Soil counter follows contact events monotonically");prior=soil;Need(goals.Select(g=>g.family).SequenceEqual(new[]{"rainlight","crate","floor"}),"Header order is lights,crates,soil");var draws=view.Sample(s,s.before,clock+age,clock);Need(draws.All(d=>!float.IsNaN(d.x)&&!float.IsNaN(d.y)&&!float.IsInfinity(d.sx)),"All body,light and debris poses remain finite");Need(draws.Where(d=>d.key=="soilCrumb443").All(d=>d.masked),"Falling soil fragments retain the notched board mask");}clock+=s.duration;}
   }
  }
  public static void Run(){Directory.CreateDirectory(Output);r=new Report();Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)r.engineErrors++;};int exit=1;
   try{var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var l=JsonUtility.FromJson<LevelData>(assets.levels[33].text);var b=new BoardModel(l);b.ValidateCampaignOpening();Need(l.columns==9&&l.rows==10&&b.Active.Count==75&&b.Pieces.Count==75&&l.initialTiles.Length==27&&l.initialPowerUps.Length==0&&b.Moves==26&&b.Goals.Values.All(v=>v==24),"Approved75-cell adaptation,26 moves,27 ordinary tiles and24 of each target;no unearned powers");Need(l.initialTiles.All(c=>b.At(c.x,c.y).color==c.color)&&Cabinets(b).Length==6&&l.obstacles.Count(o=>o.family=="crate"&&o.hp==1)==24,"All authored colors,six2x2 cabinets and24 single-layer crates survive opening validation");Rules(assets,l);GPU(assets,l);var path=Find(l);b=new BoardModel(l);foreach(var m in path){Validate(b,Apply(b,m));r.routeActions++;}Need(b.Status=="Won"&&b.Pieces.Count==75&&r.lights==24&&r.crates==24&&r.retired==6&&r.opened==6&&r.cleared==24&&r.createdPowers>0,"Every crate,light,cabinet andsoil target settles exactly once without stock tools");Need(r.engineErrors==0,"Zero native engine errors");r.routeMovesLeft=b.Moves;File.WriteAllText(Path.Combine(Output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=path.ToArray()},true));r.status="PASS_LEVEL34_NATIVE446";exit=0;
   }catch(Exception e){r.status="FAIL_LEVEL34_NATIVE446";r.error=e.ToString();}File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
  }
 }
}
#endif
