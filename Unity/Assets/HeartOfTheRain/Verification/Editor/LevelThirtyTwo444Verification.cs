#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.PreLevel;

namespace HeartOfTheRain.Verification {
 public static class LevelThirtyTwo444Verification {
  [Serializable] public sealed class Move { public string kind; public int ax,ay,bx,by; }
  [Serializable] sealed class Route { public Move[] path; }
  [Serializable] sealed class Report {
   public string status="RUNNING",error="";
   public int checks,engineErrors,gpuSamples,routeActions,routeMovesLeft,cleared,createdPowers,coverLosses,sectionLosses,pillarsCleared,firstSoil,firstCover,topSpawns;
  }
  static Report r;
  static string Output=>Environment.GetEnvironmentVariable("HOTR_REVIEW444_NATIVE_OUTPUT");
  static void Need(bool okay,string why){r.checks++;if(!okay)throw new InvalidOperationException(why);}
  static BoardPresentation View()=>new BoardPresentation{columns=9,rows=9,SoilClear443=true,EmeraldBars418=true,EmeraldSoilBars444=true,left=-.5f,right=8.5f,bottom=-.5f};
  static TurnResult Apply(BoardModel b,Move m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
  static Move First()=>new Move{kind="swap",ax=2,ay=7,bx=2,by=6};
  static IEnumerable<Move> Choices(BoardModel b){foreach(var p in b.Pieces.Values.Where(p=>p.family=="power"))yield return new Move{kind="tap",ax=p.x,ay=p.y};foreach(var a in b.LegalSwaps())yield return new Move{kind="swap",ax=a[0].x,ay=a[0].y,bx=a[1].x,by=a[1].y};}
  static void CP(BoardModel b){b.Validate();var cp=b.Checkpoint();Need(cp.version==(b.Level.emeraldSleeveLayers>0?7:2)&&JsonUtility.ToJson(cp)==JsonUtility.ToJson(BoardModel.FromCheckpoint(b.Level,cp).Checkpoint()),"Exact bare-soil checkpoint and RNG restore");}
  static Piece[] Bars(BoardModel b)=>b.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).OrderByDescending(p=>p.y).ToArray();
  static bool Bounds(DrawSprite d){float sin=Mathf.Abs(Mathf.Sin(d.angle*Mathf.Deg2Rad)),cos=Mathf.Abs(Mathf.Cos(d.angle*Mathf.Deg2Rad));float w=(cos*d.sx+sin*d.sy)*.5f,h=(sin*d.sx+cos*d.sy)*.5f;return d.x-w>=-.5001f&&d.x+w<=8.5001f&&d.y-h>=-.5001f&&d.y+h<=8.5001f;}
  static void Rules(M46Assets assets,LevelData l){
   var b=new BoardModel(l);CP(b);
   Need(Bars(b).All(p=>p.coverHP==1&&p.hp==9),"Both independent nine-section cores start under one intact casing");
   Need(Bars(b)[0].x==8&&Bars(b)[0].reverse&&Bars(b)[1].x==0&&!Bars(b)[1].reverse,"Upper grinder stays right; lower grinder stays left");
   Need(Enumerable.Range(0,4).All(y=>Enumerable.Range(0,9).All(x=>b.At(x,y)==null)),"All36 soil cells start genuinely empty beneath intact barriers");
   var first=Apply(b,First());Need(first.accepted,"First ordinary match accepts without event powers");r.firstSoil=b.Goals["floor"];r.firstCover=Bars(b).Sum(p=>p.coverHP);
   Need(first.steps.SelectMany(s=>s.damage).Any(d=>d.family=="emerald"&&d.beforeCoverHP==1&&d.afterCoverHP==0),"Adjacent ordinary match removes a real casing");
   Need(r.firstCover==1&&Bars(b).All(p=>p.hp==9),"First match reveals only the upper core, without shortening either bar");
   Need(b.Goals["floor"]==36&&Enumerable.Range(0,4).All(y=>Enumerable.Range(0,9).All(x=>b.At(x,y)==null)),"Covered rows block top refill into lower soil until a passage opens");CP(b);
   foreach(var kind in new[]{BoosterKind.Hammer,BoosterKind.Ram}){
    b=new BoardModel(l);var stock=new BoosterInventory();var t=b.UseBooster(kind,8,5,stock);Need(t.accepted&&b.Moves==18&&stock.Count(kind)==2,"Tool spends one stock and no move");
    Need(Bars(b)[0].coverHP==0&&Bars(b)[0].hp==9&&Bars(b)[1].coverHP==1&&Bars(b)[1].hp==9,"One tool breaks one cover, never its neighbor or all sections");
    CP(b);t=b.UseBooster(kind,8,5,stock);Need(t.accepted&&Bars(b)[0].hp==8&&Bars(b)[1].hp==9,"Next distinct hit removes one green core section");CP(b);
   }
   using(var floor=new CoveredFloorVisual255(l))Need(floor.Tile==Resources.Load<Sprite>("HOTR_Soil443/Soil_Icon_R2")&&floor.Surface.texture.width==606&&floor.Mask.texture.height==606,"Approved soil icon and full nine-by-nine geometry");
   Need(ConnectedSoil443.EnabledFor(l)&&EmeraldColumnVisual417.EnabledSoilBars444(l),"Reviewed soil and continuous bars enabled only for new definition");
   Need(ObstacleIntroductionRules.Plan(l,31,false,false).Length==0,"Known soil and pillar mechanics do not repeat a first-encounter tutorial");
   var old=Resources.Load<TextAsset>("HOTR_LegacyLevels444/C01_L032");var legacy=VersionedLevel117.Resolve(assets,32,ProfileJson.Hash(old.text));
   Need(legacy.soilClearVersion443==0&&legacy.emeraldBarVersion444==0&&legacy.emeraldSleeveLayers==0&&legacy.initialPowerUps.Length==5,"Prior five-bonus,uncovered amethyst-bar rules recover by exact hash");
   Need(!EmeraldColumnVisual417.EnabledSoilBars444(legacy)&&VersionedLevel117.ResolveGraphics(assets,32,ProfileJson.Hash(old.text))==null,"Prior geometry/graphics recover without applying new renderer");CP(new BoardModel(legacy));
  }
  static List<Move> Find(LevelData l){
   for(int trial=0;trial<60;trial++){
    var b=new BoardModel(l);var path=new List<Move>{First()};Apply(b,path[0]);var random=new System.Random(444032+trial*37);
    while(b.Status=="Playing"&&path.Count<18){var cp=b.Checkpoint();Move best=null;double high=double.NegativeInfinity;
     foreach(var m in Choices(b)){var next=BoardModel.FromCheckpoint(l,cp);var t=Apply(next,m);if(!t.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
      double score=(36-next.Goals["floor"])*100+(18-Bars(next).Sum(p=>p.hp))*18+(2-Bars(next).Sum(p=>p.coverHP))*15+(2-next.Goals["emerald"])*100+next.Pieces.Values.Count(p=>p.family=="power")*24+random.NextDouble()*(trial%2==0?1:45)+(next.Status=="Won"?100000:0);
      if(score>high){high=score;best=m;}
     }if(best==null)break;Apply(b,best);path.Add(best);
    }if(b.Status=="Won")return path;
   }throw new InvalidOperationException("No bounded no-stock clear in18 moves");
  }
  static Texture2D Read(Camera camera,RenderTexture rt){camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=old;return image;}
  static void GPU(LevelData l){
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("Twin soil barrier render");var cameraNode=new GameObject("Soil camera");var cam=cameraNode.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=5;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;var rt=new RenderTexture(720,800,24,RenderTextureFormat.ARGB32);cam.targetTexture=rt;
   try{var b=new BoardModel(l);using(var soil=new ConnectedSoil443(l,root.transform))using(var bars=new EmeraldColumnVisual417(l,root.transform,true)){
    soil.SetCoverage(b.Active.Where(k=>!b.CoveredFloor.Contains(k)),0);Need(soil.ActiveCellCount==36&&soil.Mesh.vertexCount==144,"36 bare soil cells form one joined region");
    foreach(int stage in new[]{0,1,2,5,9}){var snapshot=b.Snapshot();foreach(var p in snapshot.pieces.Where(p=>p.family=="emerald")){p.coverHP=stage==0?1:0;p.hp=stage<2?9:Math.Max(1,10-stage);}
     var draws=View().Sample(null,snapshot,0,0);bars.SetPoses(draws);Need(bars.VisibleBases==2&&bars.VisibleSleeves==(stage==0?2:0),"Cover transition and two grinders render at stage"+stage);
     foreach(var d in draws.Where(d=>EmeraldColumnVisual417.MeshKey(d.key))){Need(d.masked&&Bounds(d),"Nine-cell rods,casings and grinders stay within board cells");if(d.key=="emeraldRod417")Need(d.sy/d.sx*EmeraldColumnVisual417.RodPixels.width<=EmeraldColumnVisual417.RodPixels.height,"Rod texture crops at constant density instead of stretching");}
     var image=Read(cam,rt);Need(image.GetPixels32().Any(c=>c.a>240)&&!image.GetPixels32().Any(c=>c.r>245&&c.b>245&&c.g<10&&c.a>240),"Actual GPU renders terrain and barriers without missing-material magenta");
     for(int x=0;x<9;x++){var v=cam.WorldToViewportPoint(new Vector3(x-4,-2,0));Need(image.GetPixel(Mathf.RoundToInt(v.x*rt.width),Mathf.RoundToInt(v.y*rt.height)).a>.98f,"Unbroken soil cell alignment under the bars");}
     File.WriteAllBytes(Path.Combine(Output,"NativeBarsStage"+stage+".png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);r.gpuSamples++;
    }bars.SetPoses(Array.Empty<DrawSprite>());Need(bars.VisibleBases==0&&bars.VisibleQuads==0,"Completed pillars and bases retire together");
   }}finally{cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(cameraNode);UnityEngine.Object.DestroyImmediate(root);}
  }
  static void Validate(BoardModel b,TurnResult turn){
   Need(turn.accepted,"Checked ordinary action accepts");CP(b);Need(b.Pieces.Count<=81&&b.Pieces.Values.All(p=>b.Inside(p.x,p.y))&&b.Pieces.Values.Where(p=>p.family=="gem").All(p=>RegularTiles402.Contains(p.color)),"Settled tiles retain four colors inside authored81-cell board");
   r.cleared+=turn.steps.Sum(s=>s.floorChanges.Count);r.createdPowers+=turn.steps.Sum(s=>s.created.Count(p=>p.family=="power"));r.coverLosses+=turn.steps.SelectMany(s=>s.damage).Where(d=>d.family=="emerald").Sum(d=>d.beforeCoverHP-d.afterCoverHP);r.sectionLosses+=turn.steps.SelectMany(s=>s.damage).Where(d=>d.family=="emerald").Sum(d=>d.beforeHP-d.afterHP);r.pillarsCleared+=turn.steps.SelectMany(s=>s.removed).Count(p=>p.piece.family=="emerald");
   foreach(var m in turn.steps.SelectMany(s=>s.motion).Where(m=>m.spawned)){Need(m.fromY>=9,"All new tiles enter from authored top edge,not below barriers");r.topSpawns++;}
   foreach(bool local in new[]{false,true}){var view=View();float clock=0;int prior=turn.steps[0].before.goals.Single(g=>g.family=="floor").count;
    foreach(var s in BoardPlayback.Build(turn.steps,b.Level,local,local)){view.Add(s,clock);for(float age=0;age<s.duration;age+=.065f){var goals=view.DisplayGoalsLive(s,s.before,age,clock+age);int soil=goals.Single(g=>g.family=="floor").count;Need(soil>=0&&soil<=prior,"Soil HUD follows timed contacts through compiled cascades");prior=soil;
      var draws=view.Sample(s,s.before,clock+age,clock);Need(!draws.Any(d=>d.key=="amethystMiddle"||d.key=="amethystTop"||d.key=="amethystShatter324"||d.key=="emeraldMiddle"),"No stretched old bar art flashes");Need(draws.Where(d=>EmeraldColumnVisual417.MeshKey(d.key)).All(d=>d.masked&&Bounds(d)),"Moving bar components stay masked and aligned");Need(goals.Select(g=>g.family).SequenceEqual(new[]{"emerald","floor"}),"Reference pillar/soil goal order");
     }clock+=s.duration;}
   }
  }
  public static void Run(){Directory.CreateDirectory(Output);r=new Report();Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)r.engineErrors++;};int exit=1;
   try{var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var l=JsonUtility.FromJson<LevelData>(assets.levels[31].text);var b=new BoardModel(l);b.ValidateCampaignOpening();
    Need(l.globalLevel==32&&l.columns==9&&l.rows==9&&b.Active.Count==81&&b.Pieces.Count==45&&l.initialTiles.Length==27&&l.initialPowerUps.Length==0&&b.Moves==18&&b.Goals["floor"]==36&&b.Goals["emerald"]==2,"Nine-column adaptation:27 ordinary tiles,two full bars,36 bare soil,18 moves and no unearned powers");
    Rules(assets,l);GPU(l);var path=Find(l);b=new BoardModel(l);foreach(var m in path){Validate(b,Apply(b,m));r.routeActions++;}
    Need(b.Status=="Won"&&b.Pieces.Count==81&&r.cleared==36&&r.coverLosses==2&&r.sectionLosses==18&&r.pillarsCleared==2&&r.createdPowers>0,"All36 soil,two independent covers,18 core sections and two pillars settle once");Need(r.engineErrors==0,"Zero native engine errors");r.routeMovesLeft=b.Moves;File.WriteAllText(Path.Combine(Output,"CheckedRoute.json"),JsonUtility.ToJson(new Route{path=path.ToArray()},true));r.status="PASS_LEVEL32_NATIVE444";exit=0;
   }catch(Exception e){r.status="FAIL_LEVEL32_NATIVE444";r.error=e.ToString();}File.WriteAllText(Path.Combine(Output,"NativeChecks.json"),JsonUtility.ToJson(r,true));Debug.Log(r.status+" "+r.error);EditorApplication.Exit(exit);
  }
 }
}
#endif
