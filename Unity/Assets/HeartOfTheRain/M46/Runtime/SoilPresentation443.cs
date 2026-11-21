using System.Collections.Generic;
using UnityEngine;
namespace HeartOfTheRain.M46 {
 public sealed partial class BoardPresentation {
  void SoilCrumbs443(List<DrawSprite> list,BoardStep step,float age){
   foreach(var clear in step.floorChanges){float t=age-clear.time;if(t<0||t>=.8f)continue;
    for(int i=0;i<4;i++){
     float vx=(i-1.5f)*.45f,vy=1.45f+.25f*(i%2);
     var chip=Draw(list,"primitive","soilCrumb443",t,clear.x+vx*t,clear.y+.1f+vy*t-4.8f*t*t,41,.10f+.025f*(i%3));
     chip.angle=25*i+(i%2==0?1:-1)*210*t;chip.red=.65f+.06f*(i%2);chip.green=.34f;chip.blue=.14f;chip.alpha=1-Ease((t-.52f)/.28f);chip.masked=true;
    }
   }
  }
 }
}
