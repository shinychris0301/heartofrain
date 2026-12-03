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
    public static partial class ChapterTwoTurtle54Verification
    {
        [Serializable] sealed class BaselineRouteRow { public int level,seed,commands; public string finalFingerprint,status; }
        [Serializable] sealed class BaselineReport { public string status="RUNNING",error="",unity; public int checks; public List<BaselineRouteRow> routes=new List<BaselineRouteRow>(); }
        public static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        public static string ReviewRoot=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level54Review");
        static string Draft(int number)=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L"+number.ToString("D3")+".json");
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static BaselineReport baseline;
        static void BaselineNeed(bool value,string why){baseline.checks++;if(!value)throw new InvalidOperationException(why);}
        static string ApprovedRoutes(int number)=>number==51?"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json":$"Verification/Campaign/Chapter2Reference/Level{number}Review/Native/CurrentReplays.json";
        static void BaselineRoute(LevelData definition,CampaignReplay route)
        {
            var model=new BoardModel(definition,(uint)route.seed);model.ValidateCampaignOpening();
            foreach(var action in route.actions){
                var checkpoint=model.Checkpoint();var restored=BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));
                BaselineNeed(JsonUtility.ToJson(checkpoint)==JsonUtility.ToJson(restored.Checkpoint()),"Exact baseline checkpoint/RNG changed.");model=restored;
                BaselineNeed(CampaignReplayRules.Apply(model,action,out var turn,out string error),error);
                BaselineNeed(BoardPlayback.Build(turn.steps,definition).Count>0,"Live baseline compiler returned an empty queue.");
            }
            BaselineNeed(model.Status=="Won"&&model.Goals.Values.All(n=>n==0),"Baseline route did not clear every goal.");
            baseline.routes.Add(new BaselineRouteRow{level=route.level,seed=route.seed,commands=route.actions.Length,status=model.Status,finalFingerprint=CampaignReplayRules.Fingerprint(model)});
        }
        public static void RunBaseline()
        {
            baseline=new BaselineReport{unity=Application.unityVersion};string output=Path.Combine(ReviewRoot,"Baseline");Directory.CreateDirectory(output);int code=1;
            try{
                BaselineNeed(Application.unityVersion=="2022.3.62f3","Canonical baseline requires Unity2022.3.62f3.");
                foreach(var item in new[]{(51,"68154c5a5bf09548470ad807144b0f5ed75df02aec040fc5e448a3d533565826"),(52,"4a7eca98c3deb8a9be07e32a52c837c00103ee10fd2d43a359d5635e2d998871"),(53,"c09b0910c12deeab2178630650b313a35a37f214f12e6078fb663d331aa29ea0"),(54,"43cd4e728dd84bf3c817549565a0d4bbbba46767fed6761adb53b4bec098f112")})
                    BaselineNeed(Hash(Draft(item.Item1))==item.Item2,"Approved/pre-change definition bytes changed: "+item.Item1);
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(54)));var opening=new BoardModel(level);opening.ValidateCampaignOpening();
                BaselineNeed(level.globalLevel==54&&level.turtleRollVersion==0&&level.columns==8&&level.rows==10&&opening.Active.Count==76&&opening.Moves==18,"Wrong untouched54 geometry/budget.");
                BaselineNeed(level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==8&&level.obstacles.Count(o=>o.family=="millcart")==4&&level.initialTiles.Length==40&&level.initialPowerUps.Length==0&&opening.Goals["rainlight"]==32&&opening.Goals["millcart"]==4,"Untouched54 object/color counts changed.");
                var retained=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/CheckedReplays.json")));
                BaselineRoute(level,retained.runs.Single(r=>r.level==54));
                foreach(int number in new[]{51,52,53}){
                    var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,ApprovedRoutes(number))));
                    var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(number)));foreach(var route in routes.runs)BaselineRoute(definition,route);
                }
                baseline.status="PASS_LEVEL54_UNTOUCHED_AND_APPROVED51_53_BASELINE";code=0;Debug.Log(baseline.status+" checks="+baseline.checks);
            }catch(Exception error){baseline.status="FAIL_LEVEL54_UNTOUCHED_AND_APPROVED51_53_BASELINE";baseline.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(baseline,true));EditorApplication.Exit(code);
        }
    }
}
#endif
