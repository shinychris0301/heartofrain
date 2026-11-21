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
    public static class Level26RocketEmerald337Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL26_CANDIDATE",error="",scope="Unity Editor model and board geometry; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingPowers,openingCrates,openingEmeralds,openingVacant;
            public int firstCrates,firstEmeralds,firstFloor,bestActions,bestCrates,bestEmeralds,bestFloor,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW337_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level26_RocketEmerald337.json");
                Need(asset!=null,"Level 26 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingPowers=board.Pieces.Values.Count(p=>p.family=="power");
                report.openingCrates=board.Pieces.Values.Count(p=>p.family=="crate");
                report.openingEmeralds=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor);
                report.openingVacant=board.Active.Count-board.Pieces.Count;
                Need(level.globalLevel==26&&level.columns==9&&level.rows==11&&level.activeCells.Length==99&&level.movesProposal==21&&
                    level.anchoredCrates&&level.refillBelowFixedObstacles&&report.openingPieces==97&&report.openingPowers==6&&
                    report.openingCrates==39&&report.openingEmeralds==6&&report.openingVacant==2&&
                    board.Goals["crate"]==39&&board.Goals["emerald"]==6&&board.Goals["floor"]==97&&
                    board.Pieces.Values.All(p=>p.family!="power"||p.power==4||p.power==5),"Reference opening inventory differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==734,"Eleven-row board would clip",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",report);
                var damaged=BoardModel.FromCheckpoint(level,opening);
                Need(damaged.Tap(4,10).accepted,"Opening center Rocket cannot fire",report);
                report.firstCrates=damaged.Goals["crate"];report.firstEmeralds=damaged.Goals["emerald"];report.firstFloor=damaged.Goals["floor"];
                Need(report.firstCrates<39&&damaged.Moves==20&&damaged.Status!="Engine fault"&&damaged.Status!="Resolution limit",
                    "Opening Rocket did not start the board",report);
                damaged.Validate();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,damaged.Checkpoint()).Checkpoint())==
                    JsonUtility.ToJson(damaged.Checkpoint()),"Damaged checkpoint differs",report);
                var invalid=JsonUtility.FromJson<LevelData>(asset.text);invalid.initialPowerUps[0].kind=7;
                bool rejected=false;try{new BoardModel(invalid);}catch(ArgumentException){rejected=true;}
                Need(rejected,"Unapproved authored power was accepted",report);
                for(int trialNumber=0;trialNumber<16;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(337026+trialNumber*61);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<21){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(90)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["crate"]-next.Goals["crate"])*95+
                                (trial.Goals["emerald"]-next.Goals["emerald"])*165+
                                (trial.Goals["floor"]-next.Goals["floor"])*22+
                                next.Pieces.Values.Count(p=>p.family=="power")*17+
                                next.LegalSwaps().Count*.4+random.NextDouble()*22;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==
                            JsonUtility.ToJson(checkpoint),"Move checkpoint differs",report);
                    }
                    report.trials++;
                    if(path.Count>report.bestActions){report.bestActions=path.Count;report.bestCrates=trial.Goals["crate"];
                        report.bestEmeralds=trial.Goals["emerald"];report.bestFloor=trial.Goals["floor"];}
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked clear within 21 moves or board remained vacant",report);
                report.status="PASS_LEVEL26_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review337\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL26_CANDIDATE"?0:1);
        }
    }
}
#endif
