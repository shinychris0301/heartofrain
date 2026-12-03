using System;
using System.Linq;

namespace HeartOfTheRain.M46 {
    public sealed partial class BoardModel {
        void ConsumeTurtlePower(Piece item,Piece actor,BoardStep step,float time,string rollSource){
            if(!TurtleRollEnabled||item.family!="power")throw new InvalidOperationException("Invalid Turtle power-item contact");
            var request=pending.FirstOrDefault(activation=>activation.originId==item.id);
            bool alreadyQueued=request!=null;
            if(request==null){
                if(!queued.Add(item.id))throw new InvalidOperationException("A live consumed power has no queued activation owner");
                request=new Activation{kind=item.power,originId=item.id,triggerTime=time,triggerOriginId=actor.id};
                pending.Enqueue(request);
            }
            var contact=new TurtlePowerContact{actorId=actor.id,itemId=item.id,power=item.power,x=item.x,y=item.y,
                time=time,rollSourceId=rollSource,alreadyQueued=alreadyQueued};
            // Freeze existing targeting at the crossing. This immutable input
            // and plan survive consumption and any later occupant of the cell.
            request.consumedSource=item.Copy();request.turtleContact=contact;
            request.consumedInput=new LiveBoardInput(this,request.consumedSource,null,protectedSwapBirths);
            request.consumedPlan=LivePowerPlan.Build(this,request,request.consumedInput);
            step.turtlePowerContacts.Add(contact);
            RemoveGem(item,step,time,"turtle_power");
        }
    }
}
