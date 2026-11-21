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
    // Bounded, ordinary-action playability probe for the isolated floor candidate.
    public static class ReferenceLevel4Path258Verification {
        const string CandidatePath="Assets/HeartOfTheRain/M47/Data/Levels/C01_L004_FloorCandidate_R1.json";
        [Serializable] sealed class Move {
            public bool tap;public int ax,ay,bx,by;
            public string Label=>tap?"tap "+ax+"/"+ay:"swap "+ax+"/"+ay+" -> "+bx+"/"+by;
        }
        [Serializable] sealed class Turn {
            public int number,moves,remaining,powers,empty;public string action,status;
        }
        [Serializable] sealed class Trial {
            public string policy,prefix,status,error,finalFingerprint;public int boardSeed,choiceSeed,actions,remaining,powersTapped,maxEmptyCells,minimumRemaining;
            public bool replayVerified;public List<Turn> timeline=new List<Turn>();
        }
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity Editor bounded model search on isolated Level 4 candidate; no human difficulty, Android, active-level or reference-parity claim.";
            public int trials,wins,outOfMoves,faults,minimumRemaining;public List<Trial> paths=new List<Trial>();
        }
        static void Need(bool condition,string reason){if(!condition)throw new InvalidOperationException(reason);}
        static TurnResult Apply(BoardModel board,Move move)=>move.tap?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        static List<Move> Choices(BoardModel board){
            var actions=board.Pieces.Values.Where(piece=>piece.family=="power").OrderBy(piece=>piece.id)
                .Select(piece=>new Move{tap=true,ax=piece.x,ay=piece.y}).ToList();
            actions.AddRange(board.LegalSwaps().Select(pair=>new Move{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y}));
            return actions;
        }
        static int PowerValue(BoardModel board)=>board.Pieces.Values.Where(piece=>piece.family=="power")
            .Sum(piece=>piece.power==7?55:piece.power==21?32:20);
        static void Commit(ref BoardModel board,Move move,List<Move> played,Trial trial,BoardModel evaluated=null){
            int before=board.Moves;
            var result=evaluated==null?Apply(board,move):null;
            Need(evaluated!=null||result!=null&&result.accepted,"Chosen action rejected: "+move.Label+" "+result?.reason);
            if(evaluated!=null)board=evaluated;
            Need(board.Moves==before-1,"Accepted action did not consume one move");
            board.Validate();
            Need(board.Status!="Engine fault"&&board.Status!="Resolution limit"&&board.Status!="No legal moves","Model hazard: "+board.Status);
            int empty=board.Active.Count-board.Pieces.Count;
            Need(empty==0,"Settled board has "+empty+" empty active cells");
            if(move.tap)trial.powersTapped++;
            played.Add(move);
            trial.minimumRemaining=Math.Min(trial.minimumRemaining,board.Goals["floor"]);
            trial.maxEmptyCells=Math.Max(trial.maxEmptyCells,empty);
            trial.timeline.Add(new Turn{number=board.Turn,moves=board.Moves,remaining=board.Goals["floor"],powers=board.Pieces.Values.Count(piece=>piece.family=="power"),empty=empty,action=move.Label,status=board.Status});
        }
        static Trial Play(LevelData level,string policy,string prefix,int choiceSeed,int boardSeed){
            var trial=new Trial{policy=policy,prefix=prefix,boardSeed=boardSeed,choiceSeed=choiceSeed,minimumRemaining=level.goals.Single(goal=>goal.family=="floor").count};
            var board=new BoardModel(level,(uint)boardSeed);var random=new System.Random(choiceSeed);var played=new List<Move>();
            try {
                Commit(ref board,new Move{ax=4,ay=4,bx=4,by=3},played,trial);
                if(prefix=="reference3"){
                    Commit(ref board,new Move{ax=4,ay=4,bx=4,by=3},played,trial);
                    Commit(ref board,new Move{tap=true,ax=4,ay=3},played,trial);
                }
                while(board.Status=="Playing"&&board.Moves>0){
                    var choices=Choices(board);Need(choices.Count>0,"Playing board has no legal action");
                    Move selected=null;BoardModel selectedModel=null;
                    if(policy=="random"){
                        var taps=choices.Where(action=>action.tap).ToArray();var swaps=choices.Where(action=>!action.tap).ToArray();
                        selected=taps.Length>0&&random.Next(3)!=0?taps[random.Next(taps.Length)]:swaps.Length>0?swaps[random.Next(swaps.Length)]:taps[random.Next(taps.Length)];
                    } else {
                        var sample=policy=="all"?choices:choices.OrderBy(action=>random.Next()).Take(16).ToList();
                        if(policy!="all")foreach(var tap in choices.Where(action=>action.tap))if(!sample.Contains(tap))sample.Add(tap);
                        var checkpoint=board.Checkpoint();double best=double.NegativeInfinity;
                        foreach(var move in sample){
                            var projected=BoardModel.FromCheckpoint(level,checkpoint);var result=Apply(projected,move);
                            if(result==null||!result.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                            double score=(board.Goals["floor"]-projected.Goals["floor"])*100+PowerValue(projected)*.6+random.NextDouble()*3;
                            if(projected.Status=="Won")score+=100000;
                            if(score>best){best=score;selected=move;selectedModel=projected;}
                        }
                        Need(selected!=null,"No safe action in bounded objective sample");
                    }
                    Commit(ref board,selected,played,trial,selectedModel);
                }
                trial.actions=played.Count;trial.remaining=board.Goals["floor"];trial.status=board.Status;
                trial.finalFingerprint=CampaignReplayRules.Fingerprint(board);
                if(board.Status=="Won"){
                    var replay=new BoardModel(level,(uint)boardSeed);
                    foreach(var move in played){var turn=Apply(replay,move);Need(turn!=null&&turn.accepted,"Winning path did not replay: "+move.Label);}
                    trial.replayVerified=replay.Status=="Won"&&CampaignReplayRules.Fingerprint(replay)==trial.finalFingerprint;
                    Need(trial.replayVerified,"Winning path did not replay to the same board");
                }
            }catch(Exception error){trial.status="ERROR";trial.error=error.ToString();}
            return trial;
        }
        public static void Run(){
            var report=new Report();
            try {
                var requested=Environment.GetEnvironmentVariable("HOTR_LEVEL4_258_SOURCE");
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(string.IsNullOrEmpty(requested)?CandidatePath:requested);Need(source!=null,"Level 4 definition missing");
                if(!string.IsNullOrEmpty(requested))report.scope="Native Unity bounded ordinary-action paths on the explicitly requested Level 4 definition; no human balance or hidden reference-refill parity claim.";
                var level=JsonUtility.FromJson<LevelData>(source.text);new BoardModel(level).ValidateCampaignOpening();
                for(int i=0;i<6;i++)report.paths.Add(Play(level,"random","guided1",25800+i,level.tileSeed));
                for(int i=0;i<6;i++)report.paths.Add(Play(level,"sample16","guided1",25900+i,level.tileSeed));
                for(int i=0;i<2;i++)report.paths.Add(Play(level,"all","reference3",26000+i,level.tileSeed));
                foreach(int seed in new[]{1655,1688}){
                    report.paths.Add(Play(level,"random","guided1",27000+seed,seed));
                    report.paths.Add(Play(level,"sample16","guided1",28000+seed,seed));
                    report.paths.Add(Play(level,"all","reference3",29000+seed,seed));
                }
                report.trials=report.paths.Count;report.wins=report.paths.Count(path=>path.status=="Won"&&path.replayVerified);
                report.outOfMoves=report.paths.Count(path=>path.status=="Out of moves");report.faults=report.paths.Count(path=>path.status=="ERROR");
                report.minimumRemaining=report.paths.Min(path=>path.minimumRemaining);
                report.status=report.faults>0?"FAIL_MODEL_HAZARD":report.wins>0?"PASS_WIN_PATH_FOUND":"BOUNDED_SEARCH_NO_WIN";
            }catch(Exception error){report.error=error.ToString();report.status="FAIL_SETUP";}
            string output=Environment.GetEnvironmentVariable("HOTR_LEVEL4_258_OUT");Need(!string.IsNullOrEmpty(output),"Explicit E: output required");
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"Level4Paths_Checks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.faults>0||report.error!=""?1:0);
        }
    }
}
#endif
