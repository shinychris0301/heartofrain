#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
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
    public static class ComboPlayerStudy
    {
        const int Samples = 30;

        [Serializable] sealed class Merge
        {
            public int turn, kind, firstPower, secondPower;
            public string[] directHits, turnHits, emissions;
            public int floorChanges, petalChanges;
        }

        [Serializable] sealed class Attempt
        {
            public int sample, style, decisionSeed, movesLeft;
            public string attemptId, status, terminalFingerprint, error;
            public uint seed;
            public Goal[] remaining;
            public bool pendingReel;
            public List<string> inputs = new List<string>();
            public List<Merge> merges = new List<Merge>();
        }

        [Serializable] sealed class LevelResults
        {
            public int level, budget;
            public List<Attempt> usual = new List<Attempt>(), combo = new List<Attempt>();
        }

        static string AttemptId(int level,int sample,out int decisionSeed)
        {
            byte[] digest;
            using (var hash=SHA256.Create())
                digest=hash.ComputeHash(Encoding.ASCII.GetBytes($"HOTR/visible-combo-study/301-400/v1/{level}/{sample}"));
            decisionSeed=BitConverter.ToInt32(digest,16)&int.MaxValue;
            digest[6]=(byte)((digest[6]&15)|64);
            digest[8]=(byte)((digest[8]&63)|128);
            return BitConverter.ToString(digest,0,16).Replace("-","").ToLowerInvariant();
        }

        static Gesture Choose(BoardModel board,int style,System.Random tieBreaks,bool combinations)
        {
            if(board.Level.globalLevel==305 && board.Turn<2)
            {
                if(board.Turn==0)return new Gesture{kind="swap",ax=4,ay=9,bx=5,by=9};
                return new Gesture{kind="swap",ax=5,ay=10,bx=5,by=9};
            }
            var moves=ChapterFourPlayerProbe.Choices(board);
            var reverse=moves.Where(m=>m.kind=="swap").Select(m=>new Gesture {
                kind="swap",ax=m.bx,ay=m.by,bx=m.ax,by=m.ay
            }).ToArray();
            moves.AddRange(reverse);
            return VisibleGoalStrategy.Pick(board,moves,style,tieBreaks,combinations);
        }

        static Merge ObserveMerge(int number,int first,int second,int kind,TurnResult result)
        {
            var plan=result.steps.FirstOrDefault(step=>step.powerPlan?.kind==kind);
            if(plan==null)throw new InvalidOperationException($"Power swap {first}+{second} did not emit plan {kind}.");
            return new Merge {
                turn=number,kind=kind,firstPower=first,secondPower=second,
                directHits=plan.damage.Select(d=>d.family).Distinct().OrderBy(x=>x).ToArray(),
                turnHits=result.steps.SelectMany(s=>s.damage).Select(d=>d.family).Distinct().OrderBy(x=>x).ToArray(),
                emissions=result.steps.Where(s=>s.emissions!=null).SelectMany(s=>s.emissions).Select(e=>e.payload.ToString())
                    .Distinct().OrderBy(x=>x).ToArray(),
                floorChanges=result.steps.Sum(s=>s.floorChanges.Count),petalChanges=result.steps.Sum(s=>s.petalChanges?.Count??0)
            };
        }

        static Attempt Play(LevelData level,int sample,bool combinations,string output)
        {
            string id=AttemptId(level.globalLevel,sample,out int decisionSeed);
            var trial=new Attempt {sample=sample,style=sample%3,decisionSeed=decisionSeed,attemptId=id,seed=ProfileService.AttemptSeed(id)};
            var random=new System.Random(decisionSeed);
            var board=new BoardModel(level,trial.seed);
            string beforeCommand=null;
            try
            {
                board.ValidateCampaignOpening();
                while(board.Status=="Playing")
                {
                    var move=Choose(board,trial.style,random,combinations);
                    if(move==null)throw new InvalidOperationException("No playable move on a settled board.");
                    int oldMoves=board.Moves;
                    var a=board.At(move.ax,move.ay);
                    var b=board.At(move.bx,move.by);
                    int first=a.power,second=b.power;
                    int kind=move.kind=="swap" && a.family=="power" && b.family=="power" ? BoardModel.Combo(first,second) : -1;
                    string input=move.kind=="tap"?$"t{move.ax},{move.ay}":$"s{move.ax},{move.ay},{move.bx},{move.by}";
                    trial.inputs.Add(input);
                    beforeCommand=CampaignReplayRules.Fingerprint(board);
                    var result=move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
                    if(!result.accepted || board.Moves!=oldMoves-1 || board.Turn!=trial.inputs.Count)
                        throw new InvalidOperationException($"Rejected or incorrectly charged move {input}: {result.reason}");
                    board.Validate();
                    if(kind>=0)
                    {
                        trial.merges.Add(ObserveMerge(board.Turn,first,second,kind,result));
                        // Verify Continue independently. The forward run keeps its live model.
                        string saved=JsonUtility.ToJson(board.Checkpoint());
                        var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(saved));
                        if(saved!=JsonUtility.ToJson(restored.Checkpoint()))
                            throw new InvalidOperationException("Continuing a settled combination changed the checkpoint.");
                    }
                }
                trial.pendingReel=level.UsesChapterFourReferenceRules && board.Goals.ContainsKey("petal") &&
                    BoardModel.HasBlossomReel(board.Pieces.Values);
                bool finished=!trial.pendingReel && board.Goals.Values.All(g=>g==0);
                if(board.Status=="Won" ? !finished : board.Status!="Out of moves" || board.Moves!=0 || finished)
                    throw new InvalidOperationException("Unexpected end of attempt: "+board.Status);
                trial.status=board.Status;
            }
            catch(Exception error)
            {
                trial.status="Fault";
                trial.error=$"Pre-input fingerprint {beforeCommand}\n{error}";
                string arm=combinations?"combo":"usual";
                File.WriteAllText(Path.Combine(output,$"Fault-{level.globalLevel}-{sample}-{arm}.json"),JsonUtility.ToJson(trial,true));
            }
            trial.movesLeft=board.Moves;
            trial.remaining=board.Snapshot().goals;
            trial.terminalFingerprint=CampaignReplayRules.Fingerprint(board);
            return trial;
        }

        public static void Run()
        {
            string output=Environment.GetEnvironmentVariable("HOTR_FORWARD_OUTPUT");
            string selected=Environment.GetEnvironmentVariable("HOTR_FORWARD_LEVELS");
            var levels=string.IsNullOrEmpty(selected)?Enumerable.Range(301,100).ToArray():selected.Split(',').Select(int.Parse).ToArray();
            if(string.IsNullOrEmpty(output) || levels.Distinct().Count()!=levels.Length || levels.Any(n=>n<301 || n>400))
                throw new InvalidOperationException("Choose a destination and distinct campaign levels 301 through 400.");
            Directory.CreateDirectory(output);
            string replays=Path.Combine(output,"Replays");
            Directory.CreateDirectory(replays);
            string definitions=Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels");
            int errors=0;
            Parallel.ForEach(levels,new ParallelOptions{MaxDegreeOfParallelism=4},n=>
            {
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(definitions,$"C{(n-1)/50+1:D2}_L{n}.json")));
                var result=new LevelResults {level=n,budget=level.movesProposal};
                for(int sample=0;sample<Samples;sample++)
                {
                    result.usual.Add(Play(level,sample,false,output));
                    result.combo.Add(Play(level,sample,true,output));
                }
                var wins=result.combo.Where(t=>t.status=="Won" && t.merges.Count>0).ToArray();
                if(wins.Length>0)
                {
                    var witness=wins.OrderByDescending(t=>t.merges.Select(m=>m.kind).Distinct().Count()).ThenBy(t=>t.inputs.Count).First();
                    var replay=ChapterSixForwardPlayer.Replay(level,new ChapterSixForwardPlayer.Trial {
                        boardSeed=unchecked((int)witness.seed),status=witness.status,terminalFingerprint=witness.terminalFingerprint,inputs=witness.inputs
                    });
                    File.WriteAllText(Path.Combine(replays,$"Level{n}.json"),JsonUtility.ToJson(replay));
                    File.WriteAllText(Path.Combine(replays,$"Level{n}-attempt.txt"),witness.attemptId);
                }
                int bad=result.usual.Concat(result.combo).Count(t=>t.status=="Fault");
                Interlocked.Add(ref errors,bad);
                File.WriteAllText(Path.Combine(output,$"Level{n}.json"),JsonUtility.ToJson(result));
                Debug.Log($"PAIRED_COMBO L{n} usual={result.usual.Count(t=>t.status=="Won")} combo={result.combo.Count(t=>t.status=="Won")} comboWinsWithMerge={wins.Length} faults={bad}");
            });
            Debug.Log($"PAIRED_COMBO_COMPLETE levels={levels.Length} attempts={levels.Length*Samples*2} faults={errors}");
            EditorApplication.Exit(errors==0?0:1);
        }
    }
}
#endif
