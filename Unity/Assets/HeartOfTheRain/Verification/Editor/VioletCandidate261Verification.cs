#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class VioletCandidate261Verification {
        [Serializable] sealed class Report {
            public string status="INCOMPLETE",error="";
            public string scope="Native Unity Editor model and imported-art check for isolated Level 7 candidate; no active level, Android or full reference-parity claim.";
            public int activeCells,openingViolets,openingGems,afterMoves,afterViolets,afterGems;
            public int firstTurnSteps;public float firstTurnDuration;public string afterStatus;
            public bool artBound,goalIconBound,checkpointRestored,liveLevelIntact;
        }
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        public static void Run(){
            var report=new Report();
            try {
                const string candidate="Assets/HeartOfTheRain/M47/Data/Levels/C01_L007_VioletCandidate_R1.json";
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(candidate);
                Check(source!=null,"Violet candidate asset missing");
                var level=JsonUtility.FromJson<LevelData>(source.text);
                var model=new BoardModel(level);
                report.activeCells=model.Active.Count;
                report.openingViolets=model.Goals["violet"];
                report.openingGems=model.Pieces.Values.Count(p=>p.family=="gem");
                Check(level.columns==9&&level.rows==10&&model.Active.Count==90&&model.Moves==30,"Opening geometry/moves differ");
                Check(report.openingViolets==63&&report.openingGems==27,"Opening blocker/gem count differs");
                var recordedRows=new[]{"GBRRGYGYG","BGYYRBYRY","YYRBBRGYB"};
                Check(level.initialTiles.Length==27,"Recorded opening must have 27 gems");
                foreach(var gem in level.initialTiles){
                    Check(gem.y>=0&&gem.y<3&&gem.x>=0&&gem.x<9,"Gem outside recorded three-row opening");
                    char color=recordedRows[gem.y][gem.x];
                    int expected=color=='G'?1:color=='R'?2:color=='Y'?4:5;
                    Check(gem.color==expected,"Gem differs from same-attempt opening at "+gem.x+","+gem.y);
                }
                Check(model.Pieces.Values.Count(p=>p.family=="violet"&&p.hp==1)==63,"Candidate blocker HP or field differs");
                var art=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/Gameplay/Art/RevisionR2/Resources/HOTR_GameplayR2/Obstacles/Obstacle_VioletBell_R1.png");
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Check(art&&ui&&ui.boards,"Violet artwork or M48 configuration missing");
                report.goalIconBound=ui.Get("violet_1")==art&&GameplayHUD.GoalSprite("violet")=="violet_1";
                Check(report.goalIconBound,"Violet objective icon binding missing");
                using(var bank=new M46AtlasBank(ui.boards)){
                    var body=bank.Get(new DrawSprite{bank="body",key="violet_1"});
                    report.artBound=body&&body.texture.width==64&&body.texture.height==64&&Mathf.Abs(body.bounds.size.x-1)<.01f;
                    Check(report.artBound,"Violet body resource does not occupy one cell");
                }
                var turn=model.Swap(5,2,5,1);
                report.afterMoves=model.Moves;report.afterViolets=model.Goals["violet"];
                report.afterGems=model.Pieces.Values.Count(p=>p.family=="gem");
                report.firstTurnSteps=turn.steps.Count;report.firstTurnDuration=turn.steps.Sum(s=>s.duration);
                report.afterStatus=model.Status;
                Check(turn.accepted&&report.afterMoves==29&&report.afterViolets==60,"Recorded first action did not open three blockers");
                Check(Enumerable.Range(3,3).All(x=>!model.Pieces.Values.Any(p=>p.family=="violet"&&p.x==x&&p.y==3)),"Recorded first action did not open the three adjacent flower cells");
                Check(model.Pieces.Count==90&&report.afterGems>=27,"First action left an empty or unrefilled field");
                var checkpoint=model.Checkpoint();var restored=BoardModel.FromCheckpoint(level,checkpoint);
                report.checkpointRestored=JsonUtility.ToJson(model.Snapshot())==JsonUtility.ToJson(restored.Snapshot());
                Check(report.checkpointRestored,"Violet candidate checkpoint changed settled state");
                var live=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L007.json");
                Check(live!=null,"Live Level 7 missing");
                report.liveLevelIntact=JsonUtility.FromJson<LevelData>(live.text).goals.Any(g=>g.family=="violet");
                Check(report.liveLevelIntact,"Active Level 7 has not adopted Violet Bell");
                report.status="PASS_VIOLET_CANDIDATE261";
            }catch(Exception error){report.error=error.ToString();report.status="FAIL_VIOLET_CANDIDATE261";}
            var output=Environment.GetEnvironmentVariable("HOTR_VIOLET261_OUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Explicit E: output required");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"VioletCandidate_Checks.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.error==""?0:1);
        }
    }
}
#endif
