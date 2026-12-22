using System;
using System.Linq;
using System.Collections.Generic;
namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        bool startingPowersApplied;
        int[] deferredStartingPowers;

        int StartingPowerDeliveryTurn
        {
            get
            {
                // The first explosion opens the only ordinary tile slots in the reward round.
                if (Level.IsRewardRound) return 1;
                if (Level.IsChapterFiveReference && Level.globalLevel==231) return 2;
                if (Level.IsChapterFiveReference && Level.globalLevel==235) return 1;
                if (!Level.IsChapterFour || Level.chapterFourReferenceVersion != 1) return 0;
                if (Level.globalLevel == 161) return 2;
                return Level.globalLevel == 182 ? 1 : 0;
            }
        }
        public static int StartingPowerCapacity(LevelData level)
        {
            if(level?.initialTiles==null||level.IsRewardRound)return 4;
            if(level.millCartOpeningSwap?.Length!=2 && level.guardianSealVersion442!=1)
                return Math.Min(4,level.initialTiles.Length);
            return Math.Min(4,new BoardModel(level).StartingPowerGems().Count());
        }

        IEnumerable<Piece> StartingPowerGems()
        {
            var gems=Pieces.Values.Where(p=>p.family=="gem"&&!LaserOpeningProtected442(p.x,p.y));
            if(!MillCartOpeningPending)return gems;
            var first=Level.millCartOpeningSwap[0];
            var second=Level.millCartOpeningSwap[1];
            var a=At(first.x,first.y);
            var b=At(second.x,second.y);
            var protectedCells=new HashSet<int>{Key(a.x,a.y),Key(b.x,b.y)};
            Exchange(a,b);
            try
            {
                foreach(var match in Matches(new HashSet<int>{a.id,b.id}))protectedCells.UnionWith(match.cells);
            }
            finally { Exchange(a,b); }
            return gems.Where(p=>!protectedCells.Contains(Key(p.x,p.y)));
        }
        // Atomic, one-shot grant on a fresh board. Delivery never spends a move.
        public bool TryPlaceStartingPowers(int[] kinds,out string error) =>
            TryPlaceStartingPowers(kinds,out error,out _);

        public bool TryPlaceStartingPowers(int[] kinds,out string error,out TurnResult bloomOpening)
        {
            bloomOpening=null;
            error="";kinds=kinds??new int[0];
            if(startingPowersApplied||Turn!=0||Status!="Playing"){error="Starting powers can only be granted once on a fresh board.";return false;}
            if(!ValidStartingPowers(kinds)){error="Unsupported starting powers.";return false;}
            var gems=OrderedStartingPowerGems();
            if(!Level.IsRewardRound && gems.Count<kinds.Length){error="This board has too few available gem cells.";return false;}
            if(kinds.Length>0 && StartingPowerDeliveryTurn>0)
                deferredStartingPowers=(int[])kinds.Clone();
            else if(kinds.Length>0 && GoalPending("bloom"))
            {
                var opening=new TurnResult();
                var delivery=Start("startingPowers",.60f,"Starting powers");
                foreach(var piece in PlaceStartingPowers(gems,kinds))delivery.created.Add(piece.Copy());
                Finish(delivery,opening);
                if(CaptureLandedBloomPowers(opening))
                {
                    Settle(opening,new HashSet<int>(),false);
                    bloomOpening=opening;
                }
            }
            else PlaceStartingPowers(gems,kinds);
            startingPowersApplied=true;Validate();return true;
        }

        static bool ValidStartingPowers(int[] kinds) => kinds.Length<=4 && kinds.All(k=>k==4||k==21||k==7||k==16);

        List<Piece> OrderedStartingPowerGems()
        {
            float cx=(Level.columns-1)*.5f,cy=(Level.rows-1)*.5f;
            return StartingPowerGems().OrderBy(p=>Math.Abs(p.x-cx)+Math.Abs(p.y-cy)).ThenBy(p=>Key(p.x,p.y)).ToList();
        }

        List<Piece> PlaceStartingPowers(List<Piece> gems,int[] kinds,bool afterLesson=false)
        {
            var chosen=new List<Piece>();
            foreach(int kind in kinds)
            {
                Piece pick=afterLesson?RecordedStartingPowerCell(kind,chosen.Count):null;
                if(pick==null || !gems.Contains(pick))
                {
                    if(chosen.Count==0)pick=gems[0];
                    else if(chosen.Count==1&&kinds[0]==4&&kind==21)
                        pick=gems.OrderBy(p=>Math.Abs(p.x-chosen[0].x)+Math.Abs(p.y-chosen[0].y)).ThenBy(p=>Key(p.x,p.y)).First();
                    else pick=gems.OrderByDescending(p=>chosen.Min(q=>Math.Abs(p.x-q.x)+Math.Abs(p.y-q.y))).ThenBy(p=>Key(p.x,p.y)).First();
                }
                chosen.Add(pick);gems.Remove(pick);
            }
            for(int i=0;i<chosen.Count;i++){
                chosen[i].family="power";
                chosen[i].power=afterLesson && Level.globalLevel==182 && kinds[i]==4 ? 5 : kinds[i];
                chosen[i].color=-1;
            }
            return chosen;
        }

        Piece RecordedStartingPowerCell(int kind,int index)
        {
            // Three powers from the post-lesson chest land beside the left, middle
            // and right beds. Keep the actual player's purchased power kinds.
            if(Level.globalLevel==231 && Level.columns==9 && index<3)
                return index==0 ? At(1,2) : index==1 ? At(3,2) : At(7,4);
            if(Level.globalLevel==161 && kind==4) return At(8,9);
            if(Level.globalLevel==161 && kind==7) return At(0,9);
            if(Level.globalLevel==182 && kind==4) return At(2,8);
            return null;
        }

        // The recorded ice and reel lessons award the player's selection after the guided cascades settle.
        void DeliverDeferredStartingPowers(TurnResult turn)
        {
            if(deferredStartingPowers==null || Turn<StartingPowerDeliveryTurn) return;
            var gems=OrderedStartingPowerGems();
            if(gems.Count==0) return;
            var kinds=deferredStartingPowers.Take(gems.Count).ToArray();
            var step=Start("startingPowers",.60f,"Starting powers");
            foreach(var piece in PlaceStartingPowers(gems,kinds,true)) step.created.Add(piece.Copy());
            deferredStartingPowers=kinds.Length==deferredStartingPowers.Length ? null : deferredStartingPowers.Skip(kinds.Length).ToArray();
            Finish(step,turn);
        }

        void RestoreDeferredStartingPowers(int[] kinds)
        {
            if(kinds==null || kinds.Length==0) return;
            if(!startingPowersApplied || StartingPowerDeliveryTurn==0 || !ValidStartingPowers(kinds))
                throw new InvalidOperationException("Invalid deferred starting powers");
            deferredStartingPowers=(int[])kinds.Clone();
        }
    }
}
