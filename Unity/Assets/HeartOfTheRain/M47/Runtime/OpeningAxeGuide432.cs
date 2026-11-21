using System;
using HeartOfTheRain.App.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47 {
 public sealed partial class GameplayScreen {
  void UpdateOpeningAxe432(){
   if(hud==null||board==null)return;
   bool visible=board.GuidedOpeningAxePending&&CanAct;Vector2 point=Vector2.zero;float pixels=0;Rect bounds=default(Rect);
   if(visible){point=view.WorldToScreenPoint(root.TransformPoint(Position(board.Level.freeOpeningAxeColumn,(board.Level.rows-1)*.5f)));pixels=view.pixelHeight/(2*view.orthographicSize);var a=view.WorldToScreenPoint(root.TransformPoint(Position(0,board.Level.rows-1)));var b=view.WorldToScreenPoint(root.TransformPoint(Position(board.Level.columns-1,0)));bounds=Rect.MinMaxRect(a.x-pixels*.5f,b.y-pixels*.5f,b.x+pixels*.5f,a.y+pixels*.5f);}
   hud.SetOpeningAxeGuide432(visible,boosterSelection==1,point,pixels,board.Level.rows,bounds,visible&&OpeningRamReducedMotion425!=null&&OpeningRamReducedMotion425());
  }
 }
 public sealed partial class GameplayHUD {
  RectTransform axeRoot432,axeCard432,axeTag432,axeFocus432,axeHand432,axeIcon432;
  Text axeTitle432,axeBody432,axeFree432;RamSpotlight425 axeShade432;
  bool axeExplained432,axeBadgeHidden432;RamTutorialPhase425 axePhase432;Rect axeTarget432;
  int axeLocale432=-1;RamTutorialPhase425 axeWordsPhase432=(RamTutorialPhase425)(-1);
  public bool OpeningAxeGuideVisible432=>axeRoot432&&axeRoot432.gameObject.activeSelf;
  public bool OpeningAxeColumnSelected432=>OpeningAxeTutorialPhase432==RamTutorialPhase425.Aim;
  public RamTutorialPhase425 OpeningAxeTutorialPhase432=>OpeningAxeGuideVisible432?axePhase432:RamTutorialPhase425.Hidden;
  public bool OpeningAxeExplanationSeen432=>axeExplained432;
  public bool OpeningAxeTargetReady432=>OpeningAxeTutorialPhase432==RamTutorialPhase425.Aim;
  public Vector2 OpeningAxeButtonPoint432=>ScreenBounds432(boosterFrames[1].rectTransform).center;
  public Rect OpeningAxeCardScreen432=>axeCard432?ScreenBounds432(axeCard432):default(Rect);
  public bool AllowsOpeningAxeTarget432(Vector2 screen)=>OpeningAxeTargetReady432&&axeTarget432.Contains(screen);
  public void ExplainOpeningAxe432(){axeExplained432=true;}
  public void ResetOpeningAxeTutorial432(){axeExplained432=false;axePhase432=RamTutorialPhase425.Hidden;if(axeRoot432)axeRoot432.gameObject.SetActive(false);RestoreAxeBadge432();}
  void RestoreAxeBadge432(){if(!axeBadgeHidden432)return;axeBadgeHidden432=false;counts[1].gameObject.SetActive(true);var badge=boosterButtons[1].transform.Find("Badge_Count");if(badge)badge.gameObject.SetActive(true);}
  static Rect ScreenBounds432(RectTransform rect){var a=rect.TransformPoint(rect.rect.min);var b=rect.TransformPoint(rect.rect.max);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
  Rect LocalRect432(Rect screen){Vector2 a,b;RectTransformUtility.ScreenPointToLocalPointInRectangle(axeRoot432,screen.min,null,out a);RectTransformUtility.ScreenPointToLocalPointInRectangle(axeRoot432,screen.max,null,out b);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
  void PositionAxe432(RectTransform rect,Vector2 screen,Vector2 size){Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(axeRoot432,screen,null,out local);rect.localPosition=local;rect.sizeDelta=size;}
  RectTransform AxeNode432(string name,Transform parent){var rect=(RectTransform)GO(name,parent).transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);return rect;}
  Text AxeText432(string name,Transform parent,int size,Color color){var rect=AxeNode432(name,parent);var text=rect.gameObject.AddComponent<Text>();text.font=assets.bold;text.fontSize=size;text.color=color;text.alignment=TextAnchor.MiddleCenter;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;text.resizeTextForBestFit=true;text.resizeTextMinSize=20;text.resizeTextMaxSize=size;text.raycastTarget=false;return text;}
  void BuildAxe432(){
   axeRoot432=AxeNode432("Level22 full tutorial",canvas.transform);axeRoot432.anchorMin=Vector2.zero;axeRoot432.anchorMax=Vector2.one;axeRoot432.offsetMin=axeRoot432.offsetMax=Vector2.zero;
   var shade=AxeNode432("Tutorial spotlight and input shield",axeRoot432);shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;axeShade432=shade.gameObject.AddComponent<RamSpotlight425>();axeShade432.color=new Color(.015f,.035f,.055f,.76f);axeShade432.raycastTarget=true;
   axeFocus432=AxeNode432("Action focus",axeRoot432);axeFocus432.gameObject.AddComponent<HammerFrame418>().raycastTarget=false;
   axeCard432=AxeNode432("Tutorial instruction card",axeRoot432);axeCard432.gameObject.AddComponent<RamTutorialCard425>().raycastTarget=false;
   axeIcon432=AxeNode432("Large approved Axe icon",axeCard432);var icon=axeIcon432.gameObject.AddComponent<Image>();icon.sprite=assets.Get("boosterAxe");icon.preserveAspect=true;icon.raycastTarget=false;axeIcon432.sizeDelta=new Vector2(154,154);
   axeTitle432=AxeText432("Tutorial title",axeCard432,38,new Color32(18,59,80,255));axeBody432=AxeText432("Tutorial body",axeCard432,27,new Color32(18,59,80,255));
   axeTag432=AxeNode432("Free Axe activation badge",axeRoot432);var tag=axeTag432.gameObject.AddComponent<RamTutorialCard425>();tag.isFreeBadge=true;tag.raycastTarget=true;var click=axeTag432.gameObject.AddComponent<Button>();click.targetGraphic=tag;click.onClick.AddListener(()=>BoosterPressed?.Invoke(1));axeFree432=AxeText432("Free charge label",axeTag432,25,new Color32(255,252,232,255));axeFree432.rectTransform.anchorMin=Vector2.zero;axeFree432.rectTransform.anchorMax=Vector2.one;axeFree432.rectTransform.offsetMin=new Vector2(5,2);axeFree432.rectTransform.offsetMax=new Vector2(-5,-2);
   axeHand432=AxeNode432("Animated tap hand",axeRoot432);axeHand432.sizeDelta=new Vector2(64,76);var hand=axeHand432.gameObject.AddComponent<Image>();hand.sprite=assets.Get("Icon_Hand");hand.preserveAspect=true;hand.raycastTarget=false;var outline=axeHand432.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(7,35,51,240);outline.effectDistance=new Vector2(2,-2);
  }
  public void SetOpeningAxeGuide432(bool visible,bool columnSelected,Vector2 columnScreen,float cellPixels,int rows,Rect boardScreen,bool reducedMotion){
   if(!safe||!visible&&!axeRoot432)return;if(!axeRoot432)BuildAxe432();if(axeRoot432.gameObject.activeSelf!=visible)axeRoot432.gameObject.SetActive(visible);
   if(!visible){RestoreAxeBadge432();return;}
   axePhase432=columnSelected?RamTutorialPhase425.Aim:axeExplained432?RamTutorialPhase425.Explain:RamTutorialPhase425.Discover;
   if(!axeBadgeHidden432){axeBadgeHidden432=true;counts[1].gameObject.SetActive(false);var badge=boosterButtons[1].transform.Find("Badge_Count");if(badge)badge.gameObject.SetActive(false);}
   for(int i=0;i<4;i++)boosterButtons[i].interactable=i==1;
   var tool=ScreenBounds432(boosterFrames[1].rectTransform);float scale=canvas.scaleFactor;var toolHole=tool;toolHole.xMin-=9*scale;toolHole.xMax+=9*scale;toolHole.yMin-=9*scale;toolHole.yMax+=9*scale;
   axeTarget432=Rect.MinMaxRect(columnScreen.x-cellPixels*.52f,columnScreen.y-rows*cellPixels*.5f,columnScreen.x+cellPixels*.52f,columnScreen.y+rows*cellPixels*.5f);
   Rect focus=axePhase432==RamTutorialPhase425.Aim?axeTarget432:toolHole;Rect extra=axePhase432==RamTutorialPhase425.Explain?boardScreen:axePhase432==RamTutorialPhase425.Aim?toolHole:default(Rect);
   axeShade432.Set(LocalRect432(focus),LocalRect432(extra),axePhase432!=RamTutorialPhase425.Discover,LocalRect432(ScreenBounds432((RectTransform)settings.transform)));
   PositionAxe432(axeFocus432,focus.center,focus.size/scale);
   bool discover=axePhase432==RamTutorialPhase425.Discover;PositionAxe432(axeCard432,discover?new Vector2(Screen.safeArea.center.x,Screen.safeArea.center.y):new Vector2(Screen.safeArea.center.x,Screen.safeArea.yMax-335*scale),new Vector2(600,discover?146:190));
   axeIcon432.gameObject.SetActive(!discover);axeIcon432.anchoredPosition=new Vector2(-205,0);axeTitle432.rectTransform.anchoredPosition=discover?Vector2.zero:new Vector2(80,53);axeTitle432.rectTransform.sizeDelta=discover?new Vector2(560,112):new Vector2(350,58);axeBody432.gameObject.SetActive(!discover);axeBody432.rectTransform.anchoredPosition=new Vector2(80,-28);axeBody432.rectTransform.sizeDelta=new Vector2(350,102);
   PositionAxe432(axeTag432,new Vector2(tool.center.x,tool.yMin+15*scale),new Vector2(162,40));
   float bob=reducedMotion?0:6*Mathf.Sin(Time.unscaledTime*3.5f);var tap=axePhase432==RamTutorialPhase425.Aim?columnScreen:tool.center;axeHand432.localRotation=Quaternion.Euler(0,0,axePhase432==RamTutorialPhase425.Aim?0:180);PositionAxe432(axeHand432,tap+new Vector2(24,(axePhase432==RamTutorialPhase425.Aim?-47:60)+bob)*scale,new Vector2(64,76));
   if(axeLocale432!=GameLocale.Current||axeWordsPhase432!=axePhase432){axeLocale432=GameLocale.Current;axeWordsPhase432=axePhase432;int lang=Mathf.Clamp(axeLocale432,0,4);axeTitle432.text=(discover?new[]{"Let's try the AXE!","¡Probemos el HACHA!","Essayons la HACHE !","Probieren wir die AXT!","Давайте попробуем ТОПОР!"}:new[]{"Axe","Hacha","Hache","Axt","Топор"})[lang];axeBody432.text=(axePhase432==RamTutorialPhase425.Explain?new[]{"Clears an entire column.\nTap the free Axe again to select it.","Despeja una columna entera.\nToca otra vez el hacha gratis para elegirla.","Efface toute une colonne.\nTouchez encore la hache gratuite pour la choisir.","Räumt eine ganze Spalte.\nTippe erneut auf die kostenlose Axt.","Очищает целый столбец.\nНажмите бесплатный топор ещё раз, чтобы выбрать его."}:new[]{"Tap the highlighted column.\nThis charge is free.","Toca la columna resaltada.\nEsta carga es gratis.","Touchez la colonne indiquée.\nCette charge est gratuite.","Tippe auf die markierte Spalte.\nDiese Ladung ist kostenlos.","Коснитесь выделенного столбца.\nЭтот заряд бесплатный."})[lang];axeFree432.text=new[]{"Free","Gratis","Gratuit","Gratis","Бесплатно"}[lang];}
  }
 }
}
