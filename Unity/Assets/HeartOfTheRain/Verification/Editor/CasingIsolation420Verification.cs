#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Reflection;using UnityEngine;using UnityEditor;using HeartOfTheRain.M46;using HeartOfTheRain.M47;
namespace HeartOfTheRain.Verification {
 public static class CasingIsolation420Verification {
  [Serializable] sealed class State{public string name;public int[] model,snapshot,drawn;public float age;public int target;}
  [Serializable] sealed class Report{public string status="RUNNING",error="",gpu;public int checks,gpuSamples,engineErrors,routeActions;public List<State> states=new List<State>();}
  static Report report;static void Need(bool good,string reason){report.checks++;if(!good)throw new InvalidOperationException(reason);}
  static int[] Covers(BoardModel b)=>Enumerable.Range(0,4).Select(y=>b.At(7,y)?.coverHP??0).ToArray();
  static int[] Snapshot(BoardSnapshot s)=>Enumerable.Range(0,4).Select(y=>s.pieces.Single(p=>p.family=="emerald"&&p.IsAnchor&&p.horizontal&&p.y==y).coverHP).ToArray();
  static void EngineLog(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)report.engineErrors++;}
  static void Route(LevelData level,string output){
   var route=JsonUtility.FromJson<LevelThirteenSleeves419Verification.Route>(File.ReadAllText(Path.GetFullPath(Path.Combine(output,"../Review419/CheckedRoute.json"))));var b=new BoardModel(level,283013);
   foreach(var move in route.path){var result=move.kind=="tap"?b.Tap(move.ax,move.ay):b.Swap(move.ax,move.ay,move.bx,move.by);Need(result.accepted,"Existing ordinary-action route accepted");var compiled=BoardPlayback.Build(result.steps,level);var raw=result.steps.SelectMany(s=>s.damage).ToArray();var copied=compiled.SelectMany(s=>s.damage).ToArray();Need(raw.Length==copied.Length,"Playback retains every actual damage operation");
    foreach(var d in raw)Need(copied.Any(v=>v.id==d.id&&v.activation==d.activation&&v.beforeHP==d.beforeHP&&v.afterHP==d.afterHP&&v.beforeCoverHP==d.beforeCoverHP&&v.afterCoverHP==d.afterCoverHP),"Actual power/match/chain retains actor and stages");
    var presentation=new BoardPresentation{columns=9,rows=11,EmeraldMixed419=true};float start=0;
    foreach(var step in compiled){presentation.Add(step,start);for(float age=0;age<=step.duration;age+=.04f){var draws=presentation.Sample(step,step.before,start+age,start);foreach(var actor in step.before.pieces.Where(p=>p.IsAnchor&&p.family=="emerald"&&p.horizontal)){int phase=actor.coverHP;var hit=step.damage.Where(d=>d.id==actor.id&&d.time<=age).OrderBy(d=>d.time).LastOrDefault();if(hit!=null)phase=age-hit.time<.12f?hit.beforeCoverHP:hit.afterCoverHP;var shell=draws.SingleOrDefault(d=>d.key=="emeraldSleeve419"&&d.pieceId==actor.id);Need((shell?.atlas??0)==phase,"Actual route visible cover follows only its own contact");}}start+=step.duration;}report.routeActions++;
   }Need(b.Status=="Won"&&b.Goals["emerald"]==0&&b.Goals["floor"]==0,"Complete clear still settles both objectives");
  }
  static void Compiled(LevelData level,MethodInfo hit){
   var b=new BoardModel(level,283013);var raw=new List<BoardStep>();
   // One untouched row between the two targets catches shared state, while
   // three hits on one target exercise crack, reveal and a later core hit.
   foreach(int target in new[]{0,2,0,0}){var s=new BoardStep{kind="power",before=b.Snapshot()};hit.Invoke(b,new object[]{b.At(3,target),s,.3f,"chain-"+raw.Count,true,-1});s.after=b.Snapshot();s.duration=1.1f;raw.Add(s);}
   var merged=BoardPlayback.Build(raw,level).Single();
   foreach(var d in merged.damage){var original=raw.SelectMany(s=>s.damage).Single(v=>v.activation==d.activation);Need(d.beforeCoverHP==original.beforeCoverHP&&d.afterCoverHP==original.afterCoverHP,"Compiled power preserves per-actor cover transition: "+d.activation);}
   foreach(var actor in merged.damage.GroupBy(d=>d.id)){Damage prior=null;foreach(var d in actor.OrderBy(d=>d.time)){if(prior!=null&&prior.beforeCoverHP>0)Need(d.time>=prior.time+.8f-.0001f,"A chained contact retains the prior casing reaction before its next hit");prior=d;}}
   foreach(bool optimized in new[]{true,false}){var presentation=new BoardPresentation{columns=9,rows=11,EmeraldMixed419=true,VerificationUseLegacyDensityWork=!optimized};presentation.Add(merged,0);
    for(float age=0;age<=merged.duration+.2f;age+=.04f){var draws=presentation.Sample(merged,merged.before,age,0);var drawn=Enumerable.Range(0,4).Select(y=>draws.FirstOrDefault(d=>d.key=="emeraldSleeve419"&&Mathf.RoundToInt(d.y)==y)?.atlas??0).ToArray();
     var expected=Snapshot(merged.before);foreach(var d in merged.damage.Where(d=>d.time+.12f<=age).OrderBy(d=>d.time))expected[d.y]=d.afterCoverHP;
     report.states.Add(new State{name="compiled optimized="+optimized,model=Covers(b),snapshot=expected,drawn=drawn,age=age,target=-1});Need(drawn.SequenceEqual(expected),"Compiled visible phases follow each actor's own contact, age="+age+" actual="+string.Join(",",drawn)+" expected="+string.Join(",",expected));
    }
   }
  }
  static void GPU(LevelData level,MethodInfo hit,string output){
   Need(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Native GPU available");report.gpu=SystemInfo.graphicsDeviceName;
   var root=new GameObject("Independent casing GPU test");var cameraNode=new GameObject("Independent casing camera");var camera=cameraNode.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=6;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;cameraNode.transform.position=new Vector3(0,0,-10);
   var target=new RenderTexture(640,768,24,RenderTextureFormat.ARGB32);camera.targetTexture=target;
   try{using(var visual=new EmeraldColumnVisual417(level,root.transform,false,true))foreach(int row in Enumerable.Range(0,4)){var b=new BoardModel(level,283013);
    for(int stage=1;stage>=0;stage--){var s=new BoardStep{kind="power",before=b.Snapshot()};hit.Invoke(b,new object[]{b.At(3,row),s,.3f,"gpu-"+stage,true,-1});s.after=b.Snapshot();var compiled=BoardPlayback.Build(new[]{s},level).Single();var draws=new BoardPresentation{columns=9,rows=11,EmeraldMixed419=true}.Sample(compiled,s.before,.55f,0);visual.SetPoses(draws);camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(640,768,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,640,768),0,0);image.Apply();RenderTexture.active=old;
     try{for(int other=0;other<4;other++){var at=camera.WorldToScreenPoint(new Vector3(-1,other-5,0));var color=image.GetPixel(Mathf.RoundToInt(at.x),Mathf.RoundToInt(at.y));Need(color.a>.95f&&(other==row?color.g>color.r*1.3f:color.b>color.g),"GPU only reveals struck row "+row+" stage "+stage+"; sampled row "+other);report.gpuSamples++;}if(row==2)File.WriteAllBytes(Path.Combine(output,"IndependentStage"+stage+".png"),image.EncodeToPNG());}finally{UnityEngine.Object.DestroyImmediate(image);}
    }
   }}finally{camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(cameraNode);UnityEngine.Object.DestroyImmediate(root);}
  }
  public static void Run(){var output=Environment.GetEnvironmentVariable("HOTR_REVIEW420_OUTPUT");Directory.CreateDirectory(output);report=new Report();Application.logMessageReceived+=EngineLog;int exit=1;try{
   var a=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var level=JsonUtility.FromJson<LevelData>(a.levels[12].text);var hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);
   foreach(bool optimized in new[]{true,false})foreach(int target in Enumerable.Range(0,4)){
    var b=new BoardModel(level,283013);var presentation=new BoardPresentation{columns=9,rows=11,EmeraldMixed419=true,VerificationUseLegacyDensityWork=!optimized};
    for(int phase=0;phase<2;phase++){
     var before=b.Snapshot();var step=new BoardStep{kind="power",before=before};hit.Invoke(b,new object[]{b.At(3,target),step,.3f,"single-"+phase,true,-1});step.after=b.Snapshot();step.duration=1.2f;
     var expected=Enumerable.Range(0,4).Select(y=>y==target?1-phase:2).ToArray();Need(Covers(b).SequenceEqual(expected),"Only struck model casing changes; target="+target+" phase="+phase);Need(Snapshot(before).SequenceEqual(Enumerable.Range(0,4).Select(y=>y==target?2-phase:2)),"Before snapshot immutable");Need(step.damage.Count==1&&step.damage[0].id==b.At(7,target).id,"Single damage identity");presentation.Add(step,0);
     foreach(float age in new[]{0f,.29f,.31f,.41f,.43f,.7f,1.2f}){
      var draws=presentation.Sample(step,before,age,0);var drawn=Enumerable.Range(0,4).Select(y=>draws.FirstOrDefault(d=>d.key=="emeraldSleeve419"&&Mathf.RoundToInt(d.y)==y)?.atlas??0).ToArray();report.states.Add(new State{name="direct optimized="+optimized,model=Covers(b),snapshot=Snapshot(before),drawn=drawn,age=age,target=target});
      foreach(int other in Enumerable.Range(0,4).Where(y=>y!=target))Need(drawn[other]==2,"Unstruck visual casing remains intact: target="+target+" other="+other+" age="+age);
      Need(drawn[target]==(age<.42f?2-phase:1-phase),"Target stage follows its contact time");
     }
    }
   }
   Compiled(level,hit);if(Environment.GetEnvironmentVariable("HOTR_REVIEW420_GPU")=="1")GPU(level,hit,output);
   foreach(int target in Enumerable.Range(0,4)){var b=new BoardModel(level,283013);var stock=new BoosterInventory();for(int phase=0;phase<2;phase++){var result=b.UseBooster(BoosterKind.Hammer,3,target,stock);Need(result.accepted,"Actual Hammer accepted");var expected=Enumerable.Range(0,4).Select(y=>y==target?1-phase:2).ToArray();report.states.Add(new State{name="Hammer settled",model=Covers(b),target=target});Need(Covers(b).SequenceEqual(expected),"Actual Hammer settlement preserves every unstruck cover");}}
   Route(level,output);Need(report.engineErrors==0,"No native engine errors");report.status="PASS_CASING_ISOLATION420";exit=0;
  }catch(Exception e){report.status="FAIL_CASING_ISOLATION420";report.error=e.ToString();}File.WriteAllText(Path.Combine(output,"Isolation.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);}
 }
}
#endif
