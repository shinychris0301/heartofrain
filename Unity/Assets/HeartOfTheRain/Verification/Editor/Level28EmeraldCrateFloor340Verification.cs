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
    public static class Level28EmeraldCrateFloor340Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL28_CANDIDATE",error="",scope="Unity Editor model and board geometry; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingSeekers,openingCrates,openingEmeralds,openingVacant,openingLegal;
            public int bestActions,bestCrates,bestEmeralds,bestFloor,bestVacant,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW340_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level28_EmeraldCrateFloor340.json");
                Need(asset!=null,"Level 28 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingSeekers=board.Pieces.Values.Count(p=>p.family=="power"&&(p.power==11||p.power==16));
                report.openingCrates=board.Pieces.Values.Count(p=>p.family=="crate");
                report.openingEmeralds=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor);
                report.openingVacant=board.Active.Count-board.Pieces.Count;report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==28&&level.columns==9&&level.rows==10&&level.activeCells.Length==70&&
                    level.movesProposal==26&&level.anchoredCrates&&level.refillBelowFixedObstacles&&
                    report.openingPieces==68&&report.openingSeekers==5&&report.openingCrates==10&&
                    report.openingEmeralds==8&&report.openingVacant==2&&
                    board.Goals["crate"]==10&&board.Goals["emerald"]==8&&board.Goals["floor"]==68,
                    "Reference opening inventory differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==670,"Ten-row board would clip",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",report);
                var first=BoardModel.FromCheckpoint(level,opening);
                Need(first.Tap(1,7).accepted,"Opening Rain Seeker cannot activate",report);
                Need(first.Moves==25&&first.Status!="Engine fault"&&first.Status!="Resolution limit","Opening seeker faulted",report);
                first.Validate();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,first.Checkpoint()).Checkpoint())==JsonUtility.ToJson(first.Checkpoint()),"Seeker checkpoint differs",report);
                for(int trialNumber=0;trialNumber<24;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(340028+trialNumber*71);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<26){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(70)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["crate"]-next.Goals["crate"])*115+
                                (trial.Goals["emerald"]-next.Goals["emerald"])*155+
                                (trial.Goals["floor"]-next.Goals["floor"])*40+
                                next.Pieces.Values.Count(p=>p.family=="power")*12+
                                next.LegalSwaps().Count*.3+random.NextDouble()*35;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),"Move checkpoint differs",report);
                    }
                    report.trials++;
                    if(path.Count>report.bestActions){report.bestActions=path.Count;report.bestCrates=trial.Goals["crate"];
                        report.bestEmeralds=trial.Goals["emerald"];report.bestFloor=trial.Goals["floor"];report.bestVacant=trial.Active.Count-trial.Pieces.Count;}
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked clear within 26 moves or board remained vacant",report);
                report.status="PASS_LEVEL28_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review340\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL28_CANDIDATE"?0:1);
        }
    }
}
#endif
