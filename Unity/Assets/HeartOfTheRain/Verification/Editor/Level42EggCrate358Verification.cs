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
    public static class Level42EggCrate358Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL42_CANDIDATE",error="";
            public string scope="Unity Editor model-only check of an inactive Level 42 candidate; no Android or human difficulty claim.";
            public int checks,openingMoves,openingEggs,openingCrates,openingVacant;
            public int firstEggs,firstCrates,firstMoves,trials,bestEggs=40,bestCrates=40,bestActions,bestMoves,bestVacant;
            public string bestStatus;
            public ReplayMove[] path;
        }
        static void Need(bool ok,string message,Report r){r.checks++;if(!ok)throw new InvalidOperationException(message);}
        static IEnumerable<ReplayMove> Choices(BoardModel board){
            foreach(var pair in board.LegalSwaps())yield return new ReplayMove{kind="swap",ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y};
            foreach(var power in board.Pieces.Values.Where(p=>p.family=="power"))yield return new ReplayMove{kind="tap",ax=power.x,ay=power.y};
        }
        static TurnResult Apply(BoardModel board,ReplayMove move)=>move.kind=="tap"?
            board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        public static void Run(){
            var r=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW358_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",r);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level42_EggCrate358.json");
                Need(asset!=null,"Level 42 candidate missing",r);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);
                board.ValidateCampaignOpening();
                r.openingMoves=board.Moves;r.openingEggs=board.Goals["egg"];r.openingCrates=board.Goals["crate"];
                r.openingVacant=board.Active.Count-board.Pieces.Count;
                Need(level.globalLevel==42&&level.columns==9&&level.rows==10&&level.activeCells.Length==90&&
                    r.openingMoves==16&&r.openingEggs==40&&r.openingCrates==40&&r.openingVacant==0&&
                    board.Pieces.Values.Count(p=>p.family=="power")==3,"Retained Level 42 opening differs",r);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",r);
                var first=BoardModel.FromCheckpoint(level,opening);
                var result=first.Swap(4,9,4,8);
                Need(result.accepted,"Opening Orb/TNT swap rejected: "+result.reason,r);
                first.Validate();r.firstMoves=first.Moves;r.firstEggs=first.Goals["egg"];r.firstCrates=first.Goals["crate"];
                Need(r.firstMoves==15&&r.firstEggs<40&&r.firstCrates<40&&first.Active.Count==first.Pieces.Count,
                    "Opening combo did not affect both banks or refill",r);
                for(int i=0;i<10;i++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(358042+i*101);
                    var path=new List<ReplayMove>();int actions=0;
                    while(trial.Status=="Playing"&&actions<16){
                        var checkpoint=trial.Checkpoint();double highest=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var move in Choices(trial).OrderBy(_=>random.Next()).Take(26)){
                            var next=BoardModel.FromCheckpoint(level,checkpoint);var turn=Apply(next,move);
                            if(!turn.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=((trial.Goals["egg"]-next.Goals["egg"])+(trial.Goals["crate"]-next.Goals["crate"]))*300+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+next.LegalSwaps().Count*.1+random.NextDouble()*60;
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
                    int remaining=trial.Goals["egg"]+trial.Goals["crate"];
                    if(remaining<r.bestEggs+r.bestCrates||trial.Status=="Won"){
                        r.bestEggs=trial.Goals["egg"];r.bestCrates=trial.Goals["crate"];
                        r.bestActions=actions;r.bestMoves=trial.Moves;r.bestVacant=trial.Active.Count-trial.Pieces.Count;
                        r.bestStatus=trial.Status;r.path=path.ToArray();
                    }
                    if(trial.Status=="Won")break;
                }
                Need(r.bestStatus=="Won"&&r.bestVacant==0,"No checked Level 42 clear within 16 moves",r);
                r.status="PASS_LEVEL42_PREFLIGHT";
            }catch(Exception e){r.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review358\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(r,true));
            EditorApplication.Exit(r.status=="PASS_LEVEL42_PREFLIGHT"?0:1);
        }
    }
}
#endif
