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
    public static partial class ChapterTwoTurtle54Verification
    {
        [Serializable] sealed class TurtleMotionMotionWitness { public string family="millcart";public int actionIndex,rawStepIndex,id,fromX,fromY,toX,toY,hpBefore,hpAfter;public string clockConvention="whole_turn";public int phaseIndex;public float phasePrefix,ownerTrackStart,motionStart,motionEnd,motionLead;public List<CompiledTurtleMotionLeg> compiledLegs=new List<CompiledTurtleMotionLeg>(); }
        [Serializable] sealed class CompiledTurtleMotionLeg {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] sealed class TurtleMotionMotionCase { public string name;public bool component;public int seed,commands;public List<TurtleMotionMotionWitness> falls=new List<TurtleMotionMotionWitness>(); }
        [Serializable] sealed class TurtleMotionMotionReport { public string status="RUNNING",error="",scope="Read-only actual native model replay scan. Zero means the qualified route has no existing-Turtle gravity motion, not that Turtle gravity is disabled. No runtime/data edits or Android claim.";public List<TurtleMotionMotionCase> cases=new List<TurtleMotionMotionCase>(); }
        [Serializable] sealed class TurtleMotionScanComponent { public string name,definitionJson,initialCheckpointJson;public int seed;public CampaignReplay route; }
        [Serializable] sealed class TurtleMotionScanBundle { public TurtleMotionScanComponent[] cases; }
        [Serializable] sealed class TurtleMotionCoverageCase { public string name;public bool component;public CampaignReplay route;public List<TurtleMotionMotionWitness> motionExpectations; }
        [Serializable] sealed class TurtleMotionCoverageBundle { public int version=1,level=54;public string definitionSHA256;public List<TurtleMotionCoverageCase> cases=new List<TurtleMotionCoverageCase>(); }
        sealed class TurtleMotionClockOwner {public Track track;public List<FallLeg> legs;public int phaseIndex;public float phasePrefix;}
        static void BindTurtleMotionClock(TurtleMotionMotionWitness witness,List<BoardStep> queue)
        {
            var candidates=new List<TurtleMotionClockOwner>();float prefix=0;int phaseIndex=0;
            foreach(var phase in queue){foreach(var t in Flatten(phase))foreach(var motion in t.step.motion.Where(m=>m.id==witness.id&&!m.spawned)){
                var legs=motion.path??new List<FallLeg>{new FallLeg{fromX=motion.fromX,fromY=motion.fromY,toX=motion.toX,toY=motion.toY,delay=motion.delay,seconds=motion.seconds}};
                for(int first=0;first<legs.Count;first++)if(legs[first].fromX==witness.fromX&&legs[first].fromY==witness.fromY){
                    for(int last=first;last<legs.Count;last++){
                        if(last>first&&(legs[last-1].toX!=legs[last].fromX||legs[last-1].toY!=legs[last].fromY))break;
                        if(legs[last].toX!=witness.toX||legs[last].toY!=witness.toY)continue;
                        candidates.Add(new TurtleMotionClockOwner{phaseIndex=phaseIndex,phasePrefix=prefix,track=new Track{step=t.step,start=prefix+t.start,lead=t.lead,holdAt=t.holdAt,holdFor=t.holdFor},legs=legs.GetRange(first,last-first+1)});break;
                    }
                }
            }prefix+=phase.duration;phaseIndex++;}
            var dated=candidates.Where(c=>c.track.step.kind=="gravity").ToArray();if(dated.Length==0)dated=candidates.ToArray();if(dated.Length!=1)throw new InvalidOperationException("Existing Turtle leg needs one actual compiled motion owner: "+witness.id+" step"+witness.rawStepIndex+" owners"+dated.Length);
            var owner=dated[0];foreach(var leg in owner.legs){float begin=EventTime(owner.track,leg.delay),end=EventTime(owner.track,leg.delay+leg.seconds);if(!(end>begin))throw new InvalidOperationException("Compiled Turtle leg has no positive physical travel window.");witness.compiledLegs.Add(new CompiledTurtleMotionLeg{fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY,start=begin,end=end});}
            witness.motionStart=witness.compiledLegs[0].start;witness.motionEnd=witness.compiledLegs.Last().end;witness.motionLead=owner.track.lead;witness.phaseIndex=owner.phaseIndex;witness.phasePrefix=owner.phasePrefix;witness.ownerTrackStart=owner.track.start;
        }
        public static void RunTurtleMotionScan()
        {
            var result=new TurtleMotionMotionReport();int code=1;
            var coverage=new TurtleMotionCoverageBundle{definitionSHA256=Hash(Draft(54))};
            try {
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(54)));
                void Scan(string name,LevelData definition,CampaignReplay route,BoardCheckpoint checkpoint,bool component) {
                    var board=checkpoint==null?new BoardModel(definition,(uint)route.seed):BoardModel.FromCheckpoint(definition,checkpoint);
                    var row=new TurtleMotionMotionCase{name=name,component=component,seed=route.seed,commands=route.actions.Length};result.cases.Add(row);
                    for(int action=0;action<route.actions.Length;action++) {
                        if(!CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string error))throw new InvalidOperationException(error);
                        for(int stepIndex=0;stepIndex<turn.steps.Count;stepIndex++) {
                            var step=turn.steps[stepIndex];foreach(var m in step.motion.Where(m=>!m.spawned&&m.fromY>m.toY&&step.before.pieces.Any(p=>p.id==m.id&&p.family=="millcart")))
                            {
                                var before=step.before.pieces.Single(p=>p.id==m.id);var after=step.after.pieces.Single(p=>p.id==m.id);
                                if(before.hp!=1||after.hp!=1||m.spawned)throw new InvalidOperationException("Existing-Turtle motion changed identity/HP or was a top birth.");
                                var witness=new TurtleMotionMotionWitness{actionIndex=action,rawStepIndex=stepIndex,id=m.id,fromX=(int)m.fromX,fromY=(int)m.fromY,toX=(int)m.toX,toY=(int)m.toY,hpBefore=before.hp,hpAfter=after.hp};BindTurtleMotionClock(witness,BoardPlayback.Build(turn.steps,definition));row.falls.Add(witness);
                            }
                        }
                    }
                    coverage.cases.Add(new TurtleMotionCoverageCase{name=name,component=component,route=route,motionExpectations=row.falls});
                }
                var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(ReviewRoot,"Native/CurrentReplays.json")));
                foreach(var route in routes.runs)Scan("Natural_"+route.seed,level,route,null,false);
                var components=JsonUtility.FromJson<TurtleMotionScanBundle>(File.ReadAllText(Path.Combine(ReviewRoot,"Native/ComponentScenarios.json")));
                foreach(var c in components.cases)Scan(c.name,JsonUtility.FromJson<LevelData>(c.definitionJson),c.route,string.IsNullOrEmpty(c.initialCheckpointJson)?null:JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson),true);
                result.status="PASS_LEVEL54_EXISTING_TURTLE_MOTION_SCAN";code=0;
            } catch(Exception e) {result.status="FAIL_LEVEL54_EXISTING_TURTLE_MOTION_SCAN";result.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Path.Combine(ReviewRoot,"Native/MotionAudit.json"),JsonUtility.ToJson(result,true));if(code==0)File.WriteAllText(Path.Combine(ReviewRoot,"Native/MotionCoverage.json"),JsonUtility.ToJson(coverage,true));Debug.Log(result.status);EditorApplication.Exit(code);
        }
    }
}
#endif
