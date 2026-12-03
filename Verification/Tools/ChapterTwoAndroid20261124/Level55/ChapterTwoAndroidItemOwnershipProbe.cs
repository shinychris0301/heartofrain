#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroidProbe {
        [Serializable] public sealed class ItemWorldMotion {
            public string family,clockConvention;public int actionIndex,rawStepIndex,id,power,hpBefore,hpAfter,phaseIndex;
            public float fromX,fromY,toX,toY,motionStart,motionEnd,motionLead,motionHoldAt,motionHoldFor,phasePrefix,ownerTrackStart;
            public EggCompiledLeg[] compiledLegs;
        }
        [Serializable] public sealed class ItemOwnershipExpected {
            public string fixture,originMode,clockConvention,rollSourceId,powerSourceId;public int seed,actionIndex,itemId,itemKind,actorId,rollRawStepIndex,powerRawStepIndex;
            public int initialX,initialY,promotionActionIndex,promotionRawStepIndex,promotionCreatedIndex,creationX,creationY,creationPhaseIndex;
            public float creationPhasePrefix,creationTrackStart,creationLead,creationHoldAt,creationHoldFor,creationLocalTime,creationGlobal;
            public ItemWorldMotion[] worldLegs;public int preHandoffStaticPhaseIndex,contactX,contactY;
            public float preHandoffStaticPhasePrefix,preHandoffStaticStart,preHandoffStaticEnd,crossingGlobal,powerTrackStart,worldHandoffGlobal;public bool alreadyQueued;
        }
        [Serializable] public sealed class ItemWorldMotionWitness {
            public ItemWorldMotion expected;public bool rawPassed,compiledPassed,seenMoving;public int observedFrames;public float firstElapsed=-1;
            [NonSerialized] public Motion motion;[NonSerialized] public float lead,holdAt,holdFor;
        }
        [Serializable] public sealed class ItemCreationWitness {
            public ItemOwnershipExpected expected;public string fixture,sourceKind;public int seed,actionIndex,modelTurn;public bool rawPassed,compiledPassed;
        }
        static EggExpectation ItemMotionAsDated(ItemWorldMotion m)=>new EggExpectation{family="power",id=m.id,actionIndex=m.actionIndex,rawStepIndex=m.rawStepIndex,hpBefore=m.hpBefore,hpAfter=m.hpAfter,fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,phaseIndex=m.phaseIndex,phasePrefix=m.phasePrefix,ownerTrackStart=m.ownerTrackStart,motionLead=m.motionLead,motionHoldAt=m.motionHoldAt,motionHoldFor=m.motionHoldFor,motionStart=m.motionStart,motionEnd=m.motionEnd,compiledLegs=m.compiledLegs,clockConvention=m.clockConvention};
        public static PowerItemLifecycle ValidateItemOwnershipRaw(TurnResult turn,PowerItemExpectation e,TurtleExpectation trigger,ItemOwnershipExpected o,Action<bool,string> check) {
            check(o!=null&&o.clockConvention=="whole_turn"&&o.itemId==e.itemId&&o.itemKind==e.itemKind&&o.actorId==e.actorId&&o.actionIndex==e.actionIndex&&o.rollSourceId==e.rollSourceId&&o.powerSourceId==e.triggerSourceId&&o.contactX==e.itemX&&o.contactY==e.itemY&&o.alreadyQueued==e.alreadyQueued,"Native item lineage must bind the exact action, item, actor and original source identities.");
            check(trigger!=null&&trigger.actorId==e.actorId&&trigger.sourceId==e.rollSourceId&&o.rollRawStepIndex>=0&&o.rollRawStepIndex<turn.steps.Count,"Original Turtle source is missing.");
            var roll=turn.steps[o.rollRawStepIndex].turtleRoll;check(roll!=null&&roll.actorId==o.actorId&&roll.sourceId==o.rollSourceId,"Native item must own its exact raw roll index.");
            int x,y,start;
            if(o.originMode=="preexisting_power") {
                var p=turn.steps[0].before.pieces.SingleOrDefault(p=>p.id==e.itemId);
                check(p!=null&&p.family=="power"&&p.power==e.itemKind&&p.x==o.initialX&&p.y==o.initialY,"Pre-action existing power must own its actual initial cell, not its future contact cell.");x=p.x;y=p.y;start=0;
            } else {
                check(o.originMode=="created_this_action"&&o.promotionActionIndex==e.actionIndex&&o.promotionRawStepIndex>=0&&o.promotionRawStepIndex<o.rollRawStepIndex,"New item needs one earlier same-action promotion.");
                var source=turn.steps[o.promotionRawStepIndex];check(o.promotionCreatedIndex>=0&&o.promotionCreatedIndex<source.created.Count,"Exact raw.created ordinal is missing.");
                var created=source.created[o.promotionCreatedIndex];var gem=source.before.pieces.SingleOrDefault(p=>p.id==e.itemId);
                check(gem!=null&&gem.family=="gem"&&created.id==e.itemId&&created.family=="power"&&created.power==e.itemKind&&created.x==o.creationX&&created.y==o.creationY&&turn.steps.Count(s=>s.created.Any(p=>p.id==e.itemId&&p.family=="power"))==1,"New item must bind the exact unique same-ID gem promotion and original creation cell.");x=created.x;y=created.y;start=o.promotionRawStepIndex+1;
            }
            var motions=new List<ItemWorldMotion>();
            for(int raw=start;raw<o.rollRawStepIndex;raw++) {
                var step=turn.steps[raw];check(!step.removed.Any(r=>r.piece.id==e.itemId),"World item was removed before its declared ownership handoff.");
                foreach(var motion in step.motion.Where(m=>m.id==e.itemId&&!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY))) {
                    var before=step.before.pieces.SingleOrDefault(p=>p.id==e.itemId);var after=step.after.pieces.SingleOrDefault(p=>p.id==e.itemId);
                    check(before!=null&&after!=null&&before.family=="power"&&after.family=="power"&&before.power==e.itemKind&&after.power==e.itemKind&&motion.fromX==x&&motion.fromY==y,"Item transport must retain its exact contiguous power identity/kind.");
                    var expected=(o.worldLegs??Array.Empty<ItemWorldMotion>()).Where(m=>m.rawStepIndex==raw&&m.id==e.itemId&&m.fromX==motion.fromX&&m.fromY==motion.fromY&&m.toX==motion.toX&&m.toY==motion.toY).ToArray();
                    check(expected.Length==1&&expected[0].family=="power"&&expected[0].power==e.itemKind&&expected[0].hpBefore==before.hp&&expected[0].hpAfter==after.hp,"Native item transport raw-step/path/kind differs.");motions.Add(expected[0]);x=(int)motion.toX;y=(int)motion.toY;
                }
            }
            check(motions.Count==(o.worldLegs??Array.Empty<ItemWorldMotion>()).Length&&x==e.itemX&&y==e.itemY,"Every declared world transport leg must reach the exact consumed cell.");
            return new PowerItemLifecycle{origin=o.originMode,ownership=o,sourceId=o.rollSourceId,sourceKind=trigger.sourceKind,promotionRawStepIndex=o.promotionRawStepIndex,creationPhaseIndex=o.creationPhaseIndex,creationPhasePrefix=o.creationPhasePrefix,creationSourceTrackStart=o.creationTrackStart,creationTriggerLocalTime=o.creationLocalTime,creationTriggerGlobal=o.creationGlobal,worldStart=o.preHandoffStaticStart,worldEnd=o.preHandoffStaticEnd,rawPassed=true};
        }
        public static void ValidateItemCreationCompiled(IList<BoardStep> queue,ItemOwnershipExpected o,string sourceKind,Action<bool,string> check) {
            int owners=0;float prefix=0;
            for(int phase=0;phase<queue.Count;phase++) {
                foreach(var t in QualifiedTracks(queue[phase]).Where(t=>t.step.kind==sourceKind&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0))) {
                    if(o.promotionCreatedIndex<0||o.promotionCreatedIndex>=t.step.created.Count)continue;var p=t.step.created[o.promotionCreatedIndex];
                    if(p.id!=o.itemId||p.family!="power"||p.power!=o.itemKind||p.x!=o.creationX||p.y!=o.creationY)continue;
                    var times=t.step.removed.Where(r=>r.cause=="match").Select(r=>r.time).Distinct().ToArray();
                    check(times.Length==1&&Math.Abs(times[0]-o.creationLocalTime)<.0002f&&phase==o.creationPhaseIndex&&Math.Abs(prefix-o.creationPhasePrefix)<.0002f&&Math.Abs(prefix+t.start-o.creationTrackStart)<.0002f&&Math.Abs(t.lead-o.creationLead)<.0002f&&Math.Abs(t.holdAt-o.creationHoldAt)<.0002f&&Math.Abs(t.holdFor-o.creationHoldFor)<.0002f&&Math.Abs(prefix+t.start+BoardPlayback.ClockTime(times[0],t.lead,t.holdAt,t.holdFor)-o.creationGlobal)<.0002f,"Actual compiled promotion owner/ordinal/phase/contact clock differs from native.");owners++;
                }
                prefix+=queue[phase].duration;
            }
            check(owners==1,"Item creation must have one exact compiled owner separate from the later Turtle trigger.");
        }
        public static void ValidateItemOwnershipCompiled(IList<BoardStep> queue,PowerItemExpectation e,PowerItemLifecycle life,Action<bool,string> check) {
            var o=life.ownership;check(life.rawPassed&&o!=null,"Raw item lineage is missing.");var clock=ValidatePowerItemCompiled(queue,e,check);
            float handoff=e.alreadyQueued?Math.Min(clock[1],clock[2]):clock[1];
            check(Math.Abs(clock[1]-o.crossingGlobal)<.0002f&&Math.Abs(clock[2]-o.powerTrackStart)<.0002f&&Math.Abs(handoff-o.worldHandoffGlobal)<.0002f,"World ownership handoff must retain actual crossing and earlier queued startup.");
            check(o.preHandoffStaticPhaseIndex>=0&&o.preHandoffStaticPhaseIndex<queue.Count,"Static owner phase index is outside its actual prepared queue.");float prefix=0;for(int i=0;i<o.preHandoffStaticPhaseIndex;i++)prefix+=queue[i].duration;
            check(o.preHandoffStaticPhaseIndex>=0&&o.preHandoffStaticPhaseIndex<queue.Count&&Math.Abs(prefix-o.preHandoffStaticPhasePrefix)<.0002f&&o.preHandoffStaticStart>=prefix-.0002f&&o.preHandoffStaticEnd<=prefix+queue[o.preHandoffStaticPhaseIndex].duration+.0002f&&o.preHandoffStaticEnd>o.preHandoffStaticStart&&o.preHandoffStaticEnd<=handoff+.0002f,"Static world proof must own its native earlier phase and positive pre-handoff window.");
            foreach(var motion in o.worldLegs??Array.Empty<ItemWorldMotion>()) {
                var owner=ResolveEggOwner(queue,ItemMotionAsDated(motion),check);
                check(Math.Abs(owner.track.holdAt-motion.motionHoldAt)<.0002f&&Math.Abs(owner.track.holdFor-motion.motionHoldFor)<.0002f&&motion.motionEnd<=handoff+.0002f,"Power world transport hold/handoff clocks differ.");
            }
            if(o.originMode=="created_this_action")ValidateItemCreationCompiled(queue,o,"match",check);
            life.compiledPassed=true;
        }
        public static BoardStep ValidateItemCreationRaw(TurnResult turn,ItemOwnershipExpected o,Action<bool,string> check) {
            check(o.promotionRawStepIndex>=0&&o.promotionRawStepIndex<turn.steps.Count,"Promotion must own its exact earlier/current action raw source.");
            var raw=turn.steps[o.promotionRawStepIndex];check(o.promotionCreatedIndex>=0&&o.promotionCreatedIndex<raw.created.Count,"Native promotion ordinal is missing.");var p=raw.created[o.promotionCreatedIndex];
            check(p.id==o.itemId&&p.family=="power"&&p.power==o.itemKind&&p.x==o.creationX&&p.y==o.creationY&&raw.before.pieces.Any(b=>b.id==o.itemId&&b.family=="gem")&&turn.steps.Sum(s=>s.created.Count(c=>c.id==o.itemId&&c.family=="power"))==1,"Actual prior/current action promotion must uniquely retain the original gem ID, kind and creation cell.");
            return raw;
        }
        void RecordItemCreationFacts(TurnResult turn) {
            if(!testingFixture||!automating)return;
            foreach(var o in turtleFixtures.cases.Single(c=>c.name==fixtureName).itemOwnershipExpectations.Where(o=>o.promotionActionIndex==requestedActionIndex)) {
                var raw=ValidateItemCreationRaw(turn,o,Need);
                result.itemCreationWitnesses.Add(new ItemCreationWitness{expected=o,fixture=fixtureName,seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex,modelTurn=game.Model.Turn,sourceKind=raw.kind,rawPassed=true});
            }
        }
        void ItemOwnershipStepStarted() {
            if(!testingFixture||!automating||game.VerificationStartupPending)return;var queue=Read<List<BoardStep>>("queue");
            foreach(var c in result.itemCreationWitnesses.Where(c=>c.fixture==fixtureName&&c.seed==game.CurrentSeed&&c.actionIndex==requestedActionIndex&&c.modelTurn==game.Model.Turn&&!c.compiledPassed)){ValidateItemCreationCompiled(queue,c.expected,c.sourceKind,Need);c.compiledPassed=true;}
            foreach(var a in activePowerItems.Where(a=>a.prepared&&a.expected.actionIndex==requestedActionIndex&&a.acceptedTurn==game.Model.Turn&&a.lifecycle!=null&&a.lifecycle.rawPassed)) {
                foreach(var w in a.worldMotion.Where(w=>!w.compiledPassed)){var owner=ResolveEggOwner(queue,ItemMotionAsDated(w.expected),Need);w.motion=owner.motion;w.lead=owner.track.lead;w.holdAt=owner.track.holdAt;w.holdFor=owner.track.holdFor;w.compiledPassed=true;}
            }
        }
        IEnumerator PreparePowerOwnershipBeforeAction(int action) {
            if(!testingFixture)yield break;
            foreach(var a in activePowerItems.Where(a=>a.expected.actionIndex==action)){a.prepared=true;a.preActionTurn=game.Model.Turn;}
            float until=Time.realtimeSinceStartup+5;
            while(activePowerItems.Any(a=>a.prepared&&a.expected.actionIndex==action&&a.ownership.originMode=="preexisting_power"&&!a.seenInitialWorldBody)&&Time.realtimeSinceStartup<until)yield return null;
            Need(activePowerItems.Where(a=>a.prepared&&a.expected.actionIndex==action&&a.ownership.originMode=="preexisting_power").All(a=>a.seenInitialWorldBody),"Exact pre-action existing-power SpriteRenderer was not observed before normal input.");
        }
        bool OwnershipPhaseTime(int phaseIndex,float prefix,out float elapsed) {
            elapsed=-1;if(game.VerificationStartupPending)return false;var queue=Read<List<BoardStep>>("queue");
            if(phaseIndex<0||phaseIndex>=queue.Count||Read<int>("queueIndex")-1!=phaseIndex||!ReferenceEquals(Read<BoardStep>("current"),queue[phaseIndex]))return false;
            elapsed=prefix+game.VerificationPlaybackAge;return true;
        }
        void ObserveItemWorldMotion(PowerItemAudit audit,DrawSprite body,SpriteRenderer world) {
            if(!world||body==null||body.atlas!=BoardPresentation.PowerAtlas(audit.expected.itemKind)||audit.lifecycle==null||!audit.lifecycle.compiledPassed)return;
            foreach(var w in audit.worldMotion.Where(w=>w.compiledPassed&&!w.seenMoving)) {
                var e=w.expected;if(!OwnershipPhaseTime(e.phaseIndex,e.phasePrefix,out float elapsed)||elapsed<=e.motionStart||elapsed>=e.motionEnd)continue;
                float age=BoardPlayback.ClockAge(elapsed-e.ownerTrackStart,w.lead,w.holdAt,w.holdFor);
                if(!TileFall.Moving(w.motion,age))continue;TileFall.Position(w.motion,age,out float x,out float y);
                var cell=BodyCellPosition(world.transform.localPosition);
                Need(Math.Abs(body.x-x)<.035f&&Math.Abs(body.y-y)<.035f&&Vector2.Distance(cell,new Vector2(x,y))<.035f,"Actual power world body does not follow its exact native dated path.");
                w.observedFrames++;w.seenMoving=true;w.firstElapsed=elapsed;result.powerWorldMotionValidated++;
            }
        }
    }
}
#endif
