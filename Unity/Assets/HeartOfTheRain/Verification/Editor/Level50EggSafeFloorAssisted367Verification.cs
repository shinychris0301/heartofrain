#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level50EggSafeFloorAssisted367Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL50_CANDIDATE",error="";
            public string scope="Unity 2022 Editor model-only check of inactive Level 50; no Android or human-balance claim.";
            public int checks,openingMoves,openingEggs,openingCoins,openingBulbs,openingFloor,openingVacant,openingLegal;
            public int trials,bestEggs=55,bestCoins=12,bestBulbs=4,bestFloor=79,bestActions,bestMoves,bestVacant;
            public string bestStatus;public ReplayMove[] path;
        }
        static void Need(bool ok,string message,Report r){r.checks++;if(!ok)throw new InvalidOperationException(message);}
        static IEnumerable<ReplayMove> Choices(BoardModel board){
            foreach(var pair in board.LegalSwaps())yield return new ReplayMove{kind="swap",ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y};
            foreach(var power in board.Pieces.Values.Where(p=>p.family=="power"))yield return new ReplayMove{kind="tap",ax=power.x,ay=power.y};
        }
        static TurnResult Apply(BoardModel board,ReplayMove move)=>move.kind=="tap"?
            board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        static double Progress(BoardModel board){
            var safe=board.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
            int safeProgress=safe==null?36:safe.color==2?10-safe.hp:safe.color==1?10+14-safe.hp:24+12-safe.hp;
            return (55-board.Goals["egg"])*3+(79-board.Goals["floor"])*.5+
                (12-board.Goals["coin"])*5+(4-board.Goals["rainlight"])*10+safeProgress*2;
        }
        public static void Run(){
            var r=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW367_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",r);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level50_EggSafeFloorAssisted367.json");
                Need(asset!=null,"Level 50 candidate missing",r);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);
                board.ValidateCampaignOpening();
                r.openingMoves=board.Moves;r.openingEggs=board.Goals["egg"];r.openingCoins=board.Goals["coin"];
                r.openingBulbs=board.Goals["rainlight"];r.openingFloor=board.Goals["floor"];
                r.openingVacant=board.Active.Count-board.Pieces.Count;r.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==50&&level.columns==9&&level.rows==11&&level.activeCells.Length==83&&
                    r.openingMoves==22&&r.openingEggs==55&&r.openingCoins==12&&r.openingBulbs==4&&
                    r.openingFloor==79&&r.openingVacant==0&&r.openingLegal>0&&
                    level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==55&&
                    level.obstacles.Count(o=>o.family=="safe"&&o.safeWidth==4&&o.safeCoinCount==12)==1&&level.initialPowerUps.Length==4,
                    "Retained Level 50 opening differs",r);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",r);
                for(int i=0;i<256;i++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(367050+i*101);
                    var path=new List<ReplayMove>();int actions=0;
                    while(trial.Status=="Playing"&&actions<22){
                        var checkpoint=trial.Checkpoint();double highest=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var move in Choices(trial).OrderBy(_=>random.Next()).Take(60)){
                            var next=BoardModel.FromCheckpoint(level,checkpoint);var turn=Apply(next,move);
                            if(!turn.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=(Progress(next)-Progress(trial))*300+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+next.LegalSwaps().Count*.1+random.NextDouble()*90;
                            if(next.Status=="Won")score+=100000;
                            if(score>highest){highest=score;chosen=move;}
                        }
                        if(chosen==null)break;
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",r);
                        trial.Validate();actions++;path.Add(chosen);
                        Need(trial.Active.Count==trial.Pieces.Count,"Settled board has an empty cell",r);
                        var restored=BoardModel.FromCheckpoint(level,trial.Checkpoint());
                        Need(JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(trial.Checkpoint()),"Move checkpoint differs",r);
                    }
                    r.trials++;
                    int remaining=trial.Goals["egg"]+trial.Goals["coin"]+trial.Goals["rainlight"]+trial.Goals["floor"];
                    if(remaining<r.bestEggs+r.bestCoins+r.bestBulbs+r.bestFloor||trial.Status=="Won"){
                        r.bestEggs=trial.Goals["egg"];r.bestCoins=trial.Goals["coin"];
                        r.bestBulbs=trial.Goals["rainlight"];r.bestFloor=trial.Goals["floor"];
                        r.bestActions=actions;r.bestMoves=trial.Moves;r.bestVacant=trial.Active.Count-trial.Pieces.Count;
                        r.bestStatus=trial.Status;r.path=path.ToArray();
                    }
                    if(trial.Status=="Won")break;
                }
                Need(r.bestStatus=="Won"&&r.bestVacant==0,"No checked Level 50 clear within 22 moves",r);
                r.status="PASS_LEVEL50_PREFLIGHT";
            }catch(Exception e){r.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review367\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(r,true));
            EditorApplication.Exit(r.status=="PASS_LEVEL50_PREFLIGHT"?0:1);
        }
    }
}
#endif
