using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using HeartOfTheRain.App.Advertising;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.ServerGameplay;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
namespace HeartOfTheRain.App.NoMoves {
    public sealed class NoMovesController:MonoBehaviour {
        GameplayScreen game;HomePage home;PlayerProfileHost profile;string attempt;Func<bool> current;Action decline;
        ServerContinueCoordinator server;DevelopmentContinueService service;NoMovesPage page;ResourceRequest request;ContinueOffer quote;bool active,busy;string operation;int balance;float nextWalletCheck;
        readonly ConcurrentQueue<Action> adCallbacks=new ConcurrentQueue<Action>();
        RewardedAdsConfiguration85 adConfiguration;
        IRewardedAdsProvider85 adProvider;
        RewardedContinueOffer completedAd;
        LocalRewardedInbox.EarnedReward earnedAd;
        bool adSupportChecked,adSupported;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [NonSerialized] public Func<IRewardedAdsProvider85> VerificationRewardedProviderFactory;
#endif
        public bool Active=>server?server.Active:active;public NoMovesPage Page=>server?server.Page:page;public ContinueOffer Offer=>server?server.Offer:quote;
        public void Configure(GameplayScreen game,HomePage home,PlayerProfileHost profile,string attempt,Func<bool> current,Action decline){
            this.game=game;this.home=home;this.profile=profile;this.attempt=attempt;this.current=current;this.decline=decline;
            if(profile.ServerSession&&!profile.LocalEconomyMode){server=gameObject.AddComponent<ServerContinueCoordinator>();server.Configure(game,home,profile,current,decline);return;}
            page=gameObject.AddComponent<NoMovesPage>();page.home=home;page.Requested=Request;
            // Start loading while the player is still playing, so the notice
            // cannot open with the temporary solid-blue fallback surface.
            request=NoMovesAssets.LoadAsync();
        }
        bool Valid=>game&&current!=null&&current();
        // The End Level save failed and the player chose to stay: give the notice back.
        // The board stays blocked because it has no moves left.
        public void ExitDeclined(){if(server||!active||!Valid)return;busy=false;page.SetBusy(false);}
        public void Open(bool restoring=false){
            if(server){server.Open(restoring);return;}
            if(active||!Valid)return;
            if(request==null)request=NoMovesAssets.LoadAsync();
            active=true;busy=true;quote=null;operation=null;balance=home.State.coins;
            page.Status="";page.RewardedContinueStatus=null;
            game.ReviewInputBlocked=true;game.SetPause(true);
            if(!restoring){
                if(request.isDone)page.BindArt(request.asset as NoMovesAssets);
                page.ShowExhaustionNotice(balance);
            }
            StartCoroutine(Begin(restoring));
        }
        IEnumerator Begin(bool restoring){
            // Present the notice before preparing the save or applying loaded art.
            yield return null;
            if(!request.isDone)yield return request;
            if(!active||!Valid)yield break;
            page.BindArt(request.asset as NoMovesAssets);
            bool enabled=profile.LocalEconomyMode;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            enabled=profile.BackendGifts==null;
#endif
            if(!page.art||!page.art.continuePrefab||!page.art.notice||!page.art.chrome){busy=false;page.Show("error",null,home.State.coins,false);yield break;}
            page.Show("loading",null,balance,true);
            service=new DevelopmentContinueService(profile.Service,page.art.rules,profile.Now,n=>JsonUtility.FromJson<LevelData>(game.uiAssets.boards.levels[n-1].text),enabled,a=>VersionedLevel117.ResolveLocalContinue(game.uiAssets.boards,a.level,a.config));
            if(!restoring){
                BoardCheckpoint board=null;
                long time=0;
                if(!Try(()=>{board=game.Model.Checkpoint();time=profile.Now();},()=>StartCoroutine(Begin(false))))yield break;
                var definition=game.Model.Level;
                var localService=service;
                string id=attempt;
                var prepare=Task.Run(()=>localService.PrepareExhaustion(id,board,definition,time));
                while(!prepare.IsCompleted)yield return null;
                if(!active||!Valid){_=prepare.Exception;yield break;}
                if(!Try(()=>{
                    var prepared=prepare.GetAwaiter().GetResult();
                    quote=prepared.offer;balance=prepared.balance;
                },()=>StartCoroutine(Begin(false))))yield break;
                busy=false;Show("offer");
                yield break;
            }
            AttemptRecord saved=null;
            if(!Try(()=>{
                profile.RewardedInbox?.RecoverContinue(service,profile.Service.Read().playerId,attempt);
                saved=service.Read(attempt);
            },()=>StartCoroutine(Begin(true))))yield break;
            operation=saved.continuation.pending;
            if(!string.IsNullOrEmpty(operation)){Reconcile();yield break;}
            if(saved.continuation.phase=="Purchased"){
                var receipt=saved.continuation.receipts.Last(r=>r.outcome=="Applied");Apply(receipt);yield break;
            }
            if(!Try(()=>quote=service.Quote(attempt),RefreshOffer))yield break;
            if(!Valid||!active)yield break;
            if(quote!=null)balance=quote.balance;
            busy=false;Show(saved.continuation.view=="shop"?"shop":"offer");
        }
        bool Try(Action action,Action retry){try{action();return true;}catch(Exception){page.SetBusy(true);profile.ShowSaveError(()=>{if(!Valid||!active)return;page.SetBusy(false);retry();});return false;}}
        void Show(string screen){if(!Valid||!active)return;try{
            page.RewardedContinueAvailable=screen=="offer"&&quote!=null&&RewardedAdSupported();
            page.Show(screen,quote,balance,busy);
        }catch(Exception){Unknown();}}
        void RefreshOffer(){if(!Valid||!active||service==null)return;if(!Try(()=>quote=service.Quote(attempt),RefreshOffer))return;if(profile.Refresh())balance=home.State.coins;else if(quote!=null)balance=quote.balance;busy=false;Show("offer");}
        public void Request(string action){if(server){server.Request(action);return;}try{Handle(action);}catch(Exception){Unknown();}}
        void Handle(string action){
            if(!active||!Valid||busy||page.Screen=="notice"||page.Screen=="waiting")return;
            if(page.Screen=="unknown"&&action!="check")return;
            if(action=="play"&&page.Screen!="offer")return;
            if(action=="store"&&page.Screen!="shop")return;
            if(action=="check"&&page.Screen!="unknown")return;
            if(action=="retryQuote"&&page.Screen=="error"){if(service!=null)RefreshOffer();else{busy=true;page.Show(page.art&&page.art.continuePrefab?"loading":"waiting",null,home.State.coins,true);request=NoMovesAssets.LoadAsync();StartCoroutine(Begin(false));}return;}
            if(action=="back"){
                if(page.Screen=="shop"){if(Try(()=>service.SetView(attempt,"offer"),()=>Request("back")))RefreshOffer();}
                else if(page.Screen=="confirm")Show("offer");else Show("confirm");return;
            }
            if(action=="end"){if(page.Screen!="confirm")return;busy=true;page.SetBusy(true);decline();return;}
            if(action=="shop"){if(Try(()=>service.SetView(attempt,"shop"),()=>Request("shop")))Show("shop");return;}
            if(action=="store"){page.Status=NoMovesText.T("storeUnavailable");Show("shop");return;}
            if(action=="check"){if(completedAd!=null)RecoverRewardedContinue();else Reconcile();return;}
            if(action=="watchAd"){
                if(page.Screen=="offer"&&quote!=null&&page.RewardedContinueAvailable)StartRewardedContinue();
                return;
            }
            if(action!="play")return;
            if(quote==null){Show("confirm");return;}
            if(profile.Service.Read().coins<quote.cost){Request("shop");return;}
            if(quote.expires<=profile.Now()){RefreshOffer();page.Status=NoMovesText.T("updated");Show("offer");return;}
            busy=true;page.SetBusy(true);
            try{operation=service.Prepare(attempt,quote.id);}
            catch(InvalidOperationException){busy=false;page.SetBusy(false);RefreshOffer();return;}
            catch(Exception){Unknown();return;}
            Reconcile();
        }
        bool RewardedAdSupported(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationRewardedProviderFactory!=null)return true;
#endif
            if(!adSupportChecked){
                adSupportChecked=true;
                if(RewardedAdsConfiguration85.TryRead(out adConfiguration)){
                    using(var provider=CreateAdProvider())adSupported=provider?.Installed==true;
                }
            }
            return adSupported;
        }
        IRewardedAdsProvider85 CreateAdProvider(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationRewardedProviderFactory!=null)return VerificationRewardedProviderFactory();
#endif
            if(adConfiguration?.AllowsRewarded!=true)return null;
            // The labeled Watch ad choice is explicit opt-in. Match the Shop
            // provider's non-personalized and age-restricted settings.
            return new YandexRewardedAdsProvider85(adConfiguration.rewardedUnitId,new AdPrivacy85(true,false,true),adCallbacks.Enqueue,
                nativeCompletion:earnedAd==null?null:(Action)earnedAd.Capture);
        }
        void StartRewardedContinue(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationRewardedProviderFactory==null)
