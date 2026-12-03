using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace HeartOfTheRain.M46 {
    public sealed partial class BoardPresentation {
        static readonly string[] CrystalBodyKeys={"crystalBase","crystalMiddle","crystalTop"};
        static readonly string[] CrystalDamagedKeys={"crystalBaseDamaged","crystalMiddleDamaged","crystalTopDamaged"};
        public readonly Dictionary<string,Vector2> goalTargets=new Dictionary<string,Vector2>();
        bool AdvancedBody(List<DrawSprite> list,Piece p,BoardStep step,float age,float time){
            if(ReferenceObstacleBody(list,p,step,age,time))return true;
            if(p.family!="crystal"&&p.family!="emerald"&&p.family!="cabinet"&&p.family!="pod"&&p.family!="safe"&&p.family!="laser")return false;
            var hit=ActiveDamage(step,p.id,age);
            float t=hit==null?-1:age-hit.time;
            if(p.family=="safe"){
                if(step!=null&&step.removed.Any(r=>r.piece.id==p.id&&r.cause=="safe_open"&&age>=r.time+.24f))return true;
                bool wide=p.safeWidth>=7,full=p.safeWidth==9,small=p.safeWidth==4;
                var safe=Draw(list,"body",wide?"vaultWideLocked":"safeLocked",time,p.x+(small?1.5f:full?4:wide?3:2),p.y+(small?1.5f:full?2.5f:2),10);
                safe.masked=true;
                if(small){safe.sx=.8f;safe.sy=.8f;}
                if(wide)safe.sy=full?1.2857f:1.0714f;
                if(full)safe.sx=1.2857f;
                if(hit!=null&&t>=0&&t<.24f){float bump=.025f*Mathf.Sin(Mathf.PI*t/.24f);safe.sx+=bump;safe.sy+=bump;}
                return true;
            }
            if(p.family=="emerald"){
                if(ReferenceEmeraldVisual417||EmeraldColumns417&&!p.horizontal||EmeraldBars418&&p.horizontal||EmeraldMixed419||EmeraldVertical421||EmeraldPayload422||EmeraldSlate428)return EmeraldColumnBody417(list,p,hit,t,time);
                float height=hit==null?p.hp:CrystalHeight(hit.beforeHP,t);
                if(height<=.00001f)return true;
                if(p.horizontal){
                    // Level 12's bar retracts from its pointed right end. The
                    // Level 13's mirrored bars retract from their pointed left
                    // end. Each socket stays at its authored anchor.
                    float direction=p.reverse?-1:1;
                    bool cased=p.color==7&&p.hp==4;
                    string shaftKey=cased?"steelMiddle354":p.color==3?"amethystMiddle":"emeraldMiddle",tipKey=cased?"steelTop354":p.color==3?"amethystTop":"emeraldTop";
                    if(height>1.05f){
                        var shaft=Draw(list,"body",shaftKey,time,p.x+direction*(height-1)*.5f,p.y,10);
                        shaft.sx=1.30f;shaft.sy=Mathf.Max(1,height-.8f);shaft.angle=p.reverse?90:-90;shaft.masked=true;
                        if(cased){shaft.red=.80f;shaft.green=.84f;shaft.blue=.90f;}
                    }
                    var tip=Draw(list,"body",tipKey,time,p.x+direction*Mathf.Max(0,height-1),p.y,12);
                    tip.sx=1.30f;tip.angle=p.reverse?90:-90;tip.masked=true;
                    if(cased){tip.red=.80f;tip.green=.84f;tip.blue=.90f;}
                    var socket=Draw(list,"body","emeraldSocket",time,p.x,p.y,13);
                    socket.angle=p.reverse?180:0;socket.masked=true;
                    return true;
                }
                // The vertical-facet shaft stays continuous as sections fall
                // away; the pointed cap covers its upper edge. Model cells
                // remain separate for hits and refill.
                // Color 6 is the Level 19 sealed pillar: a subdued slate shell
                // opens to emerald on its first hit. Color 3 remains amethyst.
                bool sealedSlate=p.color==6&&p.hp==7,steel39=p.color==7&&p.hp==4;
                string verticalBody=steel39?"steelMiddle354":sealedSlate||p.color==3?"amethystMiddle":"emeraldMiddle";
                string verticalCap=steel39?"steelTop354":sealedSlate||p.color==3?"amethystTop":"emeraldTop";
                float verticalDirection=ReferenceChapterTwo&&p.reverse?-1:1;
                if(height>1.05f){
                    var emeraldBody=Draw(list,"body",verticalBody,time,p.x,p.y+verticalDirection*(height-1)*.5f,10);
                    emeraldBody.sx=1.30f;emeraldBody.sy=Mathf.Max(1,height-.8f);emeraldBody.masked=true;
                    if(sealedSlate){emeraldBody.red=.76f;emeraldBody.green=1.28f;emeraldBody.blue=.43f;}
                    if(steel39){emeraldBody.red=.80f;emeraldBody.green=.84f;emeraldBody.blue=.90f;}
                }
                var topCap=Draw(list,"body",verticalCap,time,p.x,p.y+verticalDirection*Mathf.Max(0,height-1),12);
                if(verticalDirection<0)topCap.angle=180;
                topCap.sx=1.30f;topCap.masked=true;
                if(sealedSlate){topCap.red=.76f;topCap.green=1.28f;topCap.blue=.43f;}
                if(steel39){topCap.red=.80f;topCap.green=.84f;topCap.blue=.90f;}
                if(ReferenceChapterTwo){var socket=Draw(list,"body","emeraldSocket",time,p.x,p.y,13);socket.angle=verticalDirection<0?-90:90;socket.masked=true;}
                return true;
            }
            if(p.family=="crystal"){
                float height=hit==null?p.hp:CrystalHeight(hit.beforeHP,t);
                // Each R2 segment owns exactly one board cell. Stretching one
                // old middle atlas frame over the whole column both exposed the
                // old design and made the new facets look undersized.
                int count=Mathf.CeilToInt(Mathf.Max(0,height));
                var keys=hit!=null&&t>=0&&t<.3f?CrystalDamagedKeys:CrystalBodyKeys;
                for(int i=0;i<count;i++){
                    float segmentHeight=Mathf.Clamp01(height-i);
                    if(segmentHeight<=.00001f)continue;
                    string key=keys[i==0?0:i==count-1?2:1];
                    var d=Draw(list,"body",key,time,p.x,p.y-.5f+i+segmentHeight*.5f,10);
                    d.sy=segmentHeight;d.masked=true;
                }
                return true;
            }
            if(p.family=="pod"){
                if(hit!=null&&hit.afterHP==0&&t>=.24f)return true;
                if(hit!=null&&t<.8f){var d=Draw(list,"obstacle",HitKey("pod",hit.beforeHP),t,p.x,p.y,10);d.masked=true;}
                else {var d=Draw(list,"body",BodyHPKey("pod",hit==null?p.hp:hit.afterHP),time,p.x,p.y,10);d.masked=true;}
                return true;
            }
            if(p.family=="laser"){
                if(GuardianSeal442)return GuardianBody442(list,p,hit,t,time);
                if(laserPowerBarriers&&(hit==null||hit.afterHP>0||t<0)){
                    float width=p.x;if(width>0){
                        var ray=Draw(list,"primitive","laserBeam401",time,(p.x-1)*.5f,p.y+.5f,8);ray.sx=width;ray.sy=.055f;ray.red=1;ray.green=.06f;ray.blue=.04f;ray.alpha=.85f;ray.masked=true;
                        var core=Draw(list,"primitive","laserBeam401",time,(p.x-1)*.5f,p.y+.5f,9);core.sx=width;core.sy=.017f;core.red=1;core.green=.76f;core.blue=.60f;core.masked=true;
                    }
                }
                if(hit!=null&&hit.afterHP==0&&t>=.35f)return true;
                int hp=hit==null?p.hp:t<.10f?hit.beforeHP:Mathf.Max(1,hit.afterHP);
                var lockBody=Draw(list,"body",BodyHPKey("laser",hp),time,p.x,p.y+.5f,10);
                lockBody.masked=true;
                if(hit!=null&&t>=0&&t<.28f){
                    float bump=.035f*Mathf.Sin(Mathf.PI*t/.28f);
                    lockBody.sx=1+bump;lockBody.sy=1+bump;
                }
                return true;
            }
            if(CabinetColors431)return ColoredCabinetBody431(list,p,hit,t,time);
            if(hit!=null&&hit.afterHP==0&&t>=.8f)return true;
            DrawSprite body;
            if(hit!=null&&hit.beforeHP==5&&t<.9f)body=Draw(list,"obstacle","cabinet/Cabinet_Open",t,p.x+.5f,p.y+.5f,10);
            else if(hit!=null&&hit.afterHP==0)body=Draw(list,"obstacle","cabinet/Cabinet_Clear",t,p.x+.5f,p.y+.5f,10);
            else body=Draw(list,"body",BodyHPKey("cabinet",hit==null?p.hp:t<.1f?hit.beforeHP:hit.afterHP),time,p.x+.5f,p.y+.5f,10);
            body.masked=true;return true;
        }
        static float CrystalHeight(int before,float t){
            if(t<.1f)return before-.055f*Mathf.Sin(Mathf.PI*t/.1f);
            float u=Mathf.Clamp01((t-.1f)/.1f),h=before-u*u*(3-2*u);
            if(before>1&&t>=.2f&&t<.48f)h-=.045f*Mathf.Sin(Mathf.PI*(t-.2f)/.28f)*Mathf.Exp(-(t-.2f)*9);
            return Mathf.Max(0,h);
        }
        static Vector2 FlightPoint(GoalCollection c,float t,Vector2 target){
            var origin=new Vector2(c.x+c.offsetX,c.y+c.offsetY);
            float duration=c.arrival-c.launch,side=target.x<origin.x?-1:1;
            bool ghost=c.family=="ghost",jewel=c.family=="lockergem",spirit=c.family=="pod"||ghost||jewel;
            float riseTime=jewel?.19f:ghost?.34f:.28f,riseHeight=jewel?.68f:ghost?1.05f:.7f;
            if(spirit&&t<riseTime)return new Vector2(origin.x,origin.y+riseHeight*Ease(t/riseTime));
            float u=Ease(spirit?(t-riseTime)/(duration-riseTime):t/duration),v=1-u;
            if(spirit)origin.y+=riseHeight;
            var a=new Vector2(origin.x+side*(spirit?.9f:1.15f),origin.y+(spirit?2:.85f));
            var b=new Vector2(target.x-side*1.25f,target.y+.8f);
            return new Vector2(v*v*v*origin.x+3*v*v*u*a.x+3*v*u*u*b.x+u*u*u*target.x,v*v*v*origin.y+3*v*v*u*a.y+3*v*u*u*b.y+u*u*u*target.y);
        }
        void CollectionEffects(List<DrawSprite> list,BoardStep step,float time){
            foreach(var c in step.collections){
                float age=time-c.launch,duration=c.arrival-c.launch;if(age<0||age>duration+.25f)continue;
                Vector2 target;if(!goalTargets.TryGetValue(c.family,out target))target=new Vector2((columns-1)*.5f,rows+1.6f);
                if(age>=duration){
                    var d=c.family=="rainlight"?Draw(list,"animation","Obstacle_Rainlight_Collect",age-duration,target.x,target.y,72,.8f):Draw(list,"body","collectionGlint",0,target.x,target.y,72,.55f+.4f*Ease((age-duration)/.25f));
                    d.visualDuration=.25f;d.alpha=1-(age-duration)/.25f;d.uiOverlay=true;continue;
                }
                var pos=FlightPoint(c,age,target);float u=Mathf.Clamp01(age/duration);
                bool ghost=c.family=="ghost",spirit=c.family=="pod"||ghost;
                float scale=ghost?(age<.34f?.75f+.38f*Ease(age/.34f):1.13f-.68f*Ease((age-.34f)/(duration-.34f))):
                    spirit?(age<.28f?.38f+.42f*Ease(age/.28f):.8f-.38f*Ease((age-.28f)/(duration-.28f))):
                    (c.family=="sword"?SwordShelfScale:.55f)*(1+.28f*Mathf.Sin(Mathf.PI*u))*(1-.48f*Mathf.Pow(u,5));
                string bodyKey = c.family == "sword" ? "sword_1" : c.family == "camera" || c.family == "syrupbottle" || c.family == "pumpkin" || c.family == "cistern" || c.family == "millcart" || c.family == "ironseal" ? c.family + "_1" : ghost ? "ghostSpirit325" :
                    spirit ? "waterSpirit" : CabinetColors431 ? "cabinetLight431" : "rainlight";
                if(c.family=="sculpture")bodyKey="sculpture_1";
                else if(c.family=="lockergem"||c.family=="volt"||c.family=="launcher")bodyKey=c.family;
                if(c.family=="lockergem")scale=age<.19f?.27f+.68f*Ease(age/.19f):.95f-.54f*Ease((age-.19f)/(duration-.19f));
                if(c.family=="sculpture")scale=1-.55f*Ease(u);
                if(c.family=="launcher")scale*=.65f;
                var body=Draw(list,"body",bodyKey,0,pos.x,pos.y,70,scale);
                if(CabinetColors431&&c.family=="rainlight"){var tint=CabinetTint431(c.color);body.red=tint.r;body.green=tint.g;body.blue=tint.b;}
                body.uiOverlay=true;body.angle=10*Mathf.Sin(age*10)*Mathf.Sin(Mathf.PI*u);
                for(int i=1;i<=3;i++){float past=age-.07f*i;if(past<0)continue;var pt=FlightPoint(c,past,target);var glint=Draw(list,"body","collectionGlint",0,pt.x,pt.y,69,.18f-.025f*i);glint.alpha=.7f-.13f*i;glint.uiOverlay=true;}
            }
        }
    }
}
