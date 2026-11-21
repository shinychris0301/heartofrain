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
    public static class Level27SpiritViolet338Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL27_CANDIDATE",error="",scope="Unity Editor model and geometry; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingGems,openingBoxes,openingViolets,openingLegal;
            public int bestActions,bestGhosts,bestViolets,bestVacant,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW338_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level27_SpiritViolet338.json");
                Need(asset!=null,"Level 27 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingGems=board.Pieces.Values.Count(p=>p.family=="gem");
                report.openingBoxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.openingViolets=board.Pieces.Values.Count(p=>p.family=="violet");report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==27&&level.columns==9&&level.rows==11&&level.activeCells.Length==99&&
                    level.movesProposal==21&&level.refillBelowFixedObstacles&&report.openingPieces==99&&
                    report.openingGems==31&&report.openingBoxes==14&&report.openingViolets==54&&
                    report.openingLegal>0&&board.Goals["ghost"]==45&&board.Goals["violet"]==54,
                    "Reference opening inventory differs",report);
                using(var visual=new ActiveBoardVisual281(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==734,"Eleven-row board would clip",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",report);
                for(int trialNumber=0;trialNumber<24;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(338027+trialNumber*61);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<21){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(90)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["ghost"]-next.Goals["ghost"])*135+
                                (trial.Goals["violet"]-next.Goals["violet"])*90+
                                next.Pieces.Values.Count(p=>p.family=="power")*17+
                                next.LegalSwaps().Count*.5+random.NextDouble()*25;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();Need(trial.Active.Count==trial.Pieces.Count,"Settled board has vacancies",report);
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==
                            JsonUtility.ToJson(checkpoint),"Move checkpoint differs",report);
                    }
                    report.trials++;
                    if(path.Count>report.bestActions){report.bestActions=path.Count;report.bestGhosts=trial.Goals["ghost"];
                        report.bestViolets=trial.Goals["violet"];report.bestVacant=trial.Active.Count-trial.Pieces.Count;}
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked clear within 21 moves",report);
                report.status="PASS_LEVEL27_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review338\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL27_CANDIDATE"?0:1);
        }
    }
}
#endif
