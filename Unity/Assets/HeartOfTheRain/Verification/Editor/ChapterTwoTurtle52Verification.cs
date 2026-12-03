#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle52Verification
    {
        [Serializable] sealed class BaselineReport {public string status="RUNNING",error="",unity,level51SHA256,level52SHA256;public int checks,legacy52Commands,approved51Commands;}
        static BaselineReport baseline;
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        public static string ReviewRoot=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level52Review");
        static string Draft(int number)=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L"+number.ToString("D3")+".json");
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static void BaselineNeed(bool value,string detail){baseline.checks++;if(!value)throw new InvalidOperationException(detail);}
        static void BaselineRoute(LevelData definition,CampaignReplay route,bool approved){
            var model=new BoardModel(definition,(uint)route.seed);model.ValidateCampaignOpening();
            foreach(var move in route.actions){var checkpoint=model.Checkpoint();var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));BaselineNeed(JsonUtility.ToJson(checkpoint)==JsonUtility.ToJson(restored.Checkpoint()),"Baseline checkpoint/RNG changed.");model=restored;BaselineNeed(CampaignReplayRules.Apply(model,move,out var turn,out var error),error);if(approved)baseline.approved51Commands++;else baseline.legacy52Commands++;var compiled=BoardPlayback.Build(turn.steps,definition);BaselineNeed(compiled.Count>0,"Baseline command has no actual compiled playback.");}
            BaselineNeed(model.Status=="Won"&&model.Goals.Values.All(count=>count==0),"Baseline clear failed.");
        }
        public static void RunBaseline(){
            string output=Path.Combine(ReviewRoot,"Baseline");Directory.CreateDirectory(output);baseline=new BaselineReport{unity=Application.unityVersion};int code=1;
            try{
                baseline.level51SHA256=Hash(Draft(51));baseline.level52SHA256=Hash(Draft(52));
                BaselineNeed(baseline.level51SHA256=="68154c5a5bf09548470ad807144b0f5ed75df02aec040fc5e448a3d533565826","Approved51 definition changed.");
                BaselineNeed(baseline.level52SHA256=="b8da3511f3596d45c7c56e33888840890497ef96ceae6a033a9d5dc10d30bde6","Pre-opt-in52 definition changed.");
                var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(52)));var opening=new BoardModel(definition);opening.ValidateCampaignOpening();
                BaselineNeed(definition.globalLevel==52&&definition.turtleRollVersion==0&&definition.columns==9&&definition.rows==9&&opening.Active.Count==81&&opening.Moves==40,"Wrong legacy52 opening.");
                BaselineNeed(opening.Goals["egg"]==74&&opening.Goals["millcart"]==3&&definition.fallingEggs&&definition.initialTiles.Length==4&&definition.initialPowerUps.Length==0,"Wrong legacy52 objects or egg policy.");
                var archive=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/CheckedReplays.json")));
                BaselineRoute(definition,archive.runs.Single(route=>route.level==52),false);
                var approved=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json")));
                var level51=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(51)));foreach(var route in approved.runs)BaselineRoute(level51,route,true);
                baseline.status="PASS_LEVEL52_PRECHANGE_BASELINE";code=0;Debug.Log(baseline.status+" checks="+baseline.checks);
            }catch(Exception error){baseline.status="FAIL_LEVEL52_PRECHANGE_BASELINE";baseline.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(baseline,true));EditorApplication.Exit(code);
        }
    }
}
#endif
