using System;
using System.Linq;
namespace HeartOfTheRain.M46 {
    [Serializable] public sealed class BoardCheckpoint {
        public int[] pumpkinReserveByColumn, mummyReserveByColumn, guardianReserveByColumn;
        public int version=1,columns,rows,nextId,quietMoves,growthUsed,activationSerial,powerOrigin,seekerBirthCount;
        public int tilePaletteVersion,remainingEggReserve,remainingKnightReserve,pendingVolts;
        public int[] knightReserveByColumn;
        public int[] deferredStartingPowers;
        public string levelId,lastContinue;public uint random;public bool mossHit,startingPowersApplied,openingAtlasUsed,openingRamUsed,openingAxeUsed,openingHammerUsed;public float powerStart;
        public BoardSnapshot board;public string[] acceptedDamage;public int[] queued;
    }
    public sealed partial class BoardModel {
        string lastContinue;
        // Only settled boards can be checkpointed. Geometry remains owned by
        // the approved level asset; the checkpoint retains RNG and identities.
        public BoardCheckpoint Checkpoint(){
            if(pending.Count!=0||pendingTurtleRolls.Count!=0)throw new InvalidOperationException("The resolver is still active");
            Validate();return new BoardCheckpoint{guardianReserveByColumn=(int[])guardianReserve?.Clone(),mummyReserveByColumn=(int[])mummyReserve?.Clone(),pumpkinReserveByColumn=pumpkinReserve==null?null:(int[])pumpkinReserve.Clone(),deferredStartingPowers=deferredStartingPowers==null?null:(int[])deferredStartingPowers.Clone(),tilePaletteVersion=Level.tilePaletteVersion,pendingVolts=pendingVolts,remainingKnightReserve=remainingKnightReserve,knightReserveByColumn=knightReserveByColumn==null?null:(int[])knightReserveByColumn.Clone(),remainingEggReserve=remainingEggReserve,version=Level.IsChapterTen?18:Level.IsChapterNine?17:Level.IsChapterEight?16:Level.IsChapterSeven?15:Level.IsChapterSix?14:Level.IsChapterFive?13:Level.IsChapterFour?12:Level.IsChapterThree?11:Level.referenceEggReserve>0?10:Level.freeOpeningAtlas?9:Level.cabinetColorVersion==1?8:Level.emeraldSleeveLayers>0?7:Level.freeOpeningHammer?6:Level.freeOpeningAxe?5:Level.freeOpeningRam?4:Level.obstacles.Any(o=>o.family=="safe")?3:CoveredFloor.Count>0||ReferenceSourceFloorPending?2:1,levelId=Level.id,columns=Level.columns,rows=Level.rows,board=Snapshot(),random=random,nextId=nextId,quietMoves=QuietMoves,growthUsed=GrowthUsed,mossHit=mossHit,startingPowersApplied=startingPowersApplied,openingAtlasUsed=openingAtlasUsed,openingRamUsed=openingRamUsed,openingAxeUsed=openingAxeUsed,openingHammerUsed=openingHammerUsed,activationSerial=activationSerial,powerOrigin=powerOrigin,powerStart=powerStart,seekerBirthCount=seekerBirthCount,lastContinue=lastContinue,acceptedDamage=acceptedDamage.OrderBy(s=>s,StringComparer.Ordinal).ToArray(),queued=queued.OrderBy(v=>v).ToArray()};
        }
        public static BoardModel FromCheckpoint(LevelData level,BoardCheckpoint state){
            if(state!=null&&state.tilePaletteVersion==1)return FromGameplayCheckpoint402(level,state);
            return FromCheckpointCore402(level,state,level.tilePaletteVersion==1?RegularTiles402.Mapping(level):null);
        }
        static BoardModel FromCheckpointCore402(LevelData level,BoardCheckpoint state,int[] map){
            if(state!=null&&(state.tilePaletteVersion<0||state.tilePaletteVersion>1))throw new InvalidOperationException("Unsupported tile palette checkpoint");
            bool sourceFloor=level.chapterTwoReferenceVersion==1&&level.goals!=null&&
                level.goals.Any(goal=>goal.family=="floor")&&level.obstacles!=null&&
                (level.obstacles.Any(obstacle=>obstacle.family=="syrupbottle") || level.UsesChapterThreeObstacles && level.referenceVault?.payload?.Any(p=>p.family=="syrupbottle")==true);
            int initialFloorCount=level.coveredFloorCells?.Length??0;
            bool hasFloor=initialFloorCount>0||sourceFloor||level.EntireSoilBoard;
            bool hasSafe=level.obstacles!=null&&level.obstacles.Any(o=>o.family=="safe");
            if(state==null||state.version!=(level.IsChapterTen?18:level.IsChapterNine?17:level.IsChapterEight?16:level.IsChapterSeven?15:level.IsChapterSix?14:level.IsChapterFive?13:level.IsChapterFour?12:level.IsChapterThree?11:level.referenceEggReserve>0?10:level.freeOpeningAtlas?9:level.cabinetColorVersion==1?8:level.emeraldSleeveLayers>0?7:level.freeOpeningHammer?6:level.freeOpeningAxe?5:level.freeOpeningRam?4:hasSafe?3:hasFloor?2:1)||state.levelId!=level.id||state.columns!=level.columns||state.rows!=level.rows||state.random==0||state.board==null||state.board.pieces==null||state.board.goals==null||state.nextId<1||state.quietMoves<0||state.growthUsed<0||state.seekerBirthCount<0||state.board.turn<0||state.board.moves<0)throw new InvalidOperationException("Invalid board checkpoint");
            if(hasFloor&&(state.board.coveredFloorCells?.Length??0)<initialFloorCount)throw new InvalidOperationException("Missing covered floor state");
            if(!hasFloor&&state.board.coveredFloorCells!=null&&state.board.coveredFloorCells.Length>0)throw new InvalidOperationException("Unexpected covered floor state");
            var model=new BoardModel(level);model.Pieces.Clear();model.Goals.Clear();
            model.RestoreChapterFourFloor(state.board);
            model.RestoreSpikeTraps(state.board.spikeTrapCells);
            model.RestoreDiamondKeys(state.board.diamondKeyCells);
            model.RestoreWinter(state.board);
            model.RestoreGuardianReserve(state.guardianReserveByColumn);
            if(hasFloor){model.CoveredFloor.Clear();foreach(var c in state.board.coveredFloorCells??Array.Empty<Cell>()){if(c==null||!model.Inside(c.x,c.y)||!model.CoveredFloor.Add(model.Key(c.x,c.y)))throw new InvalidOperationException("Invalid covered floor checkpoint");}foreach(var c in level.coveredFloorCells??Array.Empty<Cell>())if(!model.CoveredFloor.Contains(model.Key(c.x,c.y)))throw new InvalidOperationException("Covered floor seed was lost");}
            foreach(var p in state.board.pieces){if(p==null||p.id<1||p.id>=state.nextId)throw new InvalidOperationException("Invalid checkpoint identity");var copy=p.Copy();if(copy.family=="gem"&&(copy.color<0||copy.color>5))throw new InvalidOperationException("Invalid checkpoint tile color");if(map!=null&&state.tilePaletteVersion==0&&(copy.family=="gem"||copy.family=="power")&&copy.color>=0&&copy.color<6)copy.color=map[copy.color];model.Pieces.Add(model.Key(p.x,p.y),copy);}
            foreach(var goal in state.board.goals)model.Goals.Add(goal.family,goal.count);
            if(!model.Goals.Keys.OrderBy(k=>k).SequenceEqual(level.goals.Select(g=>g.family).OrderBy(k=>k)))throw new InvalidOperationException("Checkpoint goals changed");
            model.pendingVolts=state.pendingVolts;model.RestoreKnightReserve(state);model.RestoreReferenceEggReserve(state);model.RestoreMummyReserve(state);model.random=state.random;model.nextId=state.nextId;model.Moves=state.board.moves;model.Turn=state.board.turn;model.Status=state.board.status;model.QuietMoves=state.quietMoves;model.GrowthUsed=state.growthUsed;model.seekerBirthCount=state.seekerBirthCount;model.mossHit=state.mossHit;model.activationSerial=state.activationSerial;model.powerOrigin=state.powerOrigin;model.powerStart=state.powerStart;model.lastContinue=state.lastContinue;
            foreach(var s in state.acceptedDamage??new string[0])model.acceptedDamage.Add(s);foreach(int id in state.queued??new int[0])model.queued.Add(id);
            model.startingPowersApplied=state.startingPowersApplied;model.openingAtlasUsed=state.openingAtlasUsed;
            model.RestoreDeferredStartingPowers(state.deferredStartingPowers);
            if(level.freeOpeningAtlas){if(!model.openingAtlasUsed&&(model.Turn!=0||model.Moves!=level.movesProposal||model.Goals["rainlight"]!=64||model.Pieces.Values.Any(p=>p.family=="power")||model.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5)!=16))throw new InvalidOperationException("Invalid pending Atlas checkpoint");}else if(model.openingAtlasUsed)throw new InvalidOperationException("Unexpected opening Atlas checkpoint");model.openingRamUsed=state.openingRamUsed;model.openingAxeUsed=state.openingAxeUsed;model.openingHammerUsed=state.openingHammerUsed;
            if(level.freeOpeningHammer){var target=model.At(level.freeOpeningHammerX,level.freeOpeningHammerY);if(!model.openingHammerUsed&&(model.Turn!=0||model.Moves!=level.movesProposal||target?.family!="crate"||target.hp!=1)||model.openingHammerUsed&&target?.family=="crate")throw new InvalidOperationException("Invalid opening Hammer checkpoint");}else if(model.openingHammerUsed)throw new InvalidOperationException("Unexpected opening Hammer checkpoint");
            if(level.freeOpeningRam){
                int rowCrates=Enumerable.Range(0,level.columns).Count(x=>model.At(x,level.freeOpeningRamRow)?.family=="crate");
                if(!model.openingRamUsed&&(model.Turn!=0||model.Moves!=level.movesProposal||rowCrates!=level.columns)||
                    model.openingRamUsed&&rowCrates!=0)
                    throw new InvalidOperationException("Invalid opening Ram checkpoint");
            }else if(model.openingRamUsed)throw new InvalidOperationException("Unexpected opening Ram checkpoint");
            if(level.freeOpeningAxe){
                string family=level.globalLevel==23?"violet":"crate";int expected=level.globalLevel==23?10:9;
                int columnTargets=Enumerable.Range(0,level.rows).Count(y=>model.Inside(level.freeOpeningAxeColumn,y)&&model.At(level.freeOpeningAxeColumn,y)?.family==family);
                if(!model.openingAxeUsed&&(model.Turn!=0||model.Moves!=level.movesProposal||columnTargets!=expected)||
                    model.openingAxeUsed&&columnTargets!=0)
                    throw new InvalidOperationException("Invalid opening Axe checkpoint");
            }else if(model.openingAxeUsed)throw new InvalidOperationException("Unexpected opening Axe checkpoint");
            if(level.tilePaletteVersion==1 && (!level.UsesChapterThreeObstacles || state.tilePaletteVersion==0))
                model.RepairTilePalette402();
            model.RestoreCoopPhase();
            model.Validate();return model;
        }
        // The caller has committed a durable receipt first. An absolute move
        // state and command identity make replay safe without resetting RNG.
        public void ApplyContinue(string operation,int movesAfter){
            if(string.IsNullOrEmpty(operation)||movesAfter<1||movesAfter>999)throw new ArgumentException("Invalid continue receipt");
            if(lastContinue==operation)return;
            if(Status!="Out of moves"||Moves!=0||AllGoalsComplete||pending.Count!=0)throw new InvalidOperationException("This board cannot continue");
            Moves=movesAfter;Status="Playing";lastContinue=operation;
            // Settle checks for a legal move only while moves remain, so the exhausted board was never checked.
            // Purchased moves get a playable board through the ordinary deterministic reshuffle (owner decision,
            // 30 November 2026); a board that already has a move keeps its exact pieces and RNG.
            if(!Pieces.Values.Any(CanActivatePower)&&!HasLegalSwap())Shuffle(new TurnResult());
            Validate();
        }
    }
}
