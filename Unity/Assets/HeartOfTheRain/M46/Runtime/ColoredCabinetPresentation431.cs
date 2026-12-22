using System.Collections.Generic;using UnityEngine;
namespace HeartOfTheRain.M46 {
 public sealed partial class BoardPresentation {
  public static Color CabinetTint431(int color)=>color==1?new Color(.26f,.92f,.18f):color==2?new Color(1,.14f,.15f):color==4?new Color(1,.78f,.08f):new Color(.10f,.64f,1);
  bool ColoredCabinetBody431(List<DrawSprite> list,Piece p,Damage hit,float age,float clock){
   if(hit!=null&&hit.afterHP==0&&age>=.8f)return true;
   int hp=hit==null?p.hp:age<.1f?hit.beforeHP:hit.afterHP,mask=hit==null?p.color:age<.1f?hit.beforeColor:hit.afterColor;bool opening=hit!=null&&hit.beforeHP==5;float open=opening?Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.38f)):hp<5?1:0;
   float alpha=hit!=null&&hit.afterHP==0?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.8f,age)):1;
   if(open<1){var closed=Draw(list,"body","cabinetClosed431",clock,p.x+.5f,p.y+.5f,10);closed.pieceId=p.id;closed.alpha=1-open;closed.masked=true;}
   if(open>0){var frame=Draw(list,"body","cabinetFrame431",clock,p.x+.5f,p.y+.5f,10);frame.pieceId=p.id;frame.alpha=open*alpha;frame.masked=true;
    for(int slot=0;slot<4;slot++)if((mask&(1<<slot))!=0){var lamp=Draw(list,"body","cabinetLight431",clock,p.x+.5f+(slot%2==0?-.25f:.25f),p.y+.5f+(slot<2?.16f:-.38f),12);lamp.pieceId=p.id;lamp.atlas=slot;lamp.masked=true;lamp.alpha=open*alpha;var tint=CabinetTint431(BoardModel.CabinetSlotColor(mask,slot));lamp.red=tint.r;lamp.green=tint.g;lamp.blue=tint.b;}
   }return true;
  }
 }
}
