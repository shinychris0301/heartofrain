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
    public static class Level24GhostCabinets334Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL24_CANDIDATE",error="",scope="Unity Editor model and geometry; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingGems,openingBoxes,openingCabinets,openingGhosts,openingLights,openingLegal;
            public int bestActions,bestGhosts,bestLights,bestVacant,terminalMoves;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW334_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level24_GhostCabinets334.json");
                Need(asset!=null,"Level 24 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingGems=board.Pieces.Values.Count(p=>p.family=="gem");
                report.openingBoxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.openingCabinets=board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor);
                report.openingGhosts=board.Goals["ghost"];report.openingLights=board.Goals["rainlight"];
                report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==24&&level.columns==9&&level.rows==10&&level.activeCells.Length==82&&
                    level.movesProposal==32&&level.refillBelowFixedObstacles&&level.cabinetHitLimitPerTurn==2&&
                    report.openingPieces==82&&report.openingGems==34&&report.openingBoxes==16&&
                    report.openingCabinets==8&&report.openingGhosts==40&&report.openingLights==32&&
                    report.openingLegal>0,"Observed opening geometry or goals differ",report);
                using(var visual=new ActiveBoardVisual281(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==670,
                        "Level 24 board surface or mask would clip ten rows",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==
                    JsonUtility.ToJson(opening),"Opening checkpoint does not restore exactly",report);
                for(int trialNumber=0;trialNumber<24;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);
                    var random=new System.Random(334024+trialNumber*61);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<32){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(90)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);
                            var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["ghost"]-next.Goals["ghost"])*170+
                                (trial.Goals["rainlight"]-next.Goals["rainlight"])*150+
                                next.Pieces.Values.Count(p=>p.family=="power")*16+
                                next.LegalSwaps().Count*.5+random.NextDouble()*20;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();Need(trial.Active.Count==trial.Pieces.Count,"Settled board has vacancies",report);
                        var turnCheckpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,turnCheckpoint).Checkpoint())==
                            JsonUtility.ToJson(turnCheckpoint),"Move checkpoint does not restore exactly",report);
                    }
                    report.trials++;
                    if(path.Count>report.bestActions){
                        report.bestActions=path.Count;report.bestGhosts=trial.Goals["ghost"];
                        report.bestLights=trial.Goals["rainlight"];
                        report.bestVacant=trial.Active.Count-trial.Pieces.Count;
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.bestVacant==0,"No checked path cleared Level 24 in 32 moves",report);
                report.status="PASS_LEVEL24_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review334\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL24_CANDIDATE"?0:1);
        }
    }
}
#endif
