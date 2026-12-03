#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] public sealed class VaultWindow
        {
            public string fixture,clockConvention="whole_turn";
            public int seed,actionIndex,rootId,x,y,beforeHP,beforeColor,afterHP,afterColor;
            public int[] contactIndices,sourcePhaseIndices;
            public int noHitIndex=-1;
            public bool beforePreInputAllowed,requiredBefore,requiredAfter,beforeObservationIdle,afterObservationIdle,revealed;
            public int beforeObservationPhaseIndex,afterObservationPhaseIndex;
            public float beforeObservationPhasePrefix,beforeStart,beforeEnd;
            public float afterObservationPhasePrefix,afterClockAnchorPrefix,afterStart,afterEnd,revealGlobal=-1,doorDoneGlobal=-1;
        }
        [Serializable] public sealed class VaultWindowsPacket
        {
            public int version=1,level=55;
            public string definitionSHA256,vaultCoverageSHA256;
            public string[] declaredCases;
            public List<VaultWindow> windows=new List<VaultWindow>();
        }
        static void WindowNear(float actual,float expected,string why)
        {
            Check(Math.Abs(actual-expected)<.0002f,why);
        }
        static void WindowState(BoardSnapshot snapshot,BoardStep phase,float age,int id,int hp,int color,string why)
        {
            var shown=SafePresentation416.Visible(snapshot,phase,age);
            Check(hp==0?shown==null:shown!=null&&shown.id==id&&shown.hp==hp&&shown.color==color,why);
        }
        static void VerifyWindowContact(TurnResult turn,List<BoardStep> queue,VaultFact fact)
        {
            Check(fact.rawStepIndex>=0&&fact.rawStepIndex<turn.steps.Count,"Window raw source index is missing.");
            var raw=turn.steps[fact.rawStepIndex];
            Check(fact.rawDamageIndex>=0&&fact.rawDamageIndex<raw.damage.Count,"Window ordered damage index is missing.");
            var d=raw.damage[fact.rawDamageIndex];
            Check(raw.kind==fact.sourceKind&&d.family=="referencevault"&&d.id==fact.rootId&&d.x==fact.x&&d.y==fact.y&&
                d.beforeHP==fact.beforeHP&&d.afterHP==fact.afterHP&&d.beforeColor==fact.beforeColor&&d.afterColor==fact.afterColor&&
                d.activation==fact.activation,"Window cannot borrow a different ordered vault credit.");
            WindowNear(d.time,fact.localTime,"Window raw local contact time differs.");
            var owner=SourceOwner(queue,raw);
            Check(owner.phase==fact.phaseIndex,"Window compiled source phase differs.");
            WindowNear(owner.prefix,fact.phasePrefix,"Window source phase prefix differs.");
            WindowNear(owner.prefix+owner.track.start,fact.sourceTrackStart,"Window source track start differs.");
            WindowNear(owner.track.lead,fact.sourceLead,"Window source lead differs.");
            WindowNear(owner.track.holdAt,fact.sourceHoldAt,"Window source hold date differs.");
            WindowNear(owner.track.holdFor,fact.sourceHoldFor,"Window source hold length differs.");
            WindowNear(owner.prefix+EventTime(owner.track,d.time),fact.contactGlobal,"Window full source contact clock differs.");
        }
        public static void ExportVaultWindows(LevelData authored,IEnumerable<Case> sourceCases)
        {
            var cases=sourceCases.ToArray();string factPath=Path.Combine(NativeOutput,"VaultCoverage.json");
            string factHash=Hash(factPath);var facts=JsonUtility.FromJson<VaultBundle>(File.ReadAllText(factPath));
            Check(facts!=null&&facts.level==55&&facts.version==1&&facts.definitionSHA256==Hash(Draft(55)),"Window source packet must be the exact current vault facts.");
            Check(cases.Select(c=>c.name).Distinct().Count()==cases.Length&&facts.declaredCases.SequenceEqual(cases.Select(c=>c.name)),"Window declared case identity/order differs.");
            var packet=new VaultWindowsPacket{definitionSHA256=facts.definitionSHA256,vaultCoverageSHA256=factHash,declaredCases=cases.Select(c=>c.name).ToArray()};
            var credited=new HashSet<int>();var noHits=new HashSet<int>();
            foreach(var data in cases)
            {
                var level=data.component?JsonUtility.FromJson<LevelData>(data.definitionJson):authored;
                Check(data.route!=null&&data.route.level==55&&data.route.seed==data.seed,"Window case needs its exact native replay seed.");
                if(data.component)
                {
                    Check(TextHash(data.definitionJson)==data.definitionSHA256&&TextHash(data.initialCheckpointJson)==data.initialCheckpointSHA256,"Window component definition/checkpoint identity differs.");
                }
                var model=data.component?BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(data.initialCheckpointJson)):new BoardModel(level,(uint)data.seed);
                for(int action=0;action<data.route.actions.Length;action++)
                {
                    model=Restore(level,model);
                    Check(CampaignReplayRules.Apply(model,data.route.actions[action],out var turn,out string error),error);
                    var queue=BoardPlayback.Build(turn.steps,level);Check(queue.Count>0,"Window replay produced no prepared phases.");
                    var contacts=facts.contacts.Select((v,index)=>new{v,index}).Where(p=>p.v.fixture==data.name&&p.v.seed==data.seed&&p.v.actionIndex==action).ToArray();
                    var negatives=facts.noHits.Select((v,index)=>new{v,index}).Where(p=>p.v.fixture==data.name&&p.v.seed==data.seed&&p.v.actionIndex==action).ToArray();
                    var initial=turn.steps.First().before;var final=turn.steps.Last().after;
                    float end=queue.Sum(p=>p.duration),anchor=queue.Take(queue.Count-1).Sum(p=>p.duration);
                    foreach(int rootId in contacts.Select(p=>p.v.rootId).Concat(negatives.Select(p=>p.v.rootId)).Distinct())
                    {
                        var hits=contacts.Where(p=>p.v.rootId==rootId).ToArray();var misses=negatives.Where(p=>p.v.rootId==rootId).ToArray();
                        Check(misses.Length<=1,"One aggregate window supports only its explicit native no-hit index.");
                        var before=initial.pieces.SingleOrDefault(p=>p.family=="referencevault"&&p.id==rootId&&p.IsAnchor);
                        var after=final.pieces.SingleOrDefault(p=>p.family=="referencevault"&&p.id==rootId&&p.IsAnchor);
                        Check(before!=null&&initial.pieces.Count(p=>p.family=="referencevault"&&p.ownerId==rootId)==30,"Causal turn-initial window must own its complete shared vault.");
                        foreach(var hit in hits){Check(credited.Add(hit.index),"A vault fact was assigned to more than one aggregate window.");VerifyWindowContact(turn,queue,hit.v);}
                        foreach(var miss in misses)
                        {
                            Check(noHits.Add(miss.index),"A no-hit fact was assigned to more than one window.");
                            Check(miss.v.rawStepIndex>=0&&miss.v.rawStepIndex<turn.steps.Count,"No-hit raw source index is missing.");
                            var raw=turn.steps[miss.v.rawStepIndex];var owner=SourceOwner(queue,raw);
                            Check(raw.kind==miss.v.sourceKind&&!raw.damage.Any(d=>d.family=="referencevault"&&d.id==rootId),"No-hit window source unexpectedly damaged the vault.");
                            Check(owner.phase==miss.v.phaseIndex,"No-hit window source phase differs.");
                            WindowNear(owner.prefix,miss.v.phasePrefix,"No-hit source prefix differs.");
                            WindowNear(owner.prefix+owner.track.start,miss.v.sourceTrackStart,"No-hit source track differs.");
                            WindowNear(owner.track.lead,miss.v.sourceLead,"No-hit source lead differs.");
                            WindowNear(owner.track.holdAt,miss.v.sourceHoldAt,"No-hit source hold date differs.");
                            WindowNear(owner.track.holdFor,miss.v.sourceHoldFor,"No-hit source hold length differs.");
                            var removed=raw.removed.Where(r=>r.cause=="match").ToArray();
                            Check(raw.kind=="match"&&removed.Length>0&&removed.All(r=>r.piece.color==miss.v.matchedColor)&&miss.v.matchedColor!=miss.v.color,"Wrong-color source must contain its actual non-required-color match.");
                            WindowNear(owner.prefix+EventTime(owner.track,removed.Min(r=>r.time)),miss.v.contactGlobal,"No-hit actual match clock differs.");
                        }
                        var reveals=facts.reveals.Where(v=>v.fixture==data.name&&v.seed==data.seed&&v.actionIndex==action&&v.rootId==rootId).ToArray();
                        Check(reveals.Length==(after==null?1:0),"Final same-action state and exact reveal ownership differ.");
                        float reveal=reveals.Length==0?-1:reveals[0].contactGlobal;
                        var phases=hits.Select(p=>p.v.phaseIndex).Concat(misses.Select(p=>p.v.phaseIndex)).Distinct().OrderBy(i=>i).ToArray();
                        float earliest=hits.Select(p=>p.v.contactGlobal).Concat(misses.Select(p=>p.v.contactGlobal)).Min();
                        Check(earliest>0&&queue[0].duration>0,"A causal before interval must precede the first source contact.");
                        var window=new VaultWindow{fixture=data.name,seed=data.seed,actionIndex=action,rootId=rootId,x=before.x,y=before.y,
                            beforeHP=before.hp,beforeColor=before.color,afterHP=after?.hp??0,afterColor=after!=null?after.color:hits.Last().v.afterColor,
                            contactIndices=hits.Select(p=>p.index).ToArray(),noHitIndex=misses.Length==0?-1:misses[0].index,sourcePhaseIndices=phases,
                            beforePreInputAllowed=true,requiredBefore=true,requiredAfter=true,beforeObservationPhaseIndex=0,beforeObservationPhasePrefix=0,
                            beforeObservationIdle=false,beforeStart=0,beforeEnd=Math.Min(earliest,queue[0].duration)*.5f,
                            afterObservationPhaseIndex=-1,afterObservationPhasePrefix=end,afterObservationIdle=true,afterClockAnchorPrefix=anchor,
                            revealed=reveals.Length==1,revealGlobal=reveal,doorDoneGlobal=reveal<0?-1:reveal+SafeVisual416.OpenSeconds};
                        window.afterStart=Math.Max(end,window.doorDoneGlobal)+TileFall.LandingSeconds;window.afterEnd=window.afterStart+.5f;
                        Check(window.beforeEnd>window.beforeStart&&window.beforeEnd<earliest&&window.afterStart>=end,"Aggregate observer windows cannot cross unowned action/source dates.");
                        Check(final.pieces.Count(p=>p.family=="referencevault"&&p.ownerId==rootId)==(after==null?0:30),"Final aggregate root membership differs.");
                        foreach(float fraction in new[]{0f,.5f,1f})
                        {
                            float beforeTime=Mathf.Lerp(window.beforeStart,window.beforeEnd,fraction);
                            WindowState(final,queue[0],beforeTime,rootId,window.beforeHP,window.beforeColor,"Live sampler does not retain the exact causal before state.");
                            float afterTime=Mathf.Lerp(window.afterStart,window.afterEnd,fraction);
                            WindowState(final,null,afterTime-anchor,rootId,window.afterHP,window.afterColor,"Live sampler does not retain the final same-action after state.");
                            Check(!window.revealed||afterTime>=window.doorDoneGlobal,"Absent-after witness must wait until the actual Safe door animation has finished.");
                        }
                        packet.windows.Add(window);
                    }
                }
                Check(model.Status==data.route.expectedStatus,"Window replay final status differs.");
            }
            Check(credited.Count==facts.contacts.Count&&noHits.Count==facts.noHits.Count,"Every individually dated vault/no-hit fact needs exactly one aggregate owner.");
            Check(Hash(factPath)==factHash,"Vault facts changed during window export.");
            File.WriteAllText(Path.Combine(NativeOutput,"VaultRenderWindows.json"),JsonUtility.ToJson(packet,true));
        }
    }
}
#endif
