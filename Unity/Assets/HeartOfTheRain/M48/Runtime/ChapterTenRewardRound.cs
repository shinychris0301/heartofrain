using System;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        public const string RewardCoin = "rewardcoin";

        void ValidateRewardOpening()
        {
            if (!Level.IsRewardRound || Level.columns != 9 || Level.rows != 11 || Level.movesProposal != 18 ||
                Active.Count != 59 || Goals.Count != 1 || !Goals.TryGetValue(RewardCoin, out var value) || value != 0 ||
                Level.initialTiles.Length != 0 || Level.initialPowerUps.Length != 34 ||
                Level.initialPowerUps.Any(p => p == null || !InCoinWing(p.x) || p.kind != 4 && p.kind != 5 && p.kind != 21) ||
                Level.obstacles.Length != 17 ||
                Level.obstacles.Count(o => o.family == "coin" && o.hp == 1 && o.x == 4) != 9 ||
                Level.obstacles.Count(o => o.family == "laser" && o.hp == 1 && (o.x == 3 || o.x == 5)) != 8)
                throw new ArgumentException("Invalid reward round opening");
        }

        static bool InCoinWing(int x) => x < 3 || x > 5;

        // Only the three central columns receive Sun and Water Drop tiles.
        // Every vacated outer slot has a renewable supply of collectible coins.
        Piece RewardRefill(int x, int y)
        {
            if (InCoinWing(x)) return new Piece { id=nextId++, x=x, y=y, family="coin", hp=1 };
            return new Piece { id=nextId++, x=x, y=y, family="gem", color=4 + Rand(2) };
        }

        void CollectRewardCoin(Piece coin, BoardStep step, float time)
        {
            // Credit the removed piece once. Render the balance on arrival, even
            // when a cascade and multiple simultaneous power flights overlap.
            GoalDelta(RewardCoin, 1);
            float launch = time + .035f;
            float arrival = launch + .38f + (Level.rows - coin.y) * .014f;
            step.collections.Add(new GoalCollection
            {
                family=RewardCoin, x=coin.x, y=coin.y, launch=launch, arrival=arrival
            });
        }

        public int CollectedRewardCoins
        {
            get
            {
                if (!Level.IsRewardRound) return 0;
                if (Status != "Won" || Moves != 0 || Turn != Level.movesProposal ||
                    !Goals.TryGetValue(RewardCoin, out int coins) || coins < 0 || coins >= nextId)
                    throw new InvalidOperationException("The reward round has not settled");
                return coins;
            }
        }
    }
}
