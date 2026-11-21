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
    public static class Level34CrateCabinetSoil348Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL34_CRATE_CABINET_SOIL_CANDIDATE",error="";
            public string scope="Unity Editor candidate geometry, mechanics, checkpoint and route; no Android or human difficulty claim.";
            public int checks,trials,openingPieces,openingCrates,openingCabinets,openingSeekers,openingSoil,openingBulbs,openingLegal;
            public int bestActions,bestCrates,bestBulbs,bestSoil,terminalMoves,terminalVacant;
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
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW348_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level34_CrateCabinetSoil348.json");
                Need(asset!=null,"Level 34 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingCrates=board.Goals["crate"];
                report.openingBulbs=board.Goals["rainlight"];report.openingSoil=board.Goals["floor"];
                report.openingCabinets=board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor);
                report.openingSeekers=board.Pieces.Values.Count(p=>p.family=="power"&&(p.power==11||p.power==16));
                report.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==34&&level.soilMode&&!level.soilStartsBare&&level.columns==9&&level.rows==10&&
                    level.activeCells.Length==75&&level.coveredFloorCells.Length==51&&level.movesProposal==26&&
                    report.openingPieces==75&&report.openingCrates==24&&report.openingCabinets==6&&
                    report.openingSeekers==5&&report.openingSoil==24&&report.openingBulbs==24&&report.openingLegal>0,
                    "Native-inspired crate/cabinet/Soil opening differs",report);
                using(var visual=new CoveredFloorVisual255(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                         visual.Tile.texture.width==64&&visual.Tile.texture.height==64,
                         "Soil underlay art or board geometry would clip",report);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),
                    "Opening checkpoint differs",report);
                var soilKeys=Enumerable.Range(0,4).SelectMany(y=>Enumerable.Range(3,6).Select(x=>board.Key(x,y))).ToArray();
                for(int trialNumber=0;trialNumber<20;trialNumber++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(348034+trialNumber*97);
                    var path=new List<ReplayMove>();
                    while(trial.Status=="Playing"&&path.Count<26){
                        var snapshot=trial.Checkpoint();double best=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var candidate in Choices(trial).OrderBy(_=>random.Next()).Take(90)){
                            var next=BoardModel.FromCheckpoint(level,snapshot);var result=Apply(next,candidate);
                            if(!result.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(trial.Goals["crate"]-next.Goals["crate"])*120+
                                (trial.Goals["rainlight"]-next.Goals["rainlight"])*155+
                                (trial.Goals["floor"]-next.Goals["floor"])*180+
                                next.Pieces.Values.Count(p=>p.family=="power")*12+next.LegalSwaps().Count*.15+
                                random.NextDouble()*20;
                            if(next.Status=="Won")score+=100000;
                            if(score>best){best=score;chosen=candidate;}
                        }
                        if(chosen==null)break;
                        chosen.before=CampaignReplayRules.Fingerprint(trial);
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",report);
                        chosen.after=CampaignReplayRules.Fingerprint(trial);path.Add(chosen);
                        trial.Validate();
                        Need(trial.Active.Count==trial.Pieces.Count,
                            "Settled Level 34 board has vacancies after action "+path.Count+" "+chosen.kind+
                            " "+chosen.ax+","+chosen.ay+"->"+chosen.bx+","+chosen.by+": "+
                            string.Join(";",trial.Active.Where(k=>!trial.Pieces.ContainsKey(k)).Select(k=>(k%level.columns)+","+(k/level.columns))),report);
                        Need(soilKeys.All(k=>!trial.CoveredFloor.Contains(k)||
                            !trial.Pieces.ContainsKey(k)||trial.Pieces[k].family!="cabinet"),
                            "Soil cleared through an intact cabinet",report);
                        var checkpoint=trial.Checkpoint();
                        Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,checkpoint).Checkpoint())==JsonUtility.ToJson(checkpoint),
                            "Move checkpoint differs",report);
                    }
                    report.trials++;
                    int sum=trial.Goals["crate"]+trial.Goals["rainlight"]+trial.Goals["floor"];
                    if(trialNumber==0||sum<report.bestCrates+report.bestBulbs+report.bestSoil){
                        report.bestActions=path.Count;report.bestCrates=trial.Goals["crate"];
                        report.bestBulbs=trial.Goals["rainlight"];report.bestSoil=trial.Goals["floor"];
                    }
                    if(trial.Status=="Won"){
                        report.terminalMoves=trial.Moves;report.terminalVacant=trial.Active.Count-trial.Pieces.Count;
                        report.path=path.ToArray();break;
                    }
                }
                Need(report.path!=null&&report.terminalVacant==0,"No checked crate/cabinet/Soil clear within 26 moves",report);
                report.status="PASS_LEVEL34_CRATE_CABINET_SOIL_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review348\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL34_CRATE_CABINET_SOIL_CANDIDATE"?0:1);
        }
    }
}
#endif
