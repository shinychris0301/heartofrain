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
    [InitializeOnLoad] public static class ChapterTwoTurtlePowerItems51Capture
    {
        const string Key="HOTR.Turtle51.PowerItemsCapture";
        const string HeldKey=Key+".held";
        const string HandoffKey=Key+".handoff";
        internal const string HeldFixture="Multiple_4_5_21_Left";
        internal const string HandoffFixture="Queued_7_Left";
        const BindingFlags Hidden=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic;
        static IEnumerator routine;static int lastFrame=-1;static double deadline;
        static ChapterTwoTurtlePowerItems51Capture(){if(SessionState.GetBool(Key,false)){deadline=EditorApplication.timeSinceStartup+600;EditorApplication.update+=Tick;}}
        static object Group()=>typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup",Hidden).Invoke(null,null);
        static EditorWindow GameView=>(EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView",Hidden).GetValue(null);
        static PropertyInfo Size=>GameView.GetType().GetProperty("selectedSizeIndex",Hidden|BindingFlags.Public);
        public static string Output=>Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_TURTLE51_GAMEPLAY_OUTPUT")??
            Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/GameplayScreen"));
        public static void Run()=>Start(false);
        public static void RunHeld()=>Start(true);
        public static void RunHandoffs()=>Start(false,true);
        static void Start(bool held,bool handoff=false)
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Use native Unity batch mode with graphics enabled.");
            Directory.CreateDirectory(Output);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var group=Group();var editor=typeof(Editor).Assembly;
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,
                new object[]{Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1600,"Turtle51 composite proof"},null);
            int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
            SessionState.SetInt(Key+".previous",(int)Size.GetValue(GameView));SessionState.SetInt(Key+".added",index);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});Size.SetValue(GameView,index);GameView.Repaint();
            SessionState.SetBool(HeldKey,held);SessionState.SetBool(HandoffKey,handoff);SessionState.SetBool(Key,true);deadline=EditorApplication.timeSinceStartup+600;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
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
            var observer=game.gameObject.AddComponent<ChapterTwoTurtlePowerItems51CaptureObserver>();observer.game=game;
            string replayPath=Environment.GetEnvironmentVariable("HOTR_TURTLE51_REPLAYS")??Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json"));
            bool held=SessionState.GetBool(HeldKey,false);
            bool handoff=SessionState.GetBool(HandoffKey,false);
            if(held||handoff)Time.captureDeltaTime=1f/60;
            if(handoff)observer.report.scope="Unity GameplayScreen on a Level 51 component checkpoint. Three rendered views of the queued Rainbow Orb handoff.";
            if(held)observer.report.scope="Unity GameplayScreen on Level 51 component checkpoints. Turtle-struck Rocket launch and its follow-on Bomb.";
            var routes=held||handoff?Array.Empty<CampaignReplay>():JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(replayPath)).runs.OrderBy(r=>r.seed==level.tileSeed?0:1).ToArray();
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
            }
            if(!held&&!handoff){
                observer.Need(observer.report.clears==3&&observer.report.naturalItemStartups>0&&observer.report.pulseFrames>0&&observer.report.ordinaryLivePowerFrames>0&&observer.report.uprightFallFrames>0,"Actual natural item-startup/clear/fall/refill frame coverage is incomplete.");
                observer.Need(observer.report.frames.Any(frame=>frame.phase=="natural_item_launch_continued_shell"),
                    "A newly struck power must visibly launch while the shell is still rolling on an authored board.");
            }
            var authoredText=game.uiAssets.boards.levels[50];
            var components=JsonUtility.FromJson<PowerItemScreenBundle>(File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts/PowerItemScenarios.json"))));
            var selected=components.cases.Where(c=>handoff?c.name==HandoffFixture:held?c.name==HeldFixture:c.caseType=="one_cell");
            if(held)selected=selected.Concat(new[]{ChapterTwoTurtleStrikeTiming.AddFollowOnBomb(components.cases.Single(c=>c.name==HeldFixture))});
            foreach(var component in selected){
                observer.action=-1;observer.componentName=component.name;game.uiAssets.boards.levels[50]=new TextAsset(component.definitionJson);game.pendingCheckpoint=JsonUtility.FromJson<BoardCheckpoint>(component.initialCheckpointJson);game.Load(50,(uint)component.seed,"component51");do{yield return null;}while(!game.InitializationComplete||game.Busy);
                for(int action=0;action<component.route.actions.Length;action++){observer.action=action;observer.Need(game.ReviewReplayMove(component.route.actions[action],out string error),error);do{observer.ThrowIfFaulted();yield return null;}while(game.Busy);while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}observer.ValidateAction(action);}
            }
            game.uiAssets.boards.levels[50]=authoredText;
            if(handoff){
                var frames=observer.report.frames.Where(frame=>frame.phase.StartsWith("queued_orb_",StringComparison.Ordinal)).ToArray();
                observer.Need(frames.Length==3&&frames.All(frame=>frame.sourceVisible),"The queued Orb must stay visible before and through its activation handoff.");
            }
            else if(held){
                observer.Need(observer.report.frames.Any(frame=>frame.phase=="held_rocket_launch_continued_shell"),"The mixed component must show both Rocket heads leaving while the Turtle is still rolling.");
                observer.Need(observer.report.frames.Any(frame=>frame.phase=="follow_on_bomb_flash"),"The lower Rocket must visibly release its follow-on Bomb.");
            }
            else observer.Need(observer.report.componentShortRolls>=2,"Both labelled current-model one-cell component directions need actual retract/rotation/emergence frames.");
            observer.report.status="PASS_LEVEL51_POWER_ITEMS_GAMEPLAY_SCREEN";observer.Save();Debug.Log(observer.report.status+" frames="+observer.report.frames.Count+" checks="+observer.report.checks);
        }
        [Serializable] sealed class PowerItemScreenBundle {public ChapterTwoTurtlePowerItems51Verification.ItemCase[] cases;}
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;SessionState.EraseBool(Key);SessionState.EraseBool(HeldKey);SessionState.EraseBool(HandoffKey);Time.captureDeltaTime=0;
            var observer=UnityEngine.Object.FindFirstObjectByType<ChapterTwoTurtlePowerItems51CaptureObserver>();
            if(error!=null){if(observer){observer.report.status="FAIL_LEVEL51_COMPOSITE_GAMEPLAY_SCREEN";observer.report.error=error.ToString();observer.Save();}Debug.LogException(error);}
            try{Size.SetValue(GameView,SessionState.GetInt(Key+".previous",0));Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(),new object[]{SessionState.GetInt(Key+".added",0)});}catch(Exception restore){Debug.LogWarning(restore.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }

    public sealed class ChapterTwoTurtlePowerItems51CaptureObserver:MonoBehaviour
    {
        [Serializable] public sealed class Frame {public string name,fixture,sourceId,powerSourceId,phase,key;public int seed,actionIndex,actorId,row,fromX,toX,itemId,itemKind;public float age,localAge,x,y,angle,wall;public bool sourceVisible;}
        [Serializable] public sealed class Report {public string status="RUNNING",error="",scope="Level51 only; real Unity GameplayScreen. Three unchanged authored/retry boards and their newly qualified natural inputs are separate from labelled restored-checkpoint one-cell components. Actual frame textures/transforms and screenshots; no Android or owner-approval claim.";public int checks,clears,shortRolls,naturalShortRolls,componentShortRolls,naturalItemStartups,pulseFrames,ordinaryLivePowerFrames,uprightFallFrames;public List<Frame> frames=new List<Frame>();}
        sealed class Request {public string name;public Frame row;}
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        public GameplayScreen game;public int action=-1;public string componentName="";public Report report=new Report();
        readonly HashSet<string> queued=new HashSet<string>(),written=new HashSet<string>();readonly Queue<Request> requests=new Queue<Request>();
        string[] expectedShort=Array.Empty<string>();
        Texture2D idle,retract,shell;Exception fault;bool overlapQueued;
        readonly List<SpriteRenderer> renderers=new List<SpriteRenderer>();
        public void Need(bool value,string detail){report.checks++;if(!value)throw new InvalidOperationException(detail);}
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Actual frame observer failed.",fault);}
        string Prefix(string name)=>(componentName.Length>0?componentName+"_":"")+"Seed"+game.CurrentSeed+"_"+name;
        public bool Has(string name)=>written.Contains(Prefix(name));
        public bool HasPending=>requests.Count>0;
        void Start(){idle=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle");retract=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Retracting");shell=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Shell");game.ModelTurnAccepted+=Accepted;StartCoroutine(CaptureRequests());}
        void Accepted(TurnResult turn){expectedShort=turn.steps.Where(s=>s.turtleRoll!=null&&Math.Abs(s.turtleRoll.toX-s.turtleRoll.fromX)==1).Select(s=>s.turtleRoll.sourceId).ToArray();}
        public void Save()=>File.WriteAllText(Path.Combine(ChapterTwoTurtlePowerItems51Capture.Output,"Verification.json"),JsonUtility.ToJson(report,true));
        public void Queue(string name,TurtleRollActivation roll,float local,string phase,SpriteRenderer pose=null,int itemId=0,int itemKind=0,string powerSourceId="",bool sourceVisible=false)
        {
            name=Prefix(name);
            if(!queued.Add(name))return;
            requests.Enqueue(new Request{name=name,row=new Frame{name=name,fixture=componentName,seed=(int)game.CurrentSeed,sourceId=roll?.sourceId??"",powerSourceId=powerSourceId,itemId=itemId,itemKind=itemKind,phase=phase,actionIndex=action,actorId=roll?.actorId??0,row=roll?.row??0,fromX=roll?.fromX??0,toX=roll?.toX??0,age=game.VerificationPlaybackAge,localAge=local,x=pose?pose.transform.localPosition.x:0,y=pose?pose.transform.localPosition.y:0,angle=pose?Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z):0,wall=Time.realtimeSinceStartup,key=pose&&pose.sprite?pose.sprite.texture.name:"",sourceVisible=sourceVisible}});
        }
        sealed class Track {public BoardStep step;public float start,lead,holdAt,holdFor;}
        static IEnumerable<Track> Tracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0)
        {
            yield return new Track{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};foreach(var track in step.playbackTracks??new List<PlaybackTrack>())foreach(var child in Tracks(track.step,start+BoardPlayback.ClockTime(track.start,lead,holdAt,holdFor),track.leadIn,track.holdAt,track.holdFor))yield return child;
        }
        static float Age(Track track,float time)=>BoardPlayback.ClockAge(time-track.start,track.lead,track.holdAt,track.holdFor);
        void OnGUI(){if(componentName.Length==0)return;var style=new GUIStyle(GUI.skin.box){fontSize=13,alignment=TextAnchor.MiddleCenter};GUI.Box(new Rect(0,Screen.height-64,Screen.width,64),"LEVEL 51 COMPONENT TEST - NOT REFERENCE BOARD\n"+componentName,style);}
        void LateUpdate()
        {
            if(!game||!game.InitializationComplete||fault!=null||action<0)return;
            try{
                Need(game.CurrentLevel==51,"Actual capture advanced outside Level51.");
                var current=(BoardStep)typeof(GameplayScreen).GetField("current",Hidden).GetValue(game);if(current==null)return;
                float age=game.VerificationPlaybackAge;var tracks=Tracks(current).ToArray();
                if(!idle)idle=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle");if(!retract)retract=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Retracting");if(!shell)shell=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Shell");
                game.GetComponentsInChildren(false,renderers);
                var bodies=renderers.Where(r=>r.enabled&&r.color.a>.1f&&r.sprite&&(r.sprite.texture==idle||r.sprite.texture==retract||r.sprite.texture==shell)).ToArray();
                Need(bodies.Length<=1,"Actual GameplayScreen renders overlapping owned Turtle bodies.");
                if(componentName==ChapterTwoTurtlePowerItems51Capture.HandoffFixture)
                    CaptureQueuedOrb(tracks,age,bodies.SingleOrDefault());
                if(componentName==ChapterTwoTurtleStrikeTiming.DescendantFixture)
                    CaptureFollowOnBomb(tracks,age,bodies.SingleOrDefault());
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
                        float elapsed=Age(source,age)-contact.time;
                        if(elapsed<.035f||elapsed>.14f)continue;
                        var roll=tracks.Select(t=>t.step.turtleRoll).SingleOrDefault(r=>r?.sourceId==contact.activation.Substring("turtle_trigger/".Length));
                        if(roll!=null)Queue("Action"+action+"_SourcePositionPulse",roll,elapsed,"source_position_body_pulse",pose);
                    }
                }
                if(!overlapQueued&&current.kind=="powerFall"){
                    bool live=tracks.Any(t=>t.step.powerPlan!=null&&(t.step.powerPlan.powers??Array.Empty<ReviewPower>()).Any(p=>Age(t,age)>=p.begin&&Age(t,age)<p.end));
                    var moving=current.motion.FirstOrDefault(m=>m.toY<m.fromY&&TileFall.Moving(m,age)&&current.after.pieces.Any(p=>p.id==m.id&&p.family=="gem"));
                    if(live&&moving!=null){overlapQueued=true;Queue("Action"+action+"_LocalRefillWhilePowerActive",null,age,"ordinary_fall_live_power",pose);}
                }
                if(componentName==ChapterTwoTurtlePowerItems51Capture.HeldFixture)
                    CaptureHeldRocket(tracks,age,pose);
                if(componentName.Length==0){
                    var presentation=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Hidden).GetValue(game);
                    var draws=((IEnumerable<DrawSprite>)typeof(BoardPresentation).GetField("drawBuffer",Hidden).GetValue(presentation)).ToArray();
                    foreach(var source in tracks.Where(t=>t.step.powerSourceSnapshot!=null&&t.step.turtlePowerTrigger!=null)){
                        var fact=source.step.turtlePowerTrigger;var owner=tracks.FirstOrDefault(t=>t.step.turtleRoll?.actorId==fact.actorId&&t.step.turtleRoll.sourceId==fact.rollSourceId);var roll=owner?.step.turtleRoll;if(roll==null||age-owner.start<roll.rollStart||age-owner.start>=roll.unrollStart)continue;
                        var body=draws.FirstOrDefault(d=>d.pieceId==fact.actorId&&d.bank=="body");if(body==null||body.key!="turtle_shell"||roll.direction*(body.x-fact.x)<=.04f||Math.Abs(Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z))<=8)continue;
                        float sourceAge=Age(source,age);
                        var release=source.step.powerPlan.effects.FirstOrDefault(effect=>
                            effect.clip=="Ignition"||effect.clip=="Flash"||effect.clip=="OR_Channel"||
                            effect.clip=="RS_Lift"||effect.clip=="GS_Lift");
                        if(!fact.alreadyQueued&&release!=null&&sourceAge>=release.start&&
                            draws.Any(d=>d.bank=="originalPower"&&d.key==release.clip&&d.atlas==release.atlas&&d.alpha>.1f&&
                                Math.Abs(d.x-fact.x)<.15f&&Math.Abs(d.y-fact.y)<.30f&&Math.Abs(d.age-(sourceAge-release.start))<.002f))
                            Queue("Action"+action+"_NaturalItem"+fact.itemId+"_LaunchAndContinuedShell",roll,sourceAge,
                                "natural_item_launch_continued_shell",pose,fact.itemId,fact.power,source.step.powerActivationId);
                        int atlas=BoardPresentation.PowerAtlas(fact.power);bool launched=draws.Any(d=>d.pieceId==0&&d.bank=="originalPower"&&d.atlas==atlas&&d.order>=20&&Math.Abs(d.x-fact.x)<.15f&&Math.Abs(d.y-fact.y)<.30f&&d.alpha>.1f);
                        if(!launched)continue;
                        Need(!draws.Any(d=>d.pieceId==fact.itemId&&d.order<=10&&d.alpha>.1f),"Natural passed item retained its idle world body during actual source startup.");
                        Queue("Action"+action+"_NaturalItem"+fact.itemId+"_StartupAndContinuedShell",roll,sourceAge,"natural_item_startup_continued_shell",pose,fact.itemId,fact.power,source.step.powerActivationId);
                    }
                }
                if(current.kind=="powerFall"){
                    var actorId=tracks.Where(t=>t.step.turtleRoll!=null).Select(t=>t.step.turtleRoll.actorId).FirstOrDefault();
                    var vertical=tracks.Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion.Where(m=>m.id==actorId&&m.toY<m.fromY&&TileFall.Moving(m,age-t.start))).FirstOrDefault();
                    if(vertical!=null){Need(pose.sprite.texture==idle&&Math.Abs(Mathf.DeltaAngle(0,pose.transform.localEulerAngles.z))<.01f,"Actual Turtle fall retained a rotating or retracted shell.");Queue("Action"+action+"_UprightFall",null,age,"upright_fall",pose);}
                }
            }catch(Exception error){fault=error;report.error=error.ToString();Save();}
        }
        void CaptureFollowOnBomb(Track[] tracks,float age,SpriteRenderer pose)
        {
            var bomb=tracks.SingleOrDefault(track=>track.step.triggerOriginId==76 && track.step.powerPlan?.kind==21 &&
                track.step.powerPlan.originX==2 && track.step.powerPlan.originY==0);
            if(bomb==null)return;
            float sinceLaunch=Age(bomb,age)-bomb.step.powerPlan.primary;
            if(sinceLaunch<0||sinceLaunch>.055f)return;
            var presentation=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Hidden).GetValue(game);
            var draws=(IEnumerable<DrawSprite>)typeof(BoardPresentation).GetField("drawBuffer",Hidden).GetValue(presentation);
            if(!draws.Any(draw=>draw.bank=="originalPower" && draw.key=="Flash" && draw.alpha>.1f &&
                Math.Abs(draw.x-2)<.1f && Math.Abs(draw.y)<.1f && Math.Abs(draw.age-sinceLaunch)<.001f))return;
            var origin=bomb.step.removed.Single(removed=>removed.cause=="source").piece;
            Queue("FollowOnBombFlash",null,sinceLaunch,"follow_on_bomb_flash",pose,origin.id,origin.power,
                bomb.step.powerActivationId,true);
        }
        void CaptureQueuedOrb(Track[] tracks,float age,SpriteRenderer pose)
        {
            var source=tracks.SingleOrDefault(track=>track.step.turtlePowerTrigger?.alreadyQueued==true &&
                track.step.turtlePowerTrigger.power==7);
            if(source==null)return;
            float sinceStart=age-source.start;
            string stage=sinceStart>=-.060f && sinceStart<-.020f?"before":
                sinceStart>=.035f && sinceStart<.085f?"handoff":
                sinceStart>=.22f && sinceStart<.29f?"after":null;
            if(stage==null)return;
            var fact=source.step.turtlePowerTrigger;
            var roll=tracks.Single(track=>track.step.turtleRoll?.sourceId==fact.rollSourceId).step.turtleRoll;
            var presentation=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Hidden).GetValue(game);
            var draws=(IEnumerable<DrawSprite>)typeof(BoardPresentation).GetField("drawBuffer",Hidden).GetValue(presentation);
            bool visible=draws.Any(draw=>draw.bank=="originalPower" && draw.atlas==19 && draw.alpha>.1f &&
                Math.Abs(draw.x-fact.x)<.20f && Math.Abs(draw.y-fact.y)<.20f);
            Queue("QueuedOrb_"+stage,roll,sinceStart,"queued_orb_"+stage,pose,fact.itemId,fact.power,
                source.step.powerActivationId,visible);
        }
        void CaptureHeldRocket(Track[] tracks,float age,SpriteRenderer pose){
            foreach(var source in tracks){
                var fact=source.step.turtlePowerTrigger;
                var plan=source.step.powerPlan;
                if(fact==null||fact.alreadyQueued||fact.power!=5||plan==null)continue;
                float sinceLaunch=age-source.start-(plan.primary-source.lead);
                if(sinceLaunch<.008f||sinceLaunch>.055f)continue;
                var owner=tracks.Single(t=>t.step.turtleRoll?.actorId==fact.actorId&&t.step.turtleRoll.sourceId==fact.rollSourceId);
                var roll=owner.step.turtleRoll;
                if(age>=owner.start+roll.unrollStart||pose.sprite.texture!=shell)continue;
                var presentation=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Hidden).GetValue(game);
                var draws=(IEnumerable<DrawSprite>)typeof(BoardPresentation).GetField("drawBuffer",Hidden).GetValue(presentation);
                if(!draws.Any(d=>d.pieceId==fact.actorId&&d.key=="turtle_shell"&&roll.direction*(d.x-fact.x)>.04f))continue;
                bool Head(DrawSprite d,int side)=>d.bank=="originalPower"&&d.key=="Flight"&&d.atlas==10&&d.alpha>.1f&&
                    Math.Abs(d.x-fact.x)<.05f&&side*(d.y-fact.y)>.08f&&Math.Abs(d.y-fact.y)<.9f;
                if(draws.Any(d=>Head(d,1))&&draws.Any(d=>Head(d,-1)))
                    Queue("Action"+action+"_HeldRocketLaunchAndContinuedShell",roll,sinceLaunch,
                        "held_rocket_launch_continued_shell",pose,fact.itemId,fact.power,source.step.powerActivationId);
            }
        }
        public void ValidateAction(int index)
        {
            if(expectedShort.Length==0)return;
            var groups=report.frames.Where(f=>f.fixture==componentName&&f.seed==(int)game.CurrentSeed&&f.actionIndex==index&&(f.phase=="retract"||f.phase=="rotated_shell"||f.phase=="emerge")).GroupBy(f=>f.sourceId).ToArray();
            Need(groups.Length==expectedShort.Length&&groups.All(g=>expectedShort.Contains(g.Key)),"Each actual action must expose every exact short activation.");
            foreach(var group in groups){Need(group.Select(f=>f.phase).Distinct().Count()==3&&group.All(f=>f.actorId>0&&Math.Abs(f.toX-f.fromX)==1),"Actual short activation lacks retract, rotated shell or emergence.");report.shortRolls++;if(componentName.Length==0)report.naturalShortRolls++;else report.componentShortRolls++;}
        }
        IEnumerator CaptureRequests()
        {
            while(true){yield return new WaitForEndOfFrame();if(requests.Count==0)continue;Texture2D image=null;
                // Every queued tag came from this frame's LateUpdate. Share
                // its actual readback rather than photographing a later pose.
                try{image=ScreenCapture.CaptureScreenshotAsTexture();Need(image&&image.width==720&&image.height==1600,"Real GameplayScreen frame is missing or has the wrong resolution.");var png=image.EncodeToPNG();while(requests.Count>0){var request=requests.Dequeue();File.WriteAllBytes(Path.Combine(ChapterTwoTurtlePowerItems51Capture.Output,request.name+".png"),png);report.frames.Add(request.row);written.Add(request.name);if(request.row.phase=="source_position_body_pulse")report.pulseFrames++;if(request.row.phase=="ordinary_fall_live_power")report.ordinaryLivePowerFrames++;if(request.row.phase=="upright_fall")report.uprightFallFrames++;if(request.row.phase=="natural_item_startup_continued_shell")report.naturalItemStartups++;}Save();}
                catch(Exception error){fault=error;report.error=error.ToString();Save();}finally{if(image)Destroy(image);}
            }
        }
    }
}
#endif
