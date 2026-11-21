#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;

namespace HeartOfTheRain.Verification {
    public static class Level11Emerald281Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Local active Level 11 Emerald model; no human difficulty or exact reference rule claim.";
            public int columns,rows,active,gems,moves,legalSwaps,emeraldBodies,emeraldGoal,actions,remainingMoves,remainingGoal,checkpointRestores,visualWidth,visualHeight;
            public string finalStatus="";
        }
        struct Move {public bool tap;public int ax,ay,bx,by;
            public TurnResult Apply(BoardModel board)=>tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
        }
        static Move[] Moves(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="power")
            .OrderBy(p=>p.id).Select(p=>new Move{tap=true,ax=p.x,ay=p.y})
            .Concat(board.LegalSwaps().Select(pair=>new Move{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y})).ToArray();
        static int RemainingSegments(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).Sum(p=>p.hp);
        static void Need(bool good,string message){if(!good)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();string path=Environment.GetEnvironmentVariable("HOTR_REVIEW281_LEVEL11_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(path)&&Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(bank&&bank.levels!=null&&bank.levels.Length==50&&bank.levels[10],"Active Level 11 bank binding missing");
                var level=JsonUtility.FromJson<LevelData>(bank.levels[10].text);
                using(var visual=new ActiveBoardVisual281(level)){
                    report.visualWidth=(int)visual.Surface.rect.width;
                    report.visualHeight=(int)visual.Surface.rect.height;
                    Need(report.visualWidth==606&&report.visualHeight==670&&visual.Mask.rect.width==606&&visual.Mask.rect.height==670,
                        "Active Emerald surface and mask must have a 9x10 cell pitch");
                }
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.active=board.Active.Count;
                report.gems=board.Pieces.Values.Count(p=>p.family=="gem");report.moves=board.Moves;
                report.legalSwaps=board.LegalSwaps().Count;report.emeraldBodies=board.Pieces.Values.Count(p=>p.family=="emerald");
                report.emeraldGoal=board.Goals["emerald"];
                Need(report.columns==9&&report.rows==10&&report.active==86&&report.gems==36&&
                    report.moves==30&&report.legalSwaps>0&&report.emeraldBodies==50&&report.emeraldGoal==5,
                    "Emerald opening differs from the observed geometry");
                var rng=new System.Random(281011);var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int turn=0;turn<30&&board.Status=="Playing";turn++){
                    var checkpoint=board.Checkpoint();Need(checkpoint.version==1,"Emerald checkpoint version differs");
                    var restored=BoardModel.FromCheckpoint(level,checkpoint);restored.Validate();report.checkpointRestores++;
                    Move choice=default;double best=double.NegativeInfinity;bool found=false;
                    foreach(var action in Moves(board).OrderBy(_=>rng.Next()).Take(90)){
                        var projected=BoardModel.FromCheckpoint(level,checkpoint);
                        var result=action.Apply(projected);
                        if(!result.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                        double progress=(RemainingSegments(board)-RemainingSegments(projected))*100+
                            (board.Goals["emerald"]-projected.Goals["emerald"])*300+
                            projected.Pieces.Values.Count(p=>p.family=="power")*12+rng.NextDouble();
                        if(projected.Status=="Won")progress+=1000000;
                        if(progress>best){best=progress;choice=action;found=true;}
                    }
                    Need(found,"No accepted action at turn "+turn);
                    Need(choice.Apply(board).accepted,"Chosen action rejected");board.Validate();report.actions=turn+1;
                    Need(timer.Elapsed.TotalSeconds<90,"Candidate search exceeded bounded runtime");
                }
                report.finalStatus=board.Status;report.remainingMoves=board.Moves;report.remainingGoal=board.Goals["emerald"];
                Need(board.Status=="Won"&&report.remainingGoal==0,"Candidate did not clear within 30 moves");
                report.status="PASS_LEVEL11_EMERALD_MODEL";
            }catch(Exception ex){report.error=ex.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(path)){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");}
                Debug.Log("HOTR281 L11 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL11_EMERALD_MODEL"?0:1);
            }
        }
    }
}
#endif
