#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Move = HeartOfTheRain.Verification.ChapterFourPlayerProbe.Action;

namespace HeartOfTheRain.Verification
{
    // A forward-only difficulty sample. Each attempt starts from a real
    // opening seed and keeps its first chosen input and ensuing refills.
    public static class ChapterFourPlayerAttempts
    {
        [Serializable] sealed class Attempt
        {
            public int level,seed,style,budget,turns,movesLeft,mostTurnsWithoutProgress,firstProgress,minimumChoices;
            public string status,openingFingerprint,terminalFingerprint,error;
            public Goal[] remaining,goals;
            public List<Move> moves=new List<Move>();
            public string[] effects;
        }

        [Serializable] sealed class Report
        {
            public string engine;
            public List<Attempt> attempts=new List<Attempt>();
        }

        public static void Run()
        {
            var output=Environment.GetEnvironmentVariable("HOTR_CH4_PLAYER_MODEL");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Set HOTR_CH4_PLAYER_MODEL");
            var assets=AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
            var report=new Report {engine=Application.unityVersion};
            var faults=new List<string>();
            for(int number=151;number<=200;number++)
            {
                var level=JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[number-1].text);
                var seeds=new[]{level.tileSeed}.Concat(level.retryOpeningSeeds).ToArray();
                for(int i=0;i<seeds.Length;i++)
                {
                    var attempt = new Attempt {level=number,seed=seeds[i],style=i,budget=level.movesProposal,
                        minimumChoices=int.MaxValue,goals=level.goals};
                    report.attempts.Add(attempt);
                    try { Play(level,attempt); }
                    catch(Exception error)
                    {
                        attempt.status="Fault";
                        attempt.error=error.ToString();
                        faults.Add(number+"/"+seeds[i]+": "+error.Message);
                    }
                }
            }
            File.WriteAllText(output,JsonUtility.ToJson(report,true));
            Debug.Log("CHAPTER4_PLAYER_ATTEMPTS "+report.attempts.Count+" faults="+faults.Count+
                " wins="+report.attempts.Count(a=>a.status=="Won"));
            if(faults.Count>0)Debug.LogError(string.Join("\n",faults));
            EditorApplication.Exit(faults.Count==0?0:1);
        }

        static void Play(LevelData level,Attempt attempt)
        {
            var board=new BoardModel(level,(uint)attempt.seed);
            board.ValidateCampaignOpening();
            attempt.openingFingerprint=CampaignReplayRules.Fingerprint(board);
            var effects=new HashSet<string>();
            int drought=0;
            while(board.Status=="Playing" && attempt.moves.Count<level.movesProposal)
            {
                var choices=ChapterFourPlayerProbe.Choices(board);
                attempt.minimumChoices=Math.Min(attempt.minimumChoices,choices.Count);
                var move=LessonMove(board)??ChapterFourPlayerProbe.Pick(board,choices,attempt.style);
                if(move==null)throw new InvalidOperationException("Playing board offered no usable move.");
                var before=board.Snapshot();
                var result=move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
                if(!result.accepted || before.moves!=board.Moves+1 || before.turn!=board.Turn-1)
                    throw new InvalidOperationException("Visible move was rejected or charged incorrectly: "+result.reason);
                board.Validate();
                attempt.moves.Add(move);
                if(before.goals.Any(g=>board.Goals[g.family]<g.count) ||
                    result.steps.Any(s=>s.damage.Any(d=>d.afterHP<d.beforeHP) || s.petalChanges?.Any(p=>p.placed)==true))
                {
                    if(attempt.firstProgress==0)attempt.firstProgress=board.Turn;
                    drought=0;
                }
                else attempt.mostTurnsWithoutProgress=Math.Max(attempt.mostTurnsWithoutProgress,++drought);
                foreach(var step in result.steps)
                {
                    foreach(var d in step.damage)effects.Add(d.family);
                    if(step.emissions!=null) foreach(var e in step.emissions)effects.Add(e.payload.ToString());
                }
            }
            attempt.turns=board.Turn;
            attempt.movesLeft=board.Moves;
            attempt.remaining=board.Snapshot().goals;
            attempt.status=board.Status;
            attempt.terminalFingerprint=CampaignReplayRules.Fingerprint(board);
            attempt.effects=effects.OrderBy(s=>s).ToArray();
            if(attempt.status!="Won" && attempt.status!="Out of moves")
                throw new InvalidOperationException("Unexpected end of attempt: "+attempt.status);
        }

        static Move LessonMove(BoardModel b)
        {
            if(b.Turn>1)return null;
            if(b.Level.globalLevel==161)
                return b.Turn==0?Swap(6,7,5,7):Swap(6,8,5,8);
            if(b.Level.globalLevel==182 && b.Turn==0)
                return Swap(8,8,8,9);
            if(b.Level.globalLevel==185)
                return b.Turn==0?Swap(5,7,5,8):Swap(2,7,2,8);
            return null;
        }
        static Move Swap(int ax,int ay,int bx,int by)=>new Move{kind="swap",ax=ax,ay=ay,bx=bx,by=by};
    }
}
#endif
