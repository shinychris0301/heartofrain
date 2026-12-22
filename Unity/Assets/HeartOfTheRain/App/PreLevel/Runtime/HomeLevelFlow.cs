using System;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.GameplayLoading;
using System.Collections;
using System.Linq;
using UnityEngine;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Settings;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.EndLevel;
using HeartOfTheRain.App.LevelComplete;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Profile;
namespace HeartOfTheRain.App.PreLevel
{
    [DisallowMultipleComponent]
    public sealed partial class HomeLevelFlow:MonoBehaviour
    {
        public HomePage home;public PreLevelAssets assets;public GameplaySettingsAssets settingsAssets;public EndLevelAssets endLevelAssets;
        PreLevelSession session;PreLevelModal modal;CampaignFrontierNotice frontierNotice;GameplayScreen gameplay;readonly LevelCompleteSession completion=new LevelCompleteSession();
        ChapterChestView chapterChest;FirstStartPage firstStart;HeartOfTheRain.App.Launch.LaunchPage launchPage;
        bool chapterHomeQueued,chapterOpeningActive;
        bool ChapterBlocksStart=>chapterHomeQueued||chapterOpeningActive||chapterChest||
            (profile&&(profile.PendingChapterOpening>0||profile.PendingChapterChest>0));
        readonly BoosterInventory tools=new BoosterInventory();bool failureSettled;int completionSerial;
        PlayerProfileHost profile;string attemptId;readonly ToolSpendReconciliation toolSpend=new ToolSpendReconciliation();bool finishingLaunch;
        string refillKey;float nextLifeTick;
        GameplayLoadingPage loading;PreLevelTicket launchTicket;int launchGeneration;ResourceRequest artRequest;float launchDeadline,pausedAt=-1;
        AudioSource preLevelSound;
        public GameplayLoadingPage Loading=>loading;
        long? cupWinTime;bool cupWinTimeCaptured;
        // Snapshots are read from a button handler: a transient read failure
        // falls back to the in-memory stock instead of throwing out of the click.
        public int[] ToolStockSnapshot(){int[] stock=null;try{if(profile&&profile.Ready)stock=(int[])profile.Service.Read().tools.Clone();}catch(Exception){}return stock??new[]{tools.hammer,tools.axe,tools.ram,tools.atlas};}
        public PreLevelViewData Preview {get{return session==null?null:session.View;}}
        public bool Playing {get{return gameplay&&gameplay.Ready;}}
        public bool CanOpenAppSettings {get{return session!=null&&!session.IsOpen&&!gameplay&&!savingExit&&!session.View.busy&&!completion.IsOpen&&!chapterHomeQueued&&!chapterOpeningActive&&!chapterChest&&(!loading||!loading.IsVisible);}}
        internal bool CanOpenDailyGift => CanOpenDailyGiftDuringStartup && (!launchPage || !launchPage.isActiveAndEnabled);
        internal bool CanOpenDailyGiftDuringStartup => CanOpenAppSettings && !openQueued && !ChapterBlocksStart &&
            (!firstStart || (firstStart.Initialized && !firstStart.IsVisible)) &&
            (!frontierNotice || !frontierNotice.IsVisible);
        public int[] StartingStockSnapshot(){int[] stock=null;try{if(profile&&profile.Ready)stock=(int[])profile.Service.Read().starting.Clone();}catch(Exception){}return stock??(session==null?new int[4]:Enumerable.Range(0,4).Select(i=>session.Count(i)).ToArray());}
        public bool RetryVisible {get{return session!=null&&session.IsOpen&&session.View.retry&&modal&&modal.IsVisible;}}
        void Start()
        {
            if(!home||!assets||!assets.home||!assets.gameplay){Debug.LogError("Assign Home and PreLevelAssets.",this);enabled=false;return;}
            home.Build();profile=home.GetComponent<PlayerProfileHost>();if(!profile)profile=home.gameObject.AddComponent<PlayerProfileHost>();profile.Initialize(home,assets);
            session=new PreLevelSession(profile.Ready?profile.Service.Read().starting:assets.initialStock);SyncTools();modal=gameObject.AddComponent<PreLevelModal>();modal.home=home;modal.assets=assets;modal.Requested=Handle;
            frontierNotice=gameObject.AddComponent<CampaignFrontierNotice>();frontierNotice.home=home;frontierNotice.assets=assets;
            firstStart=home.GetComponent<FirstStartPage>();
            launchPage=FindFirstObjectByType<HeartOfTheRain.App.Launch.LaunchPage>();
            loading=gameObject.AddComponent<GameplayLoadingPage>();loading.home=home;loading.levelAssets=assets;loading.font=assets.home.boldFont;loading.fontRoles=assets.home.fontRoles;loading.RetryRequested=RetryLoading;loading.BackRequested=BackFromLoading;loading.Prepare();
            if(settingsAssets&&settingsAssets.menuMusic){
                var music=home.gameObject.GetComponent<HomeMusicPlayer>();
                if(!music)music=home.gameObject.AddComponent<HomeMusicPlayer>();
                music.Configure(settingsAssets.menuMusic,()=>this&&!gameplay&&!completion.IsOpen&&
                    (!firstStart||firstStart.Initialized&&!firstStart.IsVisible)&&
                    !VictoryCelebrationPlayer.HasSoundTail(home));
            }
            home.PreLevelRequested.AddListener(OpenHomeLevel);home.NavigationRequested.AddListener(OpenLives);
            StartCoroutine(M68CelebrationAssets.Warmup());
            if(Server)StartCoroutine(AwaitServerRestore());
            else if(profile.Ready&&profile.Service.Read().attempts.Any(a=>a.state=="Started"&&ContinueJournal.Restorable(a)))StartCoroutine(RestoreContinueAttempt());
        }
        void OpenLives(string action)
        {
            if(action!="lives"||!CanOpenAppSettings||(Server&&Server.Busy))return;
            if(WaitingForAccount){AfterAccount(()=>OpenLives(action));return;}
            if(!profile.Refresh()){profile.ShowHomeError(()=>OpenLives(action),AccountSettled);return;}
            home.ShowEvents(false);session.OpenLives(home.State.lives,home.State.maxLives);SyncLifeTimer();home.SetPresentation(true,false);modal.Show(session.View);
        }
        void OpenHomeLevel(int ignored)
        {
            if(openQueued||!CanOpenAppSettings||ChapterBlocksStart)return;
            PlayPreLevelSound(assets.startGameplaySound);
            OpenCurrent();
        }
        public void OpenCurrent()=>OpenRequested(null);
        public void Open(int level)=>OpenRequested(level);
        void OpenRequested(int? level){
            if(ChapterBlocksStart)return;
            if(WaitingForAccount){AfterAccount(()=>OpenRequested(level));return;}
            OpenPreview(level,false);
        }
        bool WaitingForAccount=>Server&&(!Server.Ready||home.State.walletUnavailable);
        bool AccountSettled()=>Server&&Server.Ready&&!Server.Busy;
        const float AccountWaitSeconds=2;
        // A brief wait is normal on every cold start. Past that, say so instead of ignoring the tap.
        void AfterAccount(Action proceed){if(!openQueued){openQueued=true;StartCoroutine(AwaitAccount(proceed));}}
        IEnumerator AwaitAccount(Action proceed){
            Server.RetryInitialize();float deadline=Time.unscaledTime+AccountWaitSeconds;
            while(Server&&!Server.Ready&&Time.unscaledTime<deadline)yield return null;
            openQueued=false;if(!Server||!home.PresentationInteractable)yield break;
            if(!Server.Ready||!profile.Refresh()){profile.ShowHomeError(proceed,AccountSettled);yield break;}
            proceed();
        }
        // A wallet read or authorization is brief: honour the player's tap once it ends.
        bool openQueued;
        System.Collections.IEnumerator OpenWhenServerIdle(int? level,bool retry){
            float deadline=Time.unscaledTime+20;while(Server&&Server.Busy&&Time.unscaledTime<deadline)yield return null;
            openQueued=false;if(Server&&!Server.Busy&&home.PresentationInteractable)OpenPreview(level,retry);
        }
        void OpenPreview(int? requestedLevel,bool retry,PlayerProfile player=null)
        {
            if(session==null||gameplay||session.View.busy||completion.IsOpen||ChapterBlocksStart||(loading&&loading.IsVisible))return;
            if(Server&&Server.Busy){if(!openQueued){openQueued=true;StartCoroutine(OpenWhenServerIdle(requestedLevel,retry));}return;}
            if(player==null&&!profile.ReadLevelPreview(out player)){if(home.PresentationInteractable)profile.ShowHomeError(()=>OpenPreview(requestedLevel,retry),AccountSettled);else profile.ShowSaveError(()=>OpenPreview(requestedLevel,retry));return;}
            if(ChapterBlocksStart)return;
            // Home follows the latest progress. A retry or selected replay keeps its explicit level.
            int available=assets.gameplay.boards.levels.Length;
            int level=requestedLevel??CampaignFrontier.DisplayLevel(player.completed,player.currentLevel,available);
            if(level>available){
                if(CampaignFrontier.IsBeyondAvailable(level,player.completed,available))frontierNotice.Show();
                return;
            }
            if(level<1)return;
            var asset=assets.gameplay.boards.levels[level-1];
            var data=asset?JsonUtility.FromJson<LevelData>(asset.text):null;
            if(!VersionedLevel117.MatchesNumber(data,level)){
                profile.ShowHomeError(()=>OpenPreview(requestedLevel,retry));
                return;
            }
            session.RefreshStock(player.starting);SyncTools(player.tools);
            bool rewardEligible=level==player.completed+1;
            session.Open(level,player.lives,data.goals.Select(g=>new PreLevelGoal{family=g.family,count=g.count}).ToArray(),rewardEligible?assets.rewardCoins:0,rewardEligible?assets.rewardStars:0,retry:retry,definition:data);
            SyncLifeTimer();home.SetPresentation(true,false);modal.Show(session.View);EnsureLoadingArt();
        }
        int CompletedLevels()=>Math.Max(home.State.currentLevel-1,(home.State.chapterNumber-1)*50+home.State.completedLevelsInChapter);
        // Loading-only decoration preloads behind the modal and releases at handoff.
        // Tip icons are shared with gameplay and stay available to the board.
        void EnsureLoadingArt(){if(!loading||loading.art||artRequest!=null)return;artRequest=GameplayLoadingAssets.LoadAsync();StartCoroutine(AwaitLoadingArt(artRequest));}
        IEnumerator AwaitLoadingArt(ResourceRequest request){
            yield return request;var art=request.asset as GameplayLoadingAssets;
            if(artRequest!=request||!loading){if(artRequest!=request&&art)art.Release();yield break;}
            artRequest=null;if(!art)yield break;loading.art=art;loading.Rebuild();
        }
        void ReleaseLoadingArt(){artRequest=null;if(!loading||!loading.art)return;var art=loading.art;loading.art=null;loading.Rebuild();art.Release();}
        void OnApplicationPause(bool paused){
            float now=Time.realtimeSinceStartup;
            if(paused){if(pausedAt<0)pausedAt=now;}
            else if(pausedAt>=0){launchDeadline+=now-pausedAt;pausedAt=-1;}
        }
        void SyncLifeTimer(){if(session==null||!session.IsOpen)return;long seconds=profile.NextLifeIn;session.RefreshLifeTimer(seconds<0?-1:(int)Math.Min(int.MaxValue,seconds),session.View.lives<=0&&home.State.coins>=LifeRules.RefillCoins,LifeRules.RefillCoins);}
        void Update()
        {
            if(session==null||!session.IsOpen||session.View.busy)return;
            if(session.View.lives!=home.State.lives){RefreshLifeState();modal.Show(session.View);return;}
            // At zero lives the modal counts down once a second and picks up
            // the credited life when it is due.
            if((session.View.lives>0&&!session.View.livesOnly)||session.View.lives>=home.State.maxLives||Time.unscaledTime<nextLifeTick)return;nextLifeTick=Time.unscaledTime+1;
            int beforeLives=session.View.lives,before=session.View.nextLifeSeconds;bool refill=session.View.canRefill;
            if(profile.LifeDue){if(Server)RefreshServerLifeDue();else if(profile.Refresh())RefreshLifeState();}
            SyncLifeTimer();
            if(session.View.lives!=beforeLives||session.View.nextLifeSeconds!=before||session.View.canRefill!=refill)modal.Show(session.View);
        }
        void RefreshLifeState()
        {
            session.RefreshLives(home.State.lives);
            if(session.View.livesOnly){session.View.maxLives=home.State.maxLives;if(session.View.lives>0)session.View.message="";}
            SyncLifeTimer();
        }
        // Paid refill at zero lives (LifeRules). The key makes a retry after a
        // lost save confirmation return the same receipt instead of debiting twice.
        void RefillLives()
        {
            if(session==null||!session.IsOpen||session.View.busy||session.View.lives>0)return;
            if(Server){ServerRefill();return;}
            string key=refillKey??(refillKey=Guid.NewGuid().ToString("N"));
            try{profile.Service.RefillLives(key,profile.Now());refillKey=null;}
            catch(InvalidOperationException ex){refillKey=null;session.View.message=ex.Message=="Not enough coins"?"Not enough coins":"No lives remaining";}
            catch(Exception){profile.ShowSaveError(RefillLives);return;}
            if(!profile.Refresh()){profile.ShowSaveError(RefillLives);return;}
            RefreshLifeState();if(session.View.lives>0)session.View.message="";modal.Show(session.View);
        }
        void Handle(string action)
        {
            if(string.IsNullOrEmpty(action))return;
            if(gameplay||(loading&&loading.IsVisible))return;
            if(session!=null&&session.View.livesOnly&&action!="close"&&action!="refill")return;
            if(action=="close")
            {if(session.Close()){modal.Hide();home.SetPresentation(true,true);ReleaseLoadingArt();}return;}
            if(action.StartsWith("toggle:",StringComparison.Ordinal))
            {
                if(int.TryParse(action.Substring(7),out int index)&&session.Toggle(index))
                    PlayPreLevelSound(assets.boosterSelectSound);
                modal.Show(session.View);
                return;
            }
            if(action=="refill"){RefillLives();return;}
            if(action=="play")
            {
                if(ChapterBlocksStart)return;
                session.RefreshLives(home.State.lives);
                PreLevelTicket ticket;
                if(session.TryBegin(out ticket)){
                    PlayPreLevelSound(assets.startGameplaySound);
                    BeginLoading(ticket,false);
                }
                else modal.Show(session.View);
            }
        }
        void PlayPreLevelSound(AudioClip clip)
        {
            if(!clip||PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.sound",1)==0)return;
            if(!preLevelSound)
            {
                preLevelSound=gameObject.AddComponent<AudioSource>();
                preLevelSound.playOnAwake=false;
                preLevelSound.spatialBlend=0;
            }
            preLevelSound.PlayOneShot(clip,.75f);
        }
        void BeginLoading(PreLevelTicket ticket,bool keepTip){
            attemptId=Guid.NewGuid().ToString("N");toolSpend.BeginAttempt(attemptId);cupWinTimeCaptured=false;cupWinTime=null;
            launchTicket=ticket;int generation=++launchGeneration;
            // Both power kinds are available in current M46 matching rules, without a level unlock gate.
            bool hints=PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.hints",1)!=0;
            loading.Begin(hints,true,true,keepTip);modal.Hide();
            StartCoroutine(ReserveAfterFrame(ticket,generation));
        }
        IEnumerator ReserveAfterFrame(PreLevelTicket ticket,int generation){
            // Let the opaque overlay reach a rendered frame before any profile IO or board work.
            yield return null;if(!CurrentLaunch(ticket,generation))yield break;ReserveAndLaunch(ticket,generation);
        }
        bool CurrentLaunch(PreLevelTicket ticket,int generation)=>generation==launchGeneration&&ReferenceEquals(launchTicket,ticket);
        void ReserveAndLaunch(PreLevelTicket ticket,int generation){
            if(!CurrentLaunch(ticket,generation))return;
            if(gameplay){FailLaunch(ticket,generation);return;}
            if(Server){ServerReserve(ticket,generation);return;}
            try{profile.Service.Reserve(attemptId,ticket.level,ProfileJson.Hash(assets.gameplay.boards.levels[ticket.level-1].text),ticket.chosen.Select(v=>v?1:0).ToArray(),assets.rewardCoins,assets.rewardStars);}
            catch(InvalidOperationException ex) when(ProfileService.IsReservationRule(ex.Message)){
                profile.Refresh();session.RefreshLives(home.State.lives);session.Fail(ticket,ex.Message);launchTicket=null;loading.Hide();modal.Show(session.View);return;
            }
            catch(Exception){
                bool saved=false;
                try{saved=profile.Service.Read().attempts.Any(a=>a.id==attemptId&&a.state=="Reserved");}
                catch(Exception){profile.ShowSaveError(()=>ReserveAndLaunch(ticket,generation));return;}
                if(!saved){FailLaunch(ticket,generation);return;}
            }
            StartCoroutine(Launch(ticket,generation));
        }
        IEnumerator Launch(PreLevelTicket ticket,int generation)
        {
            if(!CurrentLaunch(ticket,generation))yield break;
            var go=new GameObject("Level "+ticket.level);gameplay=go.AddComponent<GameplayScreen>();
            gameplay.PlayerAvatar=home.PlayerAvatar;
            gameplay.uiAssets=assets.gameplay;gameplay.initialLevel=ticket.level;gameplay.initialSeed=Server?(uint)Server.Attempt.seed:ProfileService.AttemptSeed(attemptId);gameplay.showLevelIntro=false;gameplay.SharedToolInventory=tools;gameplay.OpeningRamReducedMotion425=()=>home.State.reduceMotion;failureSettled=false;
            gameplay.pendingStartingPowers=(int[])ticket.powerKinds.Clone();gameplay.ReviewInputBlocked=true;gameplay.SettingsBlocked=()=>launchTicket!=null||serverToolPending;gameplay.RecoverFirstPresentationFault=Server;
            if(Server){
                // The attempt is already reserved: a version this app cannot resolve must fail the launch cleanly, not kill the coroutine.
                try{
                    gameplay.RestoredLevelConfiguration=RetainedLevel(ticket.level,Server.Attempt.configHash);
                    gameplay.RestoredLevelGraphics=VersionedLevel117.ResolveGraphics(assets.gameplay.boards,ticket.level,Server.Attempt.configHash);
                }catch(Exception){FailLaunch(ticket,generation);yield break;}
            }
            var source=gameplay;gameplay.ModelTurnAccepted+=turn=>CommitWonModel(source);
            gameplay.CommitToolSpend=CommitTool;ObserveServerActions(source);
            gameplay.ToolPurchaseRequested=kind=>OfferTool(source,kind);
            const float launchStallSeconds=15;
            int progress=gameplay.InitializationProgress;
            launchDeadline=(pausedAt>=0?pausedAt:Time.realtimeSinceStartup)+launchStallSeconds;
            while(CurrentLaunch(ticket,generation)&&gameplay&&!gameplay.InitializationComplete){
                if(pausedAt<0){
                    int current=gameplay.InitializationProgress;
                    if(current!=progress){
                        progress=current;
                        launchDeadline=Time.realtimeSinceStartup+launchStallSeconds;
                    }else if(Time.realtimeSinceStartup>=launchDeadline)break;
                }
                yield return null;
            }
            if(!CurrentLaunch(ticket,generation))yield break;
            // Readiness includes all resources and the one-shot model grant, not hidden creation playback.
            if(!gameplay||!gameplay.InitializationComplete||!gameplay.HasStartedWithPowers||!string.IsNullOrEmpty(gameplay.StartingPowerError))
            {FailLaunch(ticket,generation);yield break;}
            if(gameplay.CurrentLevel!=ticket.level||!VersionedLevel117.MatchesNumber(gameplay.Model?.Level,ticket.level))
            {FailLaunch(ticket,generation);yield break;}
            // The hosted replay worker does not yet recognize free opening
            // tutorial commands. Do not start an attempt it cannot reproduce.
            if(Server&&(gameplay.Model.LaserOpeningPending442||gameplay.Model.OpeningAtlasPending||gameplay.Model.OpeningRamPending||gameplay.Model.OpeningAxePending)){FailLaunch(ticket,generation);yield break;}
            // Introductions use the ready board and existing HUD, while the attempt
            // is still only Reserved. Closing the app here cannot charge a started loss.
            int completed=CompletedLevels();
            var introductions=ObstacleIntroductionRules.Plan(gameplay.Model.Level,completed,session.View.retry,false);
            bool teachMatch=!session.View.retry && ticket.level>completed && GameplayScreen.HasMatchLesson(ticket.level);
            // Read optional history only for a newcomer card, never on ordinary launches.
            // A history read fault may repeat a card; CommitStart still guards the financial start.
            if((introductions.Length>0||teachMatch)&&!Server){try{
                if(profile.Service.Read().attempts.Any(a=>a.id!=attemptId&&a.level==ticket.level&&a.state!="Reserved"&&a.state!="Cancelled")){introductions=new ObstacleIntroductionCard[0];teachMatch=false;}
            }catch(Exception){}}
            if(introductions.Length>0){
                modal.Hide();home.SetPresentation(false,false);loading.Hide();ReleaseLoadingArt();
                var hud=gameplay.GetComponent<GameplayHUD>();
                foreach(var card in introductions){
                    bool dismissed=false;hud.ShowObstacleIntroduction(card,()=>dismissed=true,gameplay.ObstacleIntroductionSprite(card.ArtKey),home.State.reduceMotion);
                    while(CurrentLaunch(ticket,generation)&&gameplay&&!dismissed)yield return null;
                    if(!CurrentLaunch(ticket,generation)||!gameplay)yield break;
                    if(card.Family=="camera"&&gameplay.Model.Level.cameraBindingVersion==1)gameplay.BeginCameraLesson();
                }
                gameplay.SetPause(false);
            }
            if(teachMatch)gameplay.BeginMatchLesson();
            CompleteLaunch(ticket,generation);
        }
        void FailLaunch(PreLevelTicket ticket,int generation){
            if(!CurrentLaunch(ticket,generation))return;
            if(gameplay){gameplay.gameObject.SetActive(false);Destroy(gameplay.gameObject);gameplay=null;}
            if(Server){ServerFailLaunch(ticket,generation);return;}
            // Recovery controls remain unavailable until durable cleanup is confirmed.
            try{if(profile.Service.Read().attempts.Any(a=>a.id==attemptId))profile.Service.CancelReservation(attemptId);if(!profile.Refresh())throw new InvalidOperationException("Save unavailable");}
            catch(Exception){
                bool cancelled=false;try{cancelled=!profile.Service.Read().attempts.Any(a=>a.id==attemptId&&a.state!="Cancelled")&&profile.Refresh();}catch(Exception){}
                if(!cancelled){profile.ShowSaveError(()=>FailLaunch(ticket,generation));return;}
            }
            session.Fail(ticket,"Could not start. Please try again.");EnsureLoadingArt();loading.ShowFailure();
        }
        void RetryLoading(){
            if(!loading.IsFailure||launchTicket==null)return;PreLevelTicket ticket;
            if(!profile.Refresh()){profile.ShowSaveError(RetryLoading);return;}
            session.RefreshLives(home.State.lives);session.RefreshStock(profile.Service.Read().starting);
            if(session.TryBegin(out ticket))BeginLoading(ticket,true);else BackFromLoading();
        }
        void BackFromLoading(){
            if(!loading.IsFailure)return;launchGeneration++;launchTicket=null;loading.Hide();home.SetPresentation(true,false);modal.Show(session.View);
        }
        void CompleteLaunch(PreLevelTicket ticket,int generation){
            if(!CurrentLaunch(ticket,generation)||finishingLaunch||!gameplay)return;
            if(Server&&!serverStartConfirmed){ServerStart(ticket,generation);return;}
            finishingLaunch=true;
            try{if(!Server)profile.Service.CommitStart(attemptId);}
            // A rule rejection at commit (lives or stock gone meanwhile) is a failed start, not a lost write to retry forever.
            catch(InvalidOperationException ex) when(ex.Message=="Cannot start this attempt"){finishingLaunch=false;FailLaunch(ticket,generation);return;}
            catch(Exception){
                bool saved=false;try{saved=profile.Service.Read().attempts.Any(a=>a.id==attemptId&&a.state=="Started");}catch(Exception){}
                if(!saved){finishingLaunch=false;profile.ShowSaveError(()=>CompleteLaunch(ticket,generation));return;}
            }
            if(!session.Complete(ticket)){finishingLaunch=false;Debug.LogError("Pre-level session rejected a committed start; releasing attempt "+attemptId,this);ReleaseStartedLaunch(ticket,generation);return;}
            var launched=gameplay;
            if(settingsAssets)gameplay.gameObject.AddComponent<GameplaySettingsController>().Configure(gameplay,settingsAssets,home,decision=>ConfirmExit(launched,decision),endLevelAssets);
            if(completion.Arm(++completionSerial,ticket.level)){
                var hud=gameplay.GetComponent<GameplayHUD>();hud.ResultRequested=(won,number)=>won?TryShowCompletion(launched,true,number):TrySettleFailure(launched,number);hud.ExternalResultVisible=()=>completion.IsOpen;
                // The connected flow settles every end state; the HUD's standalone
                // in-place reload must stay unreachable here.
                hud.RetryPressed=null;
            }
            ConfigureContinuation(launched);
            // Immediate handoff: no dwell, progress simulation or exit fade. Creation begins on the visible board.
            modal.Hide();home.SetPresentation(false,false);loading.Hide();ReleaseLoadingArt();launchTicket=null;gameplay.ReviewInputBlocked=false;
            // Begin loading a milestone ad only after the board is actually live.
            // Showing remains exclusively in FinishCompletion after the full-screen presentation.
            var ads=HeartOfTheRain.App.Advertising.InterstitialAds129.Ensure();if(ads)ads.Prepare(ticket.level,CompletedLevels());
            finishingLaunch=false;profile.Refresh();
        }
        // Unreachable through the ticket guards today; if the session ever rejects a committed start,
        // release the attempt (items refunded, no life) instead of leaving a live board under the overlay.
        void ReleaseStartedLaunch(PreLevelTicket ticket,int generation){
            if(!CurrentLaunch(ticket,generation))return;
            if(Server){finishingLaunch=false;profile.ShowSaveError(()=>Server.Quit((ok,why)=>{if(ok)FailLaunch(ticket,generation);}));return;}
            if(gameplay){gameplay.gameObject.SetActive(false);Destroy(gameplay.gameObject);gameplay=null;}
            try{profile.Service.ReleaseFault(attemptId);if(!profile.Refresh())throw new InvalidOperationException("Save unavailable");}
            catch(Exception){profile.ShowSaveError(()=>ReleaseStartedLaunch(ticket,generation));return;}
            session.Fail(ticket,"Could not start. Please try again.");loading.ShowFailure();
        }
        void SyncTools(){if(profile&&profile.Ready)SyncTools(profile.Service.Read().tools);}
        void SyncTools(int[] stock){tools.hammer=stock[0];tools.axe=stock[1];tools.ram=stock[2];tools.atlas=stock[3];}
        void OfferTool(GameplayScreen source,BoosterKind kind){
            if(!source||source!=gameplay||source.Busy||source.ReviewInputBlocked||serverToolPending||
               source.Model.Status!="Playing"||tools.Count(kind)>0)return;
            int balance;try{
                var current=profile.Service.Read();balance=current.coins;
                if(current.tools[(int)kind]>0){SyncTools();return;}
            }catch(Exception){profile.ShowSaveError(()=>OfferTool(source,kind));return;}
            var hud=source.GetComponent<GameplayHUD>();if(!hud)return;
            // Reuse the same command when a save or network response is uncertain.
            string command=Guid.NewGuid().ToString("N");
            hud.ShowToolOffer((int)kind,balance,ToolPurchaseRules.Price((int)kind),done=>{
                if(!source||source!=gameplay){done(false,"LevelClosed");return;}
                if(Server){
                    var sessionOwner=Server;
                    sessionOwner.BuyTool((int)kind,(ok,why)=>{
                        if(!source||source!=gameplay||Server!=sessionOwner)return;
                        if(ok){
                            try{if(!profile.Refresh())throw new InvalidOperationException("Save unavailable");SyncTools();done(true,null);}
                            catch(Exception){profile.ShowSaveError(()=>{if(profile.Refresh()){SyncTools();done(true,null);}});}
                        }else done(false,sessionOwner.HasPending?"PurchasePending":why);
                    });
                    return;
                }
                try{
                    profile.Service.BuyTool(attemptId,command,(int)kind);
                    if(!profile.Refresh())throw new InvalidOperationException("Save unavailable");
                    SyncTools();done(true,null);
                }catch(InvalidOperationException e) when(e.Message=="Not enough coins"||e.Message=="No active attempt"){
                    done(false,e.Message);
                }catch(Exception){
                    // The command may have committed despite a failed read; retrying
                    // it is safe because BuyTool returns its durable receipt.
                    done(false,"PurchasePending");
                }
            });
        }
        bool CommitTool(BoosterKind kind,int x,int y){
            if(Server)return ServerCommitTool(kind,x,y);
            bool unconfirmed;
            if(toolSpend.TryCommit(profile.Service,kind,x,y,out unconfirmed))return true;
            if(!unconfirmed)return false;
            // Reconcile the exact command/target before accepting other
            // input. The rejected plan restored the board and RNG.
            var source=gameplay;source.ReviewInputBlocked=true;source.SetPause(true);
            profile.ShowSaveError(()=>{if(!source||source!=gameplay)return;source.SetPause(false);source.ReviewInputBlocked=false;source.UseBooster(kind,x,y);});return false;
        }
        void CommitWonModel(GameplayScreen source){
            if(!source||source!=gameplay||source.Model.Status!="Won")return;
            if(Server){VerifyServerBoard(source);return;}
            try{profile.Service.WinFromBoard(attemptId,source.Model,CupWinTimestamp());}
            catch(Exception){source.ReviewInputBlocked=true;source.SetPause(true);profile.ShowSaveError(()=>{
                try{profile.Service.WinFromBoard(attemptId,source.Model,CupWinTimestamp());source.SetPause(false);source.ReviewInputBlocked=false;}catch(Exception){CommitWonModel(source);}
            });}
        }
        long? CupWinTimestamp(){if(!cupWinTimeCaptured){cupWinTime=profile.Cup?.CaptureWinTime();cupWinTimeCaptured=true;}return cupWinTime;}
        bool TrySettleFailure(GameplayScreen source,int number)
        {
            if(!source||source!=gameplay||number!=source.CurrentLevel||source.Busy)return false;
            // Every end state the model can reach settles here: out of moves and
            // a failed reshuffle are losses; the resolution guard is a fault.
            string status=source.Model.Status;if(status=="Playing"||status=="Won")return false;
            if(status=="Out of moves"&&source.Model.Moves==0){var continuation=source.GetComponent<HeartOfTheRain.App.NoMoves.NoMovesController>();if(continuation){continuation.Open();return true;}}
            if(failureSettled)return true;
            if(Server&&(status=="Resolution limit"||status=="Engine fault")){VerifyServerBoard(source,()=>{if(source&&source==gameplay)profile.ShowSaveError(()=>SettleLoss(source,number));});return true;}
            if(Server&&(Server.LastOperation==null||Server.LastOperation.model?.checkpointSHA256!=ProfileJson.Hash(JsonUtility.ToJson(source.Model.Checkpoint())))){VerifyServerBoard(source,()=>TrySettleFailure(source,number));return true;}
            if(status=="Resolution limit"||status=="Engine fault"){ReleaseFaultedAttempt(source,number);return true;}
            // Loss beat (owner decision, 22 October 2026): the approved HUD dialog
            // shows while the cue plays; the life is charged on acknowledgement.
            failureSettled=true;source.ReviewInputBlocked=true;
            source.GetComponent<GameplayHUD>().ShowLoss(GameplayHUD.LossTitleFor(status),()=>SettleLoss(source,number));
            return true;
        }
        void SettleLoss(GameplayScreen source,int number)
        {
            if(!source||source!=gameplay)return;
            var loss=new EndLevelSession();EndLevelDecision decision;
            if(!loss.Open(number,home.State.lives)||!loss.Confirm(home.State.lives,out decision))return;
            ConfirmExit(source,decision);
        }
        // The 128-wave / 512-step guard is an engine fault, not a player outcome:
        // record the board for diagnosis, release the attempt without a life
        // charge and reopen the pre-level so the player can try again.
        void ReleaseFaultedAttempt(GameplayScreen source,int number)
        {
            if(!source||source!=gameplay)return;
            if(!failureSettled){failureSettled=true;source.ReviewInputBlocked=true;string cause=source.Model.Status=="Engine fault"?"Engine fault ("+source.Model.FaultDetail+")":"Resolution guard reached";Debug.LogError(cause+" on level "+number+" seed "+source.CurrentSeed+" turn "+source.Model.Turn+"; attempt "+attemptId+" released without charge.",this);}
            try{profile.Service.ReleaseFault(attemptId);if(!profile.Refresh())throw new InvalidOperationException("Save unavailable");}
            catch(Exception){profile.ShowSaveError(()=>ReleaseFaultedAttempt(source,number));return;}
            gameplay.gameObject.SetActive(false);Destroy(gameplay.gameObject);gameplay=null;
            modal.Hide();OpenPreview(number,true);
        }
        bool TryShowCompletion(GameplayScreen source,bool won,int number)
        {
            if(!won||!source||source!=gameplay||!source.Ready||number!=source.CurrentLevel)return false;
            if(completion.IsOpen)return true;
            if(source.Model.Status!="Won"||source.Busy)return false;
            AttemptRecord receipt;
            if(Server){receipt=Server.CompletionReceipt();if(receipt==null||receipt.state!="Won"){ServerVerifyWin(source,number);return true;}}
            else try{receipt=profile.Service.Read().attempts.First(a=>a.id==attemptId);if(receipt.state!="Won")receipt=profile.Service.WinFromBoard(attemptId,source.Model,CupWinTimestamp());}
            catch(Exception){source.SetPause(true);profile.ShowSaveError(()=>{source.SetPause(false);TryShowCompletion(source,true,number);});return true;}
            if(!completion.PresentReceipt(number,receipt,assets.gameplay.boards.levels.Length))return false;
            profile.Refresh();
            source.ReviewInputBlocked=true;source.SetPause(true);source.GetComponent<GameplayHUD>().Close(false);
            var settings=source.GetComponent<GameplaySettingsController>();if(settings)settings.StopMusic();
            var result=completion.View;
            if(IsFirstChapterClear(result)){
                ReleaseCompletedBoard();
                PresentChapterOpening(result.chapter+1,result.completedAfter,()=>FinishCompletion("home"));
                return true;
            }
            var journey=home.GetComponent<JourneyPage>();if(journey)journey.UseHomeProgress();
            Action revealUnderlay=()=>ShowHomeUnderCelebration(source);
            if(!VictoryCelebrationPlayer.TryPlay(home,number,()=>FinishCompletion("home"),revealUnderlay))FinishCompletion("home");
            return true;
        }
        static bool IsFirstChapterClear(LevelCompleteViewData result)=>result.firstClear&&result.chapterComplete;
        void PresentChapterOpening(int chapter,int completed,Action after)
        {
            chapterOpeningActive=true;
            var journey=home.GetComponent<JourneyPage>();
            if(journey){
                journey.ApplyCampaignProgress(completed);
                if(journey.TryShowChapterOpening(chapter,()=>CompleteChapterOpening(chapter,after)))return;
            }
            CompleteChapterOpening(chapter,after);
        }
        void CompleteChapterOpening(int chapter,Action after)
        {
            if(!this||!chapterOpeningActive)return;
            if(!Server){
                try{
                    profile.Service.AcknowledgeChapterOpening(chapter);
                    if(!profile.Refresh())throw new InvalidOperationException("Chapter progress unavailable");
                }catch(Exception){
                    profile.ShowSaveError(()=>CompleteChapterOpening(chapter,after));
                    return;
                }
            }
            chapterOpeningActive=false;
            var journey=home.GetComponent<JourneyPage>();if(journey)journey.UseHomeProgress();
            after();
        }
        void ShowHomeUnderCelebration(GameplayScreen source){
            // The regular celebration invokes this once its opening scrim covers
            // the settled board. Home remains underneath its transparent ending.
            source.gameObject.SetActive(false);home.ApplyState(home.State);home.SetPresentation(true,false);
        }
        bool ReturnsWithChapterChest(LevelCompleteViewData result)=>!Server&&IsFirstChapterClear(result);
        void ReleaseCompletedBoard()
        {
            if(gameplay){gameplay.gameObject.SetActive(false);Destroy(gameplay.gameObject);gameplay=null;}
            modal.Hide();
        }
        void FinishCompletion(string action)
        {
            if(action!="continue"&&action!="home")return;if(!completion.IsOpen)return;var result=completion.View;if(!completion.Close())return;
            bool chapter=ReturnsWithChapterChest(result);
            try{
                if(!chapter){ReleaseCompletedBoard();home.ApplyState(home.State);}
                var ads=HeartOfTheRain.App.Advertising.InterstitialAds129.Instance;
                if(result.firstClear&&ads&&ads.Due(result.level,result.completedBefore)){
                    if(!chapter)home.SetPresentation(true,false);
                    ads.ShowPreparedForLevel(result.level,result.completedBefore,()=>RevealCompletedRewards(result));
                }else RevealCompletedRewards(result);
            }catch(Exception error){
                Debug.LogException(error,this);
                if(!home)return;
                if(chapter)RevealCompletedRewards(result);
                else home.SetPresentation(true,true);
            }
        }
        void RevealCompletedRewards(LevelCompleteViewData result){
            if(!home)return;
            if(ReturnsWithChapterChest(result))chapterHomeQueued=true;
            else{
                home.SetPresentation(true,true);
                home.PlayRewardReveal(result.coins,result.stars,result.completedBefore);
            }
            if(result.firstClear&&result.level==assets.gameplay.boards.levels.Length)
                StartCoroutine(ShowFrontierAfterReward());
        }
        IEnumerator ShowFrontierAfterReward(){
            while(home&&(home.RewardRevealPlaying||ChapterBlocksStart))yield return null;
            if(home&&home.PresentationInteractable&&frontierNotice)frontierNotice.Show();
        }
        void LateUpdate()
        {
            if(!profile||!home.RewardPresentationForeground)return;
            if(chapterHomeQueued){
                chapterHomeQueued=false;
                ReleaseCompletedBoard();
                home.SetPresentation(true,false);
                ShowChapterChest();
                return;
            }
            if(!profile.Ready||!CanOpenAppSettings||!home.PresentationInteractable||home.EventsOpen||home.RewardRevealPlaying||
                launchPage||(firstStart&&(!firstStart.Initialized||firstStart.IsVisible))||(frontierNotice&&frontierNotice.IsVisible))return;
            // An interrupted chapter handoff returns to its story before resuming the chest.
            int chapter=profile.PendingChapterOpening;
            if(chapter>0){
                int completed=(chapter-1)*CampaignProgression.LevelsPerChapter;
                PresentChapterOpening(chapter,completed,()=>{
                    chapterHomeQueued=profile.PendingChapterChest>0;
                    home.SetPresentation(true,!chapterHomeQueued);
                    if(completed==assets.gameplay.boards.levels.Length)StartCoroutine(ShowFrontierAfterReward());
                });
            }else if(profile.PendingChapterChest>0)ShowChapterChest();
        }
        void ShowChapterChest()
        {
            try{
                if(!profile.Ready&&!profile.Refresh())throw new InvalidOperationException("Chapter wallet unavailable");
                int chapter=profile.PendingChapterChest;
                if(chapter==0){home.SetPresentation(true,true);return;}
                var grant=profile.Service.OpenChapterChest(chapter);
                if(!profile.Refresh())throw new InvalidOperationException("Chapter wallet unavailable");
                if(grant==null){home.SetPresentation(true,true);return;}
                chapterChest=gameObject.AddComponent<ChapterChestView>();
                chapterChest.Show(home,assets,chapter,grant,()=>CloseChapterChest(chapter));
            }catch(Exception error){
                Debug.LogWarning("Chapter chest could not open: "+error.Message,this);
                ReleaseChapterChest();
                profile.ShowHomeError(()=>{home.SetPresentation(true,true);profile.Refresh();});
            }
        }
        void CloseChapterChest(int chapter)
        {
            try{
                profile.Service.AcknowledgeChapterChest(chapter);
                if(!profile.Refresh())throw new InvalidOperationException("Chapter wallet unavailable");
                ReleaseChapterChest();
                chapterHomeQueued=profile.PendingChapterChest>0;
                home.SetPresentation(true,!chapterHomeQueued);
            }catch(Exception){
                ReleaseChapterChest();
                profile.ShowHomeError(()=>{home.SetPresentation(true,true);profile.Refresh();});
            }
        }
        void ReleaseChapterChest()
        {
            if(!chapterChest)return;
            chapterChest.Hide();
            Destroy(chapterChest);chapterChest=null;
        }
        bool savingExit;
        void ConfirmExit(GameplayScreen source,EndLevelDecision decision)
        {
            if(!source||source!=gameplay||decision==null||decision.Level!=gameplay.CurrentLevel)return;
            if(Server){ServerConfirmExit(source,decision);return;}
            if(savingExit)return;
            savingExit=true;
            source.ReviewInputBlocked=true;
            string id=attemptId;
            var service=profile.Service;
            long now=profile.Now();
            var save=System.Threading.Tasks.Task.Run(()=>service.SettleExit(id,now));
            StartCoroutine(FinishExit(source,decision,id,save));
        }
        IEnumerator FinishExit(GameplayScreen source,EndLevelDecision decision,string id,System.Threading.Tasks.Task<PlayerProfile> save)
        {
            while(!save.IsCompleted)yield return null;
            if(save.IsFaulted){
                savingExit=false;
                // Observe the task even if the screen was torn down during the save.
                _=save.Exception;
                // The worker commit is atomic, so a failed save leaves the attempt unsettled and
                // the player may go back to the board (or the Out of Moves notice), as in server mode.
                if(source&&source==gameplay)profile.ShowSaveError(()=>ConfirmExit(source,decision),()=>StayAfterFailedExit(source));
                yield break;
            }
            if(!source||source!=gameplay||id!=attemptId){savingExit=false;yield break;}
            var player=save.Result;
            if(player.attempts.First(a=>a.id==id).state=="Won"){
                savingExit=false;
                var controller=source.GetComponent<GameplaySettingsController>();
                if(controller)controller.CancelExit();
                source.ReviewInputBlocked=false;
                source.SetPause(false);
                yield break;
            }
            // The loss is already durable. A presentation fault must not leave savingExit set,
            // which would block the board and Settings for the rest of the session.
            try{profile.ApplyExitSnapshot(player);}catch(Exception){profile.Refresh();}
            try{
                gameplay.gameObject.SetActive(false);Destroy(gameplay.gameObject);gameplay=null;
                modal.Hide();home.SetPresentation(true,false);
                // Present Home while the board is retired, then build Retry.
                yield return null;
            }finally{savingExit=false;}
            OpenPreview(decision.Level,true,player);
        }
        void StayAfterFailedExit(GameplayScreen source)
        {
            if(!source||source!=gameplay||savingExit)return;
            var noMoves=source.GetComponent<HeartOfTheRain.App.NoMoves.NoMovesController>();
            if(noMoves&&noMoves.Active){noMoves.ExitDeclined();return;}
            var settings=source.GetComponent<GameplaySettingsController>();if(settings)settings.CancelExit();
            source.SetPause(false);source.ReviewInputBlocked=false;
        }
        // Review-only shortcut: bypasses life loss. Player exit uses the M58 confirmation.
        public void ReturnHomeForReview()
        {
            if(session==null||session.View.busy)return;
            if(profile&&!profile.IsTransient)return;
            if(gameplay&&profile&&profile.Ready){profile.Service.Change(p=>{var active=p.attempts.FirstOrDefault(a=>a.id==attemptId&&a.state=="Started");if(active!=null)active.state="Cancelled";return true;});profile.Refresh();}
            var victory=home.GetComponent<VictoryCelebrationPlayer>();if(victory&&victory.IsVisible)victory.Cancel();
            var cinematic=home.GetComponent<ChapterCelebrationPlayer>();if(cinematic&&cinematic.IsVisible)cinematic.Cancel();
            if(gameplay){gameplay.gameObject.SetActive(false);Destroy(gameplay.gameObject);gameplay=null;}
            if(completion.IsOpen)completion.Close();if(loading)loading.Hide();launchGeneration++;launchTicket=null;modal.Hide();home.SetPresentation(true,true);
        }
        void OnDestroy(){launchGeneration++;launchTicket=null;if(loading)Destroy(loading);if(home){var v=home.GetComponent<VictoryCelebrationPlayer>();if(v&&v.IsVisible)v.Cancel();var c=home.GetComponent<ChapterCelebrationPlayer>();if(c&&c.IsVisible)c.Cancel();home.PreLevelRequested.RemoveListener(OpenHomeLevel);home.NavigationRequested.RemoveListener(OpenLives);}if(gameplay)Destroy(gameplay.gameObject);}
    }
}
