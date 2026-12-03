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
        public event Action Changed;
#if UNITY_EDITOR
        [NonSerialized] public Func<AdPrivacy85,Action,IRewardedAdsProvider85> VerificationProviderFactory;
#endif
        bool Local=>localProfile&&localProfile.LocalEconomyMode;
        public bool Busy=>Local?localBusy:flow!=null&&flow.Busy;public bool Reading=>!Local&&flow!=null&&flow.Reading;public bool HasPending=>!Local&&flow!=null&&flow.Pending;
        public bool Ready=>Configured&&(Local?localProfile.Ready&&!localBusy:session&&session.Ready&&flow!=null&&!Busy);
        public AdStatus85 Status=>Local?localStatus:flow?.Status;public string Error=>Local?localError:flow?.Error;
        public int ReceivedCoins=>Local?(localRewarded?LocalRewardedPolicy143.RewardCoins:0):(flow?.Receipt?.coins??0);
        public bool Rewarded=>ReceivedCoins>0;
        public bool Configured=>config?.AllowsRewarded==true;
        bool? installed;public bool ProviderInstalled{get{if(!Configured)return false;if(installed==null)using(var p=CreateProvider(new AdPrivacy85(false)))installed=p.Installed;return installed.Value;}}
        public bool LoadingAd=>Local?localLoading:flow!=null&&flow.LoadingAd;public bool ReadFailed=>!Local&&flow!=null&&flow.ReadFailed;
        public long ServerNow=>Local?DateTimeOffset.UtcNow.ToUnixTimeSeconds():session?session.ServerTimeNow:0;public void CancelLoad(){if(Local){if(localLoading)localLoadCancel=true;}else flow?.CancelLoad();}
        public AdCardState85 Card()=>new AdCardState85{present=true,local=Local,pending=HasPending,installed=ProviderInstalled,busy=Busy,reading=Reading,loading=LoadingAd,ready=Ready,idle=Free(),readFailed=ReadFailed,rewarded=Rewarded,receivedCoins=ReceivedCoins,error=Error,status=Status,now=ServerNow};
        public static string JournalPath(string origin,string player)=>Path.Combine(Application.persistentDataPath,"ServerReview","Advertising",IdentityProtocol82.Sha(origin),player,"intent.json");
        public static bool PendingOnDisk(string origin,string player){var journal=new RewardedAdsJournal85(JournalPath(origin,player));AdIntent85 intent;string error;return journal.TryLoad(origin,player,out intent,out error)?intent!=null:error!=null;}
        public void Configure(HomePage value){home=value;localProfile=home?home.GetComponent<PlayerProfileHost>():null;installed=null;RewardedAdsConfiguration85.TryRead(out config);}
        void Post(Action action){if(action!=null)callbacks.Enqueue(action);}
        IRewardedAdsProvider85 CreateProvider(AdPrivacy85 privacy,Action nativeCompletion=null){
#if UNITY_EDITOR
            if(VerificationProviderFactory!=null)return VerificationProviderFactory(privacy,nativeCompletion);
#endif
            return new YandexRewardedAdsProvider85(config?.rewardedUnitId,privacy,Post,nativeCompletion:nativeCompletion);
        }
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
            flow=new RewardedAdsFlow85(new RewardedAdsClient85(),new RewardedAdsJournal85(JournalPath(origin,player)),Authorize,RefreshWallet,p=>CreateProvider(p),()=>Application.isFocused);flow.Changed+=Publish;
        }
        void IdentityChanged(){if(!session||session.AccountBlocked||session.PlayerId!=player||session.Origin!=origin){flow?.Invalidate();Publish();}}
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
        public void Show(){
            visible=true;
            if(Configured){
                if(Local)localStatus=ReadLocalStatus(localProfile.Ready,()=>localProfile.Service.Read(),DateTimeOffset.UtcNow);
                else{Bind();if(flow!=null&&!Busy)StartCoroutine(flow.Guard(flow.Refresh()));}
            }
            Publish();
        }
        public void Hide(){if(Busy&&!Reading)return;visible=false;}
        public void Request(string action){if(!visible||!Configured||Busy||(action!="ad:watch"&&action!="ad:retry"))return;
            if(Local){RequestLocal(action);return;}Bind();
            if(action=="ad:retry"){if(flow!=null&&Idle())StartCoroutine(flow.Guard(flow.Pending?flow.Recover():flow.Refresh()));return;}
            // The Watch video tap is the explicit request for this non-personalized ad.
            if(Ready&&ProviderInstalled&&Idle())StartCoroutine(flow.Guard(flow.Watch(new AdPrivacy85(true,false,true))));
        }
        void RequestLocal(string action){
            if(action=="ad:retry"){if(!localProfile.Ready)localProfile.Refresh();localStatus=ReadLocalStatus(localProfile.Ready,()=>localProfile.Service.Read(),DateTimeOffset.UtcNow);Publish();return;}
            if(Ready&&ProviderInstalled&&Free()&&localStatus!=null&&localStatus.available)StartCoroutine(WatchLocal());
        }
        IEnumerator WatchLocal(){
            localBusy=localLoading=true;localLoadCancel=localRewarded=false;localError=null;Publish();
            try{
                string claim=Guid.NewGuid().ToString("N");bool loaded=false,finished=false,shown=false,completed=false,closed=false;
                if(!TryPrepareLocal(claim,out var owner,out var earned))yield break;
                localProvider=CreateProvider(new AdPrivacy85(true,false,true),earned==null?null:(Action)earned.Capture);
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
                        try{
                            // Startup or focus recovery may already have
                            // committed this exact SDK completion.
                            LocalRewardedPolicy143.Claim(localProfile.Service,claim,DateTimeOffset.UtcNow,owner.playerId);
                            earned?.Acknowledge();
                            localRewarded=localProfile.Refresh();
                            if(!localRewarded)localError="AdsRewardSaveFailed";
                            localStatus=LocalRewardedPolicy143.Status(localProfile.Service.Read(),DateTimeOffset.UtcNow);
                        }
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
        // A save or inbox fault before the ad starts used to end the watch silently and return the card to
        // Watch with no message. Report it like a failed reward save instead.
        bool TryPrepareLocal(string claim,out PlayerProfile owner,out LocalRewardedInbox.EarnedReward earned){
            owner=null;earned=null;
            try{
                owner=localProfile.Service.Read();
                localStatus=LocalRewardedPolicy143.Status(owner,DateTimeOffset.UtcNow);
                if(!localStatus.available)return false;
                earned=localProfile.RewardedInbox?.PrepareCoins(owner.playerId,claim);
                return true;
            }catch(Exception){localError="AdsRewardSaveFailed";return false;}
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
        bool leftGame;double focusedSeconds,shownWithoutFocusLoss;
        // Longer than any observed Yandex carousel (60–170 s) and the verified 240 s retention, so a
        // real ad keeps its listener; an SDK that reports Shown but never takes focus and loses its
        // dismissal no longer leaves the Shop or the continue offer busy forever.
        public const double ShownWithoutFocusLossLimitSeconds=300;
        public bool TimedOut(bool shown,bool gameFocused,float elapsedSeconds){
            // A long frame on resume is not time spent looking at the game.
            if(!gameFocused||elapsedSeconds>1f){leftGame=true;focusedSeconds=0;return false;}
            if(shown&&!leftGame){shownWithoutFocusLoss+=Math.Max(0,elapsedSeconds);return shownWithoutFocusLoss>=ShownWithoutFocusLossLimitSeconds;}
            focusedSeconds+=Math.Max(0,elapsedSeconds);
            return focusedSeconds>=(shown?5:8);
        }
    }

    // Direct-wallet builds use the SDK completion callback as client evidence.
    // Each distinct completion has a durable, idempotent receipt.
    public static class LocalRewardedPolicy143 {
        const string Source="yandex-local";
        public const int RewardCoins=50;
        public static AdStatus85 Status(PlayerProfile p,DateTimeOffset now){
            long seconds=now.ToUnixTimeSeconds();
            return new AdStatus85{enabled=true,available=true,rewardCoins=RewardCoins,dailyLimit=0,claimedToday=0,remainingToday=0,cooldownSeconds=0,nextEligibleAt=seconds,serverUtc=seconds};
        }
        public static bool Claim(ProfileService service,string claim,DateTimeOffset now,string owner=null){
            Guid id;if(!Guid.TryParseExact(claim,"N",out id))throw new ArgumentException("Invalid ad claim");
            string key=Source+":"+now.ToUnixTimeSeconds()+":"+claim;
            return service.Change(p=>{
                if(owner!=null&&p.playerId!=owner)throw new InvalidOperationException("Rewarded profile changed");
                if(p.rewards.Any(r=>r.source==Source&&r.key!=null&&r.key.EndsWith(":"+claim,StringComparison.Ordinal)))return false;
                return ProfileService.ApplyGrant(p,key,Source,new RewardGrant{coins=RewardCoins});
            });
        }
    }
}
