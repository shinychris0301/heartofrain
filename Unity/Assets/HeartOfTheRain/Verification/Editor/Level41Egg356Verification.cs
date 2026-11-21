#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level41Egg356Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL41_CANDIDATE",error="";
            public string scope="Unity Editor model-only check of an inactive Level 41 candidate; no artwork or Android claim.";
            public int checks,openingEggs,openingLegal,openingVacant,firstEggs,firstMoves,trials;
            public int bestEggs=63,bestActions,bestVacant,bestMoves;
            public string bestStatus;
            public ReplayMove[] path;
        }
        static void Need(bool ok,string message,Report report){report.checks++;if(!ok)throw new InvalidOperationException(message);}
        static IEnumerable<ReplayMove> Choices(BoardModel board){
            foreach(var pair in board.LegalSwaps())yield return new ReplayMove{kind="swap",ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y};
            foreach(var power in board.Pieces.Values.Where(p=>p.family=="power"))yield return new ReplayMove{kind="tap",ax=power.x,ay=power.y};
        }
        static TurnResult Apply(BoardModel board,ReplayMove move)=>move.kind=="tap"?
            board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        public static void Run(){
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW356_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level41_Egg356.json");
                Need(asset!=null,"Level 41 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);
                board.ValidateCampaignOpening();
                report.openingEggs=board.Goals["egg"];
                report.openingVacant=board.Active.Count-board.Pieces.Count;
                report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==41&&level.columns==9&&level.rows==9&&level.movesProposal==18&&
                     level.activeCells.Length==81&&report.openingEggs==63&&report.openingVacant==0&&report.openingLegal>0,
                     "Level 41 opening differs from retained reference",report);
                using(var visual=new ActiveBoardVisual281(level))
                    Need(visual.Surface.texture.width==606&&visual.Mask.texture.height==606,
                         "Level 41 active-cell board or mask differs",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",report);
                var first=BoardModel.FromCheckpoint(level,opening);
                var firstResult=first.Swap(8,5,7,5);
                Need(firstResult.accepted,"Reference blue swap rejected: "+firstResult.reason,report);
                first.Validate();report.firstEggs=first.Goals["egg"];report.firstMoves=first.Moves;
                Need(first.Moves==17&&first.Goals["egg"]<63,"Reference blue swap did not contact eggs",report);
                for(int i=0;i<16;i++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(356041+i*101);
                    int actions=0;var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&actions<18){
                        var checkpoint=trial.Checkpoint();double highest=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var move in Choices(trial).OrderBy(_=>random.Next()).Take(28)){
                            var next=BoardModel.FromCheckpoint(level,checkpoint);var result=Apply(next,move);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["egg"]-next.Goals["egg"])*300+
                                next.Pieces.Values.Count(p=>p.family=="power")*20+
                                next.LegalSwaps().Count*.1+random.NextDouble()*60;
                            if(next.Status=="Won")score+=100000;
                            if(score>highest){highest=score;chosen=move;}
                        }
                        if(chosen==null)break;
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        trial.Validate();actions++;path.Add(chosen);
                        Need(trial.Active.Count==trial.Pieces.Count,"Settled board has an empty cell",report);
                        var restored=BoardModel.FromCheckpoint(level,trial.Checkpoint());
                        Need(JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(trial.Checkpoint()),"Move checkpoint differs",report);
                    }
                    report.trials++;
                    if(trial.Goals["egg"]<report.bestEggs){report.bestEggs=trial.Goals["egg"];report.bestActions=actions;
                        report.bestMoves=trial.Moves;report.bestVacant=trial.Active.Count-trial.Pieces.Count;report.bestStatus=trial.Status;
                        report.path=path.ToArray();}
                    if(trial.Status=="Won")break;
                }
                report.status="PASS_LEVEL41_PREFLIGHT";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review356\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL41_PREFLIGHT"?0:1);
        }
    }
}
#endif
