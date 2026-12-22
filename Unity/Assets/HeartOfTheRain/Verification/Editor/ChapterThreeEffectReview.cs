#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        static void CheckMaterialImpact(BoardStep step,Damage damage)
        {
            string material = damage.family == "sculpture" ? "sandstone" : "pod";
            var sampler=new BoardPresentation();
            sampler.Add(step,0);
            float at=damage.time+(damage.family=="launcher" && damage.afterHP==0?.39f:.14f);
            DrawSprite[] Chips(float time) => sampler.Sample(step,step.before,time,0)
                .Where(d => d.order >= 46 && d.order <= 47 && (damage.family == "coil" ?
                    d.bank == "body" && d.key == "tile5" : d.bank == "chapterCut" && d.key.StartsWith(material))).ToArray();
            var first=Chips(at);
            var later=Chips(at+.08f);
            int minimum = damage.family == "coil" ? 5 : damage.family == "launcher" && damage.afterHP > 0 ? 6 : 3;
            Require(first.Length>=minimum && later.Length>=minimum && first.Any(d=>d.alpha>.8f && d.sx>.16f),
                "Missing visible material chips for "+damage.family);
            Require(Math.Abs(first[0].angle-later[0].angle)>2 && Math.Abs(first[0].y-later[0].y)+
                Math.Abs(first[0].x-later[0].x)>.03f,"Static debris for "+damage.family);
        }

        static void CheckEmissionReceipts(BoardModel model,TurnResult result)
        {
            var raw=result.steps.Where(s=>s.emissions!=null).ToArray();
            if(raw.Length==0)return;
            var compiled=BoardPlayback.Build(result.steps,model.Level);
            int count=0;
            foreach(var s in raw)
            {
                var art = new BoardPresentation();
                art.Add(s, 0);
                foreach(var e in s.emissions)
                {
                    count++;
                    Require(e.launch<e.arrival && s.damage.Any(d=>d.id==e.sourceId),"No source contact for flight");
                    if(e.payload==ChapterPayload.Pod)
                        Require(s.obstacleContacts.Any(c=>c.x==e.x && c.y==e.y && Math.Abs(c.time-e.arrival)<.0001f &&
                            c.activation.EndsWith("/pod/"+e.sourceId+"/"+e.socket)),"Pod landed away from its actual damage");
                    else
                        Require(s.created.Any(p=>p.id==e.targetId && p.x==e.x && p.y==e.y),"Flight missed its newborn tile");
                    string fragments=e.payload==ChapterPayload.Pod?"pod":e.payload==ChapterPayload.Volt?"volt":"jewel";
                    var landed=art.Sample(s,s.before,e.arrival+.12f,0);
                    Require(landed.Count(d=>d.bank=="chapterCut" && d.key.StartsWith(fragments,StringComparison.Ordinal) &&
                        d.order>=46&&d.order<=47&&d.alpha>.8f&&(d.x-e.x)*(d.x-e.x)+(d.y-e.y)*(d.y-e.y)<1.9f)>=5,
                        "Chapter payload reached its destination without visible material fragments");
                }
            }
            Require(compiled.Sum(s=>s.emissions?.Count??0)==count,"Compiler dropped or duplicated a flight");
            foreach(var s in compiled.Where(s=>s.emissions!=null))
            {
                foreach(var e in s.emissions)
                {
                    Require(s.duration>=e.arrival && BoardPlayback.InputStableAt(s)>=e.arrival,"Input overtook a payload");
                    if(e.payload==ChapterPayload.Pod)continue;
                    var move=s.motion.FirstOrDefault(m=>m.id==e.targetId);
                    Require(move==null || move.delay>=e.arrival-.001f,"Gravity moved the destination before arrival");
                    if(e.payload==ChapterPayload.Seeker)
                    {
                        var activation=s.playbackTracks?.FirstOrDefault(t=>t.step.removed.Any(r=>r.cause=="source" && r.piece.id==e.targetId));
                        Require(activation==null || activation.start>=e.arrival-.001f,"Seeker activated before release");
                    }
                    if(e.payload==ChapterPayload.Volt)
                    {
                        var pose=new BoardPresentation();
                        pose.Add(s,0);
                        var before=pose.Sample(s,s.before,e.arrival-.015f,0);
                        Require(!before.Any(d=>d.order==10 && d.key=="volt" && d.pieceId==e.targetId),"Destination appeared before impact");
                        var landed=pose.Sample(s,s.before,e.arrival+.005f,0);
                        Require(landed.Any(d=>d.key=="volt" && d.pieceId==e.targetId),"Missing landed Volt");
                    }
                }
            }
        }

        static IEnumerator ChapterThreeCaptureSequence()
        {
            if (Environment.GetEnvironmentVariable("HOTR_RAIN_COIL_CAPTURE") == "1") return CaptureRainCoil();
            return Environment.GetEnvironmentVariable("HOTR_CHAPTER3_EFFECTS") == "1" ?
                CaptureChapterThreeEffects() : ChapterThreeScreens();
        }

        static IEnumerator CaptureChapterThreeEffects()
        {
            Require(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"Effects need a graphics device");
            var game=new GameObject("Chapter 3 effects review").AddComponent<GameplayScreen>();
            game.uiAssets=ChapterThreeAssets().gameplay;game.initialLevel=101;game.showLevelIntro=false;
            game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            Application.runInBackground=true;
            while(Screen.width!=CaptureWidth || Screen.height!=CaptureHeight || !game.Ready)yield return null;
            string routes=Environment.GetEnvironmentVariable("HOTR_CHAPTER3_PLAYBACK");
            var cases=new[]{(101,"Coil"),(121,"Launcher"),(141,"Carving"),(141,"Kingfisher"),(145,"Locker")};
            Time.captureDeltaTime=1f/24;
            foreach(var item in cases)
            {
                int number=item.Item1;string name=item.Item2;
                string folder=Path.Combine(ScreenshotFolder,name);
                Directory.CreateDirectory(folder);
                var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(routes,$"Level{number}.json")));
                game.playbackSpeed=8;
                game.Load(number-1,(uint)route.seed);
                captureDeadline=EditorApplication.timeSinceStartup+180;
                do{yield return null;}while(!game.InitializationComplete || game.Busy);
                float start=-1;
                void Observe(BoardStep step)
                {
                    if(start>=0)return;
                    float? eventTime;
                    if(number==141)eventTime=step.damage.FirstOrDefault(d=>d.family=="sculpture" &&
                        (name=="Kingfisher" ? d.afterHP==0 : d.afterHP==2))?.time;
                    else
                    {
                        var type=number==101?ChapterPayload.Volt:number==121?ChapterPayload.Pod:ChapterPayload.Seeker;
                        eventTime=step.emissions?.FirstOrDefault(e=>e.payload==type)?.launch;
                    }
                    if(!eventTime.HasValue)return;
                    start=game.VerificationPlaybackClock+Mathf.Max(0,eventTime.Value-.18f);
                    game.playbackSpeed=1;
                }
                game.StepStarted+=Observe;
                int frames=0;
                try
                {
                    foreach(var action in route.actions)
                    {
                        Require(game.ReviewReplayMove(action,out string error),error);
                        do
                        {
                            yield return null;
                            if(start<0 || game.VerificationPlaybackClock<start+frames/24f)continue;
                            game.playbackSpeed=0;
                            var photo=CapturePlate(Path.Combine(name,frames.ToString("D3")+".png"));
                            while(photo.MoveNext())yield return null;
                            frames++;
                            game.playbackSpeed=1;
                            if(frames==38)break;
                        }while(game.Busy || start>=0);
                        if(frames==38)break;
                    }
                    Require(frames==38,"No complete event capture for "+name);
                    Debug.Log("CHAPTER3_EFFECT_CAPTURE "+name+" "+frames+" move "+game.Model.Turn);
                }
                finally{game.StepStarted-=Observe;}
            }
            Time.captureDeltaTime=0;
        }
    }
}
#endif
