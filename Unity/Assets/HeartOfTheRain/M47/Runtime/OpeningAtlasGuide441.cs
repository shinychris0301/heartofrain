using System;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.UI;
namespace HeartOfTheRain.M47 {
 public sealed partial class GameplayScreen {
  void UpdateOpeningAtlas441(){
   if(hud==null || board==null)return;
   bool visible=board.OpeningAtlasPending&&CanAct;
   hud.SetOpeningAtlas441(visible,PlayFreeOpeningAtlas441,visible&&OpeningRamReducedMotion425!=null&&OpeningRamReducedMotion425(),
    board.Level,visible?TutorialBoardScreenBounds():default);
  }
 }
 public sealed partial class GameplayHUD {
  RectTransform atlasRoot441,atlasCard441,atlasBadge441,atlasIcon441,atlasHand441,atlasConfirm441;
  RamSpotlight425 atlasShade441;Text atlasTitle441,atlasBody441,atlasFree441,atlasConfirmText441;bool atlasExplained441,atlasBadgeHidden441;
  public bool OpeningAtlasVisible441=>atlasRoot441&&atlasRoot441.gameObject.activeSelf;
  public bool OpeningAtlasExplanationSeen441=>OpeningAtlasVisible441&&atlasExplained441;
  public Rect OpeningAtlasConfirmScreen441=>atlasConfirm441?ScreenBounds432(atlasConfirm441):default(Rect);
  public Vector2 OpeningAtlasButtonPoint441=>ScreenBounds432(boosterFrames[3].rectTransform).center;
  public void ExplainOpeningAtlas441(){atlasExplained441=true;}
  public void ResetOpeningAtlasTutorial441(){atlasExplained441=false;if(atlasRoot441)atlasRoot441.gameObject.SetActive(false);RestoreAtlasBadge441();}
  void RestoreAtlasBadge441(){if(!atlasBadgeHidden441)return;atlasBadgeHidden441=false;counts[3].gameObject.SetActive(true);var badge=boosterButtons[3].transform.Find("Badge_Count");if(badge)badge.gameObject.SetActive(true);}
  RectTransform AtlasNode441(string name,Transform parent){var rect=(RectTransform)GO(name,parent).transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);return rect;}
  Text AtlasText441(string name,Transform parent,int size,Color color){var rect=AtlasNode441(name,parent);var t=rect.gameObject.AddComponent<Text>();t.font=assets.bold;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.resizeTextForBestFit=true;t.resizeTextMinSize=20;t.resizeTextMaxSize=size;t.raycastTarget=false;return t;}
  void PositionAtlas441(RectTransform rect,Vector2 point,Vector2 size){Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(atlasRoot441,point,null,out local);rect.localPosition=local;rect.sizeDelta=size;}
  Rect AtlasLocal441(Rect screen){Vector2 a,b;RectTransformUtility.ScreenPointToLocalPointInRectangle(atlasRoot441,screen.min,null,out a);RectTransformUtility.ScreenPointToLocalPointInRectangle(atlasRoot441,screen.max,null,out b);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
  void BuildAtlas441(Action confirm){
   atlasRoot441=AtlasNode441("Level29 free Atlas tutorial",canvas.transform);atlasRoot441.anchorMin=Vector2.zero;atlasRoot441.anchorMax=Vector2.one;atlasRoot441.offsetMin=atlasRoot441.offsetMax=Vector2.zero;
   var shade=AtlasNode441("Input shield and spotlight",atlasRoot441);shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;atlasShade441=shade.gameObject.AddComponent<RamSpotlight425>();atlasShade441.color=new Color(.015f,.035f,.055f,.76f);atlasShade441.raycastTarget=true;
   atlasCard441=AtlasNode441("Atlas instructions",atlasRoot441);atlasCard441.gameObject.AddComponent<RamTutorialCard425>().raycastTarget=false;
   atlasIcon441=AtlasNode441("Approved Atlas icon",atlasCard441);var icon=atlasIcon441.gameObject.AddComponent<Image>();icon.sprite=assets.Get("boosterAtlas");icon.preserveAspect=true;icon.raycastTarget=false;atlasIcon441.sizeDelta=new Vector2(150,150);
   atlasTitle441=AtlasText441("Atlas title",atlasCard441,38,new Color32(18,59,80,255));atlasBody441=AtlasText441("Atlas explanation",atlasCard441,27,new Color32(18,59,80,255));
   atlasBadge441=AtlasNode441("Free Atlas badge",atlasRoot441);var badge=atlasBadge441.gameObject.AddComponent<RamTutorialCard425>();badge.isFreeBadge=true;badge.raycastTarget=true;var select=atlasBadge441.gameObject.AddComponent<Button>();select.targetGraphic=badge;select.onClick.AddListener(()=>BoosterPressed?.Invoke(3));atlasFree441=AtlasText441("Free",atlasBadge441,25,new Color32(255,252,232,255));atlasFree441.rectTransform.anchorMin=Vector2.zero;atlasFree441.rectTransform.anchorMax=Vector2.one;atlasFree441.rectTransform.offsetMin=new Vector2(5,2);atlasFree441.rectTransform.offsetMax=new Vector2(-5,-2);
   atlasConfirm441=AtlasNode441("Confirm free shuffle",atlasRoot441);var face=atlasConfirm441.gameObject.AddComponent<RamTutorialCard425>();face.isFreeBadge=true;face.raycastTarget=true;var button=atlasConfirm441.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(()=>confirm());atlasConfirmText441=AtlasText441("Shuffle label",atlasConfirm441,40,new Color32(255,252,232,255));atlasConfirmText441.rectTransform.anchorMin=Vector2.zero;atlasConfirmText441.rectTransform.anchorMax=Vector2.one;atlasConfirmText441.rectTransform.offsetMin=new Vector2(12,8);atlasConfirmText441.rectTransform.offsetMax=new Vector2(-12,-8);
   atlasHand441=AtlasNode441("Tap hand",atlasRoot441);var hand=atlasHand441.gameObject.AddComponent<Image>();hand.sprite=assets.Get("Icon_Hand");hand.preserveAspect=true;hand.raycastTarget=false;var outline=atlasHand441.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(7,35,51,240);outline.effectDistance=new Vector2(2,-2);
  }
  public void SetOpeningAtlas441(bool visible,Action confirm,bool reducedMotion,LevelData level=null,Rect boardScreen=default){
   if(!safe||!visible&&!atlasRoot441)return;if(!atlasRoot441)BuildAtlas441(confirm);atlasRoot441.gameObject.SetActive(visible);if(!visible){RestoreAtlasBadge441();return;}
   float scale=canvas.scaleFactor;bool explain=atlasExplained441;var tool=ScreenBounds432(boosterFrames[3].rectTransform);var hole=tool;hole.xMin-=9*scale;hole.xMax+=9*scale;hole.yMin-=9*scale;hole.yMax+=9*scale;
   if(!atlasBadgeHidden441){atlasBadgeHidden441=true;counts[3].gameObject.SetActive(false);var badge=boosterButtons[3].transform.Find("Badge_Count");if(badge)badge.gameObject.SetActive(false);}for(int i=0;i<4;i++)boosterButtons[i].interactable=i==3;
   PositionAtlas441(atlasCard441,explain?new Vector2(Screen.safeArea.center.x,Screen.safeArea.yMax-360*scale):Screen.safeArea.center,new Vector2(600,explain?232:146));atlasIcon441.gameObject.SetActive(explain);atlasIcon441.anchoredPosition=new Vector2(-207,0);
   atlasTitle441.rectTransform.anchoredPosition=explain?new Vector2(80,69):Vector2.zero;atlasTitle441.rectTransform.sizeDelta=explain?new Vector2(350,62):new Vector2(560,112);atlasBody441.gameObject.SetActive(explain);atlasBody441.rectTransform.anchoredPosition=new Vector2(80,-36);atlasBody441.rectTransform.sizeDelta=new Vector2(350,145);
   atlasConfirm441.gameObject.SetActive(explain);PositionAtlas441(atlasConfirm441,Screen.safeArea.center,new Vector2(420,112));PositionAtlas441(atlasBadge441,new Vector2(tool.center.x,tool.yMin+15*scale),new Vector2(162,40));
   var focus=explain?ScreenBounds432(atlasConfirm441):hole;
   atlasShade441.SetBoardMask(explain?level:null,AtlasLocal441(boardScreen),default);
   atlasShade441.Set(AtlasLocal441(focus),default,false,AtlasLocal441(ScreenBounds432((RectTransform)settings.transform)));
   float bob=reducedMotion?0:6*Mathf.Sin(Time.unscaledTime*3.5f);atlasHand441.localRotation=Quaternion.Euler(0,0,180);PositionAtlas441(atlasHand441,focus.center+new Vector2(24,70+bob)*scale,new Vector2(64,76));
   int lang=Mathf.Clamp(GameLocale.Current,0,4);atlasTitle441.text=(explain?new[]{"Atlas","Atlas","Atlas","Atlas","\u0410\u0442\u043b\u0430\u0441"}:new[]{"Let's try the ATLAS!","\u00a1Probemos el ATLAS!","Essayons l'ATLAS !","Probieren wir den ATLAS!","\u0414\u0430\u0432\u0430\u0439\u0442\u0435 \u043f\u043e\u043f\u0440\u043e\u0431\u0443\u0435\u043c \u0410\u0422\u041b\u0410\u0421!"})[lang];atlasBody441.text=new[]{"Shuffles movable tiles.\nObstacles stay in place.\nNo moves or owned tools spent.","Mezcla las fichas m\u00f3viles.\nLos obst\u00e1culos no se mueven.\nNo consume movimientos ni herramientas.","M\u00e9lange les pi\u00e8ces mobiles.\nLes obstacles restent en place.\nAucun coup ni outil d\u00e9pens\u00e9.","Mischt bewegliche Steine.\nHindernisse bleiben stehen.\nKostet keine Z\u00fcge oder Werkzeuge.","\u041f\u0435\u0440\u0435\u043c\u0435\u0448\u0438\u0432\u0430\u0435\u0442 \u043f\u043e\u0434\u0432\u0438\u0436\u043d\u044b\u0435 \u0444\u0438\u0448\u043a\u0438.\n\u041f\u0440\u0435\u043f\u044f\u0442\u0441\u0442\u0432\u0438\u044f \u043e\u0441\u0442\u0430\u044e\u0442\u0441\u044f \u043d\u0430 \u043c\u0435\u0441\u0442\u0435.\n\u0411\u0435\u0437 \u0442\u0440\u0430\u0442\u044b \u0445\u043e\u0434\u043e\u0432 \u0438 \u0437\u0430\u043f\u0430\u0441\u043e\u0432."}[lang];atlasFree441.text=new[]{"Free","Gratis","Gratuit","Gratis","\u0411\u0435\u0441\u043f\u043b\u0430\u0442\u043d\u043e"}[lang];atlasConfirmText441.text=new[]{"Shuffle","Mezclar","M\u00e9langer","Mischen","\u041f\u0435\u0440\u0435\u043c\u0435\u0448\u0430\u0442\u044c"}[lang];
  }
 }
}
