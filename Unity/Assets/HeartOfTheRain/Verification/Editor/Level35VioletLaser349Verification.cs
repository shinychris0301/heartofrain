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
    public static class Level35VioletLaser349Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL35_VIOLET_LASER_CANDIDATE",error="";
            public string scope="Unity Editor candidate opening, checkpoint and playable-route check; no Android or human balance claim.";
            public int checks,trials,openingViolets,openingLasers,openingBombs,openingVacant,openingLegal;
            public int bestActions,bestViolets,bestLasers,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW349_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level35_VioletLaser349.json");
                Need(asset!=null,"Level 35 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingViolets=board.Goals["violet"];report.openingLasers=board.Goals["laser"];
                report.openingBombs=board.Pieces.Values.Count(p=>p.family=="power"&&p.power==21);
                report.openingVacant=board.Active.Count-board.Pieces.Count;report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==35&&level.columns==9&&level.rows==10&&level.activeCells.Length==84&&
                    level.movesProposal==18&&report.openingViolets==50&&report.openingLasers==2&&
                    report.openingBombs==5&&report.openingVacant==0&&report.openingLegal>0,
                    "Native-inspired violet/laser opening differs",report);
                using(var visual=new ActiveBoardVisual281(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                         visual.Mask.texture.width==606&&visual.Mask.texture.height==670,
                         "Revised active-cell surface and mask dimensions differ",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),
                    "Opening checkpoint differs",report);
                for(int trialNumber=0;trialNumber<36;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(349035+trialNumber*101);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<18){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(90)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["violet"]-next.Goals["violet"])*120+
                                (trial.Goals["laser"]-next.Goals["laser"])*700+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+next.LegalSwaps().Count*.15+
                                random.NextDouble()*25;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        Need(trial.Active.Count==trial.Pieces.Count,
                            "Settled Level 35 board has vacancies after action "+path.Count+" "+chosen.kind+" "+
                            chosen.ax+","+chosen.ay+"->"+chosen.bx+","+chosen.by+": "+
                            string.Join(";",trial.Active.Where(k=>!trial.Pieces.ContainsKey(k)).Select(k=>(k%level.columns)+","+(k/level.columns))),report);
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),
                            "Move checkpoint differs",report);
                    }
                    report.trials++;
                    int sum=trial.Goals["violet"]+trial.Goals["laser"];
                    if(trialNumber==0||sum<report.bestViolets+report.bestLasers){
                        report.bestActions=path.Count;report.bestViolets=trial.Goals["violet"];report.bestLasers=trial.Goals["laser"];
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;
                        report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked violet/laser clear within 18 moves",report);
                report.status="PASS_LEVEL35_VIOLET_LASER_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review349\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL35_VIOLET_LASER_CANDIDATE"?0:1);
        }
    }
}
#endif
