using System.Collections.Generic;
namespace HeartOfTheRain.M46 {
    public sealed partial class BoardModel {
        // A bed occupies its destination cell, but tiles can travel behind it.
        // Spirit Boxes remain fixed vertical stops; the diagonal pass supplies
        // their lower lanes. Only authored board-top spawns create new IDs.
        void SpiritVerticalGravity439(TurnResult result,HashSet<int> dirty){
            BoardStep step=null;
            bool Barrier(Piece p)=>p!=null&&!CanFall(p)&&p.family!="violet";
            for(int x=0;x<Level.columns;x++){
                int y=0;
                while(y<Level.rows){
                    if(!Inside(x,y)||Barrier(At(x,y))){y++;continue;}
                    var slots=new List<int>();var pieces=new List<Piece>();
                    while(y<Level.rows&&Inside(x,y)&&!Barrier(At(x,y))){
                        var p=At(x,y);if(p==null||CanFall(p)){slots.Add(y);if(p!=null)pieces.Add(p);}y++;
                    }
                    int top=y-1;
                    bool refill=top==Level.rows-1&&Spawns.Contains(Key(x,top));
                    bool changes=refill&&pieces.Count<slots.Count;
                    for(int i=0;i<pieces.Count;i++)if(pieces[i].y!=slots[i])changes=true;
                    if(!changes)continue;
                    if(step==null)step=Start("gravity",.62f,Level.FloorRevealedByEmerald?"Top-fed Violet lanes":
                        Level.eggBedTransportVersion455==1?"Top-fed covered grass lanes":"Top-fed Spirit Box lanes");
                    foreach(var p in pieces)Pieces.Remove(Key(x,p.y));
                    int target=0;
                    foreach(var p in pieces){
                        int from=p.y,dest=slots[target++];p.y=dest;Pieces.Add(Key(x,dest),p);
                        if(from!=dest){step.motion.Add(new Motion{id=p.id,fromX=x,fromY=from,toX=x,toY=dest});dirty.Add(p.id);}
                    }
                    if(refill)for(int offset=0;target<slots.Count;target++,offset++){
                        int dest=slots[target];var p=new Piece{id=nextId++,x=x,y=dest,family="gem",color=NewColor()};Pieces.Add(Key(x,dest),p);
                        step.motion.Add(new Motion{id=p.id,fromX=x,fromY=Level.rows+offset,toX=x,toY=dest,spawned=true});dirty.Add(p.id);
                    }
                }
            }
            if(step!=null)Finish(step,result);
        }
    }
}
