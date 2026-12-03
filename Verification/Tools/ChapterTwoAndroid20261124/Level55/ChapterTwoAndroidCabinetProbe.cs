#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroidProbe {
        [Serializable] public sealed class CabinetExpectation {
            public string fixture,activation,sourceKind,clockConvention;
            public int seed,actionIndex,rawStepIndex,id,x,y,beforeHP,afterHP,beforeColor,afterColor,lightDelta,phaseIndex;
            public float localTime,phasePrefix,sourceTrackStart,contactGlobal,sourceLead,sourceHoldAt,sourceHoldFor;
            public bool opening,retired;
        }
        [Serializable] public sealed class CabinetNoHitExpectation {public int actionIndex,rawStepIndex,id,x,y,hp,color,matchColor;public string sourceKind;}
        [Serializable] public sealed class CabinetWitness {
            public CabinetExpectation expected;
            public string runFixture;
            public bool rawPassed,compiledPassed,passed;
        }
        [Serializable] public sealed class CabinetNoHitWitness {public CabinetNoHitExpectation expected;public string fixture;public int seed;public int[] sourceRemovedIds;public bool rawPassed,compiledPassed,seenBefore,seenAfter,passed;}
        [Serializable] public sealed class CabinetRenderWindow {
            public string fixture,clockConvention,firstActivation,lastActivation;
            public int seed,actionIndex,phaseIndex,rootId,x,y,beforeHP,beforeColor,finalHP,finalColor,firstRawStepIndex,lastRawStepIndex,noHitRawStepIndex=-1;
            public int[] contactIndices;
            public float phasePrefix,phaseEnd,beforeStart,beforeEnd,afterStart,afterEnd;
            public bool noHit,beforeWindowObservable,afterWindowObservable,beforeRequired,afterRequired,beforePreInputAllowed;
            public int beforePhaseIndex=-1,afterPhaseIndex=-1;
            public float beforePhasePrefix,afterPhasePrefix;
        }
        [Serializable] public sealed class CabinetWindowWitness {public CabinetRenderWindow expected;public string runFixture;public bool compiledPassed,seenBefore,seenAfter,requiredChecksPassed,beforeFromPrePlayback;public int beforeFrames,afterFrames,beforeFrame=-1,afterFrame=-1;public float firstBeforeElapsed=-1,firstAfterElapsed=-1;}
        sealed class CabinetActionClock {public string fixture;public int seed,actionIndex,turn;public float baseClock=float.NaN,idleWaitSince=float.NaN;public List<BoardStep> queue;}
        CabinetActionClock cabinetActionClock;
        sealed class CabinetBeforeSnapshot {public int hp,color,x,y,frame;}
        readonly Dictionary<int,CabinetBeforeSnapshot> cabinetBeforeSnapshots=new Dictionary<int,CabinetBeforeSnapshot>();
        string cabinetBeforeFixture;
        int cabinetBeforeSeed,cabinetBeforeAction=-1;
        void CabinetBeforeAction(HeartOfTheRain.M48.CampaignReplay route,int action) {
            Need(CampaignReplayRules.Fingerprint(game.Model)==route.actions[action].before,"Pre-input cabinet snapshot must belong to the exact qualified action opening.");
            cabinetBeforeSnapshots.Clear();cabinetBeforeFixture=fixtureName;cabinetBeforeSeed=route.seed;cabinetBeforeAction=action;game.GetComponentsInChildren(false,poseRenderers);
            foreach(var root in game.Model.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor)) {
                if(CabinetStateVisible(new CabinetExpectation{id=root.id,x=root.x,y=root.y},root.hp,root.color))cabinetBeforeSnapshots[root.id]=new CabinetBeforeSnapshot{hp=root.hp,color=root.color,x=root.x,y=root.y,frame=Time.frameCount};
            }
        }
        public static void ValidateCabinetRaw(TurnResult turn,CabinetExpectation e,Action<bool,string> check) {
            check(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Cabinet contact must bind its exact raw step.");
            var step=turn.steps[e.rawStepIndex];
            var hits=step.damage.Where(d=>d.id==e.id&&d.family=="cabinet"&&d.x==e.x&&d.y==e.y&&d.activation==e.activation&&d.beforeHP==e.beforeHP&&d.afterHP==e.afterHP&&d.beforeColor==e.beforeColor&&d.afterColor==e.afterColor&&Math.Abs(d.time-e.localTime)<.0002f).ToArray();
            check(step.kind==e.sourceKind&&hits.Length==1&&e.opening==(e.beforeHP==5)&&e.retired==(e.afterHP==0)&&e.lightDelta==(e.beforeHP==5?0:1),"Cabinet stage/source/mask/light-delta facts differ.");
        }
        public static void ValidateCabinetNoHitRaw(TurnResult turn,CabinetNoHitExpectation e,Action<bool,string> check) {
            check(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"No-hit cabinet requires its exact raw source step.");var step=turn.steps[e.rawStepIndex];
            var before=step.before.pieces.Where(p=>p.id==e.id||p.ownerId==e.id).ToArray();var after=step.after.pieces.Where(p=>p.id==e.id||p.ownerId==e.id).ToArray();
            check(step.kind==e.sourceKind&&before.Length==4&&after.Length==4&&before.Any(p=>p.id==e.id&&p.x==e.x&&p.y==e.y&&p.IsAnchor)&&
                before.All(p=>p.hp==e.hp&&p.color==e.color&&after.Any(q=>q.id==p.id&&q.x==p.x&&q.y==p.y&&q.hp==p.hp&&q.color==p.color))&&
                !step.damage.Any(d=>d.id==e.id)&&!step.removed.Any(r=>r.piece.id==e.id||r.piece.ownerId==e.id),"Wrong-color contact must preserve the exact shared cabinet footprint and state.");
            check(e.sourceKind=="match"&&step.removed.Any(r=>r.piece.family=="gem"&&r.piece.color==e.matchColor),"No-hit color must belong to the real matching source.");
        }
        public static void ValidateCabinetCompiled(List<BoardStep> queue,CabinetExpectation e,Action<bool,string> check) {
            check(e.clockConvention=="whole_turn"&&e.phaseIndex>=0&&e.phaseIndex<queue.Count,"Cabinet contact requires qualified whole-turn phase clocks.");
            float prefix=0;int found=0;
            for(int i=0;i<queue.Count;i++) {
                foreach(var track in QualifiedTracks(queue[i]).Where(t=>t.step.kind==e.sourceKind&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0))) {
                    var hits=track.step.damage.Where(d=>d.family=="cabinet"&&d.id==e.id&&d.activation==e.activation&&d.beforeHP==e.beforeHP&&d.afterHP==e.afterHP&&d.beforeColor==e.beforeColor&&d.afterColor==e.afterColor&&Math.Abs(d.time-e.localTime)<.0002f).ToArray();
                    if(hits.Length==0)continue;found++;
                    float start=prefix+track.start,contact=start+BoardPlayback.ClockTime(e.localTime,track.lead,track.holdAt,track.holdFor);
                    check(hits.Length==1&&i==e.phaseIndex&&Math.Abs(prefix-e.phasePrefix)<.0002f&&Math.Abs(start-e.sourceTrackStart)<.0002f&&Math.Abs(contact-e.contactGlobal)<.0002f&&
                        Math.Abs(track.lead-e.sourceLead)<.0002f&&Math.Abs(track.holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(track.holdFor-e.sourceHoldFor)<.0002f,
                        "Cabinet prepared owner/phase/contact/hold clocks differ from native.");
                }
                prefix+=queue[i].duration;
            }
            check(found==1,"Cabinet contact needs exactly one actual prepared raw-source owner.");
        }
        CabinetExpectation[] CabinetFactsForAction() {
            string nativeFixture=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
            return turtleFixtures.cabinetContacts.Where(e=>e.fixture==nativeFixture&&e.seed==(int)game.CurrentSeed&&e.actionIndex==requestedActionIndex).ToArray();
        }
        void CabinetAccepted(TurnResult turn) {
            if(!automating)return;
            cabinetActionClock=new CabinetActionClock{fixture=fixtureName,seed=(int)game.CurrentSeed,actionIndex=requestedActionIndex,turn=game.Model.Turn};
            var facts=CabinetFactsForAction();
            Need(turn.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"))==facts.Length,"All raw cabinet contacts, including declared zeros, must match the native packet.");
            foreach(var e in facts){ValidateCabinetRaw(turn,e,Need);result.cabinetWitnesses.Add(new CabinetWitness{expected=e,runFixture=fixtureName,rawPassed=true});result.cabinetContactsRequired++;}
            if(testingFixture)foreach(var e in turtleFixtures.cases.Single(c=>c.name==fixtureName).cabinetNoHitExpectations.Where(e=>e.actionIndex==requestedActionIndex)) {
                ValidateCabinetNoHitRaw(turn,e,Need);result.cabinetNoHitsRequired++;result.cabinetNoHits.Add(new CabinetNoHitWitness{expected=e,fixture=fixtureName,seed=(int)game.CurrentSeed,rawPassed=true,sourceRemovedIds=turn.steps[e.rawStepIndex].removed.Select(r=>r.piece.id).OrderBy(id=>id).ToArray()});
            }
            string nativeFixture=testingFixture?fixtureName:"Natural_"+game.CurrentSeed;
            foreach(var window in turtleFixtures.cabinetRenderWindows.Where(w=>w.fixture==nativeFixture&&w.seed==(int)game.CurrentSeed&&w.actionIndex==requestedActionIndex)) {
                var audit=new CabinetWindowWitness{expected=window,runFixture=fixtureName};
                ValidateCabinetWindowInitial(turn,window,turtleFixtures.cabinetContacts,Need);
                if(window.beforePreInputAllowed&&cabinetBeforeFixture==fixtureName&&cabinetBeforeSeed==window.seed&&cabinetBeforeAction==window.actionIndex&&cabinetBeforeSnapshots.TryGetValue(window.rootId,out var before)&&before.hp==window.beforeHP&&before.color==window.beforeColor&&before.x==window.x&&before.y==window.y) {
                    audit.seenBefore=true;audit.beforeFrames=1;audit.beforeFromPrePlayback=true;audit.beforeFrame=before.frame;audit.firstBeforeElapsed=0;
                }
                result.cabinetWindows.Add(audit);result.renderWindowsDeclared++;if(window.beforeRequired||window.afterRequired)result.renderWindowsRequired++;if(window.beforeRequired)result.renderBeforeRequired++;if(window.afterRequired)result.renderAfterRequired++;
            }
        }
        public static void ValidateCabinetWindowInitial(TurnResult turn,CabinetRenderWindow w,CabinetExpectation[] contacts,Action<bool,string> check) {
            if(!w.beforePreInputAllowed)return;var initial=turn.steps.First().before.pieces.SingleOrDefault(p=>p.id==w.rootId&&p.IsAnchor);
            check(initial!=null&&initial.x==w.x&&initial.y==w.y&&initial.hp==w.beforeHP&&initial.color==w.beforeColor,"Pre-playback BEFORE must be the exact same-action initial root/state.");
            if(w.contactIndices.Length>0) {
                float first=w.contactIndices.Min(i=>contacts[i].contactGlobal);
                check(!contacts.Any(e=>e.fixture==w.fixture&&e.seed==w.seed&&e.actionIndex==w.actionIndex&&e.id==w.rootId&&e.contactGlobal<first-.0002f),"Pre-playback proof cannot replace a later-stage BEFORE.");
            }
        }
        public static void ValidateCabinetWindowCompiled(List<BoardStep> queue,CabinetRenderWindow w,CabinetExpectation[] contacts,Action<bool,string> check,int[] noHitRemovedIds=null) {
            check(w.clockConvention=="whole_turn"&&w.phaseIndex>=0&&w.phaseIndex<queue.Count&&w.contactIndices!=null,"Cabinet window must bind its exact whole-turn phase.");
            float prefix=queue.Take(w.phaseIndex).Sum(s=>s.duration),end=prefix+queue[w.phaseIndex].duration;
            check(Math.Abs(prefix-w.phasePrefix)<.0002f&&Math.Abs(end-w.phaseEnd)<.0002f,"Cabinet source phase differs from its actual prepared owner.");
            void Observation(int index,float declaredPrefix,float start,float stop,bool observable) {
                check(index>=-1&&index<queue.Count,"Cabinet observation phase index is invalid.");if(!observable)return;
                float actualPrefix=index<0?queue.Sum(s=>s.duration):queue.Take(index).Sum(s=>s.duration);
                check(Math.Abs(actualPrefix-declaredPrefix)<.0002f&&start>=actualPrefix-.0002f&&stop>start&&(index<0||stop<=actualPrefix+queue[index].duration+.0002f),"Cabinet observation interval differs from its explicitly dated phase/idle owner.");
            }
            Observation(w.beforePhaseIndex,w.beforePhasePrefix,w.beforeStart,w.beforeEnd,w.beforeWindowObservable);
            Observation(w.afterPhaseIndex,w.afterPhasePrefix,w.afterStart,w.afterEnd,w.afterWindowObservable);
            check((!w.beforeRequired||w.beforePreInputAllowed||w.beforeWindowObservable)&&(!w.afterRequired||w.afterWindowObservable),"Required cabinet state lacks an explicit qualified observation opportunity.");
            if(w.noHit) {
                check(w.contactIndices.Length==0&&w.noHitRawStepIndex>=0&&w.beforeHP==w.finalHP&&w.beforeColor==w.finalColor&&noHitRemovedIds!=null&&noHitRemovedIds.Length>0,"No-hit window requires its exact qualified unchanged state/source.");
                var owners=QualifiedTracks(queue[w.phaseIndex]).Where(t=>t.step.kind=="match"&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0)&&t.step.removed.Select(r=>r.piece.id).OrderBy(id=>id).SequenceEqual(noHitRemovedIds)).ToArray();
                check(owners.Length==1&&owners[0].step.before.pieces.Count(p=>(p.id==w.rootId||p.ownerId==w.rootId)&&p.hp==w.beforeHP&&p.color==w.beforeColor)==4&&owners[0].step.after.pieces.Count(p=>(p.id==w.rootId||p.ownerId==w.rootId)&&p.hp==w.finalHP&&p.color==w.finalColor)==4,"No-hit window must belong to its own exact prepared source and four-member root.");return;
            }
            check(w.contactIndices.Length>0&&w.contactIndices.Distinct().Count()==w.contactIndices.Length&&w.contactIndices.All(i=>i>=0&&i<contacts.Length),"Aggregate cabinet indices must refer to exact immutable contacts.");
            var expectedIndices=contacts.Select((e,i)=>new{e,i}).Where(v=>v.e.fixture==w.fixture&&v.e.seed==w.seed&&v.e.actionIndex==w.actionIndex&&v.e.phaseIndex==w.phaseIndex&&v.e.id==w.rootId).OrderBy(v=>v.e.contactGlobal).ThenBy(v=>v.i).Select(v=>v.i).ToArray();
            check(w.contactIndices.SequenceEqual(expectedIndices),"Aggregate window must include every ordered contact for this root/phase, without borrowing another group.");
            var first=contacts[w.contactIndices[0]];var last=contacts[w.contactIndices[w.contactIndices.Length-1]];
            check(w.x==first.x&&w.y==first.y&&w.beforeHP==first.beforeHP&&w.beforeColor==first.beforeColor&&w.finalHP==last.afterHP&&w.finalColor==last.afterColor&&w.firstActivation==first.activation&&w.lastActivation==last.activation&&w.firstRawStepIndex==first.rawStepIndex&&w.lastRawStepIndex==last.rawStepIndex,"Aggregate before/final state or contributing source identities differ.");
            foreach(int index in w.contactIndices)ValidateCabinetCompiled(queue,contacts[index],check);
        }
        void CabinetStepStarted() {
            if(!automating||game.VerificationStartupPending)return;
            var actualQueue=Read<List<BoardStep>>("queue");int phase=Read<int>("queueIndex")-1;
            // Rebase at every prepared phase: resource waits may advance the
            // scene clock between phases. Idle then maps from the real final
            // phase start, excluding preparation time from whole-turn clocks.
            if(cabinetActionClock!=null&&phase>=0&&phase<actualQueue.Count) {
                cabinetActionClock.queue=actualQueue;cabinetActionClock.baseClock=game.VerificationPlaybackClock-game.VerificationPlaybackAge-actualQueue.Take(phase).Sum(s=>s.duration);
            }
            foreach(var audit in result.cabinetWitnesses.Where(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&!a.compiledPassed)) {
                ValidateCabinetCompiled(Read<List<BoardStep>>("queue"),audit.expected,Need);audit.compiledPassed=true;
            }
            foreach(var audit in result.cabinetWindows.Where(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&!a.compiledPassed)) {
                var w=audit.expected;var noHit=w.noHit?result.cabinetNoHits.Single(n=>n.fixture==fixtureName&&n.seed==w.seed&&n.expected.actionIndex==w.actionIndex&&n.expected.id==w.rootId&&n.expected.rawStepIndex==w.noHitRawStepIndex):null;
                ValidateCabinetWindowCompiled(Read<List<BoardStep>>("queue"),w,turtleFixtures.cabinetContacts,Need,noHit?.sourceRemovedIds);audit.compiledPassed=true;if(noHit!=null)noHit.compiledPassed=true;
            }
        }
        SpriteRenderer CabinetRenderer(DrawSprite draw) {
            var sprite=poseBank.Get(draw);var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});SpriteRenderer result=null;
            foreach(var renderer in poseRenderers)if(renderer.enabled&&renderer.sprite&&renderer.color.a>.1f&&renderer.sprite.texture==sprite.texture&&renderer.sprite.rect==sprite.rect&&renderer.sortingOrder==draw.order&&Vector3.Distance(renderer.transform.localPosition,point)<.002f) {
                Need(result==null,"Ambiguous actual cabinet renderer/slot: "+draw.pieceId);result=renderer;
            }
            return result;
        }
        bool CabinetStateVisible(CabinetExpectation e,int hp,int mask) {
            var draws=((IEnumerable<DrawSprite>)LiveDrawBuffer.GetValue(Read<BoardPresentation>("presentation"))).Where(d=>d.bank=="body"&&d.pieceId==e.id&&d.alpha>.1f).ToArray();
            string body=hp==5?"cabinetClosed431":"cabinetFrame431";var frames=draws.Where(d=>d.key==body).ToArray();
            if(frames.Length!=1||!CabinetRenderer(frames[0]))return false;
            Need(Math.Abs(frames[0].x-(e.x+.5f))<.001f&&Math.Abs(frames[0].y-(e.y+.5f))<.001f,"Cabinet body must remain centered on its exact shared footprint.");
            if(hp==5)return !draws.Any(d=>d.key=="cabinetLight431");
            var lights=draws.Where(d=>d.key=="cabinetLight431").ToArray();if(lights.Length!=BoardModel.CabinetLights431(mask))return false;
            foreach(var light in lights) {
                int slot=light.atlas;if(slot<0||slot>3||(mask&(1<<slot))==0)return false;var actual=CabinetRenderer(light);if(!actual)return false;
                var material=Read<Material>("cabinetLightMaterial431");
                Need(material&&actual.sharedMaterial==material&&material.shader&&material.shader.isSupported,"Actual cabinet lamps must use the approved colored-glass gameplay material/shader.");
                Need(Math.Abs(light.x-(e.x+.5f+(slot%2==0?-.25f:.25f)))<.001f&&Math.Abs(light.y-(e.y+.5f+(slot<2?.16f:-.38f)))<.001f,"Cabinet light must own its exact approved colored-slot position.");
                var tint=BoardPresentation.CabinetTint431(BoardModel.CabinetColor431(slot));
                Need(Math.Abs(actual.color.r-tint.r)<.015f&&Math.Abs(actual.color.g-tint.g)<.015f&&Math.Abs(actual.color.b-tint.b)<.015f,"Actual cabinet light tint differs from its exact remaining colored slot.");
            }
            return lights.Select(d=>d.atlas).Distinct().Count()==lights.Length;
        }
        bool CabinetBodyActuallyAbsent(CabinetExpectation e) {
            foreach(string key in new[]{"cabinetClosed431","cabinetFrame431","cabinetLight431"}) {
                var sprite=poseBank.Get(new DrawSprite{bank="body",key=key});
                int order=key=="cabinetLight431"?12:10;
                foreach(var renderer in poseRenderers)if(renderer.enabled&&renderer.sortingOrder==order&&renderer.sprite&&renderer.color.a>.1f&&renderer.sprite.texture==sprite.texture&&renderer.sprite.rect==sprite.rect) {
                    var point=BodyCellPosition(renderer.transform.localPosition);
                    if(point.x>=e.x-.02f&&point.x<=e.x+1.02f&&point.y>=e.y-.02f&&point.y<=e.y+1.02f)return false;
                }
            }
            return true;
        }
        void ObserveCabinets() {
            if(!automating||game.VerificationStartupPending)return;var queue=Read<List<BoardStep>>("queue");int phase=Read<int>("queueIndex")-1;
            var clock=cabinetActionClock;if(clock==null||float.IsNaN(clock.baseClock)||clock.fixture!=fixtureName||clock.seed!=(int)game.CurrentSeed||clock.actionIndex!=requestedActionIndex||clock.turn!=game.Model.Turn||!ReferenceEquals(clock.queue,queue))return;
            if(CabinetIdleProofPending())Need(Time.realtimeSinceStartup-clock.idleWaitSince<8,"Required same-action idle cabinet proof timed out before persistence or next input.");
            bool At(int target,float prefix,out float elapsed) {
                elapsed=0;
                if(target<0) {if(game.Busy||Read<BoardStep>("current")!=null)return false;elapsed=game.VerificationPlaybackClock-clock.baseClock;return elapsed>=prefix-.0002f;}
                if(phase!=target||phase<0||phase>=queue.Count||!ReferenceEquals(Read<BoardStep>("current"),queue[phase]))return false;
                elapsed=game.VerificationPlaybackAge+prefix;return true;
            }
            foreach(var audit in result.cabinetWindows.Where(a=>!a.requiredChecksPassed&&a.compiledPassed&&a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex)) {
                var w=audit.expected;var body=new CabinetExpectation{id=w.rootId,x=w.x,y=w.y};
                if(w.beforeWindowObservable&&At(w.beforePhaseIndex,w.beforePhasePrefix,out float before)&&before>=w.beforeStart&&before<w.beforeEnd) {
                    Need(CabinetStateVisible(body,w.beforeHP,w.beforeColor),"Actual cabinet BEFORE differs inside its native-qualified observation interval.");audit.seenBefore=true;audit.beforeFrames++;if(audit.firstBeforeElapsed<0){audit.firstBeforeElapsed=before;audit.beforeFrame=Time.frameCount;}
                }
                if(w.afterWindowObservable&&At(w.afterPhaseIndex,w.afterPhasePrefix,out float after)&&after>=w.afterStart&&after<w.afterEnd) {
                    Need(w.finalHP==0?CabinetBodyActuallyAbsent(body):CabinetStateVisible(body,w.finalHP,w.finalColor),"Actual cabinet FINAL differs inside its native-qualified observation interval.");audit.seenAfter=true;audit.afterFrames++;if(audit.firstAfterElapsed<0){audit.firstAfterElapsed=after;audit.afterFrame=Time.frameCount;}
                }
            }
        }
        IEnumerator WaitCabinetWindows() {
            float deadline=Time.realtimeSinceStartup+8;
            while(result.cabinetWindows.Any(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex&&
                (!a.compiledPassed||a.expected.beforeRequired&&!a.seenBefore||a.expected.afterRequired&&!a.seenAfter))) {
                Need(Time.realtimeSinceStartup<deadline,"Same-action cabinet observation window did not complete before the next input.");yield return null;
            }
        }
        bool CabinetIdleProofPending() {
            if(!automating||!game||game.Model==null||game.Busy)return false;var clock=cabinetActionClock;
            if(clock==null||clock.fixture!=fixtureName||clock.seed!=(int)game.CurrentSeed||clock.actionIndex!=requestedActionIndex||clock.turn!=game.Model.Turn)return false;
            bool pending=result.cabinetWindows.Any(a=>a.runFixture==fixtureName&&a.expected.seed==clock.seed&&a.expected.actionIndex==clock.actionIndex&&a.expected.afterRequired&&a.expected.afterPhaseIndex<0&&!a.seenAfter);
            if(pending&&float.IsNaN(clock.idleWaitSince))clock.idleWaitSince=Time.realtimeSinceStartup;
            return pending;
        }
        void CheckCabinetAction() {
            foreach(var audit in result.cabinetWitnesses.Where(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex)) {
                Need(audit.rawPassed&&audit.compiledPassed,"Cabinet contact lacks its exact native raw/prepared source/clock proof: "+audit.expected.id+"/"+audit.expected.activation);
                if(!audit.passed){audit.passed=true;result.cabinetContactsValidated++;}
            }
            foreach(var audit in result.cabinetWindows.Where(a=>a.runFixture==fixtureName&&a.expected.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex)) {
                Need(audit.compiledPassed&&(!audit.expected.beforeRequired||audit.seenBefore)&&(!audit.expected.afterRequired||audit.seenAfter),"Aggregate cabinet window lacks its required exact source/observation/root before/final renderer proof: "+audit.expected.rootId);
                if(!audit.requiredChecksPassed){audit.requiredChecksPassed=true;if(audit.expected.beforeRequired||audit.expected.afterRequired)result.renderWindowsValidated++;if(audit.expected.beforeRequired)result.renderBeforeValidated++;if(audit.expected.afterRequired)result.renderAfterValidated++;}
                if(audit.expected.noHit){var noHit=result.cabinetNoHits.Single(n=>n.fixture==fixtureName&&n.seed==audit.expected.seed&&n.expected.actionIndex==requestedActionIndex&&n.expected.id==audit.expected.rootId&&n.expected.rawStepIndex==audit.expected.noHitRawStepIndex);noHit.seenBefore=audit.seenBefore;noHit.seenAfter=audit.seenAfter;}
            }
            foreach(var audit in result.cabinetNoHits.Where(a=>a.fixture==fixtureName&&a.seed==(int)game.CurrentSeed&&a.expected.actionIndex==requestedActionIndex)) {
                Need(audit.rawPassed&&audit.compiledPassed&&audit.seenBefore&&audit.seenAfter,"Qualified no-hit cabinet lacks its own exact source/phase and unchanged actual body/colored slots.");
                if(!audit.passed){audit.passed=true;result.cabinetNoHitsValidated++;}
            }
        }
    }
}
#endif
