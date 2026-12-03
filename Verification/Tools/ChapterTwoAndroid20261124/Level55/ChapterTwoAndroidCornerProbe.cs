#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroidProbe {
        [Serializable] public sealed class CornerFlow {
            public int id,color,power,rawStepIndex,rawSpawnStepIndex;
            public string family;
            public bool spawned;
            public float ownerTrackStart,motionStart,motionEnd;
            public EggCompiledLeg[] compiledLegs;
        }
        [Serializable] public sealed class CornerClearance {
            public string fixture,clockConvention,before,after;
            public bool component;
            public int seed,actionIndex,phaseIndex,actorId,siblingActorId,primaryIncomingId,rawStepIndex,fromX,fromY,toX,toY,upperX,upperY;
            public float phasePrefix,phaseDuration,localStart,localEnd,globalStart,globalEnd,ownerTrackStart,motionLead,minimumClearance;
            public EggCompiledLeg[] compiledLegs;
            public CornerFlow[] incomingBodies;
        }
        [Serializable] public sealed class CornerBodySample {
            public int frame,actorA,actorB,siblingActorId;
            public float age,elapsed,xA,yA,xB,yB,xSibling,ySibling,axisClearance;
        }
        [Serializable] public sealed class CornerWitness {
            public CornerClearance expected;
            public string runFixture;
            public int modelTurn,frames,pairSamples,coVisibleFrames,faults;
            public bool rawPassed,compiledPassed,posePassed;
            public float minimumAxisClearance=99;
            public List<int> incomingIdsSeen=new List<int>();
            public List<CornerBodySample> coVisibleSamples=new List<CornerBodySample>();
            public CornerBodySample minimumPair,failedPair;
            [NonSerialized] public BoardStep phase;
            [NonSerialized] public HeartOfTheRain.M46.Motion actorMotion;
            [NonSerialized] public float lead,holdAt,holdFor;
            [NonSerialized] internal Dictionary<int,CornerMotionOwner> incomingOwners;
        }
        public sealed class CornerMotionOwner {public HeartOfTheRain.M46.Motion motion;public float lead,holdAt,holdFor;}
        static bool SameCornerLegs(EggCompiledLeg[] expected,List<EggCompiledLeg> actual) {
            return expected!=null&&expected.Length==actual.Count&&expected.Zip(actual,(e,a)=>
                e.fromX==a.fromX&&e.fromY==a.fromY&&e.toX==a.toX&&e.toY==a.toY&&Math.Abs(e.start-a.start)<.0002f&&Math.Abs(e.end-a.end)<.0002f).All(v=>v);
        }
        public static void ValidateCornerRaw(TurnResult turn,CornerClearance e,Action<bool,string> check) {
            check(e.clockConvention=="whole_turn"&&Math.Abs(e.minimumClearance-.60f)<.00001f&&e.actorId!=e.siblingActorId&&e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Corner contract needs distinct actor identities and exact raw/whole-turn geometry.");
            var step=turn.steps[e.rawStepIndex];
            var actor=step.before.pieces.SingleOrDefault(p=>p.id==e.actorId&&p.family=="millcart");
            var sibling=step.before.pieces.SingleOrDefault(p=>p.id==e.siblingActorId&&p.family=="millcart");
            var motions=step.motion.Where(m=>m.id==e.actorId&&!m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY).ToArray();
            check(actor!=null&&sibling!=null&&actor.x==e.fromX&&actor.y==e.fromY&&sibling.x==e.fromX&&sibling.y==e.toY&&motions.Length==1&&(motions[0].path==null||motions[0].path.Count==0),"Corner must preserve its original same-ID model diagonal and neighboring actor.");
            check(Math.Abs(e.fromX-e.toX)==1&&e.fromY==e.toY+1&&e.upperX==e.toX&&e.upperY==e.fromY&&e.incomingBodies!=null&&e.incomingBodies.Select(f=>f.id).Distinct().Count()==e.incomingBodies.Length&&
                (e.primaryIncomingId==0?e.component:e.incomingBodies.Count(f=>f.id==e.primaryIncomingId)==1),"Corner incoming flow identities/elbow differ.");
            check(e.component||e.actorId==76&&e.siblingActorId==69&&e.primaryIncomingId==230,"The natural corner must retain all three independently qualified body IDs.");
            foreach(var flow in e.incomingBodies) {
                check(flow.id!=e.actorId&&flow.id!=e.siblingActorId&&flow.rawStepIndex>=0&&flow.rawStepIndex<turn.steps.Count,"Corner flow needs its own exact raw owner.");
                var raw=turn.steps[flow.rawStepIndex];
                check(raw.motion.Any(m=>m.id==flow.id),"Corner flow is missing from its declared raw motion step.");
                var snapshots=turn.steps.SelectMany(s=>s.before.pieces.Concat(s.after.pieces).Concat(s.removed.Select(r=>r.piece))).Where(p=>p.id==flow.id).ToArray();
                check(snapshots.Length>0&&snapshots.All(p=>p.family==flow.family&&p.color==flow.color&&p.power==flow.power),"Corner flow must retain the exact original family/color/power identity.");
                if(flow.rawSpawnStepIndex>=0)check(flow.rawSpawnStepIndex<turn.steps.Count&&turn.steps[flow.rawSpawnStepIndex].motion.Count(m=>m.id==flow.id&&m.spawned)==1&&!turn.steps[flow.rawSpawnStepIndex].before.pieces.Any(p=>p.id==flow.id),"Corner top-born flow needs its exact original birth step/new identity.");
                else check(!turn.steps.Any(s=>s.motion.Any(m=>m.id==flow.id&&m.spawned)),"An existing corner flow cannot silently become a fresh birth.");
            }
        }
        static EggOwner CornerOwner(IList<BoardStep> queue,CornerClearance e,int id,bool spawned,EggCompiledLeg[] legs,float start,Action<bool,string> check) {
            check(e.phaseIndex>=0&&e.phaseIndex<queue.Count&&legs!=null&&legs.Length>0,"Corner compiled owner/legs missing.");
            float prefix=queue.Take(e.phaseIndex).Sum(s=>s.duration);
            var found=new List<EggOwner>();
            foreach(var track in QualifiedTracks(queue[e.phaseIndex]))foreach(var motion in track.step.motion.Where(m=>m.id==id&&m.spawned==spawned))
                if(SameCornerLegs(legs,MotionLegClocks(motion,track,prefix)))found.Add(new EggOwner{motion=motion,track=track,phaseIndex=e.phaseIndex,phasePrefix=prefix});
            var dated=found.Where(o=>o.track.step.kind=="gravity").ToList();if(dated.Count>0)found=dated;
            check(found.Count==1,"Corner body needs one exact prepared gravity owner: "+id);
            var owner=found.Single();
            check(Math.Abs(prefix-e.phasePrefix)<.0002f&&Math.Abs(queue[e.phaseIndex].duration-e.phaseDuration)<.0002f&&Math.Abs(prefix+owner.track.start-start)<.0002f,"Corner actual phase/prefix/body source differs from native.");
            return owner;
        }
        static EggOwner ResolveCornerCompiled(IList<BoardStep> queue,CornerClearance e,Action<bool,string> check) {
            check(e.localEnd>e.localStart&&e.localStart>=0&&e.localEnd<=e.phaseDuration&&Math.Abs(e.globalStart-e.phasePrefix-e.localStart)<.0002f&&Math.Abs(e.globalEnd-e.phasePrefix-e.localEnd)<.0002f,"Corner bounded observation interval differs from its exact source phase.");
            var actor=CornerOwner(queue,e,e.actorId,false,e.compiledLegs,e.ownerTrackStart,check);
            check(Math.Abs(actor.track.lead-e.motionLead)<.0002f&&actor.motion.fromX==e.fromX&&actor.motion.fromY==e.fromY&&actor.motion.toX==e.toX&&actor.motion.toY==e.toY&&e.compiledLegs.Length==2&&
                e.compiledLegs[0].fromX==e.fromX&&e.compiledLegs[0].fromY==e.fromY&&e.compiledLegs[0].toX==e.upperX&&e.compiledLegs[0].toY==e.upperY&&
                e.compiledLegs[1].fromX==e.upperX&&e.compiledLegs[1].fromY==e.upperY&&e.compiledLegs[1].toX==e.toX&&e.compiledLegs[1].toY==e.toY,"Compiled corner must use the exact two ordinary reserved legs.");
            foreach(var flow in e.incomingBodies) {
                CornerOwner(queue,e,flow.id,flow.spawned,flow.compiledLegs,flow.ownerTrackStart,check);
                check(Math.Abs(flow.compiledLegs.Min(l=>l.start)-flow.motionStart)<.0002f&&Math.Abs(flow.compiledLegs.Max(l=>l.end)-flow.motionEnd)<.0002f,"Corner incoming flow dated interval differs.");
            }
            return actor;
        }
        public static void ValidateCornerCompiled(IList<BoardStep> queue,CornerClearance e,Action<bool,string> check)=>ResolveCornerCompiled(queue,e,check);
        public static int ValidateCornerNegativeCases(TurnResult turn,IList<BoardStep> queue,CornerClearance e,Action<bool,string> check) {
            check(!e.component,"Corner negative controls use the exact natural fault witness.");int rejected=0;
            void Reject(Action attempt,string detail) {bool caught=false;try{attempt();}catch(InvalidOperationException){caught=true;}check(caught,detail);rejected++;}
            void Strict(bool good,string detail){if(!good)throw new InvalidOperationException(detail);}
            var clock=JsonUtility.FromJson<CornerClearance>(JsonUtility.ToJson(e));clock.ownerTrackStart+=.1f;
            Reject(()=>ValidateCornerCompiled(queue,clock,Strict),"A wrong corner source clock passed preflight.");
            var identity=JsonUtility.FromJson<CornerClearance>(JsonUtility.ToJson(e));identity.primaryIncomingId++;
            Reject(()=>ValidateCornerRaw(turn,identity,Strict),"A different incoming body passed the natural corner identity gate.");
            var owner=ResolveCornerCompiled(queue,e,check);var saved=owner.motion.path;
            try {
                owner.motion.path=null;
                Reject(()=>ValidateCornerCompiled(queue,e,Strict),"The old single diagonal passed the required two-leg corner gate.");
            } finally {owner.motion.path=saved;}
            return rejected;
        }
        void CornerAccepted(TurnResult turn) {
            if(!automating)return;
            string name=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
            foreach(var e in turtleFixtures.cornerClearances.Where(e=>e.fixture==name&&e.seed==(int)game.CurrentSeed&&e.actionIndex==requestedActionIndex)) {
                var route=testingFixture?turtleFixtures.cases.Single(c=>c.name==fixtureName).route:JsonUtility.FromJson<CampaignReplaySet>(checkedRetryReplays.text).runs.Single(r=>r.level==55&&r.seed==(int)game.CurrentSeed);
                Need(!e.component||testingFixture,"Corner component scope differs.");
                Need(e.before==route.actions[requestedActionIndex].before&&e.after==route.actions[requestedActionIndex].after&&CampaignReplayRules.Fingerprint(game.Model)==e.after,"Corner must belong to its exact qualified before/after action.");
                ValidateCornerRaw(turn,e,Need);
                result.cornerWitnesses.Add(new CornerWitness{expected=e,runFixture=fixtureName,modelTurn=game.Model.Turn,rawPassed=true});result.cornerRequired++;
            }
        }
        void CornerStepStarted() {
            if(!automating||game.VerificationStartupPending)return;
            var queue=Read<List<BoardStep>>("queue");
            foreach(var audit in result.cornerWitnesses.Where(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&!a.compiledPassed)) {
                var e=audit.expected;var owner=ResolveCornerCompiled(queue,e,Need);
                audit.phase=queue[e.phaseIndex];audit.actorMotion=owner.motion;audit.lead=owner.track.lead;audit.holdAt=owner.track.holdAt;audit.holdFor=owner.track.holdFor;
                audit.incomingOwners=e.incomingBodies.ToDictionary(f=>f.id,f=>{var own=CornerOwner(queue,e,f.id,f.spawned,f.compiledLegs,f.ownerTrackStart,Need);return new CornerMotionOwner{motion=own.motion,lead=own.track.lead,holdAt=own.track.holdAt,holdFor=own.track.holdFor};});audit.compiledPassed=true;
            }
        }
        void ObserveCornerClearance() {
            if(!automating||game.VerificationStartupPending)return;
            var draws=((IEnumerable<DrawSprite>)LiveDrawBuffer.GetValue(Read<BoardPresentation>("presentation"))).ToArray();
            foreach(var audit in result.cornerWitnesses.Where(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&a.compiledPassed&&!a.posePassed)) {
                var e=audit.expected;if(game.Model.Turn!=audit.modelTurn||Read<int>("queueIndex")-1!=e.phaseIndex||!ReferenceEquals(Read<BoardStep>("current"),audit.phase))continue;
                float age=game.VerificationPlaybackAge,elapsed=age+e.phasePrefix;if(age<e.localStart||age>=e.localEnd)continue;
                var bodies=new Dictionary<int,Vector2>();
                void Body(int id,string family,int color,int power) {
                    var visible=draws.Where(d=>(d.bank=="body"||d.bank=="originalPower")&&d.pieceId==id&&d.alpha>.1f).ToArray();
                    if(visible.Length==0)return;
                    Need(visible.Length==1,"Corner body has ambiguous live world identity: "+id);
                    string key=visible[0].key;
                    Need(family=="millcart"?key.StartsWith("turtle_",StringComparison.Ordinal):family=="gem"?key=="tile"+color:family=="power"&&visible[0].bank=="originalPower"&&visible[0].atlas==BoardPresentation.PowerAtlas(power),"Corner flow has an incorrect actual world family/color/power sprite: "+id);
                    var renderer=CabinetRenderer(visible[0]);Need(renderer!=null,"Corner world draw has no unique actual SpriteRenderer: "+id);
                    bodies[id]=BodyCellPosition(renderer.transform.localPosition);
                    if(family=="millcart")Need(renderer.sprite.texture==idleTexture&&Mathf.Abs(Mathf.DeltaAngle(renderer.transform.localEulerAngles.z,0))<1,"Corner falling/idle Turtle must stay upright after its roll.");
                }
                Body(e.actorId,"millcart",-1,0);Body(e.siblingActorId,"millcart",-1,0);
                foreach(var flow in e.incomingBodies) {
                    Body(flow.id,flow.family,flow.color,flow.power);
                    if(!bodies.TryGetValue(flow.id,out var point))continue;
                    if(!audit.incomingIdsSeen.Contains(flow.id))audit.incomingIdsSeen.Add(flow.id);
                    var own=audit.incomingOwners[flow.id];float ownAge=BoardPlayback.ClockAge(elapsed-flow.ownerTrackStart,own.lead,own.holdAt,own.holdFor);
                    if(elapsed>=flow.motionStart&&elapsed<flow.motionEnd) {
                        float x,y;TileFall.Position(own.motion,ownAge,out x,out y);
                        Need(Vector2.Distance(point,new Vector2(x,y))<.035f,"Corner incoming actual body differs from its own dated prepared path: "+flow.id);
                    }
                }
                if(bodies.TryGetValue(e.actorId,out var actorPoint)) {
                    float actorAge=BoardPlayback.ClockAge(elapsed-e.ownerTrackStart,audit.lead,audit.holdAt,audit.holdFor);float x,y;TileFall.Position(audit.actorMotion,actorAge,out x,out y);
                    Need(Vector2.Distance(actorPoint,new Vector2(x,y))<.035f,"Corner Turtle actual body differs from its own dated two-leg path.");
                }
                audit.frames++;
                foreach(int actorId in new[]{e.actorId,e.siblingActorId})if(bodies.TryGetValue(actorId,out var a))foreach(var other in bodies.Where(b=>b.Key!=actorId&&!(actorId==e.siblingActorId&&b.Key==e.actorId))) {
                    float clearance=Mathf.Max(Mathf.Abs(a.x-other.Value.x),Mathf.Abs(a.y-other.Value.y));
                    var sample=new CornerBodySample{frame=Time.frameCount,age=age,elapsed=elapsed,actorA=actorId,actorB=other.Key,xA=a.x,yA=a.y,xB=other.Value.x,yB=other.Value.y,axisClearance=clearance};
                    audit.pairSamples++;result.cornerPairSamples++;
                    if(clearance<audit.minimumAxisClearance){audit.minimumAxisClearance=clearance;audit.minimumPair=sample;}
                    if(clearance<e.minimumClearance-.00001f){audit.faults++;result.cornerFaults++;audit.failedPair=sample;Need(false,"Actual corner Turtle/body overlap: "+actorId+"/"+other.Key+" phase="+e.phaseIndex+" age="+age);}
                }
                if(bodies.ContainsKey(e.actorId)&&bodies.ContainsKey(e.siblingActorId)&&(e.primaryIncomingId==0||bodies.ContainsKey(e.primaryIncomingId))) {
                    audit.coVisibleFrames++;
                    int other=e.primaryIncomingId==0?e.siblingActorId:e.primaryIncomingId;
                    if(audit.coVisibleSamples.Count<80)audit.coVisibleSamples.Add(new CornerBodySample{frame=Time.frameCount,age=age,elapsed=elapsed,actorA=e.actorId,actorB=other,siblingActorId=e.siblingActorId,xA=bodies[e.actorId].x,yA=bodies[e.actorId].y,xB=bodies[other].x,yB=bodies[other].y,xSibling=bodies[e.siblingActorId].x,ySibling=bodies[e.siblingActorId].y});
                }
            }
        }
        void CheckCornerAction() {
            foreach(var audit in result.cornerWitnesses.Where(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&!a.posePassed)) {
                Need(audit.rawPassed&&audit.compiledPassed&&audit.frames>0&&audit.pairSamples>0&&audit.coVisibleFrames>0&&audit.faults==0&&(audit.expected.primaryIncomingId==0||audit.incomingIdsSeen.Contains(audit.expected.primaryIncomingId)),"Corner needs dated co-visible actor/sibling/declared incoming actual-SR clearance proof.");
                audit.posePassed=true;result.cornerValidated++;
            }
        }
    }
}
#endif
