#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle53Verification
    {
        [Serializable] sealed class EggMotionWitness { public int actionIndex,rawStepIndex,id,fromX,fromY,toX,toY,hpBefore,hpAfter;public string clockConvention="whole_turn";public int phaseIndex;public float phasePrefix,ownerTrackStart,motionStart,motionEnd,motionLead;public List<CompiledEggLeg> compiledLegs=new List<CompiledEggLeg>(); }
        [Serializable] sealed class CompiledEggLeg {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] sealed class EggMotionCase { public string name;public bool component;public int seed,commands;public List<EggMotionWitness> falls=new List<EggMotionWitness>(); }
        [Serializable] sealed class EggMotionReport { public string status="RUNNING",error="",scope="Read-only actual native model replay scan. Zero means the qualified route has no existing-egg gravity motion, not that egg gravity is disabled. No runtime/data edits or Android claim.";public List<EggMotionCase> cases=new List<EggMotionCase>(); }
        [Serializable] sealed class EggScanComponent { public string name,definitionJson,initialCheckpointJson;public int seed;public CampaignReplay route; }
        [Serializable] sealed class EggScanBundle { public EggScanComponent[] cases; }
        [Serializable] sealed class EggCoverageCase { public string name;public bool component;public CampaignReplay route;public List<EggMotionWitness> eggExpectations; }
        [Serializable] sealed class EggCoverageBundle { public int version=1,level=53;public string definitionSHA256;public List<EggCoverageCase> cases=new List<EggCoverageCase>(); }
        sealed class EggClockOwner {public Track track;public List<FallLeg> legs;public int phaseIndex;public float phasePrefix;}
        static void BindEggClock(EggMotionWitness witness,List<BoardStep> queue)
        {
            var candidates=new List<EggClockOwner>();float prefix=0;int phaseIndex=0;
            foreach(var phase in queue){foreach(var t in Flatten(phase))foreach(var motion in t.step.motion.Where(m=>m.id==witness.id&&!m.spawned)){
                var legs=motion.path??new List<FallLeg>{new FallLeg{fromX=motion.fromX,fromY=motion.fromY,toX=motion.toX,toY=motion.toY,delay=motion.delay,seconds=motion.seconds}};
                for(int first=0;first<legs.Count;first++)if(legs[first].fromX==witness.fromX&&legs[first].fromY==witness.fromY){
                    for(int last=first;last<legs.Count;last++){
                        if(last>first&&(legs[last-1].toX!=legs[last].fromX||legs[last-1].toY!=legs[last].fromY))break;
                        if(legs[last].toX!=witness.toX||legs[last].toY!=witness.toY)continue;
                        candidates.Add(new EggClockOwner{phaseIndex=phaseIndex,phasePrefix=prefix,track=new Track{step=t.step,start=prefix+t.start,lead=t.lead,holdAt=t.holdAt,holdFor=t.holdFor},legs=legs.GetRange(first,last-first+1)});break;
                    }
                }
            }prefix+=phase.duration;phaseIndex++;}
            var dated=candidates.Where(c=>c.track.step.kind=="gravity").ToArray();if(dated.Length==0)dated=candidates.ToArray();if(dated.Length!=1)throw new InvalidOperationException("Existing egg leg needs one actual compiled motion owner: "+witness.id+" step"+witness.rawStepIndex+" owners"+dated.Length);
            var owner=dated[0];foreach(var leg in owner.legs){float begin=EventTime(owner.track,leg.delay),end=EventTime(owner.track,leg.delay+leg.seconds);if(!(end>begin))throw new InvalidOperationException("Compiled egg leg has no positive physical travel window.");witness.compiledLegs.Add(new CompiledEggLeg{fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY,start=begin,end=end});}
            witness.motionStart=witness.compiledLegs[0].start;witness.motionEnd=witness.compiledLegs.Last().end;witness.motionLead=owner.track.lead;witness.phaseIndex=owner.phaseIndex;witness.phasePrefix=owner.phasePrefix;witness.ownerTrackStart=owner.track.start;
        }
        public static void RunEggScan()
        {
            var result=new EggMotionReport();int code=1;
            var coverage=new EggCoverageBundle{definitionSHA256=Hash(Draft(53))};
            try {
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(53)));
                void Scan(string name,LevelData definition,CampaignReplay route,BoardCheckpoint checkpoint,bool component) {
                    var board=checkpoint==null?new BoardModel(definition,(uint)route.seed):BoardModel.FromCheckpoint(definition,checkpoint);
                    var row=new EggMotionCase{name=name,component=component,seed=route.seed,commands=route.actions.Length};result.cases.Add(row);
                    for(int action=0;action<route.actions.Length;action++) {
                        if(!CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string error))throw new InvalidOperationException(error);
                        for(int stepIndex=0;stepIndex<turn.steps.Count;stepIndex++) {
                            var step=turn.steps[stepIndex];foreach(var m in step.motion.Where(m=>!m.spawned&&m.fromY>m.toY&&step.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")))
                            {
                                var before=step.before.pieces.Single(p=>p.id==m.id);var after=step.after.pieces.Single(p=>p.id==m.id);
                                if(before.hp!=1||after.hp!=1||m.spawned)throw new InvalidOperationException("Existing-egg motion changed identity/HP or was a top birth.");
                                var witness=new EggMotionWitness{actionIndex=action,rawStepIndex=stepIndex,id=m.id,fromX=(int)m.fromX,fromY=(int)m.fromY,toX=(int)m.toX,toY=(int)m.toY,hpBefore=before.hp,hpAfter=after.hp};BindEggClock(witness,BoardPlayback.Build(turn.steps,definition));row.falls.Add(witness);
                            }
                        }
                    }
                    if(!component)coverage.cases.Add(new EggCoverageCase{name=name,component=false,route=route,eggExpectations=row.falls});
                }
                var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(ReviewRoot,"Native/CurrentReplays.json")));
                foreach(var route in routes.runs)Scan("Natural_"+route.seed,level,route,null,false);
                var components=JsonUtility.FromJson<EggScanBundle>(File.ReadAllText(Path.Combine(ReviewRoot,"Native/ComponentScenarios.json")));
                foreach(var c in components.cases)Scan(c.name,JsonUtility.FromJson<LevelData>(c.definitionJson),c.route,string.IsNullOrEmpty(c.initialCheckpointJson)?null:JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson),true);
                result.status="PASS_LEVEL53_EXISTING_EGG_MOTION_SCAN";code=0;
            } catch(Exception e) {result.status="FAIL_LEVEL53_EXISTING_EGG_MOTION_SCAN";result.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Path.Combine(ReviewRoot,"Native/EggMotionAudit.json"),JsonUtility.ToJson(result,true));if(code==0)File.WriteAllText(Path.Combine(ReviewRoot,"Native/EggCoverage.json"),JsonUtility.ToJson(coverage,true));Debug.Log(result.status);EditorApplication.Exit(code);
        }
    }
}
#endif
