#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class AttemptSettlement
    {
        [Serializable] sealed class Outcome
        {
            public int level, moves, lives, coins, stars, completed;
            public long refillSeed;
            public string status, terminalFingerprint;
        }

        [Serializable] sealed class Report
        {
            public string unity, scope;
            public List<Outcome> levels = new List<Outcome>();
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        public static void Run() => RunThrough(250);

        public static void RunThroughLevel300() => RunThrough(300);

        static void RunThrough(int lastLevel)
        {
            try
            {
                string output = Environment.GetEnvironmentVariable("HOTR_100_SETTLEMENT");
                if (string.IsNullOrEmpty(output) || Directory.Exists(output))
                    throw new InvalidOperationException("Set HOTR_100_SETTLEMENT to a new test directory.");
                Directory.CreateDirectory(output);
                var preLevel=AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
                Require(preLevel!=null,"The campaign's configured win reward is missing.");
                var report = new Report { unity=Application.unityVersion,
                    scope="One independent first visit per level with an attempt-ID-derived refill seed, no tools, file-backed local profile and repeated terminal settlement." };
                for (int level=151; level<=lastLevel; level++)
                {
                    var outcome = Play(output, level, preLevel, lastLevel);
                    report.levels.Add(outcome);
                    Debug.Log($"CAMPAIGN_SETTLEMENT {level} {outcome.status} moves={outcome.moves} refill={outcome.refillSeed}");
                }
                Require(report.levels.Any(row=>row.status=="Won") && report.levels.Any(row=>row.status=="Lost"),
                    "The run must exercise both win and loss settlement.");
                File.WriteAllText(Path.Combine(output,"AttemptSettlement.json"),JsonUtility.ToJson(report,true));
                Debug.Log($"CAMPAIGN_SETTLEMENT_PASS {report.levels.Count} profiles, {report.levels.Count(row=>row.status=="Won")} wins");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static Outcome Play(string output, int number, PreLevelAssets preLevel, int lastLevel)
        {
            string path=Path.Combine(Application.dataPath,$"HeartOfTheRain/M47/Data/Levels/C{(number-1)/50+1:D2}_L{number}.json");
            string definition=File.ReadAllText(path);
            var original=JsonUtility.FromJson<LevelData>(definition);
            var level=RegularTiles402.Upgrade(original);
            var initial=PlayerProfile.New(new int[4]);
            initial.currentLevel=number;
            initial.completed=number-1;
            string directory=Path.Combine(output,"profiles",number.ToString());
            ProfileService Open() => new ProfileService(new FileProfileRepository(directory,()=>initial));
            var service=Open();
            string attemptId=ProfileJson.Hash($"HOTR 151–{lastLevel} independent first visit {number}").Substring(0,32);
            var attempt=service.Reserve(attemptId,number,ProfileJson.Hash(definition),new int[4],preLevel.rewardCoins,preLevel.rewardStars);
            service.CommitStart(attemptId);
            var board=new BoardModel(level,(uint)attempt.seed);
            board.ValidateCampaignOpening();
            while (board.Status=="Playing")
            {
                var action=ForwardAttempts.Guided(board) ??
                    ChapterFourPlayerProbe.Pick(board,ChapterFourPlayerProbe.Choices(board),number%3);
                Require(action!=null,$"Level {number} offered no legal move.");
                int previous=board.Moves;
                var turn=action.kind=="tap" ? board.Tap(action.ax,action.ay) : board.Swap(action.ax,action.ay,action.bx,action.by);
                Require(turn.accepted && board.Moves==previous-1,$"Incorrect debit on {number}, turn {board.Turn}.");
                board.Validate();
            }
            bool won=board.Status=="Won";
            Require(won ? board.Goals.Values.All(left=>left==0) :
                board.Status=="Out of moves" && board.Moves==0,$"Invalid terminal board on {number}.");
            if (!won)
            {
                new DevelopmentContinueService(service,new ContinueRules(),()=>0,_=>level,true).Capture(attemptId,board.Checkpoint());
                string json=Open().Read().attempts.Single().continuation.checkpoint;
                var restored=BoardModel.FromGameplayCheckpoint402(original,JsonUtility.FromJson<BoardCheckpoint>(json));
                Require(CampaignReplayRules.Fingerprint(restored)==CampaignReplayRules.Fingerprint(board),
                    $"A saved out-of-moves offer reopened a different board on {number}.");
            }
            for (int repeat=0; repeat<2; repeat++)
            {
                service=Open();
                if (won) service.Win(attemptId); else service.Lose(attemptId);
            }
            var final=Open().Read();
            Require(final.attempts.Count==1 && final.attempts[0].state==(won?"Won":"Lost") &&
                final.completed==number-1+(won?1:0) && final.stars==initial.stars+(won?preLevel.rewardStars:0) &&
                final.coins==initial.coins+(won?preLevel.rewardCoins:0) && final.lives==initial.lives-(won?0:1) &&
                final.currentLevel==CampaignProgression.NextPlayable(final.completed) &&
                final.starting.SequenceEqual(initial.starting) && final.tools.SequenceEqual(initial.tools),
                $"Repeated terminal settlement changed the progression or balances on {number}.");
            return new Outcome { level=number,refillSeed=attempt.seed,moves=board.Turn,lives=final.lives,coins=final.coins,
                stars=final.stars,completed=final.completed,status=final.attempts[0].state,
                terminalFingerprint=CampaignReplayRules.Fingerprint(board) };
        }
    }
}
#endif
