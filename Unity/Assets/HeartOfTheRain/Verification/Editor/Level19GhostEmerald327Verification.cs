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
    public static class Level19GhostEmerald327Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL19_CANDIDATE",error="",finalStatus="",trace="";
            public int columns,rows,activeCells,moves,boxes,pillars,tiles,legalSwaps;
            public int actions,movesLeft,ghostsLeft,emeraldsLeft,vacancies;
            public bool openingValid,filledAfterEachAction,slateOpening,greenAfterFirstHit;
        }
        static void Need(bool okay,string message){if(!okay)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW327_OUTPUT");
            try {
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level19_GhostEmerald327.json");
                Need(asset!=null,"Review-only Level 19 candidate missing");
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);
                report.columns=level.columns;report.rows=level.rows;report.activeCells=board.Active.Count;report.moves=board.Moves;
                report.boxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.pillars=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor);
                report.tiles=level.initialTiles.Length;report.legalSwaps=board.LegalSwaps().Count;
                Need(report.columns==9&&report.rows==11&&report.activeCells==95&&report.moves==29&&
                    report.boxes==33&&report.pillars==5&&report.tiles==27&&
                    Enumerable.Range(0,11).All(y=>Enumerable.Range(0,9).All(x=>board.Active.Contains(y*9+x)!=(y==0&&x%2==1)))&&
                    board.Goals.Count==2&&board.Goals["ghost"]==30&&board.Goals["emerald"]==5,
                    "Reference opening mask, actors or goals differ");
                board.ValidateCampaignOpening();report.openingValid=report.legalSwaps>0;
                Need(report.openingValid,"No legal opening swap");
                using(var visual=new ActiveBoardVisual281(level))
                    Need(visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==734,
                        "Level 19 active-cell board surface or mask has wrong dimensions");
                var openingDraws=new BoardPresentation().Sample(null,board.Snapshot(),0,0);
                report.slateOpening=openingDraws.Count(d=>d.key=="amethystMiddle"&&d.sy>5&&d.red<.8f)==5;
                Need(report.slateOpening,"Sealed pillars must render in subdued slate");
                var phaseProbe=BoardModel.FromCheckpoint(level,board.Checkpoint());
                var firstPillar=phaseProbe.Pieces.Values.Single(p=>p.family=="emerald"&&p.IsAnchor&&p.x==0);
                var hitMethod=typeof(BoardModel).GetMethod("HitAdvanced",BindingFlags.NonPublic|BindingFlags.Instance);
                Need(hitMethod!=null&&(bool)hitMethod.Invoke(phaseProbe,new object[]{firstPillar,new BoardStep(),0f,"review327"}),
                    "First pillar hit rejected");
                var afterDraws=new BoardPresentation().Sample(null,phaseProbe.Snapshot(),0,0);
                report.greenAfterFirstHit=afterDraws.Any(d=>d.key=="emeraldMiddle"&&d.x==0&&d.sy>4);
                Need(report.greenAfterFirstHit,"First hit must reveal the emerald shaft");
                var overlapping=JsonUtility.FromJson<LevelData>(asset.text);
                overlapping.obstacles[0].x=0;overlapping.obstacles[0].y=6;
                bool rejectedOverlap=false;
                try {new BoardModel(overlapping);}catch(ArgumentException){rejectedOverlap=true;}
                catch(InvalidOperationException){rejectedOverlap=true;}
                Need(rejectedOverlap,"A Spirit Box inside an Emerald pillar must remain invalid");
                var random=new System.Random(327019);report.filledAfterEachAction=true;
                while(board.Status=="Playing"&&report.actions<29){
                    var state=board.Checkpoint();double best=double.NegativeInfinity;
                    int ax=0,ay=0,bx=0,by=0;bool tap=false,found=false;
                    var choices=board.LegalSwaps().Select(pair=>new[]{pair[0].x,pair[0].y,pair[1].x,pair[1].y,0})
                        .Concat(board.Pieces.Values.Where(p=>p.family=="power").Select(p=>new[]{p.x,p.y,0,0,1}));
                    foreach(var choice in choices){
                        var trial=BoardModel.FromCheckpoint(level,state);
                        var action=choice[4]==1?trial.Tap(choice[0],choice[1]):trial.Swap(choice[0],choice[1],choice[2],choice[3]);
                        if(!action.accepted||trial.Status=="Engine fault"||trial.Status=="Resolution limit")continue;
                        double score=(board.Goals["ghost"]-trial.Goals["ghost"])*95+
                            (board.Goals["emerald"]-trial.Goals["emerald"])*115+
                            trial.Pieces.Values.Count(p=>p.family=="power")*9+random.NextDouble();
                        if(trial.Status=="Won")score+=100000;
                        if(score>best){best=score;ax=choice[0];ay=choice[1];bx=choice[2];by=choice[3];tap=choice[4]==1;found=true;}
                    }
                    Need(found,"No accepted unaided action at step "+report.actions);
                    var actual=tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
                    Need(actual.accepted,"Selected action was rejected");
                    report.trace+=(tap?"tap "+ax+"/"+ay:"swap "+ax+"/"+ay+" to "+bx+"/"+by)+";";
                    board.Validate();report.actions++;
                    report.filledAfterEachAction&=board.Active.Count==board.Pieces.Count;
                }
                report.finalStatus=board.Status;report.movesLeft=board.Moves;
                report.ghostsLeft=board.Goals["ghost"];report.emeraldsLeft=board.Goals["emerald"];
                report.vacancies=board.Active.Count-board.Pieces.Count;
                Need(report.filledAfterEachAction&&report.vacancies==0,"Settled board has empty active cells");
                Need(report.finalStatus=="Won"&&report.ghostsLeft==0&&report.emeraldsLeft==0,
                    "Candidate did not clear without items within 29 moves");
                report.status="PASS_LEVEL19_REVIEW_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();Debug.LogError(e);}
            finally {if(!string.IsNullOrWhiteSpace(output)){Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");}}
            if(report.status!="PASS_LEVEL19_REVIEW_CANDIDATE")throw new InvalidOperationException(report.error);
        }
    }
}
#endif
