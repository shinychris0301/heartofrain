#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.Localization;

namespace HeartOfTheRain.Verification {
    public static class Level10Safe280Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Local Level 10 Safe candidate model, no Android or human difficulty claim.";
            public int columns,rows,active,gems,moves,legalSwaps,firstRedCount,redCount,greenCount,coinsRevealed;
            public int actions,remainingMoves,remainingCoins,checkpointRestores;
            public string finalStatus="";
        }
        struct Action {public bool tap;public int ax,ay,bx,by;
            public TurnResult Apply(BoardModel board)=>tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
        }
        static Action[] Actions(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="power")
            .OrderBy(p=>p.id).Select(p=>new Action{tap=true,ax=p.x,ay=p.y})
            .Concat(board.LegalSwaps().Select(pair=>new Action{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y})).ToArray();
        static Piece Safe(BoardModel board)=>board.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
        static void Need(bool good,string message){if(!good)throw new InvalidOperationException(message);}
        static double Score(BoardModel before,BoardModel after,System.Random random){
            var a=Safe(after);int phase=a==null?2:a.color==1?1:0;
            double progress=phase==2?40:phase==1?20+(20-a.hp):20-a.hp;
            return (before.Goals["coin"]-after.Goals["coin"])*1000+progress*45+
                after.Pieces.Values.Count(p=>p.family=="power")*7+random.NextDouble();
        }
        public static void Run(){
            var report=new Report();string path=Environment.GetEnvironmentVariable("HOTR_REVIEW280_LEVEL10_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(path)&&Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                string source=Path.GetFullPath("../Verification/Campaign/Review280/C01_L010_Candidate.json");
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(source));
                Need(GameLocale.HasTranslation(level.introductionTitle)&&GameLocale.HasTranslation(level.introductionInstruction),
                    "Safe introduction must be localized");
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.active=board.Active.Count;
                report.gems=board.Pieces.Values.Count(p=>p.family=="gem");report.moves=board.Moves;
                report.legalSwaps=board.LegalSwaps().Count;report.firstRedCount=Safe(board).hp;
                Need(report.columns==9&&report.rows==10&&report.active==86&&report.gems==61&&
                    report.moves==28&&report.legalSwaps>0&&report.firstRedCount==20&&
                    board.Goals["coin"]==25&&board.Pieces.Values.Count(p=>p.family=="safe")==25,
                    "Level 10 opening differs from the retained geometry");
                var random=new System.Random(280010);var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int turn=0;turn<28&&board.Status=="Playing";turn++){
                    var checkpoint=board.Checkpoint();Need(checkpoint.version==3,"Safe checkpoint version missing");
                    var restored=BoardModel.FromCheckpoint(level,checkpoint);restored.Validate();report.checkpointRestores++;
                    Action choice=default;double best=double.NegativeInfinity;bool found=false;
                    foreach(var action in Actions(board).OrderBy(_=>random.Next()).Take(90)){
                        var projected=BoardModel.FromCheckpoint(level,checkpoint);
                        var result=action.Apply(projected);
                        if(!result.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                        double score=Score(board,projected,random);
                        if(projected.Status=="Won")score+=1000000;
                        if(score>best){best=score;choice=action;found=true;}
                    }
                    Need(found,"No accepted action at turn "+turn);
                    Need(choice.Apply(board).accepted,"Chosen action rejected");
                    board.Validate();report.actions=turn+1;
                    var safe=Safe(board);
                    if(safe!=null&&safe.color==2)report.redCount=safe.hp;
                    if(safe!=null&&safe.color==1)report.greenCount=safe.hp;
                    if(safe==null)report.coinsRevealed=Math.Max(report.coinsRevealed,board.Pieces.Values.Count(p=>p.family=="coin"));
                    Need(timer.Elapsed.TotalSeconds<75,"Candidate search exceeded bounded runtime");
                }
                report.finalStatus=board.Status;report.remainingMoves=board.Moves;
                report.remainingCoins=board.Goals["coin"];
                Need(report.greenCount>0&&report.coinsRevealed>0,"Safe color phases or coin reveal not reached");
                Need(board.Status=="Won"&&report.remainingCoins==0,"Candidate was not cleared inside 28 moves");
                report.status="PASS_LEVEL10_SAFE_MODEL";
            }catch(Exception ex){report.error=ex.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(path)){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");}
                Debug.Log("HOTR280 L10 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL10_SAFE_MODEL"?0:1);
            }
        }
    }
}
#endif
