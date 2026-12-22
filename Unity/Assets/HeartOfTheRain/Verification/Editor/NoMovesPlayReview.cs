#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HeartOfTheRain.App.Advertising;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.NoMoves;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
namespace HeartOfTheRain.Verification {
 [InitializeOnLoad] public static class NoMovesPlayReview {
  const string Key="HOTR.NoMoves.Play";static bool launched;static int original,first;
  static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static EditorWindow View()=>EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
  static object Group(){var a=typeof(UnityEditor.Editor).Assembly;var t=a.GetType("UnityEditor.GameViewSizes");var instance=typeof(ScriptableSingleton<>).MakeGenericType(t).GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);return t.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeGroupType"),EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android?"Android":"Standalone")});}
  static readonly Vector2Int[] Sizes={new Vector2Int(393,852),new Vector2Int(320,568),new Vector2Int(768,1024),new Vector2Int(1179,2556),new Vector2Int(1572,3408)};
  static NoMovesPlayReview(){if(SessionState.GetBool(Key,false)){original=SessionState.GetInt(Key+".original",0);first=SessionState.GetInt(Key+".first",0);if(NoMovesReviewProbe.ReviewExit)SceneManager.sceneLoaded+=AttachExitProfile;EditorApplication.update+=Tick;}}
  static void AttachExitProfile(Scene scene,LoadSceneMode mode){
   var firstStart=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();
   if(!firstStart)return;
   SceneManager.sceneLoaded-=AttachExitProfile;
   var host=firstStart.home.GetComponent<PlayerProfileHost>();
   if(!host)host=firstStart.home.gameObject.AddComponent<PlayerProfileHost>();
   host.VerificationRepository=NoMovesReviewProbe.CreateExitProfile();
   host.VerificationAuthorityFactory=_=>new UnavailableGiftAuthority();
   host.VerificationLivesClock=()=>NoMovesReviewProbe.ExitReviewTime;
  }
  public static void Run(){var group=Group();first=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);original=(int)View().GetType().GetProperty("selectedSizeIndex",Private|BindingFlags.Public).GetValue(View());SessionState.SetInt(Key+".original",original);SessionState.SetInt(Key+".first",first);
   var a=typeof(UnityEditor.Editor).Assembly;foreach(var s in Sizes){var v=Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"),BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),s.x,s.y,"HOTR No Moves R2"},null);group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{v});}
   SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/FirstStart/Scenes/M65_First_Start.unity");UnityEngine.Object.FindFirstObjectByType<FirstStartPage>().reviewAlways=true;EditorApplication.isPlaying=true;
  }
  static void Tick(){if(!EditorApplication.isPlaying||EditorApplication.isCompiling||launched)return;launched=true;var probe=new GameObject("No Moves native connected verification").AddComponent<NoMovesReviewProbe>();probe.SetSize=n=>View().GetType().GetProperty("selectedSizeIndex",Private|BindingFlags.Public).SetValue(View(),first+n);probe.Finished=code=>{SessionState.EraseBool(Key);View().GetType().GetProperty("selectedSizeIndex",Private|BindingFlags.Public).SetValue(View(),original);var group=Group();for(int n=Sizes.Length-1;n>=0;n--)group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+n});EditorApplication.Exit(code);};}
 }
 public sealed class NoMovesReviewProbe:MonoBehaviour {
  [Serializable] public sealed class Report {public string status="RUNNING",utc,error,scope="Native Editor live connected GameplayScreen, isolated memory profile, synthetic one-move budget, modal/shop/continue/restart/confirmed-loss routing and native camera+UGUI composites. Timed card rendering uses an explicit simulated foreground in the offscreen Editor. Not owner save, physical input, IAP or device certification.";public int checks,layouts,noticeFramesDuringCheckpoint,exitFramesDuringCheckpoint;public List<string> frames=new List<string>(),flow=new List<string>();}
  public Action<int> SetSize,Finished;Report report;HomePage home;HomeLevelFlow flow;PlayerProfileHost host;GameplayScreen game;NoMovesController controller;double deadline;int oldLocale;
  internal const long ExitReviewTime=100000;
  internal static bool ReviewExit=>Environment.GetEnvironmentVariable("HOTR_NO_MOVES_EXIT_REVIEW")=="1";
  FileProfileRepository exitRepository;
  HeldWrite heldWrite;
  sealed class HeldWrite {
   readonly int mainThread=Thread.CurrentThread.ManagedThreadId;
   readonly ManualResetEventSlim release=new ManualResetEventSlim(false);
   int writes,mainThreadWrite;
   public int Writes=>Volatile.Read(ref writes);
   public bool MainThreadWrite=>Volatile.Read(ref mainThreadWrite)!=0;
   public void AtCheckpoint(string checkpoint){
    if(checkpoint!="TempFlushed")return;
    if(Thread.CurrentThread.ManagedThreadId==mainThread)Volatile.Write(ref mainThreadWrite,1);
    Interlocked.Increment(ref writes);
    if(MainThreadWrite)return;
    if(!release.Wait(TimeSpan.FromSeconds(15)))throw new TimeoutException("Test did not release the pending profile write");
   }
   public void Release()=>release.Set();
  }
  sealed class ScriptedRewardedAd:IRewardedAdsProvider85 {
   public bool Installed=>true;
   public Action<bool,string> Loaded;
   public Action<RewardedSignal85> Signal;
   public bool Disposed;
   public void Load(Action<bool,string> complete){Loaded=complete;}
   public void Show(Action<RewardedSignal85> signal){Signal=signal;}
   public void Dispose(){Disposed=true;}
  }
  // Exact approved copy, independently checked against the rendered R3 labels;
  // glyph-presence checks alone cannot catch literal question-mark corruption.
  static readonly string[] ExpectedLoading={"Loading offer...","Cargando oferta...","Chargement de l\u2019offre...","Angebot wird geladen...","\u0417\u0430\u0433\u0440\u0443\u0437\u043a\u0430 \u043f\u0440\u0435\u0434\u043b\u043e\u0436\u0435\u043d\u0438\u044f..."};
  static readonly string[] ExpectedOfferError={"Could not load the offer.","No se pudo cargar la oferta.","Impossible de charger l\u2019offre.","Angebot konnte nicht geladen werden.","\u041d\u0435 \u0443\u0434\u0430\u043b\u043e\u0441\u044c \u0437\u0430\u0433\u0440\u0443\u0437\u0438\u0442\u044c \u043f\u0440\u0435\u0434\u043b\u043e\u0436\u0435\u043d\u0438\u0435."};
  static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static string Output=>Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_NO_MOVES_OUTPUT")??"../Verification/Evidence/NoMovesR2");
  internal static FileProfileRepository CreateExitProfile(){
   if(!Output.StartsWith(@"F:\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("The exit test profile must stay on F:");
   return new FileProfileRepository(Path.Combine(Output,"ExitProfileFixture_"+Guid.NewGuid().ToString("N")),()=>PlayerProfile.New(new[]{5,5,3,2}));
  }
  static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,Private).GetValue(o);
  static void Set(object o,string n,object v)=>o.GetType().GetField(n,Private).SetValue(o,v);
  void Check(bool value,string label){report.checks++;if(!value)throw new Exception(label);}
  void Start(){report=new Report{utc=DateTime.UtcNow.ToString("o")};Directory.CreateDirectory(Output);deadline=Time.realtimeSinceStartupAsDouble+480;oldLocale=GameLocale.Current;Application.logMessageReceived+=Log;StartCoroutine(Run());}
  void Update(){if(report.status=="RUNNING"&&Time.realtimeSinceStartupAsDouble>deadline)Finish(new TimeoutException("No Moves connected review timeout"));}
  void Log(string text,string trace,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)Finish(new Exception(text+"\n"+trace));}
  IEnumerator WaitReady(){while(!(game=UnityEngine.Object.FindFirstObjectByType<GameplayScreen>())||!game.Ready||game.ReviewInputBlocked)yield return null;yield return null;}
  void BudgetOne(){var c=game.Model.Checkpoint();c.board.moves=1;var b=BoardModel.FromCheckpoint(game.Model.Level,c);Set(game,"board",b);Set(game,"idle",b.Snapshot());}
  void Swap(){
   var p=game.EarlyMatchActive?new[]{Field<Cell>(game,"lessonFrom"),Field<Cell>(game,"lessonTo")}:game.Model.LegalSwaps().First();
   typeof(GameplayScreen).GetMethod("PlayerSwap",Private).Invoke(game,new object[]{p[0].x,p[0].y,p[1].x,p[1].y});
  }
  IEnumerator Run(){
   SetSize(0);yield return null;var first=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();while(!first||!first.Initialized){first=UnityEngine.Object.FindFirstObjectByType<FirstStartPage>();yield return null;}
   first.Request("skip");first.Request("skip");home=UnityEngine.Object.FindFirstObjectByType<HomePage>();flow=home.GetComponent<HomeLevelFlow>();host=home.GetComponent<PlayerProfileHost>();
   if(ReviewExit){yield return ReviewExitFlow();Finish(null);yield break;}
   GameLocale.Select(0);
   var appearance=home.GetComponent<ProfilePage>();appearance.Show();
   appearance.GetComponentsInChildren<Button>().Single(button=>button.name=="Choice Dariya").onClick.Invoke();
   appearance.Hide();
   var chosenAvatar=home.PlayerAvatar;
   Check(chosenAvatar&&appearance.Snapshot.avatarId=="Dariya","Daria uses the saved appearance ID");
   flow.Open(1);home.GetComponent<PreLevelModal>().Requested("play");yield return WaitReady();
   bool rewardedReview=Environment.GetEnvironmentVariable("HOTR_NO_MOVES_REWARDED_REVIEW")=="1";
   var ads=new List<ScriptedRewardedAd>();
   if(rewardedReview)game.GetComponent<NoMovesController>().VerificationRewardedProviderFactory=()=>{
    var ad=new ScriptedRewardedAd();ads.Add(ad);return ad;
   };
   host.Service.Change(p=>{p.coins=1600;return true;});host.Refresh();BudgetOne();Swap();while(game.Busy)yield return null;controller=game.GetComponent<NoMovesController>();while(!controller.Active)yield return null;
   Check(controller.Page.Screen=="notice"&&controller.Page.Visible,"The zero-move turn shows one out-of-moves notice first");
   var noticeBand=controller.Page.Nodes["Notice band"].GetComponent<Image>();
   Check(controller.Page.art&&noticeBand.sprite==controller.Page.art.notice&&!controller.Page.Nodes.ContainsKey("Notice frame"),"The live notice presents only its original band, with no second panel");
   var noticeRoot=controller.Page.Nodes["No Moves content"];var noticeSafe=(RectTransform)noticeRoot.parent;
   Check(noticeBand.rectTransform.rect.width<noticeSafe.rect.width&&noticeBand.rectTransform.rect.height==86,"The original short notice stays within the safe area");
   Check(game.ReviewInputBlocked&&controller.Page.R3==null,"The board is blocked and no Continue prefab flashes behind the notice");Capture("Connected_Notice_EN.png");
   controller.Request("back");Check(controller.Page.Screen=="notice"&&host.Service.Read().lives==5,"Back cannot dismiss or settle the timed notice");
   yield return new WaitForSecondsRealtime(.25f);Check(controller.Page.Screen=="notice","Notice remains visible long enough to read");
   HeartOfTheRain.NoMovesUI.NoMovesOverlayView firstOverlay=null;
   while(controller.Page.Screen=="notice"||controller.Page.Screen=="loading"){
    if(controller.Page.Screen=="loading"){Check(controller.Page.R3!=null,"Loading never displays the obsolete fallback Continue panel");if(firstOverlay==null)firstOverlay=controller.Page.R3;else Check(firstOverlay==controller.Page.R3,"Loading uses one Continue instance");}
    yield return null;
   }
   Check(game.Model.Status=="Out of moves"&&!game.GetComponent<GameplayHUD>().LossPending,"Zero-move turn is intercepted before old loss settlement");Check(controller.Page.Screen=="offer"&&host.Service.Read().lives==5,"The notice transitions to the Continue offer without a life debit");Check(firstOverlay==null||firstOverlay==controller.Page.R3,"Resolved offer reuses the same loading prefab");Check(!Field<Canvas>(controller.Page,"canvas").gameObject.activeSelf,"Continue does not draw the notice canvas underneath its panel");
   VerifyContinueDariya(controller.Page.R3.Dariya,chosenAvatar);
   string attempt=Field<string>(flow,"attemptId");string checkpoint=JsonUtility.ToJson(game.Model.Checkpoint());Check(host.Service.Read().attempts.Last().state=="Started","Attempt remains started");Capture("Connected_Offer_EN.png");
   if(rewardedReview){
    report.scope="Native Unity gameplay and Out of Moves UI with a transient profile and scripted rewarded-ad provider. No real ad request or device check.";
    yield return ReviewRewardedContinue(ads,attempt,checkpoint);
    Finish(null);yield break;
   }
   if(Environment.GetEnvironmentVariable("HOTR_MUROM_AVATAR_RESTORE_ONLY")=="1"){
    report.scope="Native Unity reconstruction of an exhausted attempt with a selected Daria avatar and an in-memory profile.";
    Set(flow,"gameplay",null);game.gameObject.SetActive(false);Destroy(game.gameObject);
    host.Service.RecoverInterrupted();
    var restoreAttempt=(IEnumerator)typeof(HomeLevelFlow).GetMethod("RestoreContinueAttempt",Private).Invoke(flow,null);
    flow.StartCoroutine(restoreAttempt);yield return null;
    while(!(game=UnityEngine.Object.FindFirstObjectByType<GameplayScreen>())||!game.Ready)yield return null;
    while(!(controller=game.GetComponent<NoMovesController>())||controller.Page.Screen!="offer")yield return null;
    Check(JsonUtility.ToJson(game.Model.Checkpoint())==checkpoint,"Restoration preserves the exact board checkpoint");
    Check(game.GetComponent<GameplayHUD>().GetComponentsInChildren<Image>().Single(image=>image.name=="Player avatar").sprite==chosenAvatar,
     "A restored game renders the selected Daria portrait");
    VerifyContinueDariya(controller.Page.R3.Dariya,chosenAvatar);
    controller.Page.Show("unknown",controller.Offer,host.Service.Read().coins,false);
    VerifyContinueDariya(controller.Page.Nodes["Dariya"].GetComponent<Image>(),chosenAvatar);
    report.flow.Add("Restored gameplay retains the chosen avatar and Continue retains its own Dariya art");
    Finish(null);yield break;
   }
   if(Environment.GetEnvironmentVariable("HOTR_NO_MOVES_NOTICE_ONLY")=="1"){
    report.scope="Native Editor connected GameplayScreen, one-move exhaustion, original single-band notice, safe-area layout, input blocking, minimum display duration and transition to one Continue offer. No purchase or Android claim.";
    report.flow.Add("Live zero-move turn / single-band notice / one Continue offer / no life loss");Finish(null);yield break;
   }
   if(Environment.GetEnvironmentVariable("HOTR_NO_MOVES_COIN_REVIEW")=="1")
    report.scope="Native Unity Play Mode on the live Out of Moves, Shop, Retry and gameplay screens. An isolated memory profile verifies repeated coin continuations, restoration and loss settlement.";
   else
    yield return ReviewLayoutsAndCards();
   yield return ReviewCoinContinue(chosenAvatar,checkpoint);
   Finish(null);
  }
  void VerifyContinueDariya(Image portrait,Sprite chosenAvatar){
   Check(portrait&&portrait.isActiveAndEnabled&&portrait.sprite&&portrait.sprite==controller.Page.art.hero&&portrait.sprite!=chosenAvatar,
    "The Continue modal shows its dedicated Dariya sprite for the selected player");
   Check(portrait.preserveAspect&&!portrait.GetComponentInParent<Mask>(),"Continue preserves Dariya's proportions and transparent silhouette");
  }
  void CaptureConfirmation(string name){
   NoMovesDeviceProbe.VerifyConfirmation(controller.Page,Check);
   var keep=controller.Page.Nodes["Keep attempt"].GetComponent<Button>();
   var end=controller.Page.Nodes["End attempt"].GetComponent<Button>();
   Capture(name,(image,camera)=>{
    var keepColor=SampleButtonFace(image,camera,keep);
    var endColor=SampleButtonFace(image,camera,end);
    Check(keepColor.g>keepColor.r*1.25f&&keepColor.g>keepColor.b*1.25f,"The rendered Keep Playing button has a green face");
    Check(endColor.r>endColor.g*1.25f&&endColor.r>endColor.b*1.25f,"The rendered End Level button has a red face");
   });
  }
  IEnumerator ReviewLayoutsAndCards(){
   // Exercise the actual page with a deliberately delayed asset/error and a
   // cancelled presentation. These are UI-only fixtures: no profile mutation.
   var timingObject=new GameObject("No Moves delayed-art fixture");var timing=timingObject.AddComponent<NoMovesPage>();timing.home=home;timing.ShowExhaustionNotice(0);timing.Show("loading",null,0,true);
   yield return new WaitForSecondsRealtime(1.3f);Check(timing.Screen=="notice"&&timing.Visible&&timing.R3==null,"Slow asset load keeps the notice instead of flashing an old Continue layout");
   timing.Show("error",null,0,false);float noticeDeadline=Time.realtimeSinceStartup+5;while(timing.Screen=="notice"&&Time.realtimeSinceStartup<noticeDeadline)yield return null;
   Check(timing.Screen=="error"&&timing.Visible,"A final load error replaces the notice with a recoverable error");
   timing.ShowExhaustionNotice(0);timing.Show("error",null,0,false);timing.Hide();yield return new WaitForSecondsRealtime(1.2f);Check(!timing.Visible,"Closing the page cancels a queued notice transition");Destroy(timingObject);
   controller.Page.R3.PackButton.onClick.Invoke();Check(controller.Page.Screen=="shop"&&host.Service.Read().coins==1600&&host.Service.Read().lives==5,"R3 coin card opens existing Shop without spending");controller.Request("back");
   controller.Page.R3.WalletButton.onClick.Invoke();Check(controller.Page.Screen=="shop","R3 wallet plus opens Shop");controller.Request("back");
   controller.Page.Show("error",null,1600,false);controller.Page.R3.PlayButton.onClick.Invoke();Check(controller.Page.Screen=="offer"&&controller.Offer!=null,"R3 error retries the offer rather than ending level");

   for(int size=0;size<5;size++)for(int locale=0;locale<5;locale++)foreach(string screen in new[]{"offer","shop","confirm","unknown","loading","error"}){
    SetSize(size);GameLocale.Select(locale);yield return null;yield return null;controller.Page.Show(screen,controller.Offer,host.Service.Read().coins,false);yield return null;Canvas.ForceUpdateCanvases();InspectText();
    if(screen=="loading"||screen=="error"){
     string expected=screen=="loading"?ExpectedLoading[locale]:ExpectedOfferError[locale];var overlay=controller.Page.R3;
     Check(NoMovesText.T(screen=="loading"?"loadingOffer":"offerError")==expected,"Exact localized transient copy survives source encoding: "+GameLocale.Codes[locale]+"/"+screen);
     Check(overlay&&overlay.Copy.text==expected,"Actual R3 body contains the exact localized transient copy: "+GameLocale.Codes[locale]+"/"+screen);
     Check(overlay.PlayLabel.text==(screen=="loading"?ExpectedLoading[locale]:GameLocale.T("Try again")),"Actual R3 button has correct localized loading/retry text: "+GameLocale.Codes[locale]+"/"+screen);
     Check(screen!="loading"||!overlay.PlayButton.interactable,"Loading copy remains a disabled offer action");
    }
    if(screen=="offer"){
     foreach(int wallet in new[]{0,700,899,900,1600}){controller.Page.Show("offer",controller.Offer,wallet,false);Canvas.ForceUpdateCanvases();var v=controller.Page.R3;Check(v&&v.Amount.text=="+5"&&v.Price.text=="900"&&v.PlayButton.interactable,"R3 offer independent of balance");Check(v.WalletButton.GetComponent<RectTransform>().anchoredPosition.x<20&&v.WalletPlus.sprite,"R3 wallet is left with plus");Check(v.Primary.type==Image.Type.Sliced&&v.Primary.rectTransform.rect.width<v.Band.rect.width-45&&Mathf.Abs(v.Primary.rectTransform.rect.height-57)<.1f,"R3 compact sliced Play On");Check(v.Pack.gameObject.activeSelf,"R3 coin browse card exists");float density=v.Primary.sprite.pixelsPerUnit/v.Primary.canvas.referencePixelsPerUnit*v.Primary.pixelsPerUnitMultiplier;Check(Mathf.Abs(density-300f/35)<.01f,"R3 primary corner density");InspectText();}
     controller.Page.Show("offer",controller.Offer,host.Service.Read().coins,false);
    }if(screen=="confirm")NoMovesDeviceProbe.VerifyConfirmation(controller.Page,Check);if(screen=="shop")foreach(var button in controller.Page.GetComponentsInChildren<Button>()){if(button.name!="Unavailable store purchase")continue;var rect=button.GetComponent<RectTransform>().rect;var image=button.targetGraphic as Image;Check(rect.height>=48&&rect.width<((RectTransform)button.transform.parent).rect.width*.5f,"Shop purchase buttons are compact with full touch height");Check(image&&Mathf.Abs(image.pixelsPerUnitMultiplier*image.sprite.pixelsPerUnit/image.canvas.referencePixelsPerUnit-10)<.01f,"Shop button corners use R3 density");}if(screen=="shop"){NoMovesDeviceProbe.VerifyShopBounds(controller.Page,Check);var scroll=controller.Page.Nodes["Coin pack viewport"].GetComponent<ScrollRect>();scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();NoMovesDeviceProbe.VerifyShopBounds(controller.Page,Check,true);if(size<3&&locale==0)Capture("Layout_"+size+"_en_shop_bottom.png");scroll.verticalNormalizedPosition=1;Canvas.ForceUpdateCanvases();}report.layouts++;
    if((size<3&&locale==0)||(size==0&&locale==4))Capture("Layout_"+size+"_"+GameLocale.Codes[locale]+"_"+screen+".png");
   }
   // Actual timed HUD cards in the offscreen Editor use an explicitly
   // simulated foreground; device lifecycle timing is accepted separately.
   controller.Page.Hide();var introHud=game.GetComponent<GameplayHUD>();introHud.VerificationObstacleForeground=true;
   report.checks+=NativeVerification.ObstacleTimingChecks99();
   var cards=ObstacleIntroductionRules.All.Where(c=>c.Family!="crate"&&c.Family!="moss").ToArray();
   deadline+=3*5*cards.Sum(card=>card.ReadSeconds);
   for(int size=0;size<3;size++)for(int lang=0;lang<5;lang++)foreach(var card in cards){
    SetSize(size);GameLocale.Select(lang);yield return null;yield return null;
    int completed=0;introHud.ShowObstacleIntroduction(card,()=>completed++,game.ObstacleIntroductionSprite(card.ArtKey));yield return null;Canvas.ForceUpdateCanvases();
    Check(introHud.ObstacleIntroductionVisible&&introHud.ObstacleIntroductionFamily==card.Family,"Actual HUD shows correct newcomer card");
    var dialog=Field<RectTransform>(introHud,"modal").Find("Dialog");Check(dialog.GetComponentsInChildren<Button>().Length==0,"Obstacle card has no Continue button or other manual action");InspectText(introHud.gameObject);
    if(lang==4&&(size==0||card.Family=="stone"))Capture("Obstacle_"+card.Family+"_ru_"+size+".png");
    if(size==0&&lang==0&&card.Family=="stone"){
     while(introHud.ObstacleIntroductionFullyVisibleSeconds<.2)yield return null;
     introHud.VerificationObstacleForeground=false;yield return null;double paused=introHud.ObstacleIntroductionFullyVisibleSeconds;
     yield return new WaitForSecondsRealtime(.25f);Check(completed==0&&introHud.ObstacleIntroductionVisible&&Math.Abs(introHud.ObstacleIntroductionFullyVisibleSeconds-paused)<.01,"Simulated background freezes the actual HUD card dwell");introHud.VerificationObstacleForeground=true;
    }
    double until=Time.realtimeSinceStartupAsDouble+card.ReadSeconds+5;
    while(completed==0){if(Time.realtimeSinceStartupAsDouble>until)throw new TimeoutException("Timed obstacle card did not dismiss: "+card.Family);Check(introHud.ObstacleIntroductionVisible,"Card remains visible before its timed completion");yield return null;}
    Check(completed==1&&!introHud.ObstacleIntroductionVisible&&introHud.LastObstacleIntroductionVisibleSeconds>=card.ReadSeconds,
     "Timed card dismisses after its full configured foreground reading time: "+card.Family);
    yield return null;Check(completed==1,"Timed completion cannot invoke the callback twice");report.layouts++;
   }
   introHud.VerificationObstacleForeground=null;
  }
  IEnumerator ReviewCoinContinue(Sprite chosenAvatar,string checkpoint){
   GameLocale.Select(0);SetSize(0);yield return null;
   controller.Page.Show("unknown",controller.Offer,1600,false);
   VerifyContinueDariya(controller.Page.Nodes["Dariya"].GetComponent<Image>(),chosenAvatar);
   controller.Page.Show("offer",controller.Offer,1600,false);
   game.GetComponent<GameplayHUD>().ShowPause();Check(!game.GetComponent<HeartOfTheRain.App.Settings.GameplaySettingsController>().IsVisible,"Settings cannot cover Continue");
   host.Service.Change(p=>{p.coins=700;return true;});controller.Request("play");Check(controller.Page.Screen=="shop","Insufficient Play On opens Shop in the same action");Check(string.IsNullOrEmpty(host.Service.Read().attempts.Last().continuation.pending),"Insufficient Play On dispatches no spend");Check(!home.PresentationVisible,"Home remains hidden after unpaid restoration");Check(JsonUtility.ToJson(game.Model.Checkpoint())==checkpoint&&host.Service.Read().lives==5,"Shop preserves board, RNG, life");Capture("Connected_Shop_Insufficient.png");
   controller.Request("store");Check(host.Service.Read().coins==700&&controller.Page.Screen=="shop","Unavailable preview store grants no coins");
   Set(flow,"gameplay",null);game.gameObject.SetActive(false);Destroy(game.gameObject);host.Service.RecoverInterrupted();flow.StartCoroutine((IEnumerator)typeof(HomeLevelFlow).GetMethod("RestoreContinueAttempt",Private).Invoke(flow,null));yield return null;
   while(!(game=UnityEngine.Object.FindFirstObjectByType<GameplayScreen>())||!game.Ready)yield return null;controller=game.GetComponent<NoMovesController>();while(!controller||controller.Page.Screen!="shop"){controller=game.GetComponent<NoMovesController>();yield return null;}
   Check(!home.PresentationVisible,"Home remains hidden after unpaid restoration");Check(JsonUtility.ToJson(game.Model.Checkpoint())==checkpoint&&host.Service.Read().coins==700&&host.Service.Read().lives==5,"Reopening Shop restores the exact zero-move board without settlement");var beforeBoard=game.Model;report.flow.Add("Unpaid Shop reconstruction / same checkpoint / no life loss");Capture("Connected_Restored_Shop.png");controller.Request("back");Check(controller.Page.Screen=="offer","Shop Back restores same offer");
   Click(controller.Page.R3.CloseButton,"The live Continue close opens its End Level confirmation");
   Check(controller.Page.Screen=="confirm","Close requires end confirmation");
   CaptureConfirmation("Connected_End_Confirmation.png");
   Click(controller.Page.Nodes["Keep attempt"].GetComponent<Button>(),"Keep Playing uses the live confirmation button");
   Check(controller.Page.Screen=="offer"&&game.Model.Moves==0&&host.Service.Read().lives==5,"Keep Playing returns to the offer and preserves lives");
   VerifyContinueDariya(controller.Page.R3.Dariya,chosenAvatar);
   SetSize(1);GameLocale.Select(4);
   yield return WaitFor(()=>Screen.width==320&&Screen.height==568&&GameLocale.Codes[GameLocale.Current]=="ru","Compact Russian viewport is active");
   yield return null;
   VerifyContinueDariya(controller.Page.R3.Dariya,chosenAvatar);
   Capture("Connected_Offer_RU_Compact.png");
   Click(controller.Page.R3.CloseButton,"The compact Russian Continue close opens End Level");
   Check(controller.Page.Nodes["Keep attempt label"].GetComponent<Text>().text=="\u041f\u0440\u043e\u0434\u043e\u043b\u0436\u0438\u0442\u044c \u0438\u0433\u0440\u0443"&&
    controller.Page.Nodes["End attempt label"].GetComponent<Text>().text=="\u0417\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u044c \u0443\u0440\u043e\u0432\u0435\u043d\u044c","The compact confirmation retains both Russian action labels");
   InspectText();
   CaptureConfirmation("Connected_End_Confirmation_RU_Compact.png");
   report.layouts+=2;
   Click(controller.Page.Nodes["Keep attempt"].GetComponent<Button>(),"Keep Playing returns from the compact Russian confirmation");
   SetSize(0);GameLocale.Select(0);yield return null;yield return null;
   var stalePlay=controller.Page.Nodes["Play on"].GetComponent<Button>();controller.Request("shop");host.Service.Grant("NoMovesReview/credit","verification",new RewardGrant{coins=1300});stalePlay.onClick.Invoke();controller.Request("play");Check(game.Model.Moves==0&&host.Service.Read().coins==2000,"Stale offer callback and Shop state cannot spend after a coin credit");controller.Request("back");controller.Request("play");while(controller.Active)yield return null;
   Check(ReferenceEquals(game.Model,beforeBoard)&&game.Model.Moves==5&&game.Model.Status=="Playing","Purchase resumes same board instance with five moves");Check(host.Service.Read().coins==1100&&host.Service.Read().lives==5,"One 900-coin debit, no life debit");controller.Request("play");Check(host.Service.Read().coins==1100,"Repeated callback cannot charge twice");report.flow.Add("Single Continue panel / offer / settings gate / insufficient direct Shop / preview store / Back / confirmed exit cancel / atomic continue");Capture("Connected_Resumed.png");
   // Recreate gameplay against the same durable-shaped journal. The profile
   // repository is intentionally memory-only; disk crashes are covered separately.
   string continued=JsonUtility.ToJson(game.Model.Checkpoint());Set(flow,"gameplay",null);game.gameObject.SetActive(false);Destroy(game.gameObject);host.Service.RecoverInterrupted();var restore=(IEnumerator)typeof(HomeLevelFlow).GetMethod("RestoreContinueAttempt",Private).Invoke(flow,null);flow.StartCoroutine(restore);yield return null;
   while(!(game=UnityEngine.Object.FindFirstObjectByType<GameplayScreen>())||!game.Ready)yield return null;controller=game.GetComponent<NoMovesController>();while(!controller||controller.Active||game.ReviewInputBlocked){controller=game.GetComponent<NoMovesController>();yield return null;}
   Check(game.GetComponent<GameplayHUD>().GetComponentsInChildren<Image>().Single(image=>image.name=="Player avatar").sprite==chosenAvatar,
    "Restored gameplay uses the current Daria portrait");
   Check(!home.PresentationVisible,"Home remains hidden after paid restoration");Check(JsonUtility.ToJson(game.Model.Checkpoint())==continued&&host.Service.Read().coins==1100&&host.Service.Read().lives==5,"Reopening restores committed unused moves and exact RNG");report.flow.Add("Live board reconstruction / pending paid checkpoint reconciliation");
   var firstReceipt=host.Service.Read().attempts.Last().continuation.receipts.Last(r=>r.outcome=="Applied");
   for(int purchase=2;purchase<=3;purchase++){
    while(game.Model.Status=="Playing"){var m=NoMovesDeviceProbe.SafeSwap(game.Model);typeof(GameplayScreen).GetMethod("PlayerSwap",Private).Invoke(game,new object[]{m[0].x,m[0].y,m[1].x,m[1].y});while(game.Busy)yield return null;}
    while(!controller.Active||(controller.Page.Screen=="notice"||controller.Page.Screen=="loading"))yield return null;
    Check(controller.Offer!=null&&controller.Offer.cost==900&&controller.Offer.moves==5,"Repeat exhaustion offers the same five moves / 900 coins");
    Check(!controller.Page.Status.Contains("Unavailable"),"Repeat panel has no stale status");
    host.Service.Grant("RepeatReview/credit/"+purchase,"verification",new RewardGrant{coins=900});int balance=host.Service.Read().coins;var sameBoard=game.Model;
    if(purchase==2){Capture("Connected_Second_Offer.png");Check(controller.Offer.id!=firstReceipt.quote,"Second purchase has a new quote");}
    controller.Request("play");while(controller.Active)yield return null;
    Check(ReferenceEquals(game.Model,sameBoard)&&game.Model.Moves==5&&host.Service.Read().coins==balance-900&&host.Service.Read().lives==5,"Repeat purchase preserves live board and charges once");
    Check(host.Service.Read().attempts.Last().continuation.count==purchase,"Repeat purchase journal survives validation");
    string unchanged=JsonUtility.ToJson(game.Model.Checkpoint());bool rejected=false;try{game.ApplyContinuation(firstReceipt);}catch(InvalidOperationException){rejected=true;}Check(rejected&&JsonUtility.ToJson(game.Model.Checkpoint())==unchanged,"Earlier receipt cannot reset a newer board or grant moves");
    controller.Request("play");Check(host.Service.Read().coins==balance-900,"Repeated UI callback cannot charge again");Capture("Connected_Purchase_"+purchase+".png");
   }
   report.flow.Add("Three purchases in one attempt / all five granted moves consumed between offers / no life debit / stale receipt rejected");
   BudgetOne();Swap();while(game.Busy)yield return null;while(!controller.Active||(controller.Page.Screen=="notice"||controller.Page.Screen=="loading"))yield return null;Check(controller.Offer!=null&&controller.Page.Screen=="offer","A further purchase remains available");Check(!ContinueJournal.Restorable(new AttemptRecord{continuation=new ContinueJournal()}),"Empty journal is not resumable");
   Click(controller.Page.R3.CloseButton,"The live Continue close reopens End Level");
   Click(controller.Page.Nodes["End attempt"].GetComponent<Button>(),"The red End Level button settles the attempt");
   while(!flow.RetryVisible)yield return null;Check(host.Service.Read().lives==4&&host.Service.Read().attempts.Last().state=="Lost","Confirmed end reaches existing Try Again with one life debit");report.flow.Add("Voluntary confirmed loss after repeated purchases / existing Try Again");Capture("Connected_Try_Again.png");
   // A natural one-move model fixture proves win priority without changing a level asset.
   var win=WinningFixture();var wb=new BoardModel(win);var won=wb.Swap(1,1,1,0);Check(won.accepted&&wb.Moves==0&&wb.Status=="Won","Final-move clear wins before out-of-moves offer");
  }
  HeldWrite HoldNextProfileWrite(){
   heldWrite=new HeldWrite();
   exitRepository.Checkpoint=heldWrite.AtCheckpoint;
   return heldWrite;
  }
  void ReleaseProfileWrite(){
   if(exitRepository!=null)exitRepository.Checkpoint=null;
   heldWrite?.Release();
   heldWrite=null;
  }
  void Click(Button button,string check){
   Check(button&&button.isActiveAndEnabled&&button.IsInteractable()&&EventSystem.current,check);
   ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
  }
  IEnumerator ReviewExitFlow(){
   report.scope="Native Unity Play Mode on the live Out of Moves and Retry screens. A one-move fixture drives the gameplay swap handler. UGUI pointer callbacks exercise the actual controls. An isolated disk profile holds each write before atomic replacement.";
   exitRepository=host.VerificationRepository as FileProfileRepository;
   Check(exitRepository!=null,"The exit test has its own file-backed profile");
   GameLocale.Select(0);
   flow.Open(1);
   var preview=home.GetComponent<PreLevelModal>();
   Check(preview.IsVisible,"The normal level preview opens");
   Click(Field<Dictionary<string,RectTransform>>(preview,"nodes")["play"].GetComponent<Button>(),"Play starts the fixture's normal level");
   yield return WaitReady();
   controller=game.GetComponent<NoMovesController>();
   Check(controller,"The started level has the connected Out of Moves controller");
   var before=exitRepository.Read();
   string attempt=Field<string>(flow,"attemptId");
   Check(before.attempts.Single(a=>a.id==attempt).state=="Started","The fixture starts one durable attempt");
   bool exhausted=false;
   game.TurnSettled+=status=>exhausted=status=="Out of moves";
   BudgetOne();
   var save=HoldNextProfileWrite();
   Swap();
   yield return WaitFor(()=>save.Writes>0,"The exhausted board and quote reach a disk transaction");
   Check(!save.MainThreadWrite,"Exhaustion saves off the Unity main thread");
   Check(exhausted&&controller.Active&&controller.Page.Visible&&controller.Page.Screen=="notice"&&game.ReviewInputBlocked,
    "The settled final move shows the notice while disk replacement is held");
   int noticeFrame=Time.frameCount;
   yield return null;
   yield return null;
   report.noticeFramesDuringCheckpoint=Time.frameCount-noticeFrame;
   Check(report.noticeFramesDuringCheckpoint>=2&&controller.Page.Visible&&controller.Page.Screen=="notice",
    "The notice stays visible over multiple rendered frames while the save waits");
   Capture("ExitReview_Notice_DuringSave.png");
   ReleaseProfileWrite();
   yield return WaitFor(()=>controller.Page.Screen=="offer"&&controller.Page.R3&&controller.Page.R3.CloseButton.IsInteractable(),
    "The committed quote makes Continue and its close button available");
   var offered=exitRepository.Read();
   var journal=offered.attempts.Single(a=>a.id==attempt).continuation;
   Check(offered.revision==before.revision+1&&offered.lives==before.lives&&offered.coins==before.coins&&
    journal.phase=="Awaiting"&&journal.checkpoint==JsonUtility.ToJson(game.Model.Checkpoint())&&
    controller.Offer!=null&&journal.quote==controller.Offer.id,
    "The board and displayed quote share one durable write with no loss or spending");

   Click(controller.Page.R3.CloseButton,"The live Continue close button opens Exit confirmation");
   Check(controller.Page.Screen=="confirm","Continue close brings up the existing Exit confirmation");
   var end=controller.Page.Nodes["End attempt"].GetComponent<Button>();
   var keep=controller.Page.Nodes["Keep attempt"].GetComponent<Button>();
   save=HoldNextProfileWrite();
   Click(end,"The live Exit Level button requests loss settlement");
   Check(controller.Page.Visible&&controller.Page.Screen=="confirm"&&!end.IsInteractable()&&!keep.IsInteractable(),
    "Exit keeps its confirmation visible and disables both controls during settlement");
   end.onClick.Invoke();
   keep.onClick.Invoke();
   yield return WaitFor(()=>save.Writes>0,"Exit reaches a durable loss write");
   Check(!save.MainThreadWrite,"Confirmed Exit saves off the Unity main thread");
   int exitFrame=Time.frameCount;
   yield return null;
   yield return null;
   report.exitFramesDuringCheckpoint=Time.frameCount-exitFrame;
   Check(report.exitFramesDuringCheckpoint>=2&&save.Writes==1&&controller.Page.Visible&&
    controller.Page.Screen=="confirm"&&!flow.RetryVisible&&!home.PresentationInteractable,
    "Exit remains visible across frames and duplicate input cannot queue another loss");
   Capture("ExitReview_Confirmation_DuringSave.png");
   ReleaseProfileWrite();
   yield return WaitFor(()=>flow.RetryVisible,"The settled loss returns to the existing Retry screen");
   Check(home.PresentationVisible&&!home.PresentationInteractable,"Retry appears above Home before either screen accepts further navigation");
   Capture("ExitReview_Retry.png");
   Click(Field<Dictionary<string,RectTransform>>(preview,"nodes")["close"].GetComponent<Button>(),"Retry close returns to Home");
   yield return WaitFor(()=>home.PresentationInteractable&&!preview.IsVisible,"Home opens with no modal waiting for input");
   var after=exitRepository.Read();
   var resolved=after.attempts.Single(a=>a.id==attempt);
   Check(after.revision==offered.revision+1&&resolved.state=="Lost"&&after.lives==before.lives-1&&
    after.livesRefillDueUnix==ExitReviewTime+LifeRules.RegenerationSeconds&&
    after.coins==before.coins&&after.completed==before.completed&&!after.attempts.Any(a=>a.state=="Started"),
    "One life and its refill timer settle once, with progress and coins preserved");
   Capture("ExitReview_Home.png");
   report.flow.Add("Last swap / visible notice during held checkpoint / one capture and quote write / live Exit button / held loss write / Retry / Home");
  }
  Button WatchAdButton()=>controller.Page.Nodes["Watch ad"].GetComponent<Button>();
  IEnumerator WaitFor(Func<bool> ready,string description){
   float until=Time.realtimeSinceStartup+10;
   while(!ready()&&Time.realtimeSinceStartup<until)yield return null;
   Check(ready(),description);
  }
  void CheckNoAdReward(string attempt,string checkpoint,int coins,int lives){
   var saved=host.Service.Read();
   Check(game.Model.Moves==0&&game.Model.Status=="Out of moves"&&game.ReviewInputBlocked&&
    JsonUtility.ToJson(game.Model.Checkpoint())==checkpoint,"An unearned ad leaves the paused board unchanged");
   Check(saved.coins==coins&&saved.lives==lives&&saved.attempts.Single(a=>a.id==attempt).continuation.receipts.Count==0,
    "An unearned ad changes neither the wallet nor the attempt ledger");
  }
  static Color SampleButtonFace(Texture2D frame,Camera camera,Button button){
   var rect=button.targetGraphic.rectTransform;
   var point=rect.TransformPoint(new Vector3(rect.rect.xMin+rect.rect.width*.15f,rect.rect.yMin+rect.rect.height*.25f));
   var pixel=camera.WorldToScreenPoint(point);
   return frame.GetPixel(Mathf.RoundToInt(pixel.x),Mathf.RoundToInt(pixel.y));
  }
  IEnumerator ReviewContinuePress(){
   var buttons=new[]{controller.Page.R3.PlayButton,WatchAdButton()};
   var actions=new[]{"Play On","Watch Ad"};
   var frames=new[]{"ContinuePress_PlayHeld.png","ContinuePress_WatchAdHeld.png"};
   var restingFaces=new Color[buttons.Length];
   Check(EventSystem.current,"Continue pointer verification uses the live EventSystem");
   Canvas.ForceUpdateCanvases();
   Capture("ContinuePress_Rest.png",(image,camera)=>{
    for(int i=0;i<buttons.Length;i++)restingFaces[i]=SampleButtonFace(image,camera,buttons[i]);
   });
   for(int i=0;i<buttons.Length;i++){
    var button=buttons[i];
    var graphic=button.targetGraphic;
    var hitRect=(RectTransform)button.transform;
    var before=new Vector3[4];
    hitRect.GetWorldCorners(before);
    Check(graphic.canvasRenderer.GetColor()==Color.white,actions[i]+" starts with its normal artwork tint");
    var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Right};
    ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);
    Check(graphic.canvasRenderer.GetColor()==Color.white,actions[i]+" ignores a secondary pointer press");
    pointer.button=PointerEventData.InputButton.Left;
    ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);
    var tint=graphic.canvasRenderer.GetColor();
    Check(Mathf.Abs(tint.r-.8f)<.01f&&Mathf.Abs(tint.g-.8f)<.01f&&Mathf.Abs(tint.b-.8f)<.01f&&tint.a==1,
     actions[i]+" applies its pressed face tint immediately");
    yield return null;
    Color pressedFace=default;
    Capture(frames[i],(image,camera)=>pressedFace=SampleButtonFace(image,camera,button));
    var normal=restingFaces[i];
    float normalPeak=Mathf.Max(normal.r,normal.g,normal.b);
    float pressedPeak=Mathf.Max(pressedFace.r,pressedFace.g,pressedFace.b);
    Check(normalPeak>.25f&&pressedPeak<normalPeak*.92f,actions[i]+" visibly darkens the rendered button face");
    var held=new Vector3[4];
    hitRect.GetWorldCorners(held);
    Check(held.SequenceEqual(before),actions[i]+" keeps its touch bounds while pressed");
    ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerExitHandler);
    ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);
    Check(graphic.canvasRenderer.GetColor()==Color.white,actions[i]+" restores its normal artwork when released");
   }
   report.flow.Add("Live Continue Play On and Watch Ad faces darken on pointer down and recover on release");
  }
  IEnumerator ReviewRewardedContinue(List<ScriptedRewardedAd> ads,string attempt,string checkpoint){
   var profile=host.Service.Read();int coins=profile.coins,lives=profile.lives;
   var exhausted=game.Model;
   Check(!ads.Any(a=>a.Loaded!=null),"Opening Out of Moves does not load an ad");
   Check(WatchAdButton().IsInteractable()&&controller.Page.R3.PlayButton.IsInteractable(),"The offer presents both the ad and coin options");
   int language=GameLocale.Current;
   GameLocale.Select(4);yield return null;yield return null;
   Capture("Rewarded_Offer_RU.png");
   var videoIcon=WatchAdButton().transform.Find("Video icon").GetComponent<Image>();
   var videoMesh=videoIcon.canvasRenderer.GetMesh();
   Check(videoMesh&&videoMesh.vertexCount>4,"The filled clapperboard renders on the live ad button");
   GameLocale.Select(language);yield return null;yield return null;
   yield return ReviewContinuePress();
   Check(!ads.Any(a=>a.Loaded!=null),"Pressing and releasing without a click does not request an ad");
   CheckNoAdReward(attempt,checkpoint,coins,lives);

   WatchAdButton().onClick.Invoke();
   yield return WaitFor(()=>ads.Any(a=>a.Loaded!=null),"The Watch Ad button starts provider loading");
   var loadFailure=ads.Last(a=>a.Loaded!=null);
   Check(!WatchAdButton().IsInteractable()&&!controller.Page.R3.PlayButton.IsInteractable(),"Ad loading locks competing actions");
   foreach(var button in new[]{controller.Page.R3.PlayButton,WatchAdButton()}){
    var graphic=button.targetGraphic;
    var disabled=graphic.canvasRenderer.GetColor();
    var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
    ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);
    Check(graphic.canvasRenderer.GetColor()==disabled,"Disabled Continue action keeps its tint during pointer down");
    ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);
   }
   loadFailure.Loaded(false,"fixture_no_fill");
   yield return WaitFor(()=>loadFailure.Disposed&&WatchAdButton().IsInteractable(),"No fill returns to both continue choices");
   CheckNoAdReward(attempt,checkpoint,coins,lives);

   WatchAdButton().onClick.Invoke();
   yield return WaitFor(()=>ads.Any(a=>a!=loadFailure&&a.Loaded!=null),"The offer remains usable after no fill");
   var skipped=ads.Last(a=>a!=loadFailure&&a.Loaded!=null);
   skipped.Loaded(true,null);
   yield return WaitFor(()=>skipped.Signal!=null,"A loaded ad reaches provider presentation");
   skipped.Signal(RewardedSignal85.Shown);
   skipped.Signal(RewardedSignal85.Closed);
   yield return WaitFor(()=>skipped.Disposed&&WatchAdButton().IsInteractable(),"Closing a skipped ad returns to the offer");
   skipped.Signal(RewardedSignal85.CompletedInfoOnly);
   yield return null;
   CheckNoAdReward(attempt,checkpoint,coins,lives);

   WatchAdButton().onClick.Invoke();
   yield return WaitFor(()=>ads.Any(a=>a!=loadFailure&&a!=skipped&&a.Loaded!=null),"The offer remains usable after a skipped ad");
   var completed=ads.Last(a=>a!=loadFailure&&a!=skipped&&a.Loaded!=null);
   completed.Loaded(true,null);
   yield return WaitFor(()=>completed.Signal!=null,"The successful ad reaches provider presentation");
   completed.Signal(RewardedSignal85.Shown);
   CheckNoAdReward(attempt,checkpoint,coins,lives);
   completed.Signal(RewardedSignal85.CompletedInfoOnly);
   completed.Signal(RewardedSignal85.CompletedInfoOnly);
   completed.Signal(RewardedSignal85.Closed);
   yield return WaitFor(()=>completed.Disposed&&!controller.Active&&!game.ReviewInputBlocked,"Completing the ad dismisses Continue and resumes gameplay");
   completed.Signal(RewardedSignal85.CompletedInfoOnly);
   yield return null;
   var saved=host.Service.Read();var journal=saved.attempts.Single(a=>a.id==attempt).continuation;
   Check(ReferenceEquals(game.Model,exhausted)&&game.Model.Moves==5&&game.Model.Status=="Playing"&&!game.Paused,
    "A completed ad adds five moves to the same board");
   Check(saved.coins==coins&&saved.lives==lives&&journal.count==1&&journal.receipts.Count==1,
    "The completed and repeated callbacks commit exactly one transaction without spending coins or a life");
   var receipt=journal.receipts.Single();
   Check(receipt.rewarded&&receipt.cost==0&&receipt.movesAfter==5&&receipt.beforeHash==ProfileJson.Hash(checkpoint)&&
    receipt.afterCheckpoint==JsonUtility.ToJson(game.Model.Checkpoint()),"The durable ad receipt binds both board checkpoints");
   Capture("Rewarded_Resumed.png");

   Set(flow,"gameplay",null);game.gameObject.SetActive(false);Destroy(game.gameObject);
   host.Service.RecoverInterrupted();
   var restore=(IEnumerator)typeof(HomeLevelFlow).GetMethod("RestoreContinueAttempt",Private).Invoke(flow,null);
   flow.StartCoroutine(restore);yield return null;
   yield return WaitReady();
   saved=host.Service.Read();
   Check(JsonUtility.ToJson(game.Model.Checkpoint())==receipt.afterCheckpoint&&game.Model.Moves==5&&
    saved.coins==coins&&saved.lives==lives&&saved.attempts.Single(a=>a.id==attempt).continuation.receipts.Count==1,
    "Reloading an unused ad continuation restores the exact checkpoint and original wallet");
   report.flow.Add("Normal move exhaustion, ad no-fill, skipped ad, late and duplicate callbacks, exact five-move grant, and restoration");
  }
  void InspectText(GameObject content=null){var texts=content?content.GetComponentsInChildren<Text>():controller.Page.GetComponentsInChildren<Text>();foreach(var t in texts){
    if(!t.isActiveAndEnabled||string.IsNullOrWhiteSpace(t.text))continue;var r=t.rectTransform.rect;var g=new TextGenerator();var settings=t.GetGenerationSettings(r.size);settings.resizeTextForBestFit=false;settings.fontSize=t.resizeTextForBestFit?t.resizeTextMinSize:t.fontSize;settings.verticalOverflow=VerticalWrapMode.Overflow;
    float height=g.GetPreferredHeight(t.text,settings)/t.pixelsPerUnit;Check(height<=r.height+2,"Text fits at minimum size: "+t.name+" / "+GameLocale.Codes[GameLocale.Current]+" "+Screen.width+"x"+Screen.height+" needs "+height+" has "+r.height);
    t.font.RequestCharactersInTexture(t.text,settings.fontSize,t.fontStyle);foreach(char c in t.text)if(!char.IsWhiteSpace(c)){CharacterInfo info;Check(t.font.GetCharacterInfo(c,out info,settings.fontSize,t.fontStyle),"Missing glyph "+((int)c)+" in "+t.name);}
   }}
  static LevelData WinningFixture(){var cells=new List<Cell>();var gems=new List<GemCell>();var spawn=new List<Cell>();int[,] colors={{0,1,0},{0,0,2},{2,1,2}};for(int y=0;y<3;y++)for(int x=0;x<3;x++){cells.Add(new Cell(x,y));if(y==2)spawn.Add(new Cell(x,y));if(x==0&&y==1)continue;gems.Add(new GemCell{x=x,y=y,color=colors[y,x]});}return new LevelData{id="no-moves-final-win",globalLevel=1,columns=3,rows=3,movesProposal=1,tileSeed=1,activeCells=cells.ToArray(),spawnPoints=spawn.ToArray(),initialTiles=gems.ToArray(),obstacles=new[]{new ObstacleCell{x=0,y=1,family="crate",hp=1}},goals=new[]{new Goal{family="crate",count=1}},activeColors=new[]{0,1,2,3,4,5}};}
  void Capture(string name,Action<Texture2D,Camera> inspect=null){
   var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.InstanceID).Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var node=new GameObject("No Moves native UGUI camera");node.transform.position=new Vector3(-10000,0,-10);var camera=node.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.Depth;var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;Texture2D image=null;
   try{var board=game?Field<Camera>(game,"view"):null;if(board){var old=board.targetTexture;board.targetTexture=target;board.Render();board.targetTexture=old;}else{camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;}
    camera.targetTexture=target;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;}Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();inspect?.Invoke(image,camera);File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());report.frames.Add(name);
   }finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);if(image)Destroy(image);Destroy(node);Canvas.ForceUpdateCanvases();}
  }
  void OnDestroy()=>ReleaseProfileWrite();
  void Finish(Exception e){if(report.status!="RUNNING")return;ReleaseProfileWrite();report.status=e==null?"PASS_NO_MOVES_NATIVE_PLAY":"FAIL_NO_MOVES_NATIVE_PLAY";report.error=e==null?"":e.ToString();Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(Output,"NativePlay.json"),JsonUtility.ToJson(report,true));GameLocale.Select(oldLocale);Finished?.Invoke(e==null?0:1);}
 }
}
#endif
