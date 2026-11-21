using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.UI;using UnityEngine.EventSystems;
using HeartOfTheRain.App.Home;using HeartOfTheRain.App.PreLevel;using HeartOfTheRain.App.Journey;using HeartOfTheRain.App.Leaderboard;using HeartOfTheRain.App.Teams;using HeartOfTheRain.App.Localization;
using TMPro;
namespace HeartOfTheRain.App.Shop
{
 [DisallowMultipleComponent] public sealed class ShopPage:MonoBehaviour
 {
  public HomePage home;public ShopAssets assets;public bool openOnStart;
  ShopSession session;Canvas canvas;CanvasScaler scaler;CanvasGroup fade;RectTransform safe,backdropRoot,chrome,viewport,content,overlay;ScrollRect scroll;
  ShopCarouselInput carousel;RectTransform carouselViewport,carouselTrack;
  HeartOfTheRain.App.Advertising.RewardedShop85 rewarded;
  HeartOfTheRain.App.ShopCheckout86.ShopCheckoutHost86 checkout;
  HeartOfTheRain.App.ShopCheckout86.DirectShopCheckoutHost132 directCheckout;
  Vector2Int lastSize;Rect lastSafe;float lastScale,opened,savedPosition=1;string returnFocus="nav-shop";bool videoEntry,adsDirty,checkoutDirty;string renderedAdKey="",renderedAdMessage="";
  ShopFrame renderedFrame;
  int renderedLocale;
  bool catalogChanged,renderedReducedMotion;
  bool observedAdReward;
  int adCoinAmount,animatedBalance;
  float adCoinElapsed;
  ShopCoinRewardReveal adCoinReveal;
  readonly Dictionary<string,RectTransform> nodes=new Dictionary<string,RectTransform>();
  public bool IsVisible=>canvas&&canvas.gameObject.activeSelf;public ShopSession ReviewSession=>session;
  bool DirectEconomy=>home&&home.GetComponent<HeartOfTheRain.App.Profile.PlayerProfileHost>()?.LocalEconomyMode==true;
  Font BodyFont=>assets.teams.leaderboard.journey.home.regularFont;Font BoldFont=>assets.teams.leaderboard.journey.home.boldFont;
  void Start()
  {
   if(!home||!assets||!assets.catalog){Debug.LogError("Assign Shop assets, Home and catalogue.",this);enabled=false;return;}
   home.Build();if(session==null)session=new ShopSession(JsonUtility.FromJson<ShopCatalog>(assets.catalog.text));rewarded=gameObject.AddComponent<HeartOfTheRain.App.Advertising.RewardedShop85>();rewarded.Configure(home);rewarded.Changed+=AdsChanged;home.NavigationRequested.AddListener(Route);UpdateHomeVideo();if(DirectEconomy){EnsureCheckout();if(directCheckout)directCheckout.RecoverPendingAtHome();}if(openOnStart)Show();
#if HOTR_DIRECT_PAY132 && !HOTR_FIRST_MODERATION130
   StartCoroutine(WarmDirectPricesWhenReady());
#endif
  }
#if HOTR_DIRECT_PAY132 && !HOTR_FIRST_MODERATION130
  System.Collections.IEnumerator WarmDirectPricesWhenReady(){
   while(this&&home){var profile=home.GetComponent<HeartOfTheRain.App.Profile.PlayerProfileHost>();
    if(profile&&profile.Ready&&profile.LocalEconomyMode){bool alreadyBound=directCheckout;EnsureCheckout();
     if(directCheckout){if(!alreadyBound)directCheckout.RecoverPendingAtHome();directCheckout.Prewarm();}yield break;}
    yield return new WaitForSecondsRealtime(.2f);
   }
  }
#endif
  public void ApplyCatalog(ShopCatalog value){if(session==null)session=new ShopSession(value);else session.ApplyCatalog(value);catalogChanged=true;savedPosition=1;if(IsVisible)Reflow(1);}
  public void ResetPreview(){ApplyCatalog(JsonUtility.FromJson<ShopCatalog>(assets.catalog.text));}
  void Route(string action){if(action=="video"){videoEntry=true;savedPosition=1;Show();}else if(action=="shop"||action=="coins")Show();else if(action=="home"||action=="journey"||action=="leaderboard"||action=="teams"||action=="team")Hide(false);}
  public void Show()
  {
   if(session==null){videoEntry=false;return;}var flow=home.GetComponent<HomeLevelFlow>();var modal=home.GetComponent<PreLevelModal>();if((flow&&flow.Playing)||(modal&&modal.IsVisible)){videoEntry=false;return;}
   var journey=home.GetComponent<JourneyPage>();if(journey)journey.Hide(false);var ranks=home.GetComponent<LeaderboardPage>();if(ranks)ranks.Hide(false);var team=home.GetComponent<TeamsPage>();if(team)team.Hide(false);
   home.ShowEvents(false);session.Close();Build();canvas.gameObject.SetActive(true);home.SetPresentation(false,false);opened=Time.unscaledTime;EnsureCheckout();Reflow(savedPosition);StartCoroutine(OpenServices(videoEntry));Focus(videoEntry?"ad-action":"nav-shop");videoEntry=false;
  }
  // A purchase or ad flow holds the page. Refreshing prices or status never does.
  bool PaymentCommitting=>(rewarded&&rewarded.Busy&&!rewarded.Reading)||(checkout&&checkout.Busy&&!checkout.Reading)||(directCheckout&&directCheckout.Busy&&!directCheckout.Reading&&!directCheckout.BackgroundRecovery);
  public void Hide(bool showHome=true)
  {
   if(!IsVisible||PaymentCommitting)return;if(rewarded)rewarded.Hide();FinishAdCoinReveal();savedPosition=scroll.verticalNormalizedPosition;session.Close();canvas.gameObject.SetActive(false);
   if(showHome){home.SetPresentation(true,true);if(EventSystem.current)foreach(var c in home.GetComponentsInChildren<HomeControlLabel>())if(c.action=="shop"){var b=c.GetComponent<Button>();if(b&&b.interactable&&b.gameObject.activeInHierarchy){EventSystem.current.SetSelectedGameObject(b.gameObject);break;}}}
  }
  public void Request(string action)
  {
   if(!IsVisible||string.IsNullOrEmpty(action)||action=="disabled")return;
   if(PaymentCommitting)return;
   if(action.StartsWith("ad:",StringComparison.Ordinal)){if(!session.Modal&&rewarded)rewarded.Request(action);return;}
   if(action.StartsWith("checkout:",StringComparison.Ordinal)){if(directCheckout)directCheckout.Request(action);else if(checkout)checkout.Request(action);return;}
   if(session.Modal&&action!="close")return;
   if(action=="home"){Hide();return;}
   if(action=="journey"||action=="leaderboard"||action=="teams"){Hide(false);home.NavigationRequested.Invoke(action);return;}
   if(action=="shop")return;
   float position=scroll.verticalNormalizedPosition;string focus="";
   if(action.StartsWith("offer:",StringComparison.Ordinal)){string id=action.Substring(6);int special=Array.FindIndex(session.Specials,o=>o.id==id);if(special>=0){
    if(carousel&&carousel.Busy)return;
    // A card's button must always open its own offer. If the carousel selection
    // changed during a gesture, reject the stale button instead of silently
    // substituting a different product at the tap location.
    if(carousel&&session.SpecialIndex!=special)return;
    session.SelectSpecial(special);
   }if(!session.Open(id))return;returnFocus="offer-"+id+"-view";focus="detail-close";}
   else if(action=="close"){session.Close();focus=returnFocus;}
   else return;
   Reflow(position);if(focus.Length>0)Focus(focus);
  }
  void Build()
  {
   if(canvas)return;var root=Rect("Shop Canvas",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=70;
#if UNITY_2022_3_OR_NEWER
   canvas.vertexColorAlwaysGammaSpace=true;
#endif
   scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;root.gameObject.AddComponent<GraphicRaycaster>();fade=root.gameObject.AddComponent<CanvasGroup>();
   safe=Rect("Shop safe area",root);safe.gameObject.AddComponent<RectMask2D>();backdropRoot=Rect("Shop backdrop",safe);
   viewport=Rect("Shop viewport",safe);viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
   content=Rect("Shop offers",viewport);scroll.content=content;chrome=Rect("Shop fixed header and navigation",safe);overlay=Rect("Offer details",safe);
  }
  void Update()
  {
   if(!IsVisible)return;if(LayoutChanged||renderedLocale!=GameLocale.Revision||renderedReducedMotion!=home.State.reduceMotion)Reflow(scroll.verticalNormalizedPosition);
   fade.alpha=home.State.reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-opened)/.2f);
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
   bool back=UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
   bool back=Input.GetKeyDown(KeyCode.Escape);
#endif
   if(back){if(rewarded&&rewarded.LoadingAd)rewarded.CancelLoad();else if(session.Modal)Request("close");else Hide();}
  }
  // Several services can report in one frame. Rebuild once, and only for a change the page shows.
  void LateUpdate()
  {
   if(!IsVisible)return;
   if(adsDirty||checkoutDirty)RefreshServiceViews();
   AnimateAdCoinBalance();
  }
  void RefreshServiceViews()
  {
   float position=scroll.verticalNormalizedPosition;if(checkoutDirty){Reflow(position);return;}adsDirty=false;
   var view=AdView;if(AdKey(view)!=renderedAdKey){ReflowView(position,view);return;}if(view.message==renderedAdMessage)return;renderedAdMessage=view.message;
   if(nodes.TryGetValue("ad-status",out var status))
   {
    var text=status.GetComponent<Text>();text.fontSize=HeartOfTheRain.App.Advertising.RewardedAdsLayout85.StatusFontSize;text.text=view.message;
    FitParagraph(text,status.rect.height);
    renderedFrame.content.elements.Find(e=>e.id=="ad-status").text=view.message;
   }
  }
  HeartOfTheRain.App.Advertising.AdShopView85 AdView=>HeartOfTheRain.App.Advertising.AdShopView85.From(rewarded);
  string AdKey(HeartOfTheRain.App.Advertising.AdShopView85 view)=>view.button+"|"+view.action+"|"+view.rewardCoins+"|"+!string.IsNullOrEmpty(view.message)+"|"+PaymentCommitting+"|"+home.State.coins;
  bool LayoutChanged=>lastSize.x!=Screen.width||lastSize.y!=Screen.height||lastSafe!=Screen.safeArea||Mathf.Abs(lastScale-home.CurrentUIScale)>.01f;
  void Reflow(float position)=>ReflowView(position,AdView);
  void ReflowView(float position,HeartOfTheRain.App.Advertising.AdShopView85 adView)
  {
   adsDirty=checkoutDirty=false;renderedAdKey=AdKey(adView);renderedAdMessage=adView.message;
   var previous=renderedFrame;
   bool resetLayout=previous==null||LayoutChanged||renderedReducedMotion!=home.State.reduceMotion;
   float scale=resetLayout?home.CurrentUIScale:lastScale;
   Rect sr=Screen.safeArea;if(sr.width<=0||sr.height<=0)sr=new Rect(0,0,Screen.width,Screen.height);
   float w=sr.width/scale,h=sr.height/scale;
   var frame=ShopLayout.Build(w,h,session,adCoinAmount>0?animatedBalance:home.State.coins,adView);
   HeartOfTheRain.App.ShopCheckout86.ShopCheckoutUi86.Apply(frame,session,directCheckout?HeartOfTheRain.App.ShopCheckout86.CheckoutUiState86.From(directCheckout,session.Modal):HeartOfTheRain.App.ShopCheckout86.CheckoutUiState86.From(checkout));
   // A checkout or ad notification can arrive during the same open. Compare
   // what is actually displayed before replacing any live controls.
   bool chromeChanged=resetLayout||!SameElements(previous.chrome,frame.chrome);
   bool offersChanged=resetLayout||catalogChanged||!SameElements(previous.content,frame.content)||!SameElements(previous.specials,frame.specials);
   bool overlayChanged=resetLayout||!SameElements(previous.overlay,frame.overlay);
   var selected=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
   if(resetLayout)
   {
    scaler.scaleFactor=scale;canvas.scaleFactor=scale;
    Place(safe,sr.x/scale,(Screen.height-sr.yMax)/scale,w,h);
    Place(backdropRoot,0,0,frame.width,frame.height);Place(chrome,0,0,frame.width,frame.height);Place(overlay,0,0,frame.width,frame.height);
   }
   if(chromeChanged){ClearChildren(backdropRoot);Replace(previous?.chrome,frame.chrome,chrome);}
   if(offersChanged)
   {
    Forget(previous?.specials);carousel=null;
    Place(viewport,0,frame.viewportY,frame.width,frame.viewportHeight);
    Place(content,0,0,frame.content.width,frame.content.height);
    Replace(previous?.content,frame.content,content);
    RenderCarousel(frame,scale);
   }
   if(overlayChanged)Replace(previous?.overlay,frame.overlay,overlay);
   if(chromeChanged||offersChanged||overlayChanged)HeartOfTheRain.Branding.Fonts.OutlinedUiText.ApplyActionLabels(nodes);
   bool blocked=session.Modal||PaymentCommitting;foreach(var section in new[]{chrome,viewport}){var group=section.GetComponent<CanvasGroup>();if(!group)group=section.gameObject.AddComponent<CanvasGroup>();group.interactable=!blocked;group.blocksRaycasts=!blocked;}scroll.enabled=!blocked;
   if(chromeChanged)MainNavigationFeedback.Bind(nodes,home.State.reduceMotion);
   if(chromeChanged||offersChanged)Canvas.ForceUpdateCanvases();
   if(offersChanged||!Mathf.Approximately(scroll.verticalNormalizedPosition,position))scroll.verticalNormalizedPosition=position;
   renderedFrame=frame;catalogChanged=false;renderedLocale=GameLocale.Revision;renderedReducedMotion=home.State.reduceMotion;
   lastSize=new Vector2Int(Screen.width,Screen.height);lastSafe=Screen.safeArea;lastScale=scale;
   if(selected&&!selected.activeInHierarchy)Focus(selected.name);
  }
  static bool SameElements(HomeFrame previous,HomeFrame next)
  {
   if(previous.width!=next.width||previous.height!=next.height||previous.elements.Count!=next.elements.Count)return false;
   for(int index=0;index<previous.elements.Count;index++)
   {
    var a=previous.elements[index];var b=next.elements[index];
    if(a.id!=b.id||a.parent!=b.parent||a.kind!=b.kind||a.asset!=b.asset||a.text!=b.text||a.action!=b.action||a.label!=b.label||a.color!=b.color||
       a.x!=b.x||a.y!=b.y||a.width!=b.width||a.height!=b.height||a.fontSize!=b.fontSize||
       a.sliced!=b.sliced||a.preserveAspect!=b.preserveAspect||a.shadow!=b.shadow||a.bottomFill!=b.bottomFill)return false;
   }
   return true;
  }
  void Forget(HomeFrame frame)
  {if(frame!=null)foreach(var element in frame.elements)nodes.Remove(element.id);}
  void Replace(HomeFrame previous,HomeFrame next,RectTransform root)
  {Forget(previous);ClearChildren(root);Render(next,root);}
  void ClearChildren(RectTransform root)
  {foreach(Transform child in root){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
  void RenderCarousel(ShopFrame frame,float scale)
  {
   if(frame.specials.elements.Count>0)
   {
    carouselViewport=Rect("Special Offers swipe area",content);Place(carouselViewport,frame.carouselX,frame.carouselY,frame.carouselWidth,frame.carouselHeight);
    carouselViewport.gameObject.AddComponent<Image>().color=Color.clear;carouselViewport.gameObject.AddComponent<RectMask2D>();
    carouselTrack=Rect("Special Offers sliding track",carouselViewport);Place(carouselTrack,-frame.carouselOffset,0,frame.specials.width,frame.specials.height);Render(frame.specials,carouselTrack);
    carousel=carouselViewport.gameObject.AddComponent<ShopCarouselInput>();carousel.Configure(carouselTrack,scroll,frame.carouselStride,scale,session.Specials.Length,session.SpecialIndex,()=>!IsVisible||session.Modal,()=>home.State.reduceMotion,i=>{session.SelectSpecial(i);SetCarouselButtons();},FocusSpecial);
    foreach(var button in carouselTrack.GetComponentsInChildren<Button>()){var nav=button.navigation;nav.mode=Navigation.Mode.Vertical;button.navigation=nav;button.gameObject.AddComponent<ShopCarouselNavigation>().carousel=carousel;}
    SetCarouselButtons();
   }
  }
  void Render(HomeFrame frame,RectTransform root)
  {
   foreach(var e in frame.elements)
   {
    var parent=string.IsNullOrEmpty(e.parent)?e.id=="background"?backdropRoot:root:nodes[e.parent];var rt=Rect(e.id,parent);Place(rt,e.x,e.y,e.width,e.height);nodes[e.id]=rt;
    if(e.kind=="group")
    {if(string.IsNullOrEmpty(e.action))continue;var im=rt.gameObject.AddComponent<Image>();im.color=Color.clear;var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.None;b.interactable=e.action!="disabled";string action=e.action;b.onClick.AddListener(()=>Request(action));var label=rt.gameObject.AddComponent<HomeControlLabel>();label.action=action;label.label=e.label;}
    else if(e.kind=="text"||e.kind=="lefttext"||e.kind=="subtext"||e.kind=="leftsubtext"||e.kind=="adparagraph")
    {var roles=assets.teams.leaderboard.journey.home.fontRoles;
     bool tmpHeading=e.id=="title"||e.id=="special-heading"||e.id=="mega-heading"||e.id=="coins-heading"||e.id=="detail-title";
     if(tmpHeading&&roles&&roles.majorHeadingTmp&&roles.supportingLabelTmp)
     {var t=rt.gameObject.AddComponent<TextMeshProUGUI>();t.font=e.id=="title"||e.id=="detail-title"?roles.majorHeadingTmp:roles.supportingLabelTmp;t.text=e.text;t.color=ColorOf(e.color);t.fontSize=e.fontSize;t.enableAutoSizing=true;t.fontSizeMin=Mathf.Min(11,e.fontSize);t.fontSizeMax=e.fontSize;t.alignment=TextAlignmentOptions.Center;HeartOfTheRain.Branding.Fonts.OptionFFontRoles.SetNoWrap(t);t.overflowMode=TextOverflowModes.Ellipsis;t.richText=false;t.raycastTarget=false;t.fontStyle=FontStyles.Normal;if(e.id=="title")HeartOfTheRain.Branding.Fonts.OptionFFontRoles.ApplyMainPageHeader(t,roles);}
     else {var t=rt.gameObject.AddComponent<Text>();t.font=roles?roles.Shop(e.id,e.kind):null;if(!t.font)t.font=e.kind.Contains("subtext")||e.kind=="adparagraph"?BodyFont:BoldFont;t.text=e.text;t.color=ColorOf(e.color);t.fontSize=e.fontSize;t.supportRichText=false;t.raycastTarget=false;t.alignment=e.kind.StartsWith("left",StringComparison.Ordinal)?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;t.horizontalOverflow=e.kind=="adparagraph"?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Truncate;if(e.kind=="adparagraph")FitParagraph(t,e.height);else LabelFit.Apply(t,e.width,e.height,9);if(e.shadow){var shadow=rt.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,.035f,.08f,.9f);shadow.effectDistance=new Vector2(0,-1);}}}
    else if(e.kind=="cover")
    {var sprite=assets.Find(e.asset);var image=rt.gameObject.AddComponent<RawImage>();image.texture=sprite?sprite.texture:null;image.color=Color.white;image.raycastTarget=false;}
    else
    {var im=rt.gameObject.AddComponent<Image>();if(e.kind!="color")im.sprite=ShopButtonSkin.Resolve(e.asset)??assets.Find(e.asset);im.color=ColorOf(e.color);im.type=e.sliced?Image.Type.Sliced:Image.Type.Simple;im.pixelsPerUnitMultiplier=e.sliced&&!ShopButtonSkin.Is(e.asset)?4:1;im.preserveAspect=e.preserveAspect;SpriteFit.Center(im);im.raycastTarget=false;
     if(e.asset=="SP_Header"||e.asset=="SP_Special"||e.asset=="SP_Previous"||e.asset=="SP_Next"||e.asset=="TA_Close_Disc")BlueSwatch395.Apply(im,e.asset=="TA_Close_Disc");}
   }
   foreach(var e in frame.elements){if(e.id=="background"||e.id=="modal-shade"){var backdrop=nodes[e.id].GetComponent<MaskableGraphic>();PageBackdrop90.Fill(backdrop,canvas);if(e.id=="background")PageBackdrop90.Sky(backdrop);}if(e.kind=="cover"){var image=nodes[e.id].GetComponent<RawImage>();if(e.id=="background")PageBackdrop90.MatchRankings(image);else PageBackdrop90.Cover(image);}}
   foreach(var e in frame.elements)if(!string.IsNullOrEmpty(e.action)&&e.action!="disabled"&&!e.id.StartsWith("nav-",StringComparison.Ordinal))
   {var gs=new List<Graphic>();foreach(var n in nodes)if(n.Key.StartsWith(e.id+"-",StringComparison.Ordinal)){var g=n.Value.GetComponent<Graphic>();if(g)gs.Add(g);}nodes[e.id].gameObject.AddComponent<PreLevelButtonFeedback>().Configure(gs.ToArray(),home.State.reduceMotion);}
  }
  static void FitParagraph(Text text,float height)
  {while(text.fontSize>11&&text.preferredHeight>height)text.fontSize--;}
  void SetCarouselButtons()
  {
   string prefix="slide-"+(session.Specials.Length>1?session.SpecialIndex+1:0)+"-";
   foreach(var button in carouselTrack.GetComponentsInChildren<Button>())button.interactable=button.name.StartsWith(prefix,StringComparison.Ordinal);
  }
  void FocusSpecial(){if(session.CurrentSpecial!=null)Focus("slide-"+(session.Specials.Length>1?session.SpecialIndex+1:0)+"-offer-"+session.CurrentSpecial.id+"-view");}
  void Focus(string id){RectTransform rt;if(!EventSystem.current)return;if(!nodes.TryGetValue(id,out rt)){if(id.StartsWith("offer-",StringComparison.Ordinal)&&session.CurrentSpecial!=null&&id=="offer-"+session.CurrentSpecial.id+"-view")FocusSpecial();return;}var b=rt.GetComponent<Selectable>();if(b&&b.IsInteractable())EventSystem.current.SetSelectedGameObject(rt.gameObject);}
  static Color ColorOf(string value){Color c;return ColorUtility.TryParseHtmlString(value,out c)?c:Color.white;}
  static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
  static void Place(RectTransform rt,float x,float y,float w,float h){rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);}
  void AdsChanged()
  {
   UpdateHomeVideo();
   int received=rewarded.ReceivedCoins;
   if(received==0)
   {
    if(observedAdReward)FinishAdCoinReveal();
    observedAdReward=false;
   }
   else if(!observedAdReward)
   {
    observedAdReward=true;
    if(IsVisible)
    {
     // Wallet credit may arrive under the native ad or already be restored
     // from its receipt. Hold the visible starting balance until dismissal.
     adCoinAmount=received;
     adCoinElapsed=0;
     animatedBalance=Math.Max(0,home.State.coins-received);
    }
   }
   if(!IsVisible)return;
   if(Application.isPlaying)adsDirty=true;else Reflow(scroll.verticalNormalizedPosition);
  }
  void AnimateAdCoinBalance()
  {
   if(adCoinAmount==0)return;
   if(session.Modal){FinishAdCoinReveal();return;}
   if(PaymentCommitting||!home.RewardPresentationForeground)
   {
    adCoinReveal?.Hide();
    SetAdCardRewardOpacity(1);
    SetCoinBalance(animatedBalance,1);
    return;
   }
   if(!nodes.TryGetValue("balance-icon",out var wallet))return;
   if(adCoinReveal==null)
   {
    adCoinReveal=new ShopCoinRewardReveal(safe,overlay,BoldFont,assets.Find("RewardCoin"),
     assets.Find("LB2_RowTop"),assets.Find("RewardStar_R2"));
   }
   bool reduced=home.State.reduceMotion;
   float duration=reduced?ShopCoinRewardReveal.StaticDuration:ShopCoinRewardReveal.Duration;
   if(adCoinElapsed>=duration){FinishAdCoinReveal();return;}
   nodes.TryGetValue("ad-reward-coin",out var source);
   adCoinReveal.Draw(source,viewport,wallet,adCoinAmount,adCoinElapsed,reduced);
   SetAdCardRewardOpacity(reduced?1:ShopCoinRewardReveal.CardOpacity(adCoinElapsed));
   float count=reduced?1:ShopCoinRewardReveal.CollectionProgress(adCoinElapsed);
   int total=home.State.coins,start=Math.Max(0,total-adCoinAmount);
   animatedBalance=start+Mathf.RoundToInt((total-start)*count);
   SetCoinBalance(animatedBalance,reduced?1:1+.11f*ShopCoinRewardReveal.WalletImpact(adCoinElapsed));
   adCoinElapsed+=Mathf.Min(Time.unscaledDeltaTime,.1f);
  }
  void SetCoinBalance(int coins,float scale)
  {
   if(!nodes.TryGetValue("balance",out var node))return;
   node.localScale=Vector3.one*scale;
   var label=node.GetComponent<Text>();
   string value=HomeLayoutEngine.CompactNumber(coins);
   if(label.text==value)return;
   var element=renderedFrame.chrome.elements.Find(e=>e.id=="balance");
   element.text=label.text=value;label.fontSize=element.fontSize;LabelFit.Apply(label,node.rect.width,node.rect.height,9);
  }
  void SetAdCardRewardOpacity(float opacity)
  {
   SetOpacity("ad-reward-coin");
   SetOpacity("ad-reward-count");

   void SetOpacity(string id)
   {
    if(!nodes.TryGetValue(id,out var node)||!node.TryGetComponent<Graphic>(out var graphic))return;
    Color color=graphic.color;
    color.a=opacity;
    graphic.color=color;
   }
  }
  void FinishAdCoinReveal()
  {
   if(adCoinAmount==0)return;
   adCoinAmount=0;adCoinElapsed=0;
   adCoinReveal?.Hide();
   SetAdCardRewardOpacity(1);
   SetCoinBalance(home.State.coins,1);
  }
  void UpdateHomeVideo(){if(!home||!rewarded)return;bool visible=rewarded.Configured,eligible;
   string foot=HeartOfTheRain.App.Advertising.AdShopView85.HomePlate(visible,rewarded.ProviderInstalled,rewarded.Busy,rewarded.HasPending,rewarded.ReadFailed,rewarded.Status,rewarded.ServerNow,out eligible);
   home.SetRewardedShortcut(visible,eligible,foot);}
  void EnsureCheckout(){if(checkout||directCheckout)return;directCheckout=HeartOfTheRain.App.ShopCheckout86.DirectShopCheckoutHost132.Select(home);if(directCheckout){directCheckout.Changed+=CheckoutChanged;directCheckout.Deferred+=CheckoutDeferred;return;}checkout=HeartOfTheRain.App.ShopCheckout86.ShopCheckoutHost86.Select(home);if(checkout)checkout.Changed+=CheckoutChanged;}
  void CheckoutDeferred(){if(!IsVisible||!session.Modal)return;session.Close();if(Application.isPlaying)checkoutDirty=true;else Reflow(scroll.verticalNormalizedPosition);}
  void CheckoutChanged(){if(!IsVisible)return;string pending=directCheckout?directCheckout.PendingProduct:checkout?checkout.PendingProduct:null;if(pending!=null&&session.OpenOfferId!=pending){session.Close();session.Open(pending);}if(Application.isPlaying)checkoutDirty=true;else Reflow(scroll.verticalNormalizedPosition);}
  System.Collections.IEnumerator OpenServices(bool prioritizeVideo){if(prioritizeVideo&&IsVisible&&rewarded)rewarded.Show();if(directCheckout)directCheckout.Show();else if(checkout){checkout.Show();while(IsVisible&&checkout.Busy)yield return null;}if(!prioritizeVideo&&IsVisible&&rewarded)rewarded.Show();}
  void OnDestroy(){if(rewarded)rewarded.Changed-=AdsChanged;if(checkout)checkout.Changed-=CheckoutChanged;if(directCheckout){directCheckout.Changed-=CheckoutChanged;directCheckout.Deferred-=CheckoutDeferred;}if(home)home.NavigationRequested.RemoveListener(Route);}
 }
}