#endif
            if(Application.internetReachability==NetworkReachability.NotReachable){ShowAdFailure("adUnavailable");return;}
            RewardedContinueOffer watch;
            try{
                watch=service.PrepareRewarded(attempt);
                earnedAd=profile.RewardedInbox?.PrepareContinue(profile.Service.Read().playerId,watch.operation,watch.attempt,watch.beforeHash);
            }
            catch(InvalidOperationException){RefreshOffer();return;}
            busy=true;
            page.RewardedContinueStatus="adLoading";
            Show("offer");
            if(page.Screen=="offer"&&busy)StartCoroutine(WatchRewardedContinue(watch));
        }
        IEnumerator WatchRewardedContinue(RewardedContinueOffer watch){
            bool loaded=false,loadFinished=false,shown=false,finished=false,failed=false;
            ContinueReceipt receipt=null;
            try{
                if(!TryLoadAd((ok,reason)=>{if(!loadFinished){loaded=ok;loadFinished=true;}})){
                    ShowAdFailure("adUnavailable");yield break;
                }
                float deadline=Time.realtimeSinceStartup+50;
                while(Valid&&active&&!loadFinished&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!Valid||!active)yield break;
                if(!loaded){ShowAdFailure("adUnavailable");yield break;}
                void OnSignal(RewardedSignal85 signal){
                    if(!Valid||!active||finished)return;
                    switch(signal){
                        case RewardedSignal85.Shown:shown=true;break;
                        case RewardedSignal85.CompletedInfoOnly:
                            if(!shown||completedAd!=null)return;
                            // Save on the reward callback, even if the full-screen
                            // activity is still open. Apply to the live board on return.
                            completedAd=watch;
                            receipt=TrySaveRewardedContinue();
                            if(receipt!=null){page.RewardedContinueStatus="adApplying";page.SetBusy(true);}
                            break;
                        case RewardedSignal85.Failed:failed=true;finished=true;break;
                        case RewardedSignal85.Closed:finished=true;break;
                    }
                }
                try{adProvider.Show(OnSignal);}
                catch(Exception){OnSignal(RewardedSignal85.Failed);}
                var presentation=new LocalAdPresentationWait149();
                while(Valid&&active&&!finished&&!presentation.TimedOut(shown,Application.isFocused,Time.unscaledDeltaTime))
                    yield return null;
            }finally{
                finished=true;
                adProvider?.Dispose();
                adProvider=null;
            }
            if(!Valid||!active)yield break;
            if(completedAd==null){earnedAd=null;ShowAdFailure(failed||!shown?"adUnavailable":"adIncomplete");yield break;}
            FinishRewardedContinue(receipt);
        }
        bool TryLoadAd(Action<bool,string> callback){
            try{
                adProvider=CreateAdProvider();
                if(adProvider==null||!adProvider.Installed)return false;
                adProvider.Load(callback);
                return true;
            }catch(Exception){return false;}
        }
        ContinueReceipt TrySaveRewardedContinue(){
            try{
                var receipt=service.GrantRewarded(completedAd,earnedAd?.Owner);
                earnedAd?.Acknowledge();
                return receipt;
            }
            catch(Exception){return null;}
        }
        void RecoverRewardedContinue(){
            busy=true;
            page.SetBusy(true);
            FinishRewardedContinue(TrySaveRewardedContinue());
        }
        void FinishRewardedContinue(ContinueReceipt receipt){
            if(receipt==null){page.RewardedContinueStatus="adChecking";Unknown();return;}
            page.RewardedContinueStatus=null;
            completedAd=null;
            earnedAd=null;
            Apply(receipt);
        }
        void ShowAdFailure(string status){
            if(!Valid||!active)return;
            busy=false;
            page.RewardedContinueStatus=status;
            Show("offer");
        }
        void Unknown(){busy=false;page.Status="";page.Show("unknown",quote,balance,false);}
        void Reconcile(){
            if(!Valid||!active||service==null)return;busy=true;page.SetBusy(true);
            try{
                var saved=service.Read(attempt);operation=saved.continuation.pending;
                if(string.IsNullOrEmpty(operation)){
                    var committed=saved.continuation.receipts.LastOrDefault(r=>r.outcome=="Applied");
                    if(saved.continuation.phase=="Purchased"&&committed!=null){Apply(committed);return;}
                    // A failed prepare may never have committed. Reading the
                    // durable local store resolves it; no network is in flight.
                    busy=false;RefreshOffer();return;
                }
                var receipt=service.Purchase(attempt,operation);
                if(receipt.outcome=="Applied"){Apply(receipt);return;}
                service.Acknowledge(attempt,operation);operation=null;busy=false;RefreshOffer();if(receipt.outcome=="InsufficientCoins")Request("shop");
            }catch(Exception){Unknown();}
        }
        void Apply(ContinueReceipt receipt){
            try{
                if(!Valid||!active||receipt.attempt!=attempt)return;game.ApplyContinuation(receipt);service.Acknowledge(attempt,receipt.operation);
                if(!profile.Refresh())throw new InvalidOperationException("Profile view unavailable");
                active=false;busy=false;operation=null;page.Hide();game.SetPause(false);game.ReviewInputBlocked=false;
            }catch(Exception){Unknown();}
        }
        void Update(){
            for(int count=0;count<32&&adCallbacks.TryDequeue(out var callback);count++)callback();
            if(!active||busy||service==null||!Valid||(page.Screen!="offer"&&page.Screen!="shop")||Time.unscaledTime<nextWalletCheck)return;
            // Each check reads, hashes and parses the whole save file. Once a second still shows
            // coins bought from the shop view promptly.
            nextWalletCheck=Time.unscaledTime+1f;
            try{int coins=profile.Service.Read().coins;if(coins!=balance){balance=coins;Show(page.Screen);}}catch(Exception){Unknown();}
        }
        void OnDestroy(){adProvider?.Dispose();if(page)page.Hide();}
    }
}
