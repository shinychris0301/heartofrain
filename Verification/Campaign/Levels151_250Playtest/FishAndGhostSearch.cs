#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
namespace HeartOfTheRain.Verification
{
    public static class FishAndGhostSearch
    {
        sealed class Node
        {
            public BoardCheckpoint state;
            public Node parent;
            public ReplayMove move;
            public string key;
            public double[] merit;
            public int remaining;
        }
        static TurnResult Apply(BoardModel b,ReplayMove m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
        static double Power(int kind)=>kind==7?14:kind==21?5:3;
        // The level's fish counter stays fixed for most of a tank's life. Include the
        // work still inside intact tanks and capsules when comparing legal choices.
        static void Rate(Node n,BoardModel b,int variation)
        {
            int ghost=b.Goals["ghost"],pumpkin=b.Goals["pumpkin"],fish=b.Goals["riverfish"];
            n.remaining=ghost+pumpkin+fish;
            double work=0,hp=0,powers=0,pair=0;
            foreach(var p in b.Pieces.Values)
            {
                if (!p.IsAnchor) continue;
                if(p.family=="springreservoir")work+=12+p.hp;
                else if(p.family=="fishcapsule")work+=4+p.hp;
                else if(p.family=="riverfish")work+=p.hp;
                else if(p.family=="pumpkin")hp+=p.hp;
                else if(p.family=="power")
                {
                    var weight=Power(p.power);powers+=weight;
                    foreach(var q in new[]{b.At(p.x+1,p.y),b.At(p.x,p.y+1)})
                        if(q?.family=="power") pair=Math.Max(pair,Math.Min(100,weight*Power(q.power)));
                }
            }
            uint noise=unchecked(n.state.random*2654435761u+(uint)variation*2246822519u);
            double jitter=(noise>>20)/4096.0;
            double future=Math.Min(1,b.Moves/4.0);
            double setups=(Math.Min(35,powers)+Math.Min(68,pair)*.65)*future;
            double hardest=Math.Max(ghost,work*.9);
            // Reserve frontier slots for ghost collection, fish progression, power-building,
            // balanced progress and alternative refill chains at every depth.
            n.merit=new[]{
                -ghost*1.25-work-hp*.40+setups*.70-hardest*.65+jitter*5,
                -ghost*.75-work*2.15-hp*.50+setups*.60+jitter*8,
                -ghost*2.35-work*.70-hp*.20+setups*.85+jitter*8,
                -ghost*.90-work*1.15-hp*.60+setups*1.95+jitter*8,
                -ghost-work-hp*.45+setups*.55-hardest*.65+jitter*26,
            };
        }
        static List<ReplayMove> Actions(BoardModel b)
        {
            var result=new List<ReplayMove>();
            foreach(var pair in b.LegalSwaps())
            {
                var a=pair[0];var z=pair[1];
                result.Add(new ReplayMove{kind="swap",ax=a.x,ay=a.y,bx=z.x,by=z.y});
                // Reversing an ordinary swipe can change the cell a new power occupies.
                result.Add(new ReplayMove{kind="swap",ax=z.x,ay=z.y,bx=a.x,by=a.y});
            }
            foreach(var p in b.Pieces.Values.Where(b.CanActivatePower))result.Add(new ReplayMove{kind="tap",ax=p.x,ay=p.y});
            return result;
        }
        static ReplayMove[] Trace(Node n)
        {
            var moves=new List<ReplayMove>();
            for(;n?.parent!=null;n=n.parent)moves.Add(n.move);
            moves.Reverse();return moves.ToArray();
        }
        public static void Run()
        {
            var work=Environment.GetEnvironmentVariable("HOTR_FISH_SEARCH");
            string dir=Path.Combine(work,"AlternateWins");
            Directory.CreateDirectory(dir);
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C05_L241.json")));
            var seeds=new[]{241037,241109};
            for(int variation=0;variation<3;variation++)
            foreach(int seed in seeds)
            {
                var file=Path.Combine(dir,seed==level.tileSeed?"Level241.json":$"Level241-{seed}.json");
                if(File.Exists(file))continue;
                var start=new BoardModel(level,(uint)seed);
                var frontier=new List<Node>{new Node{state=start.Checkpoint()}};
                var width=variation==0?13:variation==1?23:34;
                int expansions=0,best=999;
                for(int depth=1;depth<=level.movesProposal && frontier.Count>0 && !File.Exists(file);depth++)
                {
                    var next=new Dictionary<string,Node>();
                    Node win=null;
                    Parallel.ForEach(frontier,new ParallelOptions{MaxDegreeOfParallelism=5},parent=>
                    {
                        var source=BoardModel.FromCheckpoint(level,parent.state);
                        var before=CampaignReplayRules.Fingerprint(source);
                        var seen=new HashSet<string>();
                        foreach(var m in Actions(source))
                        {
                            if(Volatile.Read(ref win)!=null)return;
                            var b=BoardModel.FromCheckpoint(level,parent.state);
                            var turn=Apply(b,m);
                            if(!turn.accepted)continue;
                            Interlocked.Increment(ref expansions);
                            m.before=before;m.after=CampaignReplayRules.Fingerprint(b);
                            if(!seen.Add(m.after))continue;
                            var child=new Node{move=m,parent=parent,key=m.after};
                            if(b.Status=="Won")
                            {
                                lock(next){if(win==null)win=child;}return;
                            }
                            int remain=b.Goals.Values.Sum();
                            lock(next){if(remain<best)best=remain;}
                            if(b.Status!="Playing")continue;
                            child.state=b.Checkpoint();
                            child.key+=":"+child.state.random;
                            Rate(child,b,variation);
                            lock(next){if(!next.ContainsKey(child.key))next.Add(child.key,child);}
                        }
                    });
                    if(win!=null)
                    {
                        var replay=new CampaignReplay{level=241,seed=seed,budget=level.movesProposal,expectedStatus="Won",actions=Trace(win)};
                        var verify=new BoardModel(level,(uint)seed);
                        foreach(var move in replay.actions)if(!CampaignReplayRules.Apply(verify,move,out _,out _))throw new InvalidOperationException("Bad witness");
                        if(verify.Status!="Won" || verify.Goals.Values.Any(v=>v!=0))throw new InvalidOperationException("Bad finish");
                        var tmp=file+".beam";
                        File.WriteAllText(tmp,JsonUtility.ToJson(replay,true));
                        if(!File.Exists(file))File.Move(tmp,file);
                        Debug.Log($"FISH_SEARCH_CLEAR {seed} {depth} moves {expansions} expansions");
                        break;
                    }
                    var rankings=Enumerable.Range(0,5).Select(policy=>next.Values.OrderByDescending(c=>c.merit[policy])
                        .ThenBy(c=>c.key,StringComparer.Ordinal).GetEnumerator()).ToArray();
                    var keep=new List<Node>();var keys=new HashSet<string>();
                    while(keep.Count<width && keep.Count<next.Count)
                    {
                        foreach(var rank in rankings)
                        {
                            while(rank.MoveNext())if(keys.Add(rank.Current.key)){keep.Add(rank.Current);break;}
                            if(keep.Count==width)break;
                        }
                    }
                    foreach(var rank in rankings)rank.Dispose();
                    frontier=keep;
                    Debug.Log($"FISH_SEARCH {seed} variant={variation} depth={depth} best={best} expanded={expansions}");
                }
            }
            EditorApplication.Exit(seeds.All(s=>File.Exists(Path.Combine(dir,s==level.tileSeed?"Level241.json":$"Level241-{s}.json")))?0:1);
        }
    }
}
#endif
