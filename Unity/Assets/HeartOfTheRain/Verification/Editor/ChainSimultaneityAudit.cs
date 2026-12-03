#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
namespace HeartOfTheRain.Verification {
 // Diagnostic: how far playback delays a chained power after the moment the
 // parent's blast reaches it, and which presentation rule causes the delay.
 public static class ChainSimultaneityAudit {
  [Serializable] public class FamilyRow {public string family;public int scenarios,children,delayed,inverted,siblingGroups,splitSiblingGroups,lateTriggers;public float maxLateTrigger;public float maxDelay,totalDelay,maxSiblingSpread;public List<string> causes=new List<string>();}
  [Serializable] public class Sample {public string scenario,cause,blockerFamily;public int track,blockerTrack;public float natural,start,delay,blockerNatural;}
  [Serializable] public class Report {public string status,utc,scope="Editor model + BoardPlayback.Build on live Chapter 1 boards with injected powers; presentation clock only.";public int levels,scenarios,children,delayed,orderViolations,removalViolations,mutations,withinStepOrder;public List<FamilyRow> families=new List<FamilyRow>();public List<Sample> samples=new List<Sample>();public List<string> errors=new List<string>();}
  static readonly HashSet<string> Plain=new HashSet<string>{"gem","power"};
  public static void Run(){
   var r=new Report{utc=DateTime.UtcNow.ToString("o")};var rows=new Dictionary<string,FamilyRow>();var causeCount=new Dictionary<string,Dictionary<string,int>>();
   try{
    var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
    int[][] kindSets={new[]{21,21,21},new[]{4,21,5},new[]{5,4,21},new[]{21,4,4},new[]{11,21,5}};
    for(int level=0;level<ui.boards.levels.Length;level++){
     LevelData data;try{data=JsonUtility.FromJson<LevelData>(ui.boards.levels[level].text);var probe=new BoardModel(RegularTiles402.Upgrade(data));}catch(Exception){continue;}
     r.levels++;
     var b0=new BoardModel(RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(ui.boards.levels[level].text)));
     var anchors=b0.Pieces.Values.Where(p=>!Plain.Contains(p.family)&&(p.ownerId==0||p.IsAnchor)).GroupBy(p=>p.family).ToList();
     var targets=new List<Tuple<string,Piece>>();
     foreach(var g in anchors){var list=g.OrderBy(p=>p.y).ThenBy(p=>p.x).ToList();foreach(int pick in new[]{0,list.Count/2,list.Count-1}.Distinct())targets.Add(Tuple.Create(g.Key,list[pick]));}
     // Control: a gem far from obstacles where one exists.
     var control=b0.Pieces.Values.Where(p=>p.family=="gem").OrderByDescending(p=>b0.Pieces.Values.Where(q=>!Plain.Contains(q.family)).Select(q=>Math.Abs(q.x-p.x)+Math.Abs(q.y-p.y)).DefaultIfEmpty(99).Min()).FirstOrDefault();
     if(control!=null)targets.Add(Tuple.Create("none",control));
     foreach(var t in targets)foreach(var kinds in kindSets){
      var b=new BoardModel(RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(ui.boards.levels[level].text)));
      var o=t.Item2;
      var cells=b.Pieces.Values.Where(p=>p.family=="gem"&&Math.Max(Math.Abs(p.x-o.x),Math.Abs(p.y-o.y))<=2&&!(p.x==o.x&&p.y==o.y)).OrderBy(p=>Math.Abs(p.x-o.x)+Math.Abs(p.y-o.y)).ThenBy(p=>p.y).ThenBy(p=>p.x).Take(kinds.Length).ToList();
      if(cells.Count<2)continue;
      bool ok=true;for(int i=0;i<cells.Count;i++)ok&=b.InjectReviewPower(cells[i].x,cells[i].y,kinds[i]);if(!ok)continue;
      string name="L"+(level+1)+"_"+t.Item1+"@"+o.x+","+o.y+"_"+string.Join("-",kinds);
      TurnResult turn;try{turn=b.Tap(cells[0].x,cells[0].y);}catch(Exception e){r.errors.Add(name+": "+e.GetType().Name+" "+e.Message);continue;}
      if(!turn.accepted)continue;
      string rawBefore=JsonUtility.ToJson(turn);
      List<BoardStep> built;try{built=BoardPlayback.Build(turn.steps,b.Level);}catch(Exception e){r.errors.Add(name+" build: "+e.Message);continue;}
      if(JsonUtility.ToJson(turn)!=rawBefore){r.mutations++;if(r.errors.Count<40)r.errors.Add(name+": playback changed the model steps");}
      foreach(var s in built)Integrity(s,name,r,turn.steps);
      r.scenarios++;
      string fkey=t.Item1+(b.Level.UsesTurtleRoll?"|turtle":level<50?"|ch1":level<100?"|ch2":"|ch3");
      if(!rows.TryGetValue(fkey,out var row)){row=new FamilyRow{family=fkey};rows[fkey]=row;causeCount[fkey]=new Dictionary<string,int>();}
      row.scenarios++;
      foreach(var s in built){if(s.playbackTracks==null||s.playbackTracks.Count<2)continue;Analyse(s,name,row,causeCount[fkey],r,b.Level);}
     }
    }
   }catch(Exception e){r.errors.Add(e.ToString());}
   foreach(var row in rows.Values.OrderBy(x=>x.family)){row.causes=causeCount[row.family].OrderByDescending(k=>k.Value).Select(k=>k.Key+"="+k.Value).ToList();r.families.Add(row);r.children+=row.children;r.delayed+=row.delayed;}
   r.status=r.errors.Count==0&&r.orderViolations+r.removalViolations+r.mutations==0?"PASS_CHAIN_ORDER":"FAIL_CHAIN_ORDER";Debug.Log("CHAIN_AUDIT "+r.status+" delayed="+r.delayed+" order="+r.orderViolations+" removal="+r.removalViolations+" mutations="+r.mutations+" withinStep="+r.withinStepOrder);
   var folder=Path.GetFullPath("../.runtime/ChainAudit");Directory.CreateDirectory(folder);
   File.WriteAllText(Path.Combine(folder,Environment.GetEnvironmentVariable("HOTR_CHAIN_AUDIT_NAME")??"report.json"),JsonUtility.ToJson(r,true));
   EditorApplication.Exit(r.status=="PASS_CHAIN_ORDER"?0:1);
  }
  // Hits on one obstacle keep model order on screen; an obstacle never
  // leaves before the hit that removes it.
  static void Integrity(BoardStep merged,string name,Report r,List<BoardStep> raw){
   // Across chained power-ups (what playback schedules), hits on one obstacle
   // keep model order. Order inside one model step is the model's own.
   var tracks=merged.playbackTracks!=null&&merged.playbackTracks.Count>0?merged.playbackTracks:new List<PlaybackTrack>{new PlaybackTrack{step=merged}};
   var last=new Dictionary<int,float>();var lastAny=new Dictionary<int,float>();
   foreach(var t in tracks){var mine=new Dictionary<int,float>();
    foreach(var d in t.Shown.damage){float time=merged.playbackTracks!=null?BoardPlayback.TrackTime(t,d.time):d.time,prior;
     if(last.TryGetValue(d.id,out prior)&&time<prior-.0001f){r.orderViolations++;if(r.errors.Count<40)r.errors.Add(name+": cross-power hit order "+d.family+" "+d.id+" "+time+"<"+prior+" retimed="+(t.view!=null));}
     if(mine.TryGetValue(d.id,out prior)&&time<prior-.0001f)r.withinStepOrder++;
     mine[d.id]=Math.Max(mine.TryGetValue(d.id,out prior)?prior:time,time);}
    foreach(var k in mine){last[k.Key]=Math.Max(last.TryGetValue(k.Key,out float o)?o:k.Value,k.Value);lastAny[k.Key]=last[k.Key];}
   }
   float ghost=merged.damage.Where(d=>d.family=="ghostbox").Select(d=>d.time).DefaultIfEmpty(float.NegativeInfinity).Max();
   foreach(var x in merged.removed){float hit;
    if(x.cause=="ghost_release"&&x.time<ghost-.0001f){r.removalViolations++;if(r.errors.Count<40)r.errors.Add(name+": spirit boxes released before a later hit");}
    if(x.cause=="obstacle"&&lastAny.TryGetValue(x.piece.id,out hit)&&x.time<hit-.0001f){
     bool sameStep=tracks.Any(t=>t.Shown.removed.Any(y=>y.piece.id==x.piece.id)&&t.Shown.damage.Any(y=>y.id==x.piece.id&&(merged.playbackTracks!=null?BoardPlayback.TrackTime(t,y.time):y.time)>=hit-.0001f));
     if(sameStep)r.withinStepOrder++;else{r.removalViolations++;if(r.errors.Count<40)r.errors.Add(name+": "+x.piece.family+" removed before a later power's hit");}}}
  }
  static float Local(float time,PlaybackTrack t)=>BoardPlayback.ClockTime(time,t.leadIn,0,0,t.windup);
  static void Analyse(BoardStep merged,string name,FamilyRow row,Dictionary<string,int> causes,Report r,LevelData level){
   var parents=new Dictionary<int,PlaybackTrack>();var lastDamage=new Dictionary<int,Tuple<float,int,string>>();var cover=new Dictionary<int,Tuple<float,int,string>>();
   var naturals=new List<float>();var byParent=new Dictionary<int,List<int>>();
   for(int i=0;i<merged.playbackTracks.Count;i++){
    var t=merged.playbackTracks[i];var s=t.Shown;
    float natural=s.triggerTime;int parentIndex=-1;
    if(s.kind=="power"&&parents.TryGetValue(s.triggerOriginId,out var parent)){natural=BoardPlayback.TrackTime(parent,s.triggerTime-parent.step.triggerTime);parentIndex=merged.playbackTracks.IndexOf(parent);}
    naturals.Add(natural);
    if(i>0&&s.kind=="power"){
     row.children++;
     if(!byParent.TryGetValue(parentIndex,out var sib)){sib=new List<int>();byParent[parentIndex]=sib;}sib.Add(i);
     float delay=t.start-natural;
     // Was this power's cell struck earlier by another blast than the hit that fired it?
     var src=s.removed.FirstOrDefault(x=>x.cause=="source");
     if(src!=null){float earliest=float.PositiveInfinity;
      for(int j=0;j<merged.playbackTracks.Count;j++){if(j==i)continue;var o=merged.playbackTracks[j];if(o.step.powerPlan==null)continue;
       foreach(var c in o.step.powerPlan.tiles??new ReviewTile[0])if(c.hit>=0&&c.x==src.piece.x&&c.y==src.piece.y)earliest=Math.Min(earliest,BoardPlayback.TrackTime(o,c.hit));}
      if(earliest<natural-.05f){row.lateTriggers++;row.maxLateTrigger=Math.Max(row.maxLateTrigger,natural-earliest);}}
     if(delay>.05f){
      row.delayed++;row.totalDelay+=delay;row.maxDelay=Math.Max(row.maxDelay,delay);
      string cause="other";int blocker=-1;string fam="";float best=float.NegativeInfinity;
      foreach(var d in s.damage){
       if(lastDamage.TryGetValue(d.id,out var prev)){float c=prev.Item1-Local(d.time,t)+.001f;if(c>best){best=c;cause="repeat-hit";blocker=prev.Item2;fam=prev.Item3;}}
       if(cover.TryGetValue(d.id,out var cv)){float c=cv.Item1-Local(d.time,t);if(c>best){best=c;cause="casing-wait";blocker=cv.Item2;fam=cv.Item3;}}
      }
      if(Math.Abs(best-t.start)>.01f){cause=s.emissions!=null||merged.playbackTracks.Take(i).Any(x=>x.step.emissions!=null)?"emission":"other";blocker=-1;fam="";}
      bool inverted=blocker>=0&&naturals[blocker]>natural+.05f;if(inverted)row.inverted++;
      if(cause=="other"&&parentIndex>=0){int pk=merged.playbackTracks[parentIndex].step.powerPlan?.kind??-1,ck=s.powerPlan?.kind??-1;bool rockets=(pk==4||pk==5)&&(ck==4||ck==5);bool fell=false,rolled=false;for(int j=parentIndex+1;j<i;j++){var st=merged.playbackTracks[j].step;fell|=st.kind=="gravity";rolled|=st.turtleRoll!=null;}cause=(rockets?"rocket-to-rocket-refill":"other:"+pk+">"+ck)+(fell?"+refill":"")+(rolled?"+roll":"");}
      string key=cause+(fam!=""?":"+fam:"")+(inverted?":inverted":"");causes.TryGetValue(key,out int n);causes[key]=n+1;
      if(r.samples.Count(x=>x.cause==row.family)<6)r.samples.Add(new Sample{scenario=name+" "+row.family,track=i,natural=natural,start=t.start,delay=delay,cause=cause,blockerTrack=blocker,blockerFamily=fam,blockerNatural=blocker>=0?naturals[blocker]:-1});
     }
    }
    foreach(var x in s.removed)if(x.cause=="source")parents[x.piece.id]=t;
    foreach(var d in s.damage){float time=BoardPlayback.TrackTime(t,d.time);lastDamage[d.id]=Tuple.Create(time,i,d.family);if(d.beforeCoverHP>0&&d.family!="cameraBinding")cover[d.id]=Tuple.Create(time+.8f,i,d.family);}
   }
   // Siblings hit by one parent within 50 ms of each other should start together.
   foreach(var g in byParent.Values){
    var ordered=g.OrderBy(i=>naturals[i]).ToList();
    for(int a=0;a<ordered.Count;a++){var group=ordered.Where(i=>Math.Abs(naturals[i]-naturals[ordered[a]])<=.05f).ToList();if(group.Count<2||group[0]!=ordered[a])continue;row.siblingGroups++;
     float spread=group.Max(i=>merged.playbackTracks[i].start)-group.Min(i=>merged.playbackTracks[i].start);if(spread>.1f)row.splitSiblingGroups++;row.maxSiblingSpread=Math.Max(row.maxSiblingSpread,spread);}
   }
  }
 }
}
#endif
