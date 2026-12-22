#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string TenMotionFlag="HOTR_CHAPTER10_RECORD_MOTION";

        [InitializeOnLoadMethod]
        static void ResumeChapterTenMotion()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(TenMotionFlag)=="1")
                capture=ChapterTenMotionScreens();
        }

        public static void CaptureChapterTenMotion()
        {
            Environment.SetEnvironmentVariable(TenMotionFlag,"1");
            capture=ChapterTenMotionScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterTenMotionScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground=true;
            var game=new GameObject("Chapter 10 motion capture").AddComponent<GameplayScreen>();
            game.uiAssets=ChapterThreeAssets().gameplay;
            game.initialLevel=451;
            game.showLevelIntro=false;
            game.HintsEnabled=false;
            game.ReviewInputBlocked=true;
            game.DeferTerminalPresentation=true;
            while (!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                yield return null;

            // Choose the first qualifying action in the published primary route.
            // Verify its live phase as well as the raw turn used to find it.
            foreach (var clip in new[] {
                (level:451,name:"Egg",seconds:1.04f),
                (level:451,name:"Change",seconds:.67f),
                (level:452,name:"Bridge",seconds:1.29f)
            })
            foreach (bool reduced in new[]{ false,true })
            {
                float? When(BoardStep step)
                {
                    if (clip.name=="Change") return step.kind=="coopShift" ? 0f : (float?)null;
                    if (clip.name=="Bridge")
                        return step.removed.FirstOrDefault(r=>r.piece.family=="coop")?.time;
                    return step.collections.Where(c=>c.family=="goldenegg").OrderBy(c=>c.launch).FirstOrDefault()?.launch;
                }
                bool sampled=false;
                void Check(BoardStep step)
                {
                    if (sampled || !When(step).HasValue) return;
                    ValidateCoopMotion(game.Model.Level,step,reduced,clip.name);
                    sampled=true;
                }
                game.StepStarted+=Check;
                try
                {
                    var record=RecordCampaignClip(game,clip.level,clip.name,When,clip.seconds,reduced,10,leadFrames:5);
                    while (record.MoveNext()) yield return null;
                }
                finally { game.StepStarted-=Check; }
                Require(sampled,"No live contact sampled for "+clip.name);
            }
            foreach (bool reduced in new[]{ false,true })
            {
                var record=RecordCampaignClip(game,500,"Reward",
                    s=>s.collections.Find(c=>c.family==BoardModel.RewardCoin)?.launch,
                    1.4f,reduced,10,leadFrames:5);
                while (record.MoveNext()) yield return null;
            }
            Debug.Log("CHAPTER10_CAMPAIGN_MOTION_OK");
        }

        static void ValidateCoopMotion(LevelData level, BoardStep step, bool reduced, string effect)
        {
            var view = new BoardPresentation { columns=level.columns, rows=level.rows, StrongObstacleFeedback=true };
            view.ConfigureChapterNine(level);
            var target = new Vector2((level.columns-1)*.5f,level.rows+1.6f);
            view.goalTargets["goldenegg"] = target;
            typeof(BoardPresentation).GetField("ChapterFourReducedMotion",BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(view,reduced);
            view.Add(step,0);

            DrawSprite[] At(float t,bool settled=false)
            {
                var sprites=view.SampleLive(settled ? null : step,step.after,t,0);
                Require(sprites.All(s=>float.IsFinite(s.x+s.y+s.sx+s.sy+s.angle+s.alpha)),"Non-finite coop pose.");
                return sprites.Where(s=>s.alpha>.01f).Select(s=>s.Copy()).ToArray();
            }

            var houses=step.before.pieces.Where(p=>p.family=="coop").ToArray();
            if (effect=="Change")
            {
                var before=houses.Where(p=>p.occupied).Select(p=>(p.x,p.y)).ToArray();
                var after=step.after.pieces.Where(p=>p.family=="coop" && p.occupied).Select(p=>(p.x,p.y)).ToArray();
                void CheckBank(float t,(int x,int y)[] bank)
                {
                    var poses=At(t);
                    var birds=poses.Where(s=>s.key=="hen").ToArray();
                    Require(poses.Count(s=>s.key=="coop")==20 && birds.Length==10 &&
                        bank.All(p=>birds.Any(b=>Mathf.Abs(b.x-p.x)<.01f && Mathf.Abs(b.y-p.y)<.06f)),
                        "The visible hens do not match the occupied bank.");
                }
                CheckBank(0,before);
                CheckBank(step.duration,after);
                Require(!before.Intersect(after).Any() && At(step.duration*.5f).Any(s=>s.key=="hen" && s.alpha<.99f),
                    "Expected the upper and lower banks to exchange occupants gradually.");
            }
            else if (effect=="Egg")
            {
                var egg=step.collections.Where(c=>c.family=="goldenegg").OrderBy(c=>c.launch).First();
                var t=egg.launch;
                var hit=At(t+.09f);
                Require(hit.Any(s=>s.key=="feather") && hit.Any(s=>s.key=="coopStraw") &&
                    hit.Any(s=>s.key=="goldenegg" && s.uiOverlay &&
                        Vector2.Distance(new Vector2(s.x,s.y),new Vector2(egg.x,egg.y))<1.1f),
                    "Missing hen response or egg at the collection source.");
                var landing=At(egg.arrival-.008f);
                Require(landing.Any(s=>s.key=="goldenegg" && s.uiOverlay &&
                    Vector2.Distance(new Vector2(s.x,s.y),target)<.13f),"An egg missed its goal.");
                if (!reduced)
                    Require(hit.Any(s=>s.key=="hen" && Mathf.Abs(s.x-egg.x)<.12f && s.y>egg.y+.06f && s.y<egg.y+.5f),
                        "An egg-producing hen did not spring up at contact.");
            }
            else
            {
                var retire=step.removed.Where(r=>r.piece.family=="coop").ToArray();
                Require(retire.Length==18 && step.after.pieces.All(p=>p.family!="coop"),
                    "Both level 452 bridges must open together.");
                float last=retire.Max(r=>r.time);
                var debris=At(last+.15f,true);
                Require(debris.Count(d=>d.key=="coopRoof")==18 && debris.Count(d=>d.key=="coopBeam")==36 &&
                    debris.Any(d=>d.key=="coopStraw") && debris.Any(d=>d.key=="feather"),
                    "The opening bridges lost material as the next pieces arrived.");
                if (!reduced)
                    Require(debris.Any(d=>d.key=="coopBeam" && Mathf.Abs(d.angle)>24),
                        "Detached posts stopped before clearing their cells.");
                Require(!At(last+.95f,true).Any(d=>d.key=="coopRoof" || d.key=="coopBeam" ||
                    d.key=="coopLip" || d.key=="feather"),"The dismantled houses left stale debris.");
            }
        }
    }
}
#endif
