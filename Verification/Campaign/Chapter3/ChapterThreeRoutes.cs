#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterThreeRoutes
    {
        public static void Run()
        {
            string root=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            Directory.CreateDirectory(output);
            string requested=Environment.GetEnvironmentVariable("HOTR_CHAPTER3_LEVELS");
            var numbers=string.IsNullOrEmpty(requested)?Enumerable.Range(101,50).ToArray():requested.Split(',').Select(int.Parse).ToArray();
            int budget=int.TryParse(Environment.GetEnvironmentVariable("HOTR_CHAPTER3_SEARCH_MS"),out int ms)?ms:30000;
            int failed=0;
            Parallel.ForEach(numbers,new ParallelOptions{MaxDegreeOfParallelism=4},number=>{
                string prefix=Path.Combine(output,"Level"+number);
                try {
                    string path=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels",$"C03_L{number}.json");
                    var data=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                    var route=File.Exists(prefix+".json")?JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(prefix+".json")):null;
                    string attemptFile=prefix+"-attempt.txt";
                    uint? playerSeed=File.Exists(attemptFile)?ProfileService.AttemptSeed(File.ReadAllText(attemptFile).Trim()):(uint?)null;
                    if(!Wins(data,route,playerSeed)){
                        var seeds=new[]{data.tileSeed}.Concat(data.retryOpeningSeeds??Array.Empty<int>()).ToArray();
                        if(Environment.GetEnvironmentVariable("HOTR_CHAPTER3_RETRIES_FIRST")=="1")
                            seeds=seeds.Skip(1).Concat(seeds.Take(1)).ToArray();
                        foreach(int seed in seeds){
                            route=ChapterTwoReferenceSolver.FindVerifiedRoute(data,seed,budget,out string diagnostic);
                            File.WriteAllText(prefix+"-search-"+seed+".json",diagnostic);
                            if(route!=null)break;
                        }
                    }
                    if(!Wins(data,route,playerSeed))throw new InvalidOperationException("No verified clear in search budget");
                    File.WriteAllText(prefix+".json",JsonUtility.ToJson(route,true));
                    Debug.Log("CHAPTER3_CLEAR "+number+" "+route.actions.Length+"/"+data.movesProposal);
                }
                catch(Exception error){System.Threading.Interlocked.Increment(ref failed);Debug.Log("CHAPTER3_ROUTE_FAILURE "+number+" "+error);}
            });
            EditorApplication.Exit(failed==0?0:1);
        }

        // Exercise the same refill seeds that HomeLevelFlow assigns to a
        // player's started attempt. The fixed opening definition stays intact.
        public static void RunPlayerSeeds()
        {
            string root=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            int number=int.Parse(Environment.GetEnvironmentVariable("HOTR_CHAPTER3_LEVELS"));
            var file=Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C03_L{number}.json");
            var data=JsonUtility.FromJson<LevelData>(File.ReadAllText(file));
            string fixedId=Environment.GetEnvironmentVariable("HOTR_CHAPTER3_ATTEMPT");
            string prefix=Path.Combine(output,$"Level{number}");
            int won=0;
            Parallel.For(0,string.IsNullOrEmpty(fixedId)?48:1,new ParallelOptions{MaxDegreeOfParallelism=4},(trial,loop)=>{
                if(loop.IsStopped)return;
                string id=fixedId??Guid.NewGuid().ToString("N");
                uint seed=ProfileService.AttemptSeed(id);
                var board=new BoardModel(data,seed);
                var moves=ChapterTwoReferenceSolver.FindDeviceClear(board,string.IsNullOrEmpty(fixedId)?35000:90000,2,15);
                if(moves==null)return;
                var route=new CampaignReplay{level=number,seed=unchecked((int)seed),budget=data.movesProposal,expectedStatus="Won",actions=moves};
                if(!Wins(data,route,seed))return;
                if(System.Threading.Interlocked.CompareExchange(ref won,1,0)!=0)return;
                Directory.CreateDirectory(output);
                File.WriteAllText(prefix+".json",JsonUtility.ToJson(route,true));
                File.WriteAllText(prefix+"-attempt.txt",id);
                Debug.Log("CHAPTER3_CLEAR "+number+" "+moves.Length+"/"+data.movesProposal+" player seed "+seed);
                loop.Stop();
            });
            EditorApplication.Exit(won==1?0:1);
        }

        static bool Wins(LevelData data,CampaignReplay route,uint? playerSeed=null)
        {
            if(route?.actions==null || route.level!=data.globalLevel || route.budget!=data.movesProposal ||
                route.seed!=data.tileSeed && !(data.retryOpeningSeeds??Array.Empty<int>()).Contains(route.seed) && (uint)route.seed!=playerSeed)return false;
            var board=new BoardModel(data,(uint)route.seed);
            foreach(var action in route.actions){
                if(!CampaignReplayRules.Apply(board,action,out _,out _))return false;
                var state=board.Checkpoint();
                board=BoardModel.FromCheckpoint(data,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(state)));
                if(JsonUtility.ToJson(board.Checkpoint())!=JsonUtility.ToJson(state))throw new InvalidOperationException("Checkpoint changed");
            }
            return board.Status=="Won" && board.Moves>=0;
        }
    }
}
#endif
