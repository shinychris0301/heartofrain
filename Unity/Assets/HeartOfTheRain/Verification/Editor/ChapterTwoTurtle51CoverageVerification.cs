#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace HeartOfTheRain.Verification
{
    // Verification-only natural routes. Never injects powers/tools or edits data.
    public static class ChapterTwoTurtle51CoverageVerification
    {
        [Serializable] public sealed class Expectation {public int actionIndex,row,direction,fromX,toX;public string sourceKind,sourceId;public bool requireTravel=true;}
        [Serializable] public sealed class Case {public string name;public CampaignReplay route;public List<Expectation> expectations=new List<Expectation>();}
        [Serializable] public sealed class Bundle {public int version=1,level=51;public string definitionSHA256;public List<Case> cases=new List<Case>();}
        [Serializable] sealed class ActivationAudit {public int actionIndex,row,direction,fromX,toX;public string sourceKind,sourceId;public bool lowerRowSideContact,earnedPowerBodyContact;}
        [Serializable] sealed class RouteAudit {public int seed,actions,movesLeft,coverageMask,checkpointRestorations;public string status,finalFingerprint;public List<ActivationAudit> activations=new List<ActivationAudit>();}
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",definitionSha256;
            public string scope="Level51 only. Actual current authored opening and configured retry seeds, normal swap/tap actions, no powers/tools/extra moves/data changes. Every route/prefix freshly replays with exact settled state and RNG restoration. Offline search proves model reachability; Android input/rendering is separate.";
            public int checks,simulations,coverageMask;public List<RouteAudit> routes=new List<RouteAudit>();public List<string> searchFaults=new List<string>();
        }
        sealed class Node {public BoardCheckpoint state;public Node parent;public ReplayMove move;public int mask;public double score;}
        static Report report;
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Output=>Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_TURTLE51_NATIVE_OUTPUT")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/Native"));
        static readonly MethodInfo Choices=typeof(ChapterTwoReferenceSolver).GetMethod("Choices",BindingFlags.Static|BindingFlags.NonPublic);
        static void Need(bool value,string detail){report.checks++;if(!value)throw new InvalidOperationException(detail);}
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static string Fingerprint(BoardModel b)=>CampaignReplayRules.Fingerprint(b);
        static TurnResult Apply(BoardModel b,ReplayMove m)=>m.kind=="tap"?b.Tap(m.ax,m.ay):b.Swap(m.ax,m.ay,m.bx,m.by);
        static int Bits(int mask){int n=0;for(;mask!=0;mask>>=1)n+=mask&1;return n;}
        static int Observe(TurnResult turn,int index,List<ActivationAudit> rows=null,List<Expectation> expectations=null)
        {
            int mask=0;
            for(int i=0;i<turn.steps.Count;i++){
                var step=turn.steps[i];var a=step.turtleRoll;if(a==null)continue;
                var match=turn.steps.Take(i).LastOrDefault(s=>s.kind=="match");
                bool side=a.sourceKind=="match"&&match!=null&&match.removed.Where(r=>r.cause=="match").Select(r=>(Cell)r.piece)
                    .Concat(match.created).Any(c=>c.y==a.row&&Math.Abs(c.x-a.fromX)==1);
                bool lower=side&&a.row<8,power=a.sourceKind=="power",travel=a.fromX!=a.toX;
                if(lower)mask|=1;if(power)mask|=2;if(travel&&a.direction<0)mask|=4;if(travel&&a.direction>0)mask|=8;
                rows?.Add(new ActivationAudit{actionIndex=index,row=a.row,direction=a.direction,fromX=a.fromX,toX=a.toX,
                    sourceKind=a.sourceKind,sourceId=a.sourceId,lowerRowSideContact=lower,earnedPowerBodyContact=power});
                expectations?.Add(new Expectation{actionIndex=index,row=a.row,direction=a.direction,sourceKind=a.sourceKind,sourceId=a.sourceId,fromX=a.fromX,toX=a.toX,requireTravel=travel});
            }
            return mask;
        }
        static RouteAudit Replay(LevelData level,CampaignReplay route,Case coverageCase)
        {
            Need(route.level==51&&route.budget==23&&route.actions.Length>0&&route.actions.Length<=23,"A natural51 route has invalid identity or budget.");
            var b=new BoardModel(level,(uint)route.seed);b.ValidateCampaignOpening();
            Need(b.Pieces.Values.All(p=>p.family!="power")&&b.Active.Count==81&&b.Goals["crate"]==44&&b.Goals["millcart"]==1,"Natural coverage must start at the unchanged clean51 opening.");
            var row=new RouteAudit{seed=route.seed};
            for(int i=0;i<route.actions.Length;i++){
                var checkpoint=b.Checkpoint();var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));
                Need(JsonUtility.ToJson(checkpoint)==JsonUtility.ToJson(restored.Checkpoint()),"Checkpoint changed exact model state or refill RNG.");
                b=restored;row.checkpointRestorations++;int before=b.Moves;
                Need(route.actions[i].kind=="tap"||route.actions[i].kind=="swap","Coverage may only use natural swap/tap commands.");
                Need(CampaignReplayRules.Apply(b,route.actions[i],out var turn,out var error),"Natural route diverged at "+route.seed+"/"+i+": "+error);
                Need(b.Moves==before-1,"Natural action did not cost exactly one native move.");b.Validate();
                row.coverageMask|=Observe(turn,i,row.activations,coverageCase.expectations);
            }
            var terminal=b.Checkpoint();var terminalRestored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(terminal)));
            Need(JsonUtility.ToJson(terminal)==JsonUtility.ToJson(terminalRestored.Checkpoint()),"Terminal/prefix checkpoint changed exact model state or refill RNG.");
            b=terminalRestored;row.checkpointRestorations++;
            row.actions=route.actions.Length;row.movesLeft=b.Moves;row.status=b.Status;row.finalFingerprint=Fingerprint(b);
            Need(route.expectedStatus==b.Status,"Coverage route terminal assertion differs from the actual model.");
            if(route.expectedStatus=="Won")Need(b.Goals.Values.All(n=>n==0),"A claimed clear still has objectives.");
            else Need(route.expectedStatus=="Playing","A coverage prefix may only finish in Playing or Won.");
            report.routes.Add(row);report.coverageMask|=row.coverageMask;return row;
        }
        static double Potential(BoardModel b)
        {
            var actor=b.Pieces.Values.FirstOrDefault(p=>p.family=="millcart");if(actor==null)return -1000;
            double result=(8-actor.y)*3;
            foreach(var p in b.Pieces.Values.Where(p=>p.family=="power")){
                result+=8;
                if(p.power==4&&p.y==actor.y||p.power==5&&p.x==actor.x)result+=180;
                if(p.power==21&&Math.Abs(p.x-actor.x)<=2&&Math.Abs(p.y-actor.y)<=2)result+=110;
                result-=Math.Abs(p.x-actor.x)*.1+Math.Abs(p.y-actor.y)*.1;
            }
            return result;
        }
        static CampaignReplay BuildRoute(LevelData level,int seed,Node node)
        {
            var moves=new List<ReplayMove>();for(var p=node;p.parent!=null;p=p.parent)moves.Add(p.move);moves.Reverse();
            return new CampaignReplay{level=51,seed=seed,budget=23,actions=moves.ToArray(),expectedStatus=node.state.board.status};
        }
        static CampaignReplay SearchPrefix(LevelData level,int seed,int missing,int milliseconds)
        {
            var clock=Stopwatch.StartNew();var opening=new BoardModel(level,(uint)seed);Node best=null;int bestBits=0;
            for(int policy=0;policy<3&&clock.ElapsedMilliseconds<milliseconds;policy++){
                var frontier=new List<Node>{new Node{state=opening.Checkpoint()}};int width=6+policy*4,branches=18+policy*6;
                for(int depth=0;depth<23&&frontier.Count>0&&clock.ElapsedMilliseconds<milliseconds;depth++){
                    var next=new Dictionary<string,Node>();
                    foreach(var parent in frontier){
                        if(clock.ElapsedMilliseconds>=milliseconds)break;
                        var source=BoardModel.FromCheckpoint(level,parent.state);
                        var choices=(List<ReplayMove>)Choices.Invoke(null,new object[]{source,branches});
                        foreach(var action in choices){
                            if(clock.ElapsedMilliseconds>=milliseconds)break;
                            try{
                                var b=BoardModel.FromCheckpoint(level,parent.state);string before=Fingerprint(b);report.simulations++;
                                var turn=Apply(b,action);if(!turn.accepted)continue;b.Validate();
                                var node=new Node{parent=parent,mask=parent.mask|Observe(turn,depth),state=b.Checkpoint(),move=new ReplayMove{
                                    kind=action.kind,ax=action.ax,ay=action.ay,bx=action.bx,by=action.by,before=before,after=Fingerprint(b)}};
                                int bits=Bits(node.mask&missing);
                                node.score=bits*10000+Potential(b)+(policy==1?b.Pieces.Values.Count(p=>p.family=="power")*12:0);
                                if((b.Status=="Playing"||b.Status=="Won")&&(bits>bestBits||bits==bestBits&&best!=null&&node.score>best.score)){best=node;bestBits=bits;}
                                if((node.mask&missing)==missing&&(b.Status=="Playing"||b.Status=="Won"))return BuildRoute(level,seed,node);
                                if(b.Status!="Playing"||b.Goals["millcart"]==0)continue;
                                string key=Fingerprint(b)+":"+node.state.random+":"+node.state.nextId+":"+node.mask;
                                if(!next.TryGetValue(key,out var prior)||node.score>prior.score)next[key]=node;
                            }catch(Exception error){if(report.searchFaults.Count<5)report.searchFaults.Add(error.ToString());}
                        }
                    }
                    frontier=next.OrderByDescending(p=>p.Value.score).ThenBy(p=>p.Key,StringComparer.Ordinal).Take(width).Select(p=>p.Value).ToList();
                }
            }
            return bestBits>0&&(best.state.board.status=="Playing"||best.state.board.status=="Won")?BuildRoute(level,seed,best):null;
        }
        public static void Run()
        {
            report=new Report();Directory.CreateDirectory(Output);
            try{
                string path=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L051.json");report.definitionSha256=Hash(path);
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                Need(level.globalLevel==51&&level.turtleRollVersion==1&&level.initialPowerUps.Length==0&&level.movesProposal==23,"Only the current clean Turtle51 definition is accepted.");
                Need(Hash(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L051.json"))==report.definitionSha256,"Live and draft51 differ.");
                Need(Choices!=null,"The existing deterministic natural choice policy is missing.");
                var bundle=new Bundle{definitionSHA256=report.definitionSha256};var clears=new List<CampaignReplay>();
                foreach(int seed in new[]{level.tileSeed}.Concat(level.retryOpeningSeeds)){
                    var route=ChapterTwoReferenceSolver.FindVerifiedRoute(level,seed,15000,out string diagnostic);
                    File.WriteAllText(Path.Combine(Output,"Search_"+seed+".json"),diagnostic+"\n");
                    Need(route!=null,"No current native-budget clear found for seed "+seed);
                    var coverageCase=new Case{name="Clear_"+seed,route=route};Replay(level,route,coverageCase);clears.Add(route);bundle.cases.Add(coverageCase);
                    Debug.Log("PASS_TURTLE51_NATURAL_CLEAR seed="+seed+" actions="+route.actions.Length+" coverage="+report.coverageMask);
                }
                foreach(int seed in new[]{level.tileSeed}.Concat(level.retryOpeningSeeds)){
                    if(report.coverageMask==15)break;
                    var prefix=SearchPrefix(level,seed,15&~report.coverageMask,15000);if(prefix==null)continue;
                    var coverageCase=new Case{name="NaturalContacts_"+seed,route=prefix};Replay(level,prefix,coverageCase);bundle.cases.Add(coverageCase);
                }
                var archive=new CampaignReplaySet{milestone="Current Turtle51 authored and configured retries",scope="Level51 only. Three fresh all-goal wins after exact settled checkpoint/RNG restoration; no tools, starting powers, extra moves or board edits.",runs=clears.ToArray()};
                File.WriteAllText(Path.Combine(Output,"CurrentReplays.json"),JsonUtility.ToJson(archive,true)+"\n");
                File.WriteAllText(Path.Combine(Output,"NaturalCoverage.json"),JsonUtility.ToJson(bundle,true)+"\n");
                Need(Hash(path)==report.definitionSha256,"Verification changed the authored definition.");
                report.status=report.coverageMask==15?"PASS_TURTLE51_NATURAL_CLEARS_AND_CONTACT_COVERAGE":"PASS_TURTLE51_CLEARS_CONTACT_COVERAGE_PARTIAL";
                Debug.Log(report.status+" mask="+report.coverageMask+" checks="+report.checks);
            }catch(Exception error){report.status="FAIL_TURTLE51_NATURAL_VERIFICATION";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true)+"\n");
            if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_",StringComparison.Ordinal)?0:1);
        }
    }
}
#endif
