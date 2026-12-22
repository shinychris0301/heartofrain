using HeartOfTheRain.App.Localization;
using HeartOfTheRain.Branding.Fonts;
using HeartOfTheRain.App.Celebrations;
using TMPro;
using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.UI;using UnityEngine.EventSystems;
using HeartOfTheRain.App.Home;using HeartOfTheRain.App.PreLevel;
namespace HeartOfTheRain.App.Journey
{
 [DisallowMultipleComponent]
 public sealed class JourneyPage:MonoBehaviour
 {
  public HomePage home;public JourneyAssets assets;public bool openOnStart;
  JourneySession session;Canvas canvas;CanvasScaler scaler;CanvasGroup fade,readerText;RectTransform safe,storyBleed,backdropRoot,chrome,viewport,content,readerArt;RawImage storyImage;ScrollRect scroll;
  int localeRevision=-1;int campaignProgress=-1;int layoutProgress=-1;Vector2Int lastSize;Rect lastSafe;float lastScale,opened,archivePosition=1;bool layoutReducedMotion;
  readonly Dictionary<string,RectTransform> nodes=new Dictionary<string,RectTransform>();
  JourneyFrame archiveFrame;
  int firstArchiveCard=-1,lastArchiveCard=-1;
  readonly Dictionary<int,HomeFrame> archiveCards=new Dictionary<int,HomeFrame>();
  readonly List<int> retiredArchiveCards=new List<int>();
  struct ChapterArtPlacement {public string path;public float width,height;}
  readonly Dictionary<RawImage,ChapterArtPlacement> chapterArtTargets=new Dictionary<RawImage,ChapterArtPlacement>();
  readonly Dictionary<string,Texture2D> loadedChapterArt=new Dictionary<string,Texture2D>(StringComparer.Ordinal);
  readonly HashSet<string> unavailableChapterArt=new HashSet<string>(StringComparer.Ordinal);
  const int RetiredChapterArtAllowance=2;
  const float ChapterArtRetireInterval=.08f, HiddenChapterArtGrace=.35f;
  float chapterArtRetireAt=float.PositiveInfinity;
  ResourceRequest chapterArtRequest;
  Action chapterOpeningClosed;
  public bool IsVisible=>canvas&&canvas.gameObject.activeSelf;
  public bool Reading=>session!=null&&session.Reading;
  public JourneyState ReviewState=>session==null?null:session.State;
  void Start()
  {
   if(!home||!assets||!assets.catalog){Debug.LogError("Assign Journey assets, catalog and Home.",this);enabled=false;return;}
   home.Build();session=new JourneySession(JsonUtility.FromJson<JourneyCatalog>(assets.catalog.text));RefreshProgress();home.NavigationRequested.AddListener(Route);if(openOnStart)Show();
  }
  int CompletedLevels()=>campaignProgress>=0?campaignProgress:Math.Max(home.State.currentLevel-1,(home.State.chapterNumber-1)*JourneySession.LevelsPerChapter+home.State.completedLevelsInChapter);
  void RefreshProgress(){session.SetProgress(CompletedLevels());}
  // Adapter for the campaign save system; this reader never writes progress back.
  public void ApplyCampaignProgress(int completedLevels){campaignProgress=Math.Max(0,completedLevels);if(session!=null){RefreshProgress();if(IsVisible)Reflow(false);}}
  public void UseHomeProgress(){campaignProgress=-1;if(session!=null){RefreshProgress();if(IsVisible)Reflow(false);}}
  void Route(string action){if(action=="journey")Show();}
  bool CanOpen()
  {
   if(session==null||!isActiveAndEnabled||chapterOpeningClosed!=null)return false;
   var flow=home.GetComponent<HomeLevelFlow>();var modal=home.GetComponent<PreLevelModal>();
   return !(flow&&flow.Playing)&&!(modal&&modal.IsVisible);
  }
  void Present()
  {
   Build();canvas.gameObject.SetActive(true);opened=Time.unscaledTime;home.SetPresentation(false,false);
  }
  // The caller resumes its presentation when the player leaves this reader.
  public bool TryShowChapterOpening(int chapter,Action onClosed)
  {
   if(onClosed==null||IsVisible||!CanOpen())return false;
   RefreshProgress();
   if(!session.Open(chapter))return false;
   chapterOpeningClosed=onClosed;
   Present();Reflow(true);Focus("reader-next");
   return true;
  }
  public void Show()
  {
   if(!CanOpen())return;
   RefreshProgress();session.Close();Present();
   if(archiveFrame==null||LayoutChanged()){Reflow(true);return;}
   CurrentArchivePosition(archiveFrame,out float position,out string focus);
   scroll.StopMovement();
   float top=(1-position)*Mathf.Max(0,archiveFrame.content.height-archiveFrame.viewportHeight);
   if(Mathf.Abs(content.anchoredPosition.y-top)>.01f)scroll.verticalNormalizedPosition=position;
   UpdateArchiveWindow();RefreshChapterArt();
   if(!string.IsNullOrEmpty(focus))Focus(focus);
  }
  public void Hide(bool showHome=true)
  {
   if(!IsVisible)return;session.Close();canvas.gameObject.SetActive(false);unavailableChapterArt.Clear();
   chapterArtRetireAt=Time.unscaledTime+HiddenChapterArtGrace;
   var closed=chapterOpeningClosed;chapterOpeningClosed=null;
   if(closed!=null){if(showHome)home.SetPresentation(true,false);closed();return;}
   if(!showHome)return;home.SetPresentation(true,true);
   if(EventSystem.current)foreach(var c in home.GetComponentsInChildren<HomeControlLabel>())if(c.action=="journey"){var b=c.GetComponent<Button>();if(b&&b.interactable){EventSystem.current.SetSelectedGameObject(b.gameObject);break;}}
  }
  public void Request(string action)
  {
   if(!IsVisible||action=="disabled"||ChapterCelebrationPlayer.IsPlaying(home))return;
   if(chapterOpeningClosed!=null)
   {
    if(!home.RewardPresentationForeground)return;
    if(action=="reader-close"||action=="home"){Hide();return;}
    if(action!="next"&&action!="previous")return;
   }
   if(action=="celebration"){if(Reading&&session.State.beat==1&&session.Complete(session.State.readingChapter))ChapterCelebrationPlayer.TryPlay(home,session.State.readingChapter,()=>Focus("reader-watch"));return;}
   if(action=="home"){Hide();return;}
   if(action=="leaderboard"||action=="teams"||action=="shop"){Hide(false);home.NavigationRequested.Invoke(action);return;}
   if(action=="journey"){if(Reading){session.Close();Reflow(false,archivePosition);}return;}
   if(action=="reader-close"){int chapter=session.State.readingChapter;session.Close();Reflow(false,archivePosition);Focus("chapter-"+chapter+"-view");return;}
   if(action.StartsWith("view:",StringComparison.Ordinal)){int chapter;if(int.TryParse(action.Substring(5),out chapter)&&session.Open(chapter)){archivePosition=scroll.verticalNormalizedPosition;opened=Time.unscaledTime;Reflow(true);Focus("reader-close");}return;}
   if((action=="next"&&session.Next())||(action=="previous"&&session.Previous())){Reflow(true);Focus("reader-next");}
  }
  void Build()
  {
   if(canvas)return;var root=Rect("Journey Canvas",transform);canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;
#if UNITY_2022_3_OR_NEWER
   canvas.vertexColorAlwaysGammaSpace=true;
#endif
   scaler=root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;root.gameObject.AddComponent<GraphicRaycaster>();fade=root.gameObject.AddComponent<CanvasGroup>();
   storyBleed=Rect("Full-screen Story artwork",root);
   var storyBase=storyBleed.gameObject.AddComponent<Image>();storyBase.color=new Color32(251,243,221,255);storyBase.raycastTarget=false;
   var art=Rect("Story artwork",storyBleed);storyImage=art.gameObject.AddComponent<RawImage>();storyImage.raycastTarget=false;
   storyBleed.gameObject.SetActive(false);
   safe=Rect("Journey safe area",root);safe.gameObject.AddComponent<RectMask2D>();backdropRoot=Rect("Journey backdrop",safe);
   viewport=Rect("Chapter viewport",safe);var target=viewport.gameObject.AddComponent<Image>();target.color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();
   scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
   content=Rect("Journey content",viewport);scroll.content=content;
   scroll.onValueChanged.AddListener(_=>UpdateArchiveWindow());
   chrome=Rect("Fixed header and navigation",safe);
  }
  void Update()
  {
   RetireChapterArt();
   if(!IsVisible||ChapterCelebrationPlayer.IsPlaying(home)||ChapterCelebrationPlayer.ConsumedInputThisFrame)return;
   if(LayoutChanged())Reflow(false);
   fade.alpha=home.State.reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-opened)/.2f);
   AnimateReader();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
   bool back=UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
   bool back=Input.GetKeyDown(KeyCode.Escape);
#endif
   if(back){if(Reading)Request("reader-close");else Hide();}
  }
  bool LayoutChanged()=>localeRevision!=GameLocale.Revision||lastSize.x!=Screen.width||lastSize.y!=Screen.height||lastSafe!=Screen.safeArea||Mathf.Abs(lastScale-home.CurrentUIScale)>.01f||layoutProgress!=session.State.completedLevels||layoutReducedMotion!=home.State.reduceMotion;
  void CurrentArchivePosition(JourneyFrame frame,out float position,out string focus)
  {
   position=1;focus="";
   var archive=frame.archive;
   int currentIndex=Array.FindLastIndex(archive.cards,chapter=>session.Unlocked(chapter.number));
   if(currentIndex<0)return;
   float scrollRange=frame.content.height-frame.viewportHeight;
   if(scrollRange>0)position=Mathf.Clamp01(1f-(currentIndex/archive.columns)*archive.RowStride/scrollRange);
   focus="chapter-"+archive.cards[currentIndex].number+"-view";
  }
  void Reflow(bool reset,float restore=-1)
  {
   float position=restore>=0?restore:reset?1:scroll.verticalNormalizedPosition;
   string focus="";if(EventSystem.current&&EventSystem.current.currentSelectedGameObject){var selected=EventSystem.current.currentSelectedGameObject;if(selected.GetComponent<HomeControlLabel>())focus=selected.name;}
   archiveFrame=null;firstArchiveCard=lastArchiveCard=-1;archiveCards.Clear();ClearChapterArtTargets();
   foreach(var root in new[]{backdropRoot,chrome,content})foreach(Transform t in root){t.gameObject.SetActive(false);Destroy(t.gameObject);}nodes.Clear();
   float scale=home.CurrentUIScale;scaler.scaleFactor=scale;canvas.scaleFactor=scale;Rect sr=Screen.safeArea;if(sr.width<=0||sr.height<=0)sr=new Rect(0,0,Screen.width,Screen.height);
   float w=sr.width/scale,h=sr.height/scale;Place(safe,sr.x/scale,(Screen.height-sr.yMax)/scale,w,h);var frame=JourneyLayout.Build(w,h,session,Reading&&ChapterCelebrationPlayer.Available(session.State.readingChapter),false);
   if(reset&&frame.archive!=null)CurrentArchivePosition(frame,out position,out focus);
   storyBleed.gameObject.SetActive(Reading);backdropRoot.gameObject.SetActive(!Reading);
   Place(backdropRoot,0,0,frame.width,frame.height);Place(chrome,0,0,frame.width,frame.height);Place(viewport,0,frame.viewportY,frame.width,frame.viewportHeight);Place(content,0,0,frame.content.width,frame.content.height);
   scroll.enabled=!Reading;
   Render(frame.chrome,chrome);Render(frame.content,content);OutlinedUiText.ApplyActionLabels(nodes);
   readerText=null;readerArt=null;
   if(Reading)
   {
    if(chapterOpeningClosed!=null)nodes["reader-close"].GetComponent<HomeControlLabel>().label=GameLocale.T("Close");
    // Paint beyond the safe-area clip, while controls remain inside it. The
    // opaque lower field fills any physical navigation inset under the panel.
    float fullW=Screen.width/scale,fullH=Screen.height/scale;
    float artH=Mathf.Min(fullH,(Screen.height-sr.yMax)/scale+nodes["reader-art-mask"].sizeDelta.y);
    Place(storyBleed,0,0,fullW,fullH);
    Place(storyImage.rectTransform,0,0,fullW,artH);
    AssignCover(storyImage,session.Current.art,fullW,artH);
    nodes["reader-art-mask"].gameObject.SetActive(false);
    readerArt=storyImage.rectTransform;
    readerArt.pivot=new Vector2(.5f,.5f);
    readerArt.anchoredPosition=new Vector2(readerArt.sizeDelta.x/2,-readerArt.sizeDelta.y/2);
    readerText=nodes["reader-text"].gameObject.AddComponent<CanvasGroup>();
    var copyView=nodes["reader-copy-viewport"];
    var copy=nodes["reader-copy"];
    if(copy.sizeDelta.y>copyView.sizeDelta.y+.5f)
    {
     var hit=copyView.gameObject.AddComponent<Image>();hit.color=Color.clear;
     copyView.gameObject.AddComponent<RectMask2D>();
     var textScroll=copyView.gameObject.AddComponent<ScrollRect>();textScroll.content=copy;textScroll.viewport=copyView;
     textScroll.horizontal=false;textScroll.vertical=true;textScroll.movementType=ScrollRect.MovementType.Clamped;
     textScroll.scrollSensitivity=20;
    }
    AnimateReader();
   }
   // Keep the softer action effects inside the story reader.
   foreach(var pair in nodes)if(pair.Key.StartsWith("reader-",StringComparison.Ordinal)&&pair.Key.EndsWith("-text",StringComparison.Ordinal))
       OutlinedUiText.ApplySoftAction(pair.Value.GetComponent<Text>());
   MainNavigationFeedback.Bind(nodes,home.State.reduceMotion);Canvas.ForceUpdateCanvases();scroll.StopMovement();scroll.verticalNormalizedPosition=position;
   archiveFrame=frame.archive==null?null:frame;
   if(archiveFrame!=null)UpdateArchiveWindow();else RefreshChapterArt();
   localeRevision=GameLocale.Revision;lastSize=new Vector2Int(Screen.width,Screen.height);lastSafe=Screen.safeArea;lastScale=scale;
   layoutProgress=session.State.completedLevels;layoutReducedMotion=home.State.reduceMotion;
   if(!string.IsNullOrEmpty(focus))Focus(focus);
  }
  void UpdateArchiveWindow()
  {
   var frame=archiveFrame;
   if(frame==null||!IsVisible)return;
   var archive=frame.archive;
   float top=Mathf.Clamp(content.anchoredPosition.y,0,Mathf.Max(0,frame.content.height-frame.viewportHeight));
   // Keep the visible rows and one extra row at each edge for an uninterrupted scroll.
   int first=Mathf.Max(0,Mathf.FloorToInt(top/archive.RowStride)-1)*archive.columns;
   int last=Mathf.Min(archive.cards.Length,(Mathf.CeilToInt((top+frame.viewportHeight)/archive.RowStride)+1)*archive.columns);
   if(first==firstArchiveCard&&last==lastArchiveCard)return;
   firstArchiveCard=first;lastArchiveCard=last;
   retiredArchiveCards.Clear();
   foreach(var card in archiveCards)if(card.Key<first||card.Key>=last)retiredArchiveCards.Add(card.Key);
   foreach(int index in retiredArchiveCards)
   {
    RemoveArchiveCard(archiveCards[index]);
    archiveCards.Remove(index);
   }
   for(int index=first;index<last;index++)
   {
    if(archiveCards.ContainsKey(index))continue;
    var card=JourneyLayout.ArchiveCard(frame,session,index);
    Render(card,content);archiveCards.Add(index,card);
    if(nodes.TryGetValue("chapter-"+archive.cards[index].number+"-view-text",out var action))
     OutlinedUiText.ApplySoftAction(action.GetComponent<Text>());
   }
   RefreshChapterArt();
  }
  void RemoveArchiveCard(HomeFrame card)
  {
   var root=nodes[card.elements[0].id];root.gameObject.SetActive(false);Destroy(root.gameObject);
   foreach(var element in card.elements)
   {
    if(element.kind=="cover")ReleaseCover(nodes[element.id].GetComponent<RawImage>());
    nodes.Remove(element.id);
   }
  }
  void AssignCover(RawImage image,string art,float width,float height)
  {
   string path=JourneyAssets.ChapterArtPath(art);
   SetCoverSprite(image,path==null?art:"Unrevealed",width,height);
   if(path==null)return;
   var placement=new ChapterArtPlacement{path=path,width=width,height=height};
   chapterArtTargets.Add(image,placement);
   if(loadedChapterArt.TryGetValue(path,out var texture))SetChapterArt(image,texture,placement);
  }
  void SetCoverSprite(RawImage image,string art,float width,float height)
  {
   var sprite=assets.Find(art);
   image.texture=sprite?sprite.texture:null;
   image.uvRect=sprite?CoverUV(sprite,width,height):new Rect(0,0,1,1);
  }
  void ReleaseCover(RawImage image)
  {
   if(image&&chapterArtTargets.Remove(image))image.texture=null;
  }
  void ClearChapterArtTargets()
  {
   foreach(var target in chapterArtTargets.Keys)if(target)target.texture=null;
   chapterArtTargets.Clear();
   if(storyImage)storyImage.texture=null;
  }
  bool ChapterArtWanted(string path)
  {
   foreach(var target in chapterArtTargets)if(target.Key&&target.Value.path==path)return true;
   return false;
  }
  void RefreshChapterArt()
  {
   if(!IsVisible)return;
   if(loadedChapterArt.Count>0&&float.IsPositiveInfinity(chapterArtRetireAt))chapterArtRetireAt=Time.unscaledTime+ChapterArtRetireInterval;
   if(chapterArtRequest!=null||loadedChapterArt.Count>=chapterArtTargets.Count+RetiredChapterArtAllowance)return;
   foreach(var target in chapterArtTargets)
   {
    string path=target.Value.path;
    if(!target.Key||loadedChapterArt.ContainsKey(path)||unavailableChapterArt.Contains(path))continue;
    var request=Resources.LoadAsync<Texture2D>(path);
    chapterArtRequest=request;
    request.completed+=_=>FinishChapterArtRequest(request,path);
    return;
   }
  }
  void RetireChapterArt()
  {
   if(Time.unscaledTime<chapterArtRetireAt)return;
   bool visible=IsVisible;
   string path=null;
   foreach(var entry in loadedChapterArt)
    if(!visible||!ChapterArtWanted(entry.Key)){path=entry.Key;break;}
   if(path==null){chapterArtRetireAt=float.PositiveInfinity;return;}
   // Keep the virtualized archive for a quick return, even after its textures are released.
   if(!visible)
    foreach(var target in chapterArtTargets)
     if(target.Key&&target.Value.path==path)SetCoverSprite(target.Key,"Unrevealed",target.Value.width,target.Value.height);
   var texture=loadedChapterArt[path];
   loadedChapterArt.Remove(path);
   chapterArtRetireAt=Time.unscaledTime+ChapterArtRetireInterval;
   if(texture)Resources.UnloadAsset(texture);
   if(visible)RefreshChapterArt();
  }
  void FinishChapterArtRequest(ResourceRequest request,string path)
  {
   chapterArtRequest=null;
   var texture=request.asset as Texture2D;
   // A fast scroll or page exit can retire a request before Unity completes it.
   if(!this){if(texture)Resources.UnloadAsset(texture);return;}
   if(texture)
   {
    loadedChapterArt.Add(path,texture);
    foreach(var target in chapterArtTargets)if(target.Key&&target.Value.path==path)SetChapterArt(target.Key,texture,target.Value);
    if(float.IsPositiveInfinity(chapterArtRetireAt))chapterArtRetireAt=Time.unscaledTime+ChapterArtRetireInterval;
   }
   else if(IsVisible&&ChapterArtWanted(path))unavailableChapterArt.Add(path);
   RefreshChapterArt();
  }
  static void SetChapterArt(RawImage image,Texture2D texture,ChapterArtPlacement placement)
  {
   image.texture=texture;
   image.uvRect=CoverUV(new Rect(0,0,texture.width,texture.height),texture,placement.width,placement.height);
  }
  void AnimateReader()
  {
   if(!Reading||!readerArt||!readerText)return;
   float t=home.State.reduceMotion?1:Mathf.Clamp01((Time.unscaledTime-opened)/.7f);
   float eased=t*t*(3-2*t);
   readerArt.localScale=Vector3.one*Mathf.Lerp(1.14f,1f,eased);
   readerText.alpha=eased;
   readerText.blocksRaycasts=t>=.95f;
   readerText.interactable=t>=.95f;
  }
  void Render(HomeFrame frame,RectTransform root)
  {
   foreach(var e in frame.elements)
   {
    var parent=string.IsNullOrEmpty(e.parent)?e.id=="backdrop"?backdropRoot:root:nodes[e.parent];var rt=Rect(e.id,parent);Place(rt,e.x,e.y,e.width,e.height);nodes[e.id]=rt;
    if(e.kind=="group")
    {
     if(string.IsNullOrEmpty(e.action))continue;var im=rt.gameObject.AddComponent<Image>();im.color=Color.clear;var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.None;b.interactable=e.action!="disabled";string action=e.action;b.onClick.AddListener(()=>Request(action));var a=rt.gameObject.AddComponent<HomeControlLabel>();a.action=action;a.label=e.label;
    }
    else if(e.kind=="paragraph"||e.kind=="story-title")
    {
     // One Text per measured line prevents engine rewrapping from clipping translated prose.
     var lines=e.text.Split('\n');float step=e.kind=="paragraph"?e.fontSize+8:(e.id=="reader-heading"?e.fontSize+6:e.fontSize+3);
     for(int i=0;i<lines.Length;i++){var line=Rect(e.id+"-line-"+i,rt);Place(line,0,i*step,e.width,step);var t=line.gameObject.AddComponent<Text>();t.font=JourneyFont(e.id,e.kind,lines[i]);t.text=lines[i];t.fontSize=e.fontSize;t.color=ColorOf(e.color);t.supportRichText=false;t.raycastTarget=false;t.alignment=e.kind=="paragraph"?TextAnchor.UpperLeft:TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Truncate;
      int minimum=e.kind=="story-title"&&e.id!="reader-heading"?10:e.fontSize;
      LabelFit.Apply(t,e.width,step,minimum);if(e.shadow){var sh=line.gameObject.AddComponent<Shadow>();sh.effectColor=new Color(0,.02f,.05f,.8f);sh.effectDistance=new Vector2(0,-1);}
      if(e.kind=="story-title")OutlinedUiText.ApplyEmphasis(t);
     }
    }
    else if(e.kind=="text")
    {
     if(e.id=="title"&&assets.home.fontRoles&&assets.home.fontRoles.majorHeadingTmp)
     {var heading=rt.gameObject.AddComponent<TextMeshProUGUI>();heading.font=assets.home.fontRoles.majorHeadingTmp;heading.text=e.text;heading.color=ColorOf(e.color);heading.fontSize=e.fontSize;heading.enableAutoSizing=true;heading.fontSizeMin=Mathf.Min(11,e.fontSize);heading.fontSizeMax=e.fontSize;heading.alignment=TextAlignmentOptions.Center;OptionFFontRoles.SetNoWrap(heading);heading.overflowMode=TextOverflowModes.Ellipsis;heading.richText=false;heading.raycastTarget=false;heading.fontStyle=FontStyles.Normal;OptionFFontRoles.ApplyMainPageHeader(heading,assets.home.fontRoles);continue;}
     var t=rt.gameObject.AddComponent<Text>();t.font=JourneyFont(e.id,e.kind,e.text);t.text=e.text;t.color=ColorOf(e.color);t.fontSize=e.fontSize;t.supportRichText=false;t.raycastTarget=false;t.alignment=e.kind=="paragraph"?TextAnchor.UpperLeft:TextAnchor.MiddleCenter;
     t.horizontalOverflow=e.kind=="paragraph"?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Truncate;t.lineSpacing=e.kind=="paragraph"?1.10f:1;
     if(e.kind=="text")LabelFit.Apply(t,e.width,e.height);
     if(e.shadow){var sh=rt.gameObject.AddComponent<Shadow>();sh.effectColor=new Color(0,.02f,.05f,.8f);sh.effectDistance=new Vector2(0,-1);}
     if((e.id.StartsWith("chapter-",StringComparison.Ordinal)&&e.id.EndsWith("-number",StringComparison.Ordinal))||e.id=="reader-chapter")OutlinedUiText.ApplyEmphasis(t);
    }
    else if(e.kind=="solid")
    {
     var im=rt.gameObject.AddComponent<Image>();im.color=ColorOf(e.color);im.raycastTarget=false;
    }
    else if(e.kind=="cover")
    {
     var im=rt.gameObject.AddComponent<RawImage>();AssignCover(im,e.asset,e.width,e.height);im.color=ColorOf(e.color);im.raycastTarget=false;
    }
    else
    {
     var im=rt.gameObject.AddComponent<Image>();im.sprite=assets.Find(e.asset);im.color=ColorOf(e.color);im.type=e.sliced?Image.Type.Sliced:Image.Type.Simple;im.pixelsPerUnitMultiplier=e.sliced?4:1;im.preserveAspect=e.preserveAspect;SpriteFit.Center(im);im.raycastTarget=false;
     if(e.id.EndsWith("-plaque",StringComparison.Ordinal)||e.id.EndsWith("-range-art",StringComparison.Ordinal))BlueSwatch395.Apply(im);
     if(e.kind=="mask"){var m=rt.gameObject.AddComponent<Mask>();m.showMaskGraphic=false;}
    }
   }
   foreach(var e in frame.elements)if(e.id=="backdrop") { var backdrop=nodes[e.id].GetComponent<MaskableGraphic>();PageBackdrop90.Fill(backdrop,canvas);PageBackdrop90.MatchRankings(backdrop as RawImage);if(!Reading)PageBackdrop90.Sky(backdrop); }
   foreach(var e in frame.elements)if(!string.IsNullOrEmpty(e.action)&&e.action!="disabled"&&!e.id.StartsWith("nav-",StringComparison.Ordinal))
   {var graphics=new List<Graphic>();foreach(var n in nodes)if(n.Key.StartsWith(e.id+"-",StringComparison.Ordinal)){var g=n.Value.GetComponent<Graphic>();if(g)graphics.Add(g);}nodes[e.id].gameObject.AddComponent<PreLevelButtonFeedback>().Configure(graphics.ToArray(),home.State.reduceMotion);}
  }
  Font JourneyFont(string id,string kind,string value)
  {
   Font fallback=kind=="paragraph"?assets.home.regularFont:assets.home.boldFont;
   OptionFFontRoles roles=assets.home.fontRoles;Font candidate=roles?roles.Journey(id,kind):null;
   if(!candidate)return fallback;
   foreach(char c in value)if(!char.IsControl(c)&&!candidate.HasCharacter(c))return fallback;
   return candidate;
  }
  public static Rect CoverUV(Sprite sp,float w,float h)
  {return CoverUV(sp.textureRect,sp.texture,w,h);}
  static Rect CoverUV(Rect t,Texture texture,float w,float h)
  {float scale=Mathf.Max(w/t.width,h/t.height),fx=w/(t.width*scale),fy=h/(t.height*scale);return new Rect((t.x+(1-fx)*t.width*.5f)/texture.width,(t.y+(1-fy)*t.height*.88f)/texture.height,fx*t.width/texture.width,fy*t.height/texture.height);}
  void Focus(string id){RectTransform r;if(EventSystem.current&&nodes.TryGetValue(id,out r)){var b=r.GetComponent<Button>();if(b&&b.interactable)EventSystem.current.SetSelectedGameObject(b.gameObject);}}
  static Color ColorOf(string s){Color c;return ColorUtility.TryParseHtmlString(s,out c)?c:Color.white;}
  static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
  static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
  void OnDisable()
  {
   // The reward coordinator can resume an interrupted transition from the profile.
   if(chapterOpeningClosed==null)return;
   chapterOpeningClosed=null;Hide(false);
  }
  void OnDestroy(){if(home)home.NavigationRequested.RemoveListener(Route);ClearChapterArtTargets();foreach(var texture in loadedChapterArt.Values)if(texture)Resources.UnloadAsset(texture);loadedChapterArt.Clear();}
 }
}
