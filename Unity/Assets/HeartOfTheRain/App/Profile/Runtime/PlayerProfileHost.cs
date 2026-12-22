using System;
using System.IO;
using System.Linq;
using UnityEngine;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Advertising;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.ServerGameplay;
using HeartOfTheRain.App.ServerRewards;
namespace HeartOfTheRain.App.Profile {
    [DisallowMultipleComponent] public sealed class PlayerProfileHost:MonoBehaviour {
        public ProfileService Service {get;private set;}
        public ServerGameSession ServerSession {get;private set;}
        public bool LocalEconomyMode {get;private set;}
        public ProfileEventFeed Events {get;private set;}
        public CampaignEventService CampaignEvents {get;private set;}
        public DailyGiftService Gifts {get;private set;}
        public PrizeWheelService PrizeWheel {get;private set;}
        public BackendGiftSession BackendGifts {get;private set;}
        public GiftSchedule Schedule {get;private set;}
        public IRainCupService Cup {get;private set;}
        public bool IsTransient {get;private set;}
        public bool Ready {get;private set;}
        public int PendingChapterChest {get;private set;}
        public int PendingChapterOpening {get;private set;}
        public bool ApplyingView {get;private set;}
        public string LastError {get;private set;}
        HomePage home;PreLevelAssets assets;long displayedDay,displayedRevision;int displayedLocale;bool refreshOnHome,startupRecovered;
        LocalRewardedInbox rewardedInbox;
        bool recoverRewardedAds=true;
        internal LocalRewardedInbox RewardedInbox {
            get {
                if(!LocalEconomyMode)return null;
                try { return rewardedInbox??(rewardedInbox=LocalRewardedInbox.OpenAndroid()); }
                catch(Exception) { return null; }
            }
        }
        RainCupSnapshot cupSnapshot;float nextCupTick;long nextLifeDue;int displayedLives,displayedMaxLives;float nextLifeRead,lifeReadDelay=5;string walletShown;
        ServerRewardsSession serverRewards;float nextServerBadgeTick,nextServerStart,serverStartDelay=10;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public WellworksService Wellworks {get;private set;}
        [NonSerialized] public IProfileRepository VerificationRepository;
        [NonSerialized] public Func<string,IDailyGiftAuthority> VerificationAuthorityFactory;
        [NonSerialized] public Func<long> VerificationCupClock;
        [NonSerialized] public Func<long> VerificationLivesClock;
        [NonSerialized] public BackendClient VerificationBackendClient;
#endif
        // Device UTC seconds for life regeneration; untrusted until a time
        // service exists (the model stalls on a clock that moved backwards).
        public long Now(){
            if(ServerSession&&ServerSession.Ready)return ServerSession.ServerTimeNow;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationLivesClock!=null)return VerificationLivesClock();
#endif
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
        // Seconds until the next life from the last applied profile, or -1.
        public long NextLifeIn=>!Ready||displayedLives>=displayedMaxLives||nextLifeDue<=0?-1:Math.Max(0,nextLifeDue-Now());
        public bool LifeDue=>Ready&&nextLifeDue>0&&displayedLives<displayedMaxLives&&Now()>=nextLifeDue;
        public void Initialize(HomePage home,PreLevelAssets assets){
            if(Service!=null)return;this.home=home;this.assets=assets;
            IProfileRepository repository=null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationBackendClient!=null&&VerificationRepository==null)throw new InvalidOperationException("Backend review requires an isolated repository");
            var first=home.GetComponent<FirstStartPage>();IsTransient=first&&first.reviewAlways&&VerificationRepository==null;
            repository=VerificationRepository;
#endif
            if(repository==null&&!IsTransient)ServerSession=ServerGameSession.Select(home);
#if HOTR_DIRECT_PAY132 && !HOTR_FIRST_MODERATION130
            LocalEconomyMode=repository==null&&!IsTransient;
            if(LocalEconomyMode){
                repository=new FileProfileRepository(Path.Combine(Application.persistentDataPath,"Profiles","Direct132-v1"),CreateDirectProfile);
                if(ServerSession)ServerSession.Changed+=ApplyServerView;
            }
#endif
            if(ServerSession&&!LocalEconomyMode){repository=ServerSession.Projection;ServerSession.Changed+=ApplyServerView;serverRewards=ServerRewardsSession.Select(ServerSession);}
            if(repository==null)repository=IsTransient?(IProfileRepository)new MemoryProfileRepository(PlayerProfile.New(assets.initialStock)):new FileProfileRepository(ProfileDirectory(),()=>PlayerProfile.New(assets.initialStock));
            Service=new ProfileService(repository,()=>Now());
            if(!IsTransient&&(!ServerSession||LocalEconomyMode))PrizeWheel=new PrizeWheelService(Service,()=>Now());
            CampaignEvents=new CampaignEventService(Service,!ServerSession||LocalEconomyMode);
            if(!ServerSession||LocalEconomyMode)Events=new ProfileEventFeed(Service);
            else{ConfigureServices(Service.Read());Apply(Service.Read());}
            Refresh();
            var page=home.GetComponent<DailyGiftPage>();if(!page)page=home.gameObject.AddComponent<DailyGiftPage>();page.Configure(home,assets,this);
            var cup=home.GetComponent<RainCupPage>();if(!cup)cup=home.gameObject.AddComponent<RainCupPage>();cup.Configure(home,assets,this);
            if(PrizeWheel!=null){
                var wheel=home.GetComponent<PrizeWheelPage>();
                if(!wheel)wheel=home.gameObject.AddComponent<PrizeWheelPage>();
                wheel.Configure(home,assets,this);
            }
            var receipts=home.GetComponent<RewardReceiptPresenter>();if(!receipts)receipts=home.gameObject.AddComponent<RewardReceiptPresenter>();receipts.Configure(home,this,assets);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public WellworksPage AttachLegacyWellworksForVerification()
        {
            if(Service==null||!home||(!IsTransient&&VerificationRepository==null))
                throw new InvalidOperationException("Legacy Wellworks verification requires an isolated profile");
            var page=home.GetComponent<WellworksPage>();
            if(page)return page;
            var config=Resources.Load<TextAsset>("HOTR_Wellworks/Schedule");
            if(!config)throw new InvalidOperationException("Missing Wellworks schedule");
            Wellworks=new WellworksService(Service,JsonUtility.FromJson<WellworksSchedule>(config.text),true);
            page=home.gameObject.AddComponent<WellworksPage>();
            page.Configure(home,assets,this);
            return page;
        }
#endif
        PlayerProfile CreateDirectProfile(){
            if(ServerSession&&ServerSession.CanCreateOfflineDirectProfile)
                return PlayerProfile.New(assets.initialStock);
            var wallet=ServerSession?.Wallet;
            return DirectEconomyMigration132.Create(wallet,ServerSession&&ServerSession.Ready,ServerSession&&ServerSession.HasPending);
        }
        void ConfigureServices(PlayerProfile player){
            if(Cup==null){Cup=new UnavailableRainCupService();
#if UNITY_EDITOR || DEVELOPMENT_BUILD || HOTR_DIRECT_PAY132
                if(!ServerSession||LocalEconomyMode)try{var resource=Resources.Load<TextAsset>("HOTR_RainCup/Rules");if(resource){Func<long> clock=()=>Now();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    clock=VerificationCupClock??clock;
#endif
                    Cup=new DevelopmentRainCupService(Service,JsonUtility.FromJson<RainCupRules>(resource.text),clock);}}catch(Exception){Cup=new UnavailableRainCupService();}
#endif
            }
            if(Schedule==null){var resource=Resources.Load<TextAsset>("HOTR_DailyGift/Schedule");if(!resource)throw new InvalidOperationException("Missing Daily Gift schedule");Schedule=JsonUtility.FromJson<GiftSchedule>(resource.text);}Schedule.Validate();
            if(Gifts!=null)return;IDailyGiftAuthority authority=new UnavailableGiftAuthority();
#if UNITY_EDITOR || DEVELOPMENT_BUILD || HOTR_DIRECT_PAY132
                if(ServerSession&&!LocalEconomyMode){ /* Server claims use the async gateway; never local ApplyGrant. */ }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                else if(VerificationBackendClient!=null){
                    if(VerificationRepository==null)throw new InvalidOperationException("Backend review requires an isolated repository");
                    BackendGifts=new BackendGiftSession(Service,VerificationBackendClient,Schedule);
                }
                else if(VerificationAuthorityFactory!=null)authority=VerificationAuthorityFactory(player.playerId);
#endif
                else{
                    var initial=new PlayerProfile{playerId=player.playerId,coins=0,starting=new int[4],tools=new int[4]};
                    string directory=LocalEconomyMode?PracticeGiftLedgerPath.Select(Path.Combine(Application.persistentDataPath,"Profiles","Direct132-v1"),player.playerId):Path.Combine(ProfileDirectory(),"DailyGiftDevelopmentAuthority");
                    IProfileRepository ledger=IsTransient?(IProfileRepository)new MemoryProfileRepository(initial):new FileProfileRepository(directory,()=>initial);
                    authority=new DevelopmentGiftAuthority(ledger,()=>Now()/86400,Schedule);
                }
#endif
            Gifts=new DailyGiftService(Service,authority,Schedule,DailyGiftLaunchPolicy.FirstEligibleDay);
        }
        static string ProfileDirectory(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return Path.Combine(Application.persistentDataPath,"Profiles","Development-v1");
#else
            return Path.Combine(Application.persistentDataPath,"Profiles","Player-v1");
#endif
        }
        public bool ReadLevelPreview(out PlayerProfile player)
        {
            // A preview can share the profile already applied to Home. Check the
            // durable revision once so an intervening grant or win still refreshes it.
            if(Ready&&(!ServerSession||LocalEconomyMode)&&!refreshOnHome&&!LifeDue&&
                (!LocalEconomyMode||!recoverRewardedAds)&&displayedDay==DateTimeOffset.UtcNow.ToUnixTimeSeconds()/86400&&
                displayedLocale==HeartOfTheRain.App.Localization.GameLocale.Revision)
            {
                try
                {
                    player=Service.Read();
                    if(player.revision==displayedRevision)return true;
                }
                catch(Exception){} // Use the normal refresh and recovery path.
            }
            return Refresh(out player);
        }
        public bool Refresh()=>Refresh(out _);
        bool Refresh(out PlayerProfile player){
            player=null;
            if(ServerSession&&!LocalEconomyMode){
                if(!ServerSession.Ready){ServerSession.RetryInitialize();Apply(Service.Read());Ready=false;if(home.LifeFeedback)home.LifeFeedback.Unavailable();LastError="Server progress is unavailable. Please try again.";return false;}
                try{var current=Service.Read();if(home.LifeFeedback)home.LifeFeedback.View.Seed(current);ConfigureServices(current);Apply(current);Ready=true;LastError="";player=current;return true;}
                catch(Exception){Ready=false;LastError="Server progress is unavailable. Please try again.";return false;}
            }
            try{var current=Service.Read();if(home.LifeFeedback)home.LifeFeedback.View.Seed(current);ConfigureServices(current);if(!startupRecovered){Service.RecoverInterrupted();startupRecovered=true;}RecoverRewardedCoins(current.playerId);Service.RegenerateLives(Now());current=Service.Read();Apply(current);Ready=true;LastError="";player=current;return true;}catch(Exception){Ready=false;if(home.LifeFeedback)home.LifeFeedback.Unavailable();LastError="Your saved game could not be loaded. Please try again.";return false;}
        }
        void RecoverRewardedCoins(string owner){
            if(!recoverRewardedAds||RewardedInbox==null)return;
            // A receipt stays available for the next profile refresh if a
            // temporary write failure prevents the grant or acknowledgement.
            try{rewardedInbox.RecoverCoins(Service,owner,DateTimeOffset.UtcNow);recoverRewardedAds=false;}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
            catch(ProfileConflictException){}
        }
        internal void ApplyExitSnapshot(PlayerProfile player){
            Apply(player,true);
            Ready=true;LastError="";
        }
        static (bool walletUnavailable,int level,int coins,int stars,int chapter,int completed,bool dailyVisible,
            bool wheelVisible,string wheelStatus) ExitPresentation(HomeState state)=>
            (state.walletUnavailable,state.currentLevel,state.coins,state.stars,state.chapterNumber,state.completedLevelsInChapter,
                state.dailyVisible,state.prizeWheelVisible,state.prizeWheelStatus);
        void Apply(PlayerProfile p,bool exitSnapshot=false){
            PendingChapterChest = !ServerSession || LocalEconomyMode ? ProfileService.NextChapterChest(p) : 0;
            PendingChapterOpening = !ServerSession || LocalEconomyMode ? p.pendingChapterOpening : 0;
            var state=home.State;
            var previous=exitSnapshot?ExitPresentation(state):default;
            state.walletUnavailable=ServerSession&&!ServerSession.Ready&&!LocalEconomyMode;state.currentLevel=HeartOfTheRain.App.PreLevel.CampaignFrontier.DisplayLevel(p.completed,p.currentLevel,assets.gameplay.boards.levels.Length);state.coins=p.coins;state.stars=p.stars;state.lives=p.lives;state.maxLives=p.maxLives;state.chapterNumber=CampaignProgression.HomeChapter(p.completed);state.completedLevelsInChapter=CampaignProgression.CompletedInChapter(p.completed);
            state.dailyVisible=false;
            state.prizeWheelVisible=PrizeWheel!=null;
            state.prizeWheelStatus=PrizeWheel!=null&&PrizeWheel.View(p).IsFree?"Ready":"Prizes";
            if(nextLifeDue!=p.livesRefillDueUnix){nextLifeRead=0;lifeReadDelay=5;}nextLifeDue=p.livesRefillDueUnix;displayedLives=p.lives;displayedMaxLives=p.maxLives;
            if(ServerSession&&!LocalEconomyMode){serverRewards.ObserveHomeScope(p.completed,Now()/86400);cupSnapshot=null;state.dailyStatus=serverRewards.HomeDailyBadge;state.cupStatus=serverRewards.HomeCupBadge;}
            else{
                // A quit only changes the attempt and lives. Keep the existing Cup
                // badge until the next Home tick rather than reopening the save here.
                if(!exitSnapshot)try{cupSnapshot=Cup.View();state.cupStatus=RainCupModel.Badge(cupSnapshot,Cup.Remaining(cupSnapshot));}catch(Exception){cupSnapshot=null;state.cupStatus="Unavailable";}
            }
            // HomeLivesFeedback patches the life counter and timer in place.
            if(!exitSnapshot||!home.LifeFeedback||!previous.Equals(ExitPresentation(state))||
                state.chapterChestPending!=(PendingChapterChest>0)){
                ApplyingView=true;try{home.ApplyState(state);}finally{ApplyingView=false;}
            }
            if(home.LifeFeedback)home.LifeFeedback.Observe(p,Now());
            displayedRevision=p.revision;
            if(!exitSnapshot){displayedDay=DateTimeOffset.UtcNow.ToUnixTimeSeconds()/86400;displayedLocale=HeartOfTheRain.App.Localization.GameLocale.Revision;refreshOnHome=false;}
        }
        // A periodic wallet read usually changes nothing: keep Home's nodes under the
        // player's finger unless something the header shows actually moved.
        void ApplyServerView(){
            if(LocalEconomyMode){if(Service!=null&&!Ready)Refresh();return;}
            if(Service==null)return;string shown=ServerSession?ServerSession.WalletDisplaySignature:null;
            if(shown!=null&&shown==walletShown&&Ready)return;walletShown=shown;Refresh();
        }
        void OnApplicationFocus(bool focused){if(focused){refreshOnHome=true;recoverRewardedAds=true;if(nextServerStart>0)nextServerStart=Time.unscaledTime;}}
        void ApplyServerRewardBadges(){var state=home.State;PatchServerBadge("daily",serverRewards.HomeDailyBadge,ref state.dailyStatus);PatchServerBadge("cup",serverRewards.HomeCupBadge,ref state.cupStatus);}
        void PatchServerBadge(string id,string value,ref string current){if(current==value)return;current=value;home.UpdateLabel(id+"-status",value);home.UpdateLabel("drawer-"+id+"-status",value);}
        // A failed start has nothing else to wake it: the failure report arrives while its own
        // start is still running, and the rest of Update needs a ready session.
        void RetryServerStart(){
            if(!ServerSession||ServerSession.Ready||ServerSession.Busy||!home.PresentationVisible)return;
            if(nextServerStart==0){nextServerStart=Time.unscaledTime+5;return;}
            if(Time.unscaledTime<nextServerStart)return;
            nextServerStart=Time.unscaledTime+serverStartDelay;serverStartDelay=Mathf.Min(serverStartDelay*2,60);ServerSession.RetryInitialize();
        }
        void Update(){RetryServerStart();if(!Ready||!home.PresentationVisible||home.RewardRevealPlaying)return;var flow=home.GetComponent<HomeLevelFlow>();if(!flow||!flow.CanOpenAppSettings)return;
            bool serverLifeDue=ServerSession&&!LocalEconomyMode&&LifeDue;
            if(refreshOnHome||displayedLocale!=HeartOfTheRain.App.Localization.GameLocale.Revision||displayedDay!=DateTimeOffset.UtcNow.ToUnixTimeSeconds()/86400||LifeDue&&!serverLifeDue){if(ServerSession&&!LocalEconomyMode&&!ServerSession.Busy)ServerSession.Refresh();Refresh();}
            // The server owns regeneration: ask it once, backing off if it fails or has
            // not moved the timer. Its reply rebuilds Home through ApplyServerView.
            else if(serverLifeDue&&Time.unscaledTime>=nextLifeRead&&!ServerSession.Busy){nextLifeRead=Time.unscaledTime+lifeReadDelay;lifeReadDelay=Mathf.Min(lifeReadDelay*2,60);ServerSession.Refresh();}
            if(ServerSession&&!LocalEconomyMode&&home.PresentationInteractable&&Time.unscaledTime>=nextServerBadgeTick){nextServerBadgeTick=Time.unscaledTime+1;serverRewards.PollHomeMetadata(home.State.completedLevelsInChapter,Now()/86400);ApplyServerRewardBadges();}
            if(cupSnapshot?.state=="Active"&&Time.unscaledTime>=nextCupTick){nextCupTick=Time.unscaledTime+1;try{long left=Cup.Remaining(cupSnapshot);if(left==0){Refresh();return;}string badge=RainCupModel.Badge(cupSnapshot,left);if(home.State.cupStatus!=badge){home.State.cupStatus=badge;bool main=home.UpdateLabel("cup-status",badge),drawer=home.UpdateLabel("drawer-cup-status",badge);if(!main&&!drawer){ApplyingView=true;try{home.ApplyState(home.State);}finally{ApplyingView=false;}}}}catch(Exception){cupSnapshot=null;}}
        }
        // Existing opt-in fixtures intentionally edit Home state. Mirror those
        // edits only into their disposable in-memory repository, never a save.
        public void ImportTransientView(HomeState state){
            if(!IsTransient||ApplyingView||!Ready)return;
            Service.Change(p=>{p.coins=state.coins;p.stars=state.stars;p.lives=state.lives;p.maxLives=state.maxLives;p.completed=Math.Min(CampaignProgression.MaxSupportedLevel,Math.Max(state.currentLevel-1,(state.chapterNumber-1)*50+state.completedLevelsInChapter));p.currentLevel=Math.Min(state.currentLevel,CampaignProgression.NextPlayable(p.completed));return true;});
            if(home.LifeFeedback)home.LifeFeedback.Observe(Service.Read(),Now());
        }
        public void ShowSaveError(Action retry,Action dismiss=null){var page=home.GetComponent<DailyGiftPage>();if(page)page.ShowError(retry,dismiss,null,ServerSession&&!LocalEconomyMode);}
        // Over Home the player can always close it, and it clears itself once the account loads.
        public void ShowHomeError(Action retry,Func<bool> settled=null){var page=home.GetComponent<DailyGiftPage>();if(page)page.ShowError(retry,()=>home.SetPresentation(true,true),settled,ServerSession&&!LocalEconomyMode);}
        void OnDestroy(){if(ServerSession)ServerSession.Changed-=ApplyServerView;}
    }
}
