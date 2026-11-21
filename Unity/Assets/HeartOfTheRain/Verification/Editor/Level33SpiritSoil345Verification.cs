#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level33SpiritSoil345Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL33_SPIRIT_SOIL_CANDIDATE",error="",scope="Unity Editor candidate geometry, mechanics, checkpoint and route; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingSeekers,openingTnt,openingBoxes,openingGhosts,openingSoil,openingLegal;
            public int firstTurnGhosts,bestActions,bestGhosts,bestSoil,bestVacant,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW345_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level33_SpiritSoil345.json");
                Need(asset!=null,"Level 33 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingGhosts=board.Goals["ghost"];report.openingSoil=board.Goals["floor"];
                report.openingBoxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.openingSeekers=board.Pieces.Values.Count(p=>p.family=="power"&&(p.power==11||p.power==16));
                report.openingTnt=board.Pieces.Values.Count(p=>p.family=="power"&&p.power==7);
                report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==33&&level.soilMode&&!level.soilStartsBare&&level.ghostReleaseLimitPerTurn==10&&level.columns==9&&level.rows==10&&
                    level.activeCells.Length==90&&level.coveredFloorCells.Length==45&&level.movesProposal==20&&
                    report.openingPieces==90&&report.openingSeekers==5&&report.openingTnt==1&&
                    report.openingBoxes==45&&report.openingGhosts==100&&report.openingSoil==45,
                    "Native-inspired Spirit Box/Soil opening differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                         visual.Tile.texture.width==64&&visual.Tile.texture.height==64&&
                         visual.Tile.pixelsPerUnit==64,"Soil underlay art or board geometry would clip",report);
                var opening=board.Checkpoint();
                Need(opening.version==2&&JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),
                    "Opening Spirit Box/Soil checkpoint differs",report);
                var hit=typeof(BoardModel).GetMethod("HitAdvanced",BindingFlags.NonPublic|BindingFlags.Instance);
                Need(hit!=null,"Spirit Box contact rule missing",report);
                var contact=BoardModel.FromCheckpoint(level,opening);
                var box=contact.Pieces.Values.First(p=>p.family=="ghostbox");
                var contactStep=new BoardStep{before=contact.Snapshot()};
                for(int i=0;i<11;i++)Need((bool)hit.Invoke(contact,new object[]{box,contactStep,i*.01f,"review345",false,-1}),
                    "Spirit Box contact rejected",report);
                report.firstTurnGhosts=100-contact.Goals["ghost"];
                Need(report.firstTurnGhosts==10&&contactStep.collections.Count==10&&
                    contact.Pieces.Values.Count(p=>p.family=="ghostbox")==45,
                    "Level 33 must release ten spirits per command without removing its boxes",report);
                for(int trialNumber=0;trialNumber<24;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(345033+trialNumber*79);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<20){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(80)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["ghost"]-next.Goals["ghost"])*165+
                                (trial.Goals["floor"]-next.Goals["floor"])*100+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+next.LegalSwaps().Count*.12+
                                random.NextDouble()*25;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        Need(trial.Goals["ghost"]==0||trial.Goals["floor"]==45,
                            "Soil cleared through an intact Spirit Box",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        Need(trial.Active.Count==trial.Pieces.Count,"Settled Spirit Box board has vacancies",report);
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),
                            "Move Spirit Box/Soil checkpoint differs",report);
                    }
                    report.trials++;
                    if(trialNumber==0||trial.Goals["ghost"]+trial.Goals["floor"]<report.bestGhosts+report.bestSoil){
                        report.bestActions=path.Count;report.bestGhosts=trial.Goals["ghost"];
                        report.bestSoil=trial.Goals["floor"];report.bestVacant=trial.Active.Count-trial.Pieces.Count;
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked Spirit Box/Soil clear within 20 moves",report);
                report.status="PASS_LEVEL33_SPIRIT_SOIL_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review345\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL33_SPIRIT_SOIL_CANDIDATE"?0:1);
        }
    }
}
#endif
