using System.Linq;
using UnityEngine;
namespace HeartOfTheRain.M46 {
 public sealed partial class BoardPresentation {
  public bool EmeraldBank451, EmeraldSingleSleeve;
  public bool ReferenceEmeraldVisual417;
  struct ReferenceEmeraldPose417 {public bool horizontal,reverse;}
  readonly System.Collections.Generic.Dictionary<int,ReferenceEmeraldPose417> referenceEmeraldPoses417=new System.Collections.Generic.Dictionary<int,ReferenceEmeraldPose417>();
  public bool EmeraldColumns417,EmeraldBars418,EmeraldMixed419,EmeraldVertical421,EmeraldPayload422,EmeraldSlate428,EmeraldReverse440,EmeraldSoilBars444;
  public const float EmeraldChipSeconds417=.80f;
  bool EmeraldColumnBody417(System.Collections.Generic.List<DrawSprite> list,Piece p,Damage hit,float t,float time){
   if(ReferenceEmeraldVisual417)referenceEmeraldPoses417[p.id]=new ReferenceEmeraldPose417{horizontal=p.horizontal,reverse=p.reverse};
   float h=Mathf.Clamp(hit==null||hit.beforeCoverHP>0?p.hp:CrystalHeight(hit.beforeHP,Mathf.Max(0,t)),0,ReferenceEmeraldVisual417?(p.horizontal?columns:rows):p.horizontal?(EmeraldSoilBars444?9:p.reverse?8:7):EmeraldSlate428?7:EmeraldVertical421?11:10);
   float length=h-.37f,direction=p.reverse?-1:1,offset=-.15f+length*.5f;
   float x=p.x+(p.horizontal?direction*offset:0),y=p.y+(p.horizontal?0:direction*offset),angle=p.horizontal?(p.reverse?90:-90):p.reverse?180:0;
   if(length>.001f){
    var rod=Draw(list,"body","emeraldRod417",time,x,y,10);rod.pieceId=p.id;rod.angle=angle;rod.sx=.82f;rod.sy=length;rod.masked=true;
    // A later core hit in the same merged chain must not resurrect the
    // cover stored in the phase's opening snapshot.
    int cover=hit!=null?(t<.12f?hit.beforeCoverHP:hit.afterCoverHP):p.coverHP;
    if((ReferenceEmeraldVisual417||EmeraldMixed419||EmeraldVertical421||EmeraldSlate428||EmeraldSoilBars444)&&cover>0){var shell=Draw(list,"body","emeraldSleeve419",time,x,y,12);shell.pieceId=p.id;shell.sx=.94f;shell.sy=length+.02f;shell.angle=angle;shell.atlas=EmeraldSoilBars444||EmeraldSingleSleeve?2:cover;shell.masked=true;}
   }
   float alpha=hit!=null&&hit.afterHP==0?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.36f,t)):1;
   if(alpha>0){var socket=Draw(list,"body","emeraldBase417",time,p.horizontal?p.x-direction*.19f:p.x,p.horizontal?p.y:p.y-direction*.19f,13);socket.pieceId=p.id;socket.angle=angle;socket.sx=.96f;socket.sy=.56f;socket.alpha=alpha;socket.masked=true;}
   return true;
  }
  void EmeraldChips417(System.Collections.Generic.List<DrawSprite> list,Damage d,float t){
   if(t<.035f||t>=EmeraldChipSeconds417)return;if(ReferenceEmeraldVisual417){ReferenceEmeraldChips417(list,d,t);return;}if(EmeraldBank451){BankChips451(list,d,t);return;}float a=t-.035f;
   if((EmeraldMixed419||EmeraldVertical421||EmeraldSlate428||EmeraldSoilBars444)&&d.beforeCoverHP>0){for(int i=0;i<10;i++){float side=i%2==0?1:-1;float sx=EmeraldSlate428||EmeraldVertical421?d.x+side*.45f*a:d.x-.3f-i*.75f+side*.45f*a,sy=EmeraldSlate428?d.y+.3f+i*(d.beforeHP-.8f)/10:EmeraldVertical421?d.y+(d.y>0?-1:1)*(.3f+i*.98f):d.y+.1f;if(EmeraldSoilBars444){sx=d.x+(d.y==5?-1:1)*(.2f+i*.83f)+side*.45f*a;sy=d.y+.1f;}var shard=Draw(list,"body","emeraldSleeveChip419",t,sx,sy+(1+.2f*(i%3))*a-4.8f*a*a,41,.18f+.02f*(i%3));shard.angle=i*31+a*(170+i*9);shard.red=shard.green=shard.blue=1;shard.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.8f,t));shard.pieceId=d.id;shard.masked=true;}return;}
   float chipY=EmeraldSingleSleeve?d.y-(d.beforeHP-1):d.y;
   bool horizontal=EmeraldBars418||EmeraldMixed419&&d.y<4||EmeraldPayload422&&d.y==4;float direction=EmeraldSoilBars444?(d.y==5?-1:1):EmeraldMixed419||EmeraldReverse440?-1:1;
   for(int i=0;i<5;i++){float sign=i%2==0?-1:1,vx=sign*(.28f+.16f*i),vy=EmeraldVertical421&&d.x==0?-.7f-.19f*(i%3):1.25f+.19f*(i%3);var chip=Draw(list,"body","emeraldChip417",t,d.x+vx*a,chipY+.06f+vy*a-3.8f*a*a,41,.13f+.027f*(i%3));if(horizontal){chip.x=d.x+direction*(.06f+(.70f+.14f*i)*a);chip.y=d.y+(.75f+.16f*(i%3))*a-3.8f*a*a;}if(EmeraldSoilBars444)chip.x=d.x+direction*(d.beforeHP-1)-direction*(.06f+(.70f+.14f*i)*a);chip.pieceId=d.id;chip.angle=sign*(i*37+a*(170+31*i));chip.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,EmeraldChipSeconds417,t));chip.masked=true;}
  }
  void ReferenceEmeraldChips417(System.Collections.Generic.List<DrawSprite> list,Damage d,float t){
   ReferenceEmeraldPose417 pose;
   if(!referenceEmeraldPoses417.TryGetValue(d.id,out pose)){
    var actor=history.SelectMany(entry=>entry.step.before?.pieces??System.Array.Empty<Piece>()).FirstOrDefault(piece=>piece.id==d.id&&piece.family=="emerald"&&piece.IsAnchor);
    if(actor==null)throw new System.InvalidOperationException("Reference pillar effect has no actor pose");
    pose=new ReferenceEmeraldPose417{horizontal=actor.horizontal,reverse=actor.reverse};referenceEmeraldPoses417[d.id]=pose;
   }
   float a=t-.035f,direction=pose.reverse?-1:1;
   bool casing=d.beforeCoverHP>0;
   int count=casing?10:5;
   for(int i=0;i<count;i++){
    float side=i%2==0?-1:1;
    float offset=casing?.12f+(i+.5f)*(d.beforeHP-.45f)/count:d.beforeHP-.75f;
    float x=d.x+(pose.horizontal?direction*offset:0)+side*(casing?.55f:.28f+.12f*i)*a;
    float y=d.y+(pose.horizontal?0:direction*offset)+(casing?1+.2f*(i%3):1.1f+.2f*(i%3))*a-(casing?4.8f:3.8f)*a*a;
    var chip=Draw(list,"body",casing?"emeraldSleeveChip419":"emeraldChip417",t,x,y,41,casing?.18f+.02f*(i%3):.13f+.027f*(i%3));
    chip.angle=side*(i*37+a*(170+31*i));chip.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,EmeraldChipSeconds417,t));chip.pieceId=d.id;chip.masked=true;
   }
  }
 }
}
