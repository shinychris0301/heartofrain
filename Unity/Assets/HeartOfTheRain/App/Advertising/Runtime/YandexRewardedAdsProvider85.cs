using System;
using System.Text.RegularExpressions;
using System.Threading;
#if HOTR_YANDEX_ADS
using UnityEngine;
using UnityEngine.Scripting;
#endif

namespace HeartOfTheRain.App.Advertising {
    // Optional provider only: construction never initializes, loads or shows
    // the SDK. Completion is client-reported information, not a wallet grant
    // or provider-authenticated server-side reward.
    public sealed class YandexRewardedAdsProvider85:IRewardedAdsProvider85 {
        readonly string unitId;readonly AdPrivacy85 privacy;readonly Action<Action> dispatch;
        readonly int ownerThread;readonly bool fixtureDemo;
        int disposed,generation;
#if HOTR_YANDEX_ADS
        readonly Action nativeCompletion;
        // The loader belongs to the Android UI thread. The ad handle is handed
        // to the Unity owner after load, then used on Android's UI thread.
        AndroidJavaObject loader,ad;Timer loadDeadline,dismissDeadline;
        Action<bool,string> loadedCallback;Action<RewardedSignal85> showCallback;
        bool loading,showing,shown,rewarded,terminal;
        int nativeLoad,nativeShow,nativeReward;
#endif
        public YandexRewardedAdsProvider85(string unitId,AdPrivacy85 privacy,Action<Action> dispatch,bool allowFixtureDemo=false,Action nativeCompletion=null) {
            this.unitId=unitId;this.privacy=privacy;this.dispatch=dispatch??throw new ArgumentNullException(nameof(dispatch));
#if HOTR_YANDEX_ADS
            this.nativeCompletion=nativeCompletion;
#endif
            ownerThread=Thread.CurrentThread.ManagedThreadId;
#if HOTR_YANDEX_ADS_ISOLATED_FIXTURE && DEVELOPMENT_BUILD
            fixtureDemo=allowFixtureDemo;
#else
            fixtureDemo=false;
#endif
        }
        public bool Installed {
            get {
#if HOTR_YANDEX_ADS && UNITY_ANDROID && !UNITY_EDITOR
                return Volatile.Read(ref disposed)==0;
#else
                return false;
#endif
            }
        }
        bool Current(int token) { return Volatile.Read(ref disposed)==0&&Volatile.Read(ref generation)==token; }
        bool Owner { get { return Thread.CurrentThread.ManagedThreadId==ownerThread; } }
        bool UnitValid { get { return unitId!=null&&(Regex.IsMatch(unitId,@"\AR-M-[1-9][0-9]{0,18}-[1-9][0-9]{0,18}\z")||(fixtureDemo&&unitId=="demo-rewarded-yandex")); } }
        void Post(Action action) {
            try { dispatch(()=>{if(Owner)action();}); }
            catch { /* No SDK data/exception content is logged. Owner disposal remains available. */ }
        }
        static void Complete(Action<bool,string> callback,bool success,string code) { try{callback(success,code);}catch{} }
        static void Signal(Action<RewardedSignal85> callback,RewardedSignal85 value) { try{if(callback!=null)callback(value);}catch{} }
        public void Load(Action<bool,string> complete) {
            if(complete==null)throw new ArgumentNullException(nameof(complete));
            if(!Owner){Post(()=>Complete(complete,false,"AdsOwnerThreadRequired"));return;}
            if(!Installed){Complete(complete,false,"AdsSdkUnavailable");return;}
            if(privacy==null||!privacy.Accepted){Complete(complete,false,"AdsPrivacyRequired");return;}
            if(!UnitValid){Complete(complete,false,"AdsBlockNotConfigured");return;}
#if HOTR_YANDEX_ADS
            if(loading||showing||ad!=null){Complete(complete,false,"AdsProviderBusy");return;}
            int token=Interlocked.Increment(ref generation);loading=true;terminal=false;shown=false;rewarded=false;loadedCallback=complete;
            Volatile.Write(ref nativeLoad,token);
            loadDeadline=new Timer(_=>Post(()=>FinishLoad(token,null,"AdsLoadTimeout")),null,45000,Timeout.Infinite);
            Action failed=()=>Post(()=>FinishLoad(token,null,"AdsLoadFailed"));
            OnAndroidUi(activity=>{
                if(!LoadingNative(token))return;
                using(var sdk=new AndroidJavaClass("com.yandex.mobile.ads.common.YandexAds"))
                using(var context=activity.Call<AndroidJavaObject>("getApplicationContext")){
                    sdk.CallStatic("setAppAdAnalyticsReporting",false);
                    sdk.CallStatic("setLocationTracking",false);
                    sdk.CallStatic("setAgeRestricted",privacy.AgeRestricted);
                    sdk.CallStatic("setUserConsent",privacy.Personalized&&!privacy.AgeRestricted);
                    sdk.CallStatic("initialize",context,new InitializeListener(()=>OnAndroidUi(host=>LoadNative(token,host),failed)));
                }
            },failed);
#endif
        }
        public void Show(Action<RewardedSignal85> signal) {
            if(signal==null)throw new ArgumentNullException(nameof(signal));
            if(!Owner){Post(()=>Signal(signal,RewardedSignal85.Failed));return;}
            if(!Installed){Signal(signal,RewardedSignal85.Failed);return;}
#if HOTR_YANDEX_ADS
            if(loading||showing||ad==null){Signal(signal,RewardedSignal85.Failed);return;}
            int token=Volatile.Read(ref generation);showing=true;showCallback=signal;
            var display=ad;
            Interlocked.Exchange(ref nativeReward,0);
            Volatile.Write(ref nativeShow,token);
            Action failed=()=>NativeShowFailed(token);
            OnAndroidUi(activity=>{
                if(!ShowingNative(token))return;
                display.Call("setAdEventListener",new ShowListener(
                    ()=>Post(()=>{if(Current(token)&&showing&&!terminal&&!shown){shown=true;Signal(showCallback,RewardedSignal85.Shown);}}),
                    failed,()=>NativeDismissed(token),()=>NativeEarned(token)));
                NativeTrace("show requested");
                display.Call("show",activity);
            },failed);
#endif
        }
#if HOTR_YANDEX_ADS
        bool LoadingNative(int token)=>Current(token)&&Volatile.Read(ref nativeLoad)==token;
        bool ShowingNative(int token)=>Current(token)&&Volatile.Read(ref nativeShow)==token;
        void LoadNative(int token,AndroidJavaObject activity){
            if(!LoadingNative(token))return;
            using(var context=activity.Call<AndroidJavaObject>("getApplicationContext"))
            using(var builder=new AndroidJavaObject("com.yandex.mobile.ads.common.AdRequest$Builder",unitId))
            using(var request=builder.Call<AndroidJavaObject>("build")){
                loader=new AndroidJavaObject("com.yandex.mobile.ads.rewarded.RewardedAdLoader",context);
                loader.Call("loadAd",request,new LoadListener(
                    value=>Post(()=>FinishLoad(token,value,null)),
                    ()=>Post(()=>FinishLoad(token,null,"AdsLoadFailed"))));
            }
        }
        void NativeEarned(int token){
            if(!ShowingNative(token)||Interlocked.Exchange(ref nativeReward,1)!=0)return;
            // Persist the immutable reward proof before dispatching to Unity.
            // A fullscreen Android activity can pause Unity long enough for
            // the process to be killed with all managed dispatch queues intact.
            try{
                nativeCompletion?.Invoke();
                NativeTrace(nativeCompletion==null?"reward received":"reward recorded");
            }catch{NativeTrace("reward record failed");}
            Post(()=>{
                if(Current(token)&&showing&&!terminal&&!rewarded){
                    rewarded=true;
                    if(!shown){shown=true;Signal(showCallback,RewardedSignal85.Shown);}
                    Signal(showCallback,RewardedSignal85.CompletedInfoOnly);
                }
            });
        }
        void NativeDismissed(int token){
            if(!ShowingNative(token))return;
            NativeTrace("dismissed");
            Post(()=>{
                if(!Current(token)||!showing||terminal)return;
                dismissDeadline?.Dispose();
                dismissDeadline=new Timer(_=>Post(()=>FinishShow(token,RewardedSignal85.Closed)),null,1000,Timeout.Infinite);
            });
        }
        void NativeShowFailed(int token){
            if(Interlocked.CompareExchange(ref nativeShow,0,token)!=token)return;
            NativeTrace("show failed");
            Post(()=>FinishShow(token,RewardedSignal85.Failed));
        }
        static void NativeTrace(string stage){
            try{using(var log=new AndroidJavaClass("android.util.Log"))log.CallStatic<int>("i","HOTRRewarded",stage);}
            catch{ }
        }
        static void OnAndroidUi(Action<AndroidJavaObject> work,Action failed){
            AndroidJavaObject activity=null;
            try{
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    activity=player.GetStatic<AndroidJavaObject>("currentActivity");
                if(activity==null){failed();return;}
                var owner=activity;
                activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>{
                    try{work(owner);}catch{failed();}finally{owner.Dispose();}
                }));
            }catch{activity?.Dispose();failed();}
        }
        void FinishLoad(int token,AndroidJavaObject value,string code) {
            if(!Current(token)||!loading){value?.Dispose();return;}
            loading=false;StopDeadline();CancelLoader();
            var callback=loadedCallback;loadedCallback=null;
            ad=value;
            if(ad==null){Complete(callback,false,code??"AdsLoadFailed");return;}
            Complete(callback,true,null);
        }
        void FinishShow(int token,RewardedSignal85 value) {
            if(!Current(token)||!showing||terminal)return;
            dismissDeadline?.Dispose();dismissDeadline=null;
            terminal=true;showing=false;Volatile.Write(ref nativeShow,0);var callback=showCallback;showCallback=null;
            ReleaseAd();Signal(callback,value);
        }
        void StopDeadline(){var old=loadDeadline;loadDeadline=null;if(old!=null)old.Dispose();}
        void CancelLoader(){
            Volatile.Write(ref nativeLoad,0);
            OnAndroidUi(_=>{
                var old=loader;loader=null;
                if(old!=null)using(old)old.Call("cancelLoading");
            },()=>{ });
        }
        void ReleaseAd(){
            var old=ad;ad=null;
            if(old!=null)OnAndroidUi(_=>{
                // The SDK owns dismissal. Detach the listener once finished.
                old.Call("setAdEventListener",(object)null);
                old.Dispose();
            },old.Dispose);
        }
        void Cleanup(){StopDeadline();dismissDeadline?.Dispose();dismissDeadline=null;Volatile.Write(ref nativeShow,0);CancelLoader();ReleaseAd();loading=false;showing=false;terminal=true;loadedCallback=null;showCallback=null;}

        // These names and parameters match the SDK's documented Java interfaces.
        [Preserve] sealed class InitializeListener:AndroidJavaProxy {
            readonly Action ready;
            public InitializeListener(Action ready):base("com.yandex.mobile.ads.common.InitializationListener"){this.ready=ready;}
            [Preserve] public void onInitializationCompleted()=>ready();
        }
        [Preserve] sealed class LoadListener:AndroidJavaProxy {
            readonly Action<AndroidJavaObject> loaded;readonly Action failed;
            public LoadListener(Action<AndroidJavaObject> loaded,Action failed):base("com.yandex.mobile.ads.rewarded.RewardedAdLoadListener"){this.loaded=loaded;this.failed=failed;}
            [Preserve] public void onAdLoaded(AndroidJavaObject value)=>loaded(value);
            [Preserve] public void onAdFailedToLoad(AndroidJavaObject error){error?.Dispose();failed();}
        }
        [Preserve] sealed class ShowListener:AndroidJavaProxy {
            readonly Action shown,failed,dismissed,earned;
            public ShowListener(Action shown,Action failed,Action dismissed,Action earned):base("com.yandex.mobile.ads.rewarded.RewardedAdEventListener"){this.shown=shown;this.failed=failed;this.dismissed=dismissed;this.earned=earned;}
            [Preserve] public void onAdShown()=>shown();
            [Preserve] public void onAdFailedToShow(AndroidJavaObject error){error?.Dispose();failed();}
            [Preserve] public void onAdDismissed()=>dismissed();
            [Preserve] public void onAdClicked(){ }
            [Preserve] public void onAdImpression(AndroidJavaObject data)=>data?.Dispose();
            [Preserve] public void onRewarded(AndroidJavaObject reward){reward?.Dispose();earned();}
        }
#endif
        public void Dispose() {
            if(Interlocked.Exchange(ref disposed,1)!=0)return;
            Interlocked.Increment(ref generation);
#if HOTR_YANDEX_ADS
            if(Owner)Cleanup();else Post(Cleanup);
#endif
        }
    }
}
