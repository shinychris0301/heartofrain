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
using Probe = HeartOfTheRain.Verification.LivePrefix.ChapterTwoAndroidProbe;

namespace HeartOfTheRain.Verification {
    // Runs the unchanged observer method bodies in a namespace-only snapshot.
    // The inactive probe's Android application Driver never runs in this test.
    [InitializeOnLoad] public static class ChapterTwoTurtlePowerItems51LivePrefix {
        const string Key="HOTR.Turtle51.PowerItems.LivePrefix";
        const BindingFlags Hidden=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic;
        static IEnumerator routine;static int lastFrame=-1;static double deadline;
        public static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/LivePrefix"));
        static ChapterTwoTurtlePowerItems51LivePrefix(){if(SessionState.GetBool(Key,false)){deadline=EditorApplication.timeSinceStartup+100;EditorApplication.update+=Tick;}}
        static object Group()=>typeof(ChapterTwoDraftVerification).GetMethod("CaptureResolutionGroup",Hidden).Invoke(null,null);
        static EditorWindow View=>(EditorWindow)typeof(ChapterTwoDraftVerification).GetProperty("CaptureView",Hidden).GetValue(null);
        static PropertyInfo Size=>View.GetType().GetProperty("selectedSizeIndex",Hidden|BindingFlags.Public);
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use actual native Unity batch mode with graphics.");
            Directory.CreateDirectory(Output);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var group=Group();var editor=typeof(Editor).Assembly;
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Hidden|BindingFlags.Public,null,new object[]{Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1600,"Level51 live prefix observer"},null);
            int index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);SessionState.SetInt(Key+".previous",(int)Size.GetValue(View));SessionState.SetInt(Key+".added",index);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});Size.SetValue(View,index);View.Repaint();SessionState.SetBool(Key,true);
            deadline=EditorApplication.timeSinceStartup+100;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }
        static void Tick(){try{if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Live prefix observer timed out.");if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;routine=routine??Capture();if(!routine.MoveNext())Finish(null);}catch(Exception e){Finish(e);}}
        static IEnumerator Capture(){
            Application.runInBackground=true;
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)throw new InvalidOperationException("Graphics device required.");
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(root,"Verification/Campaign/Chapter2Draft/C02_L051.json")));
            var bundle=JsonUtility.FromJson<Probe.TurtleFixtureSet>(File.ReadAllText(Path.Combine(root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts/PowerItemScenarios.json")));
            var fixture=bundle.cases.Single(c=>c.name=="Item_4_Row2_Left");
            var game=(GameplayScreen)typeof(ChapterTwoDraftVerification).GetMethod("CreateDraftScreen",Hidden).Invoke(null,new object[]{new[]{level},51});game.HintsEnabled=false;game.ReviewInputBlocked=true;game.DeferTerminalPresentation=true;
            while(!game.InitializationComplete||game.Busy||Screen.width!=720||Screen.height!=1600)yield return null;
            game.uiAssets.boards.levels[50]=new TextAsset(fixture.definitionJson);game.pendingCheckpoint=JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson);game.Load(50,(uint)fixture.route.seed,"component51_prefix_observer");
            do{yield return null;}while(!game.InitializationComplete||game.Busy);
            var observer=game.gameObject.AddComponent<ChapterTwoTurtlePowerItems51LivePrefixObserver>();observer.Initialize(game,fixture);
            do{yield return null;observer.ThrowIfFaulted();}while(!observer.audit.seenInitialWorldBody);
            observer.Need(game.CurrentLevel==51&&game.uiAssets.boards.levels.Length==51,"Never leave Level51.");
            observer.Need(CampaignReplayRules.Fingerprint(game.Model)==fixture.route.actions[0].before,"Exact restored component opening is required.");
            observer.Arm();game.ReviewInputBlocked=false;var move=fixture.route.actions[0];
            typeof(GameplayScreen).GetMethod("PlayerSwap",Hidden).Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});game.ReviewInputBlocked=true;
            do{yield return null;observer.ThrowIfFaulted();}while(game.Busy);
            observer.ThrowIfFaulted();observer.ValidateTerminal();
            while(observer.PendingCaptures){yield return null;observer.ThrowIfFaulted();}
            observer.Need(CampaignReplayRules.Fingerprint(game.Model)==move.after&&game.Model.Moves==22&&game.Model.Turn==1,"Native first component result changed.");
            observer.report.status="PASS_LEVEL51_ACTUAL_SWAP_PREFIX_OBSERVER";observer.Save();Debug.Log(observer.report.status+" checks="+observer.report.checks+" events="+observer.report.events.Count);
        }
        static void Finish(Exception error){
            EditorApplication.update-=Tick;SessionState.EraseBool(Key);var observer=UnityEngine.Object.FindFirstObjectByType<ChapterTwoTurtlePowerItems51LivePrefixObserver>();
            if(error!=null){if(observer){observer.report.status="FAIL_LEVEL51_ACTUAL_SWAP_PREFIX_OBSERVER";observer.report.error=error.ToString();observer.Save();}Debug.LogException(error);}
            try{Size.SetValue(View,SessionState.GetInt(Key+".previous",0));Group().GetType().GetMethod("RemoveCustomSize").Invoke(Group(),new object[]{SessionState.GetInt(Key+".added",0)});}catch(Exception e){Debug.LogWarning(e.Message);}
            EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(error==null?0:1);
        }
    }

    [DefaultExecutionOrder(10000)] public sealed class ChapterTwoTurtlePowerItems51LivePrefixObserver:MonoBehaviour {
        [Serializable] public sealed class EventRow {public string kind;public int frame,queueCount,queueIndex,prefixDeferrals,fullChecks;public bool pending,rollPresent,sourcePresent,compiledPassed;public float clock,baseClock;}
        [Serializable] public sealed class Report {public string status="RUNNING",error="",scope="Actual graphics-enabled Unity GameplayScreen, first labelled Level51 component only. Inactive namespace-only G3 probe snapshot exercises its real observer methods; Android Driver is never run. No Android or owner approval claim.";public int checks;public List<EventRow> events=new List<EventRow>();public List<string> captures=new List<string>();public Probe.PowerItemAudit audit;public Probe.Result probeResult;}
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        public Report report=new Report();public Probe.PowerItemAudit audit;
        GameplayScreen game;Probe probe;Probe.Result result;Probe.TurtleFixture fixture;Exception fault;bool armed,prefixCapture,sourceCapture;int pending;
        readonly HashSet<string> shots=new HashSet<string>();
        T Get<T>(object owner,string name)=>(T)owner.GetType().GetField(name,Hidden).GetValue(owner);
        void Set(object owner,string name,object value)=>owner.GetType().GetField(name,Hidden).SetValue(owner,value);
        void Call(string name){try{probe.GetType().GetMethod(name,Hidden).Invoke(probe,null);}catch(TargetInvocationException e){throw e.InnerException??e;}}
        public void Need(bool condition,string detail){report.checks++;if(!condition)throw new InvalidOperationException(detail);}
        public void ThrowIfFaulted(){if(fault!=null)throw new InvalidOperationException("Live observer failed.",fault);}
        public bool PendingCaptures=>pending>0;
        public void Initialize(GameplayScreen value,Probe.TurtleFixture component){
            game=value;fixture=component;var holder=new GameObject("Inactive exact G3 observer snapshot");holder.SetActive(false);probe=holder.AddComponent<Probe>();probe.enabled=false;
            result=new Probe.Result();Set(probe,"game",game);Set(probe,"result",result);Set(probe,"sampleEpoch",System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency);
            Set(probe,"poseBank",Get<M46AtlasBank>(game,"bank"));Set(probe,"idleTexture",game.ObstacleIntroductionSprite("turtle_1").texture);Set(probe,"retractTexture",game.ObstacleIntroductionSprite("turtle_retract").texture);Set(probe,"shellTexture",game.ObstacleIntroductionSprite("turtle_shell").texture);
            audit=new Probe.PowerItemAudit{fixture=fixture.name,expected=fixture.itemExpectations.Single()};Get<List<Probe.PowerItemAudit>>(probe,"activePowerItems").Add(audit);report.audit=audit;report.probeResult=result;
            QueueShot("ComponentOpening");Save();
        }
        public void Arm(){armed=true;game.StepStarted+=Started;game.ModelTurnAccepted+=Accepted;}
        void Accepted(TurnResult turn){try{Probe.ValidatePowerItemRaw(turn,audit.expected,Need);audit.rawPassed=true;}catch(Exception e){fault=e;}}
        void Started(BoardStep step){
            try{
                var queue=Get<List<BoardStep>>(game,"queue");bool wasPending=game.VerificationStartupPending;int priorDeferrals=result.itemPrefixDeferrals,priorFull=result.itemFullQueueChecks;
                bool Has(BoardStep s,Func<BoardStep,bool> test){if(test(s))return true;return s.playbackTracks!=null&&s.playbackTracks.Any(t=>Has(t.step,test));}
                bool roll=queue.Any(s=>Has(s,q=>q.turtleRoll?.sourceId==audit.expected.rollSourceId));bool source=queue.Any(s=>Has(s,q=>q.powerActivationId==audit.expected.triggerSourceId&&q.powerSourceSnapshot?.id==audit.expected.itemId));
                Call("PowerItemStepStarted");
                if(wasPending){Need(step.kind=="swap"&&queue.Count==1&&!roll&&!source,"First live event must expose only the intentionally published pure swap.");Need(!audit.compiledPassed&&result.itemPrefixDeferrals==priorDeferrals+1&&result.itemFullQueueChecks==priorFull,"The real G3 observer must defer the incomplete queue without weakening later checks.");}
                else{Need(roll&&source&&audit.compiledPassed,"Later live queue must contain and strictly validate the original roll/source.");Need(result.itemFullQueueChecks==1,"One and only one full queue check per item.");}
                report.events.Add(new EventRow{kind=step.kind,frame=Time.frameCount,queueCount=queue.Count,queueIndex=Get<int>(game,"queueIndex"),pending=wasPending,rollPresent=roll,sourcePresent=source,compiledPassed=audit.compiledPassed,prefixDeferrals=result.itemPrefixDeferrals,fullChecks=result.itemFullQueueChecks,clock=game.VerificationPlaybackClock,baseClock=audit.baseClock});Save();
            }catch(Exception e){fault=e;}
        }
        void LateUpdate(){
            if(!game||fault!=null)return;
            try{
                game.GetComponentsInChildren(false,Get<List<SpriteRenderer>>(probe,"poseRenderers"));Call("ObservePowerItems");
                if(armed&&!prefixCapture&&game.VerificationStartupPending){prefixCapture=true;QueueShot("PublishedSwapBeforeWorkerTail");}
                var sample=audit.samples.LastOrDefault();
                float cell= audit.expected.itemX-(game.Model.Level.columns-1)*.5f;
                bool beyond=sample!=null&&(audit.expected.direction>0?sample.shellX>cell+.04f:sample.shellX<cell-.04f);
                if(!sourceCapture&&sample!=null&&sample.powerStartup&&sample.closedShell&&beyond){sourceCapture=true;QueueShot("ExactSourceStartupAndContinuedShell");}
            }catch(Exception e){fault=e;}
        }
        void QueueShot(string name){if(!shots.Add(name))return;pending++;StartCoroutine(Capture(name));}
        IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();if(!image){fault=new InvalidOperationException("Actual screen readback failed.");pending--;yield break;}File.WriteAllBytes(Path.Combine(ChapterTwoTurtlePowerItems51LivePrefix.Output,name+".png"),image.EncodeToPNG());Destroy(image);report.captures.Add(name+".png");pending--;Save();}
        public void ValidateTerminal(){
            Call("CheckPowerItemAction");Need(result.itemPrefixDeferrals>0&&result.itemFullQueueChecks==1&&result.powerItemsValidated==1,"Live G3 prefix deferral/full queue and positive terminal observations are mandatory.");
            Need(report.events.Any(e=>e.pending&&!e.compiledPassed)&&report.events.Any(e=>!e.pending&&e.compiledPassed&&e.baseClock>=0),"Need both the real incomplete prefix and later actual owning phase anchor.");
            Need(prefixCapture&&sourceCapture,"Need actual swap-prefix and source/continued-shell readback frames.");Need(audit.rawPassed&&audit.compiledPassed&&audit.baseClock>=0,"Strict raw/compiled identity and live phase clock are required.");QueueShot("ComponentSettled");Save();
        }
        public void Save()=>File.WriteAllText(Path.Combine(ChapterTwoTurtlePowerItems51LivePrefix.Output,"Verification.json"),JsonUtility.ToJson(report,true));
    }
}
#endif
