using System;
using System.Linq;
using System.Collections.Generic;
namespace HeartOfTheRain.M46 {
    public sealed partial class BoardModel {
        public static string GoalFamily(Piece p)=>p.family=="cabinet"?"rainlight":p.family=="safe"?"coin":p.family=="ghostbox"?"ghost":p.family;
        // Ghost boxes are shared emitters. Their collection quota is authored
        // separately; one visible box is not one remaining ghost.
        public static int GoalUnits(Piece p)=>p.family=="ghostbox"?0:p.family=="cabinet"?Math.Min(4,p.hp):p.family=="safe"?SafeCoins(p.safeCoinCount):1;
        static int SafeCoins(int configured)=>configured==0?25:configured;
        static int SafeWidth(int configured)=>configured==0?5:configured;
        static int SafeHeight(int width)=>width==4?4:width==9?6:5;
        static int SafeStartHP(int width)=>width==4?12:width==9?10:20;
        void AddObstacle(ObstacleCell o){
            if(o.family=="crystal"&&(o.hp<5||o.hp>9))throw new ArgumentException("Storm Crystal must start with 5–9 segments");
            if(o.family=="emerald"&&!(o.horizontal?(o.hp==5||o.hp==7||o.hp==8||(o.hp==4||o.hp==6)&&Level.globalLevel==28||(o.hp==4||o.hp==3&&Level.emeraldBankVersion451==1)&&Level.globalLevel==39||o.hp==9&&Level.globalLevel==32):(o.hp==4||o.hp==7||o.hp==10||o.hp==11||(o.hp==8||o.hp==9)&&Level.globalLevel==26||o.hp==5&&Level.globalLevel==37)))throw new ArgumentException("Emerald footprint length differs from its authored orientation");
            if(o.horizontal&&o.family!="emerald")throw new ArgumentException("Only an Emerald bar may be horizontal");
            if(o.reverse&&(o.family!="emerald"||!o.horizontal&&!(Level.FloorRevealedByEmerald||Level.globalLevel==14&&Level.emeraldSleeveLayers==2&&o.x==0&&o.y==10&&o.hp==11)))throw new ArgumentException("Unsupported reversed Emerald orientation");
            if(o.family=="cabinet"&&(o.hp<1||o.hp>5))throw new ArgumentException("Cabinet stage must be 1–5");
            if(o.family=="laser"&&o.hp!=3)throw new ArgumentException("Laser must begin with three power-up hits remaining");
            if(o.family=="pod"&&(o.hp<1||o.hp>3))throw new ArgumentException("Pod stage must be 1–3");
            if(o.family=="ghostbox"&&o.hp!=1)throw new ArgumentException("Ghost box must be an intact single-cell emitter");
            int safeWidth=SafeWidth(o.safeWidth);
            if(o.family=="safe"&&(o.hp!=(safeWidth==4&&Level.globalLevel==50?10:SafeStartHP(safeWidth))||
                o.color!=(Level.safeLockVersion==2?5:Level.safeLockVersion==1?4:safeWidth==4&&Level.globalLevel==50?2:safeWidth==4?4:2)))
                throw new ArgumentException("Safe must begin in its authored first phase");
            int smallSafeCoins=Level.globalLevel==50?12:8;
            if(o.safeCoinCount<0||o.safeCoinCount>(safeWidth==4?smallSafeCoins:safeWidth==9?35:25)||(o.family!="safe"&&o.safeCoinCount!=0))throw new ArgumentException("Invalid Safe coin count");
            if(o.safeWidth<0||o.family=="safe"&&(safeWidth!=4&&safeWidth!=5&&safeWidth!=7&&safeWidth!=9)||o.family!="safe"&&o.safeWidth!=0)
                throw new ArgumentException("Invalid Safe width");
            if(o.family=="safe"&&safeWidth==4&&(o.safeRevealEmeralds||
                (Level.globalLevel==25?(o.safeCoinCount!=8||
                    Level.goals.Count(g=>g.family=="coin"&&g.count==8)!=1||
                    Level.goals.Count(g=>g.family=="rainlight"&&g.count==8)!=1):
                 Level.globalLevel==50?(o.safeCoinCount!=12||
                    Level.goals.Count(g=>g.family=="coin"&&g.count==12)!=1||
                    Level.goals.Count(g=>g.family=="rainlight"&&g.count==4)!=1):true)))
                throw new ArgumentException("Four-column Safe requires its authored coins and cabinet payload");
            if(o.family=="safe"&&safeWidth==9){
                var ghosts=Level.safeRevealGhostCells;
                if(SafeCoins(o.safeCoinCount)!=35||o.safeRevealEmeralds||ghosts==null||ghosts.Length!=19||
                   ghosts.Any(c=>c==null||c.x<o.x||c.x>=o.x+9||c.y<o.y||c.y>=o.y+6)||
                   ghosts.Select(c=>Key(c.x,c.y)).Distinct().Count()!=19)
                    throw new ArgumentException("Nine-column Safe requires 35 coins and 19 distinct deferred Spirit Boxes");
            }
            if(o.family=="safe"&&SafeWidth(o.safeWidth)==7&&!o.safeRevealEmeralds)
                throw new ArgumentException("A seven-column Safe requires its authored reveal");
            if(o.safeRevealEmeralds&&(o.family!="safe"||SafeWidth(o.safeWidth)!=7||SafeCoins(o.safeCoinCount)!=20))
                throw new ArgumentException("A seven-column Safe must reveal its authored 20 coins with Emeralds");
            var p=new Piece{x=o.x,y=o.y,hp=o.hp,color=o.family=="cabinet"&&Level.cabinetColorVersion==1?15:o.color,family=o.family,horizontal=o.horizontal,reverse=o.reverse,safeCoinCount=o.safeCoinCount,safeWidth=o.safeWidth,safeRevealEmeralds=o.safeRevealEmeralds,coverHP=o.family=="emerald"&&(Level.FloorRevealedByEmerald||Level.emeraldBankVersion451==1||Level.emeraldBarVersion444==1||o.color==3&&(o.horizontal&&o.reverse||Level.globalLevel==14&&!o.horizontal)||Level.globalLevel==19&&o.color==6&&!o.horizontal&&!o.reverse)?Level.emeraldSleeveLayers:0};Add(p);
            if(o.family!="crystal"&&o.family!="emerald"&&o.family!="cabinet"&&o.family!="safe"&&o.family!="laser")return;
            p.ownerId=p.id;int width=o.family=="safe"?safeWidth:o.family=="cabinet"?2:o.family=="emerald"&&o.horizontal?o.hp:1,height=o.family=="safe"?SafeHeight(safeWidth):o.family=="cabinet"||o.family=="laser"?2:o.family=="emerald"&&o.horizontal?1:o.hp;
            for(int dy=0;dy<height;dy++)for(int dx=0;dx<width;dx++)if(dx!=0||dy!=0)
                Add(new Piece{x=o.x+(o.reverse?-dx:dx),y=o.y+(o.reverse&&!o.horizontal?-dy:dy),hp=o.hp,color=p.color,family=o.family,ownerId=p.id,horizontal=o.horizontal,reverse=o.reverse,safeCoinCount=o.safeCoinCount,safeWidth=o.safeWidth,safeRevealEmeralds=o.safeRevealEmeralds,coverHP=p.coverHP});
            if(o.family=="crystal"&&(Inside(o.x,o.y-1)||Inside(o.x-1,o.y)&&Inside(o.x+1,o.y)))
                throw new ArgumentException("Storm Crystal must anchor at a bottom outer perimeter");
        }
        readonly Dictionary<int,Piece> footprintOwners=new Dictionary<int,Piece>();
        readonly Dictionary<int,int> footprintCounts=new Dictionary<int,int>();
        void ValidateFootprints(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationUseCheckpoint77Model78){ValidateFootprintsCheckpoint77Model78();return;}
#endif
            bool needed=false;foreach(var p in Pieces.Values)if(p.ownerId!=0||p.IsAnchor&&(p.family=="cabinet"||p.family=="crystal"||p.family=="emerald"||p.family=="safe"||p.family=="laser")){needed=true;break;}
            foreach(var p in Pieces.Values)if(p.coverHP<0||p.coverHP>Level.emeraldSleeveLayers||p.coverHP>0&&(p.family!="emerald"||!(Level.FloorRevealedByEmerald&&p.reverse&&!p.horizontal&&p.hp==Level.rows&&p.color==3||Level.emeraldBankVersion451==1&&p.color==3&&p.hp>=1&&p.hp<=4||Level.emeraldBarVersion444==1&&p.horizontal&&p.color==3&&p.hp==9||p.color==3&&(p.horizontal&&p.reverse&&p.hp==8||Level.globalLevel==14&&!p.horizontal&&p.hp==11)||Level.globalLevel==19&&p.color==6&&!p.horizontal&&!p.reverse&&p.hp==7)))throw new InvalidOperationException("Invalid emerald sleeve phase");if(!needed)return;
            footprintOwners.Clear();footprintCounts.Clear();try{
                foreach(var p in Pieces.Values){if(!footprintOwners.ContainsKey(p.id))footprintOwners.Add(p.id,p);int count;footprintCounts.TryGetValue(p.ownerId,out count);footprintCounts[p.ownerId]=count+1;}
                foreach(var p in Pieces.Values)if(p.ownerId!=0){Piece owner;footprintOwners.TryGetValue(p.ownerId,out owner);
                    if(owner==null||!owner.IsAnchor||owner.family!=p.family||owner.hp!=p.hp||owner.coverHP!=p.coverHP||owner.color!=p.color||owner.horizontal!=p.horizontal||owner.reverse!=p.reverse||owner.safeCoinCount!=p.safeCoinCount||owner.safeWidth!=p.safeWidth||owner.safeRevealEmeralds!=p.safeRevealEmeralds)throw new InvalidOperationException("Invalid shared obstacle owner");
                }
                foreach(var root in Pieces.Values)if(root.IsAnchor&&(root.family=="cabinet"||root.family=="crystal"||root.family=="emerald"||root.family=="safe"||root.family=="laser")){
                    if(root.family=="cabinet"&&Level.cabinetColorVersion==1&&(root.color<1||root.color>15||(root.hp==5?root.color!=15:root.hp!=CabinetLights431(root.color))))throw new InvalidOperationException("Invalid colored cabinet light mask");
                    int w=root.family=="safe"?SafeWidth(root.safeWidth):root.family=="cabinet"?2:root.family=="emerald"&&root.horizontal?root.hp:1,h=root.family=="safe"?SafeHeight(w):root.family=="cabinet"||root.family=="laser"?2:root.family=="emerald"&&root.horizontal?1:root.hp,count;footprintCounts.TryGetValue(root.id,out count);
                    if(count!=w*h)throw new InvalidOperationException("Incomplete obstacle footprint");
                    for(int dy=0;dy<h;dy++)for(int dx=0;dx<w;dx++)if(At(root.x+(root.reverse?-dx:dx),root.y+(root.reverse&&!root.horizontal?-dy:dy))?.ownerId!=root.id)throw new InvalidOperationException("Broken footprint");
                    if(root.family=="safe"&&(root.hp<1||root.hp>(w==4&&Level.safeLockVersion==2?(root.color==5?12:root.color==4?20:10):w==4&&Level.globalLevel==50?14:SafeStartHP(w))||
                       (w==4?root.color!=4&&root.color!=5&&root.color!=1&&!(Level.globalLevel==50&&root.color==2):
                        Level.safeLockVersion==1?root.color!=4&&root.color!=5:root.color!=1&&root.color!=2&&!(w==9&&root.color==4))))throw new InvalidOperationException("Invalid Safe phase");
                    if(root.family=="safe"&&(root.safeCoinCount<0||root.safeCoinCount>(w==4?(Level.globalLevel==50?12:8):w==9?35:25)||
                        !Level.obstacles.Any(o=>o.family=="safe"&&o.x==root.x&&o.y==root.y&&o.safeCoinCount==root.safeCoinCount&&o.safeWidth==root.safeWidth&&o.safeRevealEmeralds==root.safeRevealEmeralds)))
                        throw new InvalidOperationException("Safe setup differs from authored level");
                    // A vertical Emerald may have another obstacle above its
                    // current footprint (the Level 19 Spirit Box row does).
                    if(root.family=="crystal"||root.family=="emerald"&&!root.horizontal)foreach(var p in Pieces.Values)
                        if(p.x==root.x&&(root.family!="emerald"||(root.reverse?p.y<=root.y&&p.y>root.y-root.hp:p.y>=root.y&&p.y<root.y+root.hp))&&
                           p.family!="gem"&&p.family!="power"&&p.ownerId!=root.id&&
                           !(root.family=="emerald"&&p.family=="crate"&&p.y>=root.y+root.hp&&
                             Level.obstacles.Any(o=>o.family=="safe"&&o.safeWidth==7&&o.safeRevealEmeralds&&
                                 root.y==o.y&&(root.x==o.x||root.x==o.x+6)))&&
                           !(root.family=="emerald"&&p.family=="emerald"&&p.horizontal&&p.y<root.y))
                            throw new InvalidOperationException("Crystal lane must exclude other obstacles: "+root.family+" ("+root.x+","+root.y+") with "+p.family+" ("+p.x+","+p.y+")");
                }
            }finally{footprintOwners.Clear();footprintCounts.Clear();}
        }
        int GhostReleaseLimit => Level.ghostReleaseLimitPerTurn<0?int.MaxValue:Level.ghostReleaseLimitPerTurn>0?Level.ghostReleaseLimitPerTurn:6;
        bool CanReleaseGhost => Goals.TryGetValue("ghost",out int remaining)&&remaining>0&&
            (Level.globalLevel==39&&Level.emeraldBankVersion451==0||ghostsReleasedThisTurn<GhostReleaseLimit);
        bool CanHitLegacyCabinet => Level.cabinetHitLimitPerTurn<=0||cabinetHitsThisTurn<Level.cabinetHitLimitPerTurn;

