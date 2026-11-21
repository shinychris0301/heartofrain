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
    public static class Level14Candidate292Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Active Level 14 model/presentation; no physical device, human balance or source-game rule parity.";
            public int columns,rows,active,gems,violets,rods,rodCells,moves,legalSwaps;
            public int shaftDraws,tipDraws,checkpointRestores,shortenedRodCells,actions,remainingMoves,remainingRods,remainingViolets,terminalEmpty;
            public int surfaceWidth,surfaceHeight,maskWidth,maskHeight;
            public string finalStatus="";
        }
        struct Move {
            public bool tap;public int ax,ay,bx,by;
            public TurnResult Apply(BoardModel board)=>tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
        }
        static Move[] Moves(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="power")
            .OrderBy(p=>p.id).Select(p=>new Move{tap=true,ax=p.x,ay=p.y})
            .Concat(board.LegalSwaps().Select(pair=>new Move{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y})).ToArray();
        static int Segments(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).Sum(p=>p.hp);
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();string path=Environment.GetEnvironmentVariable("HOTR_REVIEW292_LEVEL14_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(path)&&Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required");
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L014_VioletCandidate_R1.json");
                Need(source,"Candidate JSON is missing");var level=JsonUtility.FromJson<LevelData>(source.text);
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L014.json");
                Need(active&&active.text==source.text,"Active Level 14 differs from verified candidate");
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.active=board.Active.Count;report.moves=board.Moves;
                report.gems=board.Pieces.Values.Count(p=>p.family=="gem");report.violets=board.Pieces.Values.Count(p=>p.family=="violet");
                report.rods=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor);
                report.rodCells=board.Pieces.Values.Count(p=>p.family=="emerald");report.legalSwaps=board.LegalSwaps().Count;
                Need(report.columns==9&&report.rows==11&&report.active==99&&report.moves==27&&report.gems==11&&
                     report.violets==66&&report.rods==2&&report.rodCells==22&&report.legalSwaps>0&&
                     board.Goals["violet"]==66&&board.Goals["emerald"]==2,"Candidate opening differs from observed geometry");
                var draws=new BoardPresentation().Sample(null,board.Snapshot(),0,0);
                report.shaftDraws=draws.Count(d=>d.key=="amethystMiddle"&&d.angle==0&&d.sy>10);
                report.tipDraws=draws.Count(d=>d.key=="amethystTop"&&d.angle==0);
                Need(report.shaftDraws==2&&report.tipDraws==2,"Vertical rod art does not match candidate color");
                using(var visual=new ActiveBoardVisual281(level)){
                    report.surfaceWidth=visual.Surface.texture.width;report.surfaceHeight=visual.Surface.texture.height;
                    report.maskWidth=visual.Mask.texture.width;report.maskHeight=visual.Mask.texture.height;
                    Need(report.surfaceWidth==606&&report.surfaceHeight==734&&
                         report.maskWidth==606&&report.maskHeight==734,"Full board surface or mask has incorrect dimensions");
                }
                var restored=BoardModel.FromCheckpoint(level,board.Checkpoint());restored.Validate();report.checkpointRestores=1;
                Need(restored.Goals["violet"]==66&&restored.Pieces.Values.Count(p=>p.family=="emerald")==22,
                     "Checkpoint lost obstacle state");
                var hit=typeof(BoardModel).GetMethod("HitAdvanced",BindingFlags.NonPublic|BindingFlags.Instance);
                Need(hit!=null,"Advanced hit method missing");
                var root=restored.Pieces.Values.Single(p=>p.family=="emerald"&&p.IsAnchor&&p.x==4);
                var step=new BoardStep();Need((bool)hit.Invoke(restored,new object[]{root,step,0f,"review292"}),"Rod rejected a hit");
                restored.Validate();report.shortenedRodCells=restored.Pieces.Values.Count(p=>p.family=="emerald"&&p.x==4);
                Need(report.shortenedRodCells==10&&restored.At(4,10)==null&&restored.Goals["emerald"]==2,
                     "Eleven-cell rod did not retract one cell");
                var random=new System.Random(292014);var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int turn=0;turn<27&&board.Status=="Playing";turn++){
                    var before=board.Checkpoint();Move selected=default;double best=double.NegativeInfinity;bool found=false;
                    foreach(var action in Moves(board).OrderBy(_=>random.Next()).Take(120)){
                        var projected=BoardModel.FromCheckpoint(level,before);var outcome=action.Apply(projected);
                        if(!outcome.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                        double value=(board.Goals["violet"]-projected.Goals["violet"])*100+
                            (Segments(board)-Segments(projected))*50+
                            (board.Goals["emerald"]-projected.Goals["emerald"])*500+
                            projected.Pieces.Values.Count(p=>p.family=="power")*10+random.NextDouble();
                        if(projected.Status=="Won")value+=1000000;
                        if(value>best){best=value;selected=action;found=true;}
                    }
                    Need(found,"No accepted action at turn "+turn);
                    Need(selected.Apply(board).accepted,"Selected move was rejected");board.Validate();report.actions=turn+1;
                    Need(timer.Elapsed.TotalSeconds<180,"Bounded candidate search exceeded 180 seconds");
                }
                report.finalStatus=board.Status;report.remainingMoves=board.Moves;
                report.remainingRods=board.Goals["emerald"];report.remainingViolets=board.Goals["violet"];
                report.terminalEmpty=board.Active.Count-board.Pieces.Count;
                Need(board.Status=="Won"&&report.remainingRods==0&&report.remainingViolets==0&&report.terminalEmpty==0,
                     "Candidate did not clear within 27 moves");
                report.status="PASS_LEVEL14_CANDIDATE_MODEL";
            }catch(Exception error){report.error=error.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(path)){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");}
                Debug.Log("HOTR292 L14 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL14_CANDIDATE_MODEL"?0:1);
            }
        }
    }
}
#endif
