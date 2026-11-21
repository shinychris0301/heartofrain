#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level18GhostViolet326Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL18_CANDIDATE",error="";
            public int columns,rows,activeCells,moves,violets,boxes,tiles,legalSwaps;
            public int actions,movesLeft,ghostsLeft,violetsLeft,vacancies;
            public string finalStatus="",trace="";
            public bool expectedMask,goals,openingValid,filledAfterEachAction,boardVisualFits;
        }
        static void Need(bool okay,string message){if(!okay)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();var output=Environment.GetEnvironmentVariable("HOTR_REVIEW326_OUTPUT");
            try {
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required");
                var text=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level18_GhostViolet326.json");
                Need(text!=null,"Level 18 candidate missing");
                var level=JsonUtility.FromJson<LevelData>(text.text);
                var board=new BoardModel(level);
                report.columns=level.columns;report.rows=level.rows;report.activeCells=board.Active.Count;
                report.moves=board.Moves;report.violets=board.Pieces.Values.Count(p=>p.family=="violet");
                report.boxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.tiles=board.Pieces.Values.Count(p=>p.family=="gem");
                report.legalSwaps=board.LegalSwaps().Count;
                report.expectedMask=report.columns==9&&report.rows==11&&report.activeCells==75&&
                    Enumerable.Range(0,11).All(y=>Enumerable.Range(0,9).All(x=>board.Active.Contains(y*9+x)==(y>=6||x<5)));
                report.goals=board.Goals.Count==2&&board.Goals["ghost"]==35&&board.Goals["violet"]==45;
                Need(report.expectedMask&&report.moves==30&&report.violets==45&&report.boxes==20&&report.tiles==10&&report.goals,
                    "Reference opening geometry or goals differ");
                board.ValidateCampaignOpening();report.openingValid=report.legalSwaps>0;
                Need(report.openingValid,"Opening has no legal swap");
                // This constructor makes a mask from active cells. The live
                // GameplayScreen needs the same mask when this candidate is activated.
                using(var visual=new ActiveBoardVisual281(level))
                    report.boardVisualFits=visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==734;
                Need(report.boardVisualFits,"L-shaped board surface or mask does not fit");
                var random=new System.Random(326018);report.filledAfterEachAction=true;
                while(board.Status=="Playing"&&report.actions<30){
                    var state=board.Checkpoint();double best=double.NegativeInfinity;
                    int ax=0,ay=0,bx=0,by=0;bool tap=false,found=false;
                    var choices=board.LegalSwaps().Select(pair=>new[]{pair[0].x,pair[0].y,pair[1].x,pair[1].y,0})
                        .Concat(board.Pieces.Values.Where(p=>p.family=="power").Select(p=>new[]{p.x,p.y,0,0,1}));
                    foreach(var choice in choices){
                        var trial=BoardModel.FromCheckpoint(level,state);
                        var attempt=choice[4]==1?trial.Tap(choice[0],choice[1]):trial.Swap(choice[0],choice[1],choice[2],choice[3]);
                        if(!attempt.accepted||trial.Status=="Engine fault"||trial.Status=="Resolution limit")continue;
                        double score=(board.Goals["ghost"]-trial.Goals["ghost"])*95+
                            (board.Goals["violet"]-trial.Goals["violet"])*100+
                            trial.Pieces.Values.Count(p=>p.family=="power")*9+random.NextDouble();
                        if(trial.Status=="Won")score+=100000;
                        if(score>best){best=score;ax=choice[0];ay=choice[1];bx=choice[2];by=choice[3];tap=choice[4]==1;found=true;}
                    }
                    Need(found,"No accepted unaided action at step "+report.actions);
                    var actual=tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
                    Need(actual.accepted,"Selected action rejected");
                    report.filledAfterEachAction&=board.Active.Count==board.Pieces.Count;
                    report.trace+=(tap?"tap":"swap")+"("+ax+","+ay+"->"+bx+","+by+") G"+board.Goals["ghost"]+" V"+board.Goals["violet"]+"; ";
                    board.Validate();report.actions++;
                }
                report.finalStatus=board.Status;report.movesLeft=board.Moves;
                report.ghostsLeft=board.Goals["ghost"];report.violetsLeft=board.Goals["violet"];
                report.vacancies=board.Active.Count-board.Pieces.Count;
                Need(report.filledAfterEachAction&&report.vacancies==0,"Settled board left uncovered empty cells");
                Need(report.finalStatus=="Won"&&report.ghostsLeft==0&&report.violetsLeft==0,
                    "Candidate did not clear within the 30-move budget");
                report.status="PASS_LOCAL_LEVEL18_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();Debug.LogError(e);}
            finally {if(!string.IsNullOrWhiteSpace(output)){Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");}}
            if(report.status!="PASS_LOCAL_LEVEL18_CANDIDATE")throw new InvalidOperationException(report.error);
        }
    }
}
#endif
