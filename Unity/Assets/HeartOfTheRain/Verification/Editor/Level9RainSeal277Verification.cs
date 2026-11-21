#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.Verification {
    // Read-only active campaign probe; it does not mutate player data.
    public static class Level9RainSeal277Verification {
        [Serializable] sealed class Result {
            public string status="FAIL",error="",scope="Active Level 9 Unity BoardModel; Android and human difficulty require separate checks.";
            public int columns,rows,active,gems,violets,floor,moves,legalSwaps;
            public int actions,remainingMoves,remainingViolets,remainingFloor;
            public int secondTurnGems,secondTurnPowers,secondTurnLegal,secondTurnCandidates;
            public int secondTurnRejected,secondTurnResolutionFaults,secondTurnNoLegalFaults;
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
            var report=new Result();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW277_LEVEL9_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: report path required");
                var source=Path.GetFullPath("../Verification/Campaign/Review277/C01_L009_Candidate.json");
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L009.json");
                var bank=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(active&&bank&&bank.levels.Length==50&&bank.levels[8]==active&&
                     active.text==File.ReadAllText(source),"Candidate does not match the active campaign bank");
                Need(VersionedLevel117.ResolveGraphics(bank,9,ProfileJson.Hash(active.text))==null,
                    "Active board selected archived art");
                var level=JsonUtility.FromJson<LevelData>(active.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.columns=level.columns;report.rows=level.rows;report.active=board.Active.Count;
                report.gems=board.Pieces.Values.Count(p=>p.family=="gem");
                report.violets=board.Goals["violet"];report.floor=board.Goals["floor"];
                report.moves=board.Moves;report.legalSwaps=board.LegalSwaps().Count;
                Need(report.columns==9&&report.rows==11&&report.active==87&&report.gems==9&&
                     report.violets==78&&report.floor==86&&report.moves==26&&report.legalSwaps>0,
                    "candidate opening differs from retained evidence");
                var rng=new System.Random(277009);
                for(int i=0;i<26&&board.Status=="Playing";i++){
                    var checkpoint=board.Checkpoint();Move best=default;double high=double.NegativeInfinity;bool found=false;
                    if(i==1){report.secondTurnGems=board.Pieces.Values.Count(p=>p.family=="gem");
                        report.secondTurnPowers=board.Pieces.Values.Count(p=>p.family=="power");
                        report.secondTurnLegal=board.LegalSwaps().Count;}
                    foreach(var move in Moves(board).OrderBy(_=>rng.Next()).Take(60)){
                        if(i==1)report.secondTurnCandidates++;
                        var projected=BoardModel.FromCheckpoint(level,checkpoint);
                        var turn=move.Apply(projected);
                        if(!turn.accepted||projected.Status=="Engine fault"||
                           projected.Status=="Resolution limit"||projected.Status=="No legal moves"){
                            if(i==1){if(!turn.accepted)report.secondTurnRejected++;
                                if(projected.Status=="Resolution limit")report.secondTurnResolutionFaults++;
                                if(projected.Status=="No legal moves")report.secondTurnNoLegalFaults++;}
                            continue;
                        }
                        double score=(board.Goals["violet"]-projected.Goals["violet"])*55+
                                     (board.Goals["floor"]-projected.Goals["floor"])*45+
                                     projected.Pieces.Values.Count(p=>p.family=="power")*9+rng.NextDouble();
                        if(projected.Status=="Won")score+=100000;
                        if(score>high){high=score;best=move;found=true;}
                    }
                    Need(found,"No playable action at turn "+i);
                    Need(best.Apply(board).accepted,"Selected action rejected at turn "+i);
                    board.Validate();report.actions=i+1;
                }
                report.playStatus=board.Status;report.remainingMoves=board.Moves;
                report.remainingViolets=board.Goals["violet"];report.remainingFloor=board.Goals["floor"];
                Need(board.Status=="Won"&&report.remainingViolets==0&&report.remainingFloor==0,
                    "Unaided candidate did not clear within 26 moves");
                report.status="PASS_LEVEL9_RAIN_SEAL_MODEL";
            }catch(Exception error){report.error=error.ToString();}
            finally{
                if(!string.IsNullOrWhiteSpace(output)){
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllText(output,JsonUtility.ToJson(report,true)+"\n");
                }
                Debug.Log("HOTR277 L9 "+report.status+" "+report.error);
                if(Application.isBatchMode)EditorApplication.Exit(report.status=="PASS_LEVEL9_RAIN_SEAL_MODEL"?0:1);
            }
        }
    }
}
#endif
