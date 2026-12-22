using System;
using System.Linq;
using System.Collections.Generic;
namespace HeartOfTheRain.M46 {
    internal static class SwordRackSlots {
        internal static float OffsetX(int index) => -.12f + index % 5 * .31f;
        internal static float OffsetY(int index) => .17f + index / 5 * .61f;
        internal const float ReleaseDelay = .10f;
    }
    public sealed partial class BoardModel {
        public static string GoalFamily(Piece p)=>p.family=="coop"?"goldenegg":p.family=="coil"?"volt":p.family=="locker"?"lockergem":p.family=="cabinet"?"rainlight":p.family=="safe"||p.family=="referencevault"?"coin":p.family=="ghostbox"?"ghost":p.family=="swordrack"?"sword":ReservoirFamily(p.family)?"riverfish":p.family;
        // Ghost boxes are shared emitters. Their collection quota is authored
        // separately; one visible box is not one remaining ghost.
        public static int GoalUnits(Piece p)=>p.family=="coop"||p.family=="coil"||p.family=="locker"||p.family=="ghostbox"||p.family=="referencevault"?0:p.family=="cabinet"?Math.Min(4,p.hp):p.family=="swordrack"?Math.Min(10,p.hp):p.family=="safe"?SafeCoins(p.safeCoinCount):p.family=="springreservoir"?4:p.family=="fishcapsule"?2:1;
        static int SafeCoins(int configured)=>configured==0?25:configured;
        static int SafeWidth(int configured)=>configured==0?5:configured;
        static int SafeHeight(int width)=>width==4?4:width==9?6:5;
        static int SafeStartHP(int width)=>width==4?12:width==9?10:20;
        void AddObstacle(ObstacleCell o){
            if(o.lampColors?.Length>0 && (o.family!="cabinet" || !Level.UsesChapterSixObstacles || Level.cabinetColorVersion!=1 ||
                o.lampColors.Length!=4 || o.lampColors.Any(color=>!RegularTiles402.Contains(color))))
                throw new ArgumentException("Colored lights require four valid cabinet slots.");
            if(o.family=="coop"){AddCoop(o);return;}
            if(TryAddStormBell(o) || TryAddChapterSeven(o) || TryAddReferenceVaultObstacle(o) || TryAddChapterThree(o) || TryAddChapterFour(o) || TryAddSpringReservoir(o) || TryAddBloom(o))return;
            if(o.family=="mummy" && (!Level.UsesChapterSixObstacles || !Goals.ContainsKey("mummy") || o.hp!=MummyStages || o.color!=-1))
                throw new ArgumentException("An opening mummy requires all three stages and its collection goal.");
            if(o.family=="pumpkin"&&(Level.chapterTwoReferenceVersion!=1||o.hp!=2||!Goals.ContainsKey("pumpkin")))
                throw new ArgumentException("Pumpkins require a versioned Chapter 2 goal and two hit stages");
            if(o.family=="swordrack"&&(Level.chapterTwoReferenceVersion!=1||o.hp!=11||!Goals.ContainsKey("sword")))
                throw new ArgumentException("Sword Racks require a versioned Chapter 2 sword goal and a closed ten-sword rack");
            if(o.family=="syrupbottle"&&(Level.chapterTwoReferenceVersion!=1||o.hp!=3||!Goals.ContainsKey("syrupbottle")&&!(Level.UsesChapterThreeObstacles&&Goals.ContainsKey("floor"))))
                throw new ArgumentException("Syrup Bottles require a versioned Chapter 2 source goal and three hit stages");
            if(o.family=="camera"&&(Level.chapterTwoReferenceVersion!=1||o.hp!=4||!Goals.ContainsKey("camera")))
                throw new ArgumentException("Cameras require a versioned Chapter 2 goal and four direct-hit stages");
            if(o.family=="ironseal"&&(!Level.UsesReferenceCampaign||o.hp<1||o.hp>2||!Goals.ContainsKey("ironseal")))
                throw new ArgumentException("Iron Seals require a Chapter 2 goal and one or two direct hits");
            if(o.family=="millcart"&&(!Level.UsesReferenceCampaign||o.hp!=1||!Goals.ContainsKey("millcart")||!TurtleRollEnabled&&IsBottomOfActiveColumn(o.x,o.y)))
                throw new ArgumentException("Mill Carts require a Chapter 2 goal and a playable cell below");
            if(o.family=="crystal"&&(o.hp<5||o.hp>9))throw new ArgumentException("Storm Crystal must start with 5–9 segments");
            if(o.family=="emerald"&&!(Level.chapterTwoReferenceVersion==1?o.hp>=1&&o.hp<=11:o.horizontal?(o.hp==5||o.hp==7||o.hp==8||(o.hp==4||o.hp==6)&&Level.globalLevel==28||(o.hp==4||o.hp==3&&Level.emeraldBankVersion451==1)&&Level.globalLevel==39||o.hp==9&&Level.globalLevel==32):(o.hp==4||o.hp==7||o.hp==10||o.hp==11||(o.hp==8||o.hp==9)&&Level.globalLevel==26||o.hp==5&&Level.globalLevel==37)))throw new ArgumentException("Emerald footprint length differs from its authored orientation");
            if(o.horizontal&&o.family!="emerald"&&o.family!="syrupbottle")throw new ArgumentException("Only an Emerald bar or Syrup Bottle may be horizontal");
            if(o.reverse&&(o.family!="emerald"||Level.chapterTwoReferenceVersion!=1&&!o.horizontal&&!(Level.FloorRevealedByEmerald||Level.globalLevel==14&&Level.emeraldSleeveLayers==2&&o.x==0&&o.y==10&&o.hp==11)))throw new ArgumentException("Unsupported reversed Emerald orientation");
            if(o.family=="cabinet"&&(o.hp<1||o.hp>5))throw new ArgumentException("Cabinet stage must be 1–5");
            if(o.family=="laser"&&o.hp!=(Level.IsRewardRound?1:3))throw new ArgumentException("Invalid initial Guardian Seal strength");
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
            var p=new Piece{x=o.x,y=o.y,hp=o.hp,color=o.family=="cabinet"&&Level.cabinetColorVersion==1?OpeningCabinetLights(o):o.color,family=o.family,horizontal=o.horizontal,reverse=o.reverse,safeCoinCount=o.safeCoinCount,safeWidth=o.safeWidth,safeRevealEmeralds=o.safeRevealEmeralds,coverHP=o.family=="emerald"&&(Level.chapterTwoReferenceVersion==1&&o.color==3&&Level.emeraldSleeveLayers==2||Level.FloorRevealedByEmerald||Level.emeraldBankVersion451==1||Level.emeraldBarVersion444==1||o.color==3&&(o.horizontal&&o.reverse||Level.globalLevel==14&&!o.horizontal)||Level.globalLevel==19&&o.color==6&&!o.horizontal&&!o.reverse)?Level.emeraldSleeveLayers:0};Add(p);
            if(o.family!="crystal"&&o.family!="emerald"&&o.family!="cabinet"&&o.family!="swordrack"&&o.family!="camera"&&o.family!="syrupbottle"&&o.family!="safe"&&o.family!="laser")return;
            p.ownerId=p.id;int width=o.family=="safe"?safeWidth:o.family=="cabinet"||o.family=="swordrack"||o.family=="camera"?2:o.family=="syrupbottle"?(o.horizontal?2:1):o.family=="emerald"&&o.horizontal?o.hp:1,height=o.family=="safe"?SafeHeight(safeWidth):o.family=="cabinet"||o.family=="swordrack"||o.family=="camera"||o.family=="laser"?2:o.family=="syrupbottle"?(o.horizontal?1:2):o.family=="emerald"&&o.horizontal?1:o.hp;
            for(int dy=0;dy<height;dy++)for(int dx=0;dx<width;dx++)if(dx!=0||dy!=0)
                Add(new Piece{x=o.x+(o.reverse?-dx:dx),y=o.y+(o.reverse&&!o.horizontal?-dy:dy),hp=o.hp,color=p.color,family=o.family,ownerId=p.id,horizontal=o.horizontal,reverse=o.reverse,safeCoinCount=o.safeCoinCount,safeWidth=o.safeWidth,safeRevealEmeralds=o.safeRevealEmeralds,coverHP=p.coverHP});
            if(o.family=="crystal"&&(Inside(o.x,o.y-1)||Inside(o.x-1,o.y)&&Inside(o.x+1,o.y)))
                throw new ArgumentException("Storm Crystal must anchor at a bottom outer perimeter");
        }
        readonly Dictionary<int,Piece> footprintOwners=new Dictionary<int,Piece>();
        readonly Dictionary<int,int> footprintCounts=new Dictionary<int,int>();
        readonly HashSet<int> camerasWithTarget = new HashSet<int>();
        void ValidateFootprints(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(VerificationUseCheckpoint77Model78){ValidateFootprintsCheckpoint77Model78();return;}
#endif
            bool needed=false;foreach(var p in Pieces.Values)if(p.ownerId!=0||p.IsAnchor&&(p.family=="cabinet"||p.family=="swordrack"||p.family=="camera"||p.family=="syrupbottle"||p.family=="crystal"||p.family=="emerald"||p.family=="safe"||p.family=="laser")){needed=true;break;}
            foreach(var p in Pieces.Values)if(p.coverHP<0||p.coverHP>Level.emeraldSleeveLayers||p.coverHP>0&&(p.family!="emerald"||!(Level.chapterTwoReferenceVersion==1&&p.color==3&&p.hp>=1&&p.hp<=11||Level.FloorRevealedByEmerald&&p.reverse&&!p.horizontal&&p.hp==Level.rows&&p.color==3||Level.emeraldBankVersion451==1&&p.color==3&&p.hp>=1&&p.hp<=4||Level.emeraldBarVersion444==1&&p.horizontal&&p.color==3&&p.hp==9||p.color==3&&(p.horizontal&&p.reverse&&p.hp==8||Level.globalLevel==14&&!p.horizontal&&p.hp==11)||Level.globalLevel==19&&p.color==6&&!p.horizontal&&!p.reverse&&p.hp==7)))throw new InvalidOperationException("Invalid emerald sleeve phase");if(!needed)return;
            footprintOwners.Clear();footprintCounts.Clear();try{
                foreach(var p in Pieces.Values){if(!footprintOwners.ContainsKey(p.id))footprintOwners.Add(p.id,p);int count;int owner=p.FootprintOwnerId;footprintCounts.TryGetValue(owner,out count);footprintCounts[owner]=count+1;}
                camerasWithTarget.Clear();
                foreach(var p in Pieces.Values)if(p.ownerId!=0){Piece owner;footprintOwners.TryGetValue(p.family=="power"?p.CameraBindingOwnerId:p.ownerId,out owner);
                    if(p.family=="power"){
                        if(!CameraBindingEnabled||owner?.family!="camera"||!owner.IsAnchor||p.CameraTargeted&&!camerasWithTarget.Add(owner.id))throw new InvalidOperationException("Invalid Camera binding owner or duplicate target");
                        continue;
                    }
                    if(owner==null||!owner.IsAnchor||owner.family!=p.family||owner.hp!=p.hp||owner.coverHP!=p.coverHP||owner.color!=p.color||owner.horizontal!=p.horizontal||owner.reverse!=p.reverse||owner.safeCoinCount!=p.safeCoinCount||owner.safeWidth!=p.safeWidth||owner.safeRevealEmeralds!=p.safeRevealEmeralds)throw new InvalidOperationException("Invalid shared obstacle owner");
                }
                if(Level.UsesChapterFiveObstacles)ValidateReservoirFootprints(footprintCounts);
                foreach(var root in Pieces.Values)if(root.IsAnchor&&(root.family=="cabinet"||root.family=="swordrack"||root.family=="camera"||root.family=="syrupbottle"||root.family=="crystal"||root.family=="emerald"||root.family=="safe"||root.family=="laser")){
                    if(root.family=="cabinet"&&Level.cabinetColorVersion==1&&!ValidCabinetLights(root))throw new InvalidOperationException("Invalid colored cabinet light mask");
                    int w=root.family=="safe"?SafeWidth(root.safeWidth):root.family=="cabinet"||root.family=="swordrack"||root.family=="camera"?2:root.family=="syrupbottle"?(root.horizontal?2:1):root.family=="emerald"&&root.horizontal?root.hp:1,h=root.family=="safe"?SafeHeight(w):root.family=="cabinet"||root.family=="swordrack"||root.family=="camera"||root.family=="laser"?2:root.family=="syrupbottle"?(root.horizontal?1:2):root.family=="emerald"&&root.horizontal?1:root.hp,count;footprintCounts.TryGetValue(root.id,out count);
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
                    // Chapter 6 places other actors beyond a bar's top end (level 298).
                    // The preceding checks enforce its complete, nonoverlapping live footprint.
                    if(root.family=="crystal"||root.family=="emerald"&&!root.horizontal&&!Level.UsesChapterSixObstacles)foreach(var p in Pieces.Values)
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

        readonly struct MillCartContact
        {
            public readonly Piece Cart;
            public readonly int Direction;
            public readonly string SourceKind,SourceId;
            public readonly BoardStep SourceStep;

            public MillCartContact(Piece cart,int direction,string sourceKind=null,string sourceId=null,BoardStep sourceStep=null)
            {
                Cart=cart;
                Direction=direction;
                SourceKind=sourceKind;SourceId=sourceId;SourceStep=sourceStep;
            }
        }
        bool TurtleRollEnabled=>Level.turtleRollVersion==1;
        readonly List<MillCartContact> pendingTurtleRolls=new List<MillCartContact>();

        void QueueTurtleBodyContact(Piece actor,BoardStep step,float time,string activation){
            if(step.turtleRoll?.actorId==actor.id||pendingTurtleRolls.Any(contact=>contact.Cart.id==actor.id&&contact.SourceStep==step))return;
            pendingTurtleRolls.Add(new MillCartContact(actor,0,step.kind,activation,step));
            step.obstacleContacts.Add(new Contact{x=actor.x,y=actor.y,time=time,activation="turtle_trigger/"+activation});
        }
        void FlushTurtleBodyContacts(TurnResult result){
            if(!TurtleRollEnabled||pendingTurtleRolls.Count==0)return;
            var contacts=pendingTurtleRolls.ToArray();pendingTurtleRolls.Clear();
            RollMillCarts(contacts.ToList(),result);
        }

        bool IsBottomOfActiveColumn(int x,int y)
        {
            for(int below=y-1;below>=0;below--)
                if(Inside(x,below))return false;
            return true;
        }

        bool ProtectedMillCart(Piece piece)=>(Level.MillCartSweepCourse||Level.chapterTwoReferenceVersion==1)&&piece.family=="millcart";

        int MillCartRun(Piece cart,int direction,string sweepFamily,out Piece reinforcedBlocker)
        {
            reinforcedBlocker=null;
            int distance=0;
            bool reference=Level.chapterTwoReferenceVersion==1;
            int limit=reference?Level.columns-1:sweepFamily!=null?(Level.millCartSweepVersion==1?Level.columns-1:5):2;
            while(distance<limit)
            {
                int x=cart.x+direction*(distance+1);
                if(!Inside(x,cart.y))break;
                var target=At(x,cart.y);
                if(target!=null&&target.family!="gem")
                {
                    if(reference)
                    {
                        // Reference sweeps damage single-cell blockers. Shared
                        // footprints and powers need their own authored rules.
                        if(target.family=="power"||target.family=="millcart"||target.ownerId!=0||IgnoresObstacleHit(target))break;
                    }
                    else if(target.family!=sweepFamily)break;
                    if(target.hp>1||reference&&target.family=="ghostbox")
                    {
                        reinforcedBlocker=target;
                        break;
                    }
                }
                distance++;
            }
            return distance;
        }

        void RollMillCarts(List<MillCartContact> contacts,TurnResult result)
        {
            string sweepFamily=Level.millCartCrateSweep?"crate":Level.millCartEggSweep?"egg":null;
            // Side contacts point the way. A vertical contact has no direction.
            foreach(var contact in contacts.OrderBy(contact=>contact.Direction==0))
            {
                if(TurtleRollEnabled){RollTurtle(contact,result,sweepFamily);continue;}
                var cart=contact.Cart;
                string turnKey="cart_roll/"+cart.id;
                if(acceptedDamage.Contains(turnKey)||At(cart.x,cart.y)!=cart)continue;
                int direction=contact.Direction;
                if(direction==0)
                {
                    int left=MillCartRun(cart,-1,sweepFamily,out var leftBlocker);
                    int right=MillCartRun(cart,1,sweepFamily,out var rightBlocker);
                    direction=right>left||(right==left&&rightBlocker!=null&&leftBlocker==null)?1:-1;
                }
                int distance=MillCartRun(cart,direction,sweepFamily,out var reinforcedBlocker);
                if(distance==0&&reinforcedBlocker==null)continue;
                acceptedDamage.Add(turnKey);

                int from=cart.x;
                int to=from+direction*distance;
                float endOfRoll=.18f+distance*.12f;
                var step=Start("cartTravel",endOfRoll+(reinforcedBlocker==null?0:.18f),"Mill Cart rolls");
                const float rollStart=.05f;
                float rollDuration=endOfRoll-rollStart;
                for(int index=1;index<=distance;index++)
                {
                    var target=At(from+direction*index,cart.y);
                    if(target==null)continue;
                    float hitTime=rollStart+rollDuration*index/distance;
                    if(target.family==sweepFamily||Level.chapterTwoReferenceVersion==1&&target.family!="gem")Hit(target,step,hitTime,turnKey,true,-1);
                    else RemoveGem(target,step,hitTime,"cart");
                }
                if(reinforcedBlocker!=null)Hit(reinforcedBlocker,step,endOfRoll+.04f,turnKey,true,-1);
                if(distance>0)
                {
                    Pieces.Remove(Key(from,cart.y));
                    cart.x=to;
                    Pieces.Add(Key(to,cart.y),cart);
                    step.motion.Add(new Motion{id=cart.id,fromX=from,fromY=cart.y,toX=to,toY=cart.y,delay=rollStart,seconds=rollDuration});
                }
                Finish(step,result);
            }
        }

        static bool TurtleMatchDamageable(Piece piece){
            // A shell strike can attack only an obstacle ordinary matches can
            // damage. In particular it must not turn a power-only lock into a
            // normal target merely because the contact uses Hit's direct path.
            switch(piece.family){
                case "crate":case "egg":case "violet":case "moss":case "coin":case "pod":
                case "ghostbox":case "crystal":case "emerald":case "cabinet":case "pumpkin":
                case "swordrack":case "cistern":case "syrupbottle":case "snow":case "coop":return true;
                default:return false;
            }
        }
        int TurtleRun(Piece actor,int direction,out Piece strike,out bool blocked){
            strike=null;blocked=false;int distance=0;
            while(Inside(actor.x+direction*(distance+1),actor.y)){
                var target=At(actor.x+direction*(distance+1),actor.y);
                // A combined Orb is already firing from this occupied cell.
                // Only an available or still-queued item can be picked up by a shell.
                if(target?.id==chargingOrbId||WatchLanternLocksPower(target)){blocked=true;break;}
                if(target!=null&&target.family!="gem"&&target.family!="power"){
                    if(!TurtleMatchDamageable(target)){blocked=true;break;}
                    if(target.hp>1||target.coverHP>0||target.family=="ghostbox"||target.family=="coop"){
                        strike=target;blocked=true;break;
                    }
                }
                distance++;
            }
            return distance;
        }
        void RollTurtle(MillCartContact contact,TurnResult result,string sweepFamily){
            var actor=contact.Cart;
            if(At(actor.x,actor.y)!=actor)return;
            string source=contact.SourceId??ActivationId("turtle_contact");
            string key="turtle_roll/"+actor.id+"/"+source;
            if(!acceptedDamage.Add(key))return;
            int direction=contact.Direction;
            if(direction==0){
                int left=TurtleRun(actor,-1,out var leftBlocker,out var leftBlocked);
                int right=TurtleRun(actor,1,out var rightBlocker,out var rightBlocked);
                direction=right>left||right==left&&rightBlocker!=null&&leftBlocker==null?1:-1;
            }
            int distance=TurtleRun(actor,direction,out var blocker,out bool blocked);
            if(distance==0&&!Inside(actor.x+direction,actor.y)){
                int opposite=TurtleRun(actor,-direction,out var oppositeBlocker,out bool oppositeBlocked);
                if(opposite>0||oppositeBlocked){direction=-direction;distance=opposite;blocker=oppositeBlocker;blocked=oppositeBlocked;}
            }
            int from=actor.x,to=from+direction*distance,row=actor.y;
            const float rollStart=.18f;
            float unroll=rollStart+distance*.12f+(blocked?.16f:0);
            var step=Start("cartTravel",0,"Turtle retracts, rolls and emerges");
            step.turtleRoll=new TurtleRollActivation{actorId=actor.id,row=row,direction=direction,fromX=from,toX=to,
                sourceKind=contact.SourceKind??"match",sourceId=source,rollStart=rollStart,unrollStart=unroll};
            int travelled=distance;bool stoppedEarly=false;
            for(int cell=1;cell<=distance;cell++){
                int x=from+direction*cell;
                float time=rollStart+cell*.12f;
                if(snow!=null)ClearSnow(x,row,step,time,key);
                var target=At(x,row);if(target==null)continue;
                if(target.family=="gem")RemoveGem(target,step,time,"cart");
                else if(target.family=="power"&&!WatchLanternLocksPower(target))ConsumeTurtlePower(target,actor,step,time,source);
                else if(TurtleMatchDamageable(target))Hit(target,step,time,key,true,-1);
                // A revealed payload or surviving shared owner still owns its
                // cell. The shell never overlaps it or strikes it twice.
                if(At(from+direction*cell,row)!=null){
                    travelled=cell-1;stoppedEarly=true;unroll=time+.04f;break;
                }
            }
            if(!stoppedEarly&&blocker!=null)Hit(blocker,step,rollStart+(distance+1)*.12f,key,true,-1);
            to=from+direction*travelled;
            step.turtleRoll.toX=to;step.turtleRoll.unrollStart=unroll;step.duration=Math.Max(step.duration,unroll+.18f);
            if(travelled>0){Pieces.Remove(Key(from,row));actor.x=to;Pieces.Add(Key(to,row),actor);}
            step.motion.Add(new Motion{id=actor.id,fromX=from,fromY=row,toX=to,toY=row,delay=rollStart,seconds=Math.Max(.001f,travelled*.12f)});
            Finish(step,result);
        }

        bool DeliverMillCarts(TurnResult result)
        {
            if(!Goals.TryGetValue("millcart",out int remaining)||remaining==0)return false;
            var arrivals=Pieces.Values.Where(piece=>piece.family=="millcart"&&IsBottomOfActiveColumn(piece.x,piece.y))
                .OrderBy(piece=>piece.x).ToArray();
            if(arrivals.Length==0)return false;

            var step=Start("cartExit",.42f,"Mill Cart reaches the exit");
            foreach(var cart in arrivals)
            {
                RemoveGem(cart,step,.12f,"obstacle");
                GoalDelta("millcart",-1);
            }
            Finish(step,result);
            return true;
        }

        void ValidateCisternOpening(){
            var cisterns = Level.obstacles.Where(obstacle => obstacle.family == "cistern").ToArray();
            if(cisterns.Length==0){
                if(Goals.ContainsKey("cistern"))throw new ArgumentException("Rainwater Cistern goal has no obstacle");
                return;
            }
            if(!Level.UsesReferenceCampaign||Level.floorTransportVersion!=3||Level.soilMode||Level.refillBelowFixedObstacles||
                !Goals.TryGetValue("cistern",out int count)||count!=cisterns.Length||
                !Goals.TryGetValue("floor",out int floor)||floor<=0||
                cisterns.Any(cistern=>cistern.hp!=2||!Inside(cistern.x,cistern.y)||CoveredFloor.Contains(Key(cistern.x,cistern.y))))
                throw new ArgumentException("Rainwater Cisterns require a dry cell and paired Chapter 2 rainwater and cistern goals");
        }

        bool HitCistern(Piece p,BoardStep step,float time,string activation){
            int hp=p.hp;
            var prior=step.damage.LastOrDefault(damage=>damage.id==p.id);
            if(prior!=null)time=Math.Max(time,prior.time+.16f);
            p.hp--;
            step.damage.Add(new Damage{id=p.id,x=p.x,y=p.y,family=p.family,beforeHP=hp,afterHP=p.hp,time=time,activation=activation});
            step.duration=Math.Max(step.duration,time+.30f);
            if(p.hp>0)return true;

            int ownCell=Key(p.x,p.y);
            Pieces.Remove(ownCell);
            GoalDelta("cistern",-1);
            var old=p.Copy();old.hp=hp;
            step.removed.Add(new Removed{piece=old,time=time,cause="obstacle"});
            step.collections.Add(new GoalCollection{family=p.family,x=p.x,y=p.y,launch=time+.10f,arrival=time+.42f});
            step.duration=Math.Max(step.duration,time+.45f);
            var wetCells=new List<int>{ownCell};
            foreach(var offset in D){
                int x=p.x+offset.x,y=p.y+offset.y;
                if(Inside(x,y))wetCells.Add(Key(x,y));
            }
            CoverFloor(wetCells,step,time+.10f);
            return true;
        }

        bool HitSwordRack(Piece rack,BoardStep step,float time,string activation){
            var prior=step.damage.LastOrDefault(damage=>damage.id==rack.id);
            if(prior!=null)time=Math.Max(time,prior.time+.16f);
            int before=rack.hp;
            rack.hp--;
            var members=Pieces.Values.Where(piece=>piece.ownerId==rack.id).ToArray();
            foreach(var member in members)member.hp=rack.hp;
            step.damage.Add(new Damage{id=rack.id,x=rack.x,y=rack.y,family=rack.family,beforeHP=before,afterHP=rack.hp,time=time,activation=activation});
            // Opening the doors reveals all ten swords. Later contacts each
            // collect one sword; a broad footprint still hits its owner once.
            if(before<=10){
                int slot=rack.hp;
                GoalDelta("sword",-1);
                step.collections.Add(new GoalCollection{family="sword",x=rack.x,y=rack.y,
                    offsetX=SwordRackSlots.OffsetX(slot),offsetY=SwordRackSlots.OffsetY(slot),
                    launch=time+SwordRackSlots.ReleaseDelay,arrival=time+.58f});
            }
            if(rack.hp==0){
                foreach(var member in members)Pieces.Remove(Key(member.x,member.y));
                var old=rack.Copy();old.hp=before;
                step.removed.Add(new Removed{piece=old,time=time,cause="obstacle"});
            }
            step.duration=Math.Max(step.duration,time+.8f);
            return true;
        }

        void ValidateConcealedPumpkins(){
            var cells=Level.concealedPumpkinCells;
            if(cells==null||cells.Length==0)return;
            if(Level.chapterTwoReferenceVersion!=1||!Goals.TryGetValue("pumpkin",out int pumpkins)||pumpkins<cells.Length||
                cells.Any(cell=>cell==null||!Inside(cell.x,cell.y)||!Level.obstacles.Any(obstacle=>
                    obstacle.family=="violet"&&obstacle.x==cell.x&&obstacle.y==cell.y))||
                cells.Select(cell=>Key(cell.x,cell.y)).Distinct().Count()!=cells.Length)
                throw new ArgumentException("Concealed Pumpkins require distinct authored foliage cells and a versioned Pumpkin goal");
        }

        void RevealConcealedPumpkin(Piece cover,BoardStep step,string activation){
            if(cover.family!="violet"||Level.concealedPumpkinCells==null||
                !Level.concealedPumpkinCells.Any(cell=>cell.x==cover.x&&cell.y==cover.y))return;
            var pumpkin=new Piece{x=cover.x,y=cover.y,family="pumpkin",hp=2};
            Add(pumpkin);
            // The contact that removes the foliage is absorbed by that cover.
            // Later independent activations may damage the revealed Pumpkin.
            acceptedDamage.Add(activation+"/"+pumpkin.id);
            step.created.Add(pumpkin.Copy());
        }

        bool HitAdvanced(Piece p,BoardStep step,float time,string activation,bool direct=false,int color=-1){
            if(HitReferenceSourceObstacle(p,step,time,activation,direct))return true;
            if(p.family=="swordrack")return HitSwordRack(p,step,time,activation);
            if(p.family=="cistern")return HitCistern(p,step,time,activation);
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
                        RevealConcealedMummy(box,step,activation);
                        if(Level.concealedKnightCells?.Any(c=>c.x==box.x && c.y==box.y)==true){
                            var knight=new Piece{x=box.x,y=box.y,family="ironseal",hp=1};
                            Add(knight);acceptedDamage.Add(activation+"/"+knight.id);step.created.Add(knight.Copy());
                        }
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
            if((p.family=="crystal"||p.family=="emerald")&&p.hp>0){
                int tip=p.family=="emerald"&&p.horizontal?Key(p.x+(p.reverse?-p.hp:p.hp),p.y):Key(p.x,p.y+(p.reverse?-p.hp:p.hp));
                Pieces.Remove(tip);
                RevealConcealedGuardian(tip,step,activation);
            }
            if(p.family=="cabinet"&&before<5){
                int slot=4-before;GoalDelta("rainlight",-1);step.collections.Add(new GoalCollection{family="rainlight",x=p.x,y=p.y,offsetX=.5f+(slot%2==0?-.345f:.345f),offsetY=.5f+(slot<2?.24f:-.36f),launch=time+.1f,arrival=time+.82f});
                step.duration=Math.Max(step.duration,time+1.1f);
            }
            if(p.hp==0){
                foreach(var member in members)Pieces.Remove(Key(member.x,member.y));
                if(p.family=="emerald")RevealConcealedGuardian(Key(p.x,p.y),step,activation);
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
