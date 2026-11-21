#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class Level21Cabinets330Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL21_CANDIDATE",error="",trace="",hitTrace="",terminalStatus="";
            public int checks,openingPieces,openingSwaps,openingCabinets,openingLights;
            public int acceptedActions,remainingMoves,remainingLights,vacancies,openedCabinets;
        }
        static void Need(bool okay,string message,Report report){report.checks++;if(!okay)throw new InvalidOperationException(message);}
        static void Reject(Action action,string message,Report report){bool rejected=false;
            try{action();}catch(ArgumentException){rejected=true;}
            Need(rejected,message,report);
        }
        public static void Run(){
            var report=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW330_OUTPUT");
            CampaignReplay replay=null;
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",report);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level21_LanternCabinets330.json");
                Need(asset!=null,"Level 21 candidate missing",report);
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                var board=new BoardModel(level);board.ValidateCampaignOpening();
                report.openingPieces=board.Pieces.Count;report.openingSwaps=board.LegalSwaps().Count;
                report.openingCabinets=board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor);
                report.openingLights=board.Goals["rainlight"];
                Need(level.globalLevel==21&&level.columns==9&&level.rows==9&&level.activeCells.Length==81&&level.movesProposal==27&&level.cabinetHitLimitPerTurn==2&&
                    report.openingPieces==81&&report.openingSwaps>0&&report.openingCabinets==4&&report.openingLights==16,
                    "Opening geometry, cabinets or goal differs",report);
                Need(board.Pieces.Values.Count(p=>p.family=="cabinet")==16&&
                    board.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor).All(p=>p.hp==5),
                    "Four closed 2x2 cabinets not authored",report);
                var art=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                Need(art!=null&&art.bodies!=null,"Gameplay art bank missing",report);
                for(int hp=1;hp<=5;hp++){
                    var body=art.bodies.SingleOrDefault(b=>b.key=="cabinet_"+hp);
                    var expected=hp==5?"HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_Closed":
                        "HOTR_AnimationR1/ObstacleStates/Obstacle_Cabinet_Open"+hp;
                    Need(body!=null&&body.resource==expected&&Resources.Load<Texture2D>(expected)!=null,
                        "Cabinet art stage does not match remaining lights: "+hp,report);
                }
                var unsupported=JsonUtility.FromJson<LevelData>(asset.text);unsupported.cabinetHitLimitPerTurn=5;
                Reject(()=>new BoardModel(unsupported),"Out-of-range hit limit was accepted",report);
                var older=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L036.json");
                Need(older!=null&&JsonUtility.FromJson<LevelData>(older.text).cabinetColorVersion==0,
                    "Existing later cabinet levels retain their versioned fixed-order light semantics",report);
                var random=new System.Random(330021);
                var actions=new List<ReplayMove>();
                while(board.Status=="Playing"&&report.acceptedActions<27){
                    var checkpoint=board.Checkpoint();double best=double.NegativeInfinity;
                    int ax=0,ay=0,bx=0,by=0;bool tap=false,found=false;
                    var choices=board.LegalSwaps().Select(pair=>new[]{pair[0].x,pair[0].y,pair[1].x,pair[1].y,0})
                        .Concat(board.Pieces.Values.Where(p=>p.family=="power").Select(p=>new[]{p.x,p.y,0,0,1}));
                    foreach(var choice in choices.OrderBy(_=>random.Next()).Take(80)){
                        var trial=BoardModel.FromCheckpoint(level,checkpoint);
                        var attempt=choice[4]==1?trial.Tap(choice[0],choice[1]):trial.Swap(choice[0],choice[1],choice[2],choice[3]);
                        if(!attempt.accepted||trial.Status=="Engine fault"||trial.Status=="Resolution limit"||trial.Status=="No legal moves")continue;
                        int beforeHP=board.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor).Sum(p=>p.hp);
                        int afterHP=trial.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor).Sum(p=>p.hp);
                        double score=(board.Goals["rainlight"]-trial.Goals["rainlight"])*250+
                            (beforeHP-afterHP)*100+trial.Pieces.Values.Count(p=>p.family=="power")*10+
                            random.NextDouble();
                        if(trial.Status=="Won")score+=100000;
                        if(score>best){best=score;ax=choice[0];ay=choice[1];bx=choice[2];by=choice[3];tap=choice[4]==1;found=true;}
                    }
                    Need(found,"No accepted action at move "+report.acceptedActions,report);
                    int oldHP=board.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor).Sum(p=>p.hp);
                    int oldLights=board.Goals["rainlight"];
                    var action=new ReplayMove{kind=tap?"tap":"swap",before=CampaignReplayRules.Fingerprint(board),
                        ax=ax,ay=ay,bx=bx,by=by};
                    var result=tap?board.Tap(ax,ay):board.Swap(ax,ay,bx,by);
                    Need(result.accepted,"Chosen action rejected",report);
                    action.after=CampaignReplayRules.Fingerprint(board);actions.Add(action);
                    report.trace+=(tap?"tap "+ax+"/"+ay:"swap "+ax+"/"+ay+" to "+bx+"/"+by)+";";
                    int cabinetHits=oldHP-board.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor).Sum(p=>p.hp);
                    Need(cabinetHits<=2,"Cabinet hit pacing exceeded its configured limit",report);
                    report.hitTrace+=cabinetHits+
                        "hp/"+(oldLights-board.Goals["rainlight"])+"lights;";
                    report.acceptedActions++;board.Validate();BoardModel.FromCheckpoint(level,board.Checkpoint()).Validate();
                    report.vacancies=board.Active.Count-board.Pieces.Count;
                    Need(report.vacancies==0,"Settled board has vacancies after "+report.trace,report);
                    report.openedCabinets=Math.Max(report.openedCabinets,board.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp<5));
                }
                report.terminalStatus=board.Status;report.remainingMoves=board.Moves;
                report.remainingLights=board.Goals["rainlight"];report.vacancies=board.Active.Count-board.Pieces.Count;
                Need(board.Status=="Won"&&report.remainingLights==0&&report.vacancies==0,
                    "Level 21 did not clear in authored budget: "+board.Status+" lights="+report.remainingLights,report);
                replay=new CampaignReplay{level=21,seed=level.tileSeed,budget=level.movesProposal,
                    expectedStatus="Won",actions=actions.ToArray()};
                report.status="PASS_LEVEL21_CANDIDATE";
            }catch(Exception e){report.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review330\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(report,true));
            if(report.status=="PASS_LEVEL21_CANDIDATE"&&replay!=null)
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(full),"Level21Replay.json"),JsonUtility.ToJson(replay,true));
            EditorApplication.Exit(report.status=="PASS_LEVEL21_CANDIDATE"?0:1);
        }
    }
}
#endif
