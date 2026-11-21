#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.PreLevel;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public static class LevelFourFloor406Verification {
        [Serializable] sealed class Move{public string kind,label;public int ax,ay,bx,by,expectedMoves,expectedGoal;public bool knownGoal;}
        [Serializable] sealed class Route{public Move[] path;}
        [Serializable] sealed class Row{public int action,moves,unpainted,covered;public bool accepted,knownGoal,goalMatches;public string reason,label;}
        [Serializable] sealed class Report{public string status="RUNNING",error="",scope="Native Unity production Level 4 floor model, checkpoint and introduction plan. Reference observations are bounded; no complete hidden-rule or human-balance certification.";public List<string> checks=new List<string>();public List<Row> referenceMoves=new List<Row>();public List<Row> clearRoute=new List<Row>();public Cell[] referenceFirstCovered;public int routeActions,routeMovesLeft,checkpointRejections;}
        static Report report;static void Need(bool yes,string name){if(!yes)throw new InvalidOperationException(name);report.checks.Add(name);}
        static BoardModel Open(LevelData l)=>new BoardModel(l,(uint)l.tileSeed);
        static void Reject(LevelData l,BoardCheckpoint state,string label){bool rejected=false;try{BoardModel.FromCheckpoint(l,state);}catch{rejected=true;}Need(rejected,label);report.checkpointRejections++;}
        static Row RowAt(int action,BoardModel m,TurnResult r)=>new Row{action=action,accepted=r.accepted,reason=r.reason,moves=m.Moves,unpainted=m.Goals["floor"],covered=m.CoveredFloor.Count};
        public static void Run(){
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW406_NATIVE_OUTPUT");if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");report=new Report();int exit=1;
            try{
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");var campaign=assets.levels.Select(a=>JsonUtility.FromJson<LevelData>(a.text)).ToArray();var level=campaign.Single(l=>l.globalLevel==4);
                Need(level.columns==9&&level.rows==9&&level.activeCells.Length==77,"9x9 board with 77 active cells");
                Need(level.activeCells.All(c=>!(c.x==0||c.x==8)||c.y!=0&&c.y!=8),"Only four corner cells are outside the board");
                Need(level.initialTiles.Length==77&&level.obstacles.Length==0,"Every active cell starts with a regular tile; no crate or other obstacle body");
                Need(level.movesProposal==30&&level.goals.Length==1&&level.goals[0].family=="floor"&&level.goals[0].count==76,"30 moves and 76 uncovered targets");
                Need(level.coveredFloorCells.Length==1&&level.coveredFloorCells[0].x==4&&level.coveredFloorCells[0].y==4&&!level.soilMode,"One center floor seed; Soil mode is off");
                Need(level.tilePaletteVersion==1&&level.activeColors.Length==4&&level.activeColors.All(RegularTiles402.Contains),"Four approved regular tile types");
                var cards=ObstacleIntroductionRules.Plan(level,campaign,3,false,false);Need(cards.Length==1&&cards[0].Family=="floor","Current first-start plan includes exactly the floor introduction");
                Need(ObstacleIntroductionRules.Plan(level,campaign,3,true,false).Length==0,"Retry does not repeat the first-encounter card");
                var model=Open(level);model.ValidateCampaignOpening();var snap=model.Snapshot();snap.coveredFloorCells[0].x=0;Need(model.CoveredFloor.SetEquals(new[]{model.Key(4,4)}),"Snapshot floor coordinates are detached from live state");
                var reference=JsonUtility.FromJson<Route>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(output),"ReferenceMoves.json")));
                foreach(var move in reference.path){var result=move.kind=="tap"?model.Tap(move.ax,move.ay):model.Swap(move.ax,move.ay,move.bx,move.by);var row=RowAt(report.referenceMoves.Count+1,model,result);row.label=move.label;row.knownGoal=move.knownGoal;row.goalMatches=!move.knownGoal||move.expectedGoal==model.Goals["floor"];report.referenceMoves.Add(row);if(!result.accepted)break;model.Validate();if(report.referenceMoves.Count==1){Need(model.Moves==29&&model.Goals["floor"]==73,"Reference first gesture matches 29 moves and 73 uncovered cells");var expected=new[]{model.Key(4,4),model.Key(4,3),model.Key(5,3),model.Key(6,3)};Need(model.CoveredFloor.SetEquals(expected),"Reference first floor shape matches all four observed cells");report.referenceFirstCovered=model.Snapshot().coveredFloorCells;var restored=BoardModel.FromCheckpoint(level,model.Checkpoint());Need(restored.CoveredFloor.SetEquals(model.CoveredFloor)&&restored.Goals["floor"]==73,"First expanded floor survives save/restore");}}
                var opening=Open(level).Checkpoint();Need(opening.version==2,"Floor uses checkpoint v2");var bad=JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(opening));bad.board.coveredFloorCells=null;Reject(level,bad,"Missing floor state is rejected");bad=JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(opening));bad.board.coveredFloorCells[0]=new Cell(0,0);Reject(level,bad,"Inactive corner coverage is rejected");bad=JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(opening));bad.board.goals.Single(g=>g.family=="floor").count=75;Reject(level,bad,"Wrong uncovered goal count is rejected");bad=JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(opening));bad.board.coveredFloorCells=new[]{new Cell(4,4),new Cell(4,4)};Reject(level,bad,"Duplicate painted cell is rejected");
                model=Open(level);var route=JsonUtility.FromJson<Route>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(output),"CheckedRoute.json")));
                foreach(var move in route.path){var before=new HashSet<int>(model.CoveredFloor);var result=move.kind=="tap"?model.Tap(move.ax,move.ay):model.Swap(move.ax,move.ay,move.bx,move.by);Need(result.accepted,"Checked action "+(report.routeActions+1)+" accepted");model.Validate();report.routeActions++;report.clearRoute.Add(RowAt(report.routeActions,model,result));Need(before.IsSubsetOf(model.CoveredFloor)&&model.CoveredFloor.IsSubsetOf(model.Active)&&model.Goals["floor"]==77-model.CoveredFloor.Count,"Floor persists under matches/refill; action "+report.routeActions);
                    foreach(var phase in result.steps)Need(phase.after.coveredFloorCells.Length>=phase.before.coveredFloorCells.Length&&phase.after.goals.Single(g=>g.family=="floor").count==77-phase.after.coveredFloorCells.Length&&phase.after.pieces.All(p=>model.Inside(p.x,p.y)),"Phase "+phase.kind+" keeps mask, floor monotonicity and exact remaining goal");
                    var copy=BoardModel.FromCheckpoint(level,model.Checkpoint());Need(JsonUtility.ToJson(copy.Checkpoint())==JsonUtility.ToJson(model.Checkpoint()),"Action "+report.routeActions+" checkpoint restores exact floor and board");}
                Need(model.Status=="Won"&&model.CoveredFloor.Count==77&&model.Goals["floor"]==0,"Full default-seed route covers all 77 cells without a tool or Continue");report.routeMovesLeft=model.Moves;report.status="PASS_LEVEL4_NATIVE406";exit=0;
            }catch(Exception e){report.status="FAIL_LEVEL4_NATIVE406";report.error=e.ToString();}
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));Debug.Log(report.status+" "+report.error);EditorApplication.Exit(exit);
        }
    }
}
#endif
