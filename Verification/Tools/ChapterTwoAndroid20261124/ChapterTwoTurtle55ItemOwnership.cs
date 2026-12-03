#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoTurtle55Verification {
        [Serializable] public sealed class ItemOwnershipLeg {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] public sealed class ItemOwnershipMotion {
            public string family="power",clockConvention="whole_turn";public int actionIndex,rawStepIndex,id,power,hpBefore,hpAfter,phaseIndex;
            public float fromX,fromY,toX,toY,motionStart,motionEnd,motionLead,motionHoldAt,motionHoldFor,phasePrefix,ownerTrackStart;
            public List<ItemOwnershipLeg> compiledLegs=new List<ItemOwnershipLeg>();
        }
        [Serializable] public sealed class ItemOwnership {
            public string fixture,originMode,clockConvention="whole_turn",rollSourceId,powerSourceId;
            public int seed,actionIndex,itemId,itemKind,actorId,rollRawStepIndex,powerRawStepIndex;
            public int initialX,initialY,promotionActionIndex=-1,promotionRawStepIndex=-1,promotionCreatedIndex=-1,creationX,creationY,creationPhaseIndex=-1;
            public float creationPhasePrefix,creationTrackStart,creationLead,creationHoldAt,creationHoldFor,creationLocalTime,creationGlobal;
            public List<ItemOwnershipMotion> worldLegs=new List<ItemOwnershipMotion>();
            public int preHandoffStaticPhaseIndex=-1,contactX,contactY;
            public float preHandoffStaticPhasePrefix,preHandoffStaticStart,preHandoffStaticEnd,crossingGlobal,powerTrackStart,worldHandoffGlobal;
            public bool alreadyQueued;
        }
        [Serializable] public sealed class ItemOwnershipCase {
            public string name;public bool component;public CampaignReplay route;public List<ItemOwnership> itemOwnershipExpectations=new List<ItemOwnership>();
        }
        [Serializable] public sealed class ItemOwnershipPacket {
            public int version=1,level=55;public string definitionSHA256;public string scope="Engine-replayed exact item lineage and compiled whole-turn ownership windows. No actual SpriteRenderer/GPU/device observation is claimed by this model export.";
            public List<ItemOwnershipCase> cases=new List<ItemOwnershipCase>();
        }
        sealed class OwnershipPromotion {
            public int action,raw,createdIndex;public Piece piece;public BoardStep source;public Owner owner;public float localTime,global;
        }
        sealed class OwnershipMotionOwner {public Track track;public int phase;public float prefix;public List<FallLeg> legs;}
        static OwnershipMotionOwner OwnershipMotion(IList<BoardStep> queue,Motion rawMotion,int id,string rawKind) {
            var found=new List<OwnershipMotionOwner>();float prefix=0;
            for(int phase=0;phase<queue.Count;phase++) {
                foreach(var track in Flatten(queue[phase]))foreach(var m in track.step.motion.Where(m=>m.id==id&&!m.spawned)) {
                    var path=m.path!=null&&m.path.Count>0?m.path:new List<FallLeg>{new FallLeg{fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,delay=m.delay,seconds=m.seconds}};
                    for(int first=0;first<path.Count;first++)if(path[first].fromX==rawMotion.fromX&&path[first].fromY==rawMotion.fromY)
                        for(int last=first;last<path.Count;last++) {
                            if(last>first&&(path[last-1].toX!=path[last].fromX||path[last-1].toY!=path[last].fromY))break;
                            if(path[last].toX!=rawMotion.toX||path[last].toY!=rawMotion.toY)continue;
                            found.Add(new OwnershipMotionOwner{track=track,phase=phase,prefix=prefix,legs=path.GetRange(first,last-first+1)});break;
                        }
                }
                prefix+=queue[phase].duration;
            }
            var dated=found.Where(x=>x.track.step.kind==rawKind).ToArray();if(dated.Length==0)dated=found.Where(x=>x.track.step.kind=="gravity").ToArray();if(dated.Length==0)dated=found.ToArray();
            Check(dated.Length==1,"Each item-world raw transport needs one exact compiled motion owner: "+id+"/"+rawKind+"/"+dated.Length);
            return dated.Single();
        }
        static float OwnershipCreationLocal(BoardStep raw,int id) {
            // The existing match damage clock is authoritative; no activation-name alias is invented.
            var times=raw.removed.Where(r=>r.cause=="match").Select(r=>r.time).Distinct().ToArray();
            Check(raw.kind=="match"&&times.Length==1&&raw.created.Any(p=>p.id==id&&p.family=="power"),"Power promotion needs its actual unique removed-match creation clock.");return times.Single();
        }
        static void ExportItemOwnership(LevelData authored,IEnumerable<Case> cases) {
            var packet=new ItemOwnershipPacket{definitionSHA256=Hash(Draft(55))};
            foreach(var c in cases) {
                var definition=c.component?JsonUtility.FromJson<LevelData>(c.definitionJson):authored;
                var board=string.IsNullOrEmpty(c.initialCheckpointJson)?new BoardModel(definition,(uint)c.route.seed):BoardModel.FromCheckpoint(definition,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));
                var row=new ItemOwnershipCase{name=c.name,component=c.component,route=c.route};packet.cases.Add(row);
                var lineage=new Dictionary<int,OwnershipPromotion>();
                for(int action=0;action<c.route.actions.Length;action++) {
                    board=Restore(definition,board);Check(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].before,"Ownership replay before fingerprint differs.");
                    Check(CampaignReplayRules.Apply(board,c.route.actions[action],out var turn,out string error),error);
                    Check(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].after,"Ownership replay after fingerprint differs.");
                    var queue=BoardPlayback.Build(turn.steps,definition);
                    // All creation lineage is bound to actual raw.created indices and their unique compiled leaf.
                    var createdThisAction=new Dictionary<int,OwnershipPromotion>();
                    for(int raw=0;raw<turn.steps.Count;raw++)for(int created=0;created<turn.steps[raw].created.Count;created++) {
                        var piece=turn.steps[raw].created[created];if(piece.family!="power")continue;
                        var before=turn.steps[raw].before.pieces.SingleOrDefault(p=>p.id==piece.id);
                        if(before==null||before.family!="gem")continue;
                        Check(!createdThisAction.ContainsKey(piece.id),"A same-ID power promotion must be unique within one action.");
                        var owner=SourceOwner(queue,turn.steps[raw]);float local=OwnershipCreationLocal(turn.steps[raw],piece.id);
                        var promotion=new OwnershipPromotion{action=action,raw=raw,createdIndex=created,piece=piece.Copy(),source=turn.steps[raw],owner=owner,localTime=local,global=owner.prefix+EventTime(owner.track,local)};
                        createdThisAction.Add(piece.id,promotion);lineage[piece.id]=promotion;
                    }
                    for(int raw=0;raw<turn.steps.Count;raw++)foreach(var contact in turn.steps[raw].turtlePowerContacts??new List<TurtlePowerContact>()) {
                        if(contact.itemId<=0)continue;var roll=turn.steps[raw].turtleRoll;
                        Check(roll!=null&&roll.actorId==contact.actorId&&roll.sourceId==contact.rollSourceId,"Ownership must bind its exact raw actor/roll source.");
                        var consumed=turn.steps[raw].before.pieces.SingleOrDefault(p=>p.id==contact.itemId);
                        Check(consumed!=null&&consumed.family=="power"&&consumed.power==contact.power&&consumed.x==contact.x&&consumed.y==contact.y,"Consumed item identity/kind/contact cell differs.");
                        var initial=turn.steps.First().before.pieces.SingleOrDefault(p=>p.id==contact.itemId&&p.family=="power");
                        bool preexisting=initial!=null;lineage.TryGetValue(contact.itemId,out var promotion);
                        if(!preexisting)Check(createdThisAction.TryGetValue(contact.itemId,out promotion)&&promotion.raw<raw,"New item must bind one earlier same-action promotion.");
                        var sources=turn.steps.Select((step,index)=>new{step,index}).Where(x=>x.step.kind=="power"&&x.step.powerActivationId==contact.powerActivationId&&x.step.powerSourceSnapshot?.id==contact.itemId).ToArray();
                        Check(sources.Length==1,"Item consumption must retain one engine-owned detached power activation/snapshot.");
                        var rollOwner=SourceOwner(queue,turn.steps[raw]);var powerOwner=SourceOwner(queue,sources[0].step);
                        float crossing=rollOwner.prefix+EventTime(rollOwner.track,contact.time),powerStart=powerOwner.prefix+powerOwner.track.start;
                        float handoff=contact.alreadyQueued?Math.Min(crossing,powerStart):crossing;
                        Check(contact.alreadyQueued||Math.Abs(powerStart-crossing)<.0002f,"A newly triggered item's source must start at actual shell crossing.");
                        var item=new ItemOwnership{fixture=c.name,seed=c.route.seed,actionIndex=action,itemId=contact.itemId,itemKind=contact.power,actorId=contact.actorId,rollSourceId=contact.rollSourceId,powerSourceId=contact.powerActivationId,
                            rollRawStepIndex=raw,powerRawStepIndex=sources[0].index,originMode=preexisting?"preexisting_power":"created_this_action",initialX=initial?.x??-1,initialY=initial?.y??-1,
                            creationX=promotion?.piece.x??initial.x,creationY=promotion?.piece.y??initial.y,contactX=contact.x,contactY=contact.y,crossingGlobal=crossing,powerTrackStart=powerStart,worldHandoffGlobal=handoff,alreadyQueued=contact.alreadyQueued};
                        if(promotion!=null) {
                            item.promotionActionIndex=promotion.action;item.promotionRawStepIndex=promotion.raw;item.promotionCreatedIndex=promotion.createdIndex;
                            item.creationPhaseIndex=promotion.owner.phase;item.creationPhasePrefix=promotion.owner.prefix;item.creationTrackStart=promotion.owner.prefix+promotion.owner.track.start;
                            item.creationLead=promotion.owner.track.lead;item.creationHoldAt=promotion.owner.track.holdAt;item.creationHoldFor=promotion.owner.track.holdFor;item.creationLocalTime=promotion.localTime;item.creationGlobal=promotion.global;
                        }
                        int begin=preexisting?0:promotion.raw+1;int x=preexisting?initial.x:promotion.piece.x,y=preexisting?initial.y:promotion.piece.y;
                        for(int motionRaw=begin;motionRaw<raw;motionRaw++) {
                            var source=turn.steps[motionRaw];
                            Check(!source.removed.Any(r=>r.piece.id==contact.itemId),"Item world ownership cannot survive an earlier removal.");
                            foreach(var motion in source.motion.Where(m=>m.id==contact.itemId&&!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY))) {
                                var before=source.before.pieces.SingleOrDefault(p=>p.id==contact.itemId);var after=source.after.pieces.SingleOrDefault(p=>p.id==contact.itemId);
                                Check(before!=null&&after!=null&&before.family=="power"&&after.family=="power"&&before.power==contact.power&&after.power==contact.power&&motion.fromX==x&&motion.fromY==y,"Item transport must retain the same power ID/kind and contiguous source path.");
                                var owner=OwnershipMotion(queue,motion,contact.itemId,source.kind);
                                var witness=new ItemOwnershipMotion{actionIndex=action,rawStepIndex=motionRaw,id=contact.itemId,power=contact.power,hpBefore=before.hp,hpAfter=after.hp,fromX=motion.fromX,fromY=motion.fromY,toX=motion.toX,toY=motion.toY,
                                    phaseIndex=owner.phase,phasePrefix=owner.prefix,ownerTrackStart=owner.prefix+owner.track.start,motionLead=owner.track.lead,motionHoldAt=owner.track.holdAt,motionHoldFor=owner.track.holdFor};
                                foreach(var leg in owner.legs)witness.compiledLegs.Add(new ItemOwnershipLeg{fromX=leg.fromX,fromY=leg.fromY,toX=leg.toX,toY=leg.toY,start=owner.prefix+EventTime(owner.track,leg.delay),end=owner.prefix+EventTime(owner.track,leg.delay+leg.seconds)});
                                witness.motionStart=witness.compiledLegs.First().start;witness.motionEnd=witness.compiledLegs.Last().end;
                                Check(witness.motionEnd>witness.motionStart&&witness.motionEnd<=handoff+.0002f,"World item travel must finish before its qualified handoff.");
                                item.worldLegs.Add(witness);x=(int)motion.toX;y=(int)motion.toY;
                            }
                        }
                        Check(x==contact.x&&y==contact.y,"Actual same-ID world path does not reach the consumed contact cell.");
                        float lower=preexisting?0:item.creationGlobal;
                        if(item.worldLegs.Count>0)lower=Math.Max(lower,item.worldLegs.Max(m=>m.motionEnd)+TileFall.LandingSeconds+.02f);
                        float prefix=0,best=-1;
                        for(int phase=0;phase<queue.Count;phase++) {
                            float start=Math.Max(lower,prefix),end=Math.Min(handoff,prefix+queue[phase].duration);
                            if(end-start>best&&end>start+.0002f){best=end-start;item.preHandoffStaticPhaseIndex=phase;item.preHandoffStaticPhasePrefix=prefix;item.preHandoffStaticStart=start;item.preHandoffStaticEnd=end;}
                            prefix+=queue[phase].duration;
                        }
                        Check(best>0&&item.preHandoffStaticEnd<=handoff+.0002f,"Power ownership needs a positive dated same-action static world interval after actual transport and before handoff.");
                        row.itemOwnershipExpectations.Add(item);
                    }
                    board=Restore(definition,board);
                }
            }
            File.WriteAllText(Path.Combine(NativeOutput,"ItemOwnershipCoverage.json"),JsonUtility.ToJson(packet,true));
        }
    }
}
#endif
