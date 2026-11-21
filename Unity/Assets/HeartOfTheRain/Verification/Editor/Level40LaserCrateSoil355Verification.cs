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
    public static class Level40LaserCrateSoil355Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL40_CANDIDATE",error="";
            public string scope="Unity Editor candidate board and deterministic move search; no Android or human balance claim.";
            public int checks,trials,openingCrates,openingLasers,openingSoil,openingOrbs,openingVacant,openingLegal;
            public int bestActions,bestCrates,bestLasers,bestSoil,terminalMoves,terminalVacant;
            public ReplayMove[] path;
        }
        static void Need(bool value,string message,Report report){report.checks++;if(!value)throw new InvalidOperationException(message);}
        static IEnumerable<ReplayMove> Choices(BoardModel board){
            foreach(var pair in board.LegalSwaps())yield return new ReplayMove{kind="swap",ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y};
            foreach(var power in board.Pieces.Values.Where(p=>p.family=="power"))yield return new ReplayMove{kind="tap",ax=power.x,ay=power.y};
        }
        static TurnResult Apply(BoardModel board,ReplayMove move)=>move.kind=="tap"?
            board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        public static void Run(){
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW355_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level40_LaserCrateSoil355.json");
                Need(asset!=null,"Level 40 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingCrates=board.Goals["crate"];report.openingLasers=board.Goals["laser"];report.openingSoil=board.Goals["floor"];
                report.openingOrbs=board.Pieces.Values.Count(p=>p.family=="power"&&p.power==7);
                report.openingVacant=board.Active.Count-board.Pieces.Count;report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==40&&level.soilMode&&level.columns==9&&level.rows==10&&
                     level.activeCells.Length==84&&level.coveredFloorCells.Length==56&&level.movesProposal==18&&
                     report.openingCrates==28&&report.openingLasers==2&&report.openingSoil==28&&
                     report.openingOrbs==1&&report.openingVacant==0&&report.openingLegal>0,
                     "Reference-informed opening differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                         visual.Mask.texture.width==606&&visual.Mask.texture.height==670&&
                         visual.Tile.texture.width==64,"Soil board surface would clip",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",report);
                int best=int.MaxValue;
                for(int trialNumber=0;trialNumber<36;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(355040+trialNumber*101);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<18){
                        var snapshot=trial.Checkpoint();double highest=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(45)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["crate"]-next.Goals["crate"])*280+
                                (trial.Goals["laser"]-next.Goals["laser"])*350+
                                (trial.Goals["floor"]-next.Goals["floor"])*160+
                                next.Pieces.Values.Count(p=>p.family=="power")*20+
                                next.LegalSwaps().Count*.1+random.NextDouble()*80;
                            if(next.Status=="Won")score+=100000;
                            if(score>highest){highest=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),"Move checkpoint differs",report);
                    }
                    report.trials++;
                    int sum=trial.Goals["crate"]+trial.Goals["laser"]+trial.Goals["floor"];
                    if(sum<best){best=sum;report.bestActions=path.Count;report.bestCrates=trial.Goals["crate"];
                        report.bestLasers=trial.Goals["laser"];report.bestSoil=trial.Goals["floor"];}
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;
                        report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked Level 40 clear within 18 moves",report);
                report.status="PASS_LEVEL40_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review355\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL40_CANDIDATE"?0:1);
        }
    }
}
#endif
