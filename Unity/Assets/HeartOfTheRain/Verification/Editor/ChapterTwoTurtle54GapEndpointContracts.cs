#if UNITY_EDITOR
using System;using System.Linq;using System.Collections.Generic;using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {public static partial class ChapterTwoTurtle54Verification {
 static void QualifyGapEndpointObservations(Case data,List<BoardStep> queue,TurnResult turn){
  string rawBefore=UnityEngine.JsonUtility.ToJson(turn);Check(data.name=="GapTopEntry"&&queue.Count>0,"Only the labelled gap component may add spawned endpoint observations.");
  var level=UnityEngine.JsonUtility.FromJson<LevelData>(data.definitionJson);float end=queue.Sum(p=>p.duration),anchor=queue.Take(queue.Count-1).Sum(p=>p.duration);var final=queue.Last().after;
  foreach(var e in data.gapBirthExpectations){
   var piece=final.pieces.SingleOrDefault(p=>p.id==e.id);Check(e.spawned&&e.family=="gem"&&piece!=null&&piece.family==e.family&&piece.color==e.color&&piece.x==e.toX&&piece.y==e.toY,"Gap endpoint must retain its exact top-born identity/color/destination in the final same-action snapshot.");
   Check(!turn.steps.Skip(e.rawStepIndex+1).Any(s=>s.motion.Any(m=>m.id==e.id)||s.removed.Any(r=>r.piece.id==e.id)),"A later motion/removal makes the proposed idle endpoint unavailable.");
   Check(end+.0002f>=e.motionEnd,"The idle observation cannot precede its own compiled motion end.");
   e.allowEndpoint=true;e.endpointPhaseIndex=-1;e.endpointPhasePrefix=end;e.endpointClockAnchorPrefix=anchor;e.endpointStart=end+TileFall.LandingSeconds+.02f;e.endpointEnd=e.endpointStart+.5f;e.endpointX=e.toX;e.endpointY=e.toY;
   var view=new BoardPresentation{columns=level.columns,rows=level.rows,left=-.5f,right=level.columns-.5f,bottom=-.5f,TurtleRoll51=true,ReferenceChapterTwo=true,CabinetColors431=true};float prefix=0;foreach(var phase in queue){view.Add(phase,prefix);prefix+=phase.duration;}
   foreach(float time in new[]{e.endpointStart+.0001f,(e.endpointStart+e.endpointEnd)*.5f,e.endpointEnd-.0001f}){var body=view.Sample(null,final,time,0).Where(d=>d.bank=="body"&&d.pieceId==e.id&&d.alpha>.1f).ToArray();Check(body.Length==1&&body[0].key==BoardPresentation.BodyKey(piece)&&Math.Abs(body[0].x-e.endpointX)<.015f&&Math.Abs(body[0].y-e.endpointY)<.015f,"Dated same-action idle endpoint has no unique native sampler body at its true destination.");}
  }Check(rawBefore==UnityEngine.JsonUtility.ToJson(turn),"Qualifying endpoint observations changed the raw model turn.");
 }
}}
#endif
