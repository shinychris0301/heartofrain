using System;
using System.Linq;
using System.Collections.Generic;
namespace HeartOfTheRain.M46 {
    public enum BoosterKind { Hammer, Axe, Ram, Atlas }
    [Serializable] public sealed class BoosterInventory {
        public int hammer=3,axe=3,ram=3,atlas=3;
        public int Count(BoosterKind k){switch(k){case BoosterKind.Hammer:return hammer;case BoosterKind.Axe:return axe;case BoosterKind.Ram:return ram;default:return atlas;}}
        internal void Spend(BoosterKind k){switch(k){case BoosterKind.Hammer:hammer--;break;case BoosterKind.Axe:axe--;break;case BoosterKind.Ram:ram--;break;case BoosterKind.Atlas:atlas--;break;}}
    }
    [Serializable] public sealed class BoosterPlan {
        public BoosterKind kind;public int x,y,columns,rows;
        public float duration;public Contact[] contacts;
        public static string Name(BoosterKind k){switch(k){case BoosterKind.Hammer:return "Mason's Hammer";case BoosterKind.Axe:return "Woodcutter's Axe";case BoosterKind.Ram:return "Channel Ram";default:return "Daria's Atlas";}}
        public static float HitTime(BoosterKind k,int x,int y,int rows){return k==BoosterKind.Hammer?.80f:k==BoosterKind.Axe?.64f+(rows-1-y)*.065f:.64f+x*.065f;}
        public static BoosterPlan Build(BoardModel b,BoosterKind k,int x,int y){
            var p=new BoosterPlan{kind=k,x=x,y=y,columns=b.Level.columns,rows=b.Level.rows};
            p.duration=k==BoosterKind.Hammer?1.55f:k==BoosterKind.Atlas?2.75f:1.3f+Math.Max(p.columns,p.rows)*.065f;
            if(k==BoosterKind.Atlas){p.contacts=Array.Empty<Contact>();return p;}
            var contacts=new List<Contact>();
            foreach(int cell in b.Active){
                int cx=cell%p.columns,cy=cell/p.columns;
                if(k!=BoosterKind.Ram&&cx!=x||k!=BoosterKind.Axe&&cy!=y)continue;
                if(!b.Pieces.ContainsKey(cell)&&!b.IsExposedBoosterSoil(cell)&&!b.CanClearPetal(cx,cy)&&!b.CanClearSnow(cx,cy))continue;
                contacts.Add(new Contact{x=cx,y=cy,time=HitTime(k,cx,cy,p.rows),activation="booster"});
            }
            p.contacts=contacts.OrderBy(c=>c.time).ToArray();
            return p;
        }
    }
    public sealed partial class BoardModel {
        internal bool IsExposedBoosterSoil(int cell)=>Level.soilClearVersion443>0&&CanClearSoilWithPower&&
            !CoveredFloor.Contains(cell)&&!Pieces.ContainsKey(cell);

