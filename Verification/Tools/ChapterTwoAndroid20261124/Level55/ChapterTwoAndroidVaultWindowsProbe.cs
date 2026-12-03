#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroidProbe {
        [Serializable] public sealed class VaultWindowExpected {
            public string fixture,clockConvention;public int seed,actionIndex,rootId,x,y,beforeHP,beforeColor,afterHP,afterColor;public int[] contactIndices,sourcePhaseIndices;public int noHitIndex=-1;
            public bool beforePreInputAllowed,requiredBefore,requiredAfter,beforeObservationIdle,afterObservationIdle,revealed;
            public int beforeObservationPhaseIndex,afterObservationPhaseIndex;public float beforeObservationPhasePrefix,beforeStart,beforeEnd,afterObservationPhasePrefix,afterClockAnchorPrefix,afterStart,afterEnd,revealGlobal,doorDoneGlobal;
        }
        [Serializable] public sealed class VaultWindowWitness {
            public VaultWindowExpected expected;public string runFixture;public int modelTurn,beforeFrame=-1,afterFrame=-1,openingFrame=-1;public float beforeElapsed=-1,afterElapsed=-1,openingElapsed=-1;
            public bool rawPassed,compiledPassed,beforeSeen,afterSeen,openingSeen,beforeFromPreInput,passed;
            public SafeReadout beforeReadout,afterReadout,openingReadout;
        }
        sealed class VaultWindowClock {public string fixture;public int seed,action,turn;public List<BoardStep> queueReference;public BoardStep[] phases;public bool lastPhaseSeen;public float idleWaitSince=float.NaN;}
        VaultWindowClock vaultWindowClock;
        string vaultBeforeFixture;int vaultBeforeSeed,vaultBeforeAction=-1;SafeReadout vaultBeforeReadout;
        void VaultBeforeAction(CampaignReplay route,int action) {
            Need(CampaignReplayRules.Fingerprint(game.Model)==route.actions[action].before,"Safe pre-input frame must own the exact native action opening.");
            vaultBeforeFixture=fixtureName;vaultBeforeSeed=(int)game.CurrentSeed;vaultBeforeAction=action;ObserveSafeReadout();vaultBeforeReadout=result.safeReadout;
        }
        public static void ValidateVaultWindowRaw(TurnResult turn,VaultWindowExpected w,VaultContactExpectation[] facts,VaultNoHitExpectation[] noHits,Action<bool,string> check) {
            check(w.clockConvention=="whole_turn"&&w.requiredBefore&&w.requiredAfter&&w.beforeHP>0&&w.afterHP>=0,"Native Safe observation contract is incomplete.");
            var before=turn.steps.First().before.pieces.SingleOrDefault(p=>p.family=="referencevault"&&p.IsAnchor&&p.id==w.rootId);
            check(before!=null&&before.x==w.x&&before.y==w.y&&before.hp==w.beforeHP&&before.color==w.beforeColor,"Window cannot borrow another action/root initial state.");
            var after=turn.steps.Last().after.pieces.SingleOrDefault(p=>p.family=="referencevault"&&p.IsAnchor&&p.id==w.rootId);
            check(w.afterHP==0?after==null:after!=null&&after.hp==w.afterHP&&after.color==w.afterColor,"Window final root state differs from the same actual action.");
            foreach(int index in w.contactIndices??Array.Empty<int>()) {
                check(index>=0&&index<facts.Length,"Window ordered contact index is missing.");var e=facts[index];
                check(e.fixture==w.fixture&&e.seed==w.seed&&e.actionIndex==w.actionIndex&&e.rootId==w.rootId,"Window cannot borrow a different source credit.");
                var d=turn.steps[e.rawStepIndex].damage[e.rawDamageIndex];check(d.id==e.rootId&&d.family=="referencevault"&&d.beforeHP==e.beforeHP&&d.afterHP==e.afterHP&&d.beforeColor==e.beforeColor&&d.afterColor==e.afterColor&&d.activation==e.activation&&Math.Abs(d.time-e.localTime)<.0002f,"Window contact ordinal/source chain differs.");
            }
            if(w.noHitIndex>=0){check(w.noHitIndex<noHits.Length,"No-hit window source index missing.");var e=noHits[w.noHitIndex];check(e.fixture==w.fixture&&e.seed==w.seed&&e.actionIndex==w.actionIndex&&e.rootId==w.rootId,"No-hit window belongs to another source.");}
        }
        public static void ValidateVaultWindowCompiled(IList<BoardStep> queue,VaultWindowExpected w,VaultContactExpectation[] facts,VaultNoHitExpectation[] noHits,Action<bool,string> check) {
            check(queue.Count>0&&w.clockConvention=="whole_turn","Prepared native window queue required.");
            var sourcePhases=new HashSet<int>();foreach(int index in w.contactIndices??Array.Empty<int>()){ValidateVaultCompiled(queue,facts[index],check);sourcePhases.Add(facts[index].phaseIndex);}
            if(w.noHitIndex>=0){ValidateVaultNoHitCompiled(queue,noHits[w.noHitIndex],check);sourcePhases.Add(noHits[w.noHitIndex].phaseIndex);}
            check(sourcePhases.OrderBy(x=>x).SequenceEqual((w.sourcePhaseIndices??Array.Empty<int>()).OrderBy(x=>x)),"Observation group must retain all contributing source owners.");
            float total=queue.Sum(s=>s.duration),anchor=total-queue.Last().duration;
            if(w.afterObservationIdle)check(w.afterObservationPhaseIndex==-1&&Math.Abs(w.afterObservationPhasePrefix-total)<.0002f&&Math.Abs(w.afterClockAnchorPrefix-anchor)<.0002f&&w.afterStart>=total-.0002f&&w.afterEnd>w.afterStart,"Same-action idle window/last-phase clock anchor differs.");
            else check(w.afterObservationPhaseIndex>=0&&w.afterObservationPhaseIndex<queue.Count&&Math.Abs(queue.Take(w.afterObservationPhaseIndex).Sum(s=>s.duration)-w.afterObservationPhasePrefix)<.0002f&&w.afterEnd>w.afterStart,"Active after window phase owner differs.");
            check(w.beforePreInputAllowed||!w.beforeObservationIdle&&w.beforeObservationPhaseIndex>=0&&w.beforeObservationPhaseIndex<queue.Count,"Required before state must have its explicit actual pre-input/phase opportunity.");
            if(w.revealed) {
                var events=new List<float>();float prefix=0;
                foreach(var phase in queue){foreach(var t in QualifiedTracks(phase).Where(t=>t.step.playbackTracks==null||t.step.playbackTracks.Count==0))foreach(var r in t.step.removed.Where(r=>r.piece.id==w.rootId&&r.cause=="safe_open"))events.Add(prefix+t.start+BoardPlayback.ClockTime(r.time,t.lead,t.holdAt,t.holdFor));prefix+=phase.duration;}
                check(events.Count==1&&Math.Abs(events[0]-w.revealGlobal)<.0002f&&Math.Abs(w.doorDoneGlobal-w.revealGlobal-SafeVisual416.OpenSeconds)<.0002f,"Actual reveal/door timing must bind the unique root-removal source.");
            }
        }
        bool ActualSafeState(SafeReadout row,int hp,int color) {
            if(row==null||!row.textureRetained||!row.previewMaterialSame||!row.rootGeometryMatches)return false;
            if(hp==0)return !row.visible&&!row.counterActive&&row.parts.All(p=>!p.active);
            return row.visible&&!row.opening&&row.shownHP==hp&&row.shownColor==color&&row.counterMatches&&row.counterValue==hp&&row.counterColor==color&&row.counterIconMatches&&row.counterCenterMatches&&row.parts.Count==3&&row.parts.All(p=>p.active&&p.enabled&&p.materialOwned&&p.textureOwned&&p.vertices>0&&p.alpha>.95f)&&row.parts.Count(p=>p.order==32)==1&&row.parts.Count(p=>p.order==31)==2;
        }
        void VaultWindowsAccepted(TurnResult turn) {
            if(!automating)return;string name=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
            foreach(var e in turtleFixtures.vaultRenderWindows.Where(w=>w.fixture==name&&w.seed==game.CurrentSeed&&w.actionIndex==requestedActionIndex)) {
                ValidateVaultWindowRaw(turn,e,turtleFixtures.vaultContacts,turtleFixtures.vaultNoHits??Array.Empty<VaultNoHitExpectation>(),Need);
                var witness=new VaultWindowWitness{expected=e,runFixture=fixtureName,modelTurn=game.Model.Turn,rawPassed=true};result.vaultWindows.Add(witness);result.vaultWindowsRequired++;
                if(e.requiredBefore)result.vaultBeforeRequired++;if(e.requiredAfter)result.vaultAfterRequired++;if(e.revealed)result.vaultDoorOpenRequired++;
                if(e.beforePreInputAllowed) {
                    Need(vaultBeforeFixture==fixtureName&&vaultBeforeSeed==game.CurrentSeed&&vaultBeforeAction==requestedActionIndex&&ActualSafeState(vaultBeforeReadout,e.beforeHP,e.beforeColor),"Required Safe BEFORE must be the exact actual same-action pre-input mesh/counter/icon frame.");
                    witness.beforeSeen=witness.beforeFromPreInput=true;witness.beforeFrame=vaultBeforeReadout.frame;witness.beforeReadout=vaultBeforeReadout;result.vaultBeforeValidated++;
                }
            }
            vaultWindowClock=new VaultWindowClock{fixture=fixtureName,seed=(int)game.CurrentSeed,action=requestedActionIndex,turn=game.Model.Turn};
        }
        void VaultWindowsStepStarted() {
            var clock=vaultWindowClock;if(!automating||clock==null||game.VerificationStartupPending||clock.fixture!=fixtureName||clock.seed!=game.CurrentSeed||clock.action!=requestedActionIndex||clock.turn!=game.Model.Turn)return;
            var queue=Read<List<BoardStep>>("queue");clock.queueReference=queue;clock.phases=queue.ToArray();int index=Read<int>("queueIndex")-1;
            if(index==clock.phases.Length-1&&ReferenceEquals(Read<BoardStep>("current"),clock.phases.Last()))clock.lastPhaseSeen=true;
            foreach(var w in result.vaultWindows.Where(w=>w.runFixture==fixtureName&&w.expected.seed==game.CurrentSeed&&w.expected.actionIndex==requestedActionIndex&&w.modelTurn==game.Model.Turn&&!w.compiledPassed)){ValidateVaultWindowCompiled(queue,w.expected,turtleFixtures.vaultContacts,turtleFixtures.vaultNoHits??Array.Empty<VaultNoHitExpectation>(),Need);w.compiledPassed=true;}
        }
        IEnumerable<VaultWindowWitness> CurrentVaultWindows()=>result.vaultWindows.Where(w=>w.runFixture==fixtureName&&w.expected.seed==game.CurrentSeed&&w.expected.actionIndex==requestedActionIndex&&w.modelTurn==game.Model.Turn);
        bool VaultIdleProofPending()=>automating&&game&&game.Model!=null&&!game.Busy&&CurrentVaultWindows().Any(w=>w.expected.requiredAfter&&!w.afterSeen);
        void ObserveVaultWindows() {
            var clock=vaultWindowClock;if(!automating||clock==null||game.VerificationStartupPending||clock.fixture!=fixtureName||clock.seed!=game.CurrentSeed||clock.action!=requestedActionIndex||clock.turn!=game.Model.Turn||clock.phases==null)return;
            var row=result.safeReadout;var current=Read<BoardStep>("current");int index=Read<int>("queueIndex")-1;
            foreach(var witness in CurrentVaultWindows().Where(w=>w.compiledPassed)) {
                var e=witness.expected;
                if(e.revealed&&!witness.openingSeen&&current!=null&&index>=0&&index<clock.phases.Length&&ReferenceEquals(current,clock.phases[index])) {
                    float elapsed=clock.phases.Take(index).Sum(s=>s.duration)+game.VerificationPlaybackAge;
                    if(elapsed>e.revealGlobal+.04f&&elapsed<e.doorDoneGlobal-.12f&&row!=null&&row.opening&&row.visible&&row.openingAge>.04f&&row.openingAge<.44f&&row.parts.Count==3) {
                        var frame=row.parts.Single(p=>p.order==32);var doors=row.parts.Where(p=>p.order==31).ToArray();
                        Need(frame.active&&Math.Abs(frame.bounds.size.x-5)<.005f&&Math.Abs(frame.bounds.size.y-6)<.005f&&doors.Length==2&&doors.All(p=>p.active&&p.materialOwned&&p.textureOwned&&p.bounds.size.x<1.89f),"Actual opening frame must stay fixed while both textured door meshes fold in2D.");
                        witness.openingSeen=true;witness.openingFrame=row.frame;witness.openingElapsed=elapsed;witness.openingReadout=row;result.vaultDoorOpenValidated++;
                    }
                }
                if(e.requiredBefore&&!witness.beforeSeen&&!e.beforeObservationIdle&&current!=null&&index==e.beforeObservationPhaseIndex&&ReferenceEquals(current,clock.phases[index])) {
                    float elapsed=e.beforeObservationPhasePrefix+game.VerificationPlaybackAge;
                    if(elapsed>=e.beforeStart&&elapsed<e.beforeEnd&&ActualSafeState(row,e.beforeHP,e.beforeColor)){witness.beforeSeen=true;witness.beforeFrame=row.frame;witness.beforeElapsed=elapsed;witness.beforeReadout=row;result.vaultBeforeValidated++;}
                }
                if(!e.requiredAfter||witness.afterSeen)continue;float after;
                if(e.afterObservationIdle) {
                    if(game.Busy||current!=null||!clock.lastPhaseSeen)continue;
                    Need(ReferenceEquals(clock.queueReference,Read<List<BoardStep>>("queue")),"Idle Safe proof cannot borrow another prepared queue.");
                    if(float.IsNaN(clock.idleWaitSince))clock.idleWaitSince=Time.realtimeSinceStartup;
                    Need(Time.realtimeSinceStartup-clock.idleWaitSince<8,"Required same-action Safe AFTER timed out before next input/persistence.");after=e.afterClockAnchorPrefix+game.VerificationPlaybackAge;
                } else {if(current==null||index!=e.afterObservationPhaseIndex||!ReferenceEquals(current,clock.phases[index]))continue;after=e.afterObservationPhasePrefix+game.VerificationPlaybackAge;}
                Need(after<e.afterEnd,"The exact native Safe AFTER interval expired.");
                if(after>=e.afterStart&&ActualSafeState(row,e.afterHP,e.afterColor)){witness.afterSeen=true;witness.afterFrame=row.frame;witness.afterElapsed=after;witness.afterReadout=row;result.vaultAfterValidated++;}
            }
        }
        IEnumerator WaitVaultWindows(){float until=Time.realtimeSinceStartup+8;while(CurrentVaultWindows().Any(w=>w.expected.requiredAfter&&!w.afterSeen)&&Time.realtimeSinceStartup<until)yield return null;CheckVaultWindowsAction();}
        void CheckVaultWindowsAction() {
            foreach(var w in CurrentVaultWindows()){Need(w.rawPassed&&w.compiledPassed&&(!w.expected.requiredBefore||w.beforeSeen)&&(!w.expected.requiredAfter||w.afterSeen)&&(!w.expected.revealed||w.openingSeen),"Every same-action Safe mesh/counter/door window must complete before next input.");if(!w.passed){w.passed=true;result.vaultWindowsValidated++;}}
        }
    }
}
#endif
