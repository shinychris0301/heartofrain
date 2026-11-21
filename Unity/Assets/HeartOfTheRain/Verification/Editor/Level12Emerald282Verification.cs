#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;

namespace HeartOfTheRain.Verification {
    public static class Level12Emerald282Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Local Level 12 opening and horizontal Emerald model only; tutorial, human balance and exact reference rule remain unverified.";
            public int columns,rows,active,gems,crates,bars,barCells,moves,legalSwaps;
            public int visualWidth,visualHeight,afterOneHitCells,afterClearGoal,checkpointRestores,actions,remainingMoves,remainingEmerald,remainingCrates;
            public int horizontalShafts,horizontalTips,leftSockets;
            public string finalStatus="";
        }
        struct Move {public bool tap;public int ax,ay,bx,by;
            public TurnResult Apply(BoardModel board)=>tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
        }
        static Move[] Moves(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="power")
            .OrderBy(p=>p.id).Select(p=>new Move{tap=true,ax=p.x,ay=p.y})
            .Concat(board.LegalSwaps().Select(pair=>new Move{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y})).ToArray();
        static int Segments(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).Sum(p=>p.hp);
        static void Need(bool good,string message){if(!good)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();string path=Environment.GetEnvironmentVariable("HOTR_REVIEW282_LEVEL12_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(path)&&Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(bank&&bank.levels!=null&&bank.levels.Length==50&&bank.levels[11],"Active Level 12 binding missing");
                var level=JsonUtility.FromJson<LevelData>(bank.levels[11].text);
                using(var visual=new ActiveBoardVisual281(level)){
                    report.visualWidth=(int)visual.Surface.rect.width;report.visualHeight=(int)visual.Surface.rect.height;
                    Need(report.visualWidth==606&&report.visualHeight==670&&visual.Mask.rect.width==606&&visual.Mask.rect.height==670,"Emerald bar board art has wrong dimensions");
                }
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.active=board.Active.Count;
                report.gems=board.Pieces.Values.Count(p=>p.family=="gem");report.crates=board.Pieces.Values.Count(p=>p.family=="crate");
                report.bars=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor&&p.horizontal);
                report.barCells=board.Pieces.Values.Count(p=>p.family=="emerald");
                report.moves=board.Moves;report.legalSwaps=board.LegalSwaps().Count;
                Need(report.columns==9&&report.rows==10&&report.active==82&&report.gems==28&&report.crates==26&&
                    report.bars==4&&report.barCells==28&&report.moves==30&&report.legalSwaps>0&&
                    board.Goals["emerald"]==4&&board.Goals["crate"]==26,"Level 12 differs from the observed opening");
                var draws=new BoardPresentation().Sample(null,board.Snapshot(),0,0);
                report.horizontalShafts=draws.Count(d=>d.key=="emeraldMiddle"&&Mathf.Abs(d.angle)==90&&d.sy>5);
                report.horizontalTips=draws.Count(d=>d.key=="emeraldTop"&&Mathf.Abs(d.angle)==90);
                report.leftSockets=draws.Count(d=>d.key=="emeraldSocket");
                Need(report.horizontalShafts==4&&report.horizontalTips==4&&report.leftSockets==4,
                    "Level 12 presentation did not preserve horizontal Emerald orientation");
                var checkpoint=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,checkpoint);
                restored.Validate();report.checkpointRestores++;
                Need(restored.Pieces.Values.Count(p=>p.family=="emerald"&&p.horizontal)==28,"Horizontal ownership did not survive checkpoint");
                var hit=typeof(BoardModel).GetMethod("HitAdvanced",BindingFlags.NonPublic|BindingFlags.Instance);
                Need(hit!=null,"Advanced obstacle hit method unavailable");
                var root=restored.Pieces.Values.Single(p=>p.family=="emerald"&&p.IsAnchor&&p.y==0);
                var step=new BoardStep();
                Need((bool)hit.Invoke(restored,new object[]{root,step,0f,"review282"}),"Horizontal Emerald rejected a hit");
                restored.Validate();report.afterOneHitCells=restored.Pieces.Values.Count(p=>p.family=="emerald"&&p.y==0);
                Need(report.afterOneHitCells==6&&restored.Pieces.Values.Any(p=>p.family=="emerald"&&p.x==1&&p.y==0)&&
                    !restored.Pieces.Values.Any(p=>p.family=="emerald"&&p.x==7&&p.y==0)&&restored.Goals["emerald"]==4,
                    "Horizontal bar did not retract from its right tip");
                for(int i=0;i<6;i++)Need((bool)hit.Invoke(restored,new object[]{root,step,0f,"review282"}),"Horizontal bar failed to clear");
                restored.Validate();report.afterClearGoal=restored.Goals["emerald"];
                Need(report.afterClearGoal==3&&!restored.Pieces.Values.Any(p=>p.family=="emerald"&&p.y==0),"Bar clear did not advance its objective");
                var rng=new System.Random(282012);var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int turn=0;turn<30&&board.Status=="Playing";turn++){
                    var before=board.Checkpoint();Move choice=default;double best=double.NegativeInfinity;bool found=false;
                    foreach(var action in Moves(board).OrderBy(_=>rng.Next()).Take(90)){
                        var projected=BoardModel.FromCheckpoint(level,before);
                        var result=action.Apply(projected);
                        if(!result.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                        double progress=(board.Goals["crate"]-projected.Goals["crate"])*100+
                            (Segments(board)-Segments(projected))*75+
                            (board.Goals["emerald"]-projected.Goals["emerald"])*350+
                            projected.Pieces.Values.Count(p=>p.family=="power")*12+rng.NextDouble();
                        if(projected.Status=="Won")progress+=1000000;
                        if(progress>best){best=progress;choice=action;found=true;}
                    }
                    Need(found,"No accepted action at turn "+turn);
                    Need(choice.Apply(board).accepted,"Chosen action rejected");board.Validate();report.actions=turn+1;
                    Need(timer.Elapsed.TotalSeconds<120,"Candidate search exceeded bounded runtime");
                }
                report.finalStatus=board.Status;report.remainingMoves=board.Moves;
                report.remainingEmerald=board.Goals["emerald"];report.remainingCrates=board.Goals["crate"];
                Need(board.Status=="Won"&&report.remainingEmerald==0&&report.remainingCrates==0,"Candidate did not clear within 30 moves");
                report.status="PASS_LEVEL12_EMERALD_MODEL";
            }catch(Exception ex){report.error=ex.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(path)){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");}
                Debug.Log("HOTR282 L12 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL12_EMERALD_MODEL"?0:1);
            }
        }
    }
}
#endif
