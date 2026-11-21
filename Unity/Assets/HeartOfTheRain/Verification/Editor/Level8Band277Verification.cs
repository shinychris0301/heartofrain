#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
    // Isolated source-data probe. It does not mutate the campaign or player data.
    public static class Level8Band277Verification {
        [Serializable] sealed class Result {
            public string status="FAIL",error="",scope="Unity active campaign BoardModel only; no Android or human difficulty test.";
            public int columns,rows,active,crates,violets,gems,moves,legalSwaps;
            public int actionsLeft,remainingMoves,remainingCrates,remainingViolets;
            public string playStatus="";
        }
        struct Move {public bool tap;public int ax,ay,bx,by;
            public TurnResult Apply(BoardModel b)=>tap?b.Tap(ax,ay):b.Swap(ax,ay,bx,by);
        }
        static Move[] Moves(BoardModel b)=>b.Pieces.Values.Where(p=>p.family=="power")
            .OrderBy(p=>p.id).Select(p=>new Move{tap=true,ax=p.x,ay=p.y})
            .Concat(b.LegalSwaps().Select(pair=>new Move{ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y})).ToArray();
        static void Need(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
        public static void Run(){
            var report=new Result();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW277_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                var source=Path.GetFullPath("../Verification/Campaign/Review277/C01_L008_Candidate.json");
                Need(source.StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: candidate path required");
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L008.json");
                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(active&&bank&&bank.levels.Length==50&&bank.levels[7]==active&&
                     active.text==File.ReadAllText(source),"Candidate does not match the active campaign bank");
                Need(VersionedLevel117.ResolveGraphics(bank,8,ProfileJson.Hash(active.text))==null,
                     "Active board selected archived art");
                var level=JsonUtility.FromJson<LevelData>(active.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.active=board.Active.Count;
                report.crates=board.Goals["crate"];report.violets=board.Goals["violet"];
                report.gems=board.Pieces.Values.Count(p=>p.family=="gem");report.moves=board.Moves;
                report.legalSwaps=board.LegalSwaps().Count;
                Need(report.columns==9&&report.rows==10&&report.active==90&&report.crates==20&&
                     report.violets==40&&report.gems==30&&report.moves==34&&report.legalSwaps>0,
                    "observed Level 8 opening count or legal action differs");
                // A bounded unaided playability probe. Projecting every current
                // legal move catches no-refill, impossible-goal and guard faults.
                var rng=new System.Random(277008);
                for(int i=0;i<34&&board.Status=="Playing";i++){
                    var checkpoint=board.Checkpoint();Move best=default;double bestScore=double.NegativeInfinity;bool found=false;
                    foreach(var move in Moves(board).OrderBy(_=>rng.Next()).Take(48)){
                        var projection=BoardModel.FromCheckpoint(level,checkpoint);
                        if(!move.Apply(projection).accepted||projection.Status=="Engine fault"||
                           projection.Status=="Resolution limit"||projection.Status=="No legal moves")continue;
                        double score=(board.Goals["crate"]-projection.Goals["crate"])*75+
                                     (board.Goals["violet"]-projection.Goals["violet"])*50+
                                     projection.Pieces.Values.Count(p=>p.family=="power")*8+rng.NextDouble();
                        if(projection.Status=="Won")score+=100000;
                        if(score>bestScore){bestScore=score;best=move;found=true;}
                    }
                    Need(found,"No playable action at turn "+i);
                    Need(best.Apply(board).accepted,"Selected action rejected at turn "+i);
                    board.Validate();report.actionsLeft=i+1;
                }
                report.playStatus=board.Status;report.remainingMoves=board.Moves;
                report.remainingCrates=board.Goals["crate"];report.remainingViolets=board.Goals["violet"];
                Need(board.Status=="Won"&&report.remainingCrates==0&&report.remainingViolets==0,
                    "Unaided bounded play did not clear within 34 moves");
                report.status="PASS_LEVEL8_BAND_MODEL";
            }catch(Exception ex){report.error=ex.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(output)){
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");
                }
                Debug.Log("HOTR277 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL8_BAND_MODEL"?0:1);
            }
        }
    }
}
#endif
