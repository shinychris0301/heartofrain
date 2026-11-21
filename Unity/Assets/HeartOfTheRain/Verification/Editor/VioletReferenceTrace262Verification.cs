#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Replays the retained Level 7 accepted input sequence against the isolated candidate.
    // It reports divergence; it must not mutate the active campaign.
    public static class VioletReferenceTrace262Verification {
        const string Candidate="Assets/HeartOfTheRain/M47/Data/Levels/C01_L007_VioletCandidate_R1.json";
        [Serializable] sealed class RecordedAction {
            public bool tap; public int ax,ay,bx,by;
            public RecordedAction(int ax,int ay,int bx,int by){this.ax=ax;this.ay=ay;this.bx=bx;this.by=by;}
            public RecordedAction(int ax,int ay){tap=true;this.ax=ax;this.ay=ay;}
        }
        [Serializable] sealed class Step {
            public int number,moves,violets,powers,gems; public bool accepted; public string reason,status,lowerRows;
        }
        [Serializable] sealed class Trial {
            public int seed,accepted,firstMismatch; public bool endedWon; public List<Step> steps=new List<Step>();
        }
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Recorded Match Villains Level 7 inputs replayed on isolated Unity model; later state parity is not assumed.";
            public int referenceActions=16,referenceAfter2=57,referenceAfter3=56,referenceAfter4=53,referenceAfter7=28,referenceAfter12=16,referenceAfter16=0;
            public Trial candidate;public int seedsChecked,seedsMatchingFirstTwo,seedsMatchingFirstSeven;
            public int refillSeedsChecked,matchingFirstRefill;public List<int> firstRefillSeeds=new List<int>();
            public List<Trial> firstRefillTrials=new List<Trial>();
            public bool firstRefillExact,secondGoalExact,thirdGoalExact,fourthGoalExact;
        }
        static readonly RecordedAction[] Actions={
            new RecordedAction(5,2,5,1),new RecordedAction(2,2,2,1),new RecordedAction(6,1,7,1),new RecordedAction(7,2,8,2),
            new RecordedAction(4,3,5,3),new RecordedAction(6,4,6,3),new RecordedAction(6,3),new RecordedAction(4,6,5,6),
            new RecordedAction(7,5,7,4),new RecordedAction(4,8,5,8),new RecordedAction(7,7,7,6),new RecordedAction(7,5,8,5),
            new RecordedAction(4,6),new RecordedAction(4,7,4,6),new RecordedAction(4,4,5,4),new RecordedAction(1,7,2,7)
        };
        static TurnResult Apply(BoardModel board,RecordedAction action)=>action.tap?board.Tap(action.ax,action.ay):board.Swap(action.ax,action.ay,action.bx,action.by);
        static string LowerRows(BoardModel board){
            var rows=new List<string>();
            for(int y=3;y>=0;y--){
                var row=new char[9];
                for(int x=0;x<9;x++){
                    var p=board.At(x,y);
                    row[x]=p==null?'_':p.family=="violet"?'V':p.family=="power"?'P':
                        p.family=="gem"?(p.color==1?'G':p.color==2?'R':p.color==4?'Y':'B'):'?';
                }
                rows.Add(new string(row));
            }
            return string.Join("/",rows);
        }
        static bool FirstRefillMatches(BoardModel board){
            // The six exposed gems in the settled reference frame after action one:
            // lower edge (y=3) G,B,Y; row below (y=2) B,Y,G.
            int[,] expected={{5,4,1},{1,5,4}};
            for(int row=0;row<2;row++)for(int x=3;x<=5;x++){
                int y=row==0?2:3;
                var piece=board.Pieces.Values.FirstOrDefault(p=>p.x==x&&p.y==y);
                if(piece==null||piece.family!="gem"||piece.color!=expected[row,x-3])return false;
            }
            return true;
        }
        static Trial Play(LevelData level,int seed){
            var trial=new Trial{seed=seed};var board=new BoardModel(level,(uint)seed);
            for(int i=0;i<Actions.Length;i++){
                var turn=Apply(board,Actions[i]);
                var step=new Step{number=i+1,accepted=turn!=null&&turn.accepted,reason=turn?.reason??"null",moves=board.Moves,
                    violets=board.Goals["violet"],powers=board.Pieces.Values.Count(piece=>piece.family=="power"),
                    gems=board.Pieces.Values.Count(piece=>piece.family=="gem"),status=board.Status};
                if(i<3)step.lowerRows=LowerRows(board);
                trial.steps.Add(step);
                if(!step.accepted){trial.firstMismatch=i+1;break;}
                trial.accepted++;
                if(board.Active.Count!=board.Pieces.Count||board.Status=="Engine fault"||board.Status=="Resolution limit"){
                    trial.firstMismatch=i+1;break;
                }
            }
            trial.endedWon=board.Status=="Won";
            return trial;
        }
        public static void Run(){
            var report=new Report();
            try {
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(Candidate);
                if(source==null)throw new InvalidOperationException("Violet candidate missing");
                var level=JsonUtility.FromJson<LevelData>(source.text);
                report.candidate=Play(level,level.tileSeed);
                report.firstRefillExact=report.candidate.steps.Count>0&&report.candidate.steps[0].lowerRows==
                    "VVVGBYVVV/YYRBYGGYB/BGYYRRYRY/GBRRGYGYG";
                report.secondGoalExact=report.candidate.steps.Count>1&&report.candidate.steps[1].accepted&&report.candidate.steps[1].violets==57;
                report.thirdGoalExact=report.candidate.steps.Count>2&&report.candidate.steps[2].accepted&&report.candidate.steps[2].violets==56;
                report.fourthGoalExact=report.candidate.steps.Count>3&&report.candidate.steps[3].accepted&&report.candidate.steps[3].violets==53;
                if(!report.firstRefillExact||!report.secondGoalExact||!report.thirdGoalExact||!report.fourthGoalExact)
                    throw new InvalidOperationException("Chosen candidate seed no longer matches the first settled board and four observed counters");
                // Refill seeds are not evidence of the reference RNG. This is a bounded
                // diagnostic for where the existing generator can replay the inputs.
                for(int seed=1;seed<=256;seed++){
                    var trial=Play(level,seed);report.seedsChecked++;
                    if(trial.steps.Count>=2&&trial.steps[1].accepted&&trial.steps[1].violets==57){
                        report.seedsMatchingFirstTwo++;
                        if(trial.steps.Count>=7&&trial.steps[6].accepted&&trial.steps[6].violets==28)report.seedsMatchingFirstSeven++;
                    }
                }
                for(int seed=1;seed<=16384;seed++){
                    var board=new BoardModel(level,(uint)seed);var first=Apply(board,Actions[0]);report.refillSeedsChecked++;
                    if(first==null||!first.accepted||board.Goals["violet"]!=60||!FirstRefillMatches(board))continue;
                    report.matchingFirstRefill++;
                    if(report.firstRefillSeeds.Count<16){report.firstRefillSeeds.Add(seed);report.firstRefillTrials.Add(Play(level,seed));}
                }
                report.status="TRACE_RECORDED";
            }catch(Exception error){report.status="TRACE_FAILED";report.error=error.ToString();}
            var output=Environment.GetEnvironmentVariable("HOTR_VIOLET262_OUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"VioletReferenceTrace_Checks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
