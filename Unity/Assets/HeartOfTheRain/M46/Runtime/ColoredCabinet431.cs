using System;using System.Linq;
namespace HeartOfTheRain.M46 {
 public sealed partial class BoardModel {
  public static int CabinetBit431(int color)=>color==1?1:color==5?2:color==2?4:color==4?8:0;
  public static int CabinetColor431(int slot)=>new[]{1,5,2,4}[slot];
  public static int CabinetLights431(int mask){int n=0;for(int bit=1;bit<=8;bit<<=1)if((mask&bit)!=0)n++;return n;}
  bool HitColoredCabinet431(Piece p,BoardStep step,float time,string activation,bool direct,int color){
   int before=p.hp,mask=p.color,bit=CabinetBit431(color);if(before<5){if(direct&&bit==0)bit=mask&-mask;if((mask&bit)==0)return true;}
   var prior=step.damage.LastOrDefault(d=>d.id==p.id);if(prior!=null)time=Math.Max(time,prior.time+.9f);
   int afterMask=before==5?15:mask&~bit,afterHP=before==5?4:CabinetLights431(afterMask);var members=Pieces.Values.Where(q=>q.ownerId==p.id).ToArray();foreach(var member in members){member.hp=afterHP;member.color=afterMask;}
   step.damage.Add(new Damage{id=p.id,x=p.x,y=p.y,family="cabinet",beforeHP=before,afterHP=afterHP,beforeColor=mask,afterColor=afterMask,time=time,activation=activation});
   if(before<5){int slot=bit==1?0:bit==2?1:bit==4?2:3;GoalDelta("rainlight",-1);step.collections.Add(new GoalCollection{family="rainlight",color=CabinetColor431(slot),x=p.x,y=p.y,offsetX=.5f+(slot%2==0?-.25f:.25f),offsetY=.5f+(slot<2?.16f:-.38f),launch=time+.1f,arrival=time+.82f});}
   if(afterHP==0){foreach(var member in members)Pieces.Remove(Key(member.x,member.y));var removed=p.Copy();removed.hp=before;removed.color=mask;step.removed.Add(new Removed{piece=removed,time=time,cause="obstacle"});}
   step.duration=Math.Max(step.duration,time+1.1f);return true;
  }
 }
}
