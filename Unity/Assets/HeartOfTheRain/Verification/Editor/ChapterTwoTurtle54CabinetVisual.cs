#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;
using Proof=HeartOfTheRain.Verification.ChapterTwoTurtle54VisualVerification;

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoTurtle54VisualVerification {
        [Serializable] public sealed class CabinetNoHit {public int actionIndex,rawStepIndex,id,x,y,hp,color,matchColor;public string sourceKind;}
        [Serializable] public sealed class CabinetFact {
            public string fixture,activation,sourceKind,clockConvention;
            public int seed,actionIndex,rawStepIndex,id,x,y,beforeHP,afterHP,beforeColor,afterColor,lightDelta,phaseIndex;
            public float localTime,phasePrefix,sourceTrackStart,contactGlobal,sourceLead,sourceHoldAt,sourceHoldFor;
            public bool opening,retired;
        }
        [Serializable] public sealed class CabinetFacts {public int version,level;public string definitionSHA256;public string[] declaredCases;public CabinetFact[] contacts;}
        [Serializable] public sealed class CabinetWindow {
            public string fixture,clockConvention,firstActivation,lastActivation;
            public int seed,actionIndex,phaseIndex,rootId,x,y,beforeHP,beforeColor,finalHP,finalColor,firstRawStepIndex,lastRawStepIndex;
            public int[] contactIndices;public float phasePrefix,phaseEnd,beforeStart,beforeEnd,afterStart,afterEnd;
            public bool noHit,beforePreInputAllowed,beforeWindowObservable,afterWindowObservable,beforeRequired,afterRequired;
            public int noHitRawStepIndex,beforePhaseIndex,afterPhaseIndex;public float beforePhasePrefix,afterPhasePrefix;
        }
        [Serializable] public sealed class CabinetWindowSet {public int version,level,windows,samplerChecks;public string definitionSHA256,cabinetCoverageSHA256;public CabinetWindow[] groups;}
        [Serializable] public sealed class DatedLeg {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] public sealed class FallExpectation {
            public string family,clockConvention;public bool spawned;
            public int color,actionIndex,rawStepIndex,id,hpBefore,hpAfter,phaseIndex;
            public float fromX,fromY,toX,toY,phasePrefix,ownerTrackStart,motionLead,motionStart,motionEnd;
            public List<DatedLeg> compiledLegs;
            public bool allowEndpoint;public int endpointPhaseIndex;public float endpointPhasePrefix,endpointClockAnchorPrefix,endpointStart,endpointEnd,endpointX,endpointY;
        }
        [Serializable] public sealed class CabinetRenderWitness {
            public CabinetWindow expected;public bool rawPassed,compiledPassed,beforeSeen,afterSeen,beforeFromPreInput;
            public float beforeAge,afterAge;public string beforeFrame,afterFrame;
        }
        [Serializable] public sealed class CabinetVisualReport {public string cabinetCoverageSHA256,windowSHA256;public List<CabinetRenderWitness> windows=new List<CabinetRenderWitness>();}
        [Serializable] public sealed class TurtleExpectation {
            public int actionIndex,actorId,row,direction,fromX,toX;public string sourceKind,sourceId,clockConvention;
            public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;
        }
        static Component[] clockCases;
        static ChapterTwoTurtle54ScreenObserver.FallSet motionCases;
        [Serializable] sealed class MotionGpuWitness {public string fixture;public int seed;public FallExpectation expected;public float age,x,y;}
        [Serializable] sealed class MotionGpuReport {public string sourceSHA256;public List<MotionGpuWitness> witnesses=new List<MotionGpuWitness>();}
        static MotionGpuReport motionGpu=new MotionGpuReport();
        public static CabinetFacts cabinetFacts;public static CabinetWindowSet cabinetWindows;
        public static Component activeComponent;
        static CabinetVisualReport cabinetGpu=new CabinetVisualReport();
        static CabinetWindow[] activeWindows=Array.Empty<CabinetWindow>();
        static readonly Dictionary<FallExpectation,Tuple<Track,Motion,BoardStep>> gapOwners=new Dictionary<FallExpectation,Tuple<Track,Motion,BoardStep>>();
        public static string Fixture(string name,int runSeed)=>name=="Natural"?"Natural_"+runSeed:name;
        public static string HashFile(string path)=>ProfileJson.Hash(File.ReadAllText(path));
        public static CabinetFacts ReadCabinetFacts(out CabinetWindowSet windows) {
            string path=Path.Combine(Native,"CabinetCoverage.json"),wp=Path.Combine(Native,"CabinetRenderWindows.json");
            var facts=JsonUtility.FromJson<CabinetFacts>(File.ReadAllText(path));windows=JsonUtility.FromJson<CabinetWindowSet>(File.ReadAllText(wp));
            if(facts.level!=54||windows.level!=54||facts.version!=1||windows.version!=1||facts.definitionSHA256!=HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L054.json"))||windows.definitionSHA256!=facts.definitionSHA256||windows.cabinetCoverageSHA256!=HashFile(path)||windows.groups==null||windows.windows!=windows.groups.Length)
                throw new InvalidOperationException("Fresh definition-bound cabinet facts and exact file-bound render windows required.");
            return facts;
        }
        public static void LoadClockCases(){clockCases=JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Native,"Coverage.json"))).cases.Concat(JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Native,"ComponentScenarios.json"))).cases).ToArray();motionCases=JsonUtility.FromJson<ChapterTwoTurtle54ScreenObserver.FallSet>(File.ReadAllText(Path.Combine(Native,"MotionCoverage.json")));
            if(motionCases.level!=54||motionCases.definitionSHA256!=HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L054.json")))throw new InvalidOperationException("Current definition-bound motion declarations required.");motionGpu=new MotionGpuReport{sourceSHA256=HashFile(Path.Combine(Native,"MotionCoverage.json"))};}
        static void LoadCabinetFacts(){cabinetFacts=ReadCabinetFacts(out cabinetWindows);LoadClockCases();cabinetGpu=new CabinetVisualReport{cabinetCoverageSHA256=HashFile(Path.Combine(Native,"CabinetCoverage.json")),windowSHA256=HashFile(Path.Combine(Native,"CabinetRenderWindows.json"))};}
        public static void ValidateTurtleClocks(TurnResult turn,List<BoardStep> queue,string name,int runSeed,int index,Action<bool,string> need) {
            var data=clockCases.Single(c=>c.name==Fixture(name,runSeed));var facts=(data.expectations??Array.Empty<TurtleExpectation>()).Where(e=>e.actionIndex==index).ToArray();
            need(turn.steps.Count(s=>s.turtleRoll!=null)==facts.Length,"Every exact raw Turtle activation requires one native clock fact.");
            foreach(var e in facts){
                var raw=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.actorId==e.actorId&&s.turtleRoll.sourceId==e.sourceId).ToArray();need(raw.Length==1,"Native actor/source identity must resolve once.");var roll=raw.Single().turtleRoll;
                need(roll.row==e.row&&roll.direction==e.direction&&roll.fromX==e.fromX&&roll.toX==e.toX&&roll.sourceKind==e.sourceKind&&e.clockConvention=="whole_turn","Exact Turtle row/direction/endpoints/source kind changed.");
                int owners=0;float prefix=0;
                for(int pi=0;pi<queue.Count;pi++){
                    var tracks=Tracks(queue[pi]).ToArray();foreach(var r in tracks.Where(t=>t.step.turtleRoll!=null&&t.step.turtleRoll.actorId==e.actorId&&t.step.turtleRoll.sourceId==e.sourceId)){
                        var contacts=tracks.Where(t=>t.step.kind==e.sourceKind&&(t.step.playbackTracks==null||t.step.playbackTracks.Count==0)).SelectMany(t=>t.step.obstacleContacts.Where(c=>c.activation=="turtle_trigger/"+e.sourceId&&t.step.before.pieces.Any(p=>p.id==e.actorId&&p.x==c.x&&p.y==c.y)).Select(c=>new{t,c})).ToArray();
                        need(contacts.Length==1,"Prepared Turtle source must match its own actor snapshot/contact.");var c=contacts.Single();owners++;
                        need(Math.Abs(prefix+r.start-e.rollTrackStart)<.0002f&&Math.Abs(prefix+c.t.start-e.sourceTrackStart)<.0002f&&Math.Abs(c.c.time-e.sourceContactLocalTime)<.0002f&&Math.Abs(prefix+BoardPlayback.TrackTime(Playback(c.t),c.c.time)-e.sourceContactGlobal)<.0002f,"Prepared Turtle four whole-turn clocks differ from native qualified fact.");
                    }prefix+=queue[pi].duration;
                }need(owners==1,"Exact Turtle activation has multiple or missing prepared owners.");
            }
        }
        public static CabinetFact[] FactsFor(CabinetFacts facts,string name,int runSeed,int index)=>facts.contacts.Where(e=>e.fixture==Fixture(name,runSeed)&&e.seed==runSeed&&e.actionIndex==index).ToArray();
        public static CabinetWindow[] WindowsFor(CabinetWindowSet windows,string name,int runSeed,int index)=>windows.groups.Where(e=>e.fixture==Fixture(name,runSeed)&&e.seed==runSeed&&e.actionIndex==index).ToArray();
        public static void ValidateRawCabinet(TurnResult turn,CabinetFact e,Action<bool,string> need) {
            need(e.clockConvention=="whole_turn"&&e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Cabinet fact lost exact raw source index/convention.");
            var s=turn.steps[e.rawStepIndex];var root=s.before.pieces.SingleOrDefault(p=>p.id==e.id);
            need(root!=null&&root.family=="cabinet"&&root.IsAnchor&&root.x==e.x&&root.y==e.y&&s.before.pieces.Count(p=>p.ownerId==e.id)==4,"Cabinet fact must own a four-cell root, not an arbitrary member.");
            var matches=s.damage.Where(d=>d.family=="cabinet"&&d.id==e.id&&d.x==e.x&&d.y==e.y&&d.activation==e.activation&&d.beforeHP==e.beforeHP&&d.afterHP==e.afterHP&&d.beforeColor==e.beforeColor&&d.afterColor==e.afterColor&&Math.Abs(d.time-e.localTime)<.0002f).ToArray();
            need(s.kind==e.sourceKind&&matches.Length==1&&e.lightDelta==(e.beforeHP==5?0:1)&&e.opening==(e.beforeHP==5)&&e.retired==(e.afterHP==0),"Cabinet exact stage/mask/source/light delta differs.");
            var chain=s.damage.Where(d=>d.id==e.id).ToArray();for(int i=0;i<chain.Length;i++)need(i==0?chain[i].beforeHP==root.hp&&chain[i].beforeColor==root.color:chain[i].beforeHP==chain[i-1].afterHP&&chain[i].beforeColor==chain[i-1].afterColor,"Cabinet source step broke its ordered shared stage chain.");
            var last=chain.Last();var after=s.after.pieces.Where(p=>p.ownerId==e.id).ToArray();
            need(after.Length==(last.afterHP==0?0:4)&&after.All(p=>p.hp==last.afterHP&&p.color==last.afterColor),"Shared snapshot must contain the final contact state, not every intermediate damage state.");
        }
        public static void ValidateNoHit(TurnResult turn,CabinetNoHit e,Action<bool,string> need) {
            need(e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"No-hit cabinet source index missing.");var s=turn.steps[e.rawStepIndex];var b=s.before.pieces.Where(p=>p.ownerId==e.id).ToArray();var a=s.after.pieces.Where(p=>p.ownerId==e.id).ToArray();
            need(s.kind==e.sourceKind&&b.Length==4&&a.Length==4&&b.Any(p=>p.id==e.id&&p.IsAnchor&&p.x==e.x&&p.y==e.y)&&b.All(p=>p.hp==e.hp&&p.color==e.color&&a.Any(q=>q.id==p.id&&q.x==p.x&&q.y==p.y&&q.hp==p.hp&&q.color==p.color))&&!s.damage.Any(d=>d.id==e.id)&&!s.removed.Any(r=>r.piece.id==e.id||r.piece.ownerId==e.id),"Wrong-color source altered the exact shared cabinet footprint.");
            need(e.sourceKind=="match"&&s.removed.Any(r=>r.piece.family=="gem"&&r.piece.color==e.matchColor),"No-hit color must be a real removed matching gem.");
        }
        public static void ValidateCompiledCabinet(List<BoardStep> queue,CabinetFact e,Action<bool,string> need) {
            int matches=0;float prefix=0;
            for(int pi=0;pi<queue.Count;pi++){
                foreach(var t in Tracks(queue[pi]).Where(t=>(t.step.playbackTracks==null||t.step.playbackTracks.Count==0)&&t.step.kind==e.sourceKind)){
                    int count=t.step.damage.Count(d=>d.family=="cabinet"&&d.id==e.id&&d.activation==e.activation&&d.beforeHP==e.beforeHP&&d.afterHP==e.afterHP&&d.beforeColor==e.beforeColor&&d.afterColor==e.afterColor&&Math.Abs(d.time-e.localTime)<.0002f);
                    if(count==0)continue;matches++;float start=prefix+t.start,contact=prefix+BoardPlayback.TrackTime(Playback(t),e.localTime);
                    need(count==1&&pi==e.phaseIndex&&Math.Abs(prefix-e.phasePrefix)<.0002f&&Math.Abs(start-e.sourceTrackStart)<.0002f&&Math.Abs(contact-e.contactGlobal)<.0002f&&Math.Abs(t.lead-e.sourceLead)<.0002f&&Math.Abs(t.holdAt-e.sourceHoldAt)<.0002f&&Math.Abs(t.holdFor-e.sourceHoldFor)<.0002f,"Cabinet exact compiled source/phase/contact/hold clock changed.");
                }prefix+=queue[pi].duration;
            }need(matches==1,"Cabinet requires exactly one actual prepared leaf source owner.");
        }
        public static void ValidateWindow(CabinetFacts facts,CabinetWindow w,List<BoardStep> queue,Action<bool,string> need) {
            need(w.clockConvention=="whole_turn"&&w.phaseIndex>=0&&w.phaseIndex<queue.Count,"Cabinet aggregate window lost its actual phase.");
            float prefix=queue.Take(w.phaseIndex).Sum(s=>s.duration);
            need(Math.Abs(prefix-w.phasePrefix)<.0002f&&Math.Abs(prefix+queue[w.phaseIndex].duration-w.phaseEnd)<.0002f,"Cabinet source phase/prefix/end changed.");
            void Observation(int phase,float declaredPrefix,float start,float end){
                need(phase>=-1&&phase<queue.Count&&end>start,"Cabinet observation needs an explicit positive phase or same-action idle interval.");float expected=phase<0?queue.Sum(s=>s.duration):queue.Take(phase).Sum(s=>s.duration);
                need(Math.Abs(expected-declaredPrefix)<.0002f&&start>=expected-.0002f&&(phase<0||end<=expected+queue[phase].duration+.0002f),"Cabinet observation window crosses its own prepared phase boundary.");
            }
            if(w.beforeWindowObservable)Observation(w.beforePhaseIndex,w.beforePhasePrefix,w.beforeStart,w.beforeEnd);if(w.afterWindowObservable)Observation(w.afterPhaseIndex,w.afterPhasePrefix,w.afterStart,w.afterEnd);
            need(!w.beforeRequired||w.beforePreInputAllowed||w.beforeWindowObservable,"Required cabinet BEFORE has no causal observable window.");need(!w.afterRequired||w.afterWindowObservable,"Required cabinet AFTER has no causal observable window.");
            var indices=w.contactIndices??Array.Empty<int>();
            if(w.noHit){need(indices.Length==0&&w.beforeHP==w.finalHP&&w.beforeColor==w.finalColor,"No-hit window cannot borrow changing contact facts.");return;}
            need(indices.Length>0&&indices.All(i=>i>=0&&i<facts.contacts.Length),"Cabinet group references invalid contact indices.");var c=indices.Select(i=>facts.contacts[i]).ToArray();
            need(c.All(e=>e.fixture==w.fixture&&e.seed==w.seed&&e.actionIndex==w.actionIndex&&e.phaseIndex==w.phaseIndex&&e.id==w.rootId&&e.x==w.x&&e.y==w.y)&&c.First().beforeHP==w.beforeHP&&c.First().beforeColor==w.beforeColor&&c.Last().afterHP==w.finalHP&&c.Last().afterColor==w.finalColor&&c.First().activation==w.firstActivation&&c.Last().activation==w.lastActivation,"Cabinet window borrowed another root/action/phase or intermediate state.");
            need(c.Select(e=>e.contactGlobal).SequenceEqual(c.OrderBy(e=>e.contactGlobal).Select(e=>e.contactGlobal))&&w.beforeEnd<c.First().contactGlobal&&w.afterStart>c.Last().contactGlobal,"Cabinet window crosses a contact boundary.");
        }
        public static bool CabinetState(IEnumerable<DrawSprite> all,int id,int x,int y,int hp,int mask,Action<bool,string> need) {
            var b=all.Where(d=>d.bank=="body"&&d.pieceId==id&&d.alpha>.1f).ToArray();var lamps=b.Where(d=>d.key=="cabinetLight431").ToArray();
            if(hp==0)return !b.Any(d=>d.key=="cabinetClosed431"||d.key=="cabinetFrame431"||d.key=="cabinetLight431");
            string key=hp==5?"cabinetClosed431":"cabinetFrame431";var frame=b.Where(d=>d.key==key).ToArray();if(frame.Length!=1)return false;
            need(Math.Abs(frame[0].x-x-.5f)<.001f&&Math.Abs(frame[0].y-y-.5f)<.001f&&frame[0].order==10&&frame[0].masked,"Cabinet root artwork must own its exact two-cell center and mask.");
            if(hp==5)return lamps.Length==0;
            if(lamps.Length!=BoardModel.CabinetLights431(mask)||lamps.Select(d=>d.atlas).Distinct().Count()!=lamps.Length)return false;
            foreach(var d in lamps){if(d.atlas<0||d.atlas>3||(mask&(1<<d.atlas))==0)return false;var tint=BoardPresentation.CabinetTint431(BoardModel.CabinetColor431(d.atlas));
                need(d.masked&&d.order==12&&Math.Abs(d.x-(x+.5f+(d.atlas%2==0?-.25f:.25f)))<.001f&&Math.Abs(d.y-(y+.5f+(d.atlas<2?.16f:-.38f)))<.001f&&Math.Abs(d.red-tint.r)<.001f&&Math.Abs(d.green-tint.g)<.001f&&Math.Abs(d.blue-tint.b)<.001f,"Cabinet colored slot geometry/tint does not match its root/mask bit.");}
            return true;
        }
        static void ValidateCabinetTurn(TurnResult turn,List<BoardStep> phases) {
            Action<bool,string> need=(ok,msg)=>Need(report,ok,msg);string fixture=Fixture(context,seed);need(cabinetFacts.declaredCases.Contains(fixture),"Cabinet zero-contact declaration absent.");var facts=FactsFor(cabinetFacts,context,seed,action);
            ValidateTurtleClocks(turn,phases,context,seed,action,need);
            need(turn.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"))==facts.Length,"Raw cabinet contact count differs from qualified facts.");
            foreach(var e in facts){ValidateRawCabinet(turn,e,need);ValidateCompiledCabinet(phases,e,need);report.cabinetContacts++;}
            foreach(var n in activeComponent?.cabinetNoHitExpectations??Array.Empty<CabinetNoHit>())if(n.actionIndex==action)ValidateNoHit(turn,n,need);
            activeWindows=WindowsFor(cabinetWindows,context,seed,action);foreach(var w in activeWindows)ValidateWindow(cabinetFacts,w,phases,need);
        }
        static void CheckCabinetRenders(List<BoardStep> phases,TurnResult turn) {
            var view=View();float at=0;foreach(var p in phases){view.Add(p,at);at+=p.duration;}
            foreach(var w in activeWindows){
                var witness=new CabinetRenderWitness{expected=w,rawPassed=true,compiledPassed=true};
                if(w.beforePreInputAllowed){var initial=View().Sample(null,turn.steps.First().before,0,0);Need(report,CabinetState(initial,w.rootId,w.x,w.y,w.beforeHP,w.beforeColor,(ok,msg)=>Need(report,ok,msg)),"Qualified initial root state is absent before input.");witness.beforeSeen=true;witness.beforeFromPreInput=true;}
                for(int side=0;side<2;side++){
                    if(side==0&&!w.beforeWindowObservable||side==1&&!w.afterWindowObservable)continue;
                    float begin=side==0?w.beforeStart:w.afterStart,end=side==0?w.beforeEnd:w.afterEnd;int hp=side==0?w.beforeHP:w.finalHP,mask=side==0?w.beforeColor:w.finalColor;
                    int observationPhase=side==0?w.beforePhaseIndex:w.afterPhaseIndex;float prefix=side==0?w.beforePhasePrefix:w.afterPhasePrefix;var phase=observationPhase<0?null:phases[observationPhase];var snapshot=phase==null?phases.Last().after:phase.before;
                    foreach(float global in new[]{begin+.0001f,(begin+end)*.5f,end-.0001f}){
                        var draws=view.Sample(phase,snapshot,global,prefix);Need(report,CabinetState(draws,w.rootId,w.x,w.y,hp,mask,(ok,msg)=>Need(report,ok,msg)),"Qualified cabinet aggregate render interval has incorrect state.");
                        foreach(var d in draws.Where(d=>d.pieceId==w.rootId&&d.bank=="body"))Need(report,bank.Get(d)!=null,"Approved cabinet sprite is missing from the real atlas bank.");report.cabinetRenderStates++;
                    }
                    float globalAge=(begin+end)*.5f;if(side==0){witness.beforeSeen=true;witness.beforeAge=globalAge;}else{witness.afterSeen=true;witness.afterAge=globalAge;Render(view,phase,globalAge,0,w.lastActivation,"Cabinet_"+w.rootId+"_P"+w.phaseIndex+"_Final",snapshot,prefix);}
                }if(w.finalHP==0)report.cabinetRetirements++;report.cabinetWindows++;cabinetGpu.windows.Add(witness);
                Need(report,(!w.beforeRequired||witness.beforeSeen)&&(!w.afterRequired||witness.afterSeen),"Mandatory cabinet aggregate GPU state was not shown.");
            }
        }
        public static Tuple<Track,Motion,BoardStep> FindFallOwner(List<BoardStep> queue,FallExpectation e,Action<bool,string> need) {
            need(e.clockConvention=="whole_turn"&&e.compiledLegs!=null&&e.compiledLegs.Count>0,"Dated fall needs explicit whole-turn path legs.");var matches=new List<Tuple<Track,Motion,BoardStep>>();float prefix=0;
            for(int pi=0;pi<queue.Count;pi++){
                if(pi==e.phaseIndex)foreach(var t in Tracks(queue[pi]))foreach(var m in t.step.motion.Where(m=>m.id==e.id&&m.spawned==e.spawned)){
                    var track=new Track{step=t.step,start=prefix+t.start,lead=t.lead,holdAt=t.holdAt,holdFor=t.holdFor};
                    if(Math.Abs(track.start-e.ownerTrackStart)>.0002f||Math.Abs(prefix-e.phasePrefix)>.0002f||Math.Abs(track.lead-e.motionLead)>.0002f)continue;
                    var legs=m.path??new List<FallLeg>{new FallLeg{fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,delay=m.delay,seconds=m.seconds}};
                    for(int first=0;first<legs.Count;first++)if(first+e.compiledLegs.Count<=legs.Count){bool same=true;for(int i=0;i<e.compiledLegs.Count;i++){var a=legs[first+i];var b=e.compiledLegs[i];same&=a.fromX==b.fromX&&a.fromY==b.fromY&&a.toX==b.toX&&a.toY==b.toY&&Math.Abs(BoardPlayback.TrackTime(Playback(track),a.delay)-b.start)<.0002f&&Math.Abs(BoardPlayback.TrackTime(Playback(track),a.delay+a.seconds)-b.end)<.0002f;}if(same)matches.Add(Tuple.Create(track,m,queue[pi]));}
                }prefix+=queue[pi].duration;
            }var gravity=matches.Where(m=>m.Item1.step.kind=="gravity").ToArray();if(gravity.Length>0)matches=gravity.ToList();need(matches.Count==1,"Dated fall needs one exact raw-step/phase/path owner.");return matches.Single();
        }
        static void ValidateGapTurn(TurnResult turn,List<BoardStep> phases) {
            gapOwners.Clear();foreach(var e in activeComponent?.gapBirthExpectations??Array.Empty<FallExpectation>())if(e.actionIndex==action){
                var raw=turn.steps[e.rawStepIndex];Need(report,e.family=="gem"&&e.spawned&&e.fromX==7&&e.fromY>=10&&e.toX==7&&e.toY<=1&&!raw.before.pieces.Any(p=>p.id==e.id)&&raw.motion.Any(m=>m.id==e.id&&m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY),"Gap witness must be a new identity from the actual top entry, not an internal birth.");
                gapOwners.Add(e,FindFallOwner(phases,e,(ok,msg)=>Need(report,ok,msg)));
            }
        }
        static void CheckDeclaredActorFalls(TurnResult turn,List<BoardStep> phases){
            var data=motionCases.cases.Single(c=>c.name==Fixture(context,seed));foreach(var e in data.motionExpectations.Where(e=>e.actionIndex==action)){
                var raw=turn.steps[e.rawStepIndex];var before=raw.before.pieces.SingleOrDefault(p=>p.id==e.id);var after=raw.after.pieces.SingleOrDefault(p=>p.id==e.id);
                Need(report,e.family=="millcart"&&!e.spawned&&before!=null&&after!=null&&before.family==e.family&&after.family==e.family&&before.hp==e.hpBefore&&after.hp==e.hpAfter&&raw.motion.Any(m=>m.id==e.id&&!m.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY),"Declared actor fall lost its same-ID/raw-step/HP geometry.");
                var owner=FindFallOwner(phases,e,(ok,msg)=>Need(report,ok,msg));var leg=e.compiledLegs.First(l=>l.end>l.start);float global=(leg.start+leg.end)*.5f,age=global-e.phasePrefix;
                TileFall.Position(owner.Item2,BoardPlayback.TrackAge(Playback(owner.Item1),global),out float x,out float y);var view=View();view.Add(owner.Item3,0);var body=Actor(view,owner.Item3,e.id,age);
                Need(report,body.key=="turtle_1"&&Math.Abs(body.angle)<.001f&&Math.Abs(body.x-x)<.015f&&Math.Abs(body.y-y)<.015f,"Declared dated actor fall selected another route or retained shell rotation.");
                motionGpu.witnesses.Add(new MotionGpuWitness{fixture=Fixture(context,seed),seed=seed,expected=e,age=age,x=body.x,y=body.y});Render(view,owner.Item3,age,e.id,"","DeclaredFall_"+e.id+"_Raw"+e.rawStepIndex);report.declaredActorMotions++;
            }
        }
        static void CheckGapRenders(BoardPresentation view,BoardStep phase,int phaseIndex) {
            foreach(var pair in gapOwners.Where(p=>p.Key.phaseIndex==phaseIndex)){
                var e=pair.Key;var owner=pair.Value;bool entry=false,lower=false;float entryAge=0,lowerAge=0;
                for(float global=e.motionStart;global<e.motionEnd;global+=1f/240){float local=BoardPlayback.TrackAge(Playback(owner.Item1),global);TileFall.Position(owner.Item2,local,out float x,out float y);
                    float age=global-e.phasePrefix;var d=view.Sample(phase,phase.before,age,0).SingleOrDefault(d=>d.pieceId==e.id&&d.bank=="body"&&d.alpha>.1f);if(d==null)continue;
                    Need(report,Math.Abs(d.x-x)<.015f&&Math.Abs(d.y-y)<.015f&&d.key==BoardPresentation.BodyKey(new Piece{family="gem",color=e.color})&&bank.Get(d)!=null,"Top-born gap body lost its own color/dated path/atlas.");
                    if(y>9.05f&&y<9.45f){entry=true;entryAge=age;}if(y>e.toY+.02f&&y<Math.Min(1.45f,e.toY+.9f)){lower=true;lowerAge=age;}
                }
                Need(report,entry&&lower,"Gap body needs positive top-entry and lower-active-cell render samples.");Render(view,phase,entryAge,0,"","Gap_"+e.id+"_TopEntry");Render(view,phase,lowerAge,0,"","Gap_"+e.id+"_LowerFall");report.gapBirths++;
            }
        }
        static void SaveCabinetGpu(){File.WriteAllText(Path.Combine(Output,"GPU","CabinetWitnesses.json"),JsonUtility.ToJson(cabinetGpu,true));File.WriteAllText(Path.Combine(Output,"GPU","MotionWitnesses.json"),JsonUtility.ToJson(motionGpu,true));}
    }

    public sealed partial class ChapterTwoTurtle54ScreenObserver {
        Proof.CabinetFacts cabinetFacts;Proof.CabinetWindowSet cabinetWindows;public Proof.Component currentComponent;
        readonly Proof.CabinetVisualReport cabinetReport=new Proof.CabinetVisualReport();
        readonly List<Proof.CabinetRenderWitness> actionCabinets=new List<Proof.CabinetRenderWitness>();
        Proof.CabinetFact[] actionFacts=Array.Empty<Proof.CabinetFact>();bool cabinetsCompiled;BoardStep[] preparedCabinetPhases=Array.Empty<BoardStep>();
        readonly Dictionary<int,Tuple<int,int,int,int>> beforeCabinets=new Dictionary<int,Tuple<int,int,int,int>>();
        public void LoadCabinetFacts(){cabinetFacts=Proof.ReadCabinetFacts(out cabinetWindows);Proof.LoadClockCases();cabinetReport.cabinetCoverageSHA256=Proof.HashFile(Path.Combine(Proof.Native,"CabinetCoverage.json"));cabinetReport.windowSHA256=Proof.HashFile(Path.Combine(Proof.Native,"CabinetRenderWindows.json"));}
        public bool CabinetComplete=>report.cabinetContacts==cabinetFacts.contacts.Length&&cabinetReport.windows.Count==cabinetWindows.groups.Length&&cabinetReport.windows.All(w=>w.rawPassed&&w.compiledPassed&&(!w.expected.beforeRequired||w.beforeSeen)&&(!w.expected.afterRequired||w.afterSeen))&&fallWitnesses.Where(w=>w.expected.spawned).All(w=>w.entrySeen&&(w.seenMoving||w.endpointSeen))&&fallWitnesses.Count(w=>w.expected.spawned)>=2;
        public bool CabinetActionPending=>accepted!=null&&(!cabinetsCompiled||actionCabinets.Any(w=>w.expected.afterRequired&&!w.afterSeen));
        public void BindGapFalls(Proof.Component c){var born=(c.gapBirthExpectations??Array.Empty<Proof.FallExpectation>()).Select(e=>new FallWitness{seed=c.seed,expected=e}).ToArray();activeFalls=activeFalls.Concat(born).ToArray();fallWitnesses.AddRange(born);}
        public void CabinetBeforeAction(){
            actionCabinets.Clear();cabinetsCompiled=false;preparedCabinetPhases=Array.Empty<BoardStep>();beforeCabinets.Clear();var presentation=(BoardPresentation)Presentation.GetValue(game);var all=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).ToArray();game.GetComponentsInChildren(false,sprites);
            foreach(var p in game.Model.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor))if(CabinetActualState(all,p.id,p.x,p.y,p.hp,p.color))beforeCabinets[p.id]=Tuple.Create(p.hp,p.color,p.x,p.y);
        }
        public void CabinetAccepted(TurnResult turn){
            actionFacts=Proof.FactsFor(cabinetFacts,context,(int)game.CurrentSeed,action);Need(cabinetFacts.declaredCases.Contains(Proof.Fixture(context,(int)game.CurrentSeed))&&turn.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"))==actionFacts.Length,"Actual54 cabinet raw contact/zero declaration differs.");
            foreach(var e in actionFacts){Proof.ValidateRawCabinet(turn,e,Need);report.cabinetContacts++;}
            foreach(var e in currentComponent?.cabinetNoHitExpectations??Array.Empty<Proof.CabinetNoHit>())if(e.actionIndex==action)Proof.ValidateNoHit(turn,e,Need);
            foreach(var w in Proof.WindowsFor(cabinetWindows,context,(int)game.CurrentSeed,action)){
                var witness=new Proof.CabinetRenderWitness{expected=w,rawPassed=true};
                if(w.beforePreInputAllowed&&beforeCabinets.TryGetValue(w.rootId,out var initial)&&initial.Item1==w.beforeHP&&initial.Item2==w.beforeColor&&initial.Item3==w.x&&initial.Item4==w.y){
                    Need(!actionFacts.Any(c=>c.id==w.rootId&&c.contactGlobal<w.beforeStart-.0002f),"Pre-input cabinet credit cannot cross an earlier same-root hit.");witness.beforeSeen=true;witness.beforeFromPreInput=true;witness.beforeAge=-1;
                }actionCabinets.Add(witness);cabinetReport.windows.Add(witness);
            }
        }
        public void BindCompiledCabinets(){
            if(cabinetsCompiled||game.VerificationStartupPending||accepted==null)return;var queue=(List<BoardStep>)typeof(GameplayScreen).GetField("queue",Proof.Hidden).GetValue(game);
            Proof.ValidateTurtleClocks(accepted,queue,context,(int)game.CurrentSeed,action,Need);
            foreach(var e in actionFacts)Proof.ValidateCompiledCabinet(queue,e,Need);foreach(var w in actionCabinets){Proof.ValidateWindow(cabinetFacts,w.expected,queue,Need);w.compiledPassed=true;}preparedCabinetPhases=queue.ToArray();cabinetsCompiled=true;
        }
        SpriteRenderer ActualCabinet(DrawSprite draw){
            var bank=(M46AtlasBank)typeof(GameplayScreen).GetField("bank",Proof.Hidden).GetValue(game);var sprite=bank.Get(draw);Need(sprite!=null,"Approved cabinet bank resource missing.");var point=(Vector3)Position.Invoke(game,new object[]{draw.x,draw.y});
            var found=sprites.Where(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sprite.rect==sprite.rect&&s.sortingOrder==draw.order&&Vector3.Distance(s.transform.localPosition,point)<.002f).ToArray();Need(found.Length==1,"Exact cabinet slot/root must own one actual SpriteRenderer.");var actual=found[0];
            Need(Math.Abs(actual.color.r-draw.red)<.015f&&Math.Abs(actual.color.g-draw.green)<.015f&&Math.Abs(actual.color.b-draw.blue)<.015f,"Actual cabinet light tint differs from its qualified slot.");return actual;
        }
        bool CabinetActuallyAbsent(int x,int y){
            var bank=(M46AtlasBank)typeof(GameplayScreen).GetField("bank",Proof.Hidden).GetValue(game);var origin=(Vector3)Position.Invoke(game,new object[]{(float)x,(float)y});var px=(Vector3)Position.Invoke(game,new object[]{x+1f,(float)y});var py=(Vector3)Position.Invoke(game,new object[]{(float)x,y+1f});
            foreach(string key in new[]{"cabinetClosed431","cabinetFrame431","cabinetLight431"}){var sprite=bank.Get(new DrawSprite{bank="body",key=key});Need(sprite!=null,"Retirement comparison cabinet texture missing.");
                foreach(var s in sprites.Where(s=>s.enabled&&s.color.a>.1f&&s.sprite&&s.sprite.texture==sprite.texture&&s.sprite.rect==sprite.rect&&s.sortingOrder==(key=="cabinetLight431"?12:10))){var delta=s.transform.localPosition-origin;float dx=Vector3.Dot(delta,px-origin)/(px-origin).sqrMagnitude,dy=Vector3.Dot(delta,py-origin)/(py-origin).sqrMagnitude;if(dx>-.02f&&dx<1.02f&&dy>-.02f&&dy<1.02f)return false;}
            }return true;
        }
        bool CabinetActualState(IEnumerable<DrawSprite> all,int id,int x,int y,int hp,int mask){
            if(!Proof.CabinetState(all,id,x,y,hp,mask,Need))return false;if(hp==0)return CabinetActuallyAbsent(x,y);
            foreach(var d in all.Where(d=>d.bank=="body"&&d.pieceId==id&&d.alpha>.1f&&(d.key=="cabinetClosed431"||d.key=="cabinetFrame431"||d.key=="cabinetLight431")))ActualCabinet(d);return true;
        }
        public void ObserveCabinets(BoardStep phase,float age,DrawSprite[] all){
            if(!cabinetsCompiled)return;int index=phase==null?-1:Array.FindIndex(preparedCabinetPhases,p=>ReferenceEquals(phase,p));if(phase!=null&&index<0)return;
            float prefix=index<0?preparedCabinetPhases.Take(Math.Max(0,preparedCabinetPhases.Length-1)).Sum(s=>s.duration):preparedCabinetPhases.Take(index).Sum(s=>s.duration);float whole=age+prefix;
            foreach(var witness in actionCabinets){var w=witness.expected;
                if(!witness.beforeSeen&&w.beforeWindowObservable&&index==w.beforePhaseIndex&&whole>=w.beforeStart&&whole<w.beforeEnd&&CabinetActualState(all,w.rootId,w.x,w.y,w.beforeHP,w.beforeColor)){witness.beforeSeen=true;witness.beforeAge=whole;witness.beforeFrame="Cabinet_"+w.rootId+"_P"+w.phaseIndex+"_Before";Queue(witness.beforeFrame,null,age,"cabinet_before");}
                if(!witness.afterSeen&&w.afterWindowObservable&&index==w.afterPhaseIndex&&whole>=w.afterStart&&whole<w.afterEnd&&CabinetActualState(all,w.rootId,w.x,w.y,w.finalHP,w.finalColor)){witness.afterSeen=true;witness.afterAge=whole;witness.afterFrame="Cabinet_"+w.rootId+"_P"+w.phaseIndex+"_Final";Queue(witness.afterFrame,null,age,w.finalHP==0?"cabinet_retired":"cabinet_final");report.cabinetRenderStates++;if(w.finalHP==0)report.cabinetRetirements++;}
            }
        }
        public void ObserveCabinetsIdle(){if(!cabinetsCompiled||game.Busy||preparedCabinetPhases.Length==0)return;game.GetComponentsInChildren(false,sprites);var presentation=(BoardPresentation)Presentation.GetValue(game);var all=((IEnumerable<DrawSprite>)Draws.GetValue(presentation)).ToArray();ObserveCabinets(null,game.VerificationPlaybackAge,all);foreach(var w in actionCabinets.Where(w=>w.expected.afterRequired&&!w.afterSeen))Need(game.VerificationPlaybackAge+preparedCabinetPhases.Take(preparedCabinetPhases.Length-1).Sum(s=>s.duration)<w.expected.afterEnd+.1f,"Same-action idle cabinet observation expired without its actual final root state.");}
        public void ValidateCabinetAction(){
            Need(cabinetsCompiled,"Actual cabinet preparation must be audited after prefix deferral.");foreach(var w in actionCabinets){Need(w.rawPassed&&w.compiledPassed&&(!w.expected.beforeRequired||w.beforeSeen)&&(!w.expected.afterRequired||w.afterSeen),"Aggregate cabinet window lacks its own required actual root/phase before/final renderer: "+w.expected.rootId+" phase"+w.expected.phaseIndex);report.cabinetWindows++;}
        }
        public void SaveCabinets(){File.WriteAllText(Path.Combine(ChapterTwoTurtle54ScreenCapture.Output,"CabinetWitnesses.json"),JsonUtility.ToJson(cabinetReport,true));}
    }
}
#endif
