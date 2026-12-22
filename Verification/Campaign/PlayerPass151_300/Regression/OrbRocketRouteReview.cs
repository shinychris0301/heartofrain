#if UNITY_EDITOR
using System;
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
    public static class OrbRocketRouteReview
    {
        [Serializable] sealed class Outcome
        {
            public int level,seed,budget,originalTurns,accepted,firstDifference,orbRocketCombos;
            public string finalFingerprint,status;
            public bool identical,cleared;
        }
        [Serializable] sealed class Receipt
        {
            public int level,seed,budget,moves;
            public string terminalFingerprint;
            public bool androidInputs;
        }
        [Serializable] sealed class EarlierAttempts { public PreviousTrial[] trials; }
        [Serializable] sealed class PreviousTrial { public int seed,boardSeed; public string status; public string[] inputs; }

        static string Work => Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT");

        public static void Run()
        {
            string mode=Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT_MODE") ?? "audit";
            string selected=Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT_SELECTED");
            string original=Path.Combine(Work,"Original");
            var files=Directory.GetFiles(original,"*.json").OrderBy(f=>f,StringComparer.Ordinal).ToArray();
            if(!string.IsNullOrEmpty(selected))
            {
                var ids=new HashSet<string>(selected.Split(','));
                files=files.Where(f=>ids.Contains(Path.GetFileNameWithoutExtension(f))).ToArray();
            }
            Directory.CreateDirectory(Path.Combine(Work,"Observed"));
            Directory.CreateDirectory(Path.Combine(Work,"Current"));
            Directory.CreateDirectory(Path.Combine(Work,"Diagnostics"));
            Directory.CreateDirectory(Path.Combine(Work,"Verified"));
            var errors=new System.Collections.Concurrent.ConcurrentBag<string>();
            int workers=int.TryParse(Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT_WORKERS"),out int count)?count:6;
            Parallel.ForEach(files,new ParallelOptions{MaxDegreeOfParallelism=workers},file=>
            {
                try { RunOne(file,mode); }
                catch(Exception e) { errors.Add(file+" "+e); Debug.LogError(file+" "+e); }
            });
            if(mode=="verify" && string.IsNullOrEmpty(selected) && errors.IsEmpty)
            {
                try { ChapterTwoDraftVerification.VerifyChapterFourSourceMechanics(); }
                catch(Exception e) { errors.Add(e.ToString()); Debug.LogException(e); }
            }
            Debug.Log($"ROUTE_IMPACT_COMPLETE mode={mode} routes={files.Length} faults={errors.Count}");
            EditorApplication.Exit(errors.Count==0?0:1);
        }

        static void RunOne(string file,string mode)
        {
            string name=Path.GetFileName(file);
            var archive=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(file));
            int n=archive.level;
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                $"HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:D2}_L{n}.json")));
            string output=Path.Combine(Work,"Current",name);
            if(mode=="verify")
            {
                bool android=name.StartsWith("Android",StringComparison.Ordinal);
                var route=android?archive:JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(File.Exists(output)?output:file));
                if(route.level!=archive.level || route.seed!=archive.seed || route.budget!=archive.budget)
                    throw new InvalidDataException("Replacement changed the archived level, seed or move budget.");
                if(!android && route.seed!=level.tileSeed && !level.retryOpeningSeeds.Contains(route.seed))
                    throw new InvalidDataException("Unconfigured seed.");
                if(android) FingerprintCoordinates(level,route);
                var fingerprint=Check(level,route);
                var receipt=new Receipt{level=n,seed=route.seed,budget=level.movesProposal,moves=route.actions.Length,
                    terminalFingerprint=fingerprint,androidInputs=android};
                File.WriteAllText(Path.Combine(Work,"Verified",name),JsonUtility.ToJson(receipt));
                Debug.Log($"CURRENT_ROUTE_VERIFIED {n} {route.seed} {route.actions.Length}");
                return;
            }
            if(mode=="repair" && File.Exists(output))return;
            var board=new BoardModel(level,unchecked((uint)archive.seed));
            var result=new Outcome{level=n,seed=archive.seed,budget=level.movesProposal,originalTurns=archive.actions.Length};
            var prefix=new List<ReplayMove>();
            var states=new List<BoardCheckpoint>{board.Checkpoint()};
            foreach(var input in archive.actions)
            {
                if(board.Status!="Playing")break;
                var move=new ReplayMove{kind=input.kind,ax=input.ax,ay=input.ay,bx=input.bx,by=input.by,
                    before=CampaignReplayRules.Fingerprint(board)};
                var a=board.At(move.ax,move.ay);var b=board.At(move.bx,move.by);
                if(move.kind=="swap" && a?.family=="power" && b?.family=="power" && BoardModel.Combo(a.power,b.power)==8)
                    result.orbRocketCombos++;
                var turn=move.kind=="swap"?board.Swap(move.ax,move.ay,move.bx,move.by):board.Tap(move.ax,move.ay);
                if(!turn.accepted){if(result.firstDifference==0)result.firstDifference=prefix.Count+1;break;}
                move.after=CampaignReplayRules.Fingerprint(board);
                if((input.before!=move.before || input.after!=move.after) && result.firstDifference==0)
                    result.firstDifference=prefix.Count+1;
                prefix.Add(move);
                if(mode=="repair")states.Add(board.Checkpoint());
            }
            result.accepted=prefix.Count;result.finalFingerprint=CampaignReplayRules.Fingerprint(board);
            result.status=board.Status;result.cleared=board.Status=="Won" && board.Goals.Values.All(v=>v==0);
            result.identical=result.cleared && prefix.Count==archive.actions.Length && result.firstDifference==0;
            if(mode=="audit")
                File.WriteAllText(Path.Combine(Work,"Observed",name),JsonUtility.ToJson(result));
            if(result.cleared)
            {
                if(!result.identical){archive.actions=prefix.ToArray();Check(level,archive);Save(output,archive);}
                return;
            }
            if(mode!="repair")return;
            var alternative=TryOtherRecordedWins(level,archive.seed);
            if(alternative!=null)
            {
                archive.actions=alternative;Check(level,archive);Save(output,archive);
                Debug.Log($"CURRENT_ROUTE_ALTERNATE {name}");return;
            }
            int millis=int.TryParse(Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT_MS"),out int ms)?ms:10000;
            int last=states.Count-1,change=Math.Max(0,result.firstDifference-1);
            int[] starts=millis>=12000?new[]{last,Math.Max(0,last-1),change,Math.Max(0,change-2),Math.Max(0,change-5),0}
                :new[]{last,change,Math.Max(0,change-2),0};
            foreach(int index in starts.Distinct())
            {
                var fork=BoardModel.FromCheckpoint(level,states[index]);
                if(fork.Status!="Playing")continue;
                var suffix=GuidedFinish(level,states[index],archive.seed+index, Math.Min(15,Math.Max(3,millis/800)));
                if(suffix==null) suffix=ChapterTwoReferenceSolver.FindDeviceClear(fork,millis,millis>=12000?2:4,14);
                if(suffix==null)continue;
                archive.actions=prefix.Take(index).Concat(suffix).ToArray();
                Check(level,archive);Save(output,archive);
                Debug.Log($"CURRENT_ROUTE_RECOVERED {name} prefix={index} actions={archive.actions.Length}");return;
            }
            if(name.StartsWith("Android",StringComparison.Ordinal))return;
            var fresh=ChapterTwoReferenceSolver.FindVerifiedRoute(level,archive.seed,millis*2,out string diagnostic);
            File.WriteAllText(Path.Combine(Work,"Diagnostics",name),diagnostic);
            if(fresh!=null) { Check(level,fresh);Save(output,fresh);Debug.Log("CURRENT_ROUTE_SEARCHED "+name); }
        }

        static ReplayMove[] TryOtherRecordedWins(LevelData level,int seed)
        {
            var candidates=Path.Combine(Work,"Alternates");
            if(!Directory.Exists(candidates))return null;
            foreach(var file in Directory.GetFiles(candidates,$"Level{level.globalLevel}.json",SearchOption.AllDirectories))
            {
                var previous=JsonUtility.FromJson<EarlierAttempts>(File.ReadAllText(file));
                foreach(var trial in previous.trials.Where(t=>t.status=="Won" && (t.seed==seed || t.boardSeed==seed)))
                {
                    var board=new BoardModel(level,unchecked((uint)seed));
                    var moves=new List<ReplayMove>();
                    foreach(var text in trial.inputs)
                    {
                        if(board.Status!="Playing")break;
                        var xy=text.Substring(1).Split(',').Select(int.Parse).ToArray();
                        bool tap=text[0]=='t';
                        var move=new ReplayMove{kind=tap?"tap":"swap",ax=xy[0],ay=xy[1],bx=tap?xy[0]:xy[2],
                            by=tap?xy[1]:xy[3],before=CampaignReplayRules.Fingerprint(board)};
                        var turn=tap?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
                        if(!turn.accepted)break;
                        move.after=CampaignReplayRules.Fingerprint(board);moves.Add(move);
                    }
                    if(board.Status=="Won")return moves.ToArray();
                }
            }
            return null;
        }

        static ReplayMove[] GuidedFinish(LevelData level,BoardCheckpoint state,int seed,int trials)
        {
            for(int i=0;i<trials;i++)
            {
                var board=BoardModel.FromCheckpoint(level,state);
                var choices=new System.Random(unchecked(seed*31+i*7919));
                var path=new List<ReplayMove>();
                while(board.Status=="Playing")
                {
                    var input=ChapterSixForwardPlayer.Choose(board,i%3,choices);
                    if(input==null)break;
                    var move=new ReplayMove{kind=input.kind,ax=input.ax,ay=input.ay,bx=input.bx,by=input.by,
                        before=CampaignReplayRules.Fingerprint(board)};
                    var turn=input.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
                    if(!turn.accepted)break;
                    move.after=CampaignReplayRules.Fingerprint(board);
                    path.Add(move);
                }
                if(board.Status=="Won")return path.ToArray();
            }
            return null;
        }

        static void Save(string path,CampaignReplay route) => File.WriteAllText(path,JsonUtility.ToJson(route,true));

        static void FingerprintCoordinates(LevelData level,CampaignReplay replay)
        {
            var board=new BoardModel(level,unchecked((uint)replay.seed));
            foreach(var move in replay.actions)
            {
                move.before=CampaignReplayRules.Fingerprint(board);
                var result=move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);
                if(!result.accepted)throw new InvalidDataException("Rejected Android gesture.");
                move.after=CampaignReplayRules.Fingerprint(board);
            }
        }

        static string Check(LevelData level,CampaignReplay route)
        {
            var board=new BoardModel(level,unchecked((uint)route.seed));
            if(route.level!=level.globalLevel || route.budget!=level.movesProposal ||
               route.expectedStatus!="Won" || route.actions.Length>level.movesProposal)
                throw new InvalidDataException("Invalid route metadata");
            foreach(var move in route.actions)
            {
                int starting=board.Moves;
                if(!CampaignReplayRules.Apply(board,move,out _,out string message))
                    throw new InvalidOperationException("Rejected recorded move: "+message);
                if(board.Moves!=starting-1)throw new InvalidDataException("Unexpected move cost.");
                board.Validate();
                var saved=JsonUtility.ToJson(board.Checkpoint());
                board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(saved));
                if(JsonUtility.ToJson(board.Checkpoint())!=saved)throw new InvalidOperationException("Checkpoint changed");
            }
            if(board.Status!="Won" || board.Goals.Values.Any(v=>v!=0))throw new InvalidOperationException("Incomplete route");
            return CampaignReplayRules.Fingerprint(board);
        }
    }
}
#endif
