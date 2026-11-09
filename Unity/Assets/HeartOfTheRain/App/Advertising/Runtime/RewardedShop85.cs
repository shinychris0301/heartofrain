using System;
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.ServerGameplay;
using HeartOfTheRain.App.OnlineIdentity;
using UnityEngine;

namespace HeartOfTheRain.App.Advertising {
    [DisallowMultipleComponent] public sealed class RewardedShop85:MonoBehaviour {
        HomePage home;ServerGameSession session;RewardedAdsFlow85 flow;RewardedAdsConfiguration85 config;
        PlayerProfileHost localProfile;IRewardedAdsProvider85 localProvider;AdStatus85 localStatus;
        bool localBusy,localLoading,localLoadCancel,localRewarded;string localError;
        readonly ConcurrentQueue<Action> callbacks=new ConcurrentQueue<Action>();string player,origin;bool visible;
        public event Action Changed;public bool ConsentOpen{get;private set;}
        bool Local=>localProfile&&localProfile.LocalEconomyMode;
        public bool Busy=>Local?localBusy:flow!=null&&flow.Busy;public bool Reading=>!Local&&flow!=null&&flow.Reading;public bool HasPending=>!Local&&flow!=null&&flow.Pending;
        public bool Ready=>Configured&&(Local?localProfile.Ready&&!localBusy:session&&session.Ready&&flow!=null&&!Busy);
        public AdStatus85 Status=>Local?localStatus:flow?.Status;public string Error=>Local?localError:flow?.Error;
        public bool Rewarded=>Local?localRewarded:flow?.Receipt!=null;
        public bool Configured=>config!=null&&config.enabled;
        bool? installed;public bool ProviderInstalled{get{if(config==null||!config.enabled)return false;if(installed==null)using(var p=new YandexRewardedAdsProvider85(config.rewardedUnitId,new AdPrivacy85(false),Post))installed=p.Installed;return installed.Value;}}
        public bool LoadingAd=>Local?localLoading:flow!=null&&flow.LoadingAd;public bool ReadFailed=>!Local&&flow!=null&&flow.ReadFailed;
        public long ServerNow=>Local?DateTimeOffset.UtcNow.ToUnixTimeSeconds():session?session.ServerTimeNow:0;public void CancelLoad(){if(Local){if(localLoading)localLoadCancel=true;}else flow?.CancelLoad();}
        public AdCardState85 Card()=>new AdCardState85{present=true,local=Local,consent=ConsentOpen,pending=HasPending,installed=ProviderInstalled,busy=Busy,reading=Reading,loading=LoadingAd,ready=Ready,idle=Free(),readFailed=ReadFailed,rewarded=Rewarded,error=Error,status=Status,now=ServerNow};
        public static string JournalPath(string origin,string player)=>Path.Combine(Application.persistentDataPath,"ServerReview","Advertising",IdentityProtocol82.Sha(origin),player,"intent.json");
        public static bool PendingOnDisk(string origin,string player){var journal=new RewardedAdsJournal85(JournalPath(origin,player));AdIntent85 intent;string error;return journal.TryLoad(origin,player,out intent,out error)?intent!=null:error!=null;}
        public void Configure(HomePage value){home=value;localProfile=home?home.GetComponent<PlayerProfileHost>():null;installed=null;RewardedAdsConfiguration85.TryRead(out config);}
        void Post(Action action){if(action!=null)callbacks.Enqueue(action);}
        float nextTick,nextLocalRead,firstRead,nextRead;long lastLocalDisplaySecond;bool readForHome,firstReadDone;
        void Update(){int count=0;Action callback;while(count++<32&&callbacks.TryDequeue(out callback))callback();if(Time.unscaledTime>=nextTick){nextTick=Time.unscaledTime+1;Tick();}}
        // Keeps the card and the Home plate true over time when a session becomes ready.
        void Tick(){
            if(!Configured||!home)return;
            if(Local){
                long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                // The saved receipt is checked on opening Shop, claiming, and at
                // eligibility boundaries. The visible seconds use the clock alone;
                // reading and parsing the on-disk profile every second is unnecessary.
                if(localStatus==null||AdShopView85.Expired(localStatus,now)||now<localStatus.serverUtc||localStatus.reason=="clock_rollback"){
                    if(Time.unscaledTime<nextLocalRead)return;
                    nextLocalRead=Time.unscaledTime+5;
                    var next=ReadLocalStatus(localProfile.Ready,()=>localProfile.Service.Read(),DateTimeOffset.UtcNow);
                    if(NeedsLocalCardRefresh(localStatus,next,visible)){localStatus=next;Publish();}
                }else if(visible&&localStatus.reason=="cooldown"&&now!=lastLocalDisplaySecond)Publish();
                return;
            }
            var current=home.GetComponent<ServerGameSession>();
            if(visible&&!Busy&&flow==null&&current&&current.Ready){Bind();if(flow!=null)StartCoroutine(flow.Guard(flow.Refresh()));}
            if(visible)Publish();
            if(Busy||!current||!current.Ready||current.Busy||current.HasPending||current.HasActiveServerAttempt||!visible&&!home.PresentationInteractable)return;
            // Home's badges read first after a cold start. This is one read for the plate, not a poll.
            if(firstRead==0){firstRead=Time.unscaledTime+5;return;}if(Time.unscaledTime<firstRead||Time.unscaledTime<nextRead)return;
            Bind();if(flow==null)return;bool first=!firstReadDone&&!visible&&flow.Status==null;
            if(!first&&!AdShopView85.Expired(flow.Status,current.ServerTimeNow))return;
            firstReadDone=true;nextRead=Time.unscaledTime+60;readForHome=!visible;StartCoroutine(flow.Guard(flow.Refresh()));
        }
        void Publish(){if(Local)lastLocalDisplaySecond=DateTimeOffset.UtcNow.ToUnixTimeSeconds();if(!Busy)readForHome=false;Changed?.Invoke();}
        void Bind(){
            var current=home?home.GetComponent<ServerGameSession>():null;
            if(current==session&&current&&current.Ready&&current.PlayerId==player&&current.Origin==origin&&flow!=null)return;
            if(flow!=null&&flow.Busy)return;
            if(session)session.IdentityChanged-=IdentityChanged;
            flow?.Dispose();flow=null;session=current;player=origin=null;
            if(!session||!session.Ready)return;
            player=session.PlayerId;origin=session.Origin;session.IdentityChanged+=IdentityChanged;
            flow=new RewardedAdsFlow85(new RewardedAdsClient85(),new RewardedAdsJournal85(JournalPath(origin,player)),Authorize,RefreshWallet,p=>new YandexRewardedAdsProvider85(config?.rewardedUnitId,p,Post),()=>Application.isFocused);flow.Changed+=Publish;
        }
        void IdentityChanged(){if(!session||session.AccountBlocked||session.PlayerId!=player||session.Origin!=origin){ConsentOpen=false;flow?.Invalidate();Publish();}}
        bool Idle(){return (visible||readForHome)&&Free();}
        bool Free(){var level=home?home.GetComponent<HomeLevelFlow>():null;var pre=home?home.GetComponent<PreLevelModal>():null;return home&&!(level&&level.Playing)&&!(pre&&pre.IsVisible)&&(Local?localProfile.Ready:session&&session.Ready&&!session.HasPending&&!session.HasActiveServerAttempt);}
        IEnumerator Authorize(Action<ServerAuthorizedContext,string> done){
            if(!Idle()){done(null,"AdsIdleShopRequired");yield break;}
            bool finished=false;ServerAuthorizedContext context=null;string error=null;session.WithAuthenticatedSession((value,why)=>{context=value;error=why;finished=true;});
            while(!finished&&session)yield return null;done(context,error??(context==null?"AdsSessionUnavailable":null));
        }
        IEnumerator RefreshWallet(Action<bool,string> done){bool finished=false,success=false;string error=null;
            if(!session||session.PlayerId!=player||session.Origin!=origin){done(false,"AdsOwnerChanged");yield break;}
            session.Refresh((ok,why)=>{success=ok;error=why;finished=true;});while(!finished&&session)yield return null;done(success,error);
        }
        public void Show(){visible=true;if(Local){localStatus=ReadLocalStatus(localProfile.Ready,()=>localProfile.Service.Read(),DateTimeOffset.UtcNow);Publish();return;}Bind();if(flow!=null&&!Busy)StartCoroutine(flow.Guard(flow.Refresh()));Publish();}
        public void Hide(){if(Busy&&!Reading)return;visible=false;ConsentOpen=false;}
        public void Request(string action){if(!visible||Busy)return;
            if(Local){RequestLocal(action);return;}Bind();
            if(action=="ad:close"){ConsentOpen=false;Publish();return;}
            if(action=="ad:privacy"){if(config!=null)Application.OpenURL(config.privacyUrl);return;}
            if(action=="ad:retry"){ConsentOpen=false;if(flow!=null&&Idle())StartCoroutine(flow.Guard(flow.Pending?flow.Recover():flow.Refresh()));return;}
            if(action=="ad:watch"){if(Ready&&ProviderInstalled&&Idle()){ConsentOpen=true;Publish();}return;}
            // A fresh explicit decision for each video. No silent SDK request
            // from opening Shop and no reuse of another feature's consent.
            if(action=="ad:accept"&&ConsentOpen&&Ready&&ProviderInstalled&&Idle()){ConsentOpen=false;StartCoroutine(flow.Guard(flow.Watch(new AdPrivacy85(true,false,true))));}
        }
        void RequestLocal(string action){
            if(action=="ad:close"){ConsentOpen=false;Publish();return;}
            if(action=="ad:privacy"){if(config!=null)Application.OpenURL(config.privacyUrl);return;}
            if(action=="ad:retry"){if(!localProfile.Ready)localProfile.Refresh();localStatus=ReadLocalStatus(localProfile.Ready,()=>localProfile.Service.Read(),DateTimeOffset.UtcNow);Publish();return;}
            if(action=="ad:watch"&&Ready&&ProviderInstalled&&Free()&&localStatus!=null&&localStatus.available){ConsentOpen=true;Publish();return;}
            if(action=="ad:accept"&&ConsentOpen&&Ready&&ProviderInstalled&&Free()&&localStatus!=null&&localStatus.available){ConsentOpen=false;StartCoroutine(WatchLocal());}
        }
        IEnumerator WatchLocal(){
            localBusy=localLoading=true;localLoadCancel=localRewarded=false;localError=null;Publish();
            var now=DateTimeOffset.UtcNow;localStatus=LocalRewardedPolicy143.Status(localProfile.Service.Read(),now);
            if(!localStatus.available){localBusy=localLoading=false;Publish();yield break;}
            string claim=Guid.NewGuid().ToString("N");bool loaded=false,finished=false,shown=false,completed=false,closed=false;
            localProvider=new YandexRewardedAdsProvider85(config.rewardedUnitId,new AdPrivacy85(true,false,true),Post);
            try{
                localProvider.Load((ok,why)=>{loaded=ok;localError=ok?null:why;finished=true;});
                float deadline=Time.unscaledTime+50;
                while(!finished&&!localLoadCancel&&Time.unscaledTime<deadline)yield return null;
                localLoading=false;
                if(localLoadCancel){localError="AdsLoadCancelled";yield break;}
                if(!loaded){localError=localError??"AdsLoadTimeout";yield break;}
                localProvider.Show(signal=>{
                    if(signal==RewardedSignal85.Shown)shown=true;
                    else if(signal==RewardedSignal85.CompletedInfoOnly&&shown&&!completed){
                        completed=true;
                        try{localRewarded=LocalRewardedPolicy143.Claim(localProfile.Service,claim,DateTimeOffset.UtcNow);localProfile.Refresh();localStatus=LocalRewardedPolicy143.Status(localProfile.Service.Read(),DateTimeOffset.UtcNow);}
                        catch{localError="AdsRewardSaveFailed";}
                        Publish();
                    }else if(signal==RewardedSignal85.Closed||signal==RewardedSignal85.Failed)closed=true;
                });
                // A playable or long-form ad can remain in the native activity
                // beyond two minutes. Keep its completion listener alive until
                // dismissal, or until the game has regained focus and the SDK
                // has failed to deliver a close callback.
                var presentation=new LocalAdPresentationWait149();
                while(!closed&&!presentation.TimedOut(shown,Application.isFocused,Time.unscaledDeltaTime))yield return null;
                if(!completed&&localError==null)localError="AdsNotCompleted";
            }finally{localProvider?.Dispose();localProvider=null;localLoading=localBusy=false;Publish();}
        }
        void OnDestroy(){if(session)session.IdentityChanged-=IdentityChanged;flow?.Dispose();localProvider?.Dispose();}
        // First-run direct-wallet migration may correctly remain unavailable until
        // the server wallet is known. Opening Shop must not turn that guard into
        // an uncaught UI exception or suggest that an ad can be rewarded.
        public static AdStatus85 ReadLocalStatus(bool ready,Func<PlayerProfile> read,DateTimeOffset now){
            if(!ready||read==null)return null;
            try{return LocalRewardedPolicy143.Status(read(),now);}catch(Exception){return null;}
        }
        // The next eligible timestamp is fixed during a cooldown, but the visible
        // remaining-time label changes each second. ShopPage updates that one label
        // without rebuilding the page; hidden Home needs only eligibility changes.
        public static bool NeedsLocalCardRefresh(AdStatus85 previous,AdStatus85 next,bool visible){
            if(previous==null||next==null)return previous!=next;
            return previous.available!=next.available||previous.reason!=next.reason||previous.remainingToday!=next.remainingToday||previous.nextEligibleAt!=next.nextEligibleAt||
                visible&&next.reason=="cooldown"&&previous.serverUtc!=next.serverUtc;
        }
    }

