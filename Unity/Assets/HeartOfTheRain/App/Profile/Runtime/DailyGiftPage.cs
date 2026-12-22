using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.ServerRewards;
using HeartOfTheRain.Branding.Fonts;
namespace HeartOfTheRain.App.Profile {
    [DisallowMultipleComponent] public sealed class DailyGiftPage:MonoBehaviour {
        HomePage home;PreLevelAssets assets;PlayerProfileHost profile;Canvas canvas;CanvasScaler scaler;RectTransform safe,content,panel,viewport;ScrollRect scroll;CanvasGroup fade;DailyGiftDesignAssets design;RawImage backdrop;Image shade;RenderTexture blurred;Sprite backdropSource;Coroutine opening;int presentationEpoch;
        readonly Dictionary<string,RectTransform> nodes=new Dictionary<string,RectTransform>();DailyGiftView view;Action retry;bool busy;int revision;Vector2Int dimensions;Rect lastSafe;float scale;
        bool remoteBusy,remoteClaim,remoteError,remoteRetryClaim,remoteReceived;
        bool autoEnabled,autoOpenPending=true,applicationPaused;
        long firstGiftDay,autoHandledDay=-1;
        float nextAutoCheck;
        DailyGiftLaunchView launchGift;
        bool returnToCalendar;
        Action acknowledgeLaunchReward;
        ServerRewardsSession serverRewards;bool ServerMode=>profile&&profile.ServerSession&&!profile.LocalEconomyMode;
        public bool IsVisible=>canvas&&canvas.gameObject.activeSelf;
        public bool IsNetworkBusy=>remoteBusy;
        public void Configure(HomePage home,PreLevelAssets assets,PlayerProfileHost profile){
            this.home=home;this.assets=assets;this.profile=profile;
            autoEnabled=DailyGiftLaunchPolicy.OpenRecorded&&!profile.IsTransient;
            firstGiftDay=DailyGiftLaunchPolicy.FirstEligibleDay;
            home.NavigationRequested.AddListener(Route);
        }
        void Route(string route){if(route=="home"||route=="journey"||route=="leaderboard"||route=="teams"||route=="team"||route=="shop"||route=="settings"||route=="coins")Hide(false);}
        // First use from Home loads the art off the tap frame, so Home stays responsive.
        // A switch from another open page keeps its immediate hand-over.
        bool designLoading;
        IEnumerator LoadDesignThenShow(bool automatic){designLoading=true;yield return DailyGiftDesignAssets.LoadAsync();designLoading=false;design=DailyGiftDesignAssets.Load();if(automatic)nextAutoCheck=0;else Show();}
        public void Show(){var flow=home.GetComponent<HomeLevelFlow>();if(!flow||!flow.CanOpenAppSettings||designLoading||launchGift!=null)return;if(!design&&home.PresentationInteractable){StartCoroutine(LoadDesignThenShow(false));return;}ShowPrepared();}
        void ShowPrepared(){presentationEpoch++;retry=null;LoadView();
            var cup=home.GetComponent<RainCupPage>();if(cup)cup.Hide(false);
            var journey=home.GetComponent<HeartOfTheRain.App.Journey.JourneyPage>();if(journey)journey.Hide(false);
            var ranks=home.GetComponent<HeartOfTheRain.App.Leaderboard.LeaderboardPage>();if(ranks)ranks.Hide(false);
            var teams=home.GetComponent<HeartOfTheRain.App.Teams.TeamsPage>();if(teams)teams.Hide(false);
            var shop=home.GetComponent<HeartOfTheRain.App.Shop.ShopPage>();if(shop)shop.Hide(false);
            var settings=home.GetComponent<HeartOfTheRain.App.AppSettings.AppSettingsPage>();if(settings)settings.Hide(false);
            home.ShowEvents(false);Open();if(ServerMode){if(!remoteBusy)BeginServer(false);}else if(profile.BackendGifts!=null&&!view.error&&!remoteBusy){remoteReceived=false;BeginRemote(false);}}

        void OnApplicationPause(bool paused)
        {
            // Defer a resumed session's offer until Home can accept the popup.
            if(!paused&&applicationPaused&&!IsVisible){
                autoOpenPending=true;
                nextAutoCheck=0;
            }
            applicationPaused=paused;
        }

        void HandleAutomaticDay(long day){autoOpenPending=false;autoHandledDay=day;}

        void TryAutomaticOffer()
        {
            if(!CanOfferAutomatically(false,out long day))return;
            if(!design){StartCoroutine(LoadDesignThenShow(true));return;}
            OpenAutomaticGift(day);
        }

        internal IEnumerator PrepareStartupOffer()
        {
            if(!CanOfferAutomatically(true,out long day))yield break;
            if(!design){
                yield return LoadDesignThenShow(true);
                if(!CanOfferAutomatically(true,out day))yield break;
            }
            OpenAutomaticGift(day);
        }

        bool CanOfferAutomatically(bool startup,out long day)
        {
            day=-1;
            if(!autoEnabled||applicationPaused||!profile||!profile.Ready||!home.PresentationInteractable||
                !home.RewardPresentationForeground||home.EventsOpen||home.RewardRevealPlaying||designLoading||
                remoteBusy||Time.unscaledTime<nextAutoCheck||(home.LifeFeedback&&home.LifeFeedback.Playing))return false;
            var flow=home.GetComponent<HomeLevelFlow>();
            if(!flow||!(startup?flow.CanOpenDailyGiftDuringStartup:flow.CanOpenDailyGift))return false;
            day=profile.Now()/86400;
            if(day<firstGiftDay||(!autoOpenPending&&day<=autoHandledDay))return false;

            nextAutoCheck=Time.unscaledTime+2;
            if(ServerMode){
                if(!profile.ServerSession.Ready||profile.ServerSession.HasRestorableContinue)return false;
                var rewards=ServerRewardsSession.Select(profile.ServerSession);
                var coordinator=rewards.Coordinator;
                var offer=rewards.DailyOfferForHome(day);
                if(offer==null||coordinator.Busy||coordinator.LocalPending(profile.ServerSession.Origin,profile.ServerSession.PlayerId))return false;
                if(offer.claimed){HandleAutomaticDay(day);return false;}
            }else{
                try{
                    var player=profile.Service.Read();
                    // Home becomes visible under the launch cover before the saved board is restored.
                    // Keep the offer pending until the player returns to idle Home.
                    if(player.attempts.Exists(a=>a.state=="Started"&&ContinueJournal.Restorable(a)))return false;
                    if(player.pendingGift==null){
                        if(player.lastGiftDay>=day){HandleAutomaticDay(day);return false;}
                        var offer=profile.BackendGifts!=null?profile.BackendGifts.Offer:profile.Gifts.Offer();
                        if(offer==null||offer.day!=day)return false;
                        if(offer.claimed){HandleAutomaticDay(day);return false;}
                    }
                }catch(Exception){return false;} // An unavailable wallet should leave Home usable.
            }
            return true;
        }

        void OpenAutomaticGift(long day)
        {
            if(!design || IsVisible)return;
            LoadView();
            if(view.error)return;
            HandleAutomaticDay(day);
            presentationEpoch++;
            ShowGiftReveal(false);
            if(ServerMode)BeginServer(false);
        }

        void ShowGiftReveal(bool manual)
        {
            Build();
            CancelMotion();
            content.gameObject.SetActive(false);
            backdrop.gameObject.SetActive(false);
            shade.color=new Color(0,0,0,.76f);
            home.SetPresentation(true,false);
            canvas.gameObject.SetActive(true);
            returnToCalendar=manual;
            launchGift=new DailyGiftLaunchView((RectTransform)canvas.transform,design,assets,
                ()=>Request("tap"),()=>Request("close"),showChestBeforeClaim:!manual);
            LayoutLaunchGift();
        }

        void LayoutLaunchGift()
        {
            var area=Screen.safeArea;
            if(area.width<=0||area.height<=0)area=new Rect(0,0,Screen.width,Screen.height);
            scale=DesiredScale(area);
            scaler.scaleFactor=canvas.scaleFactor=scale;
            launchGift.Layout(area,scale);
            launchGift.UpdateLabels();
            dimensions=new Vector2Int(Screen.width,Screen.height);
            lastSafe=area;
            revision=GameLocale.Revision;
        }

        void RequestLaunchGift(string action)
        {
            if(applicationPaused||!home.RewardPresentationForeground)return;
            if(action=="close"){
                if(launchGift.CanDismiss)DismissGiftReveal();
                return;
            }
            if(action!="tap"||!launchGift.CanTap)return;
            if(launchGift.Revealed){DismissGiftReveal();return;}
            if(ServerMode){BeginServer(!remoteError||remoteRetryClaim);return;}
            if(profile.BackendGifts!=null){BeginRemote(!remoteError||remoteRetryClaim);return;}
            ClaimLocalGift();
        }

        void DismissGiftReveal()
        {
            if(!returnToCalendar){Hide();return;}
            CloseLaunchGift(true);
            LoadView();
            Render();
            Focus("close");
        }

        void CompleteLaunchGift(RewardGrant grant)
        {
            if(grant!=null){
                launchGift.Reveal(grant,home.State.reduceMotion);
                LayoutLaunchGift();
            }else if(view.offer?.claimed==true&&!view.networkError)Hide();
            else launchGift.SetStatus(false,view.error||view.pending||view.networkError||view.offer==null);
        }

        void CloseLaunchGift(bool confirm)
        {
            if(launchGift==null)return;
            if(confirm&&launchGift.Revealed)acknowledgeLaunchReward?.Invoke();
            acknowledgeLaunchReward=null;
            launchGift.Close();
            launchGift=null;
            returnToCalendar=false;
            content.gameObject.SetActive(true);
        }
        void LoadView(){
            if(ServerMode){serverRewards=ServerRewardsSession.Select(profile.ServerSession);var state=serverRewards.Coordinator;bool bound=state.PlayerId==profile.ServerSession.PlayerId;var offer=bound?state.Offer:null;view=new DailyGiftView{schedule=profile.Schedule,offer=offer?.Offer(),claims=offer==null?0:offer.step+(offer.claimed?1:0),development=false,loading=remoteBusy,claiming=remoteClaim,networkError=remoteError,received=remoteReceived,pending=bound&&state.HasPending};return;}
            view=new DailyGiftView{schedule=profile.Schedule,development=!profile.LocalEconomyMode&&profile.Gifts!=null&&profile.Gifts.IsDevelopment};
            try{if(!profile.Ready&&!profile.Refresh())throw new InvalidOperationException("Save unavailable");view.schedule=profile.Schedule;view.development=!profile.LocalEconomyMode&&(profile.Gifts.IsDevelopment||profile.BackendGifts!=null);var p=profile.Service.Read();view.claims=p.giftClaims;view.pending=p.pendingGift!=null;view.offer=profile.BackendGifts!=null?profile.BackendGifts.Offer:profile.Gifts.Offer();if(p.pendingGift!=null){var pending=p.pendingGift;view.offer=new GiftOffer{id=pending.offerId,schedule=pending.schedule,day=pending.day,step=pending.step,grant=pending.expectedGrant.Copy()};}if(profile.BackendGifts!=null){view.loading=remoteBusy;view.claiming=remoteClaim;view.networkError=remoteError;view.received=remoteReceived;}}catch(Exception){view.error=true;retry=()=>{profile.Refresh();Show();};}
        }
        Action dismissError;Func<bool> errorSettled;bool errorOverHome;
        public void ShowError(Action retry,Action dismiss=null,Func<bool> settled=null,bool connection=false){bool overLaunchGift=launchGift!=null;if(overLaunchGift){presentationEpoch++;CloseLaunchGift(false);}this.retry=retry;dismissError=dismiss;errorSettled=settled;errorOverHome=overLaunchGift||home.PresentationInteractable;view=new DailyGiftView{schedule=profile.Schedule,error=true,errorDismissible=dismiss!=null,errorConnection=connection};Open();}
        void Open(){Build();canvas.gameObject.SetActive(true);home.SetPresentation(!view.error||home.PresentationVisible,false);Render();Focus(view.error?"claim":"close");if(!home.State.reduceMotion)opening=StartCoroutine(OpenMotion());}
        void Build(){if(canvas)return;var root=Rect("Daily Gift Canvas",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=310;
#if UNITY_2022_3_OR_NEWER
            canvas.vertexColorAlwaysGammaSpace=true;
#endif
            scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;root.gameObject.AddComponent<GraphicRaycaster>();fade=root.gameObject.AddComponent<CanvasGroup>();
            design=DailyGiftDesignAssets.Load();if(!design)throw new InvalidOperationException("Daily Gift design bindings missing");
            var bg=Rect("Chapter backdrop",root);Stretch(bg);backdrop=bg.gameObject.AddComponent<RawImage>();backdrop.raycastTarget=false;
            var dim=Rect("Modal shade",root);Stretch(dim);shade=dim.gameObject.AddComponent<Image>();shade.color=new Color(7/255f,18/255f,40/255f,.439f);
            safe=Rect("Safe area",root);content=Rect("Gift content",safe);
        }
        public void Hide(bool restore=true){if(!IsVisible||busy)return;if(view.error&&retry!=null&&launchGift==null){if(!restore||dismissError==null)return;var leave=dismissError;retry=null;dismissError=null;errorSettled=null;errorOverHome=false;canvas.gameObject.SetActive(false);leave();return;}presentationEpoch++;CloseLaunchGift(restore);CancelMotion();canvas.gameObject.SetActive(false);if(design)design.ReleaseArt();if(restore)home.SetPresentation(true,true);}
        public void Request(string action){
            if(!IsVisible||busy||string.IsNullOrEmpty(action)||action=="disabled")return;
            if(launchGift!=null){RequestLaunchGift(action);return;}
            if(action=="close"){Hide();return;}if(action!="claim"||view.loading)return;
            if(view.error&&retry!=null){
                // Home goes back to how it was first: the retry may open nothing, and must not leave Home dead.
                var callback=retry;bool overHome=errorOverHome;canvas.gameObject.SetActive(false);retry=null;dismissError=null;errorSettled=null;errorOverHome=false;
                if(overHome)home.SetPresentation(true,true);callback();return;
            }
            if(ServerMode){if(!remoteBusy)BeginServer(!remoteError||remoteRetryClaim);return;}
            if(profile.BackendGifts!=null){if(!remoteBusy)BeginRemote(!remoteError||remoteRetryClaim);return;}
            ClaimLocalGift();
        }
        void ClaimLocalGift(){
            bool alreadyClaimed=false;busy=true;
            try{
                var grant=profile.Gifts.Claim();profile.Refresh();LoadView();view.received=grant!=null;
                if(launchGift!=null){
                    alreadyClaimed=grant==null&&view.offer?.claimed==true;
                    if(!alreadyClaimed)CompleteLaunchGift(grant);
                }else if(grant!=null&&!view.error){
                    ShowGiftReveal(true);
                    CompleteLaunchGift(grant);
                }else Render();
            }catch(Exception){LoadView();view.pending=true;if(launchGift!=null)launchGift.SetStatus(false,true);else Render();}
            finally{busy=false;}
            if(alreadyClaimed)Hide();
        }
        void ShowRemoteLoading(){if(!IsVisible)return;if(launchGift!=null)launchGift.SetStatus(true,false);else{Render();Focus("close");}}
        void BeginServer(bool claim){remoteBusy=true;remoteClaim=claim;remoteError=false;remoteRetryClaim=claim;remoteReceived=false;LoadView();ShowRemoteLoading();StartCoroutine(ServerRemote(claim,presentationEpoch));}
        IEnumerator ServerRemote(bool claim,int epoch){
            var session=profile.ServerSession;var coordinator=ServerRewardsSession.Select(session).Coordinator;RewardCompletion completion=null;
            try{yield return claim?coordinator.ClaimDaily(value=>completion=value):coordinator.Refresh("Daily",value=>completion=value);}finally{remoteBusy=false;}
            if(!this||profile.ServerSession!=session)yield break;remoteError=completion==null||!completion.ok;remoteReceived=!remoteError&&completion.kind=="Daily"&&completion.grant!=null;
            if(!IsVisible||(view.error&&retry!=null))yield break;
            LoadView();
            if(remoteReceived&&epoch==presentationEpoch&&launchGift==null)ShowGiftReveal(true);
            if(launchGift!=null){
                if(epoch!=presentationEpoch)yield break;
                if(remoteReceived){
                    string origin=session.Origin,player=session.PlayerId,receipt=completion.receiptId;
                    acknowledgeLaunchReward=()=>{
                        if(!session||session.Origin!=origin||session.PlayerId!=player)return;
                        try{RewardPresentationJournal.ForPlayer(origin,player).MarkPresented("reward",receipt);}
                        catch(Exception){/* The Home receipt presenter can recover the display. */}
                    };
                }
                CompleteLaunchGift(remoteReceived?completion.grant:null);
            }else{Render();Focus("close");}
        }
        void BeginRemote(bool claim){remoteBusy=true;remoteClaim=claim;remoteError=false;remoteRetryClaim=claim;LoadView();ShowRemoteLoading();StartCoroutine(Remote(claim,presentationEpoch));}
        IEnumerator Remote(bool claim,int epoch){
            RewardGrant grant=null;string error=null;
            try{
                if(claim)yield return profile.BackendGifts.Claim((value,why)=>{grant=value;error=why;});
                else yield return profile.BackendGifts.Refresh((ok,why)=>error=ok?null:why);
            }finally{remoteBusy=false;}
            remoteError=error!=null;remoteReceived=grant!=null;profile.Refresh();
            // Closing or navigating away never cancels a durable intent or
            // reopens the modal when the request completes. Fatal save dialogs
            // retain their own retry callback and cannot be replaced here.
            if(IsVisible&&!(view.error&&retry!=null)){
                LoadView();
                if(grant!=null&&epoch==presentationEpoch&&launchGift==null)ShowGiftReveal(true);
                if(launchGift!=null){if(epoch==presentationEpoch)CompleteLaunchGift(grant);yield break;}
                Render();Focus("close");
            }
            if(grant!=null&&home.PresentationVisible)
                home.PlayRewardReveal(grant.coins,grant.stars,home.State.completedLevelsInChapter);
        }
        void CancelMotion(){if(opening!=null)StopCoroutine(opening);opening=null;if(fade)fade.alpha=1;if(panel)panel.localScale=Vector3.one;}
        IEnumerator OpenMotion(){var start=panel.anchoredPosition;for(float t=0;t<.25f;t+=Time.unscaledDeltaTime){float u=1-Mathf.Pow(1-t/.25f,3);fade.alpha=u;panel.localScale=Vector3.one*Mathf.Lerp(.98f,1,u);panel.anchoredPosition=start+Vector2.down*10*(1-u);yield return null;}fade.alpha=1;panel.localScale=Vector3.one;panel.anchoredPosition=start;opening=null;}
        float DesiredScale(Rect area)=>Mathf.Max(.25f,Mathf.Min(home.CurrentUIScale,Mathf.Min((area.width>0?area.width:Screen.width)/320,(area.height>0?area.height:Screen.height)/300)));
        void Update(){if(!IsVisible){TryAutomaticOffer();return;}if(view.error&&retry!=null&&errorSettled!=null&&errorSettled()){Request("claim");return;}
            bool layoutChanged=dimensions.x!=Screen.width||dimensions.y!=Screen.height||lastSafe!=Screen.safeArea||revision!=GameLocale.Revision||Mathf.Abs(scale-DesiredScale(Screen.safeArea))>.01f;
            if(launchGift!=null){
                if(layoutChanged)LayoutLaunchGift();
                if(!applicationPaused&&home.RewardPresentationForeground)launchGift.Tick(Mathf.Min(Time.unscaledDeltaTime,.10f),home.State.reduceMotion);
            }else if(layoutChanged)Render();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool back=UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool back=Input.GetKeyDown(KeyCode.Escape);
#endif
            if(back)Request("close");
        }
        void Render(){
            CancelMotion();foreach(Transform t in content){t.gameObject.SetActive(false);Destroy(t.gameObject);}nodes.Clear();var sr=Screen.safeArea;if(sr.width<=0||sr.height<=0)sr=new Rect(0,0,Screen.width,Screen.height);
            scale=DesiredScale(sr);scaler.scaleFactor=canvas.scaleFactor=scale;scaler.referencePixelsPerUnit=100;Place(safe,sr.x/scale,(Screen.height-sr.yMax)/scale,sr.width/scale,sr.height/scale);
            var frame=DailyGiftLayout.Build(sr.width/scale,sr.height/scale,view);Place(content,0,0,frame.width,frame.height);
            foreach(var e in frame.elements){var parent=string.IsNullOrEmpty(e.parent)?content:nodes[e.parent];var rt=Rect(e.id,parent);Place(rt,e.x,e.y,e.width,e.height);nodes[e.id]=rt;
                if(e.kind=="group"){
                    if(e.id=="panel")panel=rt;
                    if(e.id=="viewport"){viewport=rt;rt.gameObject.AddComponent<Image>().color=Color.clear;rt.gameObject.AddComponent<RectMask2D>();scroll=rt.gameObject.AddComponent<ScrollRect>();scroll.viewport=rt;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;}
                    if(e.id=="body")scroll.content=rt;
                    if(string.IsNullOrEmpty(e.action))continue;var hit=rt.gameObject.AddComponent<Image>();hit.color=Color.clear;var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=hit;button.transition=Selectable.Transition.None;button.interactable=e.action!="disabled";string action=e.action;button.onClick.AddListener(()=>Request(action));var label=rt.gameObject.AddComponent<HomeControlLabel>();label.action=action;label.label=e.id=="close"?DailyGiftDesignText.T("close"):DailyGiftDesignText.T("claim");
                }else if(e.kind=="text"){
                    var roles=assets.home.fontRoles;
                    ColorUtility.TryParseHtmlString(e.color,out var color);
                    if(e.id=="title"&&roles&&roles.majorHeadingTmp){
                        var heading=rt.gameObject.AddComponent<TextMeshProUGUI>();heading.font=roles.majorHeadingTmp;heading.text=e.text;heading.color=color;
                        heading.fontSize=GameLocale.Current==4?(e.width<=250?22:24):e.fontSize;heading.fontSizeMax=heading.fontSize;heading.fontSizeMin=10;
                        heading.enableAutoSizing=true;heading.alignment=TextAlignmentOptions.Center;OptionFFontRoles.SetNoWrap(heading);
                        heading.overflowMode=TextOverflowModes.Ellipsis;heading.richText=false;heading.raycastTarget=false;
                        OptionFFontRoles.ApplyPageHeader(heading,roles);
                    }else{
                        var t=rt.gameObject.AddComponent<Text>();bool prominent=e.id.Contains("label")||e.id.Contains("quantity")||e.id.Contains("heading");
                        t.font=roles?roles.DailyGift(e.id):null;if(!t.font)t.font=prominent?design.titleFont:design.bodyFont;
                        t.text=e.text;t.fontSize=e.fontSize;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.supportRichText=false;
                        t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
                        while(t.preferredHeight>e.height+.1f&&t.fontSize>10)t.fontSize--;
                    }
                }else if(e.kind=="dot"){var dot=rt.gameObject.AddComponent<DailyGiftGlow>();dot.solidCircle=true;ColorUtility.TryParseHtmlString(e.color,out var c);dot.color=c;dot.raycastTarget=false;
                }else{var im=rt.gameObject.AddComponent<Image>();im.sprite=design.Find(e.asset);if(!im.sprite)throw new InvalidOperationException("Missing Daily Gift sprite: "+e.asset);im.raycastTarget=false;im.type=e.sliced?Image.Type.Sliced:Image.Type.Simple;im.preserveAspect=e.preserveAspect;im.pixelsPerUnitMultiplier=e.asset=="DG_Chrome"?3.891f:e.asset=="DG_Primary"?8.57f:e.sliced?6:1;im.color=Color.white;if(e.id=="chest")rt.localRotation=Quaternion.Euler(0,0,-4);}
            }
            OutlinedUiText.ApplyActionLabels(nodes);
            scroll.vertical=scroll.content.rect.height>viewport.rect.height+.1f;scroll.verticalNormalizedPosition=1;
            nodes["claim"].GetComponent<HomeControlLabel>().label=nodes["claim-label"].GetComponent<Text>().text;
            foreach(string id in new[]{"close","claim"})if(nodes.TryGetValue(id,out var rt)){var graphics=new List<Graphic>();foreach(var g in rt.GetComponentsInChildren<Graphic>())if(g.transform!=rt)graphics.Add(g);rt.gameObject.AddComponent<PreLevelButtonFeedback>().Configure(graphics.ToArray(),home.State.reduceMotion);}
            // The node's own clear hit image stays invisible; only the art and label dim.
            if(nodes.TryGetValue("claim",out var primary)&&!primary.GetComponent<Button>().interactable)foreach(var graphic in primary.GetComponentsInChildren<Graphic>())if(graphic.transform!=primary)graphic.color=new Color(graphic.color.r,graphic.color.g,graphic.color.b,.65f);
            // The protected save-error dialog can open over a paused board: keep the board visible
            // behind a stronger shade instead of painting Home's chapter art and a blur over it.
            backdrop.gameObject.SetActive(!view.error);shade.color=new Color(7/255f,18/255f,40/255f,view.error?.74f:.439f);
            var source=view.error?null:home.ProfileBackground;if(source&&(!blurred||source!=backdropSource)){ProfileBackdrop.Release(blurred);blurred=ProfileBackdrop.Blur(source.texture);backdropSource=source;backdrop.texture=blurred?(Texture)blurred:source.texture;}
            if(!view.error&&backdrop.texture){float a=Screen.width/(float)Screen.height,b=backdrop.texture.width/(float)backdrop.texture.height;backdrop.uvRect=a>b?new Rect(0,(1-b/a)/2,1,b/a):new Rect((1-a/b)/2,0,a/b,1);}
            dimensions=new Vector2Int(Screen.width,Screen.height);lastSafe=sr;revision=GameLocale.Revision;
        }
        public static void FitText(Text text,float width,float height,bool paragraph){text.horizontalOverflow=paragraph?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;if(paragraph){while(text.fontSize>9&&text.preferredHeight>height+.01f)text.fontSize--;}else LabelFit.Apply(text,width,height,9);}
        void Focus(string id){RectTransform rt;if(EventSystem.current&&nodes.TryGetValue(id,out rt))EventSystem.current.SetSelectedGameObject(rt.gameObject);}
        void OnDestroy(){ProfileBackdrop.Release(blurred);if(home)home.NavigationRequested.RemoveListener(Route);}
        static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
        static void Stretch(RectTransform rt){rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;}
        static void Place(RectTransform rt,float x,float y,float w,float h){rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);}
    }
}