        bool HitAdvanced(Piece p,BoardStep step,float time,string activation,bool direct=false,int color=-1){
            if(p.family=="cabinet"&&Level.cabinetColorVersion==1)return HitColoredCabinet431(p,step,time,activation,direct,color);
            if(p.family=="ghostbox"){
                if(Level.globalLevel==39&&Level.emeraldBankVersion451==0){
                    // The retained native opening clears the full Spirit Box
                    // bank on its first TNT action. Leaving the boxes in place
                    // strands the authored all-obstacle opening with no swap.
                    if(!Pieces.ContainsKey(Key(p.x,p.y)))return true;
                    int outstanding;
                    if(!Goals.TryGetValue("ghost",out outstanding)||outstanding<=0)return true;
                    var boxes=Pieces.Values.Where(q=>q.family=="ghostbox").OrderBy(q=>q.y).ThenBy(q=>q.x).ToArray();
                    GoalDelta("ghost",-outstanding);
                    for(int i=0;i<boxes.Length;i++){
                        var box=boxes[i];
                        Pieces.Remove(Key(box.x,box.y));
                        step.damage.Add(new Damage{id=box.id,x=box.x,y=box.y,family=box.family,beforeHP=1,afterHP=0,time=time,activation=activation});
                        step.removed.Add(new Removed{piece=box.Copy(),time=time+.72f,cause="ghost_release"});
                        int amount=outstanding/boxes.Length+(i<outstanding%boxes.Length?1:0);
                        if(amount>0)step.collections.Add(new GoalCollection{family="ghost",amount=amount,x=box.x,y=box.y,launch=time+.06f,arrival=time+.72f});
                    }
                    step.duration=Math.Max(step.duration,time+.95f);
                    return true;
                }
                // Keep a multi-power cascade from emptying the shared ghost
                // quota in one command. Existing boards retain six; Level 33
                // matches the observed ten-spirit opening action.
                if(!CanReleaseGhost)return true;
                int remaining=Goals["ghost"];
                ghostsReleasedThisTurn++;
                GoalDelta("ghost",-1);
                step.damage.Add(new Damage{id=p.id,x=p.x,y=p.y,family=p.family,beforeHP=1,afterHP=1,time=time,activation=activation});
                step.collections.Add(new GoalCollection{family="ghost",x=p.x,y=p.y,launch=time+.06f,arrival=time+.72f});
                step.duration=Math.Max(step.duration,time+.95f);
                if(remaining==1){
                    // The boxes remain on the board while they release ghosts.
                    // The last collection releases the entire boundary together.
                    foreach(var box in Pieces.Values.Where(q=>q.family=="ghostbox").ToArray()){
                        Pieces.Remove(Key(box.x,box.y));
                        step.removed.Add(new Removed{piece=box.Copy(),time=time+.72f,cause="ghost_release"});
                    }
                }
                return true;
            }
            if(p.family!="crystal"&&p.family!="emerald"&&p.family!="cabinet"&&p.family!="pod"&&p.family!="laser")return false;
            if(p.family=="cabinet"&&Level.cabinetHitLimitPerTurn>0){
                if(!CanHitLegacyCabinet)return true;
                cabinetHitsThisTurn++;
            }
            var prior=step.damage.LastOrDefault(d=>d.id==p.id);
            if(prior!=null)time=Math.Max(time,prior.time+(p.family=="cabinet"?.9f:.8f));
            if(p.family=="emerald"&&p.coverHP>0){
                int beforeCover=p.coverHP;p.coverHP--;
                foreach(var member in Pieces.Values.Where(q=>q.ownerId==p.id))member.coverHP=p.coverHP;
                step.damage.Add(new Damage{id=p.id,x=p.x,y=p.y,family=p.family,beforeHP=p.hp,afterHP=p.hp,beforeCoverHP=beforeCover,afterCoverHP=p.coverHP,time=time,activation=activation});
                step.duration=Math.Max(step.duration,time+.8f);return true;
            }
            int before=p.hp;p.hp--;
            step.damage.Add(new Damage{id=p.id,x=p.x,y=p.y,family=p.family,beforeHP=before,afterHP=p.hp,time=time,activation=activation});
            var members=p.ownerId==0?new[]{p}:Pieces.Values.Where(q=>q.ownerId==p.id).ToArray();
            foreach(var member in members)member.hp=p.hp;
            if((p.family=="crystal"||p.family=="emerald")&&p.hp>0)Pieces.Remove(p.family=="emerald"&&p.horizontal?Key(p.x+(p.reverse?-p.hp:p.hp),p.y):Key(p.x,p.y+(p.reverse?-p.hp:p.hp)));
            if(p.family=="cabinet"&&before<5){
                int slot=4-before;GoalDelta("rainlight",-1);step.collections.Add(new GoalCollection{family="rainlight",x=p.x,y=p.y,offsetX=.5f+(slot%2==0?-.345f:.345f),offsetY=.5f+(slot<2?.24f:-.36f),launch=time+.1f,arrival=time+.82f});
                step.duration=Math.Max(step.duration,time+1.1f);
            }
            if(p.hp==0){
                foreach(var member in members)Pieces.Remove(Key(member.x,member.y));
                if(p.family!="cabinet")GoalDelta(p.family,-1);
                var old=p.Copy();old.hp=before;step.removed.Add(new Removed{piece=old,time=time,cause="obstacle"});
                if(p.family=="pod"){
                    step.collections.Add(new GoalCollection{family="pod",x=p.x,y=p.y,launch=time+.1f,arrival=time+1.45f});
                    step.duration=Math.Max(step.duration,time+1.7f);
                }
            }
            step.duration=Math.Max(step.duration,time+(p.family=="cabinet"?.9f:.8f));
            return true;
        }
    }
}
