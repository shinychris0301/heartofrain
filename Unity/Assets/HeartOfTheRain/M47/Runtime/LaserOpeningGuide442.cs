using HeartOfTheRain.App.Localization;
using UnityEngine;
using UnityEngine.UI;
namespace HeartOfTheRain.M47 {
 public sealed partial class GameplayScreen {
  void UpdateLaserOpening442(){
   if(hud==null||board==null)return;
   bool reduced=OpeningRamReducedMotion425!=null&&OpeningRamReducedMotion425();
   var lockerRocket=CanAct?board.LockerLessonRocket():null;
   if(lockerRocket!=null){
    var point=(Vector2)view.WorldToScreenPoint(root.TransformPoint(Position(lockerRocket.x,lockerRocket.y)));
    string[] caption=board.Turn==0?
     new[]{"Tap the Rocket to collect jewels.","Toca el cohete para recoger joyas.","Touchez la fusée pour obtenir des bijoux.","Tippe auf die Rakete, um Juwelen zu sammeln.","Нажмите на ракету, чтобы собрать самоцветы."}:
     new[]{"Hit the shining lockers.","Golpea los joyeros brillantes.","Touchez les coffrets brillants.","Triff die glänzenden Schmuckfächer.","Попадите в сияющие шкатулки."};
    hud.SetBoardGesture(true,point,point,view.pixelHeight/(2*view.orthographicSize),reduced,caption[GameLocale.Current],false);
    return;
   }
   if(CanAct && EarlyMatchActive){
    Vector2 start=view.WorldToScreenPoint(root.TransformPoint(Position(lessonFrom.x,lessonFrom.y)));
    var endCell=lessonTo??lessonFrom;
    Vector2 end=view.WorldToScreenPoint(root.TransformPoint(Position(endCell.x,endCell.y)));
    hud.SetBoardGesture(true,start,end,view.pixelHeight/(2*view.orthographicSize),reduced,MatchLessonCaption(),false);
    return;
   }
   if(CanAct && board.OpeningHammerPending && hammerStage<2){
    hud.ShowHammerButtonLesson(hammerStage,reduced);
    return;
   }
   bool visible=board.LaserOpeningPending442&&CanAct;
   int y=board.Turn==0?5:0,x=board.Turn==0?2:4,to=board.Turn==0?3:3;
   Vector2 a=Vector2.zero,b=Vector2.zero;float pixels=0;
   if(visible){a=view.WorldToScreenPoint(root.TransformPoint(Position(x,y)));b=view.WorldToScreenPoint(root.TransformPoint(Position(to,y)));pixels=view.pixelHeight/(2*view.orthographicSize);}
   hud.SetLaserOpening442(visible,board.Turn,a,b,pixels,OpeningRamReducedMotion425!=null&&OpeningRamReducedMotion425());
  }
 }
 public sealed partial class GameplayHUD {
  RectTransform guardianGuide442,guardianCard442,guardianHand442,guardianFocusA442,guardianFocusB442;
  Text guardianCaption442;RamSpotlight425 guardianShade442;Rect guardianInput442;
  public bool GuardianGuideVisible442=>guardianGuide442&&guardianGuide442.gameObject.activeSelf;
  public bool AllowsLaserOpeningPoint442(Vector2 screen)=>GuardianGuideVisible442&&guardianInput442.Contains(screen);
  Rect GuardianLocal442(Rect screen){Vector2 a,b;RectTransformUtility.ScreenPointToLocalPointInRectangle(guardianGuide442,screen.min,null,out a);RectTransformUtility.ScreenPointToLocalPointInRectangle(guardianGuide442,screen.max,null,out b);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
  void GuardianPosition442(RectTransform rect,Vector2 screen,Vector2 size){Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(guardianGuide442,screen,null,out local);rect.localPosition=local;rect.sizeDelta=size;}
  void BuildGuardianGuide442(){
   guardianGuide442=AtlasNode441("Guardian Seal two-swipe tutorial",canvas.transform);guardianGuide442.anchorMin=Vector2.zero;guardianGuide442.anchorMax=Vector2.one;guardianGuide442.offsetMin=guardianGuide442.offsetMax=Vector2.zero;
   var shade=AtlasNode441("Tutorial input shield",guardianGuide442);shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;guardianShade442=shade.gameObject.AddComponent<RamSpotlight425>();guardianShade442.color=new Color(.015f,.035f,.055f,.65f);
   guardianFocusA442=AtlasNode441("First guided cell",guardianGuide442);guardianFocusA442.gameObject.AddComponent<HammerFrame418>().raycastTarget=false;
   guardianFocusB442=AtlasNode441("Second guided cell",guardianGuide442);guardianFocusB442.gameObject.AddComponent<HammerFrame418>().raycastTarget=false;
   guardianCard442=AtlasNode441("Guardian instruction card",guardianGuide442);guardianCard442.gameObject.AddComponent<RamTutorialCard425>().raycastTarget=false;
   guardianCaption442=AtlasText441("Guardian instruction",guardianCard442,29,new Color32(18,59,80,255));guardianCaption442.rectTransform.anchorMin=Vector2.zero;guardianCaption442.rectTransform.anchorMax=Vector2.one;guardianCaption442.rectTransform.offsetMin=new Vector2(22,12);guardianCaption442.rectTransform.offsetMax=new Vector2(-22,-12);
   guardianHand442=AtlasNode441("Swipe hand",guardianGuide442);var hand=guardianHand442.gameObject.AddComponent<Image>();hand.sprite=assets.Get("Icon_Hand");hand.preserveAspect=true;hand.raycastTarget=false;var outline=guardianHand442.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(7,35,51,240);outline.effectDistance=new Vector2(2,-2);
  }
  public void SetLaserOpening442(bool visible,int turn,Vector2 from,Vector2 to,float cell,bool reducedMotion){
   if(!visible){if(guardianGuide442)guardianGuide442.gameObject.SetActive(false);return;}
   int lang=Mathf.Clamp(GameLocale.Current,0,4);
   var caption=(turn==0?new[]{"Make a Rocket by matching four leaves.","Crea un cohete con cuatro hojas.","Alignez quatre feuilles pour creer une fusee.","Kombiniere vier Blatter fur eine Rakete.","\u0421\u043e\u0431\u0435\u0440\u0438\u0442\u0435 \u0447\u0435\u0442\u044b\u0440\u0435 \u043b\u0438\u0441\u0442\u0430, \u0447\u0442\u043e\u0431\u044b \u0441\u043e\u0437\u0434\u0430\u0442\u044c \u0420\u0430\u043a\u0435\u0442\u0443."}:new[]{"Match below the Rocket. Watch the thread catch it as it falls!","Combina bajo el cohete. El hilo lo atrapara al caer.","Faites une combinaison sous la fusee. Le fil l'arretera !","Kombiniere unter der Rakete. Der Faden fangt sie beim Fallen.","\u0421\u043e\u0431\u0435\u0440\u0438\u0442\u0435 \u0440\u044f\u0434 \u043f\u043e\u0434 \u0420\u0430\u043a\u0435\u0442\u043e\u0439. \u041d\u0438\u0442\u044c \u043f\u043e\u0439\u043c\u0430\u0435\u0442 \u0435\u0451 \u043f\u0440\u0438 \u043f\u0430\u0434\u0435\u043d\u0438\u0438!"})[lang];
   SetBoardGesture(true,from,to,cell,reducedMotion,caption,false);
  }
  public void SetBoardGesture(bool visible,Vector2 from,Vector2 to,float cell,bool reducedMotion,string caption,bool hammerButton,bool shieldOnly=false){
   if(!safe||!visible&&!guardianGuide442)return;if(!guardianGuide442)BuildGuardianGuide442();guardianGuide442.gameObject.SetActive(visible);if(!visible)return;
   float scale=canvas.scaleFactor;Rect a=new Rect(from-Vector2.one*cell*.5f,Vector2.one*cell),b=new Rect(to-Vector2.one*cell*.5f,Vector2.one*cell);guardianInput442=Rect.MinMaxRect(Mathf.Min(a.xMin,b.xMin)-3,Mathf.Min(a.yMin,b.yMin)-3,Mathf.Max(a.xMax,b.xMax)+3,Mathf.Max(a.yMax,b.yMax)+3);
   guardianShade442.Set(GuardianLocal442(a),GuardianLocal442(b),true,GuardianLocal442(ScreenBounds432((RectTransform)settings.transform)),shieldOnly);
   GuardianPosition442(guardianFocusA442,from,Vector2.one*cell/scale);GuardianPosition442(guardianFocusB442,to,Vector2.one*cell/scale);
   guardianFocusB442.gameObject.SetActive(from!=to);
   float cardY=Screen.safeArea.yMax-300*scale;
   if(Mathf.Abs(cardY-(from.y+to.y)*.5f)<cell+95*scale)cardY=Screen.safeArea.yMin+360*scale;
   GuardianPosition442(guardianCard442,new Vector2(Screen.safeArea.center.x,cardY),new Vector2(610,166));
   float phase=reducedMotion?.5f:Mathf.Repeat(Time.unscaledTime*.55f,1);
   var handOffset=hammerButton?new Vector2(26,25):new Vector2(12,-26);
   GuardianPosition442(guardianHand442,Vector2.Lerp(from,to,phase)+handOffset*scale,new Vector2(64,76));
   for(int i=0;i<4;i++)boosterButtons[i].interactable=hammerButton&&i==0;
   guardianCaption442.text=caption;
  }
 }
}
