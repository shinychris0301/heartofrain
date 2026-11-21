#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public static class LevelThreeObstacle405Verification {
        [Serializable] sealed class Move{public string kind;public int ax,ay,bx,by;}
        [Serializable] sealed class Route{public Move[] path;}
        [Serializable] sealed class Turn{public int action,moves,crates,reinforcementHits,crateRemovals,crateFalls;public bool accepted;public string reason;public int[] powers;}
        [Serializable] sealed class Report{public string status="RUNNING",error="",scope="Native Unity production model and presentation; Level 3 only. Controlled HP tests verify local rules, not all hidden reference rules.";public List<string> checks=new List<string>();public List<Turn> referenceGestures=new List<Turn>();public List<Turn> clearRoute=new List<Turn>();public int routeActions,routeMovesLeft,reinforcementHits,crateRemovals;public bool stationaryBurst;}
        static Report report;
        static void Need(bool ok,string label){if(!ok)throw new InvalidOperationException(label);report.checks.Add(label);}
        static BoardModel Open(LevelData level)=>new BoardModel(level,(uint)level.tileSeed);
        static BoardPresentation View(M46Assets assets,BoardStep phase){var view=new BoardPresentation{columns=9,rows=9};foreach(var binding in assets.debrisProfiles){var p=JsonUtility.FromJson<DebrisProfile>(binding.metadata.text);foreach(var piece in p.pieces){if(piece.scaleMultiplier<=0)piece.scaleMultiplier=1;if(piece.spinMultiplier<=0)piece.spinMultiplier=1;}view.profiles.Add(binding.family,p);}view.PrepareDebrisGeometry();view.Add(phase,0);return view;}
        static Turn Row(int action,BoardModel board,TurnResult result){var row=new Turn{action=action,accepted=result.accepted,reason=result.reason,moves=board.Moves,crates=board.Goals["crate"],powers=board.Pieces.Values.Where(p=>p.family=="power").Select(p=>p.power).ToArray()};foreach(var s in result.steps){row.reinforcementHits+=s.damage.Count(d=>d.family=="crate"&&d.beforeHP==2&&d.afterHP==1);row.crateRemovals+=s.removed.Count(r=>r.piece.family=="crate");var ids=new HashSet<int>(s.before.pieces.Where(p=>p.family=="crate").Select(p=>p.id));row.crateFalls+=s.motion.Count(m=>ids.Contains(m.id));}return row;}
        public static void Run(){
            report=new Report();int exit=1;string output=Environment.GetEnvironmentVariable("HOTR_REVIEW405_NATIVE_OUTPUT");if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");
            try{
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var level=JsonUtility.FromJson<LevelData>(assets.levels.Single(a=>JsonUtility.FromJson<LevelData>(a.text).globalLevel==3).text);
                Need(level.columns==9&&level.rows==9&&level.activeCells.Length==81,"Full 9x9 mask, 81 active cells");
                Need(level.movesProposal==30&&level.goals.Length==1&&level.goals[0].family=="crate"&&level.goals[0].count==40,"30 moves and 40 crate objects as the objective, not 60 hit points");
                Need(level.obstacles.Length==40&&level.obstacles.Count(o=>o.family=="crate"&&o.hp==1&&o.y>=5)==20&&level.obstacles.Count(o=>o.family=="crate"&&o.hp==2&&o.y<=3)==20,"20 plain upper crates and 20 reinforced lower crates");
                Need(level.initialTiles.Length==41&&level.activeColors.Length==4&&level.activeColors.All(RegularTiles402.Contains),"41 opening regular tiles and four approved color IDs");
                Need(assets.bodies.Any(b=>b.key=="crate_1")&&assets.bodies.Any(b=>b.key=="crate_2"),"Separate plain/reinforced visual bindings");
                var board=Open(level);board.ValidateCampaignOpening();
                var first=board.Swap(4,6,4,5);Need(first.accepted&&board.Moves==29,"Reference-direction first swap is accepted and costs one move");board.Validate();report.referenceGestures.Add(Row(1,board,first));
                var second=board.Swap(4,5,5,5);report.referenceGestures.Add(Row(2,board,second));if(second.accepted){board.Validate();var third=board.Swap(0,4,1,4);report.referenceGestures.Add(Row(3,board,third));if(third.accepted)board.Validate();}
                var hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);
                var control=Open(level);var target=control.At(0,3);int id=target.id;Need(target.family=="crate"&&target.hp==2,"Controlled test uses a real authored reinforced crate");
                var phase=new BoardStep{before=control.Snapshot(),kind="match",duration=.28f};
                hit.Invoke(control,new object[]{target,phase,.05f,"review405_first_contact",false,1});phase.after=control.Snapshot();
                Need(control.At(0,3)?.hp==1&&control.Goals["crate"]==40&&phase.removed.Count==0,"First hit removes reinforcement, retains the crate and does not debit the goal");
                Need(phase.damage.Count==1&&phase.damage[0].beforeHP==2&&phase.damage[0].afterHP==1,"Damage event carries the 2-to-1 stage transition");
                hit.Invoke(control,new object[]{control.At(0,3),phase,.05f,"review405_first_contact",false,1});
                Need(control.At(0,3)?.hp==1&&phase.damage.Count==1,"Repeated contact from one activation cannot remove both layers");
                var restored=BoardModel.FromCheckpoint(level,control.Checkpoint());Need(restored.At(0,3)?.hp==1&&restored.Goals["crate"]==40,"Checkpoint preserves partially damaged reinforcement without awarding a clear");
                var view=View(assets,phase);var early=view.Sample(phase,phase.after,.08f,0);var a=view.Sample(phase,phase.after,.25f,0);var b=view.Sample(phase,phase.after,.45f,0);
                Need(early.Any(d=>d.pieceId==id&&d.key=="crate_2")&&a.Any(d=>d.pieceId==id&&d.key=="crate_1"),"Presentation changes from reinforced to plain body at the first hit");
                var stripsA=a.Where(d=>d.key.StartsWith("crate/Strap_Tumble_",StringComparison.Ordinal)).ToArray();var stripsB=b.Where(d=>d.key.StartsWith("crate/Strap_Tumble_",StringComparison.Ordinal)).ToArray();
                Need(stripsA.Length>0&&stripsB.Length>0&&stripsA.All(d=>d.masked),"First-hit reinforcement debris exists and remains board-masked");
                Need(stripsA.Zip(stripsB,(x,y)=>Math.Abs(x.x-y.x)+Math.Abs(x.y-y.y)>.001f).Any(x=>x),"Reinforcement fragments move independently");
                Need(!a.Any(d=>d.key=="crateBurst325"),"First-hit reinforcement loss does not use the final wood burst");
                var final=new BoardStep{before=restored.Snapshot(),kind="power",duration=.28f};hit.Invoke(restored,new object[]{restored.At(0,3),final,.05f,"review405_second_contact",true,1});final.after=restored.Snapshot();
                Need(restored.At(0,3)==null&&restored.Goals["crate"]==39&&final.removed.Count==1,"Second distinct hit removes one crate and exactly one objective");
                Need(restored.Moves==30&&restored.Turn==0,"Isolated damage routing does not charge extra moves");
                var wood=View(assets,final);var wa=wood.Sample(final,final.after,.25f,0);var wb=wood.Sample(final,final.after,.45f,0);
                Need(wa.Any(d=>d.key.StartsWith("crate/Wood_Tumble_",StringComparison.Ordinal))&&!wa.Any(d=>d.key.StartsWith("crate/Strap_Tumble_",StringComparison.Ordinal)),"Final hit sheds wood, not already-removed reinforcement");
                Need(!wb.Any(d=>d.pieceId==id&&d.key=="crate_1"),"Final hit retires the crate body after contact");
                var burstA=wa.FirstOrDefault(d=>d.key=="crateBurst325");var burstB=wb.FirstOrDefault(d=>d.key=="crateBurst325");report.stationaryBurst=burstA!=null&&burstB!=null&&burstA.x==burstB.x&&burstA.y==burstB.y;
                Need(report.stationaryBurst&&!wood.Sample(final,final.after,.70f,0).Any(d=>d.key=="crateBurst325"),"Known centered burst reproduced and retired before 0.70 seconds");
                board=Open(level);var route=JsonUtility.FromJson<Route>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(output),"CheckedRoute.json")));
                foreach(var move in route.path){var result=move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);Need(result.accepted,"Checked clear action "+(report.routeActions+1)+" accepted");board.Validate();report.routeActions++;var row=Row(report.routeActions,board,result);report.clearRoute.Add(row);report.reinforcementHits+=row.reinforcementHits;report.crateRemovals+=row.crateRemovals;var copy=BoardModel.FromCheckpoint(level,board.Checkpoint());Need(JsonUtility.ToJson(copy.Checkpoint())==JsonUtility.ToJson(board.Checkpoint()),"Settled action "+report.routeActions+" round-trips its checkpoint");}
                Need(board.Status=="Won"&&board.Goals["crate"]==0&&report.reinforcementHits==20&&report.crateRemovals==40,"Full clear removes all 20 reinforcements and 40 crates exactly once");report.routeMovesLeft=board.Moves;
                report.status="PASS_LEVEL3_NATIVE405";exit=0;
            }catch(Exception e){report.status="FAIL_LEVEL3_NATIVE405";report.error=e.ToString();}
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
