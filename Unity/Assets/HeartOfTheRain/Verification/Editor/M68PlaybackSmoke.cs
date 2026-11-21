#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.LevelComplete;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad] public static class M68PlaybackSmoke
    {
        const string Key="HOTR.M68Smoke";static int phase,callbacks,handoffs;static bool callbackSawCover,handoffSawCover=true;static double at;static HomePage home;static VictoryCelebrationPlayer player;static float pausedAt;static readonly System.Collections.Generic.List<string> checks=new System.Collections.Generic.List<string>();
        static bool expectingHomeRefreshError;static int homeRefreshErrors;
        static HeartOfTheRain.M46.M46AtlasBank sharedBank;static string sharedPath;static int warmers;
        [Serializable] class Report {public string status,utc,scope="Native Editor Play Mode M68 pause/skip/reduced-motion, callback lifecycle and Home handoff failure recovery. Device/UI regression is separate.";public string[] checks;public string error;}
        static M68PlaybackSmoke(){if(SessionState.GetBool(Key,false)){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}}
        static void Log(string text,string stack,LogType type){
            if(expectingHomeRefreshError&&type==LogType.Exception&&text.StartsWith("ArgumentNullException",StringComparison.Ordinal)&&text.Contains("next")){homeRefreshErrors++;return;}
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)Finish(text+"\n"+stack);
        }
        static System.Collections.IEnumerator Warm(){yield return sharedBank.Prewarm(new[]{sharedPath});warmers++;}
        public static void Run(){SessionState.SetBool(Key,true);SessionState.SetFloat(Key+".start",(float)EditorApplication.timeSinceStartup);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var host=new GameObject("Isolated celebration Home").AddComponent<HomePage>();var setup=new SerializedObject(host);setup.FindProperty("assets").objectReferenceValue=AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");setup.ApplyModifiedPropertiesWithoutUndo();EditorApplication.isPlaying=true;}
        static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks.Add(text);}
        static VictoryPlaybackSession Clock=>(VictoryPlaybackSession)typeof(VictoryCelebrationPlayer).GetField("clock",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(player);
        static void Pause(bool value)=>typeof(VictoryCelebrationPlayer).GetMethod("OnApplicationPause",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(player,new object[]{value});
        static void Handoff(){handoffs++;var shade=Array.Find(player.GetComponentsInChildren<Image>(true),v=>v.name=="Tap to skip animation");handoffSawCover&=player.IsVisible&&shade&&shade.color.a>=.95f;}
        static void VerifyThrowingHandoff(string name,Func<Action,bool> start,Func<bool> visible,Action finish)
        {
            var fault=new InvalidOperationException(name+" handoff fault");
            bool covered=false,reported=false;int calls=0;
            Check(start(()=>{covered=visible();calls++;throw fault;}),name+" starts with a throwing handoff");
            try{finish();}catch(InvalidOperationException e) when(ReferenceEquals(e,fault)){reported=true;}
            finish();
            Check(covered&&reported&&!visible()&&calls==1,name+" preserves covered handoff order, propagates the fault and releases its input shield once");
        }
        static void VerifyHomeRefreshFailure()
        {
            const BindingFlags privateInstance=BindingFlags.NonPublic|BindingFlags.Instance;
            var flow=home.gameObject.AddComponent<HomeLevelFlow>();flow.enabled=false;flow.home=home;
            var modal=home.gameObject.AddComponent<PreLevelModal>();
            typeof(HomeLevelFlow).GetField("modal",privateInstance).SetValue(flow,modal);
            var completion=(LevelCompleteSession)typeof(HomeLevelFlow).GetField("completion",privateInstance).GetValue(flow);
            var finish=typeof(HomeLevelFlow).GetMethod("FinishCompletion",privateInstance);
            Check(completion.Arm(1,1)&&completion.PresentReceipt(1,new AttemptRecord{state="Won",level=1,completedAfter=1},50),"Inject Home refresh failure after an already-settled win");
            var state=home.State;
            var stateField=typeof(HomePage).GetField("state",privateInstance);
            home.SetPresentation(true,false);
            expectingHomeRefreshError=true;
            try{
                stateField.SetValue(home,null);
                finish.Invoke(flow,new object[]{"home"});
                finish.Invoke(flow,new object[]{"home"});
            }finally{
                stateField.SetValue(home,state);
                expectingHomeRefreshError=false;
            }
            var start=Array.Find(home.GetComponentsInChildren<HomeControlLabel>(),label=>label.action=="prelevel");
            Check(homeRefreshErrors==1&&!completion.IsOpen&&home.PresentationInteractable&&start&&start.GetComponent<Button>().IsInteractable(),"Home refresh failure logs once and restores the Start Level button without reopening the settled result");
        }
        static void Next(){phase++;at=EditorApplication.timeSinceStartup;}
        static void Tick(){try{
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+".start",0)>90)throw new TimeoutException("M68 smoke phase "+phase);
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            double elapsed=EditorApplication.timeSinceStartup-at;
            switch(phase){
                case 0:home=UnityEngine.Object.FindFirstObjectByType<HomePage>();if(!home||!home.PresentationVisible)return;var gameplay=AssetDatabase.LoadAssetAtPath<HeartOfTheRain.M47.GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");sharedBank=new HeartOfTheRain.M46.M46AtlasBank(gameplay.boards);sharedPath=gameplay.boards.powerResources[2];home.StartCoroutine(Warm());home.StartCoroutine(Warm());Next();break;
                case 1:if(elapsed<.4||warmers<2)return;Check(sharedBank.LoadError==null,"Foreground and prefetch coroutines share one async texture request");sharedBank.Dispose();sharedBank=null;callbackSawCover=true;Check(VictoryCelebrationPlayer.TryPlay(home,1,()=>{callbackSawCover&=player.IsVisible;callbacks++;},Handoff),"M68 starts");player=home.GetComponent<VictoryCelebrationPlayer>();Check(handoffs==0,"Transparent opening does not reveal Home");Next();break;
                case 2:
                    if(elapsed<.8)return;
                    Check(handoffs==1&&handoffSawCover,"Home handoff waits for opaque opening scrim");
                    Check(UnityEngine.Object.FindFirstObjectByType<M68MeshGraphic>().GetComponent<CanvasRenderer>(),"M68 mesh has native CanvasRenderer");
                    var cue=Array.Find(player.GetComponents<AudioSource>(),source=>source.clip&&source.clip.name=="Level_Complete");
                    Check(cue&&!cue.loop,"Victory uses the supplied one-shot completion cue");
                    Check(cue.isPlaying==(PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.sound",1)!=0),"Victory cue playback follows the Sound setting");
                    Pause(true);pausedAt=Clock.Elapsed;Next();break;
                case 3:if(elapsed<.35)return;Check(Mathf.Abs(Clock.Elapsed-pausedAt)<.001f,"Suspension does not consume animation time");Pause(false);player.Skip();Check(player.IsVisible,"Skip starts a fade rather than cutting immediately");Next();break;
                case 4:if(elapsed<.30)return;Check(!player.IsVisible&&callbacks==1,"Skip finishes exactly once");Check(callbackSawCover,"Completion runs while celebration covers the board");player.Finish();Check(callbacks==1,"Repeated finish cannot invoke completion twice");home.State.reduceMotion=true;Check(VictoryCelebrationPlayer.TryPlay(home,1,()=>{callbackSawCover&=player.IsVisible;callbacks++;},Handoff),"Reduced motion starts");Check(handoffs==1,"Reduced-motion opening does not reveal Home");Next();break;
                case 5:if(elapsed<.45)return;Check(handoffs==2&&handoffSawCover,"Reduced-motion Home handoff waits for opaque scrim");var still=Array.Find(home.GetComponentsInChildren<RawImage>(),v=>v.name=="M68 reduced motion");Check(still&&still.enabled,"Reduced motion uses supplied still");Check(!home.GetComponentInChildren<M68MeshGraphic>().enabled,"Reduced motion disables mesh movement");foreach(var raw in home.GetComponentsInChildren<RawImage>())if(raw.name.StartsWith("M68 particle"))Check(!raw.enabled,"Reduced motion omits "+raw.name);Next();break;
                case 6:if(player.IsVisible)return;Check(callbacks==2,"Reduced motion completes once");Check(callbackSawCover,"Reduced motion handoff stays covered");
                    home.State.reduceMotion=false;
                    ChapterCelebrationPlayer chapter=null;bool chapterSawCover=false;
                    Check(ChapterCelebrationPlayer.TryPlay(home,1,()=>chapterSawCover=chapter.IsVisible),"Chapter finale starts");
                    chapter=home.GetComponent<ChapterCelebrationPlayer>();chapter.Finish();
                    Check(chapterSawCover&&!chapter.IsVisible,"Chapter handoff stays covered until callback");
                    VerifyThrowingHandoff("Victory",done=>VictoryCelebrationPlayer.TryPlay(home,1,done),()=>player.IsVisible,player.Finish);
                    VerifyThrowingHandoff("Chapter finale",done=>ChapterCelebrationPlayer.TryPlay(home,1,done),()=>chapter.IsVisible,chapter.Finish);
                    VerifyHomeRefreshFailure();
                    Finish(null);break;
            }
        }catch(Exception e){Finish(e.ToString());}}
        static void Finish(string error){SessionState.EraseBool(Key);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;if(sharedBank!=null){sharedBank.Dispose();sharedBank=null;}string dir=Environment.GetEnvironmentVariable("HOTR_M68_SMOKE_OUTPUT");if(string.IsNullOrEmpty(dir))dir=Path.GetFullPath("../Verification/Evidence/Fluidity");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"M68_Play_Smoke.json"),JsonUtility.ToJson(new Report{status=error==null?"PASS_NATIVE_M68_PLAY_SMOKE":"FAIL_NATIVE_M68_PLAY_SMOKE",utc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),error=error},true));EditorApplication.Exit(error==null?0:1);}
    }
}
#endif
