#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
    public static class Level15Candidate321Verification {
        [Serializable] sealed class Report {
            public string status="FAIL",error="",scope="Active local Level 15 native model and art; hosted catalog and release app unchanged.";
            public int columns,rows,activeCells,moves,crates,legalSwaps,safeCells,coinsRevealed,emeraldActors,actions,checkpointRestores;
            public int floorGoal,remainingCrates,remainingCoins,remainingEmeralds,remainingFloor,remainingMoves;
            public string finalStatus="";
            public bool activeBinding,wideArtBound,boardSurfaceMatches,playedToWin,invalidRevealRejected;
        }
        struct Action {public bool tap;public int ax,ay,bx,by;
            public TurnResult Apply(BoardModel board)=>tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
        }
        static void Need(bool good,string message){if(!good)throw new InvalidOperationException(message);}
        static Piece Safe(BoardModel board)=>board.Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
        static Action[] Actions(BoardModel board)=>board.Pieces.Values.Where(p=>p.family=="power")
            .OrderBy(p=>p.id).Select(p=>new Action{tap=true,ax=p.x,ay=p.y})
            .Concat(board.LegalSwaps().Select(pair=>new Action{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y})).ToArray();
        static double Score(BoardModel before,BoardModel after,System.Random random){
            var safe=Safe(after);int phase=safe==null?2:safe.color==1?1:0;
            double safeProgress=phase==2?40:phase==1?20+(20-safe.hp):20-safe.hp;
            double crate=before.Goals["crate"]-after.Goals["crate"];
            double coin=before.Goals["coin"]-after.Goals["coin"];
            double emerald=before.Goals["emerald"]-after.Goals["emerald"];
            double floor=before.Goals["floor"]-after.Goals["floor"];
            return safeProgress*55+crate*80+coin*65+emerald*90+floor*14+
                after.Pieces.Values.Count(p=>p.family=="power")*6+random.NextDouble();
        }
        public static void Run(){
            var report=new Report();string path=Environment.GetEnvironmentVariable("HOTR_REVIEW321_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(path)&&Path.GetFullPath(path).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output path required");
                string candidateText=File.ReadAllText("../Verification/Campaign/Review321/C01_L015_Candidate.json");
                var level=JsonUtility.FromJson<LevelData>(candidateText);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.activeCells=board.Active.Count;report.moves=board.Moves;
                report.crates=board.Pieces.Values.Count(p=>p.family=="crate");report.legalSwaps=board.LegalSwaps().Count;
                report.safeCells=board.Pieces.Values.Count(p=>p.family=="safe");report.floorGoal=board.Goals["floor"];
                Need(report.columns==9&&report.rows==11&&report.activeCells==89&&report.moves==35&&
                    report.crates==27&&report.safeCells==35&&report.floorGoal==84&&report.legalSwaps>0&&
                    board.Goals["emerald"]==3&&board.Goals["coin"]==20,"Opening differs from the retained reference counts");
                var invalid=JsonUtility.FromJson<LevelData>(candidateText);
                invalid.obstacles.First(o=>o.family=="safe").safeRevealEmeralds=false;
                try{new BoardModel(invalid);}catch(ArgumentException){report.invalidRevealRejected=true;}
                Need(report.invalidRevealRejected,"A wide vault without its reveal was accepted");

                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                report.activeBinding=bank&&bank.levels.Length==50&&bank.levels[14]&&
                    ProfileJson.Hash(bank.levels[14].text)==ProfileJson.Hash(candidateText);
                Need(report.activeBinding,"The reviewed Level 15 is not active in the local campaign bank");
                report.wideArtBound=bank&&bank.bodies.Any(b=>b.key=="vaultWideLocked"&&b.resource=="HOTR_Level15/Vault_7x5")&&
                    Resources.Load<Texture2D>("HOTR_Level15/Vault_7x5")!=null;
                Need(report.wideArtBound,"Wide vault artwork is not bound to the live atlas");
                using(var visual=new CoveredFloorVisual255(level)){
                    report.boardSurfaceMatches=visual.Surface.texture.width==606&&visual.Surface.texture.height==734&&
                        visual.Mask.texture.width==606&&visual.Mask.texture.height==734;
                }
                Need(report.boardSurfaceMatches,"The 89-cell board surface does not match its geometry");
                var presentation=new BoardPresentation{columns=9,rows=11};
                var draw=presentation.Sample(null,board.Snapshot(),0,0);
                Need(draw.Any(d=>d.key=="vaultWideLocked"&&Math.Abs(d.x-3)<.001f&&Math.Abs(d.y-2)<.001f&&
                    Math.Abs(d.sy-1.0714f)<.001f),"The wide vault render pose is not centered or full-height");

                var random=new System.Random(321015);var timer=System.Diagnostics.Stopwatch.StartNew();
                bool revealed=false;
                for(int turn=0;turn<35&&board.Status=="Playing";turn++){
                    var checkpoint=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,checkpoint);
                    restored.Validate();report.checkpointRestores++;
                    Action choice=default;double best=double.NegativeInfinity;bool found=false;
                    foreach(var action in Actions(board).OrderBy(_=>random.Next()).Take(90)){
                        var projected=BoardModel.FromCheckpoint(level,checkpoint);var attempt=action.Apply(projected);
                        if(!attempt.accepted||projected.Status=="Engine fault"||projected.Status=="Resolution limit"||projected.Status=="No legal moves")continue;
                        double score=Score(board,projected,random);
                        if(projected.Status=="Won")score+=1000000;
                        if(score>best){best=score;choice=action;found=true;}
                    }
                    Need(found,"No accepted action at turn "+turn);
                    var accepted=choice.Apply(board);Need(accepted.accepted,"Chosen action rejected");
                    board.Validate();report.actions=turn+1;
                    if(!revealed&&Safe(board)==null){
                        revealed=true;
                        report.coinsRevealed=accepted.steps.SelectMany(s=>s.created).Count(p=>p.family=="coin");
                        report.emeraldActors=board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor);
                        Need(report.coinsRevealed==20&&report.emeraldActors==3,"Wide vault reveal did not create 20 coins and three Emeralds");
                        Need(board.Goals["coin"]==20&&board.Goals["emerald"]==3,"The reveal changed goals before collection");
                        BoardModel.FromCheckpoint(level,board.Checkpoint()).Validate();report.checkpointRestores++;
                    }
                    Need(timer.Elapsed.TotalSeconds<75,"Bounded reveal search exceeded 75 seconds");
                }
                Need(Safe(board)==null,"Wide vault did not open within the 35-move budget");
                report.remainingCrates=board.Goals["crate"];report.remainingCoins=board.Goals["coin"];
                report.remainingEmeralds=board.Goals["emerald"];report.remainingFloor=board.Goals["floor"];
                report.remainingMoves=board.Moves;report.finalStatus=board.Status;
                report.playedToWin=board.Status=="Won";
                report.status="PASS_LEVEL15_LOCAL_INTEGRATED";
            }catch(Exception ex){report.error=ex.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(path)){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(report,true)+"\n");}
                Debug.Log("HOTR321 Level 15 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL15_LOCAL_INTEGRATED"?0:1);
            }
        }
    }
}
#endif
