#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroid56Probe {
        [Serializable] public sealed class SweepExpectedAction56 {public string fixture,checkpointSHA256,nativeRawPath,nativeRawSHA256;public int seed,actionIndex;}
        [Serializable] public sealed class SweepFile56 {public string name,sha256;public int bytes;}
        [Serializable] public sealed class SweepAction56 {
            public string fixture,before,after,checkpointSHA256,expectedCheckpointSHA256,rawFile,checkpointFile,actualRawSHA256,nativeRawSHA256,error="";
            public int seed,actionIndex;public uint randomBefore,randomAfter;public int nextIdBefore,nextIdAfter;public bool accepted,captured,checkpointRoundtrip,checkpointExact,rawUnchangedByCompile;
        }
        [Serializable] public sealed class SweepSource56 {
            public int sourceIndex,seed,actionIndex,rawStepIndex;public string fixture,kind,beforeSHA256,afterSHA256,eventSHA256,planSHA256;
            public bool captured,kindExact,beforeExact,afterExact,eventExact,nativeEventExact,originAndTriggerExact,compiledOwnerAndClocksExact,planPolicyApproved;
            public PlanDelta56 planComparison;
        }
        [Serializable] public sealed class SweepRawPlan56 {
            public int nativeIndex,sourceIndex,seed,actionIndex,rawStepIndex;public string fixture,actualPlanSHA256,nativePlanSHA256;public bool captured,policyApproved;public PlanDelta56 comparison;
        }
        [Serializable] public sealed class SweepReceipt56 {
            public int version=1,level=56,checks,uniqueCases,attemptedActions,actions,sources,declaredPlans,rawPlansAcrossAllSteps,coreFaults,unapprovedPlans,unapprovedDeclaredPlans;
            public string status="RUNNING_ANDROID_IL2CPP_MODEL_SIGNATURE_SWEEP",scope="Detached Android IL2CPP models/checkpoints only. No GameplayScreen command execution, actual renderer, input, profile/inventory mutation or rendered-suite pass.",runId,commandId,revision=Revision,definitionSHA256,routesSHA256,fixturesSHA256,stageCoverageSHA256,planCoverageSHA256,sourceManifestSHA256,nativeVerificationSHA256,nativeComponentControlsSHA256,liveBeforeSHA256,liveAfterSHA256;
            public bool liveStatePreserved,inventoryPreserved,complete;
            public string androidProjectionSHA256,androidProjectionReviewSHA256,validationMode;
            public List<string> errors=new List<string>();public List<SweepAction56> actionAudits=new List<SweepAction56>();public List<SweepSource56> sourceAudits=new List<SweepSource56>();public List<SweepFile56> files=new List<SweepFile56>();
            public List<SweepRawPlan56> rawPlanAudits=new List<SweepRawPlan56>();
        }
        public sealed partial class Result {
            public bool signatureSweepCompleted,signatureSweepCurrentPolicyPassed;
            public string signatureSweepDirectory,signatureSweepReceiptSHA256,signatureSweepManifestSHA256;
            public string fullTurnBridgeMismatchFile,fullTurnBridgeMismatchSHA256;
        }
        static void SweepCheck56(SweepReceipt56 r,bool good,string why){r.checks++;if(!good){r.coreFaults++;r.errors.Add(why);}}
        static void SweepWrite56(string folder,string name,string json,SweepReceipt56 r){File.WriteAllText(Path.Combine(folder,name),json);r.files.Add(new SweepFile56{name=name,sha256=ProfileJson.Hash(json),bytes=System.Text.Encoding.UTF8.GetByteCount(json)});}
        public static bool CanRunAfterSweep56(bool complete,bool currentPolicyPassed)=>complete&&currentPolicyPassed;
        public static bool SweepCollectionComplete56(SweepReceipt56 sweep,PlanPacket56 packet,CaseSet caseSet,StageBundle stage,Func<SweepFile56,bool> fileValid) {
            var expectedKeys=packet.sweepActions.Select(a=>a.fixture+"/"+a.seed+"/"+a.actionIndex).OrderBy(k=>k).ToArray();var capturedKeys=sweep.actionAudits.Where(a=>a.captured).Select(a=>a.fixture+"/"+a.seed+"/"+a.actionIndex).OrderBy(k=>k).ToArray();
            bool filesExact=sweep.files.Select(f=>f.name).Distinct().Count()==sweep.files.Count&&sweep.files.All(fileValid);
            bool allCaptures=sweep.actionAudits.Count==packet.sweepActions.Length&&sweep.actionAudits.All(a=>a.captured&&!string.IsNullOrEmpty(a.rawFile)&&!string.IsNullOrEmpty(a.checkpointFile)&&sweep.files.Count(f=>f.name==a.rawFile)==1&&sweep.files.Count(f=>f.name==a.checkpointFile)==1)&&sweep.files.Count==packet.sweepActions.Length*2;
            bool allSources=sweep.sourceAudits.Count==stage.sources.Length&&sweep.sourceAudits.All(s=>s.captured)&&sweep.sourceAudits.Select(s=>s.sourceIndex).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,stage.sources.Length))&&sweep.sourceAudits.Where(s=>stage.sources[s.sourceIndex].planSHA256.Length>0).Select(s=>s.sourceIndex).OrderBy(i=>i).SequenceEqual(packet.plans.Select(p=>p.sourceIndex).OrderBy(i=>i));
            bool allPlans=sweep.rawPlanAudits.Count==packet.rawPlans.Length&&sweep.rawPlanAudits.All(p=>p.captured)&&sweep.rawPlanAudits.Select(p=>p.nativeIndex).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,packet.rawPlans.Length));
            return sweep.uniqueCases==caseSet.cases.Length&&sweep.attemptedActions==packet.sweepActions.Length&&sweep.actions==packet.sweepActions.Length&&expectedKeys.SequenceEqual(capturedKeys)&&allCaptures&&filesExact&&allSources&&allPlans&&sweep.sources==stage.sources.Length&&sweep.declaredPlans==packet.plans.Length&&sweep.rawPlansAcrossAllSteps==packet.rawPlans.Length;
        }
        readonly Dictionary<string,string> approvedSweepTurns56=new Dictionary<string,string>();
        static string SweepTurnKey56(string fixture,int seed,int action)=>fixture+"/"+seed+"/"+action;
        public static PlanPacket56 RequireBoundSweepPlans56(PlanPacket56 packet,Action<bool,string> check){check(packet!=null&&packet.rawPlans!=null&&packet.rawPlans.All(p=>p.androidProjection56!=null),"The actual sweep must use the initialized packet with every immutable Android plan projection attached; freshly deserialized/unbound copies are forbidden.");return packet;}
        [Serializable] public sealed class SweepBridgeFailure56 {public string fixture,runId,commandId,actualSHA256,expectedSHA256,projectedSHA256,expectedSweepDirectory,actualRawTurnJson;public int seed,actionIndex;}
        void VerifyNormalSweepBridge56(TurnResult turn) {
            string actualJson=JsonUtility.ToJson(turn),actualSHA=ProfileJson.Hash(actualJson);bool good=approvedSweepTurns56.TryGetValue(SweepTurnKey56(contractFixture,contractSeed,contractAction),out string expected)&&actualSHA==expected;
            reviewedAndroidTurns56.TryGetValue(SweepTurnKey56(contractFixture,contractSeed,contractAction),out string projected);good=good&&actualSHA==projected;
            if(!good){string name="FullTurnSweepMismatch_"+report.runId+"_"+report.commandId+"_"+contractAction+".json";string json=JsonUtility.ToJson(new SweepBridgeFailure56{fixture=contractFixture,seed=contractSeed,actionIndex=contractAction,runId=report.runId,commandId=report.commandId,actualSHA256=actualSHA,expectedSHA256=expected,projectedSHA256=projected,expectedSweepDirectory=report.signatureSweepDirectory,actualRawTurnJson=actualJson},true);File.WriteAllText(At(name),json);report.fullTurnBridgeMismatchFile=name;report.fullTurnBridgeMismatchSHA256=ProfileJson.Hash(json);}
            Need(good,"Actual normal-handler full raw turn differs from the exact reviewed Android projection or same-build sweep.");report.fullTurnSweepBridgeValidated++;
        }
