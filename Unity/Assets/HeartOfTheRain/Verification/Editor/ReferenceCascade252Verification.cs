#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Diagnostic only: two recorded reference runs start from the same board
    // and swap but settle at different crate counts. Do not tune a level seed
    // or change production matching from either single outcome.
    public static class ReferenceCascade252Verification {
        [Serializable] sealed class Phase {
            public string kind;
            public int crates,crateHits,crateRemovals;
            public int[] createdPowers;
        }
        [Serializable] sealed class Sample {
            public int seed,crates,finalBombs,finalRockets,finalSeekers;
            public PowerLocation[] powers;
        }
        [Serializable] sealed class PowerLocation {public int x,y,kind;}
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity Level 3 first-turn cascade diagnostic; recorded reference runs are 29/28 and 29/35. No Android or hidden-rule parity claim.";
            public int samples,minCrates=40,maxCrates,at28,at35,at28WithTwoBombs,at35WithTwoBombs;
            public int fixedSeed,fixedCrates,fixedFinalBombs,fixedFinalRockets,fixedFinalSeekers;
            public int[] cratesHistogram=new int[41];
            public Phase[] fixedPhases;
            public Sample[] example28,example35,example35WithTwoBombs;
        }
        static int Goal(BoardSnapshot board){return board.goals.Where(g=>g.family=="crate").Select(g=>g.count).DefaultIfEmpty(0).First();}
        static Sample Measure(BoardModel board,uint seed){
            return new Sample{seed=(int)seed,crates=board.Goals["crate"],
                finalBombs=board.Pieces.Values.Count(p=>p.family=="power"&&p.power==21),
                finalRockets=board.Pieces.Values.Count(p=>p.family=="power"&&(p.power==4||p.power==5)),
                finalSeekers=board.Pieces.Values.Count(p=>p.family=="power"&&(p.power==11||p.power==16)),
                powers=board.Pieces.Values.Where(p=>p.family=="power")
                    .OrderByDescending(p=>p.y).ThenBy(p=>p.x)
                    .Select(p=>new PowerLocation{x=p.x,y=p.y,kind=p.power}).ToArray()};
        }
        public static void Run(){
            var report=new Report();
            try {
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L003.json");
                if(asset==null)throw new InvalidOperationException("Active Level 3 missing");
                var level=JsonUtility.FromJson<LevelData>(asset.text);
                if(level==null||level.columns!=9||level.rows!=9||level.movesProposal!=30||level.obstacles.Length!=40)
                    throw new InvalidOperationException("Level 3 opening changed; diagnostic is stale");
                var fixedBoard=new BoardModel(level,(uint)level.tileSeed);
                var fixedTurn=fixedBoard.Swap(4,6,4,5);
                if(!fixedTurn.accepted||fixedBoard.Moves!=29)throw new InvalidOperationException("Fixed-seed first swap rejected");
                var fixedSample=Measure(fixedBoard,(uint)level.tileSeed);
                report.fixedSeed=fixedSample.seed;report.fixedCrates=fixedSample.crates;
                report.fixedFinalBombs=fixedSample.finalBombs;report.fixedFinalRockets=fixedSample.finalRockets;
                report.fixedFinalSeekers=fixedSample.finalSeekers;
                report.fixedPhases=fixedTurn.steps.Select(s=>new Phase{kind=s.kind,crates=Goal(s.after),
                    crateHits=s.damage.Count(d=>d.family=="crate"),
                    crateRemovals=s.removed.Count(p=>p.piece.family=="crate"),
                    createdPowers=s.created.Where(p=>p.family=="power").Select(p=>p.power).ToArray()}).ToArray();
                var at28=new System.Collections.Generic.List<Sample>();
                var at35=new System.Collections.Generic.List<Sample>();
                var at35WithTwoBombs=new System.Collections.Generic.List<Sample>();
                for(uint seed=1000;seed<1512;seed++){
                    var board=new BoardModel(level,seed);var turn=board.Swap(4,6,4,5);
                    if(!turn.accepted||board.Moves!=29)throw new InvalidOperationException("First swap rejected for seed "+seed);
                    board.Validate();var sample=Measure(board,seed);
                    if(sample.crates<0||sample.crates>=report.cratesHistogram.Length)throw new InvalidOperationException("Invalid crate count");
                    report.samples++;report.cratesHistogram[sample.crates]++;
                    report.minCrates=Math.Min(report.minCrates,sample.crates);
                    report.maxCrates=Math.Max(report.maxCrates,sample.crates);
                    if(sample.crates==28){report.at28++;if(sample.finalBombs>=2)report.at28WithTwoBombs++;if(at28.Count<5)at28.Add(sample);}
                    if(sample.crates==35){report.at35++;if(sample.finalBombs>=2){report.at35WithTwoBombs++;if(at35WithTwoBombs.Count<5)at35WithTwoBombs.Add(sample);}if(at35.Count<5)at35.Add(sample);}
                }
                report.example28=at28.ToArray();report.example35=at35.ToArray();
                report.example35WithTwoBombs=at35WithTwoBombs.ToArray();
            }catch(Exception e){report.error=e.ToString();}
            report.status=report.error==""?"PASS_REFERENCE_CASCADE252":"FAIL_REFERENCE_CASCADE252";
            string output=Environment.GetEnvironmentVariable("HOTR_CASCADE252_OUTPUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit output required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
