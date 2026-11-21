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
    // Model/checkpoint contract only. The reference spread rule and visuals are
    // still being established; the active Level 4 asset is deliberately intact.
    public static class ReferenceFloor253Verification {
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="",scope="Native Unity floor-state/checkpoint checks; no active Level 4 or Android parity claim.";
            public int playableCells,initialCovered,initialRemaining,restoredCovered,restoredRemaining;
            public int legacyCheckpointVersion,floorCheckpointVersion,rejectedTamperedStates;
            public int campaignLevels,campaignReplays;public string campaignStatus;
            public bool legacyFingerprintStable,floorFingerprintChangesWithLocation;
        }
        static void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        static void Reject(Action action,string message,Report report){
            try {action();}catch(InvalidOperationException){report.rejectedTamperedStates++;return;}
            throw new InvalidOperationException(message);
        }
        static BoardCheckpoint Copy(BoardCheckpoint checkpoint)=>JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint));
        static LevelData FloorFixture(){
            var cells=new List<Cell>();var gems=new List<GemCell>();
            for(int y=0;y<9;y++)for(int x=0;x<9;x++){
                if((x==0||x==8)&&(y==0||y==8))continue;
                cells.Add(new Cell(x,y));gems.Add(new GemCell{x=x,y=y,color=(x*2+y*3)%6});
            }
            return new LevelData{id="VERIFY_FLOOR_253",globalLevel=4,columns=9,rows=9,movesProposal=30,tileSeed=253,
                activeCells=cells.ToArray(),initialTiles=gems.ToArray(),obstacles=Array.Empty<ObstacleCell>(),
                coveredFloorCells=new[]{new Cell(4,4)},goals=new[]{new Goal{family="floor",count=76}},
                activeColors=new[]{0,1,2,3,4,5}};
        }
        public static void Run(){
            var report=new Report();
            try {
                var level=FloorFixture();var board=new BoardModel(level);
                Check(board.Active.Count==77&&board.CoveredFloor.Count==1&&board.Goals["floor"]==76,"Reference floor opening geometry");
                report.playableCells=board.Active.Count;report.initialCovered=board.CoveredFloor.Count;report.initialRemaining=board.Goals["floor"];
                var opening=board.Snapshot();Check(opening.coveredFloorCells.Length==1&&opening.coveredFloorCells[0].x==4&&opening.coveredFloorCells[0].y==4,"Snapshot seed");
                opening.coveredFloorCells[0].x=0;Check(board.CoveredFloor.Contains(board.Key(4,4)),"Snapshot must detach covered floor");
                var originalFingerprint=CampaignReplayRules.Fingerprint(board);
                var checkpoint=board.Checkpoint();report.floorCheckpointVersion=checkpoint.version;
                Check(checkpoint.version==2,"Covered floor requires checkpoint v2");
                var restored=BoardModel.FromCheckpoint(level,Copy(checkpoint));restored.Validate();
                Check(restored.CoveredFloor.SetEquals(board.CoveredFloor)&&restored.Goals["floor"]==76&&CampaignReplayRules.Fingerprint(restored)==originalFingerprint,"Floor checkpoint roundtrip");
                // Simulate a later covered state to exercise durable growth state,
                // without claiming the reference propagation rule is implemented.
                board.CoveredFloor.Add(board.Key(5,4));board.Goals["floor"]--;board.Validate();
                restored=BoardModel.FromCheckpoint(level,Copy(board.Checkpoint()));restored.Validate();
                report.restoredCovered=restored.CoveredFloor.Count;report.restoredRemaining=restored.Goals["floor"];
                Check(report.restoredCovered==2&&report.restoredRemaining==75,"Expanded covered floor roundtrip");
                var alternate=new BoardModel(level);alternate.CoveredFloor.Add(alternate.Key(3,4));alternate.Goals["floor"]--;
                Check(CampaignReplayRules.Fingerprint(board)!=CampaignReplayRules.Fingerprint(alternate),"Replay must bind covered positions");
                report.floorFingerprintChangesWithLocation=true;
                var noFloor=Copy(checkpoint);noFloor.version=1;Reject(()=>BoardModel.FromCheckpoint(level,noFloor),"v1 floor checkpoint accepted",report);
                var missing=Copy(checkpoint);missing.board.coveredFloorCells=null;Reject(()=>BoardModel.FromCheckpoint(level,missing),"Missing floor state accepted",report);
                var lostSeed=Copy(checkpoint);lostSeed.board.coveredFloorCells[0]=new Cell(5,4);Reject(()=>BoardModel.FromCheckpoint(level,lostSeed),"Lost floor seed accepted",report);
                var outside=Copy(checkpoint);outside.board.coveredFloorCells[0]=new Cell(0,0);Reject(()=>BoardModel.FromCheckpoint(level,outside),"Inactive floor cell accepted",report);
                var wrongGoal=Copy(checkpoint);wrongGoal.board.goals[0].count=75;Reject(()=>BoardModel.FromCheckpoint(level,wrongGoal),"Wrong floor goal accepted",report);
                var duplicate=Copy(board.Checkpoint());duplicate.board.coveredFloorCells[1]=new Cell(4,4);Reject(()=>BoardModel.FromCheckpoint(level,duplicate),"Duplicate floor cell accepted",report);
                var active=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels265/C01_L004.json");
                Check(active!=null,"Active legacy Level 4 missing");
                var legacy=new BoardModel(JsonUtility.FromJson<LevelData>(active.text));
                var legacyHash=CampaignReplayRules.Fingerprint(legacy);
                var legacySave=Copy(legacy.Checkpoint());report.legacyCheckpointVersion=legacySave.version;
                Check(legacySave.version==1&&(legacySave.board.coveredFloorCells==null||legacySave.board.coveredFloorCells.Length==0),"Legacy checkpoint format changed");
                var legacyReload=BoardModel.FromCheckpoint(legacy.Level,legacySave);
                report.legacyFingerprintStable=CampaignReplayRules.Fingerprint(legacyReload)==legacyHash;
                Check(report.legacyFingerprintStable,"Legacy replay fingerprint changed");
                Check(report.rejectedTamperedStates==6,"Expected six invalid-state rejections");
                var catalog=Enumerable.Range(1,50).Select(n=>{
                    var path="Assets/HeartOfTheRain/M47/Data/Levels/C01_L"+n.ToString("D3")+".json";
                    var source=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    if(source==null)throw new InvalidOperationException("Missing campaign level "+n);
                    return JsonUtility.FromJson<LevelData>(source.text);
                }).ToArray();
                var replayText=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M48/Resources/HOTR_Playtests/Campaign_Replays.json");
                Check(replayText!=null,"Campaign replay asset missing");
                var campaign=CampaignValidation.Run(catalog,JsonUtility.FromJson<CampaignReplaySet>(replayText.text));
                report.campaignLevels=campaign.levels.Count;report.campaignReplays=campaign.replays.Count;
                report.campaignStatus=campaign.status;
                Check(campaign.errors.Count==0,"Campaign regression: "+string.Join("; ",campaign.errors));
            }catch(Exception error){report.error=error.ToString();}
            report.status=report.error==""?"PASS_FLOOR_STATE253":"FAIL_FLOOR_STATE253";
            var output=Environment.GetEnvironmentVariable("HOTR_FLOOR253_OUTPUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit output required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
