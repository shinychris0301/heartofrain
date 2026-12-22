#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Gesture = HeartOfTheRain.Verification.ChapterFourPlayerProbe.Action;

namespace HeartOfTheRain.Verification
{
    public static class ChapterSixForwardPlayer
    {
        [Serializable] public sealed class Trial
        {
            public int boardSeed, style, decisionSeed, turns, movesLeft, minimumChoices, longestDrought;
            public string status, terminalFingerprint, error;
            public bool pendingPetalSource;
            public Goal[] remaining;
            public List<string> inputs = new List<string>();
        }

        [Serializable] sealed class LevelResult
        {
            public int level, budget;
            public Goal[] goals;
            public List<Trial> trials = new List<Trial>();
        }

        [Serializable] sealed class FreshRun { public int level,budget; public FreshTrial[] attempts; }
        [Serializable] sealed class FreshTrial
        {
            public string attemptId,status,terminalFingerprint;
            public int style,decisionSeed,turns,movesLeft;
            public uint refillSeed;
            public Goal[] remaining;
        }

        public static void ReproduceLosses()
        {
            string source=Environment.GetEnvironmentVariable("HOTR_FORWARD_FRESH_SOURCE");
            string output=Environment.GetEnvironmentVariable("HOTR_FORWARD_OUTPUT");
            string requested=Environment.GetEnvironmentVariable("HOTR_FORWARD_LEVELS");
            if(string.IsNullOrEmpty(source)||string.IsNullOrEmpty(output)||string.IsNullOrEmpty(requested)||
                Environment.GetEnvironmentVariable("HOTR_FORWARD_GOAL_AWARE")!="1")
                throw new InvalidOperationException("Set the fresh goal-aware source, output and requested levels.");
            Directory.CreateDirectory(output);
            foreach(int n in requested.Split(',').Select(int.Parse))
            {
                string file=$"Level{n}.json";
                var original=JsonUtility.FromJson<FreshRun>(File.ReadAllText(Path.Combine(source,file)));
                var expected=original.attempts.First(t=>t.status=="Out of moves");
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                    $"HeartOfTheRain/M47/Data/Levels/C06_L{n}.json")));
                uint seed=ProfileService.AttemptSeed(expected.attemptId);
                if(seed!=expected.refillSeed || original.level!=n || original.budget!=level.movesProposal)
                    throw new InvalidOperationException("Fresh attempt identity mismatch.");
                var actual=Play(level,unchecked((int)seed),expected.style,expected.decisionSeed);
                if(actual.status!=expected.status || actual.terminalFingerprint!=expected.terminalFingerprint ||
                    actual.movesLeft!=expected.movesLeft || actual.turns!=expected.turns ||
                    !actual.remaining.Select(g=>(g.family,g.count)).OrderBy(g=>g.family).SequenceEqual(
                        expected.remaining.Select(g=>(g.family,g.count)).OrderBy(g=>g.family)))
                    throw new InvalidOperationException("First recorded loss diverged on "+n);
                File.WriteAllText(Path.Combine(output,file),JsonUtility.ToJson(Replay(level,actual),true));
                File.WriteAllText(Path.Combine(output,$"Level{n}-attempt.txt"),expected.attemptId);
                Debug.Log($"VISIBLE_LOSS_REPRODUCED {n} {expected.attemptId} {actual.turns}/{original.budget} {actual.terminalFingerprint}");
            }
            EditorApplication.Exit(0);
        }

        static List<Gesture> Choices(BoardModel board)
        {
            var choices = ChapterFourPlayerProbe.Choices(board);
            choices.AddRange(choices.Where(move => move.kind == "swap").Select(move => new Gesture {
                kind = "swap", ax = move.bx, ay = move.by, bx = move.ax, by = move.ay
            }).ToArray());
            return choices;
        }

        public static Gesture Choose(BoardModel board, int style, System.Random tieBreaks)
        {
            return Pick(board,Choices(board),style,tieBreaks);
        }

        static Gesture Pick(BoardModel board,List<Gesture> choices,int style,System.Random tieBreaks)
        {
            return Environment.GetEnvironmentVariable("HOTR_FORWARD_GOAL_AWARE")=="1"
                ? VisibleGoalStrategy.Pick(board,choices,style,tieBreaks)
                : ChapterFourPlayerProbe.Pick(board,choices,style,tieBreaks);
        }
        public static Trial Play(LevelData level, int boardSeed, int style, int decisionSeed)
        {
            var trial = new Trial {boardSeed=boardSeed, style=style, decisionSeed=decisionSeed,
                minimumChoices=int.MaxValue};
            var random = new System.Random(decisionSeed);
            var board = new BoardModel(level, unchecked((uint)boardSeed));
            int drought = 0;
            try
            {
                board.ValidateCampaignOpening();
                while (board.Status == "Playing")
                {
                    var choices = Choices(board);
                    trial.minimumChoices = Math.Min(choices.Count,trial.minimumChoices);
                    var move = Pick(board,choices,style,random);
                    if (move == null) throw new InvalidOperationException("Settled board offers no legal move.");
                    // This is the first engine action after the player selects its input.
                    string text = move.kind == "tap" ? $"t{move.ax},{move.ay}" :
                        $"s{move.ax},{move.ay},{move.bx},{move.by}";
                    trial.inputs.Add(text);
                    int previousMoves = board.Moves;
                    var previousGoals = board.Goals.ToDictionary(x=>x.Key,x=>x.Value);
                    var turn = move.kind == "tap" ? board.Tap(move.ax,move.ay) :
                        board.Swap(move.ax,move.ay,move.bx,move.by);
                    if (!turn.accepted || board.Moves != previousMoves-1 || board.Turn != trial.turns+1)
                        throw new InvalidOperationException("Rejected or incorrectly charged "+text+": "+turn.reason);
                    board.Validate();
                    trial.turns++;
                    bool progress = previousGoals.Any(g=>board.Goals[g.Key]<g.Value) ||
                        turn.steps.Any(s=>s.damage.Any(d=>d.afterHP<d.beforeHP) || s.petalChanges?.Any(p=>p.placed)==true);
                    drought = progress ? 0 : drought+1;
                    trial.longestDrought = Math.Max(trial.longestDrought,drought);
                }
                trial.status = board.Status;
                trial.pendingPetalSource = board.Level.UsesChapterFourReferenceRules && board.Goals.ContainsKey("petal") &&
                    BoardModel.HasBlossomReel(board.Pieces.Values);
                bool finished = !trial.pendingPetalSource && board.Goals.Values.All(count=>count==0);
                if (board.Status=="Won" ? !finished : board.Status!="Out of moves" || board.Moves!=0 || finished)
                    throw new InvalidOperationException("Unexpected end of attempt: "+board.Status);
            }
            catch (Exception error) { trial.status="Fault"; trial.error=error.ToString(); }
            trial.movesLeft = board.Moves;
            trial.remaining = board.Snapshot().goals;
            trial.terminalFingerprint = CampaignReplayRules.Fingerprint(board);
            return trial;
        }

        public static CampaignReplay Replay(LevelData level, Trial trial)
        {
            var board = new BoardModel(level,unchecked((uint)trial.boardSeed));
            var actions = new List<ReplayMove>();
            foreach (string input in trial.inputs)
            {
                var xy = input.Substring(1).Split(',').Select(int.Parse).ToArray();
                var move = new ReplayMove {kind=input[0]=='s'?"swap":"tap", ax=xy[0], ay=xy[1],
                    bx=xy.Length==4?xy[2]:xy[0], by=xy.Length==4?xy[3]:xy[1],
                    before=CampaignReplayRules.Fingerprint(board)};
                var turn = move.kind=="tap" ? board.Tap(move.ax,move.ay) : board.Swap(move.ax,move.ay,move.bx,move.by);
                if (!turn.accepted) throw new InvalidOperationException("Rejected retained player input.");
                string saved=JsonUtility.ToJson(board.Checkpoint());
                board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(saved));
                if(saved!=JsonUtility.ToJson(board.Checkpoint()))throw new InvalidOperationException("Restore changed player state.");
                move.after=CampaignReplayRules.Fingerprint(board);
                actions.Add(move);
            }
            if(board.Status!=trial.status || CampaignReplayRules.Fingerprint(board)!=trial.terminalFingerprint)
                throw new InvalidOperationException("Retained player trial ended differently.");
            return new CampaignReplay {level=level.globalLevel,seed=trial.boardSeed,budget=level.movesProposal,
                expectedStatus=trial.status,actions=actions.ToArray()};
        }

        public static void Run()
        {
            string dir=Environment.GetEnvironmentVariable("HOTR_FORWARD_OUTPUT");
            if(string.IsNullOrEmpty(dir))throw new InvalidOperationException("Set HOTR_FORWARD_OUTPUT.");
            Directory.CreateDirectory(dir);
            string witnessDir=Path.Combine(dir,"Replays");
            Directory.CreateDirectory(witnessDir);
            string defs=Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels");
            string requested=Environment.GetEnvironmentVariable("HOTR_FORWARD_LEVELS");
            var levels=string.IsNullOrEmpty(requested)?Enumerable.Range(251,50).ToArray():
                requested.Split(',').Select(int.Parse).ToArray();
            if(levels.Any(n=>n<251||n>300)||levels.Distinct().Count()!=levels.Length)
                throw new InvalidOperationException("Choose distinct Chapter 6 levels.");
            int faults=0;
            Parallel.ForEach(levels,new ParallelOptions{MaxDegreeOfParallelism=4},n=>
            {
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(defs,$"C06_L{n}.json")));
                var result=new LevelResult {level=n,budget=level.movesProposal,goals=level.goals};
                var seeds=new[]{level.tileSeed}.Concat(level.retryOpeningSeeds).ToArray();
                if(seeds.Length!=3||seeds.Distinct().Count()!=3)throw new InvalidOperationException("Missing configured seed.");
                for(int seedIndex=0;seedIndex<seeds.Length;seedIndex++)
                    for(int style=0;style<3;style++)
                        for(int sample=0;sample<4;sample++)
                        {
                            int decisionSeed=n*10000+seedIndex*100+style*10+sample;
                            result.trials.Add(Play(level,seeds[seedIndex],style,decisionSeed));
                        }
                File.WriteAllText(Path.Combine(dir,$"Level{n}.json"),JsonUtility.ToJson(result));
                var wins=result.trials.Where(t=>t.status=="Won").ToArray();
                var witness=wins.FirstOrDefault();
                if(witness!=null)
                    File.WriteAllText(Path.Combine(witnessDir,$"Level{n}.json"),JsonUtility.ToJson(Replay(level,witness),true));
                int bad=result.trials.Count(t=>t.status=="Fault");
                Interlocked.Add(ref faults,bad);
                Debug.Log($"VISIBLE_BOARD {n} wins={wins.Length}/{result.trials.Count} faults={bad}");
            });
            Debug.Log($"VISIBLE_CHAPTER levels={levels.Length} trials={levels.Length*36} faults={faults}");
            EditorApplication.Exit(faults==0?0:1);
        }
    }
}
#endif
