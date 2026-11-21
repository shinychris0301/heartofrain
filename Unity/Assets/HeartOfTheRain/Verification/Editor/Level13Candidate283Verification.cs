#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level13Candidate283Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Local Level 13 candidate model and presentation; no Android, human balance or reference-rule claim.";
            public int columns,rows,active,gems,verticalBars,horizontalBars,barCells,covered,moves,legalSwaps;
            public int visualWidth,visualHeight,purpleShafts,purpleTips,greenShafts,afterReverseHit,afterReverseClear,checkpointRestores;
            public int actions,remainingMoves,remainingEmerald,remainingFloor,terminalEmpty;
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
            var report=new Report();var path=Environment.GetEnvironmentVariable("HOTR_REVIEW283_LEVEL13_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(path)&&Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L013_EmeraldFloorCandidate_R1.json");
                Need(asset,"Level 13 candidate asset missing");
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                using(var visual=new CoveredFloorVisual255(level)){
                    report.visualWidth=(int)visual.Surface.rect.width;report.visualHeight=(int)visual.Surface.rect.height;
                    Need(report.visualWidth==606&&report.visualHeight==734&&visual.Mask.rect.width==606,"Floor board art has wrong dimensions");
                }
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.active=board.Active.Count;
                report.gems=board.Pieces.Values.Count(p=>p.family=="gem");
                report.verticalBars=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor&&!p.horizontal);
                report.horizontalBars=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor&&p.horizontal&&p.reverse);
                report.barCells=board.Pieces.Values.Count(p=>p.family=="emerald");
                report.covered=board.CoveredFloor.Count;report.moves=board.Moves;report.legalSwaps=board.LegalSwaps().Count;
                Need(report.columns==9&&report.rows==11&&report.active==99&&report.gems==35&&
                    report.verticalBars==4&&report.horizontalBars==4&&report.barCells==60&&report.covered==4&&
                    report.moves==39&&board.Goals["emerald"]==8&&board.Goals["floor"]==95&&report.legalSwaps>0,
                    "Level 13 opening differs from observed geometry");
                var draws=new BoardPresentation().Sample(null,board.Snapshot(),0,0);
                report.purpleShafts=draws.Count(d=>d.key=="amethystMiddle"&&d.angle==90&&d.sy>7);
                report.purpleTips=draws.Count(d=>d.key=="amethystTop"&&d.angle==90);
                report.greenShafts=draws.Count(d=>d.key=="emeraldMiddle"&&d.angle==0&&d.sy>6);
                Need(report.purpleShafts==4&&report.purpleTips==4&&report.greenShafts==4,"Level 13 presentation orientation wrong");
                var checkpoint=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,checkpoint);
                restored.Validate();report.checkpointRestores++;
                Need(restored.Pieces.Values.Count(p=>p.family=="emerald"&&p.reverse)==32&&restored.Goals["floor"]==95,
                    "Reverse Emerald or floor state did not survive checkpoint");
                var hit=typeof(BoardModel).GetMethod("HitAdvanced",BindingFlags.NonPublic|BindingFlags.Instance);
                Need(hit!=null,"Advanced hit method missing");
                var root=restored.Pieces.Values.Single(p=>p.family=="emerald"&&p.IsAnchor&&p.horizontal&&p.y==0);
                var step=new BoardStep();Need((bool)hit.Invoke(restored,new object[]{root,step,0f,"review283"}),"Reverse bar rejected hit");
                restored.Validate();report.afterReverseHit=restored.Pieces.Values.Count(p=>p.family=="emerald"&&p.y==0);
                Need(report.afterReverseHit==7&&restored.At(0,0)==null&&restored.At(7,0)?.id==root.id,"Reverse bar did not lose its left tip");
                for(int i=0;i<7;i++)Need((bool)hit.Invoke(restored,new object[]{root,step,0f,"review283"}),"Reverse bar did not clear");
                restored.Validate();report.afterReverseClear=restored.Goals["emerald"];
                Need(report.afterReverseClear==7,"Reverse bar clear did not advance goal");
                var rng=new System.Random(283013);var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int turn=0;turn<39&&board.Status=="Playing";turn++){
                    var before=board.Checkpoint();Move choice=default;double best=double.NegativeInfinity;bool found=false;
                    foreach(var action in Moves(board).OrderBy(_=>rng.Next()).Take(100)){
                        var projected=BoardModel.FromCheckpoint(level,before);
                        var outcome=action.Apply(projected);
                        if(!outcome.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                        double progress=(Segments(board)-Segments(projected))*80+
                            (board.Goals["emerald"]-projected.Goals["emerald"])*320+
                            (board.Goals["floor"]-projected.Goals["floor"])*45+
                            projected.Pieces.Values.Count(p=>p.family=="power")*12+rng.NextDouble();
                        if(projected.Status=="Won")progress+=1000000;
                        if(progress>best){best=progress;choice=action;found=true;}
                    }
                    Need(found,"No accepted action at turn "+turn);
                    Need(choice.Apply(board).accepted,"Chosen action rejected");board.Validate();report.actions=turn+1;
                    Need(timer.Elapsed.TotalSeconds<180,"Bounded candidate search exceeded 180 seconds");
                }
                report.finalStatus=board.Status;report.remainingMoves=board.Moves;
                report.remainingEmerald=board.Goals["emerald"];report.remainingFloor=board.Goals["floor"];
                report.terminalEmpty=board.Active.Count-board.Pieces.Count;
                Need(board.Status=="Won"&&report.remainingEmerald==0&&report.remainingFloor==0&&report.terminalEmpty==0,
                    "Level 13 candidate did not clear in 39 moves");
                report.status="PASS_LEVEL13_CANDIDATE_MODEL";
            }catch(Exception ex){report.error=ex.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(path)){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");}
                Debug.Log("HOTR283 L13 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL13_CANDIDATE_MODEL"?0:1);
            }
        }
    }
}
#endif
