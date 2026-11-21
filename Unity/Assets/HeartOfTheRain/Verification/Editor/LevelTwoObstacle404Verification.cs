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
    public static class LevelTwoObstacle404Verification {
        [Serializable] sealed class Turn {public int action,moves,crates,hits,removed;public bool accepted;public string reason;public int[] powers;}
        [Serializable] sealed class Report {public string status="RUNNING",error="",scope="Native Unity production model and presentation. Level 2 only; observed reference endpoints do not prove every hidden contact rule.";public List<string> checks=new List<string>();public List<Turn> referenceGestures=new List<Turn>();public int openingMoves,openingCrates;public bool stationaryBurst;public float burstLifetime=.52f;public int routeActions,routeMovesLeft;public List<string> routeStates=new List<string>();}
        [Serializable] sealed class CheckedMove{public string kind;public int ax,ay,bx,by;} [Serializable] sealed class CheckedRoute{public CheckedMove[] path;} static Report report;
        static void Need(bool ok,string label){if(!ok)throw new InvalidOperationException(label);report.checks.Add(label);}
        static BoardModel Open(LevelData level)=>new BoardModel(level,(uint)level.tileSeed);
        public static void Run(){
            report=new Report();int exit=1;
            try{
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var level=JsonUtility.FromJson<LevelData>(assets.levels.Single(a=>JsonUtility.FromJson<LevelData>(a.text).globalLevel==2).text);
                Need(level.columns==9&&level.rows==10&&level.activeCells.Length==90,"Full 9-column/10-row mask, 90 active cells");
                Need(level.movesProposal==30&&level.goals.Length==1&&level.goals[0].family=="crate"&&level.goals[0].count==69,"30 moves; one objective: 69 crates");
                Need(level.obstacles.Length==69&&level.obstacles.All(o=>o.family=="crate"&&o.hp==1&&!(o.x>=3&&o.x<=5&&o.y>=3)),"69 one-hit crates surround the upper central corridor");
                Need(level.initialTiles.Length==21&&level.initialTiles.All(p=>p.x>=3&&p.x<=5&&p.y>=3),"Upper central three-column corridor contains 21 regular tiles");
                Need(level.activeColors.Length==4&&level.activeColors.All(RegularTiles402.Contains),"Owner-approved four regular tile types");
                var board=Open(level);board.ValidateCampaignOpening();report.openingMoves=board.Moves;report.openingCrates=board.Goals["crate"];
                Need(board.Pieces.Values.Where(p=>p.family=="crate").All(p=>!p.Swappable&&p.FallsIn(level)),"Crates block swaps and use legacy falling policy");
                var first=board.Swap(3,4,3,3);Need(first.accepted,"Observed first Level 2 gesture accepted");board.Validate();
                Need(board.Moves==29&&board.Goals["crate"]<69,"First reference gesture consumes one move and damages crates; reference first goal count is not certified");
                report.referenceGestures.Add(Row(1,board,first));
                var second=board.Swap(5,6,6,6);report.referenceGestures.Add(Row(2,board,second));
                if(second.accepted){board.Validate();var third=board.Swap(6,6,7,6);report.referenceGestures.Add(Row(3,board,third));if(third.accepted)board.Validate();}
                // Controlled contact cases isolate the production router without refill cascades.
                var adjacent=typeof(BoardModel).GetMethod("Adjacent",BindingFlags.Instance|BindingFlags.NonPublic);
                var hit=typeof(BoardModel).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);
                var control=Open(level);var contact=new BoardStep{before=control.Snapshot(),kind="match"};
                adjacent.Invoke(control,new object[]{3,5,1,"review404_same_match",.05f,contact});
                Need(control.Goals["crate"]==68&&control.At(2,5)==null&&control.At(2,4)!=null&&control.At(2,6)!=null,"Orthogonal match contact clears one crate, not diagonal neighbors");
                adjacent.Invoke(control,new object[]{3,5,1,"review404_same_match",.05f,contact});
                Need(contact.damage.Count==1&&contact.removed.Count==1&&control.Goals["crate"]==68,"Repeated activation cannot double-count a destroyed crate");
                control=Open(level);contact=new BoardStep{before=control.Snapshot(),kind="power"};
                hit.Invoke(control,new object[]{control.At(4,0),contact,.05f,"review404_power",true,1});
                Need(control.At(4,0)==null&&control.Goals["crate"]==68&&contact.removed.Count==1,"Direct power contact clears a one-hit crate and one objective");
                Need(control.Moves==30&&control.Turn==0,"Damage router itself never charges additional moves");
                var restored=BoardModel.FromCheckpoint(level,Open(level).Checkpoint());
                Need(restored.Goals["crate"]==69&&restored.Pieces.Values.Count(p=>p.family=="crate")==69,"Opening checkpoint restores crates and objective exactly");
                var phase=first.steps.First(s=>s.removed.Any(r=>r.piece.family=="crate"));var view=new BoardPresentation{columns=9,rows=10};
                foreach(var binding in assets.debrisProfiles){var p=JsonUtility.FromJson<DebrisProfile>(binding.metadata.text);foreach(var piece in p.pieces){if(piece.scaleMultiplier<=0)piece.scaleMultiplier=1;if(piece.spinMultiplier<=0)piece.spinMultiplier=1;}view.profiles.Add(binding.family,p);}view.PrepareDebrisGeometry();view.Add(phase,0);
                var a=view.Sample(phase,phase.after,.20f,0);var b=view.Sample(phase,phase.after,.40f,0);
                var chipsA=a.Where(d=>d.bank=="obstacle"&&d.key.StartsWith("crate/Wood_Tumble_",StringComparison.Ordinal)).ToArray();
                var chipsB=b.Where(d=>d.bank=="obstacle"&&d.key.StartsWith("crate/Wood_Tumble_",StringComparison.Ordinal)).ToArray();
                Need(chipsA.Length>0&&chipsB.Length>0,"Separate wood fragments remain visible during destruction");
                Need(chipsA.All(d=>d.masked)&&chipsB.All(d=>d.masked),"Wood fragments are masked to the board");
                Need(chipsA.Zip(chipsB,(x,y)=>Math.Abs(x.x-y.x)+Math.Abs(x.y-y.y)>.001f).Any(m=>m),"Independent wood fragments move between sampled times");
                var burstA=a.FirstOrDefault(d=>d.key=="crateBurst325");var burstB=b.FirstOrDefault(d=>d.key=="crateBurst325");
                report.stationaryBurst=burstA!=null&&burstB!=null&&burstA.x==burstB.x&&burstA.y==burstB.y;
                Need(report.stationaryBurst,"Reproduced fixed-center precomposed crate burst (visual finding)");
                Need(!view.Sample(phase,phase.after,.70f,0).Any(d=>d.key=="crateBurst325"),"Fixed-center burst retires before 0.70 seconds");
                var removedIds=new HashSet<int>(phase.removed.Where(r=>r.piece.family=="crate").Select(r=>r.piece.id));
                Need(!b.Any(d=>d.key=="crate_1"&&removedIds.Contains(d.pieceId)),"Destroyed crate bodies are absent after contact retirement");
                // Replay only the already legal default-seed full Level 2 path, without tools or seed search.
                board=Open(level);var route=JsonUtility.FromJson<CheckedRoute>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("HOTR_REVIEW404_NATIVE_OUTPUT")),"CheckedRoute.json")));foreach(var cell in route.path){
                    var result=cell.kind=="tap"?board.Tap(cell.ax,cell.ay):board.Swap(cell.ax,cell.ay,cell.bx,cell.by);Need(result.accepted,"Default-seed clear action "+(report.routeActions+1)+" accepted");board.Validate();report.routeActions++;report.routeStates.Add(board.Moves+"/"+board.Goals["crate"]);
                    var copy=BoardModel.FromCheckpoint(level,board.Checkpoint());Need(JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(copy.Checkpoint()),"Settled action "+report.routeActions+" checkpoint round-trip");
                }
                Need(board.Status=="Won"&&board.Goals["crate"]==0,"Default-seed Level 2 route clears without tools or Continue");report.routeMovesLeft=board.Moves;
                report.status="PASS_LEVEL2_NATIVE404";exit=0;
            }catch(Exception e){report.status="FAIL_LEVEL2_NATIVE404";report.error=e.ToString();}
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW404_NATIVE_OUTPUT");if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);
        }
        static Turn Row(int action,BoardModel board,TurnResult result)=>new Turn{action=action,accepted=result.accepted,reason=result.reason,moves=board.Moves,crates=board.Goals["crate"],hits=result.steps.Sum(s=>s.damage.Count(d=>d.family=="crate")),removed=result.steps.Sum(s=>s.removed.Count(r=>r.piece.family=="crate")),powers=board.Pieces.Values.Where(p=>p.family=="power").Select(p=>p.power).ToArray()};
    }
}
#endif
