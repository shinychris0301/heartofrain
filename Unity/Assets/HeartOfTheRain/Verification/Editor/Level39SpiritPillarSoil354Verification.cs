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
    public static class Level39SpiritPillarSoil354Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL39_CANDIDATE",error="";
            public string scope="Unity Editor candidate opening, checkpoint and playable-route check; no Android or human balance claim.";
            public int checks,trials,openingEmeralds,openingGhosts,openingSoil,openingBoxes,openingPillars,openingBombs,openingVacant,openingLegal;
            public int bestActions,bestEmeralds,bestGhosts,bestSoil,terminalMoves,terminalVacant;
            public string openingActions,terminalVacantCells;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW354_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level39_SpiritPillarSoil354.json");
                Need(asset!=null,"Level 39 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingEmeralds=board.Goals["emerald"];report.openingGhosts=board.Goals["ghost"];report.openingSoil=board.Goals["floor"];
                report.openingBoxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.openingPillars=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor);
                report.openingBombs=board.Pieces.Values.Count(p=>p.family=="power"&&p.power==21);
                report.openingVacant=board.Active.Count-board.Pieces.Count;report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==39&&level.soilMode&&level.columns==9&&level.rows==10&&
                     level.activeCells.Length==84&&level.coveredFloorCells.Length==34&&level.movesProposal==25&&
                     report.openingEmeralds==13&&report.openingGhosts==42&&report.openingSoil==50&&
                     report.openingBoxes==28&&report.openingPillars==13&&report.openingBombs==4&&report.openingVacant==0,
                     "Reference-informed opening differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                         visual.Mask.texture.width==606&&visual.Mask.texture.height==670&&
                         visual.Tile.texture.width==64,"Soil board surface would clip",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",report);
                report.openingActions=string.Join("; ",Choices(board).Select(move=>{
                    var next=BoardModel.FromCheckpoint(level,opening);var result=Apply(next,move);
                    return move.kind+"@"+move.ax+","+move.ay+"="+result.accepted+"/"+next.Status+"/"+
                        next.Goals["emerald"]+","+next.Goals["ghost"]+","+next.Goals["floor"]+
                        "/power:"+next.Pieces.Values.Count(p=>p.family=="power")+
                        "/gems:"+next.Pieces.Values.Count(p=>p.family=="gem");
                }).ToArray());
                for(int trialNumber=0;trialNumber<60;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(354039+trialNumber*101);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<25){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(80)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["emerald"]-next.Goals["emerald"])*260+
                                (trial.Goals["ghost"]-next.Goals["ghost"])*110+
                                (trial.Goals["floor"]-next.Goals["floor"])*180+
                                (trial.Pieces.Values.Count(p=>p.family=="ghostbox")-next.Pieces.Values.Count(p=>p.family=="ghostbox"))*10+
                                next.Pieces.Values.Count(p=>p.family=="power")*16+next.LegalSwaps().Count*.1+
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
                    int sum=trial.Goals["emerald"]+trial.Goals["ghost"]+trial.Goals["floor"];
                    if(trialNumber==0||sum<report.bestEmeralds+report.bestGhosts+report.bestSoil){
                        report.bestActions=path.Count;report.bestEmeralds=trial.Goals["emerald"];
                        report.bestGhosts=trial.Goals["ghost"];report.bestSoil=trial.Goals["floor"];
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;
                        report.terminalVacantCells=string.Join(",",trial.Active.Where(k=>!trial.Pieces.ContainsKey(k)).Select(k=>"("+(k%level.columns)+","+(k/level.columns)+")").ToArray());
                        report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked Level 39 clear within 25 moves",report);
                report.status="PASS_LEVEL39_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review354\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL39_CANDIDATE"?0:1);
        }
    }
}
#endif
