using System;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47 {
 public sealed partial class GameplayScreen {
  [NonSerialized] public Func<bool> OpeningRamReducedMotion425;
  void UpdateOpeningRam424(){
   if(hud==null||board==null)return;
   bool visible=board.GuidedOpeningRamPending&&CanAct;Vector2 point=Vector2.zero;float pixels=0;Rect bounds=default(Rect);
   if(visible){bounds=TutorialBoardScreenBounds();pixels=bounds.height/board.Level.rows;point=new Vector2(bounds.center.x,bounds.yMin+(board.Level.freeOpeningRamRow+.5f)*pixels);}
   hud.SetOpeningRamGuide425(visible,boosterSelection==2,point,pixels,board.Level.columns,bounds,visible&&OpeningRamReducedMotion425!=null&&OpeningRamReducedMotion425(),board.Level);
  }
 }
 public sealed partial class GameplayHUD {
  RectTransform ramRoot425,ramCard425,ramTag425,ramFocus425,ramHand425,ramIcon425;
  Text ramTitle425,ramBody425,ramFree425;RamSpotlight425 ramShade425;
  bool ramExplained425,ramBadgeHidden425;RamTutorialPhase425 ramPhase425;Rect ramTarget425;
  int ramLocale425=-1;RamTutorialPhase425 ramWordsPhase425=(RamTutorialPhase425)(-1);
  public bool OpeningRamGuideVisible424=>ramRoot425&&ramRoot425.gameObject.activeSelf;
  public bool OpeningRamRowSelected424=>OpeningRamTutorialPhase425==RamTutorialPhase425.Aim;
  public RamTutorialPhase425 OpeningRamTutorialPhase425=>OpeningRamGuideVisible424?ramPhase425:RamTutorialPhase425.Hidden;
  public bool OpeningRamExplanationSeen425=>ramExplained425;
  public bool OpeningRamTargetReady425=>OpeningRamTutorialPhase425==RamTutorialPhase425.Aim;
  public Vector2 OpeningRamButtonPoint424=>ScreenBounds425(boosterFrames[2].rectTransform).center;
  public Rect OpeningRamCardScreen425=>ramCard425?ScreenBounds425(ramCard425):default(Rect);
  public bool AllowsOpeningRamTarget425(Vector2 screen)=>OpeningRamTargetReady425&&(ramShade425.HasBoardMask?ramShade425.AllowsBoardTarget(screen):ramTarget425.Contains(screen));
  public void ExplainOpeningRam425(){ramExplained425=true;}
  public void ResetOpeningRamTutorial425(){ramExplained425=false;ramPhase425=RamTutorialPhase425.Hidden;if(ramRoot425)ramRoot425.gameObject.SetActive(false);RestoreRamBadge425();}
  void RestoreRamBadge425(){if(!ramBadgeHidden425)return;ramBadgeHidden425=false;counts[2].gameObject.SetActive(true);var badge=boosterButtons[2].transform.Find("Badge_Count");if(badge)badge.gameObject.SetActive(true);}
  static Rect ScreenBounds425(RectTransform rect){var a=rect.TransformPoint(rect.rect.min);var b=rect.TransformPoint(rect.rect.max);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
  Rect LocalRect425(Rect screen){Vector2 a,b;RectTransformUtility.ScreenPointToLocalPointInRectangle(ramRoot425,screen.min,null,out a);RectTransformUtility.ScreenPointToLocalPointInRectangle(ramRoot425,screen.max,null,out b);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
  void PositionRam425(RectTransform rect,Vector2 screen,Vector2 size){Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(ramRoot425,screen,null,out local);rect.localPosition=local;rect.sizeDelta=size;}
  RectTransform RamNode425(string name,Transform parent){var rect=(RectTransform)GO(name,parent).transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);return rect;}
  Text RamText425(string name,Transform parent,int size,Color color){var rect=RamNode425(name,parent);var text=rect.gameObject.AddComponent<Text>();text.font=assets.bold;text.fontSize=size;text.color=color;text.alignment=TextAnchor.MiddleCenter;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;text.resizeTextForBestFit=true;text.resizeTextMinSize=20;text.resizeTextMaxSize=size;text.raycastTarget=false;return text;}
  void BuildRam425(){
   ramRoot425=RamNode425("Level17 full tutorial",canvas.transform);ramRoot425.anchorMin=Vector2.zero;ramRoot425.anchorMax=Vector2.one;ramRoot425.offsetMin=ramRoot425.offsetMax=Vector2.zero;
   var shade=RamNode425("Tutorial spotlight and input shield",ramRoot425);shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;ramShade425=shade.gameObject.AddComponent<RamSpotlight425>();ramShade425.color=new Color(.015f,.035f,.055f,.76f);ramShade425.raycastTarget=true;
   ramFocus425=RamNode425("Action focus",ramRoot425);ramFocus425.gameObject.AddComponent<HammerFrame418>().raycastTarget=false;
   ramCard425=RamNode425("Tutorial instruction card",ramRoot425);ramCard425.gameObject.AddComponent<RamTutorialCard425>().raycastTarget=false;
   ramIcon425=RamNode425("Large approved Ram icon",ramCard425);var icon=ramIcon425.gameObject.AddComponent<Image>();icon.sprite=assets.Get("boosterRam");icon.preserveAspect=true;icon.raycastTarget=false;ramIcon425.sizeDelta=new Vector2(154,154);
   ramTitle425=RamText425("Tutorial title",ramCard425,38,new Color32(18,59,80,255));ramBody425=RamText425("Tutorial body",ramCard425,27,new Color32(18,59,80,255));
   ramTag425=RamNode425("Free Ram activation badge",ramRoot425);var tag=ramTag425.gameObject.AddComponent<RamTutorialCard425>();tag.isFreeBadge=true;tag.raycastTarget=true;var click=ramTag425.gameObject.AddComponent<Button>();click.targetGraphic=tag;click.onClick.AddListener(()=>BoosterPressed?.Invoke(2));ramFree425=RamText425("Free charge label",ramTag425,25,new Color32(255,252,232,255));ramFree425.rectTransform.anchorMin=Vector2.zero;ramFree425.rectTransform.anchorMax=Vector2.one;ramFree425.rectTransform.offsetMin=new Vector2(5,2);ramFree425.rectTransform.offsetMax=new Vector2(-5,-2);
   ramHand425=RamNode425("Animated tap hand",ramRoot425);ramHand425.sizeDelta=new Vector2(64,76);var hand=ramHand425.gameObject.AddComponent<Image>();hand.sprite=assets.Get("Icon_Hand");hand.preserveAspect=true;hand.raycastTarget=false;var outline=ramHand425.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(7,35,51,240);outline.effectDistance=new Vector2(2,-2);
  }
  public void SetOpeningRamGuide425(bool visible,bool rowSelected,Vector2 rowScreen,float cellPixels,int columns,Rect boardScreen,bool reducedMotion,LevelData level=null){
   if(!safe||!visible&&!ramRoot425)return;if(!ramRoot425)BuildRam425();if(ramRoot425.gameObject.activeSelf!=visible)ramRoot425.gameObject.SetActive(visible);
   if(!visible){RestoreRamBadge425();return;}
   ramPhase425=rowSelected?RamTutorialPhase425.Aim:ramExplained425?RamTutorialPhase425.Explain:RamTutorialPhase425.Discover;
   if(!ramBadgeHidden425){ramBadgeHidden425=true;counts[2].gameObject.SetActive(false);var badge=boosterButtons[2].transform.Find("Badge_Count");if(badge)badge.gameObject.SetActive(false);}
   for(int i=0;i<4;i++)boosterButtons[i].interactable=i==2;
   var tool=ScreenBounds425(boosterFrames[2].rectTransform);float scale=canvas.scaleFactor;var toolHole=tool;toolHole.xMin-=9*scale;toolHole.xMax+=9*scale;toolHole.yMin-=9*scale;toolHole.yMax+=9*scale;
   ramTarget425=Rect.MinMaxRect(rowScreen.x-columns*cellPixels*.5f,rowScreen.y-cellPixels*.52f,rowScreen.x+columns*cellPixels*.5f,rowScreen.y+cellPixels*.52f);
   var targets=level!=null?new RectInt(0,level.freeOpeningRamRow,level.columns,1):default;
   ramShade425.SetBoardMask(rowSelected?level:null,LocalRect425(boardScreen),targets);
   if(ramShade425.HasBoardMask){ramTarget425=ramShade425.TargetScreenBounds;rowScreen=ramTarget425.center;}
   Rect focus=ramPhase425==RamTutorialPhase425.Aim?ramTarget425:toolHole;Rect extra=ramPhase425==RamTutorialPhase425.Explain?boardScreen:ramPhase425==RamTutorialPhase425.Aim?toolHole:default(Rect);
   ramShade425.Set(LocalRect425(focus),LocalRect425(extra),ramPhase425!=RamTutorialPhase425.Discover,LocalRect425(ScreenBounds425((RectTransform)settings.transform)),level!=null && ramPhase425==RamTutorialPhase425.Explain);
   PositionRam425(ramFocus425,focus.center,focus.size/scale);
   bool discover=ramPhase425==RamTutorialPhase425.Discover;
   LayoutLineTutorialCard(ramPhase425,boardScreen,ramTarget425,ramCard425,ramIcon425,ramTitle425,ramBody425);
   PositionRam425(ramTag425,new Vector2(tool.center.x,tool.yMin+15*scale),new Vector2(162,40));
   float bob=reducedMotion?0:6*Mathf.Sin(Time.unscaledTime*3.5f);var tap=ramPhase425==RamTutorialPhase425.Aim?rowScreen:tool.center;ramHand425.localRotation=Quaternion.Euler(0,0,ramPhase425==RamTutorialPhase425.Aim?0:180);PositionRam425(ramHand425,tap+new Vector2(24,(ramPhase425==RamTutorialPhase425.Aim?-47:60)+bob)*scale,new Vector2(64,76));
   if(ramLocale425!=GameLocale.Current||ramWordsPhase425!=ramPhase425){ramLocale425=GameLocale.Current;ramWordsPhase425=ramPhase425;int lang=Mathf.Clamp(ramLocale425,0,4);ramTitle425.text=(discover?new[]{"Let's try the RAM!","¡Probemos el ARIETE!","Essayons le BÉLIER !","Probieren wir den RAMMBOCK!","Давайте попробуем ТАРАН!"}:new[]{"Ram","Ariete","Bélier","Rammbock","Таран"})[lang];ramBody425.text=(ramPhase425==RamTutorialPhase425.Explain?new[]{"Clears an entire row.\nTap the free Ram again to select it.","Despeja una fila entera.\nToca otra vez el ariete gratis para elegirlo.","Efface toute une ligne.\nTouchez encore le bélier gratuit pour le choisir.","Räumt eine ganze Reihe.\nTippe erneut auf den kostenlosen Rammbock.","Очищает целый ряд.\nНажмите бесплатный таран ещё раз, чтобы выбрать его."}:new[]{"Tap the highlighted row.\nThis charge is free.","Toca la fila resaltada.\nEsta carga es gratis.","Touchez la ligne indiquée.\nCette charge est gratuite.","Tippe auf die markierte Reihe.\nDiese Ladung ist kostenlos.","Коснитесь выделенного ряда.\nЭтот заряд бесплатный."})[lang];ramFree425.text=new[]{"Free","Gratis","Gratuit","Gratis","Бесплатно"}[lang];}
  }
 }
}
