using System;
using System.Linq;

namespace HeartOfTheRain.M46 {
    public sealed partial class BoardModel {
        // A Safe is a five-row fixed obstacle: five columns normally, or seven
        // for the Level 15 vault. Red (tile 2)
        // opens its first lock and green (tile 1) opens its second lock. The
        // reference establishes both colors, but its green starting quota is
        // not visible; 20 is an explicit local balance proposal.
        const int SafeRed=2, SafeGreen=1, SafeQuota=20;

        internal static bool TryNextFinaleSafeLock(int color,out int nextColor,out int nextQuota){
            nextColor=color==SafeRed?SafeGreen:color==SafeGreen?4:0;
            nextQuota=color==SafeRed?14:color==SafeGreen?12:0;
            return nextQuota>0;
        }

        void CollectSafeColor(int color,BoardStep step,float time){
            if(CollectReferenceVaultColor(color,step,time))return;
            if(!Goals.ContainsKey("coin"))return;
            var safe=Pieces.Values.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
            if(safe==null||safe.color!=color)return;
            int before=safe.hp;
            var members=Pieces.Values.Where(p=>p.ownerId==safe.id).ToArray();
            int width=SafeWidth(safe.safeWidth);
            if(members.Length!=width*SafeHeight(width))throw new InvalidOperationException("Safe footprint changed during collection");
            foreach(var member in members)member.hp=before-1;
            step.damage.Add(new Damage{id=safe.id,x=safe.x,y=safe.y,family="safe",beforeHP=before,
                afterHP=before-1,time=time,activation="collected_color_"+color});
            if(before>1)return;
            if(Level.safeLockVersion==2&&(color==5||color==4)){
                foreach(var member in members){member.hp=color==5?20:10;member.color=color==5?4:1;}
                step.duration=Math.Max(step.duration,time+.35f);return;
            }
            if(Level.safeLockVersion==1&&color==4){
                foreach(var member in members){member.hp=SafeQuota;member.color=5;}
                step.duration=Math.Max(step.duration,time+.35f);return;
            }
            if(width==4&&Level.globalLevel==50&&TryNextFinaleSafeLock(color,out int nextColor,out int nextQuota)){
                foreach(var member in members){
                    member.hp=nextQuota;
                    member.color=nextColor;
                }
                step.duration=Math.Max(step.duration,time+.35f);
                return;
            }
            if(width==4&&Level.globalLevel!=50&&(color==4||color==5)||width!=4&&(color==SafeRed||width==9&&color==4)){
                foreach(var member in members){
                    member.hp=width==4||width==9?10:SafeQuota;
                    member.color=width==4?color==4?5:SafeGreen:width==9&&color==SafeRed?4:SafeGreen;
                }
                step.duration=Math.Max(step.duration,time+.35f);
                return;
            }
            int x=safe.x,y=safe.y;
            foreach(var member in members)Pieces.Remove(Key(member.x,member.y));
            var removed=safe.Copy();removed.hp=1;
            step.removed.Add(new Removed{piece=removed,time=time,cause="safe_open"});
            int coinCount=SafeCoins(safe.safeCoinCount),placed=0;
            if(width==4){
                bool chapterEnd=Level.globalLevel==50;
                for(int dy=0;dy<(chapterEnd?4:2);dy++)for(int dx=0;dx<4;dx++){
                    if(chapterEnd&&dy>=2&&dx<2)continue;
                    var coin=new Piece{x=x+dx,y=y+dy,family="coin",hp=1};Add(coin);
                    protectedSafeCoins.Add(coin.id);step.created.Add(coin.Copy());placed++;
                }
                int firstNewId=nextId;
                AddObstacle(new ObstacleCell{x=x,y=y+2,family="cabinet",hp=5});
                if(!chapterEnd)AddObstacle(new ObstacleCell{x=x+2,y=y+2,family="cabinet",hp=5});
                foreach(var cabinet in Pieces.Values.Where(p=>p.id>=firstNewId&&p.family=="cabinet").OrderBy(p=>p.id))
                    step.created.Add(cabinet.Copy());
                if(placed!=coinCount)throw new InvalidOperationException("Small Safe payload differs from authored coin count");
            }else if(width==9){
                var ghostKeys=new System.Collections.Generic.HashSet<int>(Level.safeRevealGhostCells.Select(c=>Key(c.x,c.y)));
                for(int dy=0;dy<6;dy++)for(int dx=0;dx<9;dx++){
                    int cellX=x+dx,cellY=y+dy;
                    var piece=new Piece{x=cellX,y=cellY,family=ghostKeys.Contains(Key(cellX,cellY))?"ghostbox":"coin",hp=1};
                    Add(piece);step.created.Add(piece.Copy());
                    if(piece.family=="coin"){if(Level.safeRevealContactVersion==0)protectedSafeCoins.Add(piece.id);placed++;}
                }
                if(placed!=coinCount)throw new InvalidOperationException("Wide Safe payload differs from authored coin count");
            }else{
                // Fill from the bottom row upward. A 20-coin Safe leaves the top
                // five cells for ordinary refill after the opening wave.
                for(int dy=0;dy<5&&placed<coinCount;dy++)for(int dx=0;dx<5&&placed<coinCount;dx++){
                    var coin=new Piece{x=x+dx+(safe.safeRevealEmeralds?1:0),y=y+dy,family="coin",hp=1};Add(coin);
                    protectedSafeCoins.Add(coin.id);step.created.Add(coin.Copy());
                    placed++;
                }
            }
            if(safe.safeRevealEmeralds){
                int firstNewId=nextId;
                AddObstacle(new ObstacleCell{x=x,y=y,family="emerald",hp=4});
                AddObstacle(new ObstacleCell{x=x+6,y=y,family="emerald",hp=4});
                AddObstacle(new ObstacleCell{x=x+(Level.safeLockVersion==1?0:1),y=y+4,family="emerald",hp=Level.safeLockVersion==1?7:5,horizontal=true});
                foreach(var emerald in Pieces.Values.Where(p=>p.id>=firstNewId&&p.family=="emerald").OrderBy(p=>p.id))
                    step.created.Add(emerald.Copy());
            }
            step.duration=Math.Max(step.duration,time+.6f);
        }
    }
}
