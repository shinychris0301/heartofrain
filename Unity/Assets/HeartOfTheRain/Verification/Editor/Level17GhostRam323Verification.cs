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
    public static class Level17GhostRam323Verification {
        public static void FindSeed(){
            var output=Environment.GetEnvironmentVariable("HOTR_REVIEW323_SEEDS");
            if(string.IsNullOrWhiteSpace(output))throw new InvalidOperationException("Seed report missing");
            var text=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level17_GhostRam323.json");
            var level=JsonUtility.FromJson<LevelData>(text.text);
            using(var writer=new StreamWriter(output,false)){
                for(uint seed=36000;seed<37000;seed++){
                    var board=new BoardModel(level,seed);var action=board.UseFreeOpeningRam();
                    if(!action.accepted)throw new InvalidOperationException("Free Ram failed at seed "+seed);
                    if(board.Goals["crate"]==20&&board.Goals["ghost"]==36&&
                       board.Active.Count==board.Pieces.Count&&board.LegalSwaps().Count>0){
                        writer.WriteLine("seed="+seed+" swaps="+board.LegalSwaps().Count+" steps="+action.steps.Count);return;
                    }
                }
                writer.WriteLine("NO_MATCH");
            }
        }
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Local Level 17 candidate model and existing art; not Android or hosted gameplay";
            public int columns,rows,activeCells,openingCrates,openingBoxes,openingVacancies,openingMoves;
            public int postRamCrates,postRamGhosts,postRamVacancies,postRamMoves,postRamSwaps;
            public int unaidedActions,unaidedMovesRemaining,unaidedCratesRemaining,unaidedGhostsRemaining;
            public string unaidedStatus="",unaidedTrace="";
            public bool activeIntegrated,stockUntouched,preActionBlocked,checkpointRestored,replayRejected,toolGhostBudgetReset,ghostArtBound,boardMaskFits;
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();var output=Environment.GetEnvironmentVariable("HOTR_REVIEW323_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report required");
                var text=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level17_GhostRam323.json");
                Need(text!=null,"Level 17 candidate missing");
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L017.json");
                report.activeIntegrated=active&&active.text==text.text;
                bool candidatePreflight=Environment.GetEnvironmentVariable("HOTR_REVIEW323_CANDIDATE_PREFLIGHT")=="1";
                Need(report.activeIntegrated||candidatePreflight,"Tested Level 17 is not the active campaign asset");
                var level=JsonUtility.FromJson<LevelData>(text.text);var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.activeCells=board.Active.Count;
                report.openingCrates=board.Pieces.Values.Count(p=>p.family=="crate");
                report.openingBoxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.openingVacancies=board.Active.Count-board.Pieces.Count;report.openingMoves=board.Moves;
                Need(report.columns==9&&report.rows==10&&report.activeCells==90&&report.openingCrates==29&&
                    report.openingBoxes==25&&report.openingVacancies==18&&report.openingMoves==30&&
                    board.Goals["crate"]==29&&board.Goals["ghost"]==36&&board.OpeningRamPending,"Reference opening counts differ");
                var stock=new BoosterInventory();int before=stock.ram;
                report.preActionBlocked=!board.Swap(0,9,1,9).accepted&&!board.UseBooster(BoosterKind.Ram,4,7,stock).accepted;
                Need(report.preActionBlocked&&stock.ram==before,"The free row can be bypassed or charged to stock");
                var opening=board.Checkpoint();Need(opening.version==4&&!opening.openingRamUsed,"Opening checkpoint lacks one-shot state");
                var action=board.UseFreeOpeningRam();Need(action.accepted,"Free opening Ram rejected: "+action.reason);
                report.postRamMoves=board.Moves;report.postRamCrates=board.Goals["crate"];
                report.postRamGhosts=board.Goals["ghost"];
                report.postRamVacancies=board.Active.Count-board.Pieces.Count;
                report.postRamSwaps=board.LegalSwaps().Count;
                report.stockUntouched=stock.ram==before;
                Need(!board.OpeningRamPending&&report.stockUntouched&&report.postRamMoves==30&&
                    report.postRamCrates==20&&report.postRamGhosts==36&&report.postRamVacancies==0&&
                    report.postRamSwaps>0,"Free Ram did not open a filled, playable board at zero cost");
                var saved=board.Checkpoint();
                var restored=BoardModel.FromCheckpoint(level,saved);
                report.checkpointRestored=!restored.OpeningRamPending&&restored.Moves==board.Moves&&
                    restored.Goals["crate"]==board.Goals["crate"]&&restored.Goals["ghost"]==board.Goals["ghost"];
                report.replayRejected=!restored.UseFreeOpeningRam().accepted;
                Need(report.checkpointRestored&&report.replayRejected,"Restart allowed a second free Ram");
                var corrupted=BoardModel.FromCheckpoint(level,opening);corrupted.Validate();
                // A previous tool may have exhausted the per-command spirit cap.
                // The next accepted tool must get a fresh cap.
                var budget=typeof(BoardModel).GetField("ghostsReleasedThisTurn",BindingFlags.Instance|BindingFlags.NonPublic);
                Need(budget!=null,"Spirit command budget missing");budget.SetValue(restored,6);
                var box=restored.Pieces.Values.First(p=>p.family=="ghostbox");
                var hammer=new BoosterInventory{hammer=1,axe=0,ram=0,atlas=0};int ghosts=restored.Goals["ghost"];
                var hit=restored.UseBooster(BoosterKind.Hammer,box.x,box.y,hammer);
                report.toolGhostBudgetReset=hit.accepted&&restored.Goals["ghost"]<ghosts&&hammer.hammer==0;
                Need(report.toolGhostBudgetReset,"The next tool inherited the previous command's spirit cap");
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                report.ghostArtBound=assets&&assets.bodies.Any(b=>b.key=="ghostbox_1"&&b.resource=="HOTR_Level16/GhostBox")&&
                    Resources.Load<Texture2D>("HOTR_Level16/GhostBox");
                Need(report.ghostArtBound,"Spirit Box art binding missing");
                using(var visual=new ActiveBoardVisual281(level))
                    report.boardMaskFits=visual.Surface.texture.width==606&&visual.Surface.texture.height==670&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==670;
                Need(report.boardMaskFits,"Full 9x10 board does not have a matching mask");

                var play=new BoardModel(level);Need(play.UseFreeOpeningRam().accepted,"Unaided opening Ram rejected");
                var random=new System.Random(323017);
                while(play.Status=="Playing"&&report.unaidedActions<30){
                    var stepCheckpoint=play.Checkpoint();double best=double.NegativeInfinity;
                    int ax=0,ay=0,bx=0,by=0;bool tap=false,found=false;
                    var choices=play.LegalSwaps().Select(pair=>new[]{pair[0].x,pair[0].y,pair[1].x,pair[1].y,0})
                        .Concat(play.Pieces.Values.Where(p=>p.family=="power").Select(p=>new[]{p.x,p.y,0,0,1}));
                    foreach(var choice in choices){
                        var trial=BoardModel.FromCheckpoint(level,stepCheckpoint);
                        var attempted=choice[4]==1?trial.Tap(choice[0],choice[1]):trial.Swap(choice[0],choice[1],choice[2],choice[3]);
                        if(!attempted.accepted||trial.Status=="Engine fault"||trial.Status=="Resolution limit")continue;
                        double score=(play.Goals["crate"]-trial.Goals["crate"])*105+
                            (play.Goals["ghost"]-trial.Goals["ghost"])*95+
                            trial.Pieces.Values.Count(p=>p.family=="power")*9+random.NextDouble();
                        if(trial.Status=="Won")score+=100000;
                        if(score>best){best=score;ax=choice[0];ay=choice[1];bx=choice[2];by=choice[3];tap=choice[4]==1;found=true;}
                    }
                    Need(found,"No accepted unaided action at move "+report.unaidedActions);
                    var move=tap?play.Tap(ax,ay):play.Swap(ax,ay,bx,by);
                    Need(move.accepted,"Selected unaided action was rejected");
                    Need(play.Active.Count==play.Pieces.Count,"Refill left empty cells after action "+report.unaidedActions);
                    report.unaidedTrace+=(tap?"tap":"swap")+"("+ax+","+ay+"->"+bx+","+by+") C"+
                        play.Goals["crate"]+" G"+play.Goals["ghost"]+"; ";
                    play.Validate();report.unaidedActions++;
                }
                report.unaidedStatus=play.Status;report.unaidedMovesRemaining=play.Moves;
                report.unaidedCratesRemaining=play.Goals["crate"];report.unaidedGhostsRemaining=play.Goals["ghost"];
                Need(play.Status=="Won"&&report.unaidedCratesRemaining==0&&report.unaidedGhostsRemaining==0,
                    "Unaided candidate did not clear within 30 moves");
                report.status="PASS_LOCAL_LEVEL17_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();Debug.LogError(e);}
            finally{if(!string.IsNullOrWhiteSpace(output)){Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));}}
            if(report.status!="PASS_LOCAL_LEVEL17_CANDIDATE")throw new InvalidOperationException(report.error);
        }
    }
}
#endif
