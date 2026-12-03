using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.UI;
namespace HeartOfTheRain.M47 {
 public sealed partial class GameplayScreen {
  void UpdateOpeningHammer418(){
   if(hud==null || board==null)return;
   bool pending=board.OpeningHammerPending && CanAct;
   hud.SetFreeHammerBadge(pending);
   bool aiming=pending && hammerStage==2;
   hud.SetOpeningHammerGuide418(aiming,aiming?TutorialBoardScreenBounds():default,board.Level);
  }
 }
 public sealed partial class GameplayHUD {
  RectTransform hammerGuide418,hammerTarget418;
  BoosterBoardShade hammerShade418;
  Text hammerCaption418;
  int hammerLocale418=-1;
  static readonly string[] HammerTargetInstructions={
   "Free Hammer\nTap the highlighted crate","Martillo gratis\nToca la caja resaltada",
   "Marteau gratuit\nTouchez la caisse indiquée","Kostenloser Hammer\nTippe auf die markierte Kiste",
   "Бесплатный молоток\nКоснитесь выделенного ящика"
  };
  public bool OpeningHammerGuideVisible418=>hammerGuide418&&hammerGuide418.gameObject.activeSelf;
  void BuildOpeningHammerGuide418(){
   hammerGuide418=RamNode425("Free opening Hammer guide",safe);
   hammerShade418=hammerGuide418.gameObject.AddComponent<BoosterBoardShade>();
   hammerShade418.color=new Color(.015f,.035f,.055f,.76f);
   hammerShade418.raycastTarget=false;
   hammerTarget418=RamNode425("Hammer target",hammerGuide418);
   hammerTarget418.gameObject.AddComponent<HammerFrame418>().raycastTarget=false;

   var caption=RamNode425("Free Hammer instruction",hammerTarget418);
   caption.sizeDelta=new Vector2(600,74);
   caption.anchoredPosition=new Vector2(0,106);
   hammerCaption418=caption.gameObject.AddComponent<Text>();
   hammerCaption418.font=assets.bold;
   hammerCaption418.fontSize=25;
   hammerCaption418.alignment=TextAnchor.MiddleCenter;
   hammerCaption418.color=new Color32(255,252,232,255);
   hammerCaption418.raycastTarget=false;
   var outline=caption.gameObject.AddComponent<Outline>();
   outline.effectColor=new Color32(13,49,65,255);
   outline.effectDistance=new Vector2(1,-1);

   var arrow=RamNode425("Tap target pointer",hammerTarget418);
   arrow.sizeDelta=new Vector2(48,40);
   arrow.anchoredPosition=new Vector2(0,58);
   var text=arrow.gameObject.AddComponent<Text>();
   text.font=assets.bold;
   text.fontSize=32;
   text.text="▼";
   text.color=new Color32(255,209,74,255);
   text.alignment=TextAnchor.MiddleCenter;
   text.raycastTarget=false;
  }
  public void SetOpeningHammerGuide418(bool visible,Rect boardScreen,LevelData level){
   if(!safe || !visible && !hammerGuide418)return;
   if(!hammerGuide418)BuildOpeningHammerGuide418();
   if(hammerGuide418.gameObject.activeSelf!=visible)hammerGuide418.gameObject.SetActive(visible);
   if(!visible)return;

   RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,boardScreen.center,null,out var center);
   hammerGuide418.localPosition=center;
   hammerGuide418.sizeDelta=boardScreen.size/canvas.scaleFactor;
   hammerShade418.SetBoardMask(level,hammerGuide418.rect,new RectInt(level.freeOpeningHammerX,level.freeOpeningHammerY,1,1));
   var cutout=hammerShade418.TargetBounds;
   hammerTarget418.anchoredPosition=cutout.center;
   hammerTarget418.sizeDelta=cutout.size*.94f;
   if(hammerLocale418!=GameLocale.Current){
    hammerLocale418=GameLocale.Current;
    hammerCaption418.text=HammerTargetInstructions[Mathf.Clamp(hammerLocale418,0,HammerTargetInstructions.Length-1)];
   }
  }
 }
 // Crisp code-native frame; no small bitmap is enlarged around the target.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class HammerFrame418:MaskableGraphic {
  protected override void OnPopulateMesh(VertexHelper helper){helper.Clear();var r=rectTransform.rect;const float line=3;var color=new Color32(255,205,65,255);void Quad(float x,float y,float w,float h){int n=helper.currentVertCount;helper.AddVert(new Vector3(x,y,0),color,Vector2.zero);helper.AddVert(new Vector3(x+w,y,0),color,Vector2.zero);helper.AddVert(new Vector3(x+w,y+h,0),color,Vector2.zero);helper.AddVert(new Vector3(x,y+h,0),color,Vector2.zero);helper.AddTriangle(n,n+1,n+2);helper.AddTriangle(n,n+2,n+3);}Quad(r.xMin,r.yMin,r.width,line);Quad(r.xMin,r.yMax-line,r.width,line);Quad(r.xMin,r.yMin,line,r.height);Quad(r.xMax-line,r.yMin,line,r.height);}
 }
}
