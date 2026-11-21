#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Bounded playability probe for the isolated Violet candidate, not a difficulty claim.
    public static class VioletPath261Verification {
        const string Candidate="Assets/HeartOfTheRain/M47/Data/Levels/C01_L007_VioletCandidate_R1.json";
        [Serializable] sealed class Action {
            public bool tap; public int ax,ay,bx,by;
        }
        [Serializable] sealed class Trial {
            public string policy,status,error; public int actions,remaining,minimumRemaining,maxEmptyCells;
            public bool replayVerified;
        }
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity Editor bounded Violet candidate model paths; no Android, human difficulty or reference-rule parity claim.";
            public int trials,wins,outOfMoves,faults; public List<Trial> paths=new List<Trial>();
        }
        static void Check(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
        static TurnResult Apply(BoardModel board,Action action)=>action.tap?board.Tap(action.ax,action.ay):board.Swap(action.ax,action.ay,action.bx,action.by);
        static List<Action> Actions(BoardModel board){
            var result=board.Pieces.Values.Where(piece=>piece.family=="power").OrderBy(piece=>piece.id)
                .Select(piece=>new Action{tap=true,ax=piece.x,ay=piece.y}).ToList();
            result.AddRange(board.LegalSwaps().Select(pair=>new Action{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y}));
            return result;
        }
        static Trial Play(LevelData level,string policy,int seed){
            var trial=new Trial{policy=policy,minimumRemaining=63};var board=new BoardModel(level);var random=new System.Random(seed);
            var played=new List<Action>();
            try {
                while(board.Status=="Playing"&&board.Moves>0){
                    var choices=Actions(board);Check(choices.Count>0,"No ordinary action available");
                    Action selected=null;BoardModel projected=null;
                    if(played.Count==0)selected=new Action{ax=5,ay=2,bx=5,by=1};
                    else if(policy=="random")selected=choices[random.Next(choices.Count)];
                    else {
                        var checkpoint=board.Checkpoint();double best=double.NegativeInfinity;
                        foreach(var choice in choices.OrderBy(_=>random.Next()).Take(16)){
                            var sample=BoardModel.FromCheckpoint(level,checkpoint);var result=Apply(sample,choice);
                            if(result==null||!result.accepted||sample.Status=="Engine fault"||sample.Status=="Resolution limit"||sample.Status=="No legal moves")continue;
                            double gain=board.Goals["violet"]-sample.Goals["violet"];
                            double power=sample.Pieces.Values.Count(piece=>piece.family=="power");
                            double score=gain*100+power*8+random.NextDouble();
                            if(sample.Status=="Won")score+=100000;
                            if(score>best){best=score;selected=choice;projected=sample;}
                        }
                    }
                    Check(selected!=null,"No safe sampled action");
                    int before=board.Moves;
                    if(projected!=null)board=projected;else{var result=Apply(board,selected);Check(result!=null&&result.accepted,"Chosen action rejected");}
                    Check(board.Moves==before-1,"Accepted action did not consume one move");
                    board.Validate();Check(board.Status!="Engine fault"&&board.Status!="Resolution limit"&&board.Status!="No legal moves","Model hazard: "+board.Status);
                    int empty=board.Active.Count-board.Pieces.Count;trial.maxEmptyCells=Math.Max(trial.maxEmptyCells,empty);
                    Check(empty==0,"Settled board contains empty cells");
                    trial.minimumRemaining=Math.Min(trial.minimumRemaining,board.Goals["violet"]);played.Add(selected);
                }
                trial.actions=played.Count;trial.remaining=board.Goals["violet"];trial.status=board.Status;
                if(board.Status=="Won"){
                    var replay=new BoardModel(level);
                    foreach(var action in played){var turn=Apply(replay,action);Check(turn!=null&&turn.accepted,"Winning path failed replay");}
                    trial.replayVerified=replay.Status=="Won"&&JsonUtility.ToJson(replay.Snapshot())==JsonUtility.ToJson(board.Snapshot());
                    Check(trial.replayVerified,"Winning path settled differently on replay");
                }
            }catch(Exception error){trial.status="ERROR";trial.error=error.ToString();}
            return trial;
        }
        public static void Run(){
            var report=new Report();
            try {
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(Candidate);Check(source!=null,"Candidate missing");
                var level=JsonUtility.FromJson<LevelData>(source.text);new BoardModel(level).ValidateCampaignOpening();
                for(int i=0;i<4;i++)report.paths.Add(Play(level,"random",26100+i));
                for(int i=0;i<6;i++)report.paths.Add(Play(level,"sample16",26200+i));
                report.trials=report.paths.Count;report.wins=report.paths.Count(path=>path.status=="Won"&&path.replayVerified);
                report.outOfMoves=report.paths.Count(path=>path.status=="Out of moves");report.faults=report.paths.Count(path=>path.status=="ERROR");
                report.status=report.faults>0?"FAIL_MODEL_HAZARD":report.wins>0?"PASS_WIN_PATH_FOUND":"BOUNDED_SEARCH_NO_WIN";
            }catch(Exception error){report.error=error.ToString();report.status="FAIL_SETUP";}
            var output=Environment.GetEnvironmentVariable("HOTR_VIOLET261_OUT");Check(!string.IsNullOrEmpty(output),"Explicit E: output required");
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"VioletPaths_Checks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""&&report.faults==0?0:1);
        }
    }
}
#endif
