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
using Proof=HeartOfTheRain.Verification.ChapterTwoTurtle52VisualVerification;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad] public static class ChapterTwoTurtle52ScreenCapture
    {
        const string Session="HOTR.Turtle52.MultiActorScreen";
        static IEnumerator routine;static double deadline;static int lastFrame=-1;
        public static string Output=>Path.Combine(Proof.Output,"GameplayScreen");
        public static bool Focused=>SessionState.GetBool(Session+".firstOnly",false);
        static object Group()=>typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup",Proof.Hidden).Invoke(null,null);
        static EditorWindow GameView=>(EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView",Proof.Hidden).GetValue(null);
        static PropertyInfo Size=>GameView.GetType().GetProperty("selectedSizeIndex",Proof.Hidden|BindingFlags.Public);
        static ChapterTwoTurtle52ScreenCapture(){if(SessionState.GetBool(Session,false)){deadline=EditorApplication.timeSinceStartup+900;EditorApplication.update+=Tick;}}
        public static void Run(){SessionState.SetBool(Session+".firstOnly",false);Begin();}
        public static void RunFirstSweep(){SessionState.SetBool(Session+".firstOnly",true);Begin();}
        static void Begin()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Native batchmode with graphics required.");
            Directory.CreateDirectory(Output);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var group=Group();var editor=typeof(Editor).Assembly;
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1600,"Level52 multi-actor"},null);
            int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);SessionState.SetInt(Session+".previous",(int)Size.GetValue(GameView));SessionState.SetInt(Session+".added",index);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});Size.SetValue(GameView,index);GameView.Repaint();
            SessionState.SetBool(Session,true);deadline=EditorApplication.timeSinceStartup+900;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            try{if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Level52 real-screen proof timed out.");if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;routine=routine??Capture();if(!routine.MoveNext())Finish(null);}
            catch(Exception e){Finish(e);}
        }
        static IEnumerator Capture()
        {
            Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)throw new InvalidOperationException("Actual graphics device required.");
            var prior=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Proof.Project,"Verification/Campaign/Chapter2Draft/C02_L051.json")));
            var level=Proof.Definition();var game=(GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen",Proof.Hidden).Invoke(null,new object[]{new[]{prior,level},52});
            game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            var observer=game.gameObject.AddComponent<ChapterTwoTurtle52ScreenObserver>();observer.game=game;
            while(!game.InitializationComplete||game.Busy||Screen.width!=720||Screen.height!=1600)yield return null;
            var hud=game.GetComponent<GameplayHUD>();hud.ContinuePressed=()=>game.Load(51,(uint)level.tileSeed,"review52");hud.RetryPressed=()=>game.Load(51,(uint)level.tileSeed,"review52");
            observer.Need(game.CurrentLevel==52&&game.uiAssets.boards.levels.Length==52,"Factory must remain exactly Level52; Level51 is a passive bank entry.");
            observer.Opening();observer.Queue("Opening",null,0,"opening");while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
            foreach(var route in Proof.Routes().OrderBy(r=>r.seed==level.tileSeed?0:1)){
                observer.context="Natural";observer.action=-1;game.Load(51,(uint)route.seed,"review52");do{yield return null;}while(!game.InitializationComplete||game.Busy);observer.Opening();
                for(int i=0;i<route.actions.Length;i++){
                    observer.BeginAction(i);observer.Need(game.ReviewReplayMove(route.actions[i],out string error),error);
                    do{observer.ThrowIfFaulted();yield return null;}while(game.Busy);while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
                    observer.ValidateAction();observer.Need(CampaignReplayRules.Fingerprint(game.Model)==route.actions[i].after,"Actual52 route fingerprint diverged.");
                    if(Focused&&observer.additional.midSweepFrames==1&&observer.additional.ordinaryRefillFrames==1&&observer.additional.eggFallFrames>0){observer.Need(observer.report.guidedEggContacts>=21,"First authored source wave must retain21eggcontacts.");observer.report.status="PASS_LEVEL52_FIRST_SWEEP_REFILL_EGG_FALL_GAMEPLAY_SCREEN";observer.Save();Debug.Log(observer.report.status+" checks="+observer.report.checks+" frames="+observer.report.screenFrames);yield break;}
                }
                observer.Need(game.Model.Status=="Won"&&game.Model.Moves==40-route.actions.Length&&game.Model.Goals.Values.All(x=>x==0),"Actual52 natural route failed40-move clear.");observer.report.clears++;
            }
            if(Focused)throw new InvalidOperationException("Focused actual first-wave/refill and qualified retry152036 action2 egg38 fall coverage is incomplete; no controlled-component substitution.");
            var original=game.uiAssets.boards.levels[51];var components=JsonUtility.FromJson<Proof.Bundle>(File.ReadAllText(Path.Combine(Proof.Native,"ComponentScenarios.json")));
            foreach(var c in components.cases){
                observer.action=-1;observer.context=c.name;game.uiAssets.boards.levels[51]=new TextAsset(c.definitionJson);game.pendingCheckpoint=string.IsNullOrEmpty(c.initialCheckpointJson)?null:JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson);game.Load(51,(uint)c.seed,"component52");do{yield return null;}while(!game.InitializationComplete||game.Busy);
                observer.Queue(c.name+"_Before",null,0,"component_before");while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}
                for(int i=0;i<c.route.actions.Length;i++){observer.BeginAction(i);observer.Need(game.ReviewReplayMove(c.route.actions[i],out string error),error);do{observer.ThrowIfFaulted();yield return null;}while(game.Busy);while(observer.HasPending){observer.ThrowIfFaulted();yield return null;}observer.ValidateAction();}
            }
            game.uiAssets.boards.levels[51]=original;
            observer.Need(observer.report.clears==3&&observer.report.guidedEggContacts==63&&observer.report.pulses>=3&&observer.additional.midSweepFrames==3&&observer.additional.ordinaryRefillFrames==3&&observer.additional.eggFallFrames>0,"Fresh natural, mid-sweep/refill, existing-egg fall and multi-actor power screen coverage incomplete.");
            observer.report.status="PASS_LEVEL52_MULTI_ACTOR_GAMEPLAY_SCREEN";observer.Save();Debug.Log(observer.report.status+" checks="+observer.report.checks+" frames="+observer.report.screenFrames);
        }
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;SessionState.EraseBool(Session);SessionState.EraseBool(Session+".firstOnly");var observer=UnityEngine.Object.FindFirstObjectByType<ChapterTwoTurtle52ScreenObserver>();
            if(error!=null){if(observer){observer.report.status="FAIL_LEVEL52_MULTI_ACTOR_GAMEPLAY_SCREEN";observer.report.error=error.ToString();observer.Save();}Debug.LogException(error);}
            try{Size.SetValue(GameView,SessionState.GetInt(Session+".previous",0));Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(),new object[]{SessionState.GetInt(Session+".added",0)});}catch(Exception restore){Debug.LogWarning(restore.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }
    public sealed class ChapterTwoTurtle52ScreenObserver:MonoBehaviour
    {
        public GameplayScreen game;public int action=-1;public string context="Natural";public Proof.Report report=new Proof.Report();
        [Serializable] public sealed class AdditionalFrames {public int midSweepFrames,ordinaryRefillFrames,eggFallFrames;public List<Proof.Frame> witnesses=new List<Proof.Frame>();}
        public AdditionalFrames additional=new AdditionalFrames();
        sealed class Counts {public int retract,rotation,emerge;}
        sealed class Request {public Proof.Frame row;public Texture2D pixels;}
        readonly Dictionary<string,Counts> poses=new Dictionary<string,Counts>();readonly HashSet<string> queued=new HashSet<string>();readonly Queue<Request> shots=new Queue<Request>();readonly Queue<Request> pending=new Queue<Request>();
        readonly List<SpriteRenderer> sprites=new List<SpriteRenderer>();TurnResult accepted;Exception fault;Texture2D idle,retract,shell;
        static readonly FieldInfo Current=typeof(GameplayScreen).GetField("current",Proof.Hidden),Presentation=typeof(GameplayScreen).GetField("presentation",Proof.Hidden),Draws=typeof(BoardPresentation).GetField("drawBuffer",Proof.Hidden);
        static readonly MethodInfo Position=typeof(GameplayScreen).GetMethod("Position",Proof.Hidden);
        public bool HasPending=>shots.Count>0||pending.Count>0;
        public void Need(bool pass,string message)=>Proof.Need(report,pass,message);
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Actual52 observer failed.",fault);}
        void Start(){idle=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Idle");retract=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Retracting");shell=Resources.Load<Texture2D>("HOTR_Turtle51/Turtle_Shell");game.ModelTurnAccepted+=Accepted;StartCoroutine(CaptureShots());}
        void Accepted(TurnResult turn){accepted=turn;}
        public void BeginAction(int index){action=index;accepted=null;poses.Clear();}
        public void Save(){File.WriteAllText(Path.Combine(ChapterTwoTurtle52ScreenCapture.Output,"Verification.json"),JsonUtility.ToJson(report,true));File.WriteAllText(Path.Combine(ChapterTwoTurtle52ScreenCapture.Output,"AdditionalFrameCoverage.json"),JsonUtility.ToJson(additional,true));}
        public void Opening()
        {
            Need(game.CurrentLevel==52&&game.Model.Moves==40&&game.Model.Pieces.Values.Count(p=>p.family=="egg")==74&&game.Model.Pieces.Values.Count(p=>p.family=="millcart")==3&&game.Model.Pieces.Values.Count(p=>p.family=="gem")==4,"Opening count/budget changed.");
            Need(game.Model.Pieces.Values.Where(p=>p.family=="egg").All(p=>p.hp==1),"Opening eggs must be one-hit.");
            var snapshot=game.Model.Snapshot();var pose=new BoardPresentation{columns=9,rows=9,ReferenceChapterTwo=true,TurtleRoll51=true};
            var visible=pose.Sample(null,snapshot,0,0).Where(Proof.IsTurtle).ToArray();Need(visible.Length==3&&visible.All(d=>d.key=="turtle_1"),"Three approved idle poses required.");
            foreach(var d in visible)ActualBody(d);
        }
        SpriteRenderer ActualBody(DrawSprite draw)
        {
            game.GetComponentsInChildren(false,sprites);Texture2D expected=draw.key=="turtle_shell"?shell:draw.key=="turtle_retract"?retract:idle;
            var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            var matching=sprites.Where(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==expected&&s.sortingOrder==draw.order&&Vector3.Distance(s.transform.localPosition,point)<.002f).ToArray();
            Need(matching.Length==1,"Actual renderer missing/duplicates exact actor pose: "+draw.pieceId+" "+draw.key+" @"+draw.x+","+draw.y);
            Need(Math.Abs(Mathf.DeltaAngle(matching[0].transform.localEulerAngles.z,draw.angle))<.1f,"Actual renderer rotation disagrees with owned actor draw.");return matching[0];
        }
        SpriteRenderer ActualAnyBody(DrawSprite draw)
        {
            var bank=(M46AtlasBank)typeof(GameplayScreen).GetField("bank",Proof.Hidden).GetValue(game);var sprite=bank.Get(draw);var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            var matching=sprites.Where(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sortingOrder==draw.order&&Vector3.Distance(s.transform.localPosition,point)<.002f).ToArray();
            Need(matching.Length==1,"Existing ordinary/egg motion witness lacks its exact actual renderer: "+draw.pieceId);return matching[0];
        }
        public bool Queue(string label,TurtleRollActivation roll,float local,string phase,DrawSprite draw=null)
        {
            string name=context+"_Seed"+game.CurrentSeed+"_A"+action+"_"+label;if(!queued.Add(name))return false;
            shots.Enqueue(new Request{row=new Proof.Frame{name=name,context=context,seed=(int)game.CurrentSeed,actionIndex=action,actorId=roll?.actorId??0,sourceId=roll?.sourceId??"",age=game.VerificationPlaybackAge,x=draw?.x??0,y=draw?.y??0,angle=draw?.angle??0,key=draw?.key??phase}});
            return true;
        }
        void LateUpdate()
        {
            if(!game||!game.InitializationComplete||action<0||fault!=null)return;
            try{
                Need(game.CurrentLevel==52,"Actual observer escaped Level52.");var phase=(BoardStep)Current.GetValue(game);if(phase==null)return;
                float age=game.VerificationPlaybackAge;game.GetComponentsInChildren(false,sprites);var presentation=(BoardPresentation)Presentation.GetValue(game);var all=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).ToArray();var draws=all.Where(Proof.IsTurtle).ToArray();
                Need(draws.Select(d=>d.pieceId).Distinct().Count()==draws.Length,"Actual renderer duplicate owned Turtle body.");
                foreach(var d in draws)ActualBody(d);
                for(int i=0;i<draws.Length;i++)for(int j=i+1;j<draws.Length;j++){Need(Math.Abs(draws[i].x-draws[j].x)>=.60f||Math.Abs(draws[i].y-draws[j].y)>=.60f,"Actual different Turtle bodies overlap.");report.actorPairSamples++;}
                foreach(var t in Proof.Tracks(phase)){
                    var r=t.step.turtleRoll;if(r==null)continue;float local=age-t.start;if(local<0||local>=Math.Min(t.step.duration,r.unrollStart+.18f))continue;
                    var own=draws.Where(d=>d.pieceId==r.actorId).ToArray();Need(own.Length==1,"Live exact activation has no rendered actor.");var body=own[0];string key=Proof.Key(r);if(!poses.TryGetValue(key,out var count)){count=new Counts();poses.Add(key,count);}
                    string tag="A"+r.actorId+"_"+r.sourceId.Replace('/','_');
                    if(local<r.rollStart&&body.key=="turtle_retract"){count.retract++;if(context!="Natural"||action==0)Queue(tag+"_Retract",r,local,"retract",body);}
                    if(local>=r.rollStart&&local<r.unrollStart&&body.key=="turtle_shell"&&(r.fromX==r.toX||Math.Abs(Mathf.DeltaAngle(0,body.angle))>8)){count.rotation++;if(context!="Natural"||action==0)Queue(tag+"_Rotate",r,local,"rotation",body);}
                    if(local>=r.unrollStart&&body.key=="turtle_retract"){count.emerge++;if(context!="Natural"||action==0)Queue(tag+"_Emerge",r,local,"emerge",body);}
                    if(context=="Natural"&&action==0&&r.sourceKind=="match"&&r.fromX==1&&r.toX==8&&(!ChapterTwoTurtle52ScreenCapture.Focused||game.CurrentSeed==52017)){
                        var motion=t.step.motion.Single(m=>m.id==r.actorId);float progress=(local-r.rollStart)/motion.seconds;
                        if(progress>=.35f&&progress<=.55f&&draws.Count(d=>d.key=="turtle_shell"&&new[]{6f,7f,8f}.Any(y=>Math.Abs(d.y-y)<.001f)&&d.x>3&&d.x<5.5f)==3){
                            var refill=all.FirstOrDefault(d=>d.bank=="body"&&d.alpha>.1f&&Math.Abs(d.x)<.015f&&d.y>5.7f&&d.y<8.7f&&(d.key=="tile1"||d.key=="tile2"||d.key=="tile4"||d.key=="tile5"));
                            if(refill!=null){ActualAnyBody(refill);if(Queue("InitialWave_MidSweep",r,local,"three_shells_with_col0_refill",body)){additional.midSweepFrames++;additional.ordinaryRefillFrames++;additional.witnesses.Add(new Proof.Frame{context=context,seed=(int)game.CurrentSeed,actionIndex=action,name="InitialWave_MidSweep",actorId=refill.pieceId,age=age,x=refill.x,y=refill.y,key=refill.key});}}
                        }
                    }
                }
                if(context=="Natural")foreach(var gravity in Proof.Tracks(phase).Where(t=>t.step.kind=="gravity"))foreach(var motion in gravity.step.motion.Where(m=>!m.spawned&&m.fromY>m.toY)){
                    if(ChapterTwoTurtle52ScreenCapture.Focused&&(game.CurrentSeed!=152036||action!=2||motion.id!=38))continue;
                    if(!gravity.step.before.pieces.Any(p=>p.id==motion.id&&p.family=="egg"))continue;
                    if(!TileFall.Moving(motion,age-gravity.start))continue;
                    var egg=all.FirstOrDefault(d=>d.pieceId==motion.id&&d.bank=="body"&&d.alpha>.1f&&d.y>=0&&d.y<=8&&Math.Abs(d.y-Mathf.Round(d.y))>.08f);if(egg==null)continue;
                    ActualAnyBody(egg);if(Queue("ExistingEggFall",null,age-gravity.start,"existing_egg_falling",egg)){additional.eggFallFrames++;additional.witnesses.Add(new Proof.Frame{context=context,seed=(int)game.CurrentSeed,actionIndex=action,name="ExistingEggFall",actorId=egg.pieceId,age=age,x=egg.x,y=egg.y,key=egg.key});}
                    break;
                }
                foreach(var t in Proof.Tracks(phase).Where(t=>t.step.kind=="power"&&t.step.powerPlan!=null))foreach(var c in t.step.obstacleContacts){
                    if(c.activation==null||!c.activation.StartsWith("turtle_trigger/",StringComparison.Ordinal))continue;float elapsed=BoardPlayback.TrackAge(Proof.Playback(t),age)-c.time;if(elapsed<.025f||elapsed>.14f)continue;
                    var actor=t.step.before.pieces.FirstOrDefault(p=>p.family=="millcart"&&p.x==c.x&&p.y==c.y);if(actor==null)continue;var own=draws.Where(d=>d.pieceId==actor.id).ToArray();Need(own.Length==1,"Body pulse has no owned actual renderer.");
                    Need(Math.Abs(own[0].x-c.x)<.03f&&Math.Abs(own[0].y-c.y)<.03f,"Body pulse appears at another actor/source position.");
                    string label="Pulse_"+actor.id+"_"+c.activation.Replace('/','_');string unique=context+"_Seed"+game.CurrentSeed+"_A"+action+"_"+label;if(!queued.Contains(unique)){report.pulses++;Queue(label,null,elapsed,"body_pulse",own[0]);}
                }
            }catch(Exception e){fault=e;report.error=e.ToString();Save();}
        }
        public void ValidateAction()
        {
            ThrowIfFaulted();Need(accepted!=null,"Actual model acceptance event absent.");
            var raw=accepted.steps.Where(s=>s.turtleRoll!=null).ToArray();foreach(var s in raw){string key=Proof.Key(s.turtleRoll);Need(poses.TryGetValue(key,out var n)&&n.retract>0&&n.rotation>0&&n.emerge>0,"Real screen skipped exact actor/source pose: "+key);report.rolls++;}
            if(context=="Natural"&&action==0){var wave=raw.Take(3).ToArray();Need(wave.Length==3&&wave.Select(s=>s.turtleRoll.actorId).Distinct().Count()==3&&wave.Select(s=>s.turtleRoll.sourceId).Distinct().Count()==1&&wave.All(s=>s.turtleRoll.fromX==1&&s.turtleRoll.toX==8&&new[]{6,7,8}.Contains(s.turtleRoll.row)&&s.removed.Count(r=>r.piece.family=="egg")==7)&&wave[2].after.goals.Single(g=>g.family=="egg").count==53&&wave[2].after.goals.Single(g=>g.family=="millcart").count==3&&game.Model.Moves==39,"Actual first three-pass source wave differs from reference39/53/3; later seeded cascades are separate.");report.guidedEggContacts+=21;}
        }
        IEnumerator CaptureShots()
        {
            while(true){yield return new WaitForEndOfFrame();
                while(shots.Count>0){var request=shots.Dequeue();request.pixels=ScreenCapture.CaptureScreenshotAsTexture();pending.Enqueue(request);}
                if(game.Busy)continue;
                while(pending.Count>0){var request=pending.Dequeue();try{File.WriteAllBytes(Path.Combine(ChapterTwoTurtle52ScreenCapture.Output,request.row.name+".png"),request.pixels.EncodeToPNG());report.frames.Add(request.row);report.screenFrames++;}finally{UnityEngine.Object.Destroy(request.pixels);}}
            }
        }
        void OnGUI(){if(context=="Natural")return;GUI.Box(new Rect(0,Screen.height-54,Screen.width,54),"LEVEL52 CONTROLLED COMPONENT / NOT REFERENCE OPENING\n"+context);}
        void OnDestroy(){if(game)game.ModelTurnAccepted-=Accepted;foreach(var p in pending)if(p.pixels)UnityEngine.Object.Destroy(p.pixels);}
    }
}
#endif
