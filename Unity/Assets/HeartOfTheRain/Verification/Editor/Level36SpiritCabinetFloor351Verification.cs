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
    public static class Level36SpiritCabinetFloor351Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL36_SPIRIT_CABINET_FLOOR_CANDIDATE",error="";
            public string scope="Unity Editor candidate opening, checkpoint and playable-route check; no Android or human balance claim.";
            public int checks,trials,openingGhosts,openingBulbs,openingFloor,openingBoxes,openingCabinets,openingBombs,openingVacant,openingLegal;
            public int bestActions,bestGhosts,bestBulbs,bestFloor,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW351_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level36_SpiritCabinetFloor351.json");
                Need(asset!=null,"Level 36 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingGhosts=board.Goals["ghost"];report.openingBulbs=board.Goals["rainlight"];report.openingFloor=board.Goals["floor"];
                report.openingBoxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.openingCabinets=board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor);
                report.openingBombs=board.Pieces.Values.Count(p=>p.family=="power"&&p.power==21);
                report.openingVacant=board.Active.Count-board.Pieces.Count;report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==36&&!level.soilMode&&level.columns==9&&level.rows==11&&
                     level.activeCells.Length==83&&level.coveredFloorCells.Length==4&&level.movesProposal==30&&
                     report.openingGhosts==24&&report.openingBulbs==40&&report.openingFloor==79&&
                     report.openingBoxes==19&&report.openingCabinets==10&&report.openingBombs==5&&
                     report.openingVacant==4&&report.openingLegal>0,
                     "Reference-informed opening differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                         visual.Mask.texture.width==606&&visual.Mask.texture.height==734&&
                         visual.Tile.texture.width==(ConnectedFloorSurface407.EnabledFor(level)?256:64)&&Math.Abs(visual.Tile.bounds.size.x-1)<.001f,"Spreading floor geometry and unit-sized icon remain correct",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),
                     "Opening checkpoint differs",report);
                for(int trialNumber=0;trialNumber<20;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(351036+trialNumber*101);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<30){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(80)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["ghost"]-next.Goals["ghost"])*140+
                                (trial.Goals["rainlight"]-next.Goals["rainlight"])*170+
                                (trial.Goals["floor"]-next.Goals["floor"])*170+
                                next.Pieces.Values.Count(p=>p.family=="power")*14+next.LegalSwaps().Count*.1+
                                random.NextDouble()*20;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),
                            "Move checkpoint differs",report);
                    }
                    report.trials++;
                    int sum=trial.Goals["ghost"]+trial.Goals["rainlight"]+trial.Goals["floor"];
                    if(trialNumber==0||sum<report.bestGhosts+report.bestBulbs+report.bestFloor){
                        report.bestActions=path.Count;report.bestGhosts=trial.Goals["ghost"];
                        report.bestBulbs=trial.Goals["rainlight"];report.bestFloor=trial.Goals["floor"];
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;
                        report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked Level 36 clear within 30 moves",report);
                report.status="PASS_LEVEL36_SPIRIT_CABINET_FLOOR_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review351\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL36_SPIRIT_CABINET_FLOOR_CANDIDATE"?0:1);
        }
    }
}
#endif
