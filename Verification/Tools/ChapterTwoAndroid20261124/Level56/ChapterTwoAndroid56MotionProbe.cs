#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEngine;
using Motion=HeartOfTheRain.M46.Motion;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroid56Probe {
        public TextAsset checkedMotion;
        [Serializable] public sealed class DatedLeg56 {public float fromX,fromY,toX,toY,start,end;}
        [Serializable] public sealed class DatedWitness56 {
            public string family,clockConvention,upperEntryBeforeFamily;public int actionIndex,rawStepIndex,id,color,power,hpBefore,hpAfter,phaseIndex,highestActive,upperEntryBeforeOwnerId;
            public float fromX,fromY,toX,toY,phasePrefix,ownerTrackStart,motionLead,motionHoldAt,motionHoldFor,motionStart,motionEnd,actualCompiledSpawnTop;
            public bool spawned,compiledSpawned,clipSpawn,crossesMaskGap;public DatedLeg56[] compiledLegs;
        }
        [Serializable] public sealed class MotionCase56 {public string name,motionSelection;public int seed;public bool component;public CampaignReplay route;public DatedWitness56[] motionExpectations,birthExpectations;}
        [Serializable] public sealed class MotionPacket56 {public int version,level;public string definitionSHA256,sourceManifestSHA256,coverageSHA256,componentScenariosSHA256,stageCoverageSHA256,currentReplaysSHA256;public MotionCase56[] cases;}
        [Serializable] public sealed class MotionAudit56 {
            public string fixture,execution,family,texture;public int seed,actionIndex,rawStepIndex,id,modelTurn,frame,upperEntryFrame,order;
            public float elapsed,x,y,expectedX,expectedY,upperEntryElapsed;public bool spawned,rawPassed,compiledPassed,seenMoving,seenUpperEntry,passed;
            [NonSerialized] public DatedWitness56 expected;[NonSerialized] public Motion ownerMotion;[NonSerialized] public SourceTrack ownerTrack;
        }
        public sealed partial class Result {
            public string motionCoverageSHA256;public int selectedGemMotionsRequired,selectedGemMotionsValidated,selectedPowerMotionsRequired,selectedPowerMotionsValidated,selectedBirthsRequired,selectedBirthsValidated;
            public List<MotionAudit56> motionWitnesses=new List<MotionAudit56>();
        }
        MotionPacket56 motionPacket;readonly List<MotionAudit56> actionMotions=new List<MotionAudit56>();
        public sealed class DatedOwner56 {public SourceTrack track;public Motion motion;public int phase;public float prefix;}
        static DatedLeg56[] DatedLegs56(Motion m,SourceTrack track,float prefix) {
            var legs=m.path??new List<FallLeg>{new FallLeg{fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,delay=m.delay,seconds=m.seconds}};
            return legs.Select(l=>new DatedLeg56{fromX=l.fromX,fromY=l.fromY,toX=l.toX,toY=l.toY,start=prefix+track.start+BoardPlayback.ClockTime(l.delay,track.lead,track.holdAt,track.holdFor),end=prefix+track.start+BoardPlayback.ClockTime(l.delay+l.seconds,track.lead,track.holdAt,track.holdFor)}).ToArray();
        }
        public static void ValidateDatedRaw56(LevelData level,TurnResult turn,DatedWitness56 e,Action<bool,string> check) {
            check(e.clockConvention=="whole_turn"&&(e.family=="gem"||e.family=="power")&&e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count&&e.compiledLegs!=null&&e.compiledLegs.Length>0&&e.motionEnd>e.motionStart,"Explicit bounded56 raw/date/family declaration required.");var raw=turn.steps[e.rawStepIndex];var before=raw.before.pieces.SingleOrDefault(p=>p.id==e.id);var after=raw.after.pieces.SingleOrDefault(p=>p.id==e.id);
            check(raw.kind=="gravity"&&after!=null&&after.family==e.family&&after.hp==e.hpAfter&&after.color==e.color&&after.power==e.power&&after.x==e.toX&&after.y==e.toY,"Same-ID exact raw family/color/power/HP/destination differs.");
            check(e.spawned?before==null&&e.hpBefore==0:before!=null&&before.family==e.family&&before.color==e.color&&before.power==e.power&&before.hp==e.hpBefore&&e.hpBefore==e.hpAfter&&before.x==e.fromX&&before.y==e.fromY,"Existing raw body and newly born body provenance cannot be conflated.");
            check(raw.motion.Count(m=>m.id==e.id&&m.spawned==e.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY)==1,"Bounded witness needs exactly one original raw leg.");
            if(e.spawned){int top=level.activeCells.Where(c=>c.x==e.fromX).Max(c=>c.y);var upper=raw.before.pieces.SingleOrDefault(p=>p.x==e.fromX&&p.y==top);check(e.family=="gem"&&e.fromX==e.toX&&e.fromY>=top+1&&e.highestActive==top&&level.spawnPoints.Any(c=>c.x==e.fromX&&c.y==top)&&e.upperEntryBeforeOwnerId==(upper?.id??0)&&e.upperEntryBeforeFamily==(upper?.family??""),"Birth actual highest-entry/source occupant provenance differs.");}
        }
        public static DatedOwner56 ResolveDatedOwner56(IList<BoardStep> queue,DatedWitness56 e,Action<bool,string> check) {
            var found=new List<DatedOwner56>();float prefix=0;for(int phase=0;phase<queue.Count;phase++){
                foreach(var track in SourceTracks(queue[phase]))foreach(var move in track.step.motion.Where(m=>m.id==e.id&&m.spawned==e.compiledSpawned)){
                    var actual=DatedLegs56(move,track,prefix);if(e.compiledLegs.All(l=>actual.Count(a=>a.fromX==l.fromX&&a.fromY==l.fromY&&a.toX==l.toX&&a.toY==l.toY&&CloseClock(a.start,l.start)&&CloseClock(a.end,l.end))==1))found.Add(new DatedOwner56{track=track,motion=move,phase=phase,prefix=prefix});
                }prefix+=queue[phase].duration;
            }
            var gravity=found.Where(o=>o.track.step.kind=="gravity").ToArray();if(gravity.Length>0)found=gravity.ToList();check(found.Count==1,"Each selected raw body needs one unique actual compiled leg owner.");var owner=found.Single();
            check(owner.phase==e.phaseIndex&&CloseClock(owner.prefix,e.phasePrefix)&&CloseClock(owner.prefix+owner.track.start,e.ownerTrackStart)&&CloseClock(owner.track.lead,e.motionLead)&&CloseClock(owner.track.holdAt,e.motionHoldAt)&&CloseClock(owner.track.holdFor,e.motionHoldFor)&&CloseClock(e.compiledLegs.First().start,e.motionStart)&&CloseClock(e.compiledLegs.Last().end,e.motionEnd)&&owner.motion.clipSpawn==e.clipSpawn&&CloseClock(owner.motion.spawnTop,e.actualCompiledSpawnTop),"Actual selected owner/start/lead/hold/path/clipping clocks differ from native.");return owner;
        }
        partial void InitializeMotionContracts(){Need(checkedMotion,"Native selected56 motion/birth packet required.");report.motionCoverageSHA256=ProfileJson.Hash(checkedMotion.text);motionPacket=JsonUtility.FromJson<MotionPacket56>(checkedMotion.text);Need(motionPacket!=null&&motionPacket.version==1&&motionPacket.level==56&&motionPacket.definitionSHA256==report.definitionSHA256&&motionPacket.sourceManifestSHA256==stagePacket.sourceManifestSHA256&&motionPacket.stageCoverageSHA256==report.stageCoverageSHA256&&motionPacket.currentReplaysSHA256==report.routesSHA256&&motionPacket.cases!=null&&motionPacket.cases.Select(c=>c.name).OrderBy(n=>n).SequenceEqual(cases.cases.Select(c=>c.name).OrderBy(n=>n)),"Exact56 motion/source/case epoch differs.");foreach(var c in motionPacket.cases){var expected=cases.cases.Single(v=>v.name==c.name);Need(c.seed==expected.route.seed&&c.component==expected.component&&JsonUtility.ToJson(c.route)==JsonUtility.ToJson(expected.route)&&c.motionSelection=="bounded_native_selected"&&c.motionExpectations!=null&&c.birthExpectations!=null&&c.motionExpectations.Length<=2&&c.birthExpectations.Length<=1&&c.motionExpectations.All(e=>!e.spawned)&&c.birthExpectations.All(e=>e.spawned),"Explicit positive/zero selected channels must match each exact native route.");}}
        partial void ResetMotionContracts(){report.motionWitnesses.Clear();report.selectedGemMotionsRequired=report.selectedGemMotionsValidated=report.selectedPowerMotionsRequired=report.selectedPowerMotionsValidated=report.selectedBirthsRequired=report.selectedBirthsValidated=0;}
        partial void BeginMotionCase(Case c){}
        partial void BeforeMotionAction(CampaignReplay route,int action){actionMotions.Clear();var c=motionPacket.cases.Single(c=>c.name==contractFixture&&c.seed==contractSeed);foreach(var e in c.motionExpectations.Concat(c.birthExpectations).Where(e=>e.actionIndex==action)){var a=new MotionAudit56{fixture=contractFixture,execution=contractExecution,seed=contractSeed,actionIndex=action,rawStepIndex=e.rawStepIndex,id=e.id,family=e.family,spawned=e.spawned,expected=e,modelTurn=game.Model.Turn+1};report.motionWitnesses.Add(a);actionMotions.Add(a);if(e.spawned)report.selectedBirthsRequired++;else if(e.family=="gem")report.selectedGemMotionsRequired++;else report.selectedPowerMotionsRequired++;}}
        partial void AcceptedMotion(TurnResult turn){foreach(var a in actionMotions){Need(a.modelTurn==game.Model.Turn,"Selected motion cannot borrow another action/turn.");ValidateDatedRaw56(game.Model.Level,turn,a.expected,Need);a.rawPassed=true;}}
        partial void StepStartedMotion(BoardStep step){foreach(var a in actionMotions.Where(a=>!a.compiledPassed)){var owner=ResolveDatedOwner56(contractQueue,a.expected,Need);a.ownerMotion=owner.motion;a.ownerTrack=owner.track;a.compiledPassed=true;}}
        Vector2 ActualCell56(Vector3 point){var origin=(Vector3)Position.Invoke(game,new object[]{0f,0f});var x=(Vector3)Position.Invoke(game,new object[]{1f,0f})-origin;var y=(Vector3)Position.Invoke(game,new object[]{0f,1f})-origin;float det=x.x*y.y-x.y*y.x;Need(Math.Abs(det)>.000001f,"Actual board basis is singular.");var d=point-origin;return new Vector2((d.x*y.y-d.y*y.x)/det,(x.x*d.y-x.y*d.x)/det);}
        SpriteRenderer ActualMovingBody56(DatedWitness56 e){var candidates=ActualDraws().Where(d=>d.pieceId==e.id&&d.alpha>.1f&&(e.family=="gem"?d.bank=="body"&&d.key=="tile"+e.color:d.bank=="originalPower"&&d.atlas==BoardPresentation.PowerAtlas(e.power))).ToArray();Need(candidates.Length<=1,"Duplicate actual moving body draw identity.");if(candidates.Length==0)return null;var d=candidates.Single();var sprite=Read<M46AtlasBank>("bank").Get(d);var point=(Vector3)Position.Invoke(game,new object[]{d.x,d.y});SpriteRenderer found=null;foreach(var r in Read<List<SpriteRenderer>>("pool"))if(r.enabled&&r.sprite&&r.sharedMaterial&&r.sharedMaterial.shader&&r.sharedMaterial.shader.isSupported&&r.color.a>.1f&&r.sprite.texture==sprite.texture&&r.sprite.rect==sprite.rect&&r.sortingOrder==d.order&&Vector3.Distance(r.transform.localPosition,point)<.002f){Need(found==null,"Selected draw maps to multiple actual SpriteRenderers.");found=r;}return found;}
        partial void ObserveMotion(){if(!automating||game.VerificationStartupPending||currentRawTurn==null)return;foreach(var a in actionMotions.Where(a=>a.compiledPassed&&!a.passed)){
            var e=a.expected;if(!ReferenceEquals(Read<List<BoardStep>>("queue"),contractQueue)||Read<int>("queueIndex")-1!=e.phaseIndex||!ReferenceEquals(Read<BoardStep>("current"),contractPhases[e.phaseIndex])||game.Model.Turn!=a.modelTurn)continue;float elapsed=game.VerificationPlaybackAge+e.phasePrefix;if(elapsed<e.motionStart||elapsed>=e.motionEnd)continue;float age=BoardPlayback.ClockAge(elapsed-e.ownerTrackStart,e.motionLead,e.motionHoldAt,e.motionHoldFor);if(!TileFall.Moving(a.ownerMotion,age))continue;
            var renderer=ActualMovingBody56(e);if(!renderer)continue;TileFall.Position(a.ownerMotion,age,out float x,out float y);var actual=ActualCell56(renderer.transform.localPosition);Need(Vector2.Distance(actual,new Vector2(x,y))<.03f,"Actual same-ID SpriteRenderer differs from its own exact dated fall path.");
            bool interior=Vector2.Distance(actual,new Vector2(e.fromX,e.fromY))>.01f&&Vector2.Distance(actual,new Vector2(e.toX,e.toY))>.01f;if(!interior)continue;a.seenMoving=true;a.frame=Time.frameCount;a.elapsed=elapsed;a.x=actual.x;a.y=actual.y;a.expectedX=x;a.expectedY=y;a.texture=renderer.sprite.texture.name;a.order=renderer.sortingOrder;
            // Same near-entry band executed by native56 ActualScreen; the former above-only strip was not a qualified obligation.
            if(e.spawned&&actual.y>e.highestActive-.45f&&actual.y<e.highestActive+.35f){a.seenUpperEntry=true;a.upperEntryFrame=Time.frameCount;a.upperEntryElapsed=elapsed;}
        }}
        partial void CheckMotionAction(){foreach(var a in actionMotions){Need(a.rawPassed&&a.compiledPassed&&a.seenMoving&&(!a.spawned||a.seenUpperEntry),"Selected exact dated body lacks its actual moving SpriteRenderer/top-entry sample: "+a.fixture+" A"+a.actionIndex+" raw"+a.rawStepIndex+" ID"+a.id);a.passed=true;if(a.spawned)report.selectedBirthsValidated++;else if(a.family=="gem")report.selectedGemMotionsValidated++;else report.selectedPowerMotionsValidated++;}}
        partial void CheckMotionCompletion(){int expectedGems=motionPacket.cases.Sum(c=>c.motionExpectations.Count(e=>e.family=="gem")),expectedPowers=motionPacket.cases.Sum(c=>c.motionExpectations.Count(e=>e.family=="power")),expectedBirths=motionPacket.cases.Sum(c=>c.birthExpectations.Length);Need(report.motionWitnesses.All(a=>a.passed)&&report.selectedGemMotionsRequired==expectedGems&&report.selectedGemMotionsValidated==expectedGems&&report.selectedPowerMotionsRequired==expectedPowers&&report.selectedPowerMotionsValidated==expectedPowers&&report.selectedBirthsRequired==expectedBirths&&report.selectedBirthsValidated==expectedBirths,"Every declared bounded motion/birth must pass exactly once; explicit zero channels are not invented positives.");}
    }
}
#endif
