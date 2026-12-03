"""Freeze only completed56 automated proof after host/recorders/transfers exit."""
import argparse,hashlib,json,math,re,shutil
from pathlib import Path
ROOT=Path(__file__).resolve().parents[4]
sha=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest()
read=lambda p:json.loads(Path(p).read_text(encoding='utf-8-sig'))
def need(value,why):
 if not value: raise ValueError(why)
def key_source(s): return (s['fixture'],s['seed'],s['actionIndex'],s['rawStepIndex'])
def main():
 a=argparse.ArgumentParser();a.add_argument('--build-label',default='Build056E');a.add_argument('--report',required=True);args=a.parse_args();need(re.fullmatch(r'Build056[A-Za-z0-9]+',args.build_label),'Exact fresh56 cohort label required')
 build=ROOT/'Verification/Campaign/Chapter2Draft/ReferenceParity/Android'/args.build_label;device=ROOT/'Verification/Campaign/Chapter2Reference/Level56Review/Device'/args.build_label;source=Path(args.report).resolve();need(source.parent==device.resolve() and source.name.startswith('Level56Device_'),'Use the immutable actual per-run command report, not a mutable mirror')
 r=read(source);need(r['revision']=='level56-emerald-flower-floor-v1' and r['currentLevel']==56 and r['package']=='com.hotr.chaptertwo20261123' and r['commandState']=='DONE' and r['status']=='PASS_LEVEL56_ANDROID_MANUAL_READY' and r['automationPassed'] and r['manualFresh'],'Terminal actual56 manual-ready run required')
 need(not r['error'] and all(r[k]==0 for k in ('errors','exceptions','assertionFailures','materialFaults','boundsFaults','reportWritesDuringCommand')),'Audited player faults present')
 need(r['firstOsTouchPassed'] and r['retryPassed'] and r['continueStayed56'] and r['turn']==0 and r['moves']==26 and r['emeralds']==8 and r['violets']==26 and r['floor']==74 and r['coveredFloor']==6 and r['worldEmeraldRoots']==8 and r['emeraldMemberCells']==44,'Exact authored fresh state/input/retry/Continue required')
 native=build/'FrozenNativeInputs'
 for field,name in (('definitionSHA256','C02_L056.json'),('routesSHA256','CurrentReplays.json'),('fixturesSHA256','CheckedCases.json'),('stageCoverageSHA256','StageCoverage.json'),('stageWindowsSHA256','StageRenderWindows.json'),('motionCoverageSHA256','MotionCoverage.json'),('planCoverageSHA256','StagePlanCoverage.json')):
  need(r[field]==sha(native/name),'Actual report must bind exact frozen input bytes: '+field)
 sweep_dir=device/r['signatureSweepDirectory'];sweep=read(sweep_dir/'Receipt.json');need(r['signatureSweepCompleted'] and r['signatureSweepCurrentPolicyPassed'] and sha(sweep_dir/'Receipt.json')==r['signatureSweepReceiptSHA256'] and sha(sweep_dir/'Manifest.json')==r['signatureSweepManifestSHA256'] and sweep['runId']==r['runId'] and sweep['complete'] and sweep['status']=='DIAGNOSTIC_COMPLETE_CURRENT_POLICY_PASS' and sweep['coreFaults']==sweep['unapprovedPlans']==sweep['unapprovedDeclaredPlans']==0 and sweep['liveStatePreserved'] and sweep['inventoryPreserved'],'Separate complete detached model sweep/current reviewed policy required')
 executed=device/'ExecutedAutomatedFreezer.py';this=Path(__file__).resolve();need(not executed.exists() or sha(executed)==sha(this),'Preserve the original as-run freezer epoch')
 if not executed.exists():shutil.copy2(this,executed)
 cases=read(native/'CheckedCases.json')['cases'];stage=read(native/'StageCoverage.json');windows=read(native/'StageRenderWindows.json');motion=read(native/'MotionCoverage.json');routes=read(native/'CurrentReplays.json')['runs']
 need(len({c['name'] for c in cases})==len(cases) and len([c for c in cases if not c['component']])==3,'Unique current native case identities required')
 need(r['uniqueNativeCases']==len(cases) and r['fixtureCases']==r['expectedFixtureCases']==len([c for c in cases if c['component']]) and len(r['fixtures'])==r['fixtureCases'] and len(r['routes'])==3,'Exactly3main clears and each component once required')
 for c in cases:
  case_execution=next((x for x in (r['fixtures'] if c['component'] else r['routes']) if x['fixture']==c['name']),None);need(case_execution is not None and case_execution['seed']==c['seed'] and case_execution['actions']==len(c['route']['actions']) and case_execution['status']==c['route']['expectedStatus'] and case_execution['opening']==c['route']['actions'][0]['before'] and case_execution['terminal']==c['route']['actions'][-1]['after'],'Each exact native case must complete once')
 need(r['mainActions']==sum(len(t['actions']) for t in routes) and r['fixtureActions']==sum(len(c['route']['actions']) for c in cases if c['component']),'No duplicate70-action natural coverage or omitted actions')
 need(r['sourceExecutionsValidated']==len(r['stageSources'])==len(stage['sources']) and {s['sourceIndex'] for s in r['stageSources']}==set(range(len(stage['sources']))) and all(s['rawPassed'] and s['compiledPassed'] for s in r['stageSources']),'Every source must pass once')
 plans=read(native/'StagePlanCoverage.json');projection=read(native/'AndroidProjection.json');policy='reviewed_android_exact_v1'
 need(plans['policy']=='native_rs_trail_and_guarded_beam_travel_v2' and r['planComparisonPolicy']==policy and r['signatureValidationMode']=='ANDROID_REVIEWED_EXACT' and not r['runtimeGeneralFloatToleranceUsed'] and r['androidProjectionSHA256']==sha(native/'AndroidProjection.json') and r['androidProjectionReviewSHA256']==projection['reviewSHA256']=='7339ab599eca361d58068d9b4f87a235539671dd3dbb656b445e0e311c30f484','Explicit native-control vs exact Android projection mode/provenance differs')
 need(r['nativeCompletePlans']==r['allNativePlans']==len(plans['rawPlans']) and r['nativeDeclaredStagePlans']==len(plans['plans'])==sum(bool(x['planSHA256']) for x in stage['sources']),'All109 native plans and88 declared stage plans must remain separate')
 for p in plans['rawPlans']:
  source_root=Path('Verification/Campaign/Chapter2Reference/Level56Review/Native');relative=Path(p['rawTurnPath']).relative_to(source_root);need(sha(build/'FrozenNativePlanInputs'/relative)==p['rawTurnSHA256'] and hashlib.sha256(p['rawPlanJson'].encode()).hexdigest()==p['rawPlanJsonSHA256'],'Original complete native raw plan/turn provenance differs')
 projected_sources={x['sourceIndex']:x for x in projection['sources']}
 for x in r['stageSources']:
  e=stage['sources'][x['sourceIndex']];d=x['planComparison'];q=projected_sources[x['sourceIndex']]
  need(d['policy']==policy and d['nativePlanSHA256']==e['planSHA256']==q['nativePlanSHA256'] and d['actualPlanSHA256']==d['projectedPlanSHA256']==d['comparisonPlanSHA256']==q['androidPlanSHA256'] and d['projectionExact'] and d['rawPlanHashExact']==(d['actualPlanSHA256']==e['planSHA256']),'Runtime must match only the exact projected plan, retaining original native hash honestly')
  need(x['nativeEventSHA256']==e['eventSHA256']==q['nativeEventSHA256'] and x['actualEventSHA256']==x['projectedEventSHA256']==q['androidEventSHA256'] and x['eventProjectionExact'],'Runtime must match only exact projected ordered events, retaining native event hash')
 projected_turns={(x['fixture'],x['seed'],x['actionIndex']):x for x in projection['turns']}
 for x in sweep['actionAudits']:
  q=projected_turns[(x['fixture'],x['seed'],x['actionIndex'])];need(x['captured'] and x['checkpointExact'] and x['actualRawSHA256']==q['androidRawSHA256'] and x['checkpointSHA256']==q['nativeCheckpointSHA256'] and sha(sweep_dir/x['rawFile'])==q['androidRawSHA256'] and sha(sweep_dir/x['checkpointFile'])==q['nativeCheckpointSHA256'],'Same-E Android sweep must reproduce reviewed whole raw values and native CP/RNG exactly')
 need(sweep['validationMode']=='ANDROID_REVIEWED_EXACT' and sweep['androidProjectionSHA256']==r['androidProjectionSHA256'],'Detached sweep mode/projection provenance differs')
 need(sweep['uniqueCases']==len(cases) and sweep['attemptedActions']==sweep['actions']==sum(len(c['route']['actions']) for c in cases) and sweep['sources']==len(stage['sources']) and sweep['declaredPlans']==len(plans['plans']) and sweep['rawPlansAcrossAllSteps']==len(sweep['rawPlanAudits'])==len(plans['rawPlans']) and all(p['captured'] and p['policyApproved'] for p in sweep['rawPlanAudits']),'Detached sweep raw109/declared88 and rendered suite counts must remain distinct and exact')
 need(r['fullTurnSweepBridgeValidated']==sum(len(c['route']['actions']) for c in cases) and r['renderedRunFrames']==r['frames']-r['renderedRunFrameBaseline'] and r['renderedRunChecks']==r['checks']-r['renderedRunCheckBaseline'],'Normal full raw-turn bridge and frozen rendered-run counter deltas differ')
 for table,actual,ordinal,counter in (('damageFacts','stageDamageFacts','rawDamageIndex','damageExecutionsValidated'),('floorFacts','stageFloorFacts','rawFloorIndex','floorExecutionsValidated')):
  expected={key_source(stage['sources'][f['sourceIndex']])+(f[ordinal],) for f in stage[table]};observed={key_source(f)+(f[ordinal],) for f in r[actual]};need(len(r[actual])==r[counter]==len(stage[table]) and observed==expected and all(f['rawPassed'] and f['compiledPassed'] for f in r[actual]),'Every ordered raw event must pass once: '+table)
 need(r['renderWindowsRequired']==r['renderWindowsValidated']==r['uniqueNativeWindows']==len(r['stageWindows'])==len(windows['windows']) and {w['index'] for w in r['stageWindows']}==set(range(len(windows['windows']))),'Exact aggregate window count/identity differs')
 need(r['renderBeforeRequired']==r['renderBeforeValidated']==sum(w['requiredBefore'] for w in windows['windows']) and r['renderAfterRequired']==r['renderAfterValidated']==sum(w['requiredAfter'] for w in windows['windows']),'Required actual before/after mesh witnesses incomplete')
 for w in r['stageWindows']:
  e=windows['windows'][w['index']];need((w['fixture'],w['seed'],w['actionIndex'],w['rootId'],w['family'])==(e['fixture'],e['seed'],e['actionIndex'],e['rootId'],e['family']) and w['rawPassed'] and w['compiledPassed'] and w['beforeSeen'] and w['afterSeen'] and e['afterStart']<=w['afterElapsed']<e['afterEnd'],'Actual own-action window proof differs')
 selected=[]
 for c in motion['cases']:
  selected.extend((c,e) for e in c['motionExpectations']+c['birthExpectations'])
 actual={(a['fixture'],a['seed'],a['actionIndex'],a['rawStepIndex'],a['id'],a['spawned']):a for a in r['motionWitnesses']}
 need(len(actual)==len(r['motionWitnesses'])==len(selected),'Exact bounded motion identity count differs')
 for c,e in selected:
  k=(c['name'],c['seed'],e['actionIndex'],e['rawStepIndex'],e['id'],e['spawned']);a=actual.get(k);need(a and a['rawPassed'] and a['compiledPassed'] and a['seenMoving'] and a['passed'] and (not e['spawned'] or a['seenUpperEntry']) and e['motionStart']<=a['elapsed']<e['motionEnd'] and abs(a['x']-a['expectedX'])<.03 and abs(a['y']-a['expectedY'])<.03,'Selected actual moving/top-entry body proof differs')
 for family,prefix in (('gem','selectedGemMotions'),('power','selectedPowerMotions'),('birth','selectedBirths')):
  count=sum(e['spawned'] if family=='birth' else not e['spawned'] and e['family']==family for c,e in selected);need(r[prefix+'Required']==r[prefix+'Validated']==count,'Dynamic selected-channel count differs')
 expected_videos={c['name'] for c in cases if c['recordVideo']};records=[read(p) for p in device.glob('*.record.json')]
 need(len(records)==len(expected_videos) and {v['fixture'] for v in records}==expected_videos==set(r['recordedFixtures']),'Exactly the current before-input recording set required')
 for v in records:
  need(v['runId']==r['runId'] and v['commandId']==r['commandId'] and v['revision']==r['revision'] and v['beforeInput'] and v['stoppedUtc'] and v['sha256']==sha(device/(v['name']+'.mp4')),'Stopped recording ownership/hash differs')
 identity=read(build/'ApkIdentity.json');need(identity['status']=='PASS_LEVEL56_APK_IDENTITY' and identity['versionCode']==17 and sha(identity['apk'])==identity['sha256'],'Actual code17 APK identity required')
 final=device/'FinalAutomatedReport.json';need(not final.exists(),'Never overwrite frozen terminal report');shutil.copy2(source,final)
 assessment={'status':'PASS_LEVEL56_DEFINED_AUTOMATED_ANDROID_COHORT','scope':'Current native-case identities, each natural clear and component executed once; exact model/raw/compiled and actual renderer mesh/SR contracts. Sparse stopped recordings remain independently reviewable. No claim that every individual intermediate damage stage had a physical photograph. No owner approval, physical-phone, human-balance, services or Level57 acceptance.',
 'executedFreezerSHA256':sha(executed),'reportSHA256':sha(final),'runId':r['runId'],'commandId':r['commandId'],'revision':r['revision'],'checks':r['renderedRunChecks'],'auditedFrames':r['renderedRunFrames'],'processLifetimeChecks':r['checks'],'processLifetimeFrames':r['frames'],'uniqueNativeCases':len(cases),'executions':len(cases),'mainClearActions':[x['actions'] for x in r['routes']],'stageSources':len(stage['sources']),'orderedDamageFacts':len(stage['damageFacts']),'floorFacts':len(stage['floorFacts']),'aggregateActualRenderWindows':len(windows['windows']),'selectedMovingBodies':len(selected),'stoppedRecordings':len(records),'bedTransitRawFacts':len(r['bedTransits']),'apkSHA256':identity['sha256'],'planComparisonPolicy':policy,'completeNativePlans':len(plans['rawPlans']),'stagePlanHashesDifferentFromNative':sum(not x['planComparison']['rawPlanHashExact'] for x in r['stageSources']),'stageEventHashesDifferentFromNative':sum(x['actualEventSHA256']!=x['nativeEventSHA256'] for x in r['stageSources']),'androidProjectionSHA256':r['androidProjectionSHA256'],'causalReviewSHA256':r['androidProjectionReviewSHA256'],'detachedModelSweepActions':sweep['actions'],'detachedAllRawPlans':sweep['rawPlansAcrossAllSteps'],'declaredSourcePlans':sweep['declaredPlans'],'normalRawTurnsBridged':r['fullTurnSweepBridgeValidated'],'detachedModelSweepIsRenderedRun':False}
 (build/'AndroidAssessment.json').write_text(json.dumps(assessment,indent=2)+'\n',encoding='utf-8')
 excluded={'PixelReview','IndependentOs','FinalManual','RootIndependentOs'};rows=[];manifest=build/'AutomatedEvidenceManifest.json';need(not manifest.exists(),'Never overwrite frozen automated manifest')
 for base in (build,device):
  for p in sorted(base.rglob('*')):
   if not p.is_file() or any(part in excluded for part in p.relative_to(base).parts) or p==manifest or p.name=='ChapterTwoAndroid.json':continue
   rows.append({'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p),'bytes':p.stat().st_size})
 rows.append({'path':str(Path(identity['apk']).resolve()),'external':True,'sha256':identity['sha256'],'bytes':Path(identity['apk']).stat().st_size})
 manifest.write_text(json.dumps({'status':'FROZEN_LEVEL56_AUTOMATED_EVIDENCE','scope':'Automated child proof only; mutable mirror and separate PixelReview/IndependentOs/FinalManual excluded.','files':rows},indent=2)+'\n',encoding='utf-8');print(json.dumps({'assessment':str(build/'AndroidAssessment.json'),'manifest':str(manifest),'manifestSHA256':sha(manifest),'bindings':len(rows),'reportSHA256':sha(final)},indent=2))
if __name__=='__main__': main()
