using System.Collections.Generic;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47 {
 public enum RamTutorialPhase425 { Hidden, Discover, Explain, Aim }
 public sealed partial class GameplayScreen {
  Rect TutorialBoardScreenBounds(){
   var level=board.Level;
   Vector2 min=view.WorldToScreenPoint(root.TransformPoint(Position(-.5f,-.5f)));
   Vector2 max=view.WorldToScreenPoint(root.TransformPoint(Position(level.columns-.5f,level.rows-.5f)));
   return new Rect(min,max-min);
  }
 }

 public sealed partial class GameplayHUD {
  void LayoutLineTutorialCard(RamTutorialPhase425 phase,Rect board,Rect target,RectTransform card,RectTransform icon,Text title,Text body){
   bool discover=phase==RamTutorialPhase425.Discover,aim=phase==RamTutorialPhase425.Aim;
   float scale=canvas.scaleFactor;
   var size=aim?new Vector2(600,76):new Vector2(600,discover?146:190);
   var center=discover?Screen.safeArea.center:new Vector2(Screen.safeArea.center.x,Screen.safeArea.yMax-335*scale);
   if(aim){
    float top=ScreenBounds425(header).yMin,bottom=ScreenBounds425(bar).yMax;
    float inset=(size.y*.5f+6)*scale;
    center.y=top-target.yMax>=target.yMin-bottom?
     Mathf.Min(top-inset,board.yMax+inset):Mathf.Max(bottom+inset,board.yMin-inset);
   }
   RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)card.parent,center,null,out var local);
   card.localPosition=local;
   card.sizeDelta=size;
   icon.gameObject.SetActive(!discover && !aim);
   icon.anchoredPosition=new Vector2(-205,0);
   title.gameObject.SetActive(!aim);
   title.rectTransform.anchoredPosition=discover?Vector2.zero:new Vector2(80,53);
   title.rectTransform.sizeDelta=discover?new Vector2(560,112):new Vector2(350,58);
   body.gameObject.SetActive(!discover);
   body.rectTransform.anchoredPosition=aim?Vector2.zero:new Vector2(80,-28);
   body.rectTransform.sizeDelta=aim?new Vector2(570,68):new Vector2(350,102);
  }
 }

 [RequireComponent(typeof(CanvasRenderer))]
 public class BoosterBoardShade:MaskableGraphic {
  LevelData level;
  Rect boardBounds;
  RectInt targetCells;
  public bool HasBoardMask=>level!=null;
  public Rect TargetBounds {get;private set;}
  public Rect TargetScreenBounds {
   get {
    Vector2 min=rectTransform.TransformPoint(TargetBounds.min),max=rectTransform.TransformPoint(TargetBounds.max);
    return new Rect(min,max-min);
   }
  }

  public void SetBoardMask(LevelData definition,Rect bounds,RectInt targets){
   if(level==definition && (level==null || boardBounds==bounds && targetCells.Equals(targets)))return;
   level=definition;
   boardBounds=bounds;
   targetCells=targets;
   TargetBounds=default;
   if(level!=null && targets.width>0 && targets.height>0){
    foreach(var cell in level.activeCells){
     if(!targets.Contains(new Vector2Int(cell.x,cell.y)))continue;
     var tile=CellRect(cell.x,cell.y);
     TargetBounds=TargetBounds.width==0?tile:Rect.MinMaxRect(
      Mathf.Min(TargetBounds.xMin,tile.xMin),Mathf.Min(TargetBounds.yMin,tile.yMin),
      Mathf.Max(TargetBounds.xMax,tile.xMax),Mathf.Max(TargetBounds.yMax,tile.yMax));
    }
   }
   SetVerticesDirty();
  }
  Rect CellRect(int x,int y){
   float width=boardBounds.width/level.columns,height=boardBounds.height/level.rows;
   return new Rect(boardBounds.xMin+x*width,boardBounds.yMin+y*height,width,height);
  }
  protected bool IsTarget(Vector2 local){
   if(!TargetBounds.Contains(local))return false;
   int x=Mathf.FloorToInt((local.x-boardBounds.xMin)*level.columns/boardBounds.width);
   int y=Mathf.FloorToInt((local.y-boardBounds.yMin)*level.rows/boardBounds.height);
   foreach(var cell in level.activeCells)if(cell.x==x && cell.y==y)return true;
   return false;
  }
  public bool AllowsBoardTarget(Vector2 screen){
   return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,null,out var local) && IsTarget(local);
  }
  protected override void OnPopulateMesh(VertexHelper mesh){
   mesh.Clear();
   if(level==null)return;
   foreach(var cell in level.activeCells){
    if(!targetCells.Contains(new Vector2Int(cell.x,cell.y)))Quad(mesh,CellRect(cell.x,cell.y),color);
   }
  }
  internal static void Quad(VertexHelper h,Rect r,Color c){int n=h.currentVertCount;h.AddVert(new Vector3(r.xMin,r.yMin),c,Vector2.zero);h.AddVert(new Vector3(r.xMax,r.yMin),c,Vector2.zero);h.AddVert(new Vector3(r.xMax,r.yMax),c,Vector2.zero);h.AddVert(new Vector3(r.xMin,r.yMax),c,Vector2.zero);h.AddTriangle(n,n+1,n+2);h.AddTriangle(n,n+2,n+3);}
 }

 // The gesture holes pass input. An observation can also stay visible while
 // the shade still catches input there. Board aiming only shades playable cells.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class RamSpotlight425:BoosterBoardShade,ICanvasRaycastFilter {
  Rect first,second,settings,observation;bool secondActive,inputOnly;
  public void Set(Rect primary,Rect extra,bool useExtra,Rect settingsPass,bool shieldOnly=false,Rect observed=default){
   if(first==primary && second==extra && secondActive==useExtra && settings==settingsPass && inputOnly==shieldOnly && observation==observed)return;
   first=primary;second=extra;secondActive=useExtra;settings=settingsPass;inputOnly=shieldOnly;observation=observed;
   if(inputOnly)canvasRenderer.cullTransparentMesh=false;
   SetVerticesDirty();
  }
  public bool IsRaycastLocationValid(Vector2 screen,Camera camera){
   RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,camera,out var local);
   bool action=HasBoardMask && TargetBounds.width>0?IsTarget(local):first.Contains(local);
   return !action && !(secondActive && second.Contains(local)) && !settings.Contains(local);
  }
  public static List<Rect> PaintedRects(Rect full,Rect primary,Rect extra,bool useExtra,Rect observed=default){
   bool showObserved=observed.width>0 && observed.height>0;
   var xs=new List<float>{full.xMin,full.xMax};
   var ys=new List<float>{full.yMin,full.yMax};
   void AddEdges(Rect hole){
    xs.Add(Mathf.Clamp(hole.xMin,full.xMin,full.xMax));
    xs.Add(Mathf.Clamp(hole.xMax,full.xMin,full.xMax));
    ys.Add(Mathf.Clamp(hole.yMin,full.yMin,full.yMax));
    ys.Add(Mathf.Clamp(hole.yMax,full.yMin,full.yMax));
   }
   AddEdges(primary);
   if(useExtra)AddEdges(extra);
   if(showObserved)AddEdges(observed);
   xs.Sort();ys.Sort();
   var pieces=new List<Rect>();
   for(int x=0;x<xs.Count-1;x++)for(int y=0;y<ys.Count-1;y++){
    var r=Rect.MinMaxRect(xs[x],ys[y],xs[x+1],ys[y+1]);
    var center=r.center;
    if(r.width<=0 || r.height<=0 || primary.Contains(center) || useExtra && extra.Contains(center) ||
       showObserved && observed.Contains(center))continue;
    pieces.Add(r);
   }
   return pieces;
  }
  protected override void OnPopulateMesh(VertexHelper h){
   // The selected panel supplies the black backdrop during the explanation.
   // Keep this graphic available to the existing tutorial raycast filter.
   if(inputOnly){h.Clear();Quad(h,rectTransform.rect,Color.clear);return;}
   if(HasBoardMask){base.OnPopulateMesh(h);return;}
   h.Clear();foreach(var r in PaintedRects(rectTransform.rect,first,second,secondActive,observation))Quad(h,r,color);
  }
 }
 // Full-size cream/gold game card; no small bitmap is stretched.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class RamTutorialCard425:MaskableGraphic {
  public bool isFreeBadge;
  static void Rounded(VertexHelper h,Rect r,float radius,Color c){int center=h.currentVertCount;h.AddVert(r.center,c,Vector2.zero);int count=0;for(int corner=0;corner<4;corner++){float x=corner==0||corner==3?r.xMax-radius:r.xMin+radius,y=corner<2?r.yMax-radius:r.yMin+radius;for(int segment=0;segment<=8;segment++){float a=(corner*90+segment*90f/8)*Mathf.Deg2Rad;h.AddVert(new Vector3(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a)),c,Vector2.zero);count++;}}for(int i=0;i<count;i++)h.AddTriangle(center,center+1+i,center+1+(i+1)%count);}
  protected override void OnPopulateMesh(VertexHelper h){h.Clear();var r=rectTransform.rect;var shadow=r;shadow.y-=6;Rounded(h,shadow,20,new Color32(4,31,49,220));Rounded(h,r,20,new Color32(232,187,83,255));r.xMin+=3;r.xMax-=3;r.yMin+=3;r.yMax-=3;Rounded(h,r,17,isFreeBadge?new Color32(18,105,161,255):new Color32(255,249,227,255));}
 }
}
