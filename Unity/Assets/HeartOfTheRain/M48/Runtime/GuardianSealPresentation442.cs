using System.Collections.Generic;
using UnityEngine;
namespace HeartOfTheRain.M46 {
 public sealed partial class BoardPresentation {
  public System.Func<Cell,bool> GuardianFacingRight;
  // The logical family stays "laser" for saved attempts; only the reviewed
  // Level 30 definition opts into this Murom presentation.
  bool GuardianBody442(List<DrawSprite> list,Piece p,Damage hit,float t,float time){
   if(hit!=null&&hit.afterHP==0&&t>=0)return true;
   if(laserPowerBarriers&&!ConcealedByBlueprint(p,true)){
    bool right=GuardianFacingRight?.Invoke(p)??GuardianRight452;
    float width=right?columns-.5f-p.x:p.x+.5f,center=right?(p.x+columns-.5f)*.5f:(p.x-.5f)*.5f;
    var halo=Draw(list,"primitive","guardianThread442",time,center,p.y+.5f,18);
    halo.sx=width;halo.sy=.10f;halo.red=1;halo.green=.055f;halo.blue=.025f;halo.alpha=.86f+.08f*Mathf.Sin(time*3);halo.masked=true;
    var thread=Draw(list,"primitive","guardianThread442",time,center,p.y+.5f,19);
    thread.sx=width;thread.sy=.028f;thread.red=1;thread.green=.55f;thread.blue=.30f;thread.masked=true;
   }
   int hp=hit==null?p.hp:t<0?hit.beforeHP:Mathf.Max(1,hit.afterHP);
   var body=Draw(list,"body","guardian_"+hp,time,p.x,p.y+.5f,10);body.masked=true;
   var glow=Draw(list,"body","collectionGlint",time,p.x,p.y+.5f,20,.48f);glow.red=1;glow.green=.12f;glow.blue=.035f;glow.alpha=.46f+.08f*Mathf.Sin(time*3);glow.masked=true;
   return true;
  }
  void GuardianBurst442(List<DrawSprite> list,float x,float y,float t,bool final){
   float life=final?.42f:.34f;if(t<0||t>=life)return;
   float u=t/life,radius=(final?.25f:.12f)+(final?1.05f:.62f)*Ease(u);
   for(int i=0;i<20;i++){
    float a=i*Mathf.PI*.1f,b=(i+1)*Mathf.PI*.1f;
    float ax=x+radius*Mathf.Cos(a),ay=y+radius*Mathf.Sin(a),bx=x+radius*Mathf.Cos(b),by=y+radius*Mathf.Sin(b);
    var arc=Draw(list,"primitive","guardianThread442",t,(ax+bx)*.5f,(ay+by)*.5f,43);
    arc.sx=Vector2.Distance(new Vector2(ax,ay),new Vector2(bx,by))+.012f;arc.sy=final?.052f:.038f;arc.angle=(a+b)*.5f*Mathf.Rad2Deg+90;arc.red=1;arc.green=.12f+.32f*(1-u);arc.blue=.045f;arc.alpha=1-Ease(u);arc.masked=true;
   }
   var core=Draw(list,"body","collectionGlint",t,x,y,44,(final?.85f:.58f)+.45f*Ease(u));core.red=1;core.green=.65f;core.blue=.3f;core.alpha=1-Ease(u);core.masked=true;
   for(int i=0;i<6;i++){
    float angle=(i*60+15)*Mathf.Deg2Rad,travel=(final?1.5f:1)*u;
    var spark=Draw(list,"primitive","guardianThread442",t,x+travel*Mathf.Cos(angle),y+travel*Mathf.Sin(angle),44);
    spark.sx=.18f*(1-u)+.04f;spark.sy=.038f;spark.angle=angle*Mathf.Rad2Deg;spark.red=1;spark.green=.35f;spark.blue=.06f;spark.alpha=1-Ease(u);spark.masked=true;
   }
  }
  // A staged absorption, rather than activating the caught power's own VFX.
  void GuardianInterception442(List<DrawSprite> list,LaserInterception hit,float age,BoardStep group){
   if(age<0||age>=.66f)return;
   Piece caught=null;foreach(var r in group.removed)if(r.piece.id==hit.powerId){caught=r.piece;break;}
   if(caught==null&&group.before!=null)foreach(var p in group.before.pieces)if(p.id==hit.powerId){caught=p;break;}
   if(caught!=null&&age<.17f){
    int atlas=PowerAtlas(caught.power);float shrink=Ease(age/.17f);
    var body=Draw(list,"originalPower",Idle(atlas),age,hit.x,hit.y,45,PowerDisplayScale(atlas)*(1-.94f*shrink),atlas);
    SetRefreshSprite(body,GameplayRefreshArt.IdleBody(atlas));
    body.sy*=1-.35f*shrink;body.angle=100*shrink;body.alpha=1-Ease((age-.10f)/.07f);body.masked=true;body.pieceId=hit.powerId;
   }
   float expand=Ease(age/.11f),implode=Ease((age-.13f)/.34f);
   var vortex=Draw(list,"body","guardianAbsorbR2",age,hit.x,hit.y,44,(.65f+2.15f*expand)*(1-.72f*implode));
   vortex.angle=-230*Ease(age/.5f);vortex.alpha=Ease(age/.035f)*(1-Ease((age-.39f)/.27f));vortex.masked=true;
   float burst=age-.11f;
   if(burst>=0&&burst<.36f){
    GuardianBurst442(list,hit.x,hit.y,burst,false);
    var flare=Draw(list,"body","collectionGlint",burst,hit.x,hit.y,46,1.05f+.65f*Ease(burst/.14f));flare.red=1;flare.green=.91f;flare.blue=.63f;flare.alpha=1-Ease((burst-.09f)/.22f);flare.masked=true;
   }
   for(int i=0;i<10;i++){
    float t=age-.12f-.008f*(i%3);if(t<0||t>=.50f)continue;float angle=(i*36+12)*Mathf.Deg2Rad,distance=.20f+2.8f*t;
    float x=hit.x+Mathf.Cos(angle)*distance,y=hit.y+Mathf.Sin(angle)*distance-.7f*t*t;
    var spark=Draw(list,"body","collectionGlint",t,x,y,46,.18f+.08f*(i%2));spark.red=1;spark.green=.55f+.25f*(i%2);spark.blue=.10f;spark.alpha=1-Ease((t-.20f)/.30f);spark.masked=true;
    var tail=Draw(list,"primitive","guardianThread442",t,x-.10f*Mathf.Cos(angle),y-.10f*Mathf.Sin(angle),45);
    tail.sx=.23f*(1-t/.5f);tail.sy=.045f;tail.angle=angle*Mathf.Rad2Deg;tail.red=1;tail.green=.18f;tail.blue=.025f;tail.alpha=spark.alpha;tail.masked=true;
   }
  }
  void GuardianDebris442(List<DrawSprite> list,Damage d,float t){
   if(t<0||t>=1.05f)return;
   if(d.afterHP==0)GuardianBurst442(list,d.x,d.y+.5f,t,true);
   int count=d.afterHP==0?7:3;
   float source=d.afterHP==0?.5f:d.beforeHP==3?1.04f:.02f;
   for(int i=0;i<count;i++){
    float vx=(i-(count-1)*.5f)*.48f,vy=1.6f+(i%3)*.35f;
    var chip=Draw(list,"body","guardianShard442",t,d.x+vx*t,d.y+source+vy*t-5*t*t,42,.65f+(i%3)*.16f);
    chip.angle=(i%2==0?1:-1)*(35+i*13+260*t);chip.alpha=1-Ease((t-.72f)/.33f);chip.masked=true;
   }
  }
 }
}
