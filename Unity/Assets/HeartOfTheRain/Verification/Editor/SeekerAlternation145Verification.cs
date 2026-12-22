#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;

namespace HeartOfTheRain.Verification {
    public static class SeekerAlternation145Verification {
        [Serializable] sealed class Report {
            public string status,detail; public int checks,first,second,third,checkpointBirths,levelsChecked;
        }
        public static void Run() {
            var report=new Report();
            try {
                var level=M70R2Fixtures.Match(11);
                var board=new BoardModel(level);
                var first=board.Swap(5,4,4,4);
                Check(first.accepted,"First square swap rejected",report);
                report.first=CreatedSeeker(first);
                Check(report.first==11,"First square did not create Rain Seeker",report);
                var checkpoint=board.Checkpoint();report.checkpointBirths=checkpoint.seekerBirthCount;
                Check(report.checkpointBirths==1,"Seeker sequence missing from checkpoint",report);
                var restored=BoardModel.FromCheckpoint(level,checkpoint);
                var mixed=BoardModel.FromCheckpoint(level,checkpoint);
                PrepareNextSquare(mixed);
                Check(mixed.InjectReviewPower(squareX+1,squareY+1,4),"Mixed-swap Rocket fixture invalid",report);
                int mixedBirthId=mixed.At(squareX+2,squareY+1).id;
                var mixedTurn=mixed.Swap(squareX+2,squareY+1,squareX+1,squareY+1);
                var mixedBirth=mixedTurn.steps.Where(s=>s.kind=="match").SelectMany(s=>s.created).Single(p=>p.id==mixedBirthId);
                Check(mixedTurn.accepted&&mixedBirth.power==16,"Mixed power swap did not create Golden Seeker",report);
                Check(mixed.Pieces.Values.Any(p=>p.id==mixedBirthId&&p.family=="power"&&p.power==16),"Source Rocket consumed the newborn Golden Seeker",report);
                PrepareNextSquare(board);PrepareNextSquare(restored);
                var second=board.Swap(squareX+1,squareY+1,squareX+2,squareY+1);
                var replay=restored.Swap(squareX+1,squareY+1,squareX+2,squareY+1);
                Check(second.accepted&&replay.accepted,"Second square swap rejected",report);
                report.second=CreatedSeeker(second);
                Check(report.second==16&&CreatedSeeker(replay)==16,"Second square did not create Golden Seeker after restore",report);
                Check(JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(restored.Checkpoint()),"Restored board diverged after Golden creation",report);
                var created=second.steps.SelectMany(s=>s.created).Single(p=>p.power==16);
                Check(BoardPresentation.PowerAtlas(created.power)==40&&BoardPresentation.CreationClip(40)=="GS_Create","Golden creation clip is not bound",report);
                var live=board.Pieces.Values.Single(p=>p.id==created.id);
                var activated=board.Tap(live.x,live.y);
                Check(activated.accepted&&activated.steps.Any(s=>s.kind=="power"&&s.powerPlan!=null&&s.powerPlan.kind==16&&s.powerPlan.flights!=null&&s.powerPlan.flights.Length==2),"Golden did not activate its two flights",report);
                var thirdBoard=BoardModel.FromCheckpoint(level,restored.Checkpoint());
                PrepareNextSquare(thirdBoard);
                var third=thirdBoard.Swap(squareX+1,squareY+1,squareX+2,squareY+1);
                report.third=CreatedSeeker(third);
                Check(third.accepted&&report.third==11,"Third square did not return to Rain Seeker",report);
                Check(thirdBoard.Checkpoint().seekerBirthCount==3,"Three births did not advance sequence exactly three times",report);
                var goldenPair=new BoardModel(level);
                Check(goldenPair.InjectReviewPower(3,4,16)&&goldenPair.InjectReviewPower(4,4,16),"Golden pair fixture invalid",report);
                var combined=goldenPair.Swap(3,4,4,4);
                var pairPlan=combined.steps.FirstOrDefault(s=>s.powerPlan!=null)?.powerPlan;
                Check(combined.accepted&&pairPlan?.kind==BoardModel.DoubleGoldenSeekerCombo&&pairPlan.createdSeekers==5&&
                    pairPlan.flights.Length==5&&pairPlan.flights.All(f=>f.golden),"Two Golden Seekers launch five Golden children",report);
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(ui!=null&&ui.boards!=null&&ui.boards.levels.Length>=50,"Authored Chapter 1 boards missing",report);
                foreach(var source in ui.boards.levels.Take(50)) {
                    var campaign=new BoardModel(JsonUtility.FromJson<LevelData>(source.text));
                    TurnResult result;
                    if(campaign.OpeningHammerPending)
                        result=campaign.UseFreeOpeningHammer(campaign.Level.freeOpeningHammerX,campaign.Level.freeOpeningHammerY);
                    else if(campaign.OpeningRamPending)result=campaign.UseFreeOpeningRam();
                    else if(campaign.OpeningAxePending)result=campaign.UseFreeOpeningAxe();
                    else if(campaign.OpeningAtlasPending)result=campaign.UseFreeOpeningAtlas();
                    else {
                        var swap=campaign.LegalSwaps().FirstOrDefault(pair=>!campaign.LaserOpeningPending442||
                            campaign.IsLaserOpeningSwap442(pair[0].x,pair[0].y,pair[1].x,pair[1].y));
                        if(swap!=null)result=campaign.Swap(swap[0].x,swap[0].y,swap[1].x,swap[1].y);
                        else {
                            var power=campaign.Pieces.Values.FirstOrDefault(piece=>piece.family=="power");
                            Check(power!=null,"No allowed opening action on "+campaign.Level.id,report);
                            result=campaign.Tap(power.x,power.y);
                        }
                    }
                    Check(result.accepted&&campaign.Status!="Resolution limit"&&campaign.Status!="Engine fault","Authored board did not settle "+campaign.Level.id,report);
                    campaign.Validate();report.levelsChecked++;
                }
                report.status="PASS_NATIVE_SEEKER_ALTERNATION145";
            } catch(Exception error) {report.status="FAIL_NATIVE_SEEKER_ALTERNATION145";report.detail=error.ToString();}
            var folder=Environment.GetEnvironmentVariable("HOTR_SEEKER145_OUT")??"../Verification/Evidence/SeekerAlternation";
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"Native.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.status.StartsWith("PASS")?0:1);
        }
        static int squareX,squareY;
        static void Check(bool valid,string label,Report report) {report.checks++;if(!valid)throw new InvalidOperationException(label);}
        static int CreatedSeeker(TurnResult turn) {
            var births=turn.steps.Where(s=>s.kind=="match").SelectMany(s=>s.created).Where(p=>p.power==11||p.power==16).ToArray();
            if(births.Length!=1)throw new InvalidOperationException("Expected one square-created Seeker, found "+births.Length);
            return births[0].power;
        }
        static void PrepareNextSquare(BoardModel board) {
            foreach(var p in board.Pieces.Values.Where(p=>p.family=="gem"))p.color=(p.x+2*p.y)%6;
            for(int y=1;y<board.Level.rows-2;y++)for(int x=1;x<board.Level.columns-3;x++) {
                if(!new[]{board.At(x,y),board.At(x+1,y),board.At(x,y+1),board.At(x+1,y+1),board.At(x+2,y+1)}.All(p=>p!=null&&p.family=="gem"))continue;
                squareX=x;squareY=y;
                board.At(x,y).color=0;board.At(x+1,y).color=0;
                board.At(x,y+1).color=0;board.At(x+1,y+1).color=5;board.At(x+2,y+1).color=0;
                var left=board.At(x-1,y+1);if(left!=null&&left.family=="gem")left.color=2;
                var right=board.At(x+3,y+1);if(right!=null&&right.family=="gem")right.color=3;
                board.Validate();return;
            }
            throw new InvalidOperationException("No second square fixture on settled board");
        }
    }
}
#endif
