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
    public static class Level47CrateSpiritFloor363Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL47_CANDIDATE",error="";
            public string scope="Unity 2022 Editor model-only check of inactive Level 47; no Android or human-balance claim.";
            public int checks,openingMoves,openingCrates,openingGhosts,openingFloor,openingVacant,openingPowers,openingLegal;
            public int trials,bestCrates=32,bestGhosts=30,bestFloor=40,bestActions,bestMoves,bestVacant;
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
            var r=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW363_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",r);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level47_CrateSpiritFloor363.json");
                Need(asset!=null,"Level 47 candidate missing",r);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);
                board.ValidateCampaignOpening();
                r.openingMoves=board.Moves;r.openingCrates=board.Goals["crate"];r.openingGhosts=board.Goals["ghost"];r.openingFloor=board.Goals["floor"];
                r.openingVacant=board.Active.Count-board.Pieces.Count;r.openingPowers=board.Pieces.Values.Count(p=>p.family=="power");
                r.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==47&&level.columns==9&&level.rows==11&&level.activeCells.Length==93&&
                    r.openingMoves==20&&r.openingCrates==32&&r.openingGhosts==30&&r.openingFloor==40&&r.openingVacant==0&&
                    r.openingPowers==5&&level.obstacles.Count(o=>o.family=="ghostbox")==44&&level.obstacles.Count(o=>o.family=="crate")==32,
                    "Retained Level 47 opening differs",r);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",r);
                for(int i=0;i<256;i++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(363047+i*101);
                    var path=new List<ReplayMove>();int actions=0;
                    while(trial.Status=="Playing"&&actions<20){
                        var checkpoint=trial.Checkpoint();double highest=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var move in Choices(trial).OrderBy(_=>random.Next()).Take(40)){
                            var next=BoardModel.FromCheckpoint(level,checkpoint);var turn=Apply(next,move);
                            if(!turn.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=((trial.Goals["crate"]-next.Goals["crate"])+(trial.Goals["ghost"]-next.Goals["ghost"])*7+
                                (trial.Goals["floor"]-next.Goals["floor"])*.4)*300+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+next.LegalSwaps().Count*.1+random.NextDouble()*65;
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
                    int remaining=trial.Goals["crate"]+trial.Goals["ghost"]+trial.Goals["floor"];
                    if(remaining<r.bestCrates+r.bestGhosts+r.bestFloor||trial.Status=="Won"){
                        r.bestCrates=trial.Goals["crate"];r.bestGhosts=trial.Goals["ghost"];r.bestFloor=trial.Goals["floor"];
                        r.bestActions=actions;r.bestMoves=trial.Moves;r.bestVacant=trial.Active.Count-trial.Pieces.Count;
                        r.bestStatus=trial.Status;r.path=path.ToArray();
                    }
                    if(trial.Status=="Won")break;
                }
                Need(r.bestStatus=="Won"&&r.bestVacant==0,"No checked Level 47 clear within 20 moves",r);
                r.status="PASS_LEVEL47_PREFLIGHT";
            }catch(Exception e){r.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review361\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(r,true));
            EditorApplication.Exit(r.status=="PASS_LEVEL47_PREFLIGHT"?0:1);
        }
    }
}
#endif
