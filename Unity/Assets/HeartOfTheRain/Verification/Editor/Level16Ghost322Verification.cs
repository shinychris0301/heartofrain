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
    public static class Level16Ghost322Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Local Level 16 integrated model/art; Android release and hosted catalog unchanged";
            public int columns,rows,activeCells,boxes,moves,ghostGoal,legalSwaps,swapGhosts,collections,boxesRemoved;
            public int unaidedActions,unaidedGhostsRemaining,unaidedMovesRemaining;public string unaidedStatus="",unaidedTrace="";
            public bool activeIntegrated,artBound,checkpointPassed,counterPresentationPassed,invalidQuotaRejected,boardSurfaceMatches,openingBodiesRendered;
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();var output=Environment.GetEnvironmentVariable("HOTR_REVIEW322_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required");
                const string asset="Assets/HeartOfTheRain/Verification/Candidates/Level16_Ghost322.json";
                var json=AssetDatabase.LoadAssetAtPath<TextAsset>(asset);Need(json!=null,"Level 16 candidate missing");
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L016.json");
                report.activeIntegrated=active&&active.text==json.text;Need(report.activeIntegrated,"Tested Level 16 is not the active campaign asset");
                var level=JsonUtility.FromJson<LevelData>(json.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.activeCells=board.Active.Count;
                report.moves=board.Moves;report.boxes=board.Pieces.Values.Count(p=>p.family=="ghostbox");
                report.ghostGoal=board.Goals["ghost"];report.legalSwaps=board.LegalSwaps().Count;
                Need(report.columns==9&&report.rows==9&&report.activeCells==79&&report.boxes==23&&
                    report.moves==25&&report.ghostGoal==55&&report.legalSwaps>=6,"Reviewed opening differs");
                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var texture=Resources.Load<Texture2D>("HOTR_Level16/GhostBox");
                report.artBound=bank!=null&&bank.bodies.Any(b=>b.key=="ghostbox_1"&&b.resource=="HOTR_Level16/GhostBox")&&texture!=null;
                Need(report.artBound,"Original Ghost Box art is not bound");
                using(var visual=new ActiveBoardVisual281(level))
                    report.boardSurfaceMatches=visual.Surface.texture.width==606&&visual.Surface.texture.height==606&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==606;
                Need(report.boardSurfaceMatches,"The candidate surface and mask do not fit 9x9 active cells");
                var openingDraw=new BoardPresentation{columns=9,rows=9}.Sample(null,board.Snapshot(),0,0);
                report.openingBodiesRendered=openingDraw.Count(d=>d.key=="ghostbox_1")==23;
                Need(report.openingBodiesRendered,"The renderer did not place every box body");
                var invalid=JsonUtility.FromJson<LevelData>(json.text);invalid.goals[0].count=0;
                try{new BoardModel(invalid);}catch(InvalidOperationException){report.invalidQuotaRejected=true;}
                Need(report.invalidQuotaRejected,"Zero quota with retained boxes was accepted");

                // A real player command must reach an emitter via the normal matcher.
                var opening=board.Checkpoint();
                foreach(var pair in board.LegalSwaps()){
                    var trial=BoardModel.FromCheckpoint(level,opening);
                    var result=trial.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                    if(result.accepted&&trial.Goals["ghost"]<55){
                        report.swapGhosts=55-trial.Goals["ghost"];
                        Need(result.steps.SelectMany(s=>s.collections).Any(c=>c.family=="ghost"),"Ghost contact lacks a collection flight");
                        trial.Validate();break;
                    }
                }
                Need(report.swapGhosts>0,"No ordinary opening swap can release a ghost");

                // Isolate the shared-quota rule: a box persists through 54
                // releases, then all 23 boxes disappear on the final release.
                var hit=typeof(BoardModel).GetMethod("HitAdvanced",BindingFlags.NonPublic|BindingFlags.Instance);
                var budget=typeof(BoardModel).GetField("ghostsReleasedThisTurn",BindingFlags.NonPublic|BindingFlags.Instance);
                Need(hit!=null&&budget!=null,"Ghost hit method or per-command budget missing");
                var step=new BoardStep{before=board.Snapshot()};
                for(int i=0;i<55;i++){
                    if(i%6==0)budget.SetValue(board,0); // isolate each accepted command
                    var box=board.Pieces.Values.Where(p=>p.family=="ghostbox").OrderBy(p=>p.id).ElementAt(i%23);
                    Need((bool)hit.Invoke(board,new object[]{box,step,i*.001f,"review322"}),"Ghost hit not handled");
                    if(i==26){var restored=BoardModel.FromCheckpoint(level,board.Checkpoint());restored.Validate();
                        report.checkpointPassed=restored.Goals["ghost"]==28&&restored.Pieces.Values.Count(p=>p.family=="ghostbox")==23;}
                    if(i<54)Need(board.Pieces.Values.Count(p=>p.family=="ghostbox")==23,"Box disappeared before quota completed");
                    board.Validate();
                }
                report.collections=step.collections.Count;report.boxesRemoved=step.removed.Count;
                Need(report.checkpointPassed&&board.Goals["ghost"]==0&&report.collections==55&&report.boxesRemoved==23&&
                    board.Pieces.Values.All(p=>p.family!="ghostbox"),"Shared quota did not clear the perimeter");
                var display=new BoardPresentation{columns=9,rows=9};
                var shown=display.DisplayGoals(step,step.before,2f);
                report.counterPresentationPassed=shown.Length==1&&shown[0].family=="ghost"&&shown[0].count==0;
                Need(report.counterPresentationPassed,"The on-screen goal counter double-counted or missed ghost flights");

                // One-step lookahead uses only live commands and no stock tools,
                // starting boosters, injected powers or continues.
                var play=new BoardModel(level);var random=new System.Random(322016);
                while(play.Status=="Playing"&&report.unaidedActions<25){
                    var saved=play.Checkpoint();double best=double.NegativeInfinity;
                    int ax=0,ay=0,bx=0,by=0;bool tap=false,found=false;
                    var choices=play.LegalSwaps().Select(pair=>new[]{pair[0].x,pair[0].y,pair[1].x,pair[1].y,0})
                        .Concat(play.Pieces.Values.Where(p=>p.family=="power").Select(p=>new[]{p.x,p.y,0,0,1}));
                    foreach(var choice in choices){
                        var trial=BoardModel.FromCheckpoint(level,saved);
                        var attempted=choice[4]==1?trial.Tap(choice[0],choice[1]):trial.Swap(choice[0],choice[1],choice[2],choice[3]);
                        if(!attempted.accepted||trial.Status=="Engine fault"||trial.Status=="Resolution limit")continue;
                        double score=(play.Goals["ghost"]-trial.Goals["ghost"])*100+
                            trial.Pieces.Values.Count(p=>p.family=="power")*8+random.NextDouble();
                        if(trial.Status=="Won")score+=100000;
                        if(score>best){best=score;ax=choice[0];ay=choice[1];bx=choice[2];by=choice[3];tap=choice[4]==1;found=true;}
                    }
                    Need(found,"No legal unaided action at turn "+report.unaidedActions);
                    var move=tap?play.Tap(ax,ay):play.Swap(ax,ay,bx,by);
                    Need(move.accepted,"Selected unaided action was rejected");
                    Need(move.steps.Sum(s=>s.collections.Count(c=>c.family=="ghost"))<=6,"One action exceeded the ghost flight budget");
                    report.unaidedTrace+=(tap?"tap":"swap")+"("+ax+","+ay+"->"+bx+","+by+") ghosts="+play.Goals["ghost"]+
                        " flights="+move.steps.Sum(s=>s.collections.Count(c=>c.family=="ghost"))+" powers="+play.Pieces.Values.Count(p=>p.family=="power")+"; ";
                    play.Validate();report.unaidedActions++;
                }
                report.unaidedStatus=play.Status;report.unaidedGhostsRemaining=play.Goals["ghost"];
                report.unaidedMovesRemaining=play.Moves;
                Need(play.Status=="Won"&&play.Goals["ghost"]==0,"Unaided candidate failed to clear within 25 moves");
                report.status="PASS_LOCAL_LEVEL16_INTEGRATED";
            }catch(Exception e){report.error=e.ToString();Debug.LogError(e);}
            finally{if(!string.IsNullOrWhiteSpace(output)){Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));}}
            if(report.status!="PASS_LOCAL_LEVEL16_INTEGRATED")throw new InvalidOperationException(report.error);
        }
    }
}
#endif