    public sealed class LocalAdPresentationWait149 {
        bool leftGame;double focusedSeconds;
        public bool TimedOut(bool shown,bool gameFocused,float elapsedSeconds){
            // A long frame on resume is not time spent looking at the game.
            if(!gameFocused||elapsedSeconds>1f){leftGame=true;focusedSeconds=0;return false;}
            if(shown&&!leftGame)return false;
            focusedSeconds+=Math.Max(0,elapsedSeconds);
            return focusedSeconds>=(shown?5:8);
        }
    }

    // Direct-wallet builds use the SDK completion callback as client evidence.
    // Each distinct completion has a durable, idempotent receipt.
    public static class LocalRewardedPolicy143 {
        const string Source="yandex-local";const int Coins=400;
        public static AdStatus85 Status(PlayerProfile p,DateTimeOffset now){
            long seconds=now.ToUnixTimeSeconds();
            return new AdStatus85{enabled=true,available=true,rewardCoins=Coins,dailyLimit=0,claimedToday=0,remainingToday=0,cooldownSeconds=0,nextEligibleAt=seconds,serverUtc=seconds};
        }
        public static bool Claim(ProfileService service,string claim,DateTimeOffset now){
            Guid id;if(!Guid.TryParseExact(claim,"N",out id))throw new ArgumentException("Invalid ad claim");
            string key=Source+":"+now.ToUnixTimeSeconds()+":"+claim;
            return service.Change(p=>{
                if(p.rewards.Any(r=>r.source==Source&&r.key!=null&&r.key.EndsWith(":"+claim,StringComparison.Ordinal)))return false;
                return ProfileService.ApplyGrant(p,key,Source,new RewardGrant{coins=Coins});
            });
        }
    }
}
