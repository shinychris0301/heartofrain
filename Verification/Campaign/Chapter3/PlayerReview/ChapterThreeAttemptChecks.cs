#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterThreeAttemptChecks
    {
        [Serializable] sealed class Trial
        {
            public int level,turns,movesLeft;
            public long seed;
            public string status;
        }
        [Serializable] sealed class Report
        {
            public string unity, error;
            public int lockerLessons;
            public List<Trial> attempts=new List<Trial>();
        }

        static void CheckLocker(LevelData level,uint seed,int mask)
        {
            var board=new BoardModel(level,seed);
            var kinds=new[]{4,21,7,16}.Where((p,i)=>(mask & (1<<i))!=0).ToArray();
            if(kinds.Length>0 && !board.TryPlaceStartingPowers(kinds,out string error))
                throw new InvalidDataException(error);
            var inventory=new BoosterInventory{hammer=2};
            for(int turn=0;turn<2;turn++)
            {
                var rocket=board.LockerLessonRocket();
                if(rocket==null || rocket.x!=(turn==0?2:6))
                    throw new InvalidDataException($"Missing guide with seed {seed}, starters {mask}, turn {turn}");
                if(board.Tap(0,0).accepted || board.UseBooster(BoosterKind.Hammer,0,0,inventory).accepted ||
                    inventory.hammer!=2 || board.Moves!=level.movesProposal-turn)
                    throw new InvalidDataException("Off-target input changed the lesson");
                if(!board.Tap(rocket.x,rocket.y).accepted || board.Moves!=level.movesProposal-turn-1)
                    throw new InvalidDataException("Prompted rocket did not advance exactly once");
                board=BoardModel.FromCheckpoint(level,board.Checkpoint());
            }
            if(board.LockerLessonRocket()!=null || board.Pieces.Values.Count(p=>p.family=="locker")!=25)
                throw new InvalidDataException("A guide or a Locker has the wrong lifetime");
        }

        public static void Run()
        {
            var report=new Report{unity=Application.unityVersion};
            string root=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            try
            {
                foreach(int n in Enumerable.Range(101,50))
                {
                    var data=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(root,
                        $"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C03_L{n}.json")));
                    foreach(uint seed in new[]{(uint)data.tileSeed,unchecked((uint)(n*2654435761u)),(uint)(10101+n*9091)})
                    {
                        var board=new BoardModel(data,seed);
                        while(board.Status=="Playing")
                        {
                            var move=VisibleBoardStudy.PickVisible(board);
                            if(move==null)throw new InvalidOperationException("No input on level "+n);
                            var turn=move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
                            if(!turn.accepted)throw new InvalidOperationException("Unexpected rejected input on "+n);
                            board.Validate();
                        }
                        report.attempts.Add(new Trial{level=n,seed=seed,turns=board.Turn,movesLeft=board.Moves,status=board.Status});
                        if(n==145)for(int mask=0;mask<16;mask++)
                        {
                            CheckLocker(data,seed,mask);
                            report.lockerLessons++;
                        }
                    }
                }
            }
            catch(Exception ex){report.error=ex.ToString();Debug.LogException(ex);}
            File.WriteAllText(Path.Combine(output,"AttemptChecks.json"),JsonUtility.ToJson(report,true));
            bool passed=string.IsNullOrEmpty(report.error) && report.attempts.Count==150 &&
                report.attempts.All(row=>row.status=="Won" || row.status=="Out of moves") && report.lockerLessons==48;
            EditorApplication.Exit(passed?0:1);
        }
    }
}
#endif
