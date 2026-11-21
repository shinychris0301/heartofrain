#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.Verification {
    public static class SafeCoinCount320Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Native Unity Safe coin-count variants and Level 10 regression; Android rendering is checked separately.";
            public int legacyCoins,variantCoins,revealedCoins,actions,checkpointRestores;
            public bool tamperedCheckpointRejected,invalidCountRejected;
        }
        struct Action {
            public bool tap; public int ax,ay,bx,by;
            public TurnResult Apply(BoardModel board)=>tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
        }
        static void Need(bool good,string message){if(!good)throw new InvalidOperationException(message);}
        static Piece Safe(BoardModel board)=>board.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
        static Action[] Actions(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="power")
            .OrderBy(p=>p.id).Select(p=>new Action{tap=true,ax=p.x,ay=p.y})
            .Concat(board.LegalSwaps().Select(pair=>new Action{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y})).ToArray();
        static double Score(BoardModel before,BoardModel after,System.Random random){
            var safe=Safe(after);int phase=safe==null?2:safe.color==1?1:0;
            double progress=phase==2?40:phase==1?20+(20-safe.hp):20-safe.hp;
            return (before.Goals["coin"]-after.Goals["coin"])*1000+progress*45+
                after.Pieces.Values.Count(p=>p.family=="power")*7+random.NextDouble();
        }
        public static void Run(){
            var report=new Report();string path=Environment.GetEnvironmentVariable("HOTR_REVIEW320_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(path)&&Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                var source=File.ReadAllText("Assets/HeartOfTheRain/M47/Data/Levels/C01_L010.json");
                var legacy=JsonUtility.FromJson<LevelData>(source);
                var oldBoard=new BoardModel(legacy);oldBoard.ValidateCampaignOpening();
                report.legacyCoins=oldBoard.Goals["coin"];
                Need(report.legacyCoins==25&&Safe(oldBoard).safeCoinCount==0,"Legacy Level 10 must retain its 25-coin default");

                var level=JsonUtility.FromJson<LevelData>(source);
                var authoredSafe=level.obstacles.Single(o=>o.family=="safe");
                authoredSafe.safeCoinCount=20;level.goals.Single(g=>g.family=="coin").count=20;
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.variantCoins=board.Goals["coin"];
                Need(report.variantCoins==20&&Safe(board).safeCoinCount==20,"20-coin Safe opening incorrect");

                var forged=board.Checkpoint();
                foreach(var piece in forged.board.pieces.Where(p=>p.family=="safe"))piece.safeCoinCount=25;
                forged.board.goals.Single(g=>g.family=="coin").count=25;
                try{BoardModel.FromCheckpoint(level,forged);}catch(InvalidOperationException){report.tamperedCheckpointRejected=true;}
                Need(report.tamperedCheckpointRejected,"A checkpoint must not change the authored Safe payout");

                var invalid=JsonUtility.FromJson<LevelData>(source);
                invalid.obstacles.Single(o=>o.family=="safe").safeCoinCount=26;
                try{new BoardModel(invalid);}catch(ArgumentException){report.invalidCountRejected=true;}
                Need(report.invalidCountRejected,"A Safe cannot reveal beyond its 25-cell footprint");

                var random=new System.Random(320015);var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int turn=0;turn<28&&Safe(board)!=null;turn++){
                    var checkpoint=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,checkpoint);
                    restored.Validate();report.checkpointRestores++;
                    Action choice=default;double best=double.NegativeInfinity;bool found=false;
                    foreach(var action in Actions(board).OrderBy(_=>random.Next()).Take(90)){
                        var projected=BoardModel.FromCheckpoint(level,checkpoint);
                        var result=action.Apply(projected);
                        if(!result.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                        double score=Score(board,projected,random);
                        if(score>best){best=score;choice=action;found=true;}
                    }
                    Need(found,"No accepted action at turn "+turn);
                    var accepted=choice.Apply(board);Need(accepted.accepted,"Chosen action rejected");
                    board.Validate();report.actions=turn+1;
                    if(Safe(board)==null){
                        report.revealedCoins=accepted.steps.SelectMany(s=>s.created).Count(p=>p.family=="coin");
                        Need(report.revealedCoins==20&&board.Goals["coin"]==20,"The Safe must reveal exactly 20 protected coins");
                        var coins=board.Pieces.Values.Where(p=>p.family=="coin").ToArray();
                        Need(coins.Length==20,"The opening wave collected a new coin");
                        Need(coins.All(p=>p.x>=authoredSafe.x&&p.x<authoredSafe.x+5&&
                            p.y>=authoredSafe.y&&p.y<authoredSafe.y+4),
                            "The 20 coins must occupy the Safe's lower four rows");
                        var resumed=BoardModel.FromCheckpoint(level,board.Checkpoint());
                        Need(resumed.Goals["coin"]==20&&resumed.Pieces.Values.Count(p=>p.family=="coin")==20,
                            "A settled 20-coin reveal must survive checkpoint restore");
                        report.checkpointRestores++;
                    }
                    Need(timer.Elapsed.TotalSeconds<75,"Bounded Safe search exceeded 75 seconds");
                }
                Need(Safe(board)==null,"Safe did not open within the Level 10 budget");
                report.status="PASS_SAFE_COIN_COUNT_MODEL";
            }catch(Exception ex){report.error=ex.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(path)){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");}
                Debug.Log("HOTR320 Safe count "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_SAFE_COIN_COUNT_MODEL"?0:1);
            }
        }
    }
}
#endif
