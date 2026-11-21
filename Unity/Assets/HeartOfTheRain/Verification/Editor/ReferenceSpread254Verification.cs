#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Isolated model reproduction of the observed Level 4 tutorial action.
    // This fixture is not a shipped level or proof of all reference rules.
    public static class ReferenceSpread254Verification {
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity floor propagation; synthetic reference-center fixture only. No active Level 4, rendered Android, or full-rule parity claim.";
            public int openingRemaining,firstMatchRemaining,firstSettledRemaining,firstMoves;
            public int noSourceRemaining,matchedFloorRemaining,rocketPhaseRemaining,rocketCoveredCells;
            public bool savedAfterFirstTurn,wonOnFinalCell,legacyLevelUnchanged;
            public string[] firstPhases;
        }
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static int Remaining(BoardSnapshot state)=>state.goals.Single(g=>g.family=="floor").count;
        static LevelData Fixture(Cell[] floor=null){
            var cells=new List<Cell>();var gems=new List<GemCell>();
            for(int y=0;y<9;y++)for(int x=0;x<9;x++){
                if((x==0||x==8)&&(y==0||y==8))continue;
                cells.Add(new Cell(x,y));gems.Add(new GemCell{x=x,y=y,color=(x+2*y)%6});
            }
            void Set(int x,int y,int color){gems.Single(g=>g.x==x&&g.y==y).color=color;}
            // Top-down row 5 column 5 is green on the covered floor; row 6
            // columns 5-7 become a green three-match when it swaps downward.
            Set(4,5,3);Set(4,4,1);Set(4,3,2);Set(5,3,1);Set(6,3,1);Set(7,3,4);
            floor=floor??new[]{new Cell(4,4)};
            return new LevelData{id="VERIFY_SPREAD_254",globalLevel=4,columns=9,rows=9,movesProposal=30,tileSeed=254,
                activeCells=cells.ToArray(),initialTiles=gems.ToArray(),obstacles=Array.Empty<ObstacleCell>(),
                coveredFloorCells=floor,goals=new[]{new Goal{family="floor",count=cells.Count-floor.Length}},
                activeColors=new[]{0,1,2,3,4,5}};
        }
        public static void Run(){
            var report=new Report();
            try {
                var level=Fixture();var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingRemaining=board.Goals["floor"];
                Check(board.Active.Count==77&&report.openingRemaining==76,"Opening floor count");
                var rejected=board.Swap(1,1,2,1);
                Check(!rejected.accepted&&board.Goals["floor"]==76&&board.Moves==30,"Rejected swap changed floor or moves");
                var first=board.Swap(4,4,4,3);Check(first.accepted,"Guided swipe rejected: "+first.reason);
                report.firstPhases=first.steps.Select(s=>s.kind+":"+Remaining(s.after)+":"+
                    string.Join(",",s.removed.Where(p=>p.piece.family=="gem").Select(p=>p.piece.x+"/"+p.piece.y))).ToArray();
                var match=first.steps.FirstOrDefault(s=>s.kind=="match");Check(match!=null,"Guided swipe produced no match");
                report.firstMatchRemaining=Remaining(match.after);report.firstSettledRemaining=board.Goals["floor"];report.firstMoves=board.Moves;
                Check(report.firstMatchRemaining==73,"Guided three-match did not spread from carried floor cell");
                Check(report.firstSettledRemaining==73&&report.firstMoves==29,"Guided turn did not settle at the observed 29/73 state");
                Check(match.after.coveredFloorCells.Select(c=>board.Key(c.x,c.y)).OrderBy(k=>k)
                    .SequenceEqual(new[]{board.Key(4,4),board.Key(4,3),board.Key(5,3),board.Key(6,3)}.OrderBy(k=>k)),"Guided coverage footprint differs");
                board.Validate();var recovered=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(board.Checkpoint())));
                report.savedAfterFirstTurn=recovered.CoveredFloor.SetEquals(board.CoveredFloor)&&recovered.Goals["floor"]==board.Goals["floor"]&&
                    CampaignReplayRules.Fingerprint(recovered)==CampaignReplayRules.Fingerprint(board);
                Check(report.savedAfterFirstTurn,"First-turn checkpoint did not recover spread state");
                var noSource=new BoardModel(Fixture(new[]{new Cell(1,7)}));var noSourceTurn=noSource.Swap(4,4,4,3);
                Check(noSourceTurn.accepted,"Uncovered control swap rejected");report.noSourceRemaining=Remaining(noSourceTurn.steps.First(s=>s.kind=="match").after);
                Check(report.noSourceRemaining==76,"An uncovered match spread floor");
                var direct=new BoardModel(Fixture(new[]{new Cell(5,3)}));var directTurn=direct.Swap(4,4,4,3);
                Check(directTurn.accepted,"On-floor control swap rejected");report.matchedFloorRemaining=Remaining(directTurn.steps.First(s=>s.kind=="match").after);
                Check(report.matchedFloorRemaining==74,"A match on covered floor did not cover the other cells");
                var rocket=new BoardModel(Fixture());Check(rocket.InjectReviewPower(4,4,5),"Could not place covered rocket");
                var rocketTurn=rocket.Tap(4,4);Check(rocketTurn.accepted,"Covered rocket rejected");
                var power=rocketTurn.steps.FirstOrDefault(s=>s.kind=="power");Check(power!=null,"Rocket power phase absent");
                report.rocketPhaseRemaining=Remaining(power.after);report.rocketCoveredCells=power.after.coveredFloorCells.Length;
                Check(report.rocketPhaseRemaining<76,"Covered rocket did not spread to its impact cells");
                Check(power.after.coveredFloorCells.Any(c=>c.x==4&&c.y!=4),"Covered rocket did not spread down its lane");
                var almostAll=level.activeCells.Where(c=>c.x!=6||c.y!=3).Select(c=>new Cell(c.x,c.y)).ToArray();
                var finish=new BoardModel(Fixture(almostAll));var win=finish.Swap(4,4,4,3);
                report.wonOnFinalCell=win.accepted&&finish.Goals["floor"]==0&&finish.Status=="Won";
                Check(report.wonOnFinalCell,"Final covered cell did not settle a win");
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels265/C01_L004.json");
                Check(active!=null,"Active Level 4 missing");var legacy=JsonUtility.FromJson<LevelData>(active.text);
                report.legacyLevelUnchanged=legacy.coveredFloorCells==null||legacy.coveredFloorCells.Length==0;
                Check(report.legacyLevelUnchanged&&legacy.goals.Any(g=>g.family=="moss")&&!legacy.goals.Any(g=>g.family=="floor"),"Live Level 4 changed unexpectedly");
            }catch(Exception e){report.error=e.ToString();}
            report.status=report.error==""?"PASS_REFERENCE_SPREAD254":"FAIL_REFERENCE_SPREAD254";
            var output=Environment.GetEnvironmentVariable("HOTR_SPREAD254_OUTPUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit output required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
