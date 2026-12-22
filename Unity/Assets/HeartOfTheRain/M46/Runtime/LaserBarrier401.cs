using System;
namespace HeartOfTheRain.M46 {
    public sealed partial class BoardModel {
        // The observed beam lies between the laser's two occupied rows. A
        // falling power vanishes at the swept crossing, without activating.
        bool InterceptFallingPower(Piece power,float fromX,float fromY,float toX,float toY,BoardStep step){
            if(!Level.laserPowerBarriers||power.family!="power"||fromY<=toY)return false;
            Piece first=null;float pointX=0,pointY=float.NegativeInfinity;
            foreach(var laser in Pieces.Values){
                if(laser.family!="laser"||!laser.IsAnchor||laser.hp<=0||UnderBlueprint(laser))continue;
                float ray=laser.y+.5f;if(fromY<=ray||toY>=ray||ray<=pointY)continue;
                float x=fromX+(toX-fromX)*(fromY-ray)/(fromY-toY);
                if(Level.GuardianFacesRight(laser)?x<=laser.x+.5f:x>=laser.x-.5f)continue;
                first=laser;pointX=x;pointY=ray;
            }
            if(first==null)return false;
            if(step==null)throw new InvalidOperationException("Laser crossing requires a gravity step");
            step.motion.Add(new Motion{id=power.id,fromX=fromX,fromY=fromY,toX=pointX,toY=pointY});
            step.removed.Add(new Removed{piece=power.Copy(),cause="laser_intercept"});
            step.laserInterceptions.Add(new LaserInterception{powerId=power.id,laserId=first.id,x=pointX,y=pointY});
            return true;
        }
    }
}