#if UNITY_EDITOR
        public static void CheckSweepCaptureRegression56(PlanPacket56 packet,CaseSet caseSet,StageBundle stage,Action<bool,string> check) {
            // Copied native identities exercise the collector predicate only;
            // these metadata controls make no actual capture/device claim.
            var r=new SweepReceipt56{uniqueCases=caseSet.cases.Length,attemptedActions=packet.sweepActions.Length,actions=packet.sweepActions.Length,sources=stage.sources.Length,declaredPlans=packet.plans.Length,rawPlansAcrossAllSteps=packet.rawPlans.Length};
            foreach(var a in packet.sweepActions){string raw="ActualTurn_"+a.fixture+"_A"+a.actionIndex+".json",cp="Checkpoint_"+a.fixture+"_A"+a.actionIndex+".json";r.actionAudits.Add(new SweepAction56{fixture=a.fixture,seed=a.seed,actionIndex=a.actionIndex,captured=true,rawFile=raw,checkpointFile=cp});r.files.Add(new SweepFile56{name=raw,sha256=a.nativeRawSHA256});r.files.Add(new SweepFile56{name=cp,sha256=a.checkpointSHA256});}
            for(int i=0;i<stage.sources.Length;i++)r.sourceAudits.Add(new SweepSource56{sourceIndex=i,captured=true});for(int i=0;i<packet.rawPlans.Length;i++)r.rawPlanAudits.Add(new SweepRawPlan56{nativeIndex=i,captured=true});
            check(SweepCollectionComplete56(r,packet,caseSet,stage,_=>true),"Complete copied native collector metadata must satisfy the positive predicate.");r.actionAudits[0].captured=false;r.actions--;bool complete=SweepCollectionComplete56(r,packet,caseSet,stage,_=>true);check(!complete&&!CanRunAfterSweep56(complete,true),"A capture exception/missing raw+CP pair must remain incomplete and block the rendered run even after all actions were attempted.");
        }
