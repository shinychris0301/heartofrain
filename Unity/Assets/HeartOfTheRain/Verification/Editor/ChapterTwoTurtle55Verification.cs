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
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] sealed class BaselineRouteRow { public int level,seed,commands; public string finalFingerprint,status; }
        [Serializable] sealed class BaselineOpening { public int seed,liveTurtles,deferredTurtles,eggs,coins,crates; public string fingerprint,checkpointSHA256; }
        [Serializable] sealed class BaselineReport {
            public string status="RUNNING",error="",unity,definitionSHA256;
            public int checks,approvedCommands;
            public string scope="Actual canonical Unity model/compiler baseline before Level55 production mutations. The existing unknown opening color and reconstructed payload cells are retained, not newly source-qualified. No Android, physical-device, human-balance or owner-approval claim.";
            public List<BaselineRouteRow> routes=new List<BaselineRouteRow>();
            public List<BaselineOpening> openings=new List<BaselineOpening>();
        }
        public static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        public static string ReviewRoot=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level55Review");
        static string Draft(int number)=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L"+number.ToString("D3")+".json");
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static string TextHash(string value){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();}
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
                if(definition.globalLevel<55)baseline.approvedCommands++;
            }
            BaselineNeed(model.Status=="Won"&&model.Goals.Values.All(n=>n==0),"Baseline route did not clear every goal.");
            baseline.routes.Add(new BaselineRouteRow{level=route.level,seed=route.seed,commands=route.actions.Length,status=model.Status,finalFingerprint=CampaignReplayRules.Fingerprint(model)});
        }
        static void UntouchedOpening(LevelData level,int seed)
        {
            var board=new BoardModel(level,(uint)seed);board.ValidateCampaignOpening();
            BaselineNeed(board.Active.Count==90&&board.Moves==21&&board.Pieces.Count==90,"Untouched55 geometry or occupancy changed.");
            BaselineNeed(board.Pieces.Values.Count(p=>p.family=="referencevault")==30&&board.Pieces.Values.Count(p=>p.family=="referencevault"&&p.IsAnchor)==1,"Vault must own all thirty covered cells.");
            BaselineNeed(board.Pieces.Values.Count(p=>p.family=="egg"&&p.hp==1)==44&&board.Pieces.Values.Count(p=>p.family=="gem")==16,"Opening eggs/ordinary tiles changed.");
            BaselineNeed(!board.Pieces.Values.Any(p=>p.family=="millcart"||p.family=="crate"||p.family=="coin"||p.family=="power"),"Payload or a starter appeared before the vault opened.");
            BaselineNeed(board.Goals["coin"]==18&&board.Goals["crate"]==10&&board.Goals["egg"]==44&&board.Goals["millcart"]==2,"Deferred payload goals changed.");
            var checkpoint=JsonUtility.ToJson(board.Checkpoint());var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(checkpoint));
            BaselineNeed(checkpoint==JsonUtility.ToJson(restored.Checkpoint()),"Hidden payload checkpoint/RNG changed.");
            var rejected=board.Swap(5,9,6,9);
            BaselineNeed(!rejected.accepted&&JsonUtility.ToJson(board.Checkpoint())==checkpoint,"Same-Drop rejected swap changed checkpoint/RNG/cost.");
            baseline.openings.Add(new BaselineOpening{seed=seed,liveTurtles=0,deferredTurtles=2,eggs=44,coins=18,crates=10,fingerprint=CampaignReplayRules.Fingerprint(board),checkpointSHA256=TextHash(checkpoint)});
        }
        public static void RunBaseline()
        {
            baseline=new BaselineReport{unity=Application.unityVersion,definitionSHA256=Hash(Draft(55))};string output=Path.Combine(ReviewRoot,"Baseline");Directory.CreateDirectory(output);int code=1;
            try{
                BaselineNeed(Application.unityVersion=="2022.3.62f3","Canonical baseline requires Unity2022.3.62f3.");
                foreach(var item in new[]{(51,"68154c5a5bf09548470ad807144b0f5ed75df02aec040fc5e448a3d533565826"),(52,"4a7eca98c3deb8a9be07e32a52c837c00103ee10fd2d43a359d5635e2d998871"),(53,"c09b0910c12deeab2178630650b313a35a37f214f12e6078fb663d331aa29ea0"),(54,"284971dc3f400ac01bcf414e45e7901b9d6edf5d553db8e311194c22367472e8"),(55,"32cbe64a553e87895a4b26d320c064da185a1bb5e9e1ee2d02de5f5962b78650")})
                    BaselineNeed(Hash(Draft(item.Item1))==item.Item2,"Approved/pre-change definition bytes changed: "+item.Item1);
                BaselineNeed(Hash(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L055.json"))==baseline.definitionSHA256,"Untouched live/draft55 differ.");
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(55)));
                BaselineNeed(level.globalLevel==55&&level.turtleRollVersion==0&&level.columns==9&&level.rows==10&&level.initialPowerUps.Length==0,"Wrong untouched55 scope.");
                BaselineNeed(level.referenceVault.payload.Length==30&&level.referenceVault.payload.Count(p=>p.family=="millcart"&&p.hp==1)==2&&level.referenceVault.payload.Count(p=>p.family=="crate"&&p.hp==3)==10&&level.referenceVault.payload.Count(p=>p.family=="coin"&&p.hp==1)==18,"Untouched authored payload changed.");
                foreach(int seed in new[]{67335,167354,267368})UntouchedOpening(level,seed);
                var retained=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/CheckedReplays.json")));
                BaselineRoute(level,retained.runs.Single(r=>r.level==55));
                foreach(int number in new[]{51,52,53,54}){
                    var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,ApprovedRoutes(number))));
                    var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(number)));foreach(var route in routes.runs)BaselineRoute(definition,route);
                }
                // Doc 486: re-recorded 51-54 routes total 74 commands (was 75).
                BaselineNeed(baseline.routes.Count(r=>r.level<55)==12&&baseline.approvedCommands==74,"All twelve approved51-54 routes/74commands are required.");
                BaselineNeed(Hash(Draft(55))==baseline.definitionSHA256,"Definition changed while untouched baseline was running.");
                baseline.status="PASS_LEVEL55_UNTOUCHED_AND_APPROVED51_54_BASELINE";code=0;Debug.Log(baseline.status+" checks="+baseline.checks);
            }catch(Exception error){baseline.status="FAIL_LEVEL55_UNTOUCHED_AND_APPROVED51_54_BASELINE";baseline.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(baseline,true));EditorApplication.Exit(code);
        }
    }
}
#endif
