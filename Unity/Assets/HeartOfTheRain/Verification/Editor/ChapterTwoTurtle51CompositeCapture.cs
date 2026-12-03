#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Separate real GameplayScreen capture; never substitutes isolated GPU
    // sampler output for an application frame and never loads Level52.
    [InitializeOnLoad] public static class ChapterTwoTurtle51CompositeCapture
    {
        const string Key="HOTR.Turtle51.CompositeCapture";
        const BindingFlags Hidden=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic;
        static IEnumerator routine;static int lastFrame=-1;static double deadline;
        static ChapterTwoTurtle51CompositeCapture(){if(SessionState.GetBool(Key,false)){deadline=EditorApplication.timeSinceStartup+180;EditorApplication.update+=Tick;}}
        static object Group()=>typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup",Hidden).Invoke(null,null);
        static EditorWindow GameView=>(EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView",Hidden).GetValue(null);
        static PropertyInfo Size=>GameView.GetType().GetProperty("selectedSizeIndex",Hidden|BindingFlags.Public);
        public static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerGravity/GameplayScreen"));
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Use native Unity batch mode with graphics enabled.");
            Directory.CreateDirectory(Output);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var group=Group();var editor=typeof(Editor).Assembly;
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,
                new object[]{Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1600,"Turtle51 composite proof"},null);
            int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
            SessionState.SetInt(Key+".previous",(int)Size.GetValue(GameView));SessionState.SetInt(Key+".added",index);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});Size.SetValue(GameView,index);GameView.Repaint();
            SessionState.SetBool(Key,true);deadline=EditorApplication.timeSinceStartup+180;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            try{
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Level51 composite GameplayScreen capture timed out.");
                if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
                routine=routine??Capture();if(!routine.MoveNext())Finish(null);
            }catch(Exception error){Finish(error);}
        }
        static IEnumerator Capture()
        {
            Application.runInBackground=true;
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Draft/C02_L051.json"))));
            var game=(GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen",Hidden).Invoke(null,new object[]{new[]{level},51});
            game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            var observer=game.gameObject.AddComponent<ChapterTwoTurtle51CompositeCaptureObserver>();observer.game=game;
            string replayPath=Environment.GetEnvironmentVariable("HOTR_TURTLE51_REPLAYS")??Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerGravity/Native/CurrentReplays.json"));
            var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(replayPath)).runs.OrderBy(r=>r.seed==level.tileSeed?0:1).ToArray();
            while(!game.InitializationComplete||game.Busy||Screen.width!=720||Screen.height!=1600)yield return null;
            var hud=game.GetComponent<GameplayHUD>();hud.ContinuePressed=()=>game.Load(50,(uint)level.tileSeed,"review51");
            observer.Need(game.CurrentLevel==51&&game.uiAssets.boards.levels.Length==51&&game.CurrentSeed==(uint)level.tileSeed,"Actual app must remain on the current authored Level51.");
            observer.Queue("Opening",null,0,"opening");while(!observer.Has("Opening"))yield return null;
            foreach(var route in routes){
                if(game.CurrentSeed!=(uint)route.seed){observer.action=-1;game.Load(50,(uint)route.seed,"review51");do{yield return null;}while(!game.InitializationComplete||game.Busy);}
                for(int action=0;action<route.actions.Length;action++){
                    observer.action=action;observer.Need(game.ReviewReplayMove(route.actions[action],out string error),error);
                    do{observer.ThrowIfFaulted();yield return null;}while(game.Busy);
                    while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
                    observer.ThrowIfFaulted();observer.Need(CampaignReplayRules.Fingerprint(game.Model)==route.actions[action].after,"Actual GameplayScreen diverged from fresh qualified action "+action);
                    observer.ValidateAction(action);
                }
                observer.Need(game.Model.Status=="Won"&&game.Model.Moves==23-route.actions.Length&&game.Model.Goals.Values.All(v=>v==0),"Unchanged natural route failed to clear with native budget.");observer.report.clears++;
                if(observer.report.shortRolls>=1&&observer.report.pulseFrames>0&&observer.report.ordinaryLivePowerFrames>0&&observer.report.uprightFallFrames>0)break;
            }
            observer.Need(observer.report.shortRolls>=1&&observer.report.pulseFrames>0&&observer.report.ordinaryLivePowerFrames>0&&observer.report.uprightFallFrames>0,"Actual short-roll/source-pulse/local-refill/upright-fall frame coverage is incomplete.");
            observer.report.status="PASS_LEVEL51_COMPOSITE_GAMEPLAY_SCREEN";observer.Save();Debug.Log(observer.report.status+" frames="+observer.report.frames.Count+" checks="+observer.report.checks);
        }
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;SessionState.EraseBool(Key);
            var observer=UnityEngine.Object.FindFirstObjectByType<ChapterTwoTurtle51CompositeCaptureObserver>();
            if(error!=null){if(observer){observer.report.status="FAIL_LEVEL51_COMPOSITE_GAMEPLAY_SCREEN";observer.report.error=error.ToString();observer.Save();}Debug.LogException(error);}
            try{Size.SetValue(GameView,SessionState.GetInt(Key+".previous",0));Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(),new object[]{SessionState.GetInt(Key+".added",0)});}catch(Exception restore){Debug.LogWarning(restore.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }

    public sealed class ChapterTwoTurtle51CompositeCaptureObserver:MonoBehaviour
    {
        [Serializable] public sealed class Frame {public string name,sourceId,phase,key;public int seed,actionIndex,actorId,row,fromX,toX;public float age,localAge,x,y,angle,wall;}
        [Serializable] public sealed class Report {public string status="RUNNING",error="",scope="Level51 only; real Unity GameplayScreen, current authored opening and freshly qualified natural inputs. Actual frame textures/transforms and screenshots. Controlled stall matrices are a separate native visual fixture; no Android or owner-approval claim.";public int checks,clears,shortRolls,pulseFrames,ordinaryLivePowerFrames,uprightFallFrames;public List<Frame> frames=new List<Frame>();}
        sealed class Request {public string name;public Frame row;}
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        public GameplayScreen game;public int action=-1;public Report report=new Report();
        readonly HashSet<string> queued=new HashSet<string>(),written=new HashSet<string>();readonly Queue<Request> requests=new Queue<Request>();
        string[] expectedShort=Array.Empty<string>();
        Texture2D idle,retract,shell;Exception fault;bool overlapQueued;
        readonly List<SpriteRenderer> renderers=new List<SpriteRenderer>();
        public void Need(bool value,string detail){report.checks++;if(!value)throw new InvalidOperationException(detail);}
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Actual frame observer failed.",fault);}
        public bool Has(string name)=>written.Contains("Seed"+game.CurrentSeed+"_"+name);
        public bool HasPending=>requests.Count>0;
        void Start(){idle=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle");retract=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Retracting");shell=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Shell");game.ModelTurnAccepted+=Accepted;StartCoroutine(CaptureRequests());}
        void Accepted(TurnResult turn){expectedShort=turn.steps.Where(s=>s.turtleRoll!=null&&Math.Abs(s.turtleRoll.toX-s.turtleRoll.fromX)==1).Select(s=>s.turtleRoll.sourceId).ToArray();}
        public void Save()=>File.WriteAllText(Path.Combine(ChapterTwoTurtle51CompositeCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));
        public void Queue(string name,TurtleRollActivation roll,float local,string phase,SpriteRenderer pose=null)
        {
            name="Seed"+game.CurrentSeed+"_"+name;
            if(!queued.Add(name))return;
            requests.Enqueue(new Request{name=name,row=new Frame{name=name,seed=(int)game.CurrentSeed,sourceId=roll?.sourceId??"",phase=phase,actionIndex=action,actorId=roll?.actorId??0,row=roll?.row??0,fromX=roll?.fromX??0,toX=roll?.toX??0,age=game.VerificationPlaybackAge,localAge=local,x=pose?pose.transform.localPosition.x:0,y=pose?pose.transform.localPosition.y:0,angle=pose?Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z):0,wall=Time.realtimeSinceStartup,key=pose&&pose.sprite?pose.sprite.texture.name:""}});
        }
        static IEnumerable<(BoardStep step,float start)> Tracks(BoardStep step,float start=0)
        {
            yield return(step,start);foreach(var track in step.playbackTracks??new List<PlaybackTrack>())foreach(var child in Tracks(track.step,start+track.start-track.leadIn))yield return child;
        }
        void LateUpdate()
        {
            if(!game||!game.InitializationComplete||fault!=null||action<0)return;
            try{
                Need(game.CurrentLevel==51,"Actual capture advanced outside Level51.");
                var current=(BoardStep)typeof(GameplayScreen).GetField("current",Hidden).GetValue(game);if(current==null)return;
                float age=game.VerificationPlaybackAge;var tracks=Tracks(current).ToArray();
                game.GetComponentsInChildren(false,renderers);
                var bodies=renderers.Where(r=>r.enabled&&r.color.a>.1f&&r.sprite&&(r.sprite.texture==idle||r.sprite.texture==retract||r.sprite.texture==shell)).ToArray();
                Need(bodies.Length<=1,"Actual GameplayScreen renders overlapping owned Turtle bodies.");
                if(bodies.Length!=1)return;var pose=bodies[0];
                foreach(var track in tracks){var roll=track.step.turtleRoll;if(roll==null||roll.actorId<=0)continue;
                    float local=age-track.start;if(local<0||local>=Math.Min(track.step.duration,roll.unrollStart+.18f))continue;
                    if(Math.Abs(roll.toX-roll.fromX)==1){
                        string prefix="Action"+action+"_"+roll.sourceId.Replace('/','_');
                        if(local<roll.rollStart&&pose.sprite.texture==retract)Queue(prefix+"_Retract",roll,local,"retract",pose);
                        if(local>=roll.rollStart&&local<roll.unrollStart&&pose.sprite.texture==shell&&Math.Abs(Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z))>8)Queue(prefix+"_RotatedShell",roll,local,"rotated_shell",pose);
                        if(local>=roll.unrollStart&&pose.sprite.texture==retract)Queue(prefix+"_Emerge",roll,local,"emerge",pose);
                    }
                }
                {
                    foreach(var source in tracks.Where(t=>t.step.kind=="power"&&t.step.powerPlan!=null))foreach(var contact in source.step.obstacleContacts){
                        if(contact.activation==null||!contact.activation.StartsWith("turtle_trigger/",StringComparison.Ordinal))continue;
                        float elapsed=age-source.start-contact.time;
                        if(elapsed<.035f||elapsed>.14f)continue;
                        var roll=tracks.Select(t=>t.step.turtleRoll).SingleOrDefault(r=>r?.sourceId==contact.activation.Substring("turtle_trigger/".Length));
                        if(roll!=null)Queue("Action"+action+"_SourcePositionPulse",roll,elapsed,"source_position_body_pulse",pose);
                    }
                }
                if(!overlapQueued&&current.kind=="powerFall"){
                    bool live=tracks.Any(t=>t.step.powerPlan!=null&&(t.step.powerPlan.powers??Array.Empty<ReviewPower>()).Any(p=>age-t.start>=p.begin&&age-t.start<p.end));
                    var moving=current.motion.FirstOrDefault(m=>m.toY<m.fromY&&TileFall.Moving(m,age)&&current.after.pieces.Any(p=>p.id==m.id&&p.family=="gem"));
                    if(live&&moving!=null){overlapQueued=true;Queue("Action"+action+"_LocalRefillWhilePowerActive",null,age,"ordinary_fall_live_power",pose);}
                }
                if(current.kind=="powerFall"){
                    var actorId=tracks.Where(t=>t.step.turtleRoll!=null).Select(t=>t.step.turtleRoll.actorId).FirstOrDefault();
                    var vertical=tracks.Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==actorId&&m.toY<m.fromY&&TileFall.Moving(m,age-t.start))).FirstOrDefault();
                    if(vertical!=null){Need(pose.sprite.texture==idle&&Math.Abs(Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z))<.01f,"Actual Turtle fall retained a rotating or retracted shell.");Queue("Action"+action+"_UprightFall",null,age,"upright_fall",pose);}
                }
            }catch(Exception error){fault=error;report.error=error.ToString();Save();}
        }
        public void ValidateAction(int index)
        {
            if(expectedShort.Length==0)return;
            var groups=report.frames.Where(f=>f.seed==(int)game.CurrentSeed&&f.actionIndex==index&&(f.phase=="retract"||f.phase=="rotated_shell"||f.phase=="emerge")).GroupBy(f=>f.sourceId).ToArray();
            Need(groups.Length==expectedShort.Length&&groups.All(g=>expectedShort.Contains(g.Key)),"Each actual action must expose every exact short activation.");
            foreach(var group in groups){Need(group.Select(f=>f.phase).Distinct().Count()==3&&group.All(f=>f.actorId>0&&Math.Abs(f.toX-f.fromX)==1),"Actual short activation lacks retract, rotated shell or emergence.");report.shortRolls++;}
        }
        IEnumerator CaptureRequests()
        {
            while(true){yield return new WaitForEndOfFrame();if(requests.Count==0)continue;Texture2D image=null;
                // Every queued tag came from this frame's LateUpdate. Share
                // its actual readback rather than photographing a later pose.
                try{image=ScreenCapture.CaptureScreenshotAsTexture();Need(image&&image.width==720&&image.height==1600,"Real GameplayScreen frame is missing or has the wrong resolution.");var png=image.EncodeToPNG();while(requests.Count>0){var request=requests.Dequeue();File.WriteAllBytes(Path.Combine(ChapterTwoTurtle51CompositeCapture.Output,request.name+".png"),png);report.frames.Add(request.row);written.Add(request.name);if(request.row.phase=="source_position_body_pulse")report.pulseFrames++;if(request.row.phase=="ordinary_fall_live_power")report.ordinaryLivePowerFrames++;if(request.row.phase=="upright_fall")report.uprightFallFrames++;}Save();}
                catch(Exception error){fault=error;report.error=error.ToString();Save();}finally{if(image)Destroy(image);}
            }
        }
    }
}
#endif
