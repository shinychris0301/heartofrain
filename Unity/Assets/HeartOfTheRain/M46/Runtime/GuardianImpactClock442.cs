using System;
using System.Collections.Generic;
using System.Linq;
namespace HeartOfTheRain.M46 {
 // Presentation clock only. No model, RNG, inventory or receipt writes.
 // Stop just before contact so the falling actor remains at the thread.
 public sealed class GuardianImpactClock442 {
  BoardStep step;float remaining;readonly List<float> events=new List<float>();int next;
  public int Pauses {get;private set;}public bool Holding=>remaining>0;
  public float Filter(BoardStep current,float age,float advance){
   if(!ReferenceEquals(step,current)){step=current;remaining=0;next=0;events.Clear();if(current!=null){var contacts=current.laserInterceptions.Select(h=>h.time).Concat(current.damage.Where(d=>d.family=="laser"&&d.afterHP==0).Select(d=>d.time)).OrderBy(t=>t);foreach(float t in contacts)if(events.Count==0||t-events[events.Count-1]>.08f)events.Add(Math.Max(0,t-.004f));}}
   if(current==null||advance<=0)return advance;
   if(remaining>0){remaining=Math.Max(0,remaining-advance);return 0;}
   while(next<events.Count&&events[next]<age-.0001f)next++;
   if(next<events.Count&&age+advance>=events[next]){float allowed=Math.Max(0,events[next++]-age);remaining=.12f;Pauses++;return allowed;}
   return advance;
  }
 }
}