#endif
        bool SweepCompiledSource56(List<BoardStep> queue,BoardStep raw,StageSource e,int index) {
            var found=new List<(SourceTrack owner,int phase,float prefix)>();float prefix=0;
            for(int phase=0;phase<queue.Count;phase++) {
                foreach(var owner in SourceTracks(queue[phase]).Where(t=>t.step.kind==raw.kind&&StageHash(t.step.before)==StageHash(raw.before)&&StageHash(t.step.after)==StageHash(raw.after)&&PlanHash(t.step)==PlanHash(raw)&&TableHash(t.step)==TableHash(raw)))found.Add((owner,phase,prefix));prefix+=queue[phase].duration;
            }
            if(found.Count!=1)return false;var m=found[0];
            if(m.phase!=e.phaseIndex||!CloseClock(m.prefix,e.phasePrefix)||!CloseClock(m.prefix+m.owner.start,e.trackStart)||!CloseClock(m.owner.lead,e.lead)||!CloseClock(m.owner.holdAt,e.holdAt)||!CloseClock(m.owner.holdFor,e.holdFor))return false;
            return stagePacket.damageFacts.Where(d=>d.sourceIndex==index).All(d=>CloseClock(m.prefix+SourceTime(m.owner,d.localTime),d.contactGlobal))&&stagePacket.floorFacts.Where(f=>f.sourceIndex==index).All(f=>CloseClock(m.prefix+SourceTime(m.owner,f.localTime),f.contactGlobal));
        }
        IEnumerator SignatureSweep56() {
            Need(!automating&&!game.Busy&&game.Model!=null,"Detached sweep requires an idle live game and no automation.");
            var packet=RequireBoundSweepPlans56(nativePlans56,Need);Need(packet.sweepActions!=null&&packet.sweepActions.Length==cases.cases.Sum(c=>c.route.actions.Length)&&packet.routesSHA256==report.routesSHA256&&packet.fixturesSHA256==report.fixturesSHA256,"Exact native77-action checkpoint/route ledger required for sweep.");
            string name="SignatureSweep_"+report.runId+"_"+report.commandId,folder=At(name);Need(!Directory.Exists(folder),"Fresh immutable sweep directory required.");Directory.CreateDirectory(folder);
            string liveBefore=JsonUtility.ToJson(game.Model.Checkpoint());var stock=Read<BoosterInventory>("inventory");int[] inventoryBefore={stock.hammer,stock.axe,stock.ram,stock.atlas};
            var sweep=new SweepReceipt56{runId=report.runId,commandId=report.commandId,definitionSHA256=report.definitionSHA256,routesSHA256=report.routesSHA256,fixturesSHA256=report.fixturesSHA256,stageCoverageSHA256=report.stageCoverageSHA256,planCoverageSHA256=report.planCoverageSHA256,sourceManifestSHA256=stagePacket.sourceManifestSHA256,nativeVerificationSHA256=packet.verificationSHA256,nativeComponentControlsSHA256=packet.componentControlsSHA256,liveBeforeSHA256=ProfileJson.Hash(liveBefore),androidProjectionSHA256=report.androidProjectionSHA256,androidProjectionReviewSHA256=report.androidProjectionReviewSHA256,validationMode=report.signatureValidationMode};
            report.status="RUNNING_ANDROID_IL2CPP_MODEL_SIGNATURE_SWEEP";Save();
            try {
                foreach(var c in cases.cases) {
                    // Always deserialize a fresh definition and a new detached model.
                    string definition=c.component?c.definitionJson:authoredDefinition.text;var level=JsonUtility.FromJson<LevelData>(definition);
                    SweepCheck56(sweep,ProfileJson.Hash(definition)==(c.component?c.definitionSHA256:report.definitionSHA256),c.name+" definition SHA differs");
                    var model=string.IsNullOrEmpty(c.initialCheckpointJson)?new BoardModel(level,(uint)c.seed):BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));
                    if(!string.IsNullOrEmpty(c.initialCheckpointJson))SweepCheck56(sweep,ProfileJson.Hash(c.initialCheckpointJson)==c.initialCheckpointSHA256&&JsonUtility.ToJson(model.Checkpoint())==c.initialCheckpointJson,c.name+" initial checkpoint/RNG differs");
                    for(int action=0;action<c.route.actions.Length;action++) {
                        var move=c.route.actions[action];var expected=packet.sweepActions.Single(x=>x.fixture==c.name&&x.seed==c.seed&&x.actionIndex==action);string key=c.name+"/A"+action;
                        var a=new SweepAction56{fixture=c.name,seed=c.seed,actionIndex=action,expectedCheckpointSHA256=expected.checkpointSHA256,nativeRawSHA256=expected.nativeRawSHA256};sweep.actionAudits.Add(a);
                        TurnResult turn=null;List<BoardStep> queue=null;
                        try {
                            string before=JsonUtility.ToJson(model.Checkpoint());model=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(before));a.checkpointRoundtrip=JsonUtility.ToJson(model.Checkpoint())==before;var beforeCP=model.Checkpoint();a.randomBefore=beforeCP.random;a.nextIdBefore=beforeCP.nextId;a.before=CampaignReplayRules.Fingerprint(model);
                            SweepCheck56(sweep,a.checkpointRoundtrip&&a.before==move.before,key+" before checkpoint/RNG/fingerprint differs");
                            turn=move.kind=="tap"?model.Tap(move.ax,move.ay):move.kind=="swap"?model.Swap(move.ax,move.ay,move.bx,move.by):null;
                            a.accepted=turn!=null&&turn.accepted;SweepCheck56(sweep,a.accepted,key+" rejected");if(turn==null)continue;
                            string actualRaw=JsonUtility.ToJson(turn);a.actualRawSHA256=ProfileJson.Hash(actualRaw);a.rawFile="ActualTurn_"+c.name+"_A"+action+".json";SweepWrite56(folder,a.rawFile,actualRaw,sweep);sweep.rawPlansAcrossAllSteps+=turn.steps.Count(s=>s.powerPlan!=null);SweepCheck56(sweep,reviewedAndroidTurns56.TryGetValue(SweepTurnKey56(c.name,c.seed,action),out string projectedTurn)&&a.actualRawSHA256==projectedTurn,key+" full actual Android turn differs from the immutable reviewed projection");
                            for(int rawIndex=0;rawIndex<turn.steps.Count;rawIndex++)if(turn.steps[rawIndex].powerPlan!=null) {
                                int nativeIndex=Array.FindIndex(packet.rawPlans,p=>p.fixture==c.name&&p.seed==c.seed&&p.actionIndex==action&&p.rawStepIndex==rawIndex);var pa=new SweepRawPlan56{nativeIndex=nativeIndex,sourceIndex=-1,fixture=c.name,seed=c.seed,actionIndex=action,rawStepIndex=rawIndex,actualPlanSHA256=PlanHash(turn.steps[rawIndex])};sweep.rawPlanAudits.Add(pa);
                                if(nativeIndex<0){SweepCheck56(sweep,false,key+" unexpected actual raw plan at"+rawIndex);sweep.unapprovedPlans++;continue;}
                                var native=packet.rawPlans[nativeIndex];var expectedPlan=JsonUtility.FromJson<ReviewPlan>(native.rawPlanJson);SweepCheck56(sweep,StageHash(expectedPlan)==native.nativePlanSHA256,key+" full native raw plan token/SHA differs");var source=new StageSource{planSHA256=native.nativePlanSHA256,nativePlan56=expectedPlan,androidProjection56=native.androidProjection56==null?null:new ProjectionSource56{androidPlanSHA256=native.androidProjection56.androidPlanSHA256}};pa.sourceIndex=native.sourceIndex;pa.nativePlanSHA256=native.nativePlanSHA256;pa.policyApproved=PlanSignature56(turn.steps[rawIndex].powerPlan,source,out var comparison);pa.comparison=comparison;pa.captured=true;if(!pa.policyApproved)sweep.unapprovedPlans++;
                            }
                            model.Validate();a.after=CampaignReplayRules.Fingerprint(model);string checkpoint=JsonUtility.ToJson(model.Checkpoint());var cp=model.Checkpoint();a.randomAfter=cp.random;a.nextIdAfter=cp.nextId;a.checkpointSHA256=ProfileJson.Hash(checkpoint);a.checkpointExact=a.checkpointSHA256==expected.checkpointSHA256;
                            SweepCheck56(sweep,a.after==move.after&&a.checkpointExact,key+" after fingerprint/full checkpoint/RNG differs");a.checkpointFile="Checkpoint_"+c.name+"_A"+action+".json";SweepWrite56(folder,a.checkpointFile,checkpoint,sweep);a.captured=true;sweep.actions++;
                            try{queue=BoardPlayback.Build(turn.steps,level);}catch(Exception error){a.error=error.ToString();SweepCheck56(sweep,false,key+" compile: "+error.Message);}
                            a.rawUnchangedByCompile=JsonUtility.ToJson(turn)==actualRaw;SweepCheck56(sweep,a.rawUnchangedByCompile&&JsonUtility.ToJson(model.Checkpoint())==checkpoint,key+" compilation changed raw/model/RNG");
                            foreach(int index in Enumerable.Range(0,stagePacket.sources.Length).Where(i=>stagePacket.sources[i].fixture==c.name&&stagePacket.sources[i].seed==c.seed&&stagePacket.sources[i].actionIndex==action)) {
                                var e=stagePacket.sources[index];var audit=new SweepSource56{sourceIndex=index,fixture=c.name,seed=c.seed,actionIndex=action,rawStepIndex=e.rawStepIndex};sweep.sourceAudits.Add(audit);sweep.sources++;
                                if(e.rawStepIndex<0||e.rawStepIndex>=turn.steps.Count){SweepCheck56(sweep,false,key+" raw ordinal missing");continue;}
                                var raw=turn.steps[e.rawStepIndex];audit.kind=raw.kind;audit.beforeSHA256=StageHash(raw.before);audit.afterSHA256=StageHash(raw.after);audit.eventSHA256=TableHash(raw);audit.planSHA256=PlanHash(raw);audit.kindExact=raw.kind==e.kind;audit.beforeExact=audit.beforeSHA256==e.beforeSHA256;audit.afterExact=audit.afterSHA256==e.afterSHA256;audit.nativeEventExact=audit.eventSHA256==e.eventSHA256;audit.eventExact=audit.eventSHA256==RequiredEventHash56(e);
                                audit.originAndTriggerExact=OriginId(raw)==e.sourceOriginId&&(raw.powerPlan==null?e.powerKind==-1:raw.powerPlan.kind==e.powerKind)&&raw.triggerOriginId==e.triggerOriginId&&CloseClock(raw.triggerTime,e.triggerTime);
                                SweepCheck56(sweep,audit.kindExact&&audit.beforeExact&&audit.afterExact&&audit.eventExact&&audit.originAndTriggerExact,key+" source"+index+" CORE signature differs");
                                audit.planPolicyApproved=PlanSignature56(raw.powerPlan,e,out var delta);audit.planComparison=delta;audit.captured=true;if(e.planSHA256.Length>0)sweep.declaredPlans++;if(!audit.planPolicyApproved)sweep.unapprovedDeclaredPlans++;
                                audit.compiledOwnerAndClocksExact=queue!=null&&SweepCompiledSource56(queue,raw,e,index);SweepCheck56(sweep,audit.compiledOwnerAndClocksExact,key+" source"+index+" actual raw/prepared owner/clock differs");
                            }
                        }catch(Exception error){a.error=error.ToString();SweepCheck56(sweep,false,key+" diagnostic exception: "+error.Message);}
                        finally{sweep.attemptedActions++;}
                        yield return null;
                    }
                    SweepCheck56(sweep,model.Status==c.route.expectedStatus,c.name+" terminal status differs");sweep.uniqueCases++;
                }
                sweep.complete=SweepCollectionComplete56(sweep,packet,cases,stagePacket,f=>File.Exists(Path.Combine(folder,f.name))&&ProfileJson.Hash(File.ReadAllText(Path.Combine(folder,f.name)))==f.sha256);
                SweepCheck56(sweep,sweep.complete,"Sweep exact case/action/source/plan identities and all raw+checkpoint captures incomplete");
            }finally {
                sweep.liveAfterSHA256=ProfileJson.Hash(JsonUtility.ToJson(game.Model.Checkpoint()));sweep.liveStatePreserved=sweep.liveAfterSHA256==sweep.liveBeforeSHA256;var current=Read<BoosterInventory>("inventory");sweep.inventoryPreserved=inventoryBefore.SequenceEqual(new[]{current.hammer,current.axe,current.ram,current.atlas});
                SweepCheck56(sweep,sweep.liveStatePreserved&&sweep.inventoryPreserved,"Detached sweep mutated live game checkpoint/RNG/inventory");
                sweep.status=!sweep.complete?"INCOMPLETE_ANDROID_IL2CPP_MODEL_SIGNATURE_SWEEP":sweep.coreFaults>0?"DIAGNOSTIC_COMPLETE_WITH_CORE_DIFFERENCES":sweep.unapprovedPlans>0||sweep.unapprovedDeclaredPlans>0?"DIAGNOSTIC_COMPLETE_WITH_UNAPPROVED_PLANS":"DIAGNOSTIC_COMPLETE_CURRENT_POLICY_PASS";
                string receipt=JsonUtility.ToJson(sweep,true);File.WriteAllText(Path.Combine(folder,"Receipt.json"),receipt);var files=sweep.files.Concat(new[]{new SweepFile56{name="Receipt.json",sha256=ProfileJson.Hash(receipt),bytes=System.Text.Encoding.UTF8.GetByteCount(receipt)}}).ToArray();string manifest=JsonUtility.ToJson(new SweepManifest56{runId=report.runId,commandId=report.commandId,files=files},true);File.WriteAllText(Path.Combine(folder,"Manifest.json"),manifest);
                report.signatureSweepDirectory=name;report.signatureSweepReceiptSHA256=ProfileJson.Hash(receipt);report.signatureSweepManifestSHA256=ProfileJson.Hash(manifest);report.signatureSweepCompleted=sweep.complete;report.signatureSweepCurrentPolicyPassed=sweep.complete&&sweep.coreFaults==0&&sweep.unapprovedPlans==0&&sweep.unapprovedDeclaredPlans==0;
                approvedSweepTurns56.Clear();if(report.signatureSweepCurrentPolicyPassed)foreach(var a in sweep.actionAudits)approvedSweepTurns56.Add(SweepTurnKey56(a.fixture,a.seed,a.actionIndex),a.actualRawSHA256);
                report.status=sweep.status;Save();
            }
        }
        [Serializable] public sealed class SweepManifest56 {public string runId,commandId;public SweepFile56[] files;}
    }
}
#endif
