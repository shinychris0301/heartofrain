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
    public static class Level37VioletEmeraldCrate352Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL37_CANDIDATE",error="";
            public string scope="Unity Editor candidate opening, checkpoint and playable-route check; no Android or human balance claim.";
            public int checks,trials,openingCrates,openingEmeralds,openingViolets,openingBombs,openingVacant,openingLegal;
            public int bestActions,bestCrates,bestEmeralds,bestViolets,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW352_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level37_VioletEmeraldCrate352.json");
                Need(asset!=null,"Level 37 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingCrates=board.Goals["crate"];report.openingEmeralds=board.Goals["emerald"];report.openingViolets=board.Goals["violet"];
                report.openingBombs=board.Pieces.Values.Count(p=>p.family=="power"&&p.power==21);
                report.openingVacant=board.Active.Count-board.Pieces.Count;report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==37&&level.columns==9&&level.rows==11&&level.activeCells.Length==99&&
                    level.movesProposal==17&&report.openingCrates==15&&report.openingEmeralds==5&&
                    report.openingViolets==48&&report.openingBombs==5&&report.openingVacant==0&&
                    report.openingLegal>0,"Reference-informed opening differs",report);
                using(var visual=new ActiveBoardVisual281(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                         visual.Mask.texture.width==606&&visual.Mask.texture.height==734,
                         "Active-cell surface would clip",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",report);
                for(int trialNumber=0;trialNumber<50;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(352037+trialNumber*101);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<17){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(100)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["crate"]-next.Goals["crate"])*180+
                                (trial.Goals["emerald"]-next.Goals["emerald"])*230+
                                (trial.Goals["violet"]-next.Goals["violet"])*140+
                                next.Pieces.Values.Count(p=>p.family=="power")*8+next.LegalSwaps().Count*.1+
                                random.NextDouble()*35;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),"Move checkpoint differs",report);
                    }
                    report.trials++;
                    int sum=trial.Goals["crate"]+trial.Goals["emerald"]+trial.Goals["violet"];
                    if(trialNumber==0||sum<report.bestCrates+report.bestEmeralds+report.bestViolets){
                        report.bestActions=path.Count;report.bestCrates=trial.Goals["crate"];
                        report.bestEmeralds=trial.Goals["emerald"];report.bestViolets=trial.Goals["violet"];
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;
                        report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked Level 37 clear within 17 moves",report);
                report.status="PASS_LEVEL37_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review352\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL37_CANDIDATE"?0:1);
        }
    }
}
#endif
