using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Home;
using System;using System.Collections.Generic;using TMPro;using UnityEngine;using UnityEngine.UI;using UnityEngine.EventSystems;using HeartOfTheRain.M46;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
namespace HeartOfTheRain.M47 {
 public sealed partial class GameplayHUD:MonoBehaviour {
  public GameplayUIAssets assets;public GameplayFeedback feedback;
  public Sprite PlayerAvatar {get;set;}
  Sprite guardianGoal442;public Sprite GuardianSealGoalIcon442{get=>guardianGoal442;set{if(guardianGoal442==value)return;guardianGoal442=value;goalFamilies=new string[0];}}
  Sprite emeraldGoalIcon;public Sprite EmeraldGoalIcon{get=>emeraldGoalIcon;set{if(emeraldGoalIcon==value)return;emeraldGoalIcon=value;goalFamilies=new string[0];}}
  // Retrying can replace a generated floor sprite without changing the goal families.
  Sprite coveredFloorGoalIcon;public Sprite CoveredFloorGoalIcon{get=>coveredFloorGoalIcon;set{if(coveredFloorGoalIcon==value)return;coveredFloorGoalIcon=value;goalFamilies=new string[0];}}
  Sprite violetGoalIcon;public Sprite VioletGoalIcon {get=>violetGoalIcon;set {if(violetGoalIcon==value)return;violetGoalIcon=value;goalFamilies=new string[0];}}
  Sprite millCartGoalIcon;public Sprite MillCartGoalIcon {get=>millCartGoalIcon;set {if(millCartGoalIcon==value)return;millCartGoalIcon=value;goalFamilies=new string[0];}}
  bool referenceObstacleIcons;public bool ReferenceObstacleIcons {get=>referenceObstacleIcons;set {if(referenceObstacleIcons==value)return;referenceObstacleIcons=value;goalFamilies=new string[0];}}
  public bool TurtleIcons51;
  string CurrentGoalSprite(string family)=>TurtleIcons51&&family=="millcart"?"turtle_1":ReferenceObstacleIcons&&family=="millcart"?"armadillo_1":ReferenceObstacleIcons&&family=="ironseal"?"knight_1":GoalSprite(family);
  public Action<int> BoosterPressed;public Action<bool> PauseChanged;public Action RetryPressed,ContinuePressed;
  public Action SettingsRequested,CloseExternalSettings;public Func<bool> ExternalSettingsVisible,ExternalResultVisible;public Func<bool,int,bool> ResultRequested;
  VictoryCelebrationPlayer standaloneVictory;Action lossRetry;string lossTitle;
  public bool LossPending=>lossRetry!=null;public string LossTitle=>lossTitle;
  public string ObstacleIntroductionFamily{get;private set;}
  public bool ObstacleIntroductionVisible=>modal!=null&&!string.IsNullOrEmpty(ObstacleIntroductionFamily);
  HeartOfTheRain.App.PreLevel.ObstacleIntroductionClock introductionClock;Action introductionFinished;bool applicationPaused,applicationFocused=true;
  public double ObstacleIntroductionFullyVisibleSeconds=>introductionClock?.FullyVisibleSeconds??0;
  public double LastObstacleIntroductionVisibleSeconds{get;private set;}
  public string LastObstacleIntroductionFamily{get;private set;}
#if UNITY_EDITOR
  // Explicit simulated foreground for offscreen UI fixtures only; absent on devices.
  [NonSerialized]public bool? VerificationObstacleForeground;
#endif
  bool IntroductionForeground{
   get{
#if UNITY_EDITOR
    if(VerificationObstacleForeground.HasValue)return VerificationObstacleForeground.Value;
#endif
    return applicationFocused&&!applicationPaused;
   }
  }

