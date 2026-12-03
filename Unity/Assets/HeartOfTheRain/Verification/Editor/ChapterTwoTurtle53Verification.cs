#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle53Verification
    {
        [Serializable] sealed class BaselineRouteRow {public int level,seed,commands;public string finalFingerprint,status;}
        [Serializable] sealed class BaselineReport {public string status="RUNNING",error="",unity;public int checks;public List<BaselineRouteRow> routes=new List<BaselineRouteRow>();}
        public static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        public static string ReviewRoot=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level53Review");
        static string Draft(int number)=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L"+number.ToString("D3")+".json");
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static BaselineReport baseline;
        static void BaselineNeed(bool value,string message){baseline.checks++;if(!value)throw new InvalidOperationException(message);}
        static void BaselineRoute(LevelData definition,CampaignReplay route)
        {
            var model=new BoardModel(definition,(uint)route.seed);model.ValidateCampaignOpening();
            foreach(var action in route.actions){
                var checkpoint=model.Checkpoint();var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));
                BaselineNeed(JsonUtility.ToJson(checkpoint)==JsonUtility.ToJson(restored.Checkpoint()),"Baseline exact checkpoint/RNG changed.");model=restored;
                BaselineNeed(CampaignReplayRules.Apply(model,action,out var turn,out string error),error);
                BaselineNeed(BoardPlayback.Build(turn.steps,definition).Count>0,"Baseline live compiler returned an empty command.");
            }
            BaselineNeed(model.Status=="Won"&&model.Goals.Values.All(n=>n==0),"Baseline route did not clear all goals.");
            baseline.routes.Add(new BaselineRouteRow{level=route.level,seed=route.seed,commands=route.actions.Length,status=model.Status,finalFingerprint=CampaignReplayRules.Fingerprint(model)});
        }
        public static void RunBaseline()
        {
            baseline=new BaselineReport{unity=Application.unityVersion};string output=Path.Combine(ReviewRoot,"Baseline");Directory.CreateDirectory(output);int code=1;
            try{
                BaselineNeed(Application.unityVersion=="2022.3.62f3","Canonical baseline requires the reviewed Unity2022 engine.");
                BaselineNeed(Hash(Draft(51))=="68154c5a5bf09548470ad807144b0f5ed75df02aec040fc5e448a3d533565826","Approved51 definition changed.");
                BaselineNeed(Hash(Draft(52))=="4a7eca98c3deb8a9be07e32a52c837c00103ee10fd2d43a359d5635e2d998871","Approved52 definition changed.");
                BaselineNeed(Hash(Draft(53))=="6b85cf2af6860a69504ee229e9c8d4425565e51db21fac00e57e2769fb6c0c5e","Pre-opt-in53 definition changed.");
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(53)));var opening=new BoardModel(level);opening.ValidateCampaignOpening();
                BaselineNeed(level.globalLevel==53&&level.turtleRollVersion==0&&level.columns==9&&level.rows==11&&opening.Active.Count==93&&opening.Moves==18,"Wrong pre-opt-in53 geometry/budget.");
                BaselineNeed(level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==48&&level.obstacles.Count(o=>o.family=="crate"&&o.hp==3)==21&&level.obstacles.Count(o=>o.family=="millcart")==3&&level.initialTiles.Length==21&&level.initialPowerUps.Length==0,"Pre-opt-in53 object/color counts or crate tier changed.");
                var retained=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/CheckedReplays.json")));
                BaselineRoute(level,retained.runs.Single(r=>r.level==53));
                foreach(int approved in new[]{51,52}){
                    string path=approved==51?"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json":"Verification/Campaign/Chapter2Reference/Level52Review/Native/CurrentReplays.json";
                    var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,path)));var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(approved)));
                    foreach(var route in routes.runs)BaselineRoute(definition,route);
                }
                baseline.status="PASS_LEVEL53_PRECHANGE_APPROVED51_52_BASELINE";code=0;Debug.Log(baseline.status+" checks="+baseline.checks);
            }catch(Exception error){baseline.status="FAIL_LEVEL53_PRECHANGE_APPROVED51_52_BASELINE";baseline.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(baseline,true));EditorApplication.Exit(code);
        }
    }
}
#endif
