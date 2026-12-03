#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroid56Probe {
        [Serializable] public sealed class StageBundle {
            public int version,level;public string definitionSHA256,sourceManifestSHA256;public string[] declaredCases;
            public StageSource[] sources;public StageDamage[] damageFacts;public StageFloor[] floorFacts;
        }
        [Serializable] public sealed class StageSource {
            public string fixture,kind,planSHA256,beforeSHA256,afterSHA256,eventSHA256,clockConvention;
            public int seed,actionIndex,rawStepIndex,sourceOriginId,powerKind,phaseIndex,triggerOriginId;
            public float phasePrefix,trackStart,lead,holdAt,holdFor,triggerTime;
            [NonSerialized] public ReviewPlan nativePlan56;
            [NonSerialized] public ProjectionSource56 androidProjection56;
        }
        [Serializable] public sealed class StageDamage {
            public int sourceIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP;
            public string family,activation;public float localTime,contactGlobal;
        }
        [Serializable] public sealed class StageFloor {
            public int sourceIndex,rawStepIndex,rawFloorIndex,x,y;public float localTime,contactGlobal;public bool earliestForCell;
        }
        [Serializable] public sealed class SourceAudit {
            public string fixture,execution,kind,beforeSHA256,afterSHA256,planSHA256;public int seed,actionIndex,rawStepIndex,sourceIndex,sourceOriginId,powerKind,phaseIndex,modelTurn;
            public float phasePrefix,trackStart,lead,holdAt,holdFor;public bool rawPassed,compiledPassed;
            public PlanDelta56 planComparison;
            public string nativeEventSHA256,actualEventSHA256,projectedEventSHA256;public bool eventProjectionExact;
        }
        [Serializable] public sealed class DamageAudit {
            public string fixture,execution,family,activation;public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP;
            public float localTime,contactGlobal;public bool rawPassed,compiledPassed;
        }
        [Serializable] public sealed class FloorAudit {
            public string fixture,execution;public int seed,actionIndex,rawStepIndex,rawFloorIndex,x,y;public float localTime,contactGlobal;public bool earliestForCell,rawPassed,compiledPassed;
        }
        public sealed partial class Result {
            public string stageCoverageSHA256;
            public string sourceSignatureDiagnosticFile,sourceSignatureDiagnosticSHA256,sourceSignatureDiagnosticWriteError;
            public int uniqueNativeSourceCount,uniqueNativeDamageFacts,uniqueNativeFloorFacts,sourceExecutionsValidated,damageExecutionsValidated,floorExecutionsValidated,compiledDiscoveryDeferrals;
            public List<SourceAudit> stageSources=new List<SourceAudit>();
            public List<DamageAudit> stageDamageFacts=new List<DamageAudit>();
            public List<FloorAudit> stageFloorFacts=new List<FloorAudit>();
        }
        public sealed class SourceTrack {
            public BoardStep step;public float start,lead,holdAt,holdFor;
        }
        StageBundle stagePacket;TurnResult currentRawTurn;string contractFixture,contractExecution;int contractAction=-1,contractSeed;bool preparedValidated;
        List<BoardStep> contractQueue;BoardStep[] contractPhases;readonly List<SourceAudit> actionSourceAudits=new List<SourceAudit>();
        readonly List<DamageAudit> actionDamageAudits=new List<DamageAudit>();readonly List<FloorAudit> actionFloorAudits=new List<FloorAudit>();
        static string StageHash(object value)=>ProfileJson.Hash(JsonUtility.ToJson(value));
        [Serializable] sealed class SourceTables {
            public List<Damage> damage;public List<Removed> removed;public List<FloorCover> floorChanges;public List<Piece> created;public List<GoalCollection> collections;
        }
        [Serializable] public sealed class SourceSignatureDiagnostic56 {
            public string runId,commandId,utc,fixture,execution,actualKind;
            public int seed,actionIndex,rawStepIndex,sourceIndex;
            public StageSource expected;
            public string actualBeforeSHA256,actualAfterSHA256,actualPlanSHA256,actualEventSHA256;
            public bool kindMatches,beforeMatches,afterMatches,planMatches,eventMatches;
            public string actualBeforeJson,actualAfterJson,actualPlanJson,actualOrderedEventsJson,actualRawSourceJson,actualRawTurnJson;
        }
        static string TableJson(BoardStep step)=>JsonUtility.ToJson(new SourceTables{damage=step.damage,removed=step.removed,floorChanges=step.floorChanges,created=step.created,collections=step.collections});
        static string TableHash(BoardStep step)=>ProfileJson.Hash(TableJson(step));
        public static string CapturedEventHash56(BoardStep step)=>TableHash(step);
        static string PlanHash(BoardStep step)=>step.powerPlan==null?"":StageHash(step.powerPlan);
        static bool CloseClock(float a,float b)=>!float.IsNaN(a)&&!float.IsInfinity(a)&&Math.Abs(a-b)<.0002f;
        static IEnumerable<SourceTrack> SourceTracks(BoardStep step,float start=0,float lead=0,float holdAt=0,float holdFor=0) {
            yield return new SourceTrack{step=step,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var child in step.playbackTracks??new List<PlaybackTrack>())
                foreach(var descendant in SourceTracks(child.step,start+BoardPlayback.ClockTime(child.start,lead,holdAt,holdFor),child.leadIn,child.holdAt,child.holdFor))yield return descendant;
        }
        static float SourceTime(SourceTrack owner,float local)=>owner.start+BoardPlayback.ClockTime(local,owner.lead,owner.holdAt,owner.holdFor);
        static int OriginId(BoardStep step) {
            if(step.powerPlan==null)return 0;
            var origin=step.before.pieces.SingleOrDefault(p=>p.x==step.powerPlan.originX&&p.y==step.powerPlan.originY&&p.family=="power");return origin==null?0:origin.id;
        }
        static bool SourceSignature(BoardStep candidate,BoardStep raw,StageSource expected) {
            // Worker preparation deep-copies DTOs. Compare complete ordered source
            // tables and immutable snapshots; duration legitimately changes.
            return candidate.kind==expected.kind&&StageHash(candidate.before)==expected.beforeSHA256&&StageHash(candidate.after)==expected.afterSHA256&&PlanSignature56(candidate.powerPlan,expected,out _)&&PlanHash(candidate)==PlanHash(raw)&&
                TableHash(candidate)==RequiredEventHash56(expected)&&TableHash(candidate)==TableHash(raw);
        }
        public static void ValidateStageRaw(LevelData level,TurnResult turn,StageBundle packet,string fixture,int seed,int action,Action<bool,string> check,Action<SourceSignatureDiagnostic56> signatureFailure=null) {
            check(turn!=null&&turn.accepted&&turn.steps!=null&&packet!=null,"Accepted56 raw turn and complete stage packet required.");
            var sourceIndices=Enumerable.Range(0,packet.sources.Length).Where(i=>packet.sources[i].fixture==fixture&&packet.sources[i].seed==seed&&packet.sources[i].actionIndex==action).ToArray();
            check(sourceIndices.Select(i=>packet.sources[i].rawStepIndex).Distinct().Count()==sourceIndices.Length,"Duplicate native raw-source declaration.");
            foreach(int index in sourceIndices) {
                var e=packet.sources[index];check(e.clockConvention=="whole_turn"&&e.rawStepIndex>=0&&e.rawStepIndex<turn.steps.Count,"Whole-turn56 source/raw ordinal required.");var raw=turn.steps[e.rawStepIndex];
                string beforeHash=StageHash(raw.before),afterHash=StageHash(raw.after),planHash=PlanHash(raw),eventHash=TableHash(raw);
                bool kindMatches=raw.kind==e.kind,beforeMatches=beforeHash==e.beforeSHA256,afterMatches=afterHash==e.afterSHA256,planMatches=PlanSignature56(raw.powerPlan,e,out _),eventMatches=eventHash==RequiredEventHash56(e);
                bool signatureMatches=kindMatches&&beforeMatches&&afterMatches&&planMatches&&eventMatches;
                if(!signatureMatches&&signatureFailure!=null)signatureFailure(new SourceSignatureDiagnostic56{
                    fixture=fixture,seed=seed,actionIndex=action,rawStepIndex=e.rawStepIndex,sourceIndex=index,expected=e,actualKind=raw.kind,
                    actualBeforeSHA256=beforeHash,actualAfterSHA256=afterHash,actualPlanSHA256=planHash,actualEventSHA256=eventHash,
                    kindMatches=kindMatches,beforeMatches=beforeMatches,afterMatches=afterMatches,planMatches=planMatches,eventMatches=eventMatches,
                    actualBeforeJson=JsonUtility.ToJson(raw.before),actualAfterJson=JsonUtility.ToJson(raw.after),actualPlanJson=raw.powerPlan==null?"":JsonUtility.ToJson(raw.powerPlan),
                    actualOrderedEventsJson=TableJson(raw),actualRawSourceJson=JsonUtility.ToJson(raw),actualRawTurnJson=JsonUtility.ToJson(turn)});
                check(signatureMatches,"Exact56 raw source kind/snapshot/plan/ordered events differ. source="+index+" fixture="+fixture+" action="+action+" raw="+e.rawStepIndex+" matches(kind,before,after,plan,event)="+kindMatches+","+beforeMatches+","+afterMatches+","+planMatches+","+eventMatches);
                check(OriginId(raw)==e.sourceOriginId&&(raw.powerPlan==null?e.powerKind==-1:e.powerKind==raw.powerPlan.kind)&&raw.triggerOriginId==e.triggerOriginId&&CloseClock(raw.triggerTime,e.triggerTime),"Actual plan-origin identity/kind or engine trigger differs.");
                var damages=packet.damageFacts.Where(d=>d.sourceIndex==index).ToArray();var floors=packet.floorFacts.Where(f=>f.sourceIndex==index).ToArray();
                check(damages.Select(d=>d.rawDamageIndex).Distinct().Count()==damages.Length&&floors.Select(f=>f.rawFloorIndex).Distinct().Count()==floors.Length,"Source event ordinals must be unique.");
                check(damages.Length==raw.damage.Count(d=>d.family=="emerald"||d.family=="violet")&&floors.Length==raw.floorChanges.Count,"Every actual56 stage damage/floor record must be declared once.");
                foreach(var d in damages) {
                    check(d.rawStepIndex==e.rawStepIndex&&d.rawDamageIndex>=0&&d.rawDamageIndex<raw.damage.Count,"Stage damage needs its exact raw ordinal.");var actual=raw.damage[d.rawDamageIndex];
                    check(actual.id==d.rootId&&actual.x==d.x&&actual.y==d.y&&actual.family==d.family&&actual.activation==d.activation&&actual.beforeHP==d.beforeHP&&actual.afterHP==d.afterHP&&actual.beforeCoverHP==d.beforeCoverHP&&actual.afterCoverHP==d.afterCoverHP&&CloseClock(actual.time,d.localTime),"Ordered56 damage identity/activation/height/casing/time differs.");
                    check(d.family=="emerald"||d.family=="violet","Unexpected obstacle family in56 stage packet.");
                    if(d.family=="emerald")check(d.beforeCoverHP>0?d.afterCoverHP==d.beforeCoverHP-1&&d.afterHP==d.beforeHP:d.beforeCoverHP==0&&d.afterCoverHP==0&&d.afterHP==d.beforeHP-1,"Casing damage must be separate from crystal height damage.");
                    if(d.family=="violet")check(d.beforeHP==d.afterHP+1&&d.beforeHP<=2&&d.afterHP>=0,"Flower/grass damage must remove one stage.");
                }
                foreach(var group in damages.GroupBy(d=>d.rootId)) {
                    var ordered=group.OrderBy(d=>d.rawDamageIndex).ToArray();var before=raw.before.pieces.Single(p=>p.id==group.Key&&p.IsAnchor);
                    check(before.hp==ordered[0].beforeHP&&before.coverHP==ordered[0].beforeCoverHP,"First ordered stage does not match source root.");
                    for(int n=1;n<ordered.Length;n++)check(ordered[n-1].afterHP==ordered[n].beforeHP&&ordered[n-1].afterCoverHP==ordered[n].beforeCoverHP,"Same-source root stage chain is discontinuous.");
                    var final=ordered.Last();var after=raw.after.pieces.SingleOrDefault(p=>p.id==group.Key);
                    check(final.afterHP==0?after==null:after!=null&&after.hp==final.afterHP&&after.coverHP==final.afterCoverHP,"Final source root snapshot differs from its LAST damage, not an intermediate stage.");
                    if(final.family=="emerald") {
                        var members=raw.after.pieces.Where(p=>p.ownerId==group.Key).ToArray();
                        check(members.Length==final.afterHP&&members.All(p=>p.family=="emerald"&&p.hp==final.afterHP&&p.coverHP==final.afterCoverHP&&p.color==3&&p.x==before.x)&&members.Select(p=>p.y).OrderBy(y=>y).SequenceEqual(Enumerable.Range(before.y,final.afterHP)),"Emerald members must share their root stage and shorten at the original upper end.");
                    }
                }
                check(damages.Select(d=>d.rootId+"/"+d.activation).Distinct().Count()==damages.Length,"One activation cannot damage the same shared root twice.");
                foreach(var f in floors) {
                    check(f.rawStepIndex==e.rawStepIndex&&f.rawFloorIndex>=0&&f.rawFloorIndex<raw.floorChanges.Count,"Floor change needs its exact raw ordinal.");var actual=raw.floorChanges[f.rawFloorIndex];
                    check(actual.x==f.x&&actual.y==f.y&&CloseClock(actual.time,f.localTime)&&level.activeCells.Any(c=>c.x==f.x&&c.y==f.y),"Floor change escaped its exact active cell/local time.");
                }
            }
            for(int rawIndex=0;rawIndex<turn.steps.Count;rawIndex++)if(turn.steps[rawIndex].damage.Any(d=>d.family=="emerald"||d.family=="violet")||turn.steps[rawIndex].floorChanges.Count>0)
                check(sourceIndices.Count(i=>packet.sources[i].rawStepIndex==rawIndex)==1,"An actual stage/floor source is missing from native declarations.");
        }
        public static void ValidateStageCompiled(IList<BoardStep> queue,TurnResult turn,StageBundle packet,string fixture,int seed,int action,Action<bool,string> check) {
            check(queue!=null&&queue.Count>0,"Actual full prepared56 queue required.");
            foreach(int index in Enumerable.Range(0,packet.sources.Length).Where(i=>packet.sources[i].fixture==fixture&&packet.sources[i].seed==seed&&packet.sources[i].actionIndex==action)) {
                var e=packet.sources[index];var raw=turn.steps[e.rawStepIndex];var matches=new List<(SourceTrack track,int phase,float prefix)>();float prefix=0;
                for(int phase=0;phase<queue.Count;phase++){foreach(var owner in SourceTracks(queue[phase]).Where(t=>SourceSignature(t.step,raw,e)))matches.Add((owner,phase,prefix));prefix+=queue[phase].duration;}
                check(matches.Count==1,"Exact56 source must have one prepared owner; no largest-plan, root-name or live-board fallback.");var match=matches.Single();
                check(match.phase==e.phaseIndex&&CloseClock(match.prefix,e.phasePrefix)&&CloseClock(match.prefix+match.track.start,e.trackStart)&&CloseClock(match.track.lead,e.lead)&&CloseClock(match.track.holdAt,e.holdAt)&&CloseClock(match.track.holdFor,e.holdFor),"Native56 owner phase/prefix/whole-turn start/lead/hold differs.");
                foreach(var d in packet.damageFacts.Where(d=>d.sourceIndex==index))check(CloseClock(match.prefix+SourceTime(match.track,d.localTime),d.contactGlobal),"Stage damage whole-turn contact clock differs.");
                foreach(var f in packet.floorFacts.Where(f=>f.sourceIndex==index))check(CloseClock(match.prefix+SourceTime(match.track,f.localTime),f.contactGlobal),"Floor change whole-turn contact clock differs.");
            }
            var actionFloors=packet.floorFacts.Where(f=>{var s=packet.sources[f.sourceIndex];return s.fixture==fixture&&s.seed==seed&&s.actionIndex==action;}).ToArray();
            foreach(var cell in actionFloors.GroupBy(f=>((long)f.x<<32)|(uint)f.y)) {
                var earliest=cell.OrderBy(f=>f.contactGlobal).First();foreach(var f in cell)check(f.earliestForCell==ReferenceEquals(f,earliest),"Floor earliest-per-cell flag differs from its qualified owner clocks and stable event order.");
            }
            // The actual M47 floor caller consumes top-level phase.floorChanges,
            // not the immutable raw leaf. Bind that rendered event table too.
            var renderedFloor=new Dictionary<long,float>();float floorPrefix=0;
            foreach(var phase in queue){foreach(var f in phase.floorChanges){long key=((long)f.x<<32)|(uint)f.y;float time=floorPrefix+f.time;if(!renderedFloor.TryGetValue(key,out float old)||time<old)renderedFloor[key]=time;}floorPrefix+=phase.duration;}
            var expectedFloor=actionFloors.Where(f=>f.earliestForCell).ToDictionary(f=>((long)f.x<<32)|(uint)f.y,f=>f.contactGlobal);
            check(renderedFloor.Keys.OrderBy(k=>k).SequenceEqual(expectedFloor.Keys.OrderBy(k=>k)),"Actual prepared floor caller has extra/missing cell events.");
            foreach(var f in expectedFloor)check(CloseClock(renderedFloor[f.Key],f.Value),"Actual top-level rendered floor event clock differs from its earliest native source event.");
        }
        partial void InitializeContracts() {
            Need(checkedStages,"Exact native56 StageCoverage is required.");report.stageCoverageSHA256=ProfileJson.Hash(checkedStages.text);stagePacket=JsonUtility.FromJson<StageBundle>(checkedStages.text);
            Need(stagePacket!=null&&stagePacket.version==1&&stagePacket.level==56&&stagePacket.definitionSHA256==report.definitionSHA256&&stagePacket.declaredCases!=null&&stagePacket.sources!=null&&stagePacket.damageFacts!=null&&stagePacket.floorFacts!=null,"Complete source-bound typed56 stage packet required.");
            Need(checkedPlans&&checkedProjection,"Full original native56 plan and reviewed Android projection payloads are required.");report.planCoverageSHA256=ProfileJson.Hash(checkedPlans.text);report.nativeDeclaredStagePlans=LoadPlanContracts56(stagePacket,report.stageCoverageSHA256,checkedPlans.text,Need);nativePlans56=JsonUtility.FromJson<PlanPacket56>(checkedPlans.text);report.nativeCompletePlans=report.allNativePlans=nativePlans56.rawPlans.Length;
            report.androidProjectionSHA256=ProfileJson.Hash(checkedProjection.text);report.androidProjectionReviewSHA256=AndroidProjectionReviewSHA56;report.signatureValidationMode=AndroidProjectionMode56?"ANDROID_REVIEWED_EXACT":"EDITOR_NATIVE";
            androidProjection56=LoadAndroidProjection56(stagePacket,nativePlans56,cases,checkedProjection.text,report.routesSHA256,report.fixturesSHA256,report.stageCoverageSHA256,ProfileJson.Hash(checkedWindows.text),ProfileJson.Hash(checkedMotion.text),report.planCoverageSHA256,Need);reviewedAndroidTurns56.Clear();foreach(var t in androidProjection56.turns)reviewedAndroidTurns56.Add(SweepTurnKey56(t.fixture,t.seed,t.actionIndex),t.androidRawSHA256);
            Need(stagePacket.declaredCases.OrderBy(n=>n).SequenceEqual(cases.cases.Select(c=>c.name).OrderBy(n=>n)),"Stage declarations and current native case identities differ.");
            Need(stagePacket.damageFacts.All(d=>d.sourceIndex>=0&&d.sourceIndex<stagePacket.sources.Length)&&stagePacket.floorFacts.All(f=>f.sourceIndex>=0&&f.sourceIndex<stagePacket.sources.Length),"Stage global source indices escaped the packet.");
            report.uniqueNativeSourceCount=stagePacket.sources.Length;report.uniqueNativeDamageFacts=stagePacket.damageFacts.Length;report.uniqueNativeFloorFacts=stagePacket.floorFacts.Length;InitializePhysicalContracts();
        }
        partial void ResetContracts(){report.spawnColumns.Clear();report.bedTransits.Clear();report.stageSources.Clear();report.stageDamageFacts.Clear();report.stageFloorFacts.Clear();report.sourceExecutionsValidated=report.damageExecutionsValidated=report.floorExecutionsValidated=report.compiledDiscoveryDeferrals=0;ResetPhysicalContracts();}
        partial void BeginContractCase(Case c){BeginPhysicalCase(c);}
        partial void BeforeContractAction(CampaignReplay route,int action){contractSeed=route.seed;contractAction=action;contractFixture=testingFixture?fixtureName:cases.cases.Single(c=>!c.component&&c.route.seed==route.seed).name;contractExecution=testingFixture?"Coverage_"+contractFixture:"Main_"+route.seed;currentRawTurn=null;preparedValidated=false;contractQueue=null;contractPhases=null;actionSourceAudits.Clear();actionDamageAudits.Clear();actionFloorAudits.Clear();BeforePhysicalAction(route,action);}
        partial void AcceptedContracts(TurnResult turn) {
            int firstTransit=report.bedTransits.Count;ValidateRefillBirths56(game.Model.Level,turn,Need,report.spawnColumns,report.bedTransits);foreach(var transit in report.bedTransits.Skip(firstTransit)){transit.fixture=automating?contractFixture:"Manual";transit.seed=(int)game.CurrentSeed;transit.actionIndex=automating?contractAction:-1;}
            if(!automating)return;VerifyNormalSweepBridge56(turn);currentRawTurn=turn;ValidateStageRaw(game.Model.Level,turn,stagePacket,contractFixture,contractSeed,contractAction,Need,CaptureSourceSignatureFailure);
            foreach(int index in Enumerable.Range(0,stagePacket.sources.Length).Where(i=>stagePacket.sources[i].fixture==contractFixture&&stagePacket.sources[i].seed==contractSeed&&stagePacket.sources[i].actionIndex==contractAction)) {
                var e=stagePacket.sources[index];PlanSignature56(turn.steps[e.rawStepIndex].powerPlan,e,out var planComparison);string actualEvent=TableHash(turn.steps[e.rawStepIndex]);var audit=new SourceAudit{fixture=contractFixture,execution=contractExecution,seed=contractSeed,actionIndex=contractAction,rawStepIndex=e.rawStepIndex,sourceIndex=index,kind=e.kind,sourceOriginId=e.sourceOriginId,powerKind=e.powerKind,phaseIndex=e.phaseIndex,phasePrefix=e.phasePrefix,trackStart=e.trackStart,lead=e.lead,holdAt=e.holdAt,holdFor=e.holdFor,beforeSHA256=e.beforeSHA256,afterSHA256=e.afterSHA256,planSHA256=e.planSHA256,planComparison=planComparison,nativeEventSHA256=e.eventSHA256,actualEventSHA256=actualEvent,projectedEventSHA256=RequiredEventHash56(e),eventProjectionExact=actualEvent==RequiredEventHash56(e),modelTurn=game.Model.Turn,rawPassed=true};report.stageSources.Add(audit);actionSourceAudits.Add(audit);
                foreach(var d in stagePacket.damageFacts.Where(d=>d.sourceIndex==index)){var a=new DamageAudit{fixture=contractFixture,execution=contractExecution,seed=contractSeed,actionIndex=contractAction,rawStepIndex=d.rawStepIndex,rawDamageIndex=d.rawDamageIndex,rootId=d.rootId,x=d.x,y=d.y,family=d.family,activation=d.activation,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeCoverHP=d.beforeCoverHP,afterCoverHP=d.afterCoverHP,localTime=d.localTime,contactGlobal=d.contactGlobal,rawPassed=true};report.stageDamageFacts.Add(a);actionDamageAudits.Add(a);}
                foreach(var f in stagePacket.floorFacts.Where(f=>f.sourceIndex==index)){var a=new FloorAudit{fixture=contractFixture,execution=contractExecution,seed=contractSeed,actionIndex=contractAction,rawStepIndex=f.rawStepIndex,rawFloorIndex=f.rawFloorIndex,x=f.x,y=f.y,localTime=f.localTime,contactGlobal=f.contactGlobal,earliestForCell=f.earliestForCell,rawPassed=true};report.stageFloorFacts.Add(a);actionFloorAudits.Add(a);}
            }
            AcceptedPhysical(turn);
        }
        void CaptureSourceSignatureFailure(SourceSignatureDiagnostic56 diagnostic) {
            // This runs only after an exact signature has already failed. Preserve
            // original serialization before the unchanged semantic gate throws.
            diagnostic.runId=report.runId;diagnostic.commandId=report.commandId;diagnostic.execution=contractExecution;diagnostic.utc=DateTime.UtcNow.ToString("o");
            string name="SourceSignatureFailure_"+report.runId+"_"+report.commandId+"_"+diagnostic.sourceIndex+".json";
            try{string json=JsonUtility.ToJson(diagnostic,true);File.WriteAllText(At(name),json);report.sourceSignatureDiagnosticFile=name;report.sourceSignatureDiagnosticSHA256=ProfileJson.Hash(json);}
            catch(Exception error){report.sourceSignatureDiagnosticWriteError=error.ToString();}
        }
        partial void StepStartedContracts(BoardStep step) {
            if(!automating||currentRawTurn==null)return;if(game.VerificationStartupPending){report.compiledDiscoveryDeferrals++;return;}
            if(!preparedValidated){contractQueue=Read<List<BoardStep>>("queue");contractPhases=contractQueue.ToArray();ValidateStageCompiled(contractQueue,currentRawTurn,stagePacket,contractFixture,contractSeed,contractAction,Need);preparedValidated=true;foreach(var a in actionSourceAudits)a.compiledPassed=true;foreach(var a in actionDamageAudits)a.compiledPassed=true;foreach(var a in actionFloorAudits)a.compiledPassed=true;}
            StepStartedPhysical(step);
        }
        partial void ObserveContracts(){ObservePhysical();}
        partial void CheckContractAction(){Need(currentRawTurn!=null&&preparedValidated&&actionSourceAudits.All(a=>a.rawPassed&&a.compiledPassed)&&actionDamageAudits.All(a=>a.rawPassed&&a.compiledPassed)&&actionFloorAudits.All(a=>a.rawPassed&&a.compiledPassed),"This actual56 action lacks its full raw/prepared stage proof.");report.sourceExecutionsValidated+=actionSourceAudits.Count;report.damageExecutionsValidated+=actionDamageAudits.Count;report.floorExecutionsValidated+=actionFloorAudits.Count;CheckPhysicalAction();}
        partial void CheckContractCompletion(){Need(report.stageSources.All(a=>a.rawPassed&&a.compiledPassed)&&report.sourceExecutionsValidated==report.stageSources.Count&&report.damageExecutionsValidated==report.stageDamageFacts.Count&&report.floorExecutionsValidated==report.stageFloorFacts.Count,"Individual stage/floor execution audit incomplete.");foreach(var c in cases.cases)foreach(var s in stagePacket.sources.Where(s=>s.fixture==c.name))Need(report.stageSources.Count(a=>a.execution==(c.component?"Coverage_"+c.name:"Main_"+s.seed)&&a.seed==s.seed&&a.actionIndex==s.actionIndex&&a.rawStepIndex==s.rawStepIndex)==1,"A native stage source lacks exactly one coverage execution.");CheckPhysicalCompletion();}
        partial void InitializePhysicalContracts();partial void ResetPhysicalContracts();partial void BeginPhysicalCase(Case c);partial void BeforePhysicalAction(CampaignReplay route,int action);partial void AcceptedPhysical(TurnResult turn);partial void StepStartedPhysical(BoardStep step);partial void ObservePhysical();partial void CheckPhysicalAction();partial void CheckPhysicalCompletion();
    }
}
#endif
