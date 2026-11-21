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
    public static class Level22CrateCabinets331Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL22_CANDIDATE",error="",scope="Native Unity Editor board model only; no human difficulty or Android claim.";
            public int checks,openingPieces,openingCrates,openingCabinets,openingLights;
            public int postAxeMoves,postAxeCrates,postAxeLights,postAxeVacant;
            public int trials,acceptedMoves,terminalMoves,terminalCrates,terminalLights,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW331_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level22_CrateCabinets331.json");
                Need(asset!=null,"Level 22 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingCrates=board.Goals["crate"];
                report.openingLights=board.Goals["rainlight"];
                report.openingCabinets=board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor);
                Need(level.globalLevel==22&&level.columns==9&&level.rows==11&&level.activeCells.Length==89&&
                    level.movesProposal==27&&level.anchoredCrates&&level.refillBelowFixedObstacles&&
                    level.freeOpeningAxe&&level.freeOpeningAxeColumn==4&&
                    report.openingPieces==89&&report.openingCrates==53&&report.openingLights==16&&report.openingCabinets==4,
                    "Observed opening geometry, obstacles or goals differ",report);
                using(var visual=new ActiveBoardVisual281(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==734,
                        "Level 22 board surface or mask would clip the eleven-row opening",report);
                var before=board.Checkpoint();
                Need(before.version==5&&!before.openingAxeUsed&&board.OpeningAxePending,"Free Axe must be pending in versioned checkpoint",report);
                Need(!board.Swap(0,10,1,10).accepted,"Ordinary board input bypassed the free Axe",report);
                var stock=new BoosterInventory{hammer=3,axe=3,ram=3,atlas=3};
                Need(!board.UseBooster(BoosterKind.Axe,4,5,stock).accepted&&stock.axe==3,
                    "Owned Axe was spent before the free tutorial action",report);
                var axe=board.UseFreeOpeningAxe();Need(axe.accepted&&!board.OpeningAxePending&&board.Moves==27,
                    "Free Axe did not clear without a move debit",report);
                report.postAxeMoves=board.Moves;report.postAxeCrates=board.Goals["crate"];
                report.postAxeLights=board.Goals["rainlight"];
                report.postAxeVacant=board.Active.Count-board.Pieces.Count;
                Need(report.postAxeCrates<53&&report.postAxeLights==16&&report.postAxeVacant==0&&stock.axe==3,
                    "Free Axe did not clear crates and refill safely",report);
                var checkpoint=board.Checkpoint();
                Need(checkpoint.version==5&&checkpoint.openingAxeUsed&&
                    JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),
                    "Post-Axe checkpoint does not restore exactly",report);
                Need(!board.UseFreeOpeningAxe().accepted,"Free Axe repeated after use",report);
                for(int trialNumber=0;trialNumber<12;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,checkpoint);
                    var random=new System.Random(331022+trialNumber*53);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<27){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(70)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);
                            var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["crate"]-next.Goals["crate"])*110+
                                (trial.Goals["rainlight"]-next.Goals["rainlight"])*150+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+
                                next.LegalSwaps().Count*.4+random.NextDouble()*12;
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
                    if(trial.Status=="Won"){
                        report.acceptedMoves=path.Count;report.terminalMoves=trial.Moves;
                        report.terminalCrates=trial.Goals["crate"];report.terminalLights=trial.Goals["rainlight"];
                        report.terminalVacant=trial.Active.Count-trial.Pieces.Count;
                        report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalCrates==0&&report.terminalLights==0&&report.terminalVacant==0,
                    "No checked route cleared Level 22 within 27 moves",report);
                report.status="PASS_LEVEL22_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review331\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL22_CANDIDATE"?0:1);
        }
    }
}
#endif
