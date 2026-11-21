#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Source-backed candidate audit only. The active Level 4 remains moss.
    public static class ReferenceLevel4Candidate256Verification {
        const string PathInProject="Assets/HeartOfTheRain/M47/Data/Levels/C01_L004_FloorCandidate_R1.json";
        static readonly string[] Rows={".RBRYBGG.","GYRGYGRYB","GBYBGRYBR","BGBBYRYRY","BGGRGYRGB","YRYYBGGBY","GGBYRBBYB","GBYRBYYRY",".BBYYRGR."};
        static readonly string[] RefAfterFirst={".RBRGYYG.","GYRGYBGYB","GBYBYGRBR","BGBBGRYRY","BGGRYRYGB","YRYYBYRBY","GGBYRBBYB","GBYRBYYRY",".BBYYRGR."};
        static readonly string[] RefAfterSecond={".RBRGYYG.","GYRGGYGYB","GBBRYBRBR","BGRGYGYRY","BGYBGRYGB","YRGRPRRBY","GGBYRBBYB","GBYRBYYRY",".BBYYRGR."};
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity Editor candidate data/model audit; no active level, Android, human difficulty, or exact hidden-reference claim.";
            public int active,openingCovered,openingRemaining,openingMoves,firstMoves,firstRemaining,firstCovered,filledAfterTurn,legalAfterTurn,checkpointVersion;
            public int matchingFirstSeedCount,matchingSecondSeedCount,matchingThirdSeedCount,matchingFourthSeedCount,matchingFourthBombSeedCount,matchingFifthSeedCount,matchingSixthSeedCount,secondMoves,secondRemaining,secondPowerKind,thirdMoves,thirdRemaining,fourthMoves,fourthRemaining,fifthMoves,fifthRemaining,sixthMoves,sixthRemaining;
            public int[] firstMatchingRefillSeeds,secondMatchingRefillSeeds,thirdMatchingRefillSeeds,fourthMatchingRefillSeeds,fourthBombMatchingRefillSeeds,fifthMatchingRefillSeeds,sixthMatchingRefillSeeds;
            public string[] fourthPowers,fourthTopRow,seedProbes,frameProbes,boardAfterFirst,boardAfterSecond,boardAfterThird,boardAfterFourth,boardAfterFifth,firstSpawnDestinations,secondSpawnDestinations,fourthCreated,fifthCreated;
            public string[] referenceAfterFirst,referenceAfterSecond;
            public int firstFrameMismatch,secondFrameMismatch,bestFirstFrameMismatch,bestFirstSecondMismatch;
            public int[] bestFirstFrameSeeds,bestFirstSecondSeeds;
            public bool secondAccepted,secondPowerAtCenter,thirdAccepted,fourthAccepted,fourthBombAtReferenceCell,fifthAccepted,fifthRocketAtReferenceCell,sixthAccepted,translationsPresent,legacyMossIntact,checkpointRoundtrip;
        }
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static int Map(char value){switch(value){case 'G':return 1;case 'R':return 2;case 'Y':return 4;case 'B':return 5;default:throw new ArgumentException("Unexpected reference color");}}
        static string[] BoardRows(BoardModel model){
            var rows=new string[9];
            for(int row=0;row<9;row++){
                var cells=new char[9];
                for(int x=0;x<9;x++){
                    var p=model.At(x,8-row);
                    cells[x]=p==null?'.':p.family=="power"?'P':p.family!="gem"?'?':p.color==1?'G':p.color==2?'R':p.color==4?'Y':p.color==5?'B':'?';
                }
                rows[row]=new string(cells);
            }
            return rows;
        }
        static int Mismatch(string[] actual,string[] expected){
            int mismatch=0;
            for(int row=0;row<9;row++)for(int col=0;col<9;col++)
                if(expected[row][col]!='?'&&actual[row][col]!=expected[row][col])mismatch++;
            return mismatch;
        }
        static string Diff(string[] actual,string[] expected){
            var cells=new List<string>();
            for(int row=0;row<9;row++)for(int col=0;col<9;col++)
                if(expected[row][col]!='?'&&actual[row][col]!=expected[row][col])
                    cells.Add(row+"/"+col+":"+expected[row][col]+">"+actual[row][col]);
            return string.Join(",",cells);
        }
        static string[] Created(TurnResult turn)=>turn.steps.SelectMany(step=>step.created).Where(piece=>piece.family=="power")
            .Select(piece=>piece.x+"/"+piece.y+":"+piece.power).ToArray();
        static string[] Spawned(TurnResult turn)=>turn.steps.SelectMany(step=>step.motion).Where(motion=>motion.spawned)
            .Select(motion=>((int)motion.toX)+"/"+((int)motion.toY)).Distinct().OrderBy(value=>value).ToArray();
        public static void Run(){
            var report=new Report();
            try {
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(PathInProject);
                Check(source!=null,"Versioned floor candidate missing");var level=JsonUtility.FromJson<LevelData>(source.text);
                var model=new BoardModel(level);model.ValidateCampaignOpening();
                report.active=model.Active.Count;report.openingCovered=model.CoveredFloor.Count;report.openingRemaining=model.Goals["floor"];report.openingMoves=model.Moves;
                Check(level.columns==9&&level.rows==9&&report.active==77&&report.openingCovered==1&&report.openingRemaining==76&&report.openingMoves==30,"Reference opening geometry, floor seed or budget changed");
                Check(level.initialTiles.Length==77&&level.spawnPoints.Length==9&&level.obstacles.Length==0,"Opening tiles, refill sources or obstacles differ");
                Check(level.activeColors.OrderBy(v=>v).SequenceEqual(new[]{1,2,4,5}),"Candidate should have four observed color families");
                for(int row=0;row<9;row++)for(int x=0;x<9;x++){
                    int y=8-row;char expected=Rows[row][x];var cell=model.At(x,y);
                    if(expected=='.'){Check(cell==null&&!model.Inside(x,y),"Excluded corner was populated");continue;}
                    Check(cell!=null&&cell.family=="gem"&&cell.color==Map(expected),"Observed color map mismatch at "+row+","+x);
                }
                Check(model.At(4,4).color==1&&model.At(4,3).color==5&&model.At(5,3).color==1&&model.At(6,3).color==1,"Guided green/blue match does not exist");
                int priorLocale=GameLocale.Current;
                try{
                    report.translationsPresent=GameLocale.HasTranslation(level.introductionTitle)&&GameLocale.HasTranslation(level.introductionInstruction);
                    Check(report.translationsPresent,"Floor lesson translations missing");
                    for(int locale=0;locale<5;locale++){
                        GameLocale.Select(locale);
                        Check(!string.IsNullOrWhiteSpace(GameLocale.T(level.introductionTitle))&&!string.IsNullOrWhiteSpace(GameLocale.T(level.introductionInstruction)),"Blank floor lesson locale "+locale);
                        if(locale!=0)Check(GameLocale.T(level.introductionTitle)!=level.introductionTitle,"Untranslated floor lesson locale "+locale);
                    }
                }finally{GameLocale.Select(priorLocale);}
                report.referenceAfterFirst=RefAfterFirst;report.referenceAfterSecond=RefAfterSecond;
                int bestFirst=99,bestPair=99;var bestFirstSeeds=new List<int>();var bestPairSeeds=new List<int>();
                var firstSeeds=new List<int>();var secondSeeds=new List<int>();var thirdSeeds=new List<int>();var fourthSeeds=new List<int>();var fourthBombSeeds=new List<int>();var fifthSeeds=new List<int>();var sixthSeeds=new List<int>();
                for(int seed=1;seed<=4096;seed++){
                    var sample=new BoardModel(level,(uint)seed);var first=sample.Swap(4,4,4,3);
                    if(first.accepted&&sample.Moves==29&&sample.Goals["floor"]==73&&sample.Pieces.Count==77){
                        int firstDifference=Mismatch(BoardRows(sample),RefAfterFirst);
                        if(firstDifference<bestFirst){bestFirst=firstDifference;bestFirstSeeds.Clear();}
                        if(firstDifference==bestFirst)bestFirstSeeds.Add(seed);
                        firstSeeds.Add(seed);
                        var next=sample.Swap(4,4,4,3);
                        if(next.accepted&&sample.Moves==28&&sample.Goals["floor"]==69){
                            int pairDifference=firstDifference+Mismatch(BoardRows(sample),RefAfterSecond);
                            if(pairDifference<bestPair){bestPair=pairDifference;bestPairSeeds.Clear();}
                            if(pairDifference==bestPair)bestPairSeeds.Add(seed);
                            secondSeeds.Add(seed);
                            var rocket=sample.At(4,3);
                            if(rocket!=null&&rocket.family=="power"&&rocket.power==5){
                                var shot=sample.Tap(4,3);
                                if(shot.accepted&&sample.Moves==27&&sample.Goals["floor"]==60){
                                    thirdSeeds.Add(seed);
                                    // Native 900px board: x=90+90*column, y=508+90*topDownRow.
                                    // The recorded 270,598 -> 360,598 swipe is (2,7)->(3,7), not (6,7)->(7,7).
                                    var fourth=sample.Swap(2,7,3,7);
                                    if(fourth.accepted&&sample.Moves==26&&sample.Goals["floor"]==56){
                                        fourthSeeds.Add(seed);
                                        var bomb=sample.At(3,6);
                                        if(bomb!=null&&bomb.family=="power"&&bomb.power==21)fourthBombSeeds.Add(seed);
                                        // The next native 180,958 -> 270,958 swipe is (1,3)->(2,3).
                                        var fifth=sample.Swap(1,3,2,3);
                                        if(fifth.accepted&&sample.Moves==25&&sample.Goals["floor"]==50){
                                            fifthSeeds.Add(seed);
                                            var sixth=sample.Tap(1,2);
                                            if(sixth.accepted&&sample.Moves==24&&sample.Goals["floor"]==40)sixthSeeds.Add(seed);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                report.matchingFirstSeedCount=firstSeeds.Count;report.matchingSecondSeedCount=secondSeeds.Count;report.matchingThirdSeedCount=thirdSeeds.Count;report.matchingFourthSeedCount=fourthSeeds.Count;report.matchingFourthBombSeedCount=fourthBombSeeds.Count;report.matchingFifthSeedCount=fifthSeeds.Count;report.matchingSixthSeedCount=sixthSeeds.Count;
                report.bestFirstFrameMismatch=bestFirst;report.bestFirstSecondMismatch=bestPair;report.bestFirstFrameSeeds=bestFirstSeeds.Take(16).ToArray();report.bestFirstSecondSeeds=bestPairSeeds.Take(16).ToArray();
                report.firstMatchingRefillSeeds=firstSeeds.Take(16).ToArray();report.secondMatchingRefillSeeds=secondSeeds.Take(16).ToArray();report.thirdMatchingRefillSeeds=thirdSeeds.Take(16).ToArray();report.fourthMatchingRefillSeeds=fourthSeeds.Take(16).ToArray();report.fourthBombMatchingRefillSeeds=fourthBombSeeds.Take(16).ToArray();report.fifthMatchingRefillSeeds=fifthSeeds.Take(16).ToArray();report.sixthMatchingRefillSeeds=sixthSeeds.Take(16).ToArray();
                var turn=model.Swap(4,4,4,3);Check(turn.accepted,"Guided swap rejected");
                report.boardAfterFirst=BoardRows(model);
                report.firstSpawnDestinations=Spawned(turn);
                report.firstFrameMismatch=Mismatch(report.boardAfterFirst,RefAfterFirst);
                report.firstMoves=model.Moves;report.firstRemaining=model.Goals["floor"];report.firstCovered=model.CoveredFloor.Count;
                report.filledAfterTurn=model.Pieces.Count;report.legalAfterTurn=model.LegalSwaps().Count;
                Check(report.firstMoves==29&&report.firstRemaining==73&&report.firstCovered==4,"Authored candidate's first turn diverges from 29/73");
                Check(report.filledAfterTurn==77&&report.legalAfterTurn>0,"Candidate does not refill to a playable board");
                var checkpoint=model.Checkpoint();report.checkpointVersion=checkpoint.version;
                var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));
                report.checkpointRoundtrip=checkpoint.version==2&&restored.CoveredFloor.SetEquals(model.CoveredFloor)&&
                    CampaignReplayRules.Fingerprint(restored)==CampaignReplayRules.Fingerprint(model);
                Check(report.checkpointRoundtrip,"Candidate save/restart loses coverage");
                var secondTurn=model.Swap(4,4,4,3);report.secondAccepted=secondTurn.accepted;
                report.boardAfterSecond=BoardRows(model);
                report.secondSpawnDestinations=Spawned(secondTurn);
                report.secondFrameMismatch=Mismatch(report.boardAfterSecond,RefAfterSecond);
                report.secondMoves=model.Moves;report.secondRemaining=model.Goals["floor"];
                Check(report.secondAccepted&&report.secondMoves==28&&report.secondRemaining==69,"Recorded second guided turn diverges from 28/69");
                var created=model.At(4,3);report.secondPowerAtCenter=created!=null&&created.family=="power";
                report.secondPowerKind=report.secondPowerAtCenter?created.power:-1;
                Check(report.secondPowerKind==5,"Recorded vertical rocket was not created on the covered cell");
                var thirdTurn=model.Tap(4,3);report.thirdAccepted=thirdTurn.accepted;
                report.boardAfterThird=BoardRows(model);
                report.thirdMoves=model.Moves;report.thirdRemaining=model.Goals["floor"];
                Check(report.thirdAccepted&&report.thirdMoves==27&&report.thirdRemaining==60,"Recorded rocket turn diverges from 27/60");
                var fourthTurn=model.Swap(2,7,3,7);report.fourthAccepted=fourthTurn.accepted;
                report.boardAfterFourth=BoardRows(model);report.fourthCreated=Created(fourthTurn);
                report.fourthMoves=model.Moves;report.fourthRemaining=model.Goals["floor"];
                report.fourthBombAtReferenceCell=model.At(3,6)?.family=="power"&&model.At(3,6)?.power==21;
                Check(report.fourthAccepted&&report.fourthMoves==26&&report.fourthRemaining==56,"Recorded fourth turn diverges from 26/56");
                report.fourthPowers=model.Pieces.Values.Where(p=>p.family=="power").OrderBy(p=>p.y).ThenBy(p=>p.x)
                    .Select(p=>p.x+"/"+p.y+":"+p.power).ToArray();
                report.fourthTopRow=Enumerable.Range(0,9).Select(x=>{var p=model.At(x,7);return x+":"+(p==null?"empty":p.family=="power"?"power"+p.power:p.family+""+p.color);}).ToArray();
                var fifthTurn=model.Swap(1,3,2,3);report.fifthAccepted=fifthTurn.accepted;
                report.boardAfterFifth=BoardRows(model);report.fifthCreated=Created(fifthTurn);
                report.fifthMoves=model.Moves;report.fifthRemaining=model.Goals["floor"];
                report.fifthRocketAtReferenceCell=model.At(1,2)?.family=="power"&&model.At(1,2)?.power==4;
                Check(report.fifthAccepted&&report.fifthMoves==25&&report.fifthRemaining==50,"Recorded fifth turn diverges from 25/50");
                Check(report.fifthRocketAtReferenceCell,"The fifth recorded swap did not leave a horizontal rocket at the reference cell");
                var sixthTurn=model.Tap(1,2);report.sixthAccepted=sixthTurn.accepted;
                report.sixthMoves=model.Moves;report.sixthRemaining=model.Goals["floor"];
                report.seedProbes=new[]{12,759,1655,1688}.Select(seed=>{
                    var sample=new BoardModel(level,(uint)seed);
                    sample.Swap(4,4,4,3);sample.Swap(4,4,4,3);sample.Tap(4,3);
                    var fourth=sample.Swap(2,7,3,7);
                    var bomb=sample.At(3,6);
                    string atFourth="seed="+seed+" a4="+fourth.accepted+"/"+sample.Moves+"/"+sample.Goals["floor"]+" bomb="+(bomb!=null&&bomb.family=="power"?bomb.power.ToString():"none");
                    var fifth=sample.Swap(1,3,2,3);
                    string atFifth=" a5="+fifth.accepted+"/"+sample.Moves+"/"+sample.Goals["floor"];
                    var sixth=sample.Tap(1,2);
                    return atFourth+atFifth+" a6="+sixth.accepted+"/"+sample.Moves+"/"+sample.Goals["floor"];
                }).ToArray();
                report.frameProbes=new[]{59,187,1425,759,1655,1688}.Select(seed=>{
                    var sample=new BoardModel(level,(uint)seed);
                    sample.Swap(4,4,4,3);string first=Diff(BoardRows(sample),RefAfterFirst);
                    sample.Swap(4,4,4,3);string second=Diff(BoardRows(sample),RefAfterSecond);
                    return "seed="+seed+" a1="+first+" a2="+second;
                }).ToArray();
                var legacy=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels265/C01_L004.json");
                Check(legacy!=null,"Live Level 4 missing");var live=JsonUtility.FromJson<LevelData>(legacy.text);
                report.legacyMossIntact=live.goals.Any(g=>g.family=="moss")&&!live.goals.Any(g=>g.family=="floor");
                Check(report.legacyMossIntact,"Live Level 4 changed");
                report.status="PASS_LEVEL4_CANDIDATE256";
            }catch(Exception error){report.error=error.ToString();report.status="FAIL_LEVEL4_CANDIDATE256";}
            var output=Environment.GetEnvironmentVariable("HOTR_LEVEL4_256_OUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");
            Directory.CreateDirectory(output);File.WriteAllText(System.IO.Path.Combine(output,"Level4Candidate_Checks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
