#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class ReferenceOpening249Verification {
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity Level 2 geometry and first recorded swap; no Android or exact hidden-rule parity";
            public int checks,beforeMoves,beforeCrates,afterMoves,afterCrates,referenceAfterCrates=49;
            public int sweepSamples,minAfter=69,maxAfter,countAtReference,closestSeed,closestCrates=69;
            public Phase[] phases;
        }
        [Serializable] sealed class Phase { public string kind; public int moves,crates,crateHits,crateRemovals; public int[] createdPowers; }
        public static void Run(){
            var report=new Report();
            try {
                void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L002.json");
                Check(asset!=null,"Active Level 2 asset missing");
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                Check(level!=null&&level.globalLevel==2&&level.columns==9&&level.rows==10&&level.movesProposal==30,"Level 2 geometry or budget differs");
                Check(level.activeCells.Length==90&&level.initialTiles.Length==21&&level.obstacles.Length==69,"Level 2 occupancy differs");
                Check(level.initialTiles.All(t=>t.x>=3&&t.x<=5&&t.y>=3&&t.y<=9),"Gem corridor differs");
                Check(level.obstacles.All(o=>o.family=="crate"&&o.hp==1&&!(o.x>=3&&o.x<=5&&o.y>=3)),"Crate field differs");
                Check(level.goals.Length==1&&level.goals[0].family=="crate"&&level.goals[0].count==69,"Crate objective differs");
                var board=new BoardModel(level,(uint)level.tileSeed);board.ValidateCampaignOpening();
                report.beforeMoves=board.Moves;report.beforeCrates=board.Goals["crate"];
                // Reference screen A01 swaps the left gem in rows 6 and 7,
                // one-based top-down: (4,6) <-> (4,7).
                var turn=board.Swap(3,4,3,3);Check(turn.accepted,"Recorded first swap rejected: "+turn.reason);
                report.phases=turn.steps.Select(s=>new Phase{
                    kind=s.kind,moves=s.after.moves,
                    crates=s.after.goals.Where(g=>g.family=="crate").Select(g=>g.count).DefaultIfEmpty(0).First(),
                    crateHits=s.damage.Count(d=>d.family=="crate"),
                    crateRemovals=s.removed.Count(r=>r.piece.family=="crate"),
                    createdPowers=s.created.Where(p=>p.family=="power").Select(p=>p.power).ToArray()
                }).ToArray();
                board.Validate();report.afterMoves=board.Moves;report.afterCrates=board.Goals["crate"];
                Check(report.afterMoves==29&&report.afterCrates<69,"First turn did not advance the board");
                for(uint seed=1000;seed<1128;seed++){
                    var sample=new BoardModel(level,seed);var outcome=sample.Swap(3,4,3,3);
                    Check(outcome.accepted,"Recorded swap rejected for seed "+seed);
                    int crates=sample.Goals["crate"];report.sweepSamples++;
                    report.minAfter=Math.Min(report.minAfter,crates);report.maxAfter=Math.Max(report.maxAfter,crates);
                    if(crates==report.referenceAfterCrates)report.countAtReference++;
                    if(Math.Abs(crates-report.referenceAfterCrates)<Math.Abs(report.closestCrates-report.referenceAfterCrates)){
                        report.closestSeed=(int)seed;report.closestCrates=crates;
                    }
                }
            }catch(Exception e){report.error=e.ToString();}
            report.status=report.error==""?"PASS_REFERENCE_OPENING249":"FAIL_REFERENCE_OPENING249";
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE249_OUTPUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit output required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
