using HeartOfTheRain.App.Localization;
using UnityEngine;
using UnityEngine.UI;
namespace HeartOfTheRain.M47 {
 public sealed partial class GameplayScreen {
  void UpdateOpeningHammer418(){if(hud==null||board==null)return;bool visible=board.OpeningHammerPending&&CanAct;Vector2 point=Vector2.zero;float pixels=0;if(visible){var at=root.TransformPoint(Position(board.Level.freeOpeningHammerX,board.Level.freeOpeningHammerY));point=view.WorldToScreenPoint(at);pixels=view.pixelHeight/(2*view.orthographicSize);}hud.SetOpeningHammerGuide418(visible,point,pixels);}
 }
 public sealed partial class GameplayHUD {
  RectTransform hammerGuide418;Text hammerCaption418;int hammerLocale418=-1;
  public bool OpeningHammerGuideVisible418=>hammerGuide418&&hammerGuide418.gameObject.activeSelf;
  public void SetOpeningHammerGuide418(bool visible,Vector2 screen,float cellPixels){
   if(!safe||!visible&&!hammerGuide418)return;if(!hammerGuide418){var node=GO("Free opening Hammer guide",safe);hammerGuide418=(RectTransform)node.transform;hammerGuide418.anchorMin=hammerGuide418.anchorMax=Vector2.zero;hammerGuide418.pivot=new Vector2(.5f,.5f);var frame=node.AddComponent<HammerFrame418>();frame.raycastTarget=false;
    var caption=GO("Free Hammer instruction",node.transform);var rect=(RectTransform)caption.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(600,74);rect.anchoredPosition=new Vector2(0,106);hammerCaption418=caption.AddComponent<Text>();hammerCaption418.font=assets.bold;hammerCaption418.fontSize=25;hammerCaption418.alignment=TextAnchor.MiddleCenter;hammerCaption418.color=new Color32(255,252,232,255);hammerCaption418.raycastTarget=false;var outline=caption.AddComponent<Outline>();outline.effectColor=new Color32(13,49,65,255);outline.effectDistance=new Vector2(1,-1);
    var arrow=GO("Tap target pointer",node.transform);var ar=(RectTransform)arrow.transform;ar.anchorMin=ar.anchorMax=new Vector2(.5f,.5f);ar.sizeDelta=new Vector2(48,40);ar.anchoredPosition=new Vector2(0,58);var text=arrow.AddComponent<Text>();text.font=assets.bold;text.fontSize=32;text.text="▼";text.color=new Color32(255,209,74,255);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
   }
   if(hammerGuide418.gameObject.activeSelf!=visible)hammerGuide418.gameObject.SetActive(visible);if(!visible)return;Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,screen,null,out local);hammerGuide418.localPosition=new Vector3(local.x,local.y,0);hammerGuide418.sizeDelta=Vector2.one*(cellPixels/canvas.scaleFactor*.94f);
   if(hammerLocale418!=GameLocale.Current){hammerLocale418=GameLocale.Current;var labels=new[]{"Free Hammer\nTap the highlighted crate","Martillo gratis\nToca la caja resaltada","Marteau gratuit\nTouchez la caisse indiquée","Kostenloser Hammer\nTippe auf die markierte Kiste","Бесплатный молоток\nКоснитесь выделенного ящика"};hammerCaption418.text=labels[Mathf.Clamp(hammerLocale418,0,4)];}
  }
 }
 // Crisp code-native frame; no small bitmap is enlarged around the target.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class HammerFrame418:MaskableGraphic {
  protected override void OnPopulateMesh(VertexHelper helper){helper.Clear();var r=rectTransform.rect;const float line=3;var color=new Color32(255,205,65,255);void Quad(float x,float y,float w,float h){int n=helper.currentVertCount;helper.AddVert(new Vector3(x,y,0),color,Vector2.zero);helper.AddVert(new Vector3(x+w,y,0),color,Vector2.zero);helper.AddVert(new Vector3(x+w,y+h,0),color,Vector2.zero);helper.AddVert(new Vector3(x,y+h,0),color,Vector2.zero);helper.AddTriangle(n,n+1,n+2);helper.AddTriangle(n,n+2,n+3);}Quad(r.xMin,r.yMin,r.width,line);Quad(r.xMin,r.yMax-line,r.width,line);Quad(r.xMin,r.yMin,line,r.height);Quad(r.xMax-line,r.yMin,line,r.height);}
 }
}
