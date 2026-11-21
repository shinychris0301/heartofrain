using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47 {
 public enum RamTutorialPhase425 { Hidden, Discover, Explain, Aim }
 // Rendering and input use the same holes. Partitioning handles overlapping
 // spotlights without double-darkening their intersection.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class RamSpotlight425:MaskableGraphic,ICanvasRaycastFilter {
  Rect first,second,settings;bool secondActive;
  public void Set(Rect primary,Rect extra,bool useExtra,Rect settingsPass){if(first==primary&&second==extra&&secondActive==useExtra&&settings==settingsPass)return;first=primary;second=extra;secondActive=useExtra;settings=settingsPass;SetVerticesDirty();}
  public bool IsRaycastLocationValid(Vector2 screen,Camera camera){Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,camera,out local);return !first.Contains(local)&&!(secondActive&&second.Contains(local))&&!settings.Contains(local);}
  public static List<Rect> PaintedRects(Rect full,Rect primary,Rect extra,bool useExtra){
   var xs=new List<float>{full.xMin,full.xMax};var ys=new List<float>{full.yMin,full.yMax};foreach(var hole in useExtra?new[]{primary,extra}:new[]{primary}){xs.Add(Mathf.Clamp(hole.xMin,full.xMin,full.xMax));xs.Add(Mathf.Clamp(hole.xMax,full.xMin,full.xMax));ys.Add(Mathf.Clamp(hole.yMin,full.yMin,full.yMax));ys.Add(Mathf.Clamp(hole.yMax,full.yMin,full.yMax));}xs.Sort();ys.Sort();var pieces=new List<Rect>();for(int x=0;x<xs.Count-1;x++)for(int y=0;y<ys.Count-1;y++){var r=Rect.MinMaxRect(xs[x],ys[y],xs[x+1],ys[y+1]);if(r.width<=0||r.height<=0||primary.Contains(r.center)||useExtra&&extra.Contains(r.center))continue;pieces.Add(r);}return pieces;
  }
  protected override void OnPopulateMesh(VertexHelper h){h.Clear();foreach(var r in PaintedRects(rectTransform.rect,first,second,secondActive))Quad(h,r,color);}
  internal static void Quad(VertexHelper h,Rect r,Color c){int n=h.currentVertCount;h.AddVert(new Vector3(r.xMin,r.yMin),c,Vector2.zero);h.AddVert(new Vector3(r.xMax,r.yMin),c,Vector2.zero);h.AddVert(new Vector3(r.xMax,r.yMax),c,Vector2.zero);h.AddVert(new Vector3(r.xMin,r.yMax),c,Vector2.zero);h.AddTriangle(n,n+1,n+2);h.AddTriangle(n,n+2,n+3);}
 }
 // Full-size cream/gold game card; no small bitmap is stretched.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class RamTutorialCard425:MaskableGraphic {
  public bool isFreeBadge;
  static void Rounded(VertexHelper h,Rect r,float radius,Color c){int center=h.currentVertCount;h.AddVert(r.center,c,Vector2.zero);int count=0;for(int corner=0;corner<4;corner++){float x=corner==0||corner==3?r.xMax-radius:r.xMin+radius,y=corner<2?r.yMax-radius:r.yMin+radius;for(int segment=0;segment<=8;segment++){float a=(corner*90+segment*90f/8)*Mathf.Deg2Rad;h.AddVert(new Vector3(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a)),c,Vector2.zero);count++;}}for(int i=0;i<count;i++)h.AddTriangle(center,center+1+i,center+1+(i+1)%count);}
  protected override void OnPopulateMesh(VertexHelper h){h.Clear();var r=rectTransform.rect;var shadow=r;shadow.y-=6;Rounded(h,shadow,20,new Color32(4,31,49,220));Rounded(h,r,20,new Color32(232,187,83,255));r.xMin+=3;r.xMax-=3;r.yMin+=3;r.yMax-=3;Rounded(h,r,17,isFreeBadge?new Color32(18,105,161,255):new Color32(255,249,227,255));}
 }
}
