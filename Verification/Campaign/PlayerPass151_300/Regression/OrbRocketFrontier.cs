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
    public static class OrbRocketFrontier
    {
        sealed class Node
        {
            public BoardCheckpoint state;
            public Node parent;
            public ReplayMove action;
            public string key;
            public double rank;
        }

        static IEnumerable<ReplayMove> Moves(BoardModel board)
        {
            foreach(var pair in board.LegalSwaps())
            {
                var a=pair[0];var b=pair[1];
                yield return new ReplayMove{kind="swap",ax=a.x,ay=a.y,bx=b.x,by=b.y};
                yield return new ReplayMove{kind="swap",ax=b.x,ay=b.y,bx=a.x,by=a.y};
            }
            foreach(var p in board.Pieces.Values.Where(board.CanActivatePower))
                yield return new ReplayMove{kind="tap",ax=p.x,ay=p.y,bx=p.x,by=p.y};
        }

        static Node Advance(BoardModel board,ReplayMove input,Node parent,string before)
        {
            var turn=input.kind=="tap"?board.Tap(input.ax,input.ay):board.Swap(input.ax,input.ay,input.bx,input.by);
            if(!turn.accepted)return null;
            var move=new ReplayMove{kind=input.kind,ax=input.ax,ay=input.ay,bx=input.bx,by=input.by,
                before=before,after=CampaignReplayRules.Fingerprint(board)};
            var state=board.Checkpoint();
            return new Node{state=state,parent=parent,action=move,key=move.after+"-"+state.random};
        }

        static int Need(BoardModel board,string family) => board.Goals.TryGetValue(family,out var count)?count:0;

        static double Rank(BoardModel b,int variation,uint random)
        {
            int fish=0,pumpkins=0,sculptures=0,tips=0,power=0,pair=0;
            foreach(var p in b.Pieces.Values.Where(p=>p.IsAnchor))
            {
                switch(p.family)
                {
                    case "springreservoir": fish+=12+p.hp;break;
                    case "fishcapsule": fish+=4+p.hp;break;
                    case "riverfish": fish+=p.hp;break;
                    case "pumpkin": pumpkins+=p.hp;break;
                    case "sculpture": sculptures+=p.hp;break;
                    case "blossomreel": tips++;break;
                    case "power":
                        int value=p.power==7?12:p.power==21?5:3;
                        power+=value;
                        foreach(var neighbour in new[]{b.At(p.x+1,p.y),b.At(p.x,p.y+1)})
                            if(neighbour?.family=="power")pair=Math.Max(pair,Math.Min(70,value*(neighbour.power==7?12:neighbour.power==21?5:3)));
                        break;
                }
            }
            int style=variation%5;
            double ghost=Need(b,"ghost"),swords=Need(b,"sword"),statues=Need(b,"sculpture");
            double work=fish*(style==1?2.3:.95)+ghost*(style==2?2.4:1.15)+pumpkins*.45
                +swords*(style==1?5.0:2.6)+sculptures*(style==2?1.9:.8)+statues*1.1
                +tips*2.7+Need(b,"petal")*1.6;
            double setup=Math.Min(1,b.Moves/3.5)*(Math.Min(45,power)+pair*.6);
            double jitter=(unchecked(random*2654435761u+(uint)variation*2246822519u)>>20)/4096.0;
            return -work+setup*(style==3?1.5:.65)+jitter*(style==4?22:3.0);
        }

        static void Search(string work,string name,int variation)
        {
            string dest=Path.Combine(work,"Current",name+".json");
            if(File.Exists(dest))return;
            var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(work,"Original",name+".json")));
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,
                $"HeartOfTheRain/M47/Data/Levels/C{(route.level-1)/50+1:D2}_L{route.level}.json")));
            var opening=new BoardModel(level,(uint)route.seed);
            var nodes=new List<Node>{new Node{state=opening.Checkpoint()}};
            int divergence=-1;
            foreach(var move in route.actions)
            {
                var n=Advance(opening,move,nodes.Last(),CampaignReplayRules.Fingerprint(opening));
                if(n==null || opening.Status!="Playing")break;
                if(divergence<0 && n.action.after!=move.after)divergence=nodes.Count-1;
                nodes.Add(n);
            }
            int[] starts={nodes.Count-1,Math.Max(0,divergence),Math.Max(0,divergence-1),
                Math.Max(0,divergence-3),Math.Max(0,nodes.Count-3),0};
            int start=starts[(variation/5)%starts.Length];
            var active=new List<Node>{nodes[start]};
            int best=int.MaxValue,depth=start;
            int width=variation>=30?19:8;
            while(active.Count>0 && !File.Exists(dest))
            {
                depth++;
                var next=new Dictionary<string,Node>();
                foreach(var source in active)
                {
                    if(File.Exists(dest))return;
                    var state=BoardModel.FromCheckpoint(level,source.state);
                    var before=CampaignReplayRules.Fingerprint(state);
                    foreach(var move in Moves(state))
                    {
                        var board=BoardModel.FromCheckpoint(level,source.state);
                        var n=Advance(board,move,source,before);
                        if(n==null)continue;
                        best=Math.Min(best,board.Goals.Values.Sum());
                        if(board.Status=="Won")
                        {
                            var path=new List<ReplayMove>();
                            for(var p=n;p.parent!=null;p=p.parent)path.Add(p.action);
                            path.Reverse();route.actions=path.ToArray();
                            lock(WriteLock)
                                if(!File.Exists(dest))File.WriteAllText(dest,JsonUtility.ToJson(route,true));
                            Debug.Log($"FRONTIER_WIN {name} prefix={start} moves={path.Count} variation={variation}");return;
                        }
                        if(board.Status!="Playing" || next.ContainsKey(n.key))continue;
                        n.rank=Rank(board,variation,n.state.random);
                        next.Add(n.key,n);
                    }
                }
                active=next.Values.OrderByDescending(c=>c.rank).ThenBy(c=>c.key,StringComparer.Ordinal).Take(width).ToList();
            }
            if(!File.Exists(dest))Debug.Log($"FRONTIER_TRIAL {name} prefix={start} variation={variation} best={best} depth={depth}");
        }
        static readonly object WriteLock=new object();

        public static void Run()
        {
            string work=Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT");
            var names=Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT_SELECTED").Split(',');
            if(names.Any(string.IsNullOrEmpty))throw new ArgumentException("Select the affected route names.");
            int workers=int.Parse(Environment.GetEnvironmentVariable("HOTR_ROUTE_IMPACT_WORKERS"));
            int[] variants={0,6,12,1,7,13,3,8,2,4,10,15,20,25,11,16,21,26,17,22,27,30,36,42,45,51,57};
            var jobs=from v in variants from name in names select new {name,v};
            Parallel.ForEach(jobs,new ParallelOptions{MaxDegreeOfParallelism=workers},j=>Search(work,j.name,j.v));
            int pending=names.Count(n=>!File.Exists(Path.Combine(work,"Current",n+".json")));
            Debug.Log($"FRONTIER_COMPLETE pending={pending}");EditorApplication.Exit(pending==0?0:1);
        }
    }
}
#endif
