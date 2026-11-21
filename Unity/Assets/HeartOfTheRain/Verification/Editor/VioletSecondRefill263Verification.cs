#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    // Isolates the effect of the eight observed second-refill color differences.
    // Model mutation here is test-only; no runtime refill rule is changed.
    public static class VioletSecondRefill263Verification {
        [Serializable] sealed class Phase {public string kind;public int afterViolets,removedViolets,createdPowers;}
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity Editor counterfactual on isolated Violet candidate; not reference RNG or Android parity.";
            public int secondMoves,secondViolets,correctedGemCells,referenceThirdViolets=56;
            public int historicalSeed=5202;
            public int baselineThirdMoves,baselineThirdViolets,counterfactualThirdMoves,counterfactualThirdViolets;
            public bool baselineThirdAccepted,counterfactualThirdAccepted,counterfactualFourthAccepted;
            public List<Phase> baselinePhases=new List<Phase>(),counterfactualPhases=new List<Phase>();
        }
        static readonly string[] ReferenceSecondRows={"GBGRGYGYG","BGRYRRYRY","RYYBYGGYB","BRGGBYVVV"}; // y=0..3
        static int Color(char value)=>value=='G'?1:value=='R'?2:value=='Y'?4:value=='B'?5:0;
        static void Need(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}
        static List<Phase> Phases(TurnResult result){
            return result.steps.Select(step=>new Phase{kind=step.kind,
                afterViolets=step.after.goals.First(goal=>goal.family=="violet").count,
                removedViolets=step.removed.Count(item=>item.piece.family=="violet"),
                createdPowers=step.created.Count(piece=>piece.family=="power")}).ToList();
        }
        public static void Run(){
            var report=new Report();
            try {
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L007_VioletCandidate_R1.json");
                Need(source!=null,"Violet candidate missing");var level=JsonUtility.FromJson<LevelData>(source.text);
                var board=new BoardModel(level,(uint)report.historicalSeed);
                Need(board.Swap(5,2,5,1).accepted&&board.Swap(2,2,2,1).accepted,"Recorded first two swaps rejected");
                report.secondMoves=board.Moves;report.secondViolets=board.Goals["violet"];
                Need(report.secondMoves==28&&report.secondViolets==57,"Second counter differs from reference");
                var counterfactual=BoardModel.FromCheckpoint(level,board.Checkpoint());
                for(int y=0;y<4;y++)for(int x=0;x<9;x++){
                    char target=ReferenceSecondRows[y][x];var piece=counterfactual.At(x,y);
                    if(target=='V'){Need(piece!=null&&piece.family=="violet","Reference flower geometry differs at "+x+","+y);continue;}
                    Need(piece!=null&&piece.family=="gem","Reference gem geometry differs at "+x+","+y);
                    int expected=Color(target);Need(expected!=0,"Unrecognized reference color");
                    if(piece.color!=expected){piece.color=expected;report.correctedGemCells++;}
                }
                Need(report.correctedGemCells==8,"Expected eight localized second-refill differences");
                counterfactual.Validate();
                var baselineThird=board.Swap(6,1,7,1);
                report.baselineThirdAccepted=baselineThird.accepted;report.baselineThirdMoves=board.Moves;report.baselineThirdViolets=board.Goals["violet"];
                report.baselinePhases=Phases(baselineThird);
                Need(report.baselineThirdAccepted&&report.baselineThirdMoves==27&&report.baselineThirdViolets==46,"Baseline third result changed");
                var correctedThird=counterfactual.Swap(6,1,7,1);
                report.counterfactualThirdAccepted=correctedThird.accepted;report.counterfactualThirdMoves=counterfactual.Moves;
                report.counterfactualThirdViolets=counterfactual.Goals["violet"];
                if(report.counterfactualThirdAccepted)report.counterfactualPhases=Phases(correctedThird);
                if(report.counterfactualThirdAccepted&&counterfactual.Status=="Playing")report.counterfactualFourthAccepted=counterfactual.Swap(7,2,8,2).accepted;
                report.status="PASS_COUNTERFACTUAL_RECORDED";
            }catch(Exception error){report.status="FAIL_COUNTERFACTUAL";report.error=error.ToString();}
            var output=Environment.GetEnvironmentVariable("HOTR_VIOLET263_OUT");Need(!string.IsNullOrEmpty(output),"Explicit E: output required");
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"VioletSecondRefill_Counterfactual.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
