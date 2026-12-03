"""Exact source-bound projection of independently reviewed Android D captures."""
import argparse,hashlib,json,shutil
from pathlib import Path
ROOT=Path(__file__).resolve().parents[4]
REVIEW_SHA='7339ab599eca361d58068d9b4f87a235539671dd3dbb656b445e0e311c30f484'
sha=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest()
read=lambda p:json.loads(Path(p).read_text(encoding='utf-8-sig'))
def need(ok,why):
 if not ok:raise ValueError(why)
def main():
 a=argparse.ArgumentParser();a.add_argument('--output',required=True);a.add_argument('--archive',required=True);a.add_argument('--receipt',required=True);a.add_argument('--native-plans',required=True);args=a.parse_args()
 review_path=ROOT/'Verification/Campaign/Chapter2Draft/Level056DeviceReview/RootDeviceReview/Build056DSweepCausality.json';review=read(review_path);need(sha(review_path)==REVIEW_SHA and review['status']=='COMPLETE_READ_ONLY_CAUSAL_REVIEW','Final independent causal review must be exact')
 comparison_path=ROOT/review['comparisonPath'];comparison=read(comparison_path);need(sha(comparison_path)==review['comparisonSHA256'] and comparison['differenceCount']==5189 and comparison['classificationCounts']=={'float32_bits_differ':5189},'Complete reviewed difference table changed')
 d=ROOT/'Verification/Campaign/Chapter2Draft/ReferenceParity/Android/Build056D';device=ROOT/'Verification/Campaign/Chapter2Reference/Level56Review/Device/Build056D';sweep=next(device.glob('SignatureSweep_*'));r=read(sweep/'Receipt.json');manifest=read(sweep/'Manifest.json');identity=read(d/'ApkIdentity.json');native=read(d/'FrozenNativeInputs/StageCoverage.json');plans=read(args.native_plans)
 need(sha(sweep/'Receipt.json')==review['receiptSHA256']==comparison['receiptSHA256'] and sha(sweep/'Manifest.json')==comparison['manifestSHA256'],'Exact reviewed Android sweep required')
 need(r['complete'] and r['actions']==r['attemptedActions']==77 and r['sources']==190 and r['declaredPlans']==88 and r['rawPlansAcrossAllSteps']==109 and r['liveStatePreserved'] and r['inventoryPreserved'],'Complete detached captures/live preservation required')
 need(identity['sha256']==review['projectionAssessment']['referenceApkSHA256'] and identity['architecture']=='arm64-v8a' and identity['projectionEngine']=='6000.3.27f1','Qualified source Android ABI/engine/APK required')
 for f in manifest['files']:need(sha(sweep/f['name'])==f['sha256'],'Frozen D payload changed: '+f['name'])
 need(sha(args.native_plans)==comparison['planCoverageSHA256'] and plans['sourceManifestSHA256']==r['sourceManifestSHA256'],'Original native plan/cohort binding changed')
 need(sha(d/'FrozenNativeInputs/StageCoverage.json')==r['stageCoverageSHA256']==plans['stageCoverageSHA256'] and native['definitionSHA256']==r['definitionSHA256']==plans['definitionSHA256'] and native['sourceManifestSHA256']==r['sourceManifestSHA256'],'Native stage bytes/definition/source binding changed')
 sources=[]
 for x in r['sourceAudits']:
  e=native['sources'][x['sourceIndex']];need(x['kindExact'] and x['beforeExact'] and x['afterExact'] and x['originAndTriggerExact'] and x['compiledOwnerAndClocksExact'],'Native source identity/state/owner/clock mismatch is not projected')
  sources.append(dict(sourceIndex=x['sourceIndex'],fixture=x['fixture'],seed=x['seed'],actionIndex=x['actionIndex'],rawStepIndex=x['rawStepIndex'],kind=e['kind'],nativeBeforeSHA256=e['beforeSHA256'],nativeAfterSHA256=e['afterSHA256'],nativePlanSHA256=e['planSHA256'],nativeEventSHA256=e['eventSHA256'],androidPlanSHA256=x['planSHA256'],androidEventSHA256=x['eventSHA256']))
 actual_plans=[]
 for x in r['rawPlanAudits']:
  e=plans['rawPlans'][x['nativeIndex']];need(x['captured'] and (x['fixture'],x['seed'],x['actionIndex'],x['rawStepIndex'])==(e['fixture'],e['seed'],e['actionIndex'],e['rawStepIndex']) and x['nativePlanSHA256']==e['nativePlanSHA256'],'Every complete genuine plan needs exact native identity')
  actual_plans.append(dict(nativeIndex=x['nativeIndex'],sourceIndex=x['sourceIndex'],fixture=x['fixture'],seed=x['seed'],actionIndex=x['actionIndex'],rawStepIndex=x['rawStepIndex'],nativePlanSHA256=x['nativePlanSHA256'],androidPlanSHA256=x['actualPlanSHA256']))
 turns=[]
 for x in r['actionAudits']:
  e=next(e for e in plans['sweepActions'] if (e['fixture'],e['seed'],e['actionIndex'])==(x['fixture'],x['seed'],x['actionIndex']));need(x['accepted'] and x['captured'] and x['checkpointExact'] and x['checkpointRoundtrip'] and x['rawUnchangedByCompile'] and x['checkpointSHA256']==e['checkpointSHA256'],'Native CP/RNG/model state may not be projected')
  need(sha(sweep/x['rawFile'])==x['actualRawSHA256'] and sha(sweep/x['checkpointFile'])==e['checkpointSHA256'],'Full captured raw/checkpoint SHA changed')
  turns.append(dict(fixture=x['fixture'],seed=x['seed'],actionIndex=x['actionIndex'],nativeRawFileSHA256=e['nativeRawSHA256'],nativeCheckpointSHA256=e['checkpointSHA256'],androidRawSHA256=x['actualRawSHA256']))
 need(len(turns)==77 and len(actual_plans)==109 and len(sources)==190,'Exact reviewed cohort completeness required')
 packet=dict(version=1,level=56,policy='reviewed_android_exact_v1',reviewSHA256=REVIEW_SHA,comparisonSHA256=sha(comparison_path),referenceApkSHA256=identity['sha256'],referenceSweepReceiptSHA256=sha(sweep/'Receipt.json'),referenceSweepManifestSHA256=sha(sweep/'Manifest.json'),engine='6000.3.27f1',architecture='arm64-v8a',sourceManifestSHA256=r['sourceManifestSHA256'],definitionSHA256=r['definitionSHA256'],routesSHA256=r['routesSHA256'],fixturesSHA256=r['fixturesSHA256'],stageCoverageSHA256=r['stageCoverageSHA256'],stageWindowsSHA256=sha(d/'FrozenNativeInputs/StageRenderWindows.json'),motionCoverageSHA256=sha(d/'FrozenNativeInputs/MotionCoverage.json'),planCoverageSHA256=sha(args.native_plans),turns=turns,plans=actual_plans,sources=sources)
 output=Path(args.output).resolve();archive=Path(args.archive).resolve();receipt=Path(args.receipt).resolve()
 for p in (output,archive,receipt):need(p.drive.lower()=='e:','Only E: projection outputs allowed')
 need(not output.exists() and not receipt.exists(),'Preserve prior projection outputs');output.parent.mkdir(parents=True,exist_ok=True);output.write_text(json.dumps(packet,indent=2)+'\n',encoding='utf-8');archive.mkdir(parents=True,exist_ok=True)
 for name,path in [('CausalReview.json',review_path),('DifferenceComparison.json',comparison_path),('DSweepReceipt.json',sweep/'Receipt.json'),('DSweepManifest.json',sweep/'Manifest.json'),('DApkIdentity.json',d/'ApkIdentity.json'),('DDiagnosticEvidenceManifest.json',d/'DiagnosticEvidenceManifest.json')]:shutil.copy2(path,archive/name)
 # Preserve every reviewed source capture independently of mutable app files.
 for f in manifest['files']:shutil.copy2(sweep/f['name'],archive/f['name'])
 result=dict(status='PASS_EXACT_REVIEWED_ANDROID_PROJECTION_BINDING',scope='File/provenance projection only; native Editor checks and actual E sweep/rendered tests remain separate.',policy=packet['policy'],reviewSHA256=REVIEW_SHA,payloadSHA256=sha(output),turns=len(turns),allPlans=len(actual_plans),declaredPlans=88,sources=len(sources));receipt.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8');print(json.dumps(result))
if __name__=='__main__':main()
