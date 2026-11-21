#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.M47;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification {
    // Isolated presentation probe over a paused live board. No rewards/profile.
    public sealed class DariyaDeviceReview408:MonoBehaviour {
        public GameplayUIAssets uiAssets;
        [Serializable] public sealed class Row {public string name;public int callbacks,handoffs;public bool callbackCovered,handoffCovered,muted,staticPortrait;public CelebrationTimingReport timing;}
        [Serializable] public sealed class Report {public string status="STARTING",error="",device,unity,scope="Actual M68 victory player over paused Level 4 fixture. No natural level win, reward settlement, main profile or server operation.";public int errors,exceptions;public List<string> checks=new List<string>(),screenshots=new List<string>();public List<Row> cases=new List<Row>();}
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly MethodInfo Play=typeof(VictoryCelebrationPlayer).GetMethod("PlayOn",BindingFlags.Static|BindingFlags.NonPublic);
        Report report;GameplayScreen board;VictoryCelebrationPlayer player;bool manual,manualReduced;
        string PathAt(string name)=>Path.Combine(Application.persistentDataPath,name);
        void Save()=>File.WriteAllText(PathAt(manual?"Review408_Manual.json":"Review408_Device.json"),JsonUtility.ToJson(report,true));
        void OnEnable()=>Application.logMessageReceived+=Log;void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string stack,LogType kind){if(report==null)return;if(kind==LogType.Exception)report.exceptions++;else if(kind==LogType.Error||kind==LogType.Assert)report.errors++;else return;report.status="FAIL_DARIYA408_DEVICE";if(report.error.Length==0)report.error=message+"\n"+stack;Save();}
        T Field<T>(string name)=>(T)typeof(VictoryCelebrationPlayer).GetField(name,Private).GetValue(player);
        VictoryPlaybackSession Clock=>Field<VictoryPlaybackSession>("clock");
        void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);report.checks.Add(why);}
        void Shot(string file){ScreenCapture.CaptureScreenshot(file);report.screenshots.Add(file);Save();}
        Row Open(string name,bool reduced,bool muted){
            PlayerPrefs.SetInt("HeartOfTheRain.Settings.v1.sound",muted?0:1);
            var row=new Row{name=name,muted=muted,callbackCovered=true,handoffCovered=true};
            Need((bool)Play.Invoke(null,new object[]{gameObject,null,reduced,(Action)(()=>{row.callbacks++;row.callbackCovered&=player.IsVisible;}),(Action)(()=>{row.handoffs++;row.handoffCovered&=player.IsVisible&&Field<Image>("shade").color.a>=.95f;})}),name+" starts");
            player=GetComponent<VictoryCelebrationPlayer>();report.cases.Add(row);Save();return row;
        }
        IEnumerator Until(float time){float end=Time.realtimeSinceStartup+30;while(player.IsVisible&&Clock.Elapsed<time&&Time.realtimeSinceStartup<end)yield return null;Need(Clock.Elapsed>=time,"Playback reaches "+time.ToString("F2"));}
        IEnumerator End(Row row,bool cancelled=false){float end=Time.realtimeSinceStartup+30;while(player.IsVisible&&Time.realtimeSinceStartup<end)yield return null;Need(!player.IsVisible,row.name+" retires overlay");row.timing=player.LastTiming;Need(row.callbacks==(cancelled?0:1)&&row.callbackCovered,row.name+" completion is covered and once only");if(!cancelled)Need(row.handoffs==1&&row.handoffCovered,row.name+" underlay handoff waits for opaque scrim");player.Finish();Need(row.callbacks==(cancelled?0:1),row.name+" repeated Finish cannot duplicate completion");Save();}
        IEnumerator Start(){
            Application.targetFrameRate=60;manual=!File.Exists(PathAt("Mode408.txt"))||File.ReadAllText(PathAt("Mode408.txt")).Trim()!="auto";report=new Report{device=SystemInfo.deviceModel,unity=Application.unityVersion};Save();
            board=new GameObject("Paused current gameplay fixture").AddComponent<GameplayScreen>();board.enabled=false;board.uiAssets=uiAssets;board.initialLevel=4;board.initialSeed=759;board.showLevelIntro=false;board.HintsEnabled=false;board.DeferTerminalPresentation=true;board.ReviewInputBlocked=true;board.enabled=true;
            float limit=Time.realtimeSinceStartup+90;while((board.Model==null||!board.InitializationComplete||board.Busy)&&Time.realtimeSinceStartup<limit)yield return null;Need(board.Model!=null&&board.InitializationComplete&&!board.Busy,"Paused live fixture initialized");
            HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;board.SetPause(true);yield return M68CelebrationAssets.Warmup();
            var data=M68CelebrationAssets.Load();Need(data.Clip.triangle_count==6698&&data.master.width==1145,"Updated Dariya mesh and portrait loaded");yield return new WaitForEndOfFrame();
            if(manual){Open("Manual wave",false,false);report.status="MANUAL_DARIYA_READY";Save();yield break;}
            var normal=Open("Natural animation",false,false);
            Need(!(bool)Play.Invoke(null,new object[]{gameObject,null,false,(Action)(()=>normal.callbacks+=100),null}),"Second simultaneous playback is rejected");
            foreach(float t in new[]{.20f,.65f,1.15f,1.55f,1.88f,2.75f}){yield return Until(t);yield return new WaitForEndOfFrame();Shot("Wave_"+t.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+".png");}
            yield return End(normal);Need(Field<AudioSource>("sound").clip==data.sound,"Existing victory audio binding retained");
            var reduced=Open("Reduced motion",true,true);yield return Until(.45f);var still=player.GetComponentsInChildren<RawImage>().Single(i=>i.name=="M68 reduced motion");reduced.staticPortrait=still.enabled&&still.texture==data.reduced&&!player.GetComponentInChildren<M68MeshGraphic>().enabled;Need(reduced.staticPortrait,"Reduced motion uses supplied static portrait");Need(player.GetComponentsInChildren<RawImage>().Where(i=>i.name.StartsWith("M68 particle")).All(i=>!i.enabled),"Reduced motion hides particles");Need(!Field<AudioSource>("sound").isPlaying,"Muted victory emits no cue");yield return new WaitForEndOfFrame();Shot("Reduced.png");yield return End(reduced);
            var skipped=Open("Skip",false,true);yield return Until(.2f);player.Skip();Need(!Field<bool>("skipping"),"Early skip is ignored");yield return Until(.8f);player.Skip();player.Skip();Need(player.IsVisible&&Field<bool>("skipping"),"Allowed skip starts a fade");yield return End(skipped);
            var paused=Open("Pause resume",false,true);yield return Until(.8f);typeof(VictoryCelebrationPlayer).GetMethod("OnApplicationPause",Private).Invoke(player,new object[]{true});float frozen=Clock.Elapsed;yield return new WaitForSecondsRealtime(.35f);Need(Mathf.Abs(Clock.Elapsed-frozen)<.001f,"Suspension preserves the motion clock");typeof(VictoryCelebrationPlayer).GetMethod("OnApplicationPause",Private).Invoke(player,new object[]{false});yield return End(paused);
            var cancelled=Open("Cancel",false,true);yield return Until(.3f);player.Cancel();yield return End(cancelled,true);
            report.status=report.errors==0&&report.exceptions==0?"PASS_DARIYA408_DEVICE":"FAIL_DARIYA408_DEVICE";Save();
        }
        void OnGUI(){if(!manual||report==null||player==null||player.IsVisible)return;GUI.skin.button.fontSize=20;float y=Screen.height-Screen.safeArea.yMin-110;if(GUI.Button(new Rect(20,y,Screen.width/2-30,70),"Play animation"))Open("Manual wave",false,false);if(GUI.Button(new Rect(Screen.width/2+10,y,Screen.width/2-30,70),"Reduced motion")){manualReduced=!manualReduced;Open("Manual reduced",true,false);}}
    }
}
#endif