 public bool IsBlocking=>(standaloneVictory&&standaloneVictory.IsVisible)||modal!=null||(ExternalSettingsVisible!=null&&ExternalSettingsVisible())||(ExternalResultVisible!=null&&ExternalResultVisible());public float Height{get;private set;}=1280;
  Canvas canvas;CanvasScaler scaler;RectTransform safe,modal,header;Text moves,helper;Image movesPanel;Material brightHeaderMaterial;readonly List<GameObject> goalObjects=new List<GameObject>();
  Material boosterBadgeMaterial,boosterMaterial,selectedBoosterMaterial;
  public bool SafeDesign416;SafeLockHUD416 safeLocks416;public SafeLockHUD416 SafeLocks416=>safeLocks416;
  RectTransform safeCounterBadge;Text safeCounter;Image safeCounterImage;int safeCounterValue=-1,safeCounterColor=-1;
  readonly Image[] boosterFrames=new Image[4];readonly Text[] counts=new Text[4];readonly Button[] boosterButtons=new Button[4];
  readonly string[] boosterIds={"boosterHammer","boosterAxe","boosterRam","boosterAtlas"};readonly string[] boosterNames={"Hammer","Axe","Ram","Atlas"};
  int selected=-1;float modalOpened;Rect previousSafe;bool first=true;RectTransform bar;Button settings;
  internal const float SettingsIconRatio=.54f;
  internal Button SettingsButton=>settings;
  string[] goalFamilies=new string[0];int[] previousGoalCounts=new int[0];readonly int[] previousStock={-1,-1,-1,-1};int previousMoves=-1,previousLocale=-1;string previousHint;int previousSelection=-2;
  readonly Dictionary<string,RectTransform> goalRects=new Dictionary<string,RectTransform>();
  readonly List<float> goalPulse=new List<float>();
  readonly List<Image> collectionImages=new List<Image>();int collectionCount;
  public void BeginCollections(){collectionCount=0;}
  RectTransform secondVaultBadge;
  Text secondVaultText;
  Image secondVaultImage;
  public void SetSecondVaultCounter(Piece piece,Vector2 screen){
   if(piece==null){if(secondVaultBadge)secondVaultBadge.gameObject.SetActive(false);return;}
   if(!safeCounterBadge)return;
   if(!secondVaultBadge){
    secondVaultBadge=Instantiate(safeCounterBadge,safe);
    secondVaultBadge.name="Second vault counter";
    secondVaultText=secondVaultBadge.GetComponentInChildren<Text>(true);
    secondVaultImage=secondVaultBadge.GetComponent<Image>();
   }
   secondVaultBadge.gameObject.SetActive(true);
   RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,screen,null,out var point);
   secondVaultBadge.anchoredPosition=point;
   secondVaultText.text=piece.hp.ToString();
   secondVaultImage.color=piece.color==2?new Color32(255,174,167,255):piece.color==5?new Color32(113,201,255,255):
    piece.color==4?new Color32(255,230,117,255):new Color32(168,246,184,255);
  }
  public void SetSafeCounter(Piece piece,Vector2 screen){
   if(SafeDesign416&&safe){if(safeCounterBadge)safeCounterBadge.gameObject.SetActive(false);if(safeLocks416==null)safeLocks416=new SafeLockHUD416(safe,assets);safeLocks416.Show(piece,screen,IsBlocking);return;}if(safeLocks416!=null)safeLocks416.Show(null,screen,true);
   if(piece==null){if(safeCounterBadge&&safeCounterBadge.gameObject.activeSelf)safeCounterBadge.gameObject.SetActive(false);return;}
   if(!safe)return;
   if(!safeCounter){
    var node=GO("Safe color counter",safe);safeCounterBadge=(RectTransform)node.transform;
    safeCounterBadge.anchorMin=safeCounterBadge.anchorMax=new Vector2(0,1);
    safeCounterBadge.pivot=new Vector2(.5f,.5f);safeCounterBadge.sizeDelta=new Vector2(82,62);
    safeCounterBadge.SetAsLastSibling();safeCounterImage=node.AddComponent<Image>();
    safeCounterImage.sprite=assets.Get("Badge_Count");safeCounterImage.preserveAspect=true;safeCounterImage.raycastTarget=false;
    var number=GO("Safe remaining",node.transform);var bounds=(RectTransform)number.transform;
    bounds.anchorMin=Vector2.zero;bounds.anchorMax=Vector2.one;bounds.offsetMin=Vector2.zero;bounds.offsetMax=Vector2.zero;
    safeCounter=number.AddComponent<Text>();
    safeCounter.font=assets.bold;safeCounter.fontSize=32;safeCounter.fontStyle=FontStyle.Bold;
    safeCounter.alignment=TextAnchor.MiddleCenter;safeCounter.raycastTarget=false;
    safeCounter.horizontalOverflow=HorizontalWrapMode.Overflow;
    var outline=number.AddComponent<Outline>();outline.effectColor=new Color32(6,31,60,240);
    outline.effectDistance=new Vector2(1.5f,-1.5f);
   }
   Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,screen,null,out local);
   safeCounterBadge.anchoredPosition=local;
   if(!safeCounterBadge.gameObject.activeSelf)safeCounterBadge.gameObject.SetActive(true);
   if(safeCounterValue==piece.hp&&safeCounterColor==piece.color)return;
   safeCounterValue=piece.hp;safeCounterColor=piece.color;safeCounter.text=piece.hp.ToString();
   bool smallBlue=piece.family=="referencevault"&&piece.color==5||piece.safeWidth==4&&piece.color==4;
   safeCounter.color=smallBlue?new Color32(227,247,255,255):
    piece.color==2?new Color32(255,225,221,255):
    piece.color==4||piece.color==5?new Color32(255,243,166,255):new Color32(222,255,226,255);
   safeCounterImage.color=smallBlue?new Color32(113,201,255,255):
    piece.color==2?new Color32(255,174,167,255):
    piece.color==4||piece.color==5?new Color32(255,230,117,255):new Color32(168,246,184,255);
  }
  public void DrawCollection(Sprite sprite,Vector2 screen,Vector2 pixelSize,float angle,Color color,Material material=null){
   if(collectionCount>=collectionImages.Count){var go=GO("Goal collection",safe);var im=go.AddComponent<Image>();im.raycastTarget=false;collectionImages.Add(im);}
   var image=collectionImages[collectionCount++];image.enabled=!IsBlocking;image.sprite=sprite;image.color=color;image.material=material;
   var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);
   Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,screen,null,out local);rect.localPosition=new Vector3(local.x,local.y,0);rect.sizeDelta=pixelSize/canvas.scaleFactor;rect.localRotation=Quaternion.Euler(0,0,angle);rect.SetAsLastSibling();
  }
  public void EndCollections(){for(int i=collectionCount;i<collectionImages.Count;i++){collectionImages[i].enabled=false;collectionImages[i].sprite=null;}}
  readonly Color ink=new Color(32f/255f,48f/255f,68f/255f),cream=new Color(1,.96f,.84f);List<Text> goalCounters=new List<Text>();
  GameObject GO(string n,Transform parent){var o=new GameObject(n,typeof(RectTransform));o.transform.SetParent(parent,false);return o;}
  RectTransform Place(GameObject o,float x,float y,float w,float h){var t=(RectTransform)o.transform;t.anchorMin=t.anchorMax=new Vector2(0,1);t.pivot=new Vector2(0,1);t.anchoredPosition=new Vector2(x,-y);t.sizeDelta=new Vector2(w,h);return t;}
  Image Picture(Transform p,string id,float x,float y,float w,float h,bool slice=false){if(id=="Button_Settings")slice=false;var o=GO(id??"Hit area",p);Place(o,x,y,w,h);var v=o.AddComponent<Image>();if(id!=null)v.sprite=assets.Get(id);v.type=slice?Image.Type.Sliced:Image.Type.Simple;v.preserveAspect=!slice;v.raycastTarget=false;return v;}
  Text Label(Transform p,string text,float x,float y,float w,float h,int size,Color color,bool bold=true){var o=GO("Text",p);Place(o,x,y,w,h);var t=o.AddComponent<Text>();t.text=GameLocale.T(text);t.font=bold?assets.bold:assets.regular;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=Math.Max(10,size/2);t.resizeTextMaxSize=size;return t;}
  void SetHudText(Text label,string role,string value,bool bold=true){
   label.text=value;
   Font fallback=bold?assets.bold:assets.regular;
   var roles=assets.fontRoles;Font candidate=roles?roles.GameplayHud(role):null;
   if(candidate){foreach(char c in value)if(!char.IsControl(c)&&!candidate.HasCharacter(c)){candidate=null;break;}}
   label.font=candidate?candidate:fallback;
  }
  Text HudLabel(Transform p,string role,string text,float x,float y,float w,float h,int size,Color color,bool bold=true){
   var label=Label(p,text,x,y,w,h,size,color,bold);label.name="HUD "+role;
   SetHudText(label,role,label.text,bold);if(role=="section")HeartOfTheRain.Branding.Fonts.OutlinedUiText.Apply(label);return label;
  }
  Text HudCounter(Transform parent,string role,string text,Rect bounds,int size,float outlineWidth){
   var label=HudLabel(parent,role,text,bounds.x,bounds.y,bounds.width,bounds.height,size,Color.white);
   GoalIconLayout106.ApplyCounterOutline(label,outlineWidth);
   return label;
  }
  void SetDialogText(Text label,string role,string value,bool bold=true){
   label.text=value;
   Font fallback=bold?assets.bold:assets.regular;
   var roles=assets.fontRoles;Font candidate=roles?roles.GameplayDialog(role):null;
   if(candidate){foreach(char c in value)if(!char.IsControl(c)&&!candidate.HasCharacter(c)){candidate=null;break;}}
   label.font=candidate?candidate:fallback;
  }
  Text DialogLabel(Transform p,string role,string text,float x,float y,float w,float h,int size,Color color,bool bold=true){
   var label=Label(p,text,x,y,w,h,size,color,bold);label.name="Dialog "+role;
   SetDialogText(label,role,label.text,bold);if(role=="title"||role=="action"||role=="toggle")HeartOfTheRain.Branding.Fonts.OutlinedUiText.Apply(label);return label;
  }
  Button Click(Transform p,string id,string title,float x,float y,float w,float h,Action action,bool slice=true){var im=Picture(p,id,x,y,w,h,slice);im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;var colors=b.colors;colors.pressedColor=new Color(.86f,.83f,.78f);colors.highlightedColor=Color.white;colors.disabledColor=new Color(.65f,.70f,.72f);b.colors=colors;b.onClick.AddListener(()=>{feedback.Play("ui_tap",.65f);action?.Invoke();});if(title!=null)DialogLabel(im.transform,"action",title,5,0,w-10,h-8,26,cream);return b;}
  Material FooterMaterial(float mode){if(assets.footerControlsShader==null)return null;var material=new Material(assets.footerControlsShader);material.SetFloat("_Mode",mode);return material;}
  void OnDestroy(){safeLocks416?.Dispose();DisposeIntroductionSprites();if(brightHeaderMaterial!=null)Destroy(brightHeaderMaterial);if(boosterBadgeMaterial!=null)Destroy(boosterBadgeMaterial);if(boosterMaterial!=null)Destroy(boosterMaterial);if(selectedBoosterMaterial!=null)Destroy(selectedBoosterMaterial);}
  public void Build(){
   if(FindFirstObjectByType<EventSystem>()==null){var es=new GameObject("Gameplay input",typeof(EventSystem));es.transform.SetParent(transform,false);
#if ENABLE_INPUT_SYSTEM
    es.AddComponent<InputSystemUIInputModule>();
#else
    es.AddComponent<StandaloneInputModule>();
#endif
   }
   var c=GO("Gameplay Canvas",transform);canvas=c.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;scaler=c.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;c.AddComponent<GraphicRaycaster>();
   safe=Place(GO("Safe area",c.transform),0,0,720,1280);Fit();
   header=Place(GO("Header container",safe),30,38,660,192);
   var chrome=Picture(header,"Panel_Header",0,0,660,192);
   if(assets.headerChromeShader!=null){brightHeaderMaterial=new Material(assets.headerChromeShader);chrome.material=brightHeaderMaterial;}
   movesPanel=Picture(header,"Panel_Moves",12,44,112,120,true);Picture(header,"Label_Tab",20,28,96,34,true);HudLabel(header,"section","Moves",22,27,92,34,22,Color.white);moves=HudCounter(header,"moves","26",new Rect(18,67,100,84),58,1.35f);
   Picture(header,"Panel_Goals",136,44,324,122,true);Picture(header,"Label_Tab",234,28,128,34,true);HudLabel(header,"section","Targets",236,27,124,34,22,Color.white);
   const float avatarSize=180;
   var avatar=Picture(header,"Avatar_Mask",472,6,avatarSize,avatarSize);
   avatar.gameObject.AddComponent<Mask>().showMaskGraphic=false;
   var portrait=PlayerAvatar?PlayerAvatar:assets.Get("Avatar_Ivan");
   if(portrait){
    float cover=avatarSize/Mathf.Min(portrait.rect.width,portrait.rect.height);
    float w=portrait.rect.width*cover,h=portrait.rect.height*cover;
    var image=Picture(avatar.transform,null,(avatarSize-w)*.5f,(avatarSize-h)*.5f,w,h);
    image.name="Player avatar";image.sprite=portrait;
   }
   Picture(header,"Avatar_Frame",472,6,avatarSize,avatarSize);
   helper=HudLabel(safe,"helper","",34,6,652,28,19,Color.white,false);
   bar=Place(GO("Gameplay controls",safe),0,Height-166,720,166);
   boosterBadgeMaterial=FooterMaterial(4);
   boosterMaterial=FooterMaterial(5);
   selectedBoosterMaterial=FooterMaterial(6);
   for(int i=0;i<4;i++){
    int k=i;float x=26+i*140;
    var b=Click(bar,null,null,x,4,126,126,()=>BoosterPressed?.Invoke(k));b.name=boosterNames[i]+" booster";
    b.GetComponent<Image>().color=Color.clear;
    // The transparent margin of the approved sprite lies outside the original touch area.
    var frame=Picture(b.transform,"Booster_JadeBrass",-9.5f,-9.5f,145,145);
    frame.material=boosterMaterial;
    b.targetGraphic=frame;boosterButtons[i]=b;boosterFrames[i]=frame;
    float ix,iy,isz;RewardIconLayout.ToolBounds(i,15,13,96,out ix,out iy,out isz);
    Picture(b.transform,boosterIds[i],ix,iy,isz,isz);
    var badge=Picture(b.transform,"Badge_Count",86,87,43,43);
    badge.name="Booster quantity badge";badge.material=boosterBadgeMaterial;
    counts[i]=HudLabel(b.transform,"booster-count","3",86,86,43,43,30,new Color32(255,253,241,255));
   }
   const float settingsSize=98f,settingsIconSize=settingsSize*SettingsIconRatio;
   const float settingsIconInset=(settingsSize-settingsIconSize)*.5f;
   settings=Click(bar,"Settings_Disc",null,590,17,settingsSize,settingsSize,ShowPause,slice:false);
   settings.name="Settings";
   Picture(settings.transform,"Icon_Settings",settingsIconInset,settingsIconInset,settingsIconSize,settingsIconSize);
   var settingsLabel=settings.gameObject.AddComponent<HomeControlLabel>();
   settingsLabel.action="settings";settingsLabel.label=GameLocale.T("Settings");
  }
  public void Fit(){if(canvas==null)return;var s=Screen.safeArea;float scale=s.width/720f;scaler.scaleFactor=scale;Height=s.height/scale;safe.anchoredPosition=new Vector2(s.x/scale,-(Screen.height-s.yMax)/scale);safe.sizeDelta=new Vector2(720,Height);if(bar!=null)bar.anchoredPosition=new Vector2(0,-(Height-166));if(selectionShade && selectionShade.isActiveAndEnabled)PageBackdrop90.Fill(selectionShade,canvas);if(modal!=null){modal.sizeDelta=new Vector2(720,Height);var shade=modal.Find("Full display modal shade");if(shade)PageBackdrop90.Fill(shade.GetComponent<Image>(),canvas);var panel=modal.Find("Dialog") as RectTransform;if(panel!=null&&panel.anchorMin==Vector2.up)panel.anchoredPosition=new Vector2(80,-(Height-584)/2);}}
  void Update(){if(Screen.safeArea!=previousSafe||first){previousSafe=Screen.safeArea;first=false;Fit();}
   for(int i=0;i<goalCounters.Count;i++){float t=Time.unscaledTime-goalPulse[i];goalCounters[i].rectTransform.localScale=Vector3.one*(1+(t>=0&&t<.24f?(GoalIconLayout106.CounterPeakScale-1)*Mathf.Sin(t/.24f*Mathf.PI):0));}
   if(modal!=null){
    if(introductionClock!=null)introductionClock.Sample(Time.realtimeSinceStartupAsDouble,IntroductionForeground&&canvas.isActiveAndEnabled&&modal.gameObject.activeInHierarchy);
    var panel=modal.Find("Dialog") as RectTransform;
    if(panel!=null){
     if(introductionClock!=null&&introductionVisual){
      float remaining=1f-Mathf.Clamp01((float)(introductionClock.FullyVisibleSeconds/introductionClock.MinimumVisibleSeconds));
      UpdateIntroductionVisual(panel,introductionClock.RevealProgress,remaining);
     }else{
      float t=Mathf.Clamp01((Time.unscaledTime-modalOpened)/.18f);
      panel.localScale=Vector3.one*(.96f+.04f*(1-Mathf.Pow(1-t,3)));
     }
    }
    if(introductionClock!=null&&introductionClock.Finished){var complete=introductionFinished;LastObstacleIntroductionVisibleSeconds=introductionClock.FullyVisibleSeconds;LastObstacleIntroductionFamily=ObstacleIntroductionFamily;Close(false);complete?.Invoke();}
   }
  }
  public void UpdateState(int number,int moveCount,Goal[] goals,BoosterInventory stock,int selection,bool busy,string hint){
   if(previousMoves!=moveCount){SetHudText(moves,"moves",moveCount.ToString());GoalIconLayout106.FitCount(moves);previousMoves=moveCount;}if(previousHint!=hint||previousLocale!=GameLocale.Revision){SetHudText(helper,"helper",GameLocale.T(hint??""),false);previousHint=hint;previousLocale=GameLocale.Revision;}selected=selection;
   bool changed=goalFamilies.Length!=goals.Length;for(int i=0;!changed&&i<goals.Length;i++)changed=goalFamilies[i]!=goals[i].family;
   if(changed){foreach(var go in goalObjects){go.SetActive(false);Destroy(go);}goalObjects.Clear();goalCounters.Clear();goalPulse.Clear();goalRects.Clear();goalFamilies=new string[goals.Length];previousGoalCounts=new int[goals.Length];
    float span=Math.Min(296,goals.Length*104),w=span/Math.Max(1,goals.Length);
    var artwork=GoalIconLayout106.Artwork(w);
    for(int i=0;i<goals.Length;i++){
     string family=goals[i].family;
     goalFamilies[i]=family;previousGoalCounts[i]=-1;
     var root=GO("Goal "+family,header);
     Place(root,298-span/2+i*w,GoalIconLayout106.GoalTop,w,GoalIconLayout106.GoalHeight);
     goalObjects.Add(root);

     var slot=GO("Objective artwork slot",root.transform);
     goalRects[family]=Place(slot,artwork.x,artwork.y,artwork.width,artwork.height);
     string id=CurrentGoalSprite(family);
     var icon=Picture(slot.transform,id,0,0,artwork.width,artwork.height);
     var catalogSprite=icon.sprite;
     if(family=="floor"&&CoveredFloorGoalIcon)icon.sprite=CoveredFloorGoalIcon;
     if(family=="violet"&&VioletGoalIcon)icon.sprite=VioletGoalIcon;
     if(family=="millcart"&&MillCartGoalIcon)icon.sprite=MillCartGoalIcon;
     if(family=="emerald"&&EmeraldGoalIcon)icon.sprite=EmeraldGoalIcon;
     string artworkId=icon.sprite==catalogSprite?id:null;
     if(family=="laser"&&GuardianSealGoalIcon442){icon.sprite=GuardianSealGoalIcon442;artworkId="guardian_3";}
     var visibleArtwork=GoalIconLayout106.Fit(icon,artworkId,artwork.width);

     var countBounds=GoalIconLayout106.Counter(w,artwork,visibleArtwork);
     int fontSize=GoalIconLayout106.CounterFontSize(artwork.width);
     var counter=HudCounter(root.transform,"goal-count","",countBounds,fontSize,GoalIconLayout106.CounterOutline);
     GoalIconLayout106.PlaceCounter(counter,countBounds);
     goalCounters.Add(counter);goalPulse.Add(-10);
    }}

   for(int i=0;i<goals.Length;i++){
    int count=goals[i].count;if(previousGoalCounts[i]==count)continue;
    if(previousGoalCounts[i]>=0){goalPulse[i]=Time.unscaledTime;if(count==0)feedback.Play("goal_complete",.65f,"success");}
    previousGoalCounts[i]=count;var counter=goalCounters[i];
    SetHudText(counter,"goal-count",count==0?"✓":count.ToString());
    counter.color=count==0?new Color32(211,248,220,255):Color.white;
    GoalIconLayout106.FitCount(counter);
   }
   for(int i=0;i<4;i++){
    int n=stock.Count((BoosterKind)i);
    if(previousStock[i]!=n){
     SetHudText(counts[i],"booster-count",n<=0?"+":n.ToString());
     counts[i].resizeTextMaxSize=n>=10?24:30;
     previousStock[i]=n;
    }
    if(previousSelection!=selection)boosterFrames[i].material=selection==i?selectedBoosterMaterial:boosterMaterial;
    boosterButtons[i].interactable=!busy;
   }
   previousSelection=selection;
  }
  public static string GoalSprite(string family){switch(family){case "sculpture":return "sculpture_1";case "volt":case "launcher":case "lockergem":return family;case "pumpkin":return "pumpkin_2";case "sword":return "sword_1";case "camera":return "camera_4";case "syrupbottle":return "syrupbottle_3";case "coin":return "coin_1";case "crystal":return "crystalIcon";case "emerald":return "emeraldIcon";case "pod":case "ghost":return "waterSpirit";case "rainlight":return "rainlight";case "crate":return "crate_1";case "egg":return "egg_1";case "cistern":return "cistern_2";case "millcart":return "millcart_1";case "ironseal":return "ironseal_1";case "moss":return "moss_1";case "violet":return "violet_1";case "floor":return "Focus_Cell";case "stone":return "stone_1";case "pail":return "pail_Full";case "case":return "case_1";case "laser":return "laser_3";default:return "gate_1";}}
  public bool TryGoalScreenPoint(string family,out Vector2 point){
   RectTransform rect;point=Vector2.zero;if(!goalRects.TryGetValue(family,out rect))return false;point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));return true;
  }
  void OpenModal(Color shade){Close(false);modalOpened=Time.unscaledTime;modal=Place(GO("Modal",safe),0,0,720,Height);var shield=modal.gameObject.AddComponent<Image>();shield.color=Color.clear;shield.raycastTarget=true;var dim=GO("Full display modal shade",modal).AddComponent<Image>();dim.color=shade;PageBackdrop90.Fill(dim,canvas);}
  RectTransform Dialog(string title,string body){OpenModal(new Color(.015f,.07f,.10f,.78f));var panel=Picture(modal,"Panel_Modal",80,(Height-584)/2,560,584,true);panel.name="Dialog";DialogLabel(panel.transform,"title",title,34,30,492,75,32,ink);DialogLabel(panel.transform,"body",body,48,125,464,88,22,ink,false);return panel.rectTransform;}
  public void ShowPause(){var owner=GetComponent<GameplayScreen>();if(owner&&owner.SettingsBlocked!=null&&owner.SettingsBlocked())return;if(ExternalResultVisible!=null&&ExternalResultVisible())return;if(SettingsRequested!=null){SettingsRequested();return;}PauseChanged?.Invoke(true);feedback.Play("ui_open",.7f);var p=Dialog("Take a breath","Your board will be right here.");
   var sound=Click(p,feedback.soundEnabled?"Button_Teal":"Button_Disabled",null,50,230,220,92,null);Picture(sound.transform,"Icon_Sound",18,21,44,44);var soundText=DialogLabel(sound.transform,"toggle",feedback.soundEnabled?"Sound\nOn":"Sound\nOff",66,0,140,80,20,cream);sound.onClick.AddListener(()=>{feedback.soundEnabled=!feedback.soundEnabled;SetDialogText(soundText,"toggle",GameLocale.T(feedback.soundEnabled?"Sound\nOn":"Sound\nOff"));sound.GetComponent<Image>().sprite=assets.Get(feedback.soundEnabled?"Button_Teal":"Button_Disabled");});
   var touch=Click(p,feedback.hapticsEnabled?"Button_Teal":"Button_Disabled",null,290,230,220,92,null);Picture(touch.transform,"Icon_Haptic",18,21,44,44);var touchText=DialogLabel(touch.transform,"toggle",feedback.hapticsEnabled?"Haptics\nOn":"Haptics\nOff",66,0,140,80,20,cream);touch.onClick.AddListener(()=>{feedback.hapticsEnabled=!feedback.hapticsEnabled;SetDialogText(touchText,"toggle",GameLocale.T(feedback.hapticsEnabled?"Haptics\nOn":"Haptics\nOff"));touch.GetComponent<Image>().sprite=assets.Get(feedback.hapticsEnabled?"Button_Teal":"Button_Disabled");});
   Click(p,"Button_Teal","Resume",64,342,432,94,()=>Close(true));if(RetryPressed!=null)Click(p,"Button_Burgundy","Restart level",64,446,432,88,()=>{Close(true);RetryPressed?.Invoke();});
  }
  public void ShowIntro(int n,Goal[] goals,string title=null,string instruction=null){PauseChanged?.Invoke(true);var p=Dialog(string.IsNullOrEmpty(title)?"Clear these targets":title,string.IsNullOrEmpty(instruction)?"Clear the targets to restore the village.":instruction);float span=Math.Min(424,goals.Length*108),w=span/Math.Max(1,goals.Length);for(int i=0;i<goals.Length;i++){var icon=Picture(p,CurrentGoalSprite(goals[i].family),280-span/2+i*w+(w-72)/2,249,72,72);if(goals[i].family=="floor"&&CoveredFloorGoalIcon)icon.sprite=CoveredFloorGoalIcon;if(goals[i].family=="violet"&&VioletGoalIcon)icon.sprite=VioletGoalIcon;if(goals[i].family=="emerald"&&EmeraldGoalIcon)icon.sprite=EmeraldGoalIcon;if(goals[i].family=="laser"&&GuardianSealGoalIcon442)icon.sprite=GuardianSealGoalIcon442;DialogLabel(p,"counter",goals[i].count.ToString(),280-span/2+i*w,329,w,42,30,ink);}Click(p,"Button_Teal","Play",64,446,432,94,()=>Close(true));}
  public void ShowObstacleIntroduction(HeartOfTheRain.App.PreLevel.ObstacleIntroductionCard card,Action next,Sprite obstacleSprite=null,bool reducedMotion=false){
   if(card==null)throw new ArgumentNullException(nameof(card));
   PauseChanged?.Invoke(true);
   BuildObstacleIntroduction(card,obstacleSprite,reducedMotion);
   ObstacleIntroductionFamily=card.Family;
   applicationFocused=Application.isFocused;
   introductionClock=new HeartOfTheRain.App.PreLevel.ObstacleIntroductionClock{MinimumVisibleSeconds=card.ReadSeconds};introductionClock.Reset(Time.realtimeSinceStartupAsDouble,IntroductionForeground);
   introductionFinished=next;if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
  }
  void OnApplicationPause(bool paused){introductionClock?.Sample(Time.realtimeSinceStartupAsDouble,IntroductionForeground);applicationPaused=paused;introductionClock?.Sample(Time.realtimeSinceStartupAsDouble,IntroductionForeground);}
  void OnApplicationFocus(bool focused){introductionClock?.Sample(Time.realtimeSinceStartupAsDouble,IntroductionForeground);applicationFocused=focused;introductionClock?.Sample(Time.realtimeSinceStartupAsDouble,IntroductionForeground);}
  void OnDisable(){introductionClock?.Sample(Time.realtimeSinceStartupAsDouble,false);}
  void OnEnable(){introductionClock?.Sample(Time.realtimeSinceStartupAsDouble,IntroductionForeground);}
  public void ShowResult(bool won,int number,string status=null){
   if(ResultRequested!=null&&ResultRequested(won,number))return;
   if(standaloneVictory&&standaloneVictory.IsVisible)return;
   // Without a retry owner this dialog could only offer an unsettled reload.
   if(!won){if(RetryPressed!=null)ShowLoss(LossTitleFor(status),()=>RetryPressed?.Invoke());return;}
   PauseChanged?.Invoke(true);
   if(!VictoryCelebrationPlayer.TryPlayStandalone(this,number,()=>{Close(true);ContinuePressed?.Invoke();})){Close(true);ContinuePressed?.Invoke();}
   standaloneVictory=GetComponent<VictoryCelebrationPlayer>();
  }
  public static string LossTitleFor(string status)=>status=="No legal moves"?"No moves left":"Out of moves";
  // Loss beat (owner decision, 22 October 2026): the approved dialog shows
  // while the cue plays; whoever owns the outcome acts on acknowledgement.
  public void ShowLoss(string title,Action acknowledge){
   if(standaloneVictory&&standaloneVictory.IsVisible)return;
   PauseChanged?.Invoke(true);feedback.Play("level_lose",1);lossRetry=acknowledge;lossTitle=title;
   var p=Dialog(title,"Try a new route through the obstacles.");Picture(p,"Button_Settings",212,236,136,136,true);Picture(p,"Icon_Retry",239,258,82,82);
   Click(p,"Button_Teal","Try again",64,446,432,94,AcknowledgeLoss);
  }
  // The dialog button and verification share this path; the board stays
  // paused so settlement or a retry load decides what resumes.
  public void AcknowledgeLoss(){var acknowledge=lossRetry;if(acknowledge==null)return;lossRetry=null;lossTitle=null;Close(false);acknowledge();}

  public void ShowTutorial(){PauseChanged?.Invoke(true);var p=Dialog("Your first match","Swap two neighboring tiles to line up three of the same kind.");Picture(p,"Button_Settings",212,236,136,136,true);Picture(p,"Icon_Hand",239,258,82,82);Click(p,"Button_Teal","Got it",64,446,432,94,()=>Close(true));}
  public void ShowExitConfirmation(Action cancel,Action confirm){PauseChanged?.Invoke(true);var p=Dialog("Exit level?","If you exit now, you will lose a life.");Picture(p,"Icon_Retry",238,230,84,84);Click(p,"Button_Teal","Keep playing",64,342,432,94,()=>{Close(false);cancel?.Invoke();});Click(p,"Button_Burgundy","Exit",64,446,432,88,()=>{Close(false);confirm?.Invoke();});}
  public void Close(bool resume){introductionClock=null;introductionFinished=null;ClearIntroductionVisual();ObstacleIntroductionFamily=null;CloseExternalSettings?.Invoke();if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;}safeLocks416?.SetBlocked(IsBlocking);if(resume)PauseChanged?.Invoke(false);}
 }
}
