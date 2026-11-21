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
    public static class Level49CrateEggFloor365Verification {
        [Serializable] sealed class Report {
            public string status="FAIL_LEVEL49_CANDIDATE",error="";
            public string scope="Unity 2022 Editor model-only check of inactive Level 49; no Android or human-balance claim.";
            public int checks,openingMoves,openingCrates,openingEggs,openingFloor,openingVacant,openingPowers,openingLegal;
            public int trials,bestCrates=34,bestEggs=37,bestFloor=87,bestActions,bestMoves,bestVacant;
            public string bestStatus;
            public ReplayMove[] path;
        }
        static void Need(bool ok,string message,Report r){r.checks++;if(!ok)throw new InvalidOperationException(message);}
        static IEnumerable<ReplayMove> Choices(BoardModel board){
            foreach(var pair in board.LegalSwaps())yield return new ReplayMove{kind="swap",ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y};
            foreach(var power in board.Pieces.Values.Where(p=>p.family=="power"))yield return new ReplayMove{kind="tap",ax=power.x,ay=power.y};
        }
        static TurnResult Apply(BoardModel board,ReplayMove move)=>move.kind=="tap"?
            board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
        public static void WriteReplay(){
            string input=Environment.GetEnvironmentVariable("HOTR_REVIEW365_OUTPUT");
            string output=Environment.GetEnvironmentVariable("HOTR_REVIEW365_REPLAY_OUTPUT");
            if(string.IsNullOrWhiteSpace(input)||string.IsNullOrWhiteSpace(output)||
                !Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("E: replay paths required");
            var report=JsonUtility.FromJson<Report>(File.ReadAllText(input));
            if(report.status!="PASS_LEVEL49_PREFLIGHT"||report.path==null||report.path.Length!=16)
                throw new InvalidOperationException("Checked Level 49 path missing");
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L049.json");
            var level=asset?JsonUtility.FromJson<LevelData>(asset.text):null;
            if(level==null||level.globalLevel!=49||level.tileSeed!=365049||level.movesProposal!=31)
                throw new InvalidOperationException("Integrated Level 49 differs");
            var board=new BoardModel(level,(uint)level.tileSeed);
            foreach(var move in report.path){
                move.before=CampaignReplayRules.Fingerprint(board);
                if(!Apply(board,move).accepted)throw new InvalidOperationException("Checked replay action rejected");
                board.Validate();
                move.after=CampaignReplayRules.Fingerprint(board);
            }
            if(board.Status!="Won"||board.Moves!=15)throw new InvalidOperationException("Checked replay did not clear");
            var replay=new CampaignReplay{level=49,seed=level.tileSeed,budget=level.movesProposal,
                expectedStatus="Won",actions=report.path};
            CampaignValidation.ValidateReplayContract(replay,level);
            File.WriteAllText(output,JsonUtility.ToJson(replay,true)+"\n");
            EditorApplication.Exit(0);
        }
        public static void Run(){
            var r=new Report();string output=Environment.GetEnvironmentVariable("HOTR_REVIEW365_OUTPUT");
            try{
                Need(!string.IsNullOrWhiteSpace(output)&&Path.GetFullPath(output).StartsWith("E:\\",StringComparison.OrdinalIgnoreCase),"E: output required",r);
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Verification/Candidates/Level49_CrateEggFloor365.json");
                Need(asset!=null,"Level 49 candidate missing",r);
                var level=JsonUtility.FromJson<LevelData>(asset.text);var board=new BoardModel(level);
                board.ValidateCampaignOpening();
                r.openingMoves=board.Moves;r.openingCrates=board.Goals["crate"];r.openingEggs=board.Goals["egg"];r.openingFloor=board.Goals["floor"];
                r.openingVacant=board.Active.Count-board.Pieces.Count;r.openingPowers=board.Pieces.Values.Count(p=>p.family=="power");
                r.openingLegal=board.LegalSwaps().Count;
                Need(level.globalLevel==49&&level.columns==9&&level.rows==11&&level.activeCells.Length==96&&
                    r.openingMoves==31&&r.openingCrates==34&&r.openingEggs==37&&r.openingFloor==87&&r.openingVacant==0&&
                    r.openingPowers==0&&level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==37&&level.obstacles.Count(o=>o.family=="crate"&&o.hp==2)==34,
                    "Retained Level 49 opening differs",r);
                var opening=board.Checkpoint();
                Need(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,opening).Checkpoint())==JsonUtility.ToJson(opening),"Opening checkpoint differs",r);
                for(int i=0;i<256;i++){
                    var trial=BoardModel.FromCheckpoint(level,opening);var random=new System.Random(365049+i*101);
                    var path=new List<ReplayMove>();int actions=0;
                    while(trial.Status=="Playing"&&actions<31){
                        var checkpoint=trial.Checkpoint();double highest=double.NegativeInfinity;ReplayMove chosen=null;
                        foreach(var move in Choices(trial).OrderBy(_=>random.Next()).Take(40)){
                            var next=BoardModel.FromCheckpoint(level,checkpoint);var turn=Apply(next,move);
                            if(!turn.accepted||next.Status=="Engine fault"||next.Status=="Resolution limit"||next.Status=="No legal moves")continue;
                            double score=((trial.Goals["crate"]-next.Goals["crate"])+(trial.Goals["egg"]-next.Goals["egg"])+
                                (trial.Goals["floor"]-next.Goals["floor"])*.4)*300+
                                next.Pieces.Values.Count(p=>p.family=="power")*15+next.LegalSwaps().Count*.1+random.NextDouble()*65;
                            if(next.Status=="Won")score+=100000;
                            if(score>highest){highest=score;chosen=move;}
                        }
                        if(chosen==null)break;
                        Need(Apply(trial,chosen).accepted,"Chosen action rejected",r);
                        trial.Validate();actions++;path.Add(chosen);
                        Need(trial.Active.Count==trial.Pieces.Count,"Settled board has an empty cell",r);
                        var restored=BoardModel.FromCheckpoint(level,trial.Checkpoint());
                        Need(JsonUtility.ToJson(restored.Checkpoint())==JsonUtility.ToJson(trial.Checkpoint()),"Move checkpoint differs",r);
                    }
                    r.trials++;
                    int remaining=trial.Goals["crate"]+trial.Goals["egg"]+trial.Goals["floor"];
                    if(remaining<r.bestCrates+r.bestEggs+r.bestFloor||trial.Status=="Won"){
                        r.bestCrates=trial.Goals["crate"];r.bestEggs=trial.Goals["egg"];r.bestFloor=trial.Goals["floor"];
                        r.bestActions=actions;r.bestMoves=trial.Moves;r.bestVacant=trial.Active.Count-trial.Pieces.Count;
                        r.bestStatus=trial.Status;r.path=path.ToArray();
                    }
                    if(trial.Status=="Won")break;
                }
                Need(r.bestStatus=="Won"&&r.bestVacant==0,"No checked Level 49 clear within 31 moves",r);
                r.status="PASS_LEVEL49_PREFLIGHT";
            }catch(Exception e){r.error=e.ToString();}
            var full=Path.GetFullPath(output??"E:\\HOTR_BuildTemp\\Review365\\MissingOutput.json");
            Directory.CreateDirectory(Path.GetDirectoryName(full));File.WriteAllText(full,JsonUtility.ToJson(r,true));
            EditorApplication.Exit(r.status=="PASS_LEVEL49_PREFLIGHT"?0:1);
        }
    }
}
#endif
