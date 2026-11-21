#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Bounded calibration only. It does not change production RNG or the live level.
    public static class VioletSeedSweep263Verification {
        const string Candidate="Assets/HeartOfTheRain/M47/Data/Levels/C01_L007_VioletCandidate_R1.json";
        const string FirstRows="VVVGBYVVV/YYRBYGGYB/BGYYRRYRY/GBRRGYGYG";
        const string SecondRows="BRGGBYVVV/RYYBYGGYB/BGRYRRYRY/GBGRGYGYG";
        const string ThirdRows="VVVVVVVVV/VVVVVVVVV/VVVVVVVVV/VVVVVVVVV/VVVVVVVVV/VVVVVVVVV/BRGGBGVBV/RYYBBYYRB/BGRYYGGBY/GBGRGYGYG";
        const string FourthRows="VVVVVVVVV/VVVVVVVVV/VVVVVVVVV/VVVVVVVVV/VVVVVVVVV/VVVVVVVGV/BRGGBGBBG/RYYBBYYRR/BGRYYGGYY/GBGRGYGYG";
        [Serializable] sealed class Sample {
            public int seed,secondViolets,secondMismatches,thirdViolets,fourthViolets;
            public bool firstExact,secondAccepted,thirdAccepted,fourthAccepted;
            public int recordedAccepted,afterSevenViolets=-1,afterTwelveViolets=-1,lastViolets;
            public string afterThirdBoard,afterFourthBoard;
            public int thirdBoardMismatches,fourthBoardMismatches;
        }
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="One-million-seed xorshift prefilter followed by native Unity model calibration on isolated Violet candidate only.";
            public int seedsConsidered,prefiltered,firstExact,secondGoalExact,secondBoardExact,thirdGoalExact,fourthAccepted;
            public Sample best;public List<Sample> examples=new List<Sample>(),strongCandidates=new List<Sample>();
        }
        static readonly int[,] Recorded={
            {0,5,2,5,1},{0,2,2,2,1},{0,6,1,7,1},{0,7,2,8,2},
            {0,4,3,5,3},{0,6,4,6,3},{1,6,3,0,0},{0,4,6,5,6},
            {0,7,5,7,4},{0,4,8,5,8},{0,7,7,7,6},{0,7,5,8,5},
            {1,4,6,0,0},{0,4,7,4,6},{0,4,4,5,4},{0,1,7,2,7}
        };
        static readonly int[] FirstDrawIndices={3,0,2,3,0,2};
        static bool PredictFirstSix(uint seed){
            for(int i=0;i<6;i++){
                seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
                if(seed%4!=FirstDrawIndices[i])return false;
            }
            return true;
        }
        static string Rows(BoardModel board,int top){
            var rows=new List<string>();
            for(int y=top;y>=0;y--){var row=new char[9];for(int x=0;x<9;x++){
                var p=board.At(x,y);
                row[x]=p==null?'_':p.family=="violet"?'V':p.family=="power"?'P':
                    p.family=="gem"?(p.color==1?'G':p.color==2?'R':p.color==4?'Y':'B'):'?';
            }rows.Add(new string(row));}
            return string.Join("/",rows);
        }
        static int Differences(string a,string b){int count=0;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])count++;return count;}
        static Sample Play(LevelData level,int seed){
            var sample=new Sample{seed=seed};var board=new BoardModel(level,(uint)seed);
            var first=board.Swap(5,2,5,1);if(first==null||!first.accepted)return sample;
            sample.firstExact=board.Goals["violet"]==60&&Rows(board,3)==FirstRows;
            if(!sample.firstExact)return sample;
            var second=board.Swap(2,2,2,1);sample.secondAccepted=second!=null&&second.accepted;
            if(!sample.secondAccepted)return sample;
            sample.secondViolets=board.Goals["violet"];
            sample.secondMismatches=Differences(Rows(board,3),SecondRows);
            var third=board.Swap(6,1,7,1);sample.thirdAccepted=third!=null&&third.accepted;
            if(!sample.thirdAccepted)return sample;
            sample.thirdViolets=board.Goals["violet"];
            sample.afterThirdBoard=Rows(board,9);
            sample.thirdBoardMismatches=Differences(sample.afterThirdBoard,ThirdRows);
            if(board.Status=="Playing")sample.fourthAccepted=board.Swap(7,2,8,2).accepted;
            if(sample.fourthAccepted){sample.fourthViolets=board.Goals["violet"];sample.afterFourthBoard=Rows(board,9);sample.fourthBoardMismatches=Differences(sample.afterFourthBoard,FourthRows);}
            return sample;
        }
        static void ReplayRecorded(LevelData level,Sample sample){
            var board=new BoardModel(level,(uint)sample.seed);
            for(int i=0;i<Recorded.GetLength(0);i++){
                TurnResult turn=Recorded[i,0]==1?board.Tap(Recorded[i,1],Recorded[i,2]):
                    board.Swap(Recorded[i,1],Recorded[i,2],Recorded[i,3],Recorded[i,4]);
                if(turn==null||!turn.accepted)break;
                sample.recordedAccepted++;sample.lastViolets=board.Goals["violet"];
                if(i==6)sample.afterSevenViolets=sample.lastViolets;
                if(i==11)sample.afterTwelveViolets=sample.lastViolets;
            }
        }
        static bool Better(Sample a,Sample b){
            if(b==null)return true;
            int scoreA=(a.secondViolets==57?1000:0)+(a.secondViolets==57&&a.thirdViolets==56?10000:0)+
                (a.secondViolets==57&&a.thirdViolets==56&&a.fourthAccepted?100000:0)+
                (a.secondViolets==57&&a.thirdViolets==56&&a.fourthViolets==53?1000000:0)-a.secondMismatches*100-a.thirdBoardMismatches*10-a.fourthBoardMismatches;
            int scoreB=(b.secondViolets==57?1000:0)+(b.secondViolets==57&&b.thirdViolets==56?10000:0)+
                (b.secondViolets==57&&b.thirdViolets==56&&b.fourthAccepted?100000:0)+
                (b.secondViolets==57&&b.thirdViolets==56&&b.fourthViolets==53?1000000:0)-b.secondMismatches*100-b.thirdBoardMismatches*10-b.fourthBoardMismatches;
            return scoreA>scoreB||scoreA==scoreB&&a.seed<b.seed;
        }
        public static void Run(){
            var report=new Report();
            try {
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(Candidate);if(source==null)throw new InvalidOperationException("Candidate missing");
                var level=JsonUtility.FromJson<LevelData>(source.text);
                for(int seed=1;seed<=1000000;seed++){
                    report.seedsConsidered++;
                    if(!PredictFirstSix((uint)seed))continue;
                    report.prefiltered++;
                    var sample=Play(level,seed);if(!sample.firstExact)continue;report.firstExact++;
                    if(sample.secondAccepted&&sample.secondViolets==57)report.secondGoalExact++;
                    if(sample.secondAccepted&&sample.secondMismatches==0)report.secondBoardExact++;
                    if(sample.secondAccepted&&sample.secondViolets==57&&sample.thirdAccepted&&sample.thirdViolets==56)report.thirdGoalExact++;
                    if(sample.secondAccepted&&sample.secondViolets==57&&sample.thirdAccepted&&sample.thirdViolets==56&&sample.fourthAccepted){
                        report.fourthAccepted++;ReplayRecorded(level,sample);report.strongCandidates.Add(sample);
                    }
                    if(Better(sample,report.best))report.best=sample;
                    if(report.examples.Count<12&&sample.secondViolets==57)report.examples.Add(sample);
                }
                report.status="PASS_BOUNDED_SEED_SWEEP";
            }catch(Exception error){report.status="FAIL_SEED_SWEEP";report.error=error.ToString();}
            var output=Environment.GetEnvironmentVariable("HOTR_VIOLET263_OUT");if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"VioletSeedSweep_Checks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
