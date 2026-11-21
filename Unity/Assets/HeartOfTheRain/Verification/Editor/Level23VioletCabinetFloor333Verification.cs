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
    public static class Level23VioletCabinetFloor333Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL23_CANDIDATE",error="",scope="Unity Editor model and geometry; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingCabinets,openingViolets,openingLights,openingFloor;
            public int postAxeMoves,postAxeViolets,postAxeLights,postAxeFloor,postAxeVacant;
            public int bestActions,bestViolets,bestLights,bestFloor,bestVacant,terminalMoves;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW333_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level23_VioletCabinetFloor333.json");
                Need(asset!=null,"Level 23 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingViolets=board.Goals["violet"];
                report.openingLights=board.Goals["rainlight"];report.openingFloor=board.Goals["floor"];
                report.openingCabinets=board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor);
                Need(level.globalLevel==23&&level.columns==9&&level.rows==10&&level.activeCells.Length==82&&
                    level.movesProposal==34&&level.refillBelowFixedObstacles&&level.freeOpeningAxe&&
                    level.freeOpeningAxeColumn==2&&report.openingPieces==74&&
                    report.openingViolets==40&&report.openingLights==24&&report.openingFloor==74&&
                    report.openingCabinets==6&&board.CoveredFloor.Count==8,
                    "Observed opening geometry, obstacles or goals differ",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==670,
                        "Level 23 floor board or mask would clip the ten-row opening",report);
                var opening=board.Checkpoint();
                Need(opening.version==5&&!opening.openingAxeUsed&&board.OpeningAxePending,
                    "Free Axe is not pending in the checkpoint",report);
                var stock=new BoosterInventory{hammer=3,axe=3,ram=3,atlas=3};
                Need(!board.UseBooster(BoosterKind.Axe,2,5,stock).accepted&&stock.axe==3,
                    "Owned Axe bypassed the free opening action",report);
                Need(board.UseFreeOpeningAxe().accepted&&!board.OpeningAxePending&&board.Moves==34&&stock.axe==3,
                    "Free opening Axe failed or spent a move/owned item",report);
                report.postAxeMoves=board.Moves;report.postAxeViolets=board.Goals["violet"];
                report.postAxeLights=board.Goals["rainlight"];report.postAxeFloor=board.Goals["floor"];
                report.postAxeVacant=board.Active.Count-board.Pieces.Count;
                Need(report.postAxeViolets<40&&report.postAxeLights==24&&
                    report.postAxeVacant<=8&&board.LegalSwaps().Count>0,
                    "Free opening clear did not leave a playable board",report);
                var checkpoint=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==
                    JsonUtility.ToJson(checkpoint),"Post-Axe checkpoint does not restore exactly",report);
                Need(!board.UseFreeOpeningAxe().accepted,"Free Axe repeated after use",report);
                for(int trialNumber=0;trialNumber<12;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,checkpoint);
                    var random=new System.Random(333023+trialNumber*77);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<34){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(80)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);
                            var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["violet"]-next.Goals["violet"])*130+
                                (trial.Goals["rainlight"]-next.Goals["rainlight"])*160+
                                (trial.Goals["floor"]-next.Goals["floor"])*110+
                                next.Pieces.Values.Count(p=>p.family=="power")*18+
                                next.LegalSwaps().Count*.4+random.NextDouble()*15;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        int vacant=trial.Active.Count-trial.Pieces.Count;
                        Need(vacant>=0&&vacant<=8,"Settled board has unexpected vacancies",report);
                        var turnCheckpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,turnCheckpoint).Checkpoint())==
                            JsonUtility.ToJson(turnCheckpoint),"Move checkpoint does not restore exactly",report);
                    }
                    report.trials++;
                    if(path.Count>report.bestActions){
                        report.bestActions=path.Count;report.bestViolets=trial.Goals["violet"];
                        report.bestLights=trial.Goals["rainlight"];report.bestFloor=trial.Goals["floor"];
                        report.bestVacant=trial.Active.Count-trial.Pieces.Count;
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.bestVacant==0,"No fully refilled route cleared Level 23 within 34 moves",report);
                report.status="PASS_LEVEL23_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review333\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL23_CANDIDATE"?0:1);
        }
    }
}
#endif
