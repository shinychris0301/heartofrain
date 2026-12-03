#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] public sealed class MotionLeg55 {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] public sealed class MotionWitness55 {
            public string family,clockConvention="whole_turn";public int actionIndex,rawStepIndex,id,fromX,fromY,toX,toY,hpBefore,hpAfter,phaseIndex;
            public float phasePrefix,ownerTrackStart,motionStart,motionEnd,motionLead,motionHoldAt,motionHoldFor;
            public List<MotionLeg55> compiledLegs=new List<MotionLeg55>();
        }
        [Serializable] sealed class MotionCase55 {public string name;public bool component;public CampaignReplay route;public List<MotionWitness55> motionExpectations=new List<MotionWitness55>();}
        [Serializable] sealed class EggCase55 {public string name;public bool component;public CampaignReplay route;public List<MotionWitness55> eggExpectations=new List<MotionWitness55>();}
        [Serializable] sealed class MotionBundle55 {public int version=1,level=55;public string definitionSHA256;public List<MotionCase55> cases=new List<MotionCase55>();}
        [Serializable] sealed class EggBundle55 {public int version=1,level=55;public string definitionSHA256;public List<EggCase55> cases=new List<EggCase55>();}
        [Serializable] sealed class MotionAudit55 {public string status="RUNNING",scope="Actual native replay/compiled-owner qualification of existing same-ID Turtle and egg gravity legs; no per-route positive assumption and no actual-renderer or Android claim. Power-item transport is separately bound by ItemOwnershipCoverage.";public int checks,turtleLegs,eggLegs,cases;}
        sealed class MotionOwner55 {public Track track;public int phase;public float prefix;public List<FallLeg> legs;}
        static void BindMotion55(MotionWitness55 witness,List<BoardStep> queue){
            var found=new List<MotionOwner55>();float prefix=0;
            for(int pi=0;pi<queue.Count;pi++){
                foreach(var track in Flatten(queue[pi]))foreach(var motion in track.step.motion.Where(m=>m.id==witness.id&&!m.spawned)){
                    var legs=motion.path??new List<FallLeg>{new FallLeg{fromX=motion.fromX,fromY=motion.fromY,toX=motion.toX,toY=motion.toY,delay=motion.delay,seconds=motion.seconds}};
                    for(int first=0;first<legs.Count;first++)if(legs[first].fromX==witness.fromX&&legs[first].fromY==witness.fromY)
                        for(int last=first;last<legs.Count;last++){
                            if(last>first&&(legs[last-1].toX!=legs[last].fromX||legs[last-1].toY!=legs[last].fromY))break;
                            if(legs[last].toX!=witness.toX||legs[last].toY!=witness.toY)continue;
                            found.Add(new MotionOwner55{track=track,phase=pi,prefix=prefix,legs=legs.GetRange(first,last-first+1)});break;
                        }
                }
                prefix+=queue[pi].duration;
            }
            var dated=found.Where(x=>x.track.step.kind=="gravity").ToArray();if(dated.Length==0)dated=found.ToArray();
            Check(dated.Length==1,"Each existing-body raw leg needs one exact compiled motion owner: "+witness.family+"/"+witness.id+"/"+witness.rawStepIndex);var owner=dated.Single();
            foreach(var leg in owner.legs){float begin=owner.prefix+EventTime(owner.track,leg.delay),end=owner.prefix+EventTime(owner.track,leg.delay+leg.seconds);
                Check(end>begin,"Existing-body compiled leg needs a positive physical travel window.");witness.compiledLegs.Add(new MotionLeg55{fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY,start=begin,end=end});
            }
            witness.phaseIndex=owner.phase;witness.phasePrefix=owner.prefix;witness.ownerTrackStart=owner.prefix+owner.track.start;witness.motionLead=owner.track.lead;witness.motionHoldAt=owner.track.holdAt;witness.motionHoldFor=owner.track.holdFor;witness.motionStart=witness.compiledLegs.First().start;witness.motionEnd=witness.compiledLegs.Last().end;
        }
        static void ExportMotionCoverage(LevelData authored,IEnumerable<Case> cases){
            var motions=new MotionBundle55{definitionSHA256=Hash(Draft(55))};var eggs=new EggBundle55{definitionSHA256=motions.definitionSHA256};var audit=new MotionAudit55();int beforeChecks=modelReport.checks;
            foreach(var c in cases){
                var level=c.component?JsonUtility.FromJson<LevelData>(c.definitionJson):authored;var board=string.IsNullOrEmpty(c.initialCheckpointJson)?new BoardModel(level,(uint)c.seed):BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));
                var mrow=new MotionCase55{name=c.name,component=c.component,route=c.route};var erow=new EggCase55{name=c.name,component=c.component,route=c.route};motions.cases.Add(mrow);eggs.cases.Add(erow);audit.cases++;
                for(int action=0;action<c.route.actions.Length;action++){
                    board=Restore(level,board);Check(CampaignReplayRules.Apply(board,c.route.actions[action],out var turn,out string error),error);var queue=BoardPlayback.Build(turn.steps,level);
                    for(int rawIndex=0;rawIndex<turn.steps.Count;rawIndex++){
                        var raw=turn.steps[rawIndex];if(raw.kind!="gravity")continue;
                        foreach(var motion in raw.motion.Where(m=>!m.spawned&&m.fromY>m.toY)){
                            var piece=raw.before.pieces.SingleOrDefault(p=>p.id==motion.id);if(piece==null||piece.family!="millcart"&&piece.family!="egg")continue;var after=raw.after.pieces.SingleOrDefault(p=>p.id==piece.id);
                            Check(after!=null&&after.family==piece.family&&piece.hp==1&&after.hp==1,"Existing fall must retain the same family/identity/HP and cannot be a top birth.");
                            var witness=new MotionWitness55{family=piece.family,actionIndex=action,rawStepIndex=rawIndex,id=piece.id,fromX=(int)motion.fromX,fromY=(int)motion.fromY,toX=(int)motion.toX,toY=(int)motion.toY,hpBefore=piece.hp,hpAfter=after.hp};BindMotion55(witness,queue);
                            if(piece.family=="millcart"){mrow.motionExpectations.Add(witness);audit.turtleLegs++;}else{erow.eggExpectations.Add(witness);audit.eggLegs++;}
                        }
                    }
                }
            }
            Check(motions.cases.Count==eggs.cases.Count,"Every case must declare its own positive or zero fall obligations.");audit.checks=modelReport.checks-beforeChecks;audit.status="PASS_LEVEL55_DATED_EXISTING_TURTLE_AND_EGG_MOTION";
            File.WriteAllText(Path.Combine(NativeOutput,"MotionCoverage.json"),JsonUtility.ToJson(motions,true));File.WriteAllText(Path.Combine(NativeOutput,"EggCoverage.json"),JsonUtility.ToJson(eggs,true));File.WriteAllText(Path.Combine(NativeOutput,"MotionAudit.json"),JsonUtility.ToJson(audit,true));
        }
    }
}
#endif