        bool CanAffectWithBooster(Contact contact){
            var piece=At(contact.x,contact.y);
            if(UnderBlueprint(piece)||CanClearSnow(contact.x,contact.y)||CanClearPetal(contact.x,contact.y))return true;
            if(piece==null)return IsExposedBoosterSoil(Key(contact.x,contact.y));
            if(TurtleRollEnabled&&piece.family=="millcart")return true;
            // Same rule as power damage: a finished Locker or an emptied Coil cannot react,
            // so a tool aimed only at such pieces is refused instead of being spent.
            if(Level.UsesChapterThreeObstacles&&!ChapterThreeTargetNeeded(piece))return false;
            if(WatchLanternLocksPower(piece)||piece.family=="watchlantern"&&piece.hp==1)return false;
            return piece.family!="spiketrap"&&!IgnoresObstacleHit(piece)&&(!CameraBindingEnabled||piece.family!="camera"&&!piece.CameraBound);
        }
        // This tutorial action is part of the board state, not player stock.
        // A settled checkpoint records it so a resumed attempt cannot repeat it.
        public TurnResult UseFreeOpeningAtlas(){
            if(!OpeningAtlasPending||Turn!=0||Moves!=Level.movesProposal)return new TurnResult{reason="Free Atlas already used or unavailable"};
            usingOpeningAtlas=true;try{var free=new BoosterInventory{hammer=0,axe=0,ram=0,atlas=1};var result=UseBooster(BoosterKind.Atlas,0,0,free);if(result.accepted)openingAtlasUsed=true;return result;}finally{usingOpeningAtlas=false;}
        }
        public TurnResult UseFreeOpeningHammer(int x,int y){
            if(!OpeningHammerPending||x!=Level.freeOpeningHammerX||y!=Level.freeOpeningHammerY||Turn!=0||Moves!=Level.movesProposal||At(x,y)?.family!="crate"||At(x,y)?.hp!=1)return new TurnResult{reason="Tap the highlighted crate with the free Hammer"};
            usingOpeningHammer=true;try{var stock=new BoosterInventory{hammer=1,axe=0,ram=0,atlas=0};var result=UseBooster(BoosterKind.Hammer,x,y,stock);if(result.accepted)openingHammerUsed=true;return result;}finally{usingOpeningHammer=false;}
        }
        public TurnResult UseFreeOpeningRam(){
            if(!OpeningRamPending)return new TurnResult{reason="Opening Ram already used"};
            int row=Level.freeOpeningRamRow;
            if(Turn!=0||Moves!=Level.movesProposal||
                Enumerable.Range(0,Level.columns).Any(x=>At(x,row)?.family!="crate"))
                return new TurnResult{reason="Opening Ram row is unavailable"};
            usingOpeningRam=true;
            try{
                var stock=new BoosterInventory{hammer=0,axe=0,ram=1,atlas=0};
                var result=UseBooster(BoosterKind.Ram,Level.columns/2,row,stock);
                if(result.accepted)openingRamUsed=true;
                return result;
            }finally{usingOpeningRam=false;}
        }
        public TurnResult UseFreeOpeningAxe(){
            if(!OpeningAxePending)return new TurnResult{reason="Opening Axe already used"};
            int column=Level.freeOpeningAxeColumn;
            // Level 23 opens a violet bank; Level 22 opens a crate bank.
            string openingFamily=Level.globalLevel==23?"violet":"crate";
            if(Turn!=0||Moves!=Level.movesProposal||
                Enumerable.Range(0,Level.rows).Where(y=>Inside(column,y)).Any(y=>At(column,y)?.family!=openingFamily))
                return new TurnResult{reason="Opening Axe column is unavailable"};
            usingOpeningAxe=true;
            try{
                var stock=new BoosterInventory{hammer=0,axe=1,ram=0,atlas=0};
                var result=UseBooster(BoosterKind.Axe,column,Level.rows/2,stock);
                if(result.accepted)openingAxeUsed=true;
                return result;
            }finally{usingOpeningAxe=false;}
        }
        // Called only on a stable board. Selection/cancel are presentation-only;
        // inventory is charged exactly once after a valid plan has been accepted.
        public TurnResult UseBooster(BoosterKind kind,int x,int y,BoosterInventory inventory,Func<bool> authorizeSpend=null){
            var result=new TurnResult();
            if(LockerLessonRocket()!=null){result.reason="Tap the highlighted Rocket";return result;}
            if(LaserOpeningPending442){result.reason="Complete the laser tutorial first";return result;}
            if(MillCartOpeningPending){result.reason="Use the highlighted tutorial swap";return result;}
            if(OpeningAtlasPending&&!usingOpeningAtlas){result.reason="Use the free Atlas first";return result;}
            if(OpeningHammerPending&&!usingOpeningHammer){result.reason="Use the free Hammer first";return result;}
            if(OpeningRamPending&&!usingOpeningRam){result.reason="Use the free Ram first";return result;}
            if(OpeningAxePending&&!usingOpeningAxe){result.reason="Use the free Axe first";return result;}
            if(!Enum.IsDefined(typeof(BoosterKind),kind)||inventory==null||inventory.Count(kind)<=0){result.reason="No booster available";return result;}
            if(Status!="Playing"){result.reason="The board is not ready";return result;}
            if(kind!=BoosterKind.Atlas&&!Inside(x,y)){result.reason="Choose an active cell";return result;}
            // Same-turn protections end when the previous move settles (BeginTurn clears them
            // for a swap). Without this, coins a Safe revealed last move refused the Hammer.
            protectedSafeCoins.Clear();protectedSwapBirths.Clear();
            var plan=BoosterPlan.Build(this,kind,x,y);
            if(kind!=BoosterKind.Atlas&&!plan.contacts.Any(CanAffectWithBooster)){result.reason="No affected pieces";return result;}
            var step=Start("booster",plan.duration,BoosterPlan.Name(kind));step.booster=plan;
            if(kind==BoosterKind.Atlas){
                var originals=authorizeSpend==null?null:Pieces.Values.Where(p=>p.Swappable&&!WatchLanternLocksPower(p)).Select(p=>new {piece=p,x=p.x,y=p.y}).ToArray();uint beforeRandom=random;
                if(!AtlasPermutation(step)){result.reason="No legal rearrangement found; booster retained";return result;}
                if(!Authorize(authorizeSpend)){
                    foreach(var old in originals)Pieces.Remove(Key(old.piece.x,old.piece.y));foreach(var old in originals){old.piece.x=old.x;old.piece.y=old.y;Pieces.Add(Key(old.x,old.y),old.piece);}random=beforeRandom;
                    result.reason="Could not save. Please try again.";return result;
                }
                result.accepted=true;inventory.Spend(kind);Finish(step,result);return result;
            }
            if(!Authorize(authorizeSpend)){result.reason="Could not save. Please try again.";return result;}
            activationSerial=0;ghostsReleasedThisTurn=0;cabinetHitsThisTurn=0;acceptedDamage.Clear();pending.Clear();pendingTurtleRolls.Clear();queued.Clear();mossHit=false;
            floorCarriers.Clear();ResetFloorWaves409();
            result.accepted=true;inventory.Spend(kind);string id=ActivationId("manual_"+kind);
            foreach(var c in plan.contacts){BeginLayerContact(step,id);ClearSurfaceLayers(c.x,c.y,step,c.time,id);Hit(At(c.x,c.y),step,c.time,id,true,-1);if(Level.soilClearVersion443>0)CoverFloor(new[]{Key(c.x,c.y)},step,c.time,id);}
            // A tool does not advance the overgrowth clock, but moss it damaged
            // breaks the quiet streak exactly as a move would.
            Finish(step,result);Settle(result,new HashSet<int>(),false);if(mossHit)QuietMoves=0;return result;
        }
        static bool Authorize(Func<bool> authorize){try{return authorize==null||authorize();}catch(Exception){return false;}}
        bool AtlasPermutation(BoardStep step){
            // The same piece IDs, colors and power-ups move; no recoloring.
            // Crates, jars, fixed obstacles and voids never enter the permutation.
            var pieces=Pieces.Values.Where(p=>p.Swappable&&!WatchLanternLocksPower(p)).OrderBy(p=>p.id).ToArray();
            if(pieces.Length<3)return false;
            uint priorRandom=random;var cells=pieces.Select(p=>new Cell(p.x,p.y)).ToArray();
            // A rejected paid shuffle retains the charge. The mandatory opening has
            // to succeed before the board accepts any move. Its authored seed has a
            // verified legal permutation for every selectable starting-power set.
            const int attemptsPerSeed=800;
            uint refillRandom=priorRandom;
            int limit=usingOpeningAtlas?2*attemptsPerSeed:attemptsPerSeed;
            for(int attempt=0;attempt<limit;attempt++){
                if(attempt==attemptsPerSeed){refillRandom=random;random=(uint)Math.Max(1,Level.tileSeed);}
                foreach(var p in pieces)Pieces.Remove(Key(p.x,p.y));
                var order=Enumerable.Range(0,pieces.Length).ToArray();
                for(int i=order.Length-1;i>0;i--){int j=Rand(i+1),tmp=order[i];order[i]=order[j];order[j]=tmp;}
                int moved=0;
                for(int i=0;i<pieces.Length;i++){var p=pieces[i];p.x=cells[order[i]].x;p.y=cells[order[i]].y;Pieces.Add(Key(p.x,p.y),p);if(order[i]!=i)moved++;}
                if(moved>=Math.Max(2,pieces.Length/2)&&Matches(null).Count==0&&LegalSwaps().Count>0){
                    if(attempt>=attemptsPerSeed)random=refillRandom;
                    for(int i=0;i<pieces.Length;i++)step.motion.Add(new Motion{id=pieces[i].id,fromX=cells[i].x,fromY=cells[i].y,toX=pieces[i].x,toY=pieces[i].y});
                    return true;
                }
            }
            foreach(var p in pieces)Pieces.Remove(Key(p.x,p.y));
            for(int i=0;i<pieces.Length;i++){pieces[i].x=cells[i].x;pieces[i].y=cells[i].y;Pieces.Add(Key(pieces[i].x,pieces[i].y),pieces[i]);}
            random=priorRandom;return false;
        }
    }
}
