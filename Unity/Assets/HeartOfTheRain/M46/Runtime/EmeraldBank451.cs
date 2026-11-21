using System.Collections.Generic;
using UnityEngine;
namespace HeartOfTheRain.M46 {
 public sealed partial class BoardPresentation {
  // Fixed authored anchors: four opposing horizontal rods at rows4/5 and
  // nine upward rods at row0. Emit shards along the actual length, not a
  // reused eight-cell or vertical-only trajectory.
  void BankChips451(List<DrawSprite> list,Damage d,float t){
   float a=t-.035f;bool horizontal=d.y>=4;float direction=horizontal&&d.x==8?-1:1;
   if(d.beforeCoverHP>0){for(int i=0;i<10;i++){float offset=.12f+(i+.5f)*(d.beforeHP-.45f)/10,side=i%2==0?-1:1;var chip=Draw(list,"body","emeraldSleeveChip419",t,d.x+(horizontal?direction*offset:0)+side*.55f*a,d.y+(horizontal?0:offset)+(1+.2f*(i%3))*a-4.8f*a*a,41,.18f+.02f*(i%3));chip.angle=i*31+a*(170+i*9);chip.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.8f,t));chip.pieceId=d.id;chip.masked=true;}return;}
   for(int i=0;i<5;i++){float side=i%2==0?-1:1,tip=d.beforeHP-.75f;var chip=Draw(list,"body","emeraldChip417",t,d.x+(horizontal?direction*tip:0)+side*(.28f+.12f*i)*a,d.y+(horizontal?0:tip)+(1.1f+.2f*(i%3))*a-3.8f*a*a,41,.13f+.027f*(i%3));chip.angle=side*(i*37+a*(170+31*i));chip.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,EmeraldChipSeconds417,t));chip.pieceId=d.id;chip.masked=true;}
  }
 }
}
