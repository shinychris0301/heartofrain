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
    public static class Level25SmallSafe335Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL25_CANDIDATE",error="",scope="Unity Editor model and geometry; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingGems,openingViolets,openingSafeCells,openingLegal;
            public int bestActions,bestCoins,bestLights,bestViolets,bestFloor,bestVacant,terminalMoves;
            public bool blueToYellow,yellowToGreen,revealedPayload,openingRestored,phaseRestored;
            public ReplayMove[] path;
        }
        static void Need(bool okay,string message,Report report){report.checks++;if(!okay)throw new InvalidOperationException(message);}
        static Piece Safe(BoardModel board)=>board.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
        static int SafeProgress(BoardModel board){var p=Safe(board);return p==null?32:p.color==4?12-p.hp:p.color==5?12+10-p.hp:22+10-p.hp;}
        static IEnumerable<ReplayMove> Choices(BoardModel board){
            foreach(var pair in board.LegalSwaps())yield return new ReplayMove{kind="swap",ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y};
            foreach(var power in board.Pieces.Values.Where(p=>p.family=="power"))yield return new ReplayMove{kind="tap",ax=power.x,ay=power.y};
        }
        static TurnResult Apply(BoardModel board,ReplayMove move)=>move.kind=="tap"?
            board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        public static void Run(){
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW335_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level25_SmallSafeVioletFloor335.json");
                Need(asset!=null,"Level 25 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingGems=board.Pieces.Values.Count(p=>p.family=="gem");
                report.openingViolets=board.Pieces.Values.Count(p=>p.family=="violet");
                report.openingSafeCells=board.Pieces.Values.Count(p=>p.family=="safe");report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==25&&level.columns==9&&level.rows==11&&level.activeCells.Length==80&&
                    level.movesProposal==38&&level.refillBelowFixedObstacles&&report.openingPieces==80&&
                    report.openingGems==20&&report.openingViolets==44&&report.openingSafeCells==16&&
                    report.openingLegal>0&&board.Goals["coin"]==8&&board.Goals["rainlight"]==8&&
                    board.Goals["violet"]==44&&board.Goals["floor"]==72,"Observed opening geometry or goals differ",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==734,
                        "Level 25 board surface or mask would clip eleven rows",report);
                var opening=board.Checkpoint();
                report.openingRestored=JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening);
                Need(report.openingRestored,"Opening checkpoint does not restore exactly",report);
                var phase=BoardModel.FromCheckpoint(level,opening);
                var collect=typeof(BoardModel).GetMethod("CollectSafeColor",BindingFlags.Instance|BindingFlags.NonPublic);
                Need(collect!=null,"Safe color rule not available",report);
                var step=new BoardStep();
                for(int i=0;i<12;i++)collect.Invoke(phase,new object[]{4,step,0f});
                report.blueToYellow=Safe(phase)?.color==5&&Safe(phase)?.hp==10;
                Need(report.blueToYellow,"Blue 12 did not transition to yellow 10",report);phase.Validate();
                var yellow=phase.Checkpoint();
                report.phaseRestored=JsonUtility.ToJson(BoardModel.FromCheckpoint(level,yellow).Checkpoint())==JsonUtility.ToJson(yellow);
                Need(report.phaseRestored,"Yellow-phase checkpoint does not restore exactly",report);
                for(int i=0;i<10;i++)collect.Invoke(phase,new object[]{5,step,0f});
                report.yellowToGreen=Safe(phase)?.color==1&&Safe(phase)?.hp==10;
                Need(report.yellowToGreen,"Yellow 10 did not transition to green 10",report);phase.Validate();
                for(int i=0;i<10;i++)collect.Invoke(phase,new object[]{1,step,0f});
                report.revealedPayload=Safe(phase)==null&&phase.Pieces.Values.Count(p=>p.family=="coin")==8&&
                    phase.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor)==2&&
                    phase.Goals["coin"]==8&&phase.Goals["rainlight"]==8&&phase.Goals["floor"]==72;
                Need(report.revealedPayload,"Small Safe did not reveal eight coins and two cabinets",report);phase.Validate();
                var invalid=JsonUtility.FromJson<LevelData>(asset.text);
                invalid.obstacles.First(o=>o.family=="safe").safeCoinCount=9;
                bool rejected=false;
                try{new BoardModel(invalid);}catch(ArgumentException){rejected=true;}
                Need(rejected,"Small Safe accepted a ninth concealed coin",report);
                for(int trialNumber=0;trialNumber<16;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);
                    var random=new System.Random(335025+trialNumber*61);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<38){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(90)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);
                            var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(SafeProgress(next)-SafeProgress(trial))*70+
                                (trial.Goals["violet"]-next.Goals["violet"])*50+
                                (trial.Goals["rainlight"]-next.Goals["rainlight"])*80+
                                (trial.Goals["coin"]-next.Goals["coin"])*75+
                                (trial.Goals["floor"]-next.Goals["floor"])*25+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+
                                next.LegalSwaps().Count*.5+random.NextDouble()*18;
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
                        report.bestActions=path.Count;report.bestCoins=trial.Goals["coin"];
                        report.bestLights=trial.Goals["rainlight"];report.bestViolets=trial.Goals["violet"];
                        report.bestFloor=trial.Goals["floor"];report.bestVacant=trial.Active.Count-trial.Pieces.Count;
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.bestVacant==0,"No checked path cleared Level 25 in 38 moves",report);
                report.status="PASS_LEVEL25_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review335\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL25_CANDIDATE"?0:1);
        }
    }
}
#endif
