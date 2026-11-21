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
    public static class Level32SoilBars344Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL32_SOIL_BARS_CANDIDATE",error="",scope="Unity Editor candidate geometry, mechanics, checkpoint and route; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingSeekers,openingSoil,openingBars,openingVacant,openingLegal;
            public int bestActions,bestSoil,bestBars,bestVacant,terminalMoves,terminalVacant;
            public ReplayMove[] path;
        }
        static void Need(bool okay,string message,Report report){report.checks++;if(!okay)throw new InvalidOperationException(message);}
        static IEnumerable<ReplayMove> Choices(BoardModel board){
            foreach(var pair in board.LegalSwaps())yield return new ReplayMove{kind="swap",ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y};
            foreach(var power in board.Pieces.Values.Where(p=>p.family=="power"))yield return new ReplayMove{kind="tap",ax=power.x,ay=power.y};
        }
        static TurnResult Apply(BoardModel board,ReplayMove move)=>move.kind=="tap"?
            board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        public static void Run(){
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW344_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level32_SoilBars344.json");
                Need(asset!=null,"Level 32 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingSoil=board.Goals["floor"];report.openingBars=board.Goals["emerald"];
                report.openingSeekers=board.Pieces.Values.Count(p=>p.family=="power"&&(p.power==11||p.power==16));
                report.openingVacant=board.Active.Count-board.Pieces.Count;report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==32&&level.soilMode&&level.soilStartsBare&&level.columns==9&&level.rows==9&&
                    level.activeCells.Length==81&&level.coveredFloorCells.Length==45&&level.movesProposal==18&&
                    report.openingPieces==45&&report.openingSeekers==5&&report.openingSoil==36&&
                    report.openingBars==2&&report.openingVacant==36&&
                    level.obstacles.Count(o=>o.family=="emerald"&&o.horizontal&&o.hp==9&&o.color==3)==2,
                    "Native-inspired Soil/bar opening inventory differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==606&&
                         visual.Tile.texture.width==64&&visual.Tile.texture.height==64&&
                         visual.Tile.pixelsPerUnit==64,"Soil underlay art or board geometry would clip",report);
                var opening=board.Checkpoint();
                Need(opening.version==2&&JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),
                    "Opening bare Soil checkpoint differs",report);
                for(int trialNumber=0;trialNumber<48;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(344032+trialNumber*79);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<18){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(90)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["emerald"]-next.Goals["emerald"])*380+
                                (trial.Pieces.Values.Count(p=>p.family=="emerald")-next.Pieces.Values.Count(p=>p.family=="emerald"))*40+
                                (trial.Goals["floor"]-next.Goals["floor"])*125+
                                next.Pieces.Values.Count(p=>p.family=="power")*10+next.LegalSwaps().Count*.1+
                                random.NextDouble()*20;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        Need(trial.Active.Count-trial.Pieces.Count<=54&&Enumerable.Range(0,9).All(x=>trial.At(x,8)!=null),
                            "Refill lost its top supply or expanded beyond the blocked region",report);
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),
                            "Move bare Soil checkpoint differs",report);
                    }
                    report.trials++;
                    if(trial.Goals["emerald"]*100+trial.Goals["floor"]<report.bestBars*100+report.bestSoil||trialNumber==0){
                        report.bestActions=path.Count;report.bestSoil=trial.Goals["floor"];
                        report.bestBars=trial.Goals["emerald"];report.bestVacant=trial.Active.Count-trial.Pieces.Count;
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked Soil and bar clear within 18 moves",report);
                report.status="PASS_LEVEL32_SOIL_BARS_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review344\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL32_SOIL_BARS_CANDIDATE"?0:1);
        }
    }
}
#endif
