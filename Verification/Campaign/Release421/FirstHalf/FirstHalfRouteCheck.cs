#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class FirstHalfRouteCheck
    {
        [Serializable] sealed class Candidates { public Candidate[] routes; }
        [Serializable] sealed class Candidate { public string source; public int seed; public ReplayMove[] actions; }
        [Serializable] sealed class Receipt
        {
            public int level,seed,budget,movesLeft,actions,checkpointChecks;
            public string source,terminalFingerprint;
            public bool primaryRetained,primaryFingerprintsMatched;
            public string primaryDifference;
        }

        static TurnResult Apply(BoardModel board,ReplayMove move)
        {
            switch(move.kind)
            {
                case "swap": return board.Swap(move.ax,move.ay,move.bx,move.by);
                case "tap": return board.Tap(move.ax,move.ay);
                case "atlas": return board.UseFreeOpeningAtlas();
                case "axe": return board.UseFreeOpeningAxe();
                case "ram": return board.UseFreeOpeningRam();
                default: throw new InvalidDataException("Unknown action "+move.kind);
            }
        }

        static string Check(LevelData level,Candidate route,Receipt receipt,out bool fingerprintsMatched)
        {
            fingerprintsMatched=true;
            var board=new BoardModel(level,unchecked((uint)route.seed));
            board.ValidateCampaignOpening();
            int checkpoints=0;
            foreach(var move in route.actions)
            {
                if(board.Status!="Playing")return $"Ended {board.Status} before input {checkpoints+1}";
                string before=CampaignReplayRules.Fingerprint(board);
                var result=Apply(board,move);
                if(!result.accepted)return $"Input {checkpoints+1} rejected: {result.reason}";
                board.Validate();
                string after=CampaignReplayRules.Fingerprint(board);
                if(!string.IsNullOrEmpty(move.before)&&move.before!=before || !string.IsNullOrEmpty(move.after)&&move.after!=after)fingerprintsMatched=false;
                board=BoardModel.FromCheckpoint(level,board.Checkpoint());
                if(CampaignReplayRules.Fingerprint(board)!=after)throw new InvalidOperationException("Checkpoint changed board "+level.globalLevel);
                checkpoints++;
            }
            if(board.Status!="Won" || board.Goals.Values.Any(count=>count>0))return $"Ended {board.Status} with {board.Goals.Values.Sum()} targets";
            receipt.source=route.source;receipt.seed=route.seed;receipt.actions=checkpoints;receipt.checkpointChecks=checkpoints;
            receipt.terminalFingerprint=CampaignReplayRules.Fingerprint(board);receipt.movesLeft=board.Moves;
            return null;
        }

        public static void Run()
        {
            string work=Environment.GetEnvironmentVariable("HOTR_FIRST_HALF_ROUTES");
            string folder=Path.Combine(work,"Verified");
            Directory.CreateDirectory(folder);
            string repairValue=Environment.GetEnvironmentVariable("HOTR_FIRST_HALF_REPAIR_MS");
            int.TryParse(repairValue,out int repairMs);
            var errors=new ConcurrentBag<string>();
            string[] inputs=Directory.GetFiles(Path.Combine(work,"Inputs"),"Level*.json");
            Parallel.ForEach(inputs,new ParallelOptions{MaxDegreeOfParallelism=4},path=>
            {
                string name=Path.GetFileName(path);
                int n=int.Parse(Path.GetFileNameWithoutExtension(path).Substring(5));
                try
                {
                    if(repairMs>0 && File.Exists(Path.Combine(folder,name)))return;
                    string asset=Path.Combine(Application.dataPath,$"HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:00}_L{n:000}.json");
                    var level=RegularTiles402.Upgrade(JsonUtility.FromJson<LevelData>(File.ReadAllText(asset)));
                    var routes=JsonUtility.FromJson<Candidates>(File.ReadAllText(path)).routes;
                    var receipt=new Receipt{level=n,budget=level.movesProposal};
                    for(int i=0;i<routes.Length;i++)
                    {
                        string error=Check(level,routes[i],receipt,out bool match);
                        if(i==0){receipt.primaryRetained=error==null;receipt.primaryDifference=error;receipt.primaryFingerprintsMatched=error==null&&match;}
                        if(error==null)break;
                    }
                    if(receipt.source==null && repairMs>0)
                    {
                        var seed=routes[0].seed;
                        var board=new BoardModel(level,unchecked((uint)seed));
                        var free=new List<ReplayMove>();
                        if(board.OpeningHammerPending || board.OpeningRamPending || board.OpeningAxePending || board.OpeningAtlasPending)
                        {
                            var first=routes[0].actions.First();
                            if(!Apply(board,first).accepted)throw new InvalidDataException("Opening tutorial input is stale");
                            free.Add(first);
                        }
                        var solved=ChapterTwoReferenceSolver.FindDeviceClear(board,repairMs,1,9);
                        if(solved!=null)
                        {
                            var route=new Candidate{source="New current native search at primary seed",seed=seed,actions=free.Concat(solved).ToArray()};
                            string error=Check(level,route,receipt,out _);
                            if(error!=null)throw new InvalidDataException(error);
                            Directory.CreateDirectory(Path.Combine(work,"Recovered"));
                            File.WriteAllText(Path.Combine(work,"Recovered",name),JsonUtility.ToJson(route));
                        }
                    }
                    if(receipt.source==null)throw new InvalidDataException(receipt.primaryDifference);
                    File.WriteAllText(Path.Combine(folder,name),JsonUtility.ToJson(receipt));
                }
                catch(Exception e){errors.Add($"Level {n}: {e.Message}");}
            });
            File.WriteAllLines(Path.Combine(work,"Unresolved.txt"),errors.OrderBy(x=>x));
            Debug.Log($"FIRST_HALF_ROUTE_CHECK inputs={inputs.Length} errors={errors.Count}");
            EditorApplication.Exit(errors.IsEmpty?0:1);
        }
    }
}
#endif
