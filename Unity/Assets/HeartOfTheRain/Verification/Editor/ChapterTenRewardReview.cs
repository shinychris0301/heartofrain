#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        public static void CheckChapterTenReward()
        {
            var assets = ChapterThreeAssets().gameplay;
            var raw = assets.boards.levels[499].text;
            var level = JsonUtility.FromJson<LevelData>(raw);
            var board = new BoardModel(level, (uint)level.tileSeed);
            board.ValidateCampaignOpening();
            Require(level.IsRewardRound && board.Moves == 18 && board.Goals[BoardModel.RewardCoin] == 0 &&
                board.Pieces.Count == 59 && board.Pieces.Values.Count(p=>p.family=="laser" && p.IsAnchor && p.hp==1)==8 &&
                board.Pieces.Values.Count(p=>p.family=="coin" && p.x==4)==9 && assets.Get(GameplayHUD.GoalSprite(BoardModel.RewardCoin)),
                "Reward round opening and HUD icon");
            var directory = Path.Combine(ScreenshotFolder, "RewardService", Guid.NewGuid().ToString("N"));
            var fixture = PlayerProfile.New(new int[4]);
            fixture.completed=499;
            fixture.currentLevel=500;
            int before=fixture.coins;
            var profile = new ProfileService(new FileProfileRepository(directory, ()=>fixture));
            string id = Guid.NewGuid().ToString("N");
            profile.Reserve(id,500,ProfileJson.Hash(raw),new int[4],50,1);
            profile.CommitStart(id);
            bool gated=false;
            try { profile.WinFromBoard(id,board); } catch(InvalidOperationException) { gated=true; }
            Require(gated && profile.Read().coins==before,"No early coin settlement");

            int earned=0;
            for (int move=1;move<=18;move++)
            {
                var turn = move==1 ? board.Tap(2,4) : move==2 ? board.Swap(3,4,4,4) : PlayFirstChapterEightInput(board);
                Require(turn!=null && turn.accepted && board.Moves==18-move &&
                    board.Status==(move<18?"Playing":"Won"),"Reward move "+move);
                var collected = turn.steps.SelectMany(s=>s.removed).Where(r=>r.piece.family=="coin").ToArray();
                Require(collected.Select(r=>r.piece.id).Distinct().Count()==collected.Length &&
                    turn.steps.Sum(s=>s.collections.Count(c=>c.family==BoardModel.RewardCoin))==collected.Length,
                    "One collection flight per removed coin");
                earned += collected.Length;
                if (move==1)
                {
                    Require(earned==20 && board.At(3,4)?.power==4 && board.At(4,4)?.power==4 &&
                        board.Pieces.Values.Count(p=>p.family=="coin")==34 &&
                        !board.Pieces.Values.Any(p=>p.family=="laser"), "Recorded opening blast and horizontal pair");
                    CheckRewardFlight(turn);
                }
                board = BoardModel.FromCheckpoint(level,board.Checkpoint());
                Require(board.Goals[BoardModel.RewardCoin]==earned && board.Pieces.Values.All(p=>p.family!="gem" ||
                    (p.x>=3 && p.x<=5 && (p.color==4 || p.color==5))), "Coin checkpoint and center refills");
            }
            var receipt=profile.WinFromBoard(id,board);
            Require(receipt.firstClear && receipt.awardedCoins==50+earned && receipt.awardedStars==1 &&
                board.CollectedRewardCoins==earned, "First clear includes earned coin balance");
            profile=new ProfileService(new FileProfileRepository(directory,()=>throw new Exception("Missing reward save")));
            var same=profile.WinFromBoard(id,board);
            Require(same.awardedCoins==50+earned && profile.Read().coins==before+50+earned,"Idempotent restart");
            string again=Guid.NewGuid().ToString("N");
            profile.Reserve(again,500,ProfileJson.Hash(raw),new int[4],50,1);
            profile.CommitStart(again);
            var replay=profile.WinFromBoard(again,board);
            Require(!replay.firstClear && replay.awardedCoins==0 && profile.Read().coins==before+50+earned,
                "Replaying the round cannot award coins twice");

            var stocked=new BoardModel(level,(uint)level.tileSeed);
            var kinds=new[]{4,21,7,16};
            Require(stocked.TryPlaceStartingPowers(kinds,out _) && stocked.Pieces.Values.Count(p=>p.family=="power")==34,
                "Purchased powers preserve the fixed opening");
            stocked=BoardModel.FromCheckpoint(level,stocked.Checkpoint());
            var grant=stocked.Tap(2,4);
            Require(grant.steps.Where(s=>s.kind=="startingPowers").SelectMany(s=>s.created).Select(p=>p.power).SequenceEqual(kinds),
                "All four starting powers reach the open center after the first explosion");
            Debug.Log($"CHAPTER10_REWARD_OK opening=20 moves=18 earned={earned} awarded={receipt.awardedCoins} replay=0 starters=4");
        }

        static void CheckRewardFlight(TurnResult turn)
        {
            var step=turn.steps.First(s=>s.collections.Any(c=>c.family==BoardModel.RewardCoin));
            var flight=step.collections.OrderBy(c=>c.arrival).First();
            var view=new BoardPresentation { columns=9,rows=11 };
            var before=step.before.goals.Single().count;
            Require(view.DisplayGoals(step,null,flight.arrival-.001f).Single().count==before &&
                view.DisplayGoals(step,null,flight.arrival+.001f).Single().count>before &&
                view.DisplayGoals(step,null,step.collections.Max(c=>c.arrival)+.01f).Single().count==step.after.goals.Single().count,
                "Reward HUD credits arrivals once");
        }
    }
}
#endif
