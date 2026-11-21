#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level20Safe329Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL20_LOCAL_INTEGRATED",error="";
            public int checks,openingSwaps,openingPieces,openedPieces,coins,boxes,playedActions,playedMovesLeft;
            public int playedGhostsLeft,playedCoinsLeft,playedVioletsLeft,playedFloorLeft,playedVacancies;
            public string playedStatus="",playTrace="";
            public bool redToYellow,yellowToGreen,greenToOpen,checkpointRestored,playedSafeOpened;
        }
        static void Need(bool okay,string message,Report report){report.checks++;if(!okay)throw new InvalidOperationException(message);}
        static void Reject(Action action,string message,Report report){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}catch(InvalidOperationException){rejected=true;}Need(rejected,message,report);}
        public static void Run(){
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW329_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level20_ThreePhaseSafe329.json");
                Need(asset!=null,"Level 20 candidate missing",report);
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L020.json");
                Need(active!=null&&active.text==asset.text,"Active Level 20 differs from verified phone candidate",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                var board=new BoardModel(level);report.openingPieces=board.Pieces.Count;report.openingSwaps=board.LegalSwaps().Count;
                Need(level.columns==9&&level.rows==11&&level.activeCells.Length==99&&level.movesProposal==31&&report.openingPieces==99&&report.openingSwaps>0,"Opening board or move budget differs",report);
                Need(level.obstacles.Count(o=>o.family=="violet")==30&&board.Pieces.Values.Count(p=>p.family=="safe")==54&&level.safeRevealGhostCells.Length==19,"Violet, Safe, or deferred Spirit Box count differs",report);
                Need(board.Goals.Count==4&&board.Goals["ghost"]==32&&board.Goals["coin"]==35&&board.Goals["violet"]==30&&board.Goals["floor"]==80,"Reference goals differ",report);
                var openingDraws=new BoardPresentation{columns=9,rows=11}.Sample(null,board.Snapshot(),0,0);
                Need(openingDraws.Any(d=>d.key=="vaultWideLocked"&&Math.Abs(d.x-4)<.001f&&Math.Abs(d.y-2.5f)<.001f&&Math.Abs(d.sx-1.2857f)<.001f&&Math.Abs(d.sy-1.2857f)<.001f),"Nine-column cover is not centered on six rows",report);
                var collect=typeof(BoardModel).GetMethod("CollectSafeColor",BindingFlags.Instance|BindingFlags.NonPublic);
                Need(collect!=null,"Safe collection method missing",report);
                for(int phase=0;phase<3;phase++){
                    int color=phase==0?2:phase==1?4:1;
                    for(int hit=0;hit<10;hit++){
                        collect.Invoke(board,new object[]{color,new BoardStep(),0f});
                        board.Validate();
                    }
                    var safe=board.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
                    if(phase==0){report.redToYellow=safe!=null&&safe.color==4&&safe.hp==10;Need(report.redToYellow,"Red did not change to yellow",report);}
                    if(phase==1){report.yellowToGreen=safe!=null&&safe.color==1&&safe.hp==10;Need(report.yellowToGreen,"Yellow did not change to green",report);}
                    if(phase==1){
                        var checkpoint=board.Checkpoint();
                        var restored=BoardModel.FromCheckpoint(level,checkpoint);
                        report.checkpointRestored=restored.Pieces.Values.Count(p=>p.family=="safe")==54&&restored.Pieces.Values.First(p=>p.family=="safe"&&p.IsAnchor).color==1;
                        Need(report.checkpointRestored,"Green phase checkpoint did not restore",report);
                    }
                    if(phase==2){report.greenToOpen=safe==null;Need(report.greenToOpen,"Green phase did not open Safe",report);}
                }
                report.openedPieces=board.Pieces.Count;
                report.coins=board.Pieces.Values.Count(p=>p.family=="coin");
                report.boxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                Need(report.openedPieces==99&&report.coins==35&&report.boxes==19&&board.Goals["ghost"]==32&&board.Goals["coin"]==35,"Safe payload or goal bookkeeping differs",report);
                var opened=BoardModel.FromCheckpoint(level,board.Checkpoint());
                Need(opened.Pieces.Count==99&&opened.Pieces.Values.Count(p=>p.family=="ghostbox")==19,"Opened Safe checkpoint did not restore",report);
                var bad=JsonUtility.FromJson<LevelData>(asset.text);bad.safeRevealGhostCells[18]=bad.safeRevealGhostCells[0];
                Reject(()=>new BoardModel(bad),"Duplicate deferred cell was accepted",report);
                bad=JsonUtility.FromJson<LevelData>(asset.text);bad.obstacles.First(o=>o.family=="safe").hp=20;
                Reject(()=>new BoardModel(bad),"Wrong three-phase Safe starting quota was accepted",report);
                // Exercise the real command path separately from the phase probe.
                var played=new BoardModel(level);var random=new System.Random(329020);
                while(played.Status=="Playing"&&report.playedActions<31){
                    var checkpoint=played.Checkpoint();double best=double.NegativeInfinity;
                    int ax=0,ay=0,bx=0,by=0;bool tap=false,found=false;
                    var choices=played.LegalSwaps().Select(pair=>new[]{pair[0].x,pair[0].y,pair[1].x,pair[1].y,0})
                        .Concat(played.Pieces.Values.Where(p=>p.family=="power").Select(p=>new[]{p.x,p.y,0,0,1}));
                    foreach(var choice in choices.OrderBy(_=>random.Next()).Take(70)){
                        var trial=BoardModel.FromCheckpoint(level,checkpoint);
                        var attempt=choice[4]==1?trial.Tap(choice[0],choice[1]):trial.Swap(choice[0],choice[1],choice[2],choice[3]);
                        if(!attempt.accepted||trial.Status=="Engine fault"||trial.Status=="Resolution limit"||trial.Status=="No legal moves")continue;
                        var oldSafe=played.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
                        var newSafe=trial.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
                        int oldProgress=oldSafe==null?30:oldSafe.color==2?10-oldSafe.hp:oldSafe.color==4?20-oldSafe.hp:30-oldSafe.hp;
                        int newProgress=newSafe==null?30:newSafe.color==2?10-newSafe.hp:newSafe.color==4?20-newSafe.hp:30-newSafe.hp;
                        double score=(newProgress-oldProgress)*130+
                            (played.Goals["violet"]-trial.Goals["violet"])*90+
                            (played.Goals["ghost"]-trial.Goals["ghost"])*100+
                            (played.Goals["coin"]-trial.Goals["coin"])*100+
                            (played.Goals["floor"]-trial.Goals["floor"])*10+
                            trial.Pieces.Values.Count(p=>p.family=="power")*7+random.NextDouble();
                        if(trial.Status=="Won")score+=100000;
                        if(score>best){best=score;ax=choice[0];ay=choice[1];bx=choice[2];by=choice[3];tap=choice[4]==1;found=true;}
                    }
                    Need(found,"No accepted gameplay action at turn "+report.playedActions,report);
                    var actual=tap?played.Tap(ax,ay):played.Swap(ax,ay,bx,by);
                    Need(actual.accepted,"Chosen gameplay action rejected",report);
                    report.playTrace+=(tap?"tap "+ax+"/"+ay:"swap "+ax+"/"+ay+" to "+bx+"/"+by)+";";
                    report.playedActions++;played.Validate();
                    report.playedVacancies=played.Active.Count-played.Pieces.Count;
                    report.playedStatus=played.Status;
                    Need(report.playedVacancies==0,"A settled gameplay action left "+report.playedVacancies+" vacancies after "+report.playTrace,report);
                    BoardModel.FromCheckpoint(level,played.Checkpoint()).Validate();
                    if(!played.Pieces.Values.Any(p=>p.family=="safe"))report.playedSafeOpened=true;
                }
                report.playedStatus=played.Status;report.playedMovesLeft=played.Moves;
                report.playedGhostsLeft=played.Goals["ghost"];report.playedCoinsLeft=played.Goals["coin"];
                report.playedVioletsLeft=played.Goals["violet"];report.playedFloorLeft=played.Goals["floor"];
                report.playedVacancies=played.Active.Count-played.Pieces.Count;
                Need(report.playedSafeOpened&&report.playedVacancies==0&&report.playedStatus!="Engine fault"&&report.playedStatus!="Resolution limit","Real gameplay did not open a stable Safe",report);
                report.status="PASS_LEVEL20_LOCAL_INTEGRATED";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review329\\MissingOutput.json");Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL20_LOCAL_INTEGRATED"?0:1);
        }
    }
}
#endif
