#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ReferenceOpening251Verification {
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity Level 3 opening and two-hit crate model; no Android or exact hidden-rule parity";
            public int checks,beforeMoves,beforeCrates,firstMoves,firstCrates,referenceFirstCrates=28;
            public int firstBombs,firstRockets,rocketGoalAfter,reinforcedAfterRocket;
        }
        static readonly string[] Rows={"####G####","###YGR###","##RGBGG##","#BYBGBRY#","BRGRYRBYG","#YBRBYGR#","##GYGBR##","###YRY###","####B####"};
        public static void Run(){
            var r=new Report();
            try {
                void Check(bool okay,string message){r.checks++;if(!okay)throw new InvalidOperationException(message);}
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L003.json");
                Check(asset!=null,"Active Level 3 asset missing");
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                Check(level!=null&&level.globalLevel==3&&level.columns==9&&level.rows==9&&level.movesProposal==30,"Level 3 geometry or budget differs");
                Check(level.activeCells.Length==81&&level.initialTiles.Length==41&&level.obstacles.Length==40,"Level 3 occupancy differs");
                Check(level.goals.Length==1&&level.goals[0].family=="crate"&&level.goals[0].count==40,"Crate objective differs");
                Check(level.obstacles.Count(o=>o.hp==1)==20&&level.obstacles.Count(o=>o.hp==2)==20,"Plain/reinforced crate count differs");
                for(int row=0;row<9;row++)for(int x=0;x<9;x++){
                    int y=8-row;char symbol=Rows[row][x];
                    var obstacle=level.obstacles.SingleOrDefault(o=>o.x==x&&o.y==y);
                    var gem=level.initialTiles.SingleOrDefault(t=>t.x==x&&t.y==y);
                    Check(symbol=='#'?obstacle!=null&&gem==null&&obstacle.hp==(row<4?1:2):
                        gem!=null&&obstacle==null&&gem.color==(symbol=='G'?1:symbol=='R'?2:symbol=='Y'?4:5),
                        "Opening differs at row "+(row+1)+" column "+(x+1));
                }
                var board=new BoardModel(level,(uint)level.tileSeed);board.ValidateCampaignOpening();
                r.beforeMoves=board.Moves;r.beforeCrates=board.Goals["crate"];
                // Reference A01 swaps top-down row 3/4 column 5 (blue/green).
                var first=board.Swap(4,6,4,5);
                Check(first.accepted,"Recorded first swap rejected: "+first.reason);
                board.Validate();r.firstMoves=board.Moves;r.firstCrates=board.Goals["crate"];
                r.firstBombs=first.steps.Sum(s=>s.created.Count(p=>p.family=="power"&&p.power==21));
                r.firstRockets=first.steps.Sum(s=>s.created.Count(p=>p.family=="power"&&(p.power==4||p.power==5)));
                Check(r.firstMoves==29&&r.firstCrates<40,"First turn did not advance the board");
                var rocket=new BoardModel(level,(uint)level.tileSeed);
                Check(rocket.At(8,3)!=null&&rocket.At(8,3).family=="crate"&&rocket.At(8,3).hp==2,"Reinforced row 6 column 9 absent");
                Check(rocket.InjectReviewPower(8,4,5),"Could not place verification rocket on row 5 column 9");
                var hit=rocket.Tap(8,4);Check(hit.accepted,"Verification rocket rejected");
                rocket.Validate();r.rocketGoalAfter=rocket.Goals["crate"];
                r.reinforcedAfterRocket=rocket.At(8,3)==null?0:rocket.At(8,3).hp;
                Check(r.reinforcedAfterRocket==1,"First rocket hit did not leave the reinforced crate at HP1");
            }catch(Exception e){r.error=e.ToString();}
            r.status=r.error==""?"PASS_REFERENCE_OPENING251":"FAIL_REFERENCE_OPENING251";
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE251_OUTPUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit output required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(r,true));
            EditorApplication.Exit(r.error==""?0:1);
        }
    }
}
#endif
