"""Bind complete native plan JSON to original raw files; no gameplay mutation."""
import argparse,hashlib,json,shutil
from pathlib import Path
ROOT=Path(__file__).resolve().parents[4]
POLICY='native_rs_trail_and_guarded_beam_travel_v2'
sha=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest()
read=lambda p:json.loads(Path(p).read_text(encoding='utf-8-sig'))
def need(value,message):
 if not value:raise ValueError(message)
def skip(text,i):
 while text[i].isspace():i+=1
 return i
decoder=json.JSONDecoder()
def member_span(text,start,name):
 i=skip(text,start);need(text[i]=='{','Object required');i+=1
 while True:
  i=skip(text,i);key,i=decoder.raw_decode(text,i);i=skip(text,i);need(text[i]==':','Member colon required');start=skip(text,i+1);_,end=decoder.raw_decode(text,start)
  if key==name:return start,end
  i=skip(text,end);need(text[i]==',','Required original member missing: '+name);i+=1
def item_span(text,start,index):
 i=skip(text,start);need(text[i]=='[','Array required');i+=1
 for n in range(index+1):
  start=skip(text,i);_,end=decoder.raw_decode(text,start)
  if n==index:return start,end
  i=skip(text,end);need(text[i]==',','Original raw ordinal missing');i+=1
def compact_tokens(text):
 out=[];quoted=False;escaped=False
 for c in text:
  if quoted:
   out.append(c)
   if escaped:escaped=False
   elif c=='\\':escaped=True
   elif c=='"':quoted=False
  elif c=='"':quoted=True;out.append(c)
  elif not c.isspace():out.append(c)
 return ''.join(out)
def main():
 a=argparse.ArgumentParser();a.add_argument('--native',required=True);a.add_argument('--cases',required=True);a.add_argument('--output',required=True);a.add_argument('--archive',required=True);a.add_argument('--receipt',required=True);args=a.parse_args()
 native=Path(args.native).resolve();output=Path(args.output).resolve();archive=Path(args.archive).resolve();receipt=Path(args.receipt).resolve()
 need(native==ROOT/'Verification/Campaign/Chapter2Reference/Level56Review/Native','Only qualified current56 native inputs allowed')
 for p in (output,archive,receipt):need(p.drive.lower()=='e:','Only E: outputs allowed')
 stage=read(native/'StageCoverage.json');cases={c['name']:c for c in read(args.cases)['cases']};plans=[];raw_files={};cache={}
 for index,s in enumerate(stage['sources']):
  if not s['planSHA256']:continue
  case=cases[s['fixture']];relative=Path('ComponentTurns' if case['component'] else 'RawTurns')/(s['fixture']+'_A'+str(s['actionIndex'])+'.json');path=native/relative
  if path not in cache:
   text=path.read_bytes().decode('utf-8-sig');raw=read(path);need(raw['accepted'] and case['seed']==s['seed'],'Exact accepted native turn/case required');cache[path]=(text,raw);saved=archive/relative;saved.parent.mkdir(parents=True,exist_ok=True);need(not saved.exists(),'Do not overwrite frozen native raw plan inputs');shutil.copy2(path,saved);need(sha(saved)==sha(path),'Raw archive copy changed');raw_files[str(path.relative_to(ROOT)).replace('\\','/')]=sha(path)
  text,raw=cache[path];step=raw['steps'][s['rawStepIndex']];plan=step['powerPlan'];need(step['kind']==s['kind'] and plan is not None and plan['kind']==s['powerKind'],'Exact native raw source/plan kind differs')
  steps_start,_=member_span(text,0,'steps');step_start,_=item_span(text,steps_start,s['rawStepIndex']);plan_start,plan_end=member_span(text,step_start,'powerPlan');fragment=text[plan_start:plan_end];need(json.loads(fragment)==plan,'Original complete plan fragment differs')
  plans.append(dict(sourceIndex=index,fixture=s['fixture'],seed=s['seed'],actionIndex=s['actionIndex'],rawStepIndex=s['rawStepIndex'],nativePlanSHA256=s['planSHA256'],rawTurnPath=str(path.relative_to(ROOT)).replace('\\','/'),rawTurnSHA256=sha(path),rawPlanJsonSHA256=hashlib.sha256(fragment.encode()).hexdigest(),rawPlanJson=fragment))
 verification=read(native/'Verification.json');controls=read(native/'ComponentControls.json');ledger={(r['seed'],x['index']):x for r in verification['routes'] for x in r['actions']};targets={t['fixture']:t for t in controls['targets']};sweep=[];all_plans=[];plan_raw_count=len(raw_files);declared={(p['fixture'],p['seed'],p['actionIndex'],p['rawStepIndex']):p for p in plans}
 for case in cases.values():
  for action,move in enumerate(case['route']['actions']):
   if case['component']:
    target=targets[case['name']];expected=ledger[(case['seed'],target['parentActionIndex'])]
   else:expected=ledger[(case['seed'],action)]
   need(expected['before']==move['before'] and expected['after']==move['after'],'Native checkpoint ledger must bind the exact action')
   relative=Path('ComponentTurns' if case['component'] else 'RawTurns')/(case['name']+'_A'+str(action)+'.json');path=native/relative;saved=archive/relative
   if not saved.exists():saved.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(path,saved)
   need(sha(saved)==sha(path),'Full native sweep raw archive changed');original=str(path.relative_to(ROOT)).replace('\\','/');raw_files[original]=sha(path)
   sweep.append(dict(fixture=case['name'],seed=case['seed'],actionIndex=action,checkpointSHA256=expected['checkpointSHA256'],nativeRawPath=original,nativeRawSHA256=sha(path)))
   text=path.read_bytes().decode('utf-8-sig');raw=json.loads(text)
   for raw_index,step in enumerate(raw['steps']):
    plan=step.get('powerPlan')
    if not plan or (plan.get('columns',0)==0 and plan.get('rows',0)==0):continue
    need(step['kind']=='power' and plan['columns']==9 and plan['rows']==11,'Genuine native plan geometry/kind differs')
    steps_start,_=member_span(text,0,'steps');step_start,_=item_span(text,steps_start,raw_index);start,end=member_span(text,step_start,'powerPlan');fragment=text[start:end];compact_hash=hashlib.sha256(compact_tokens(fragment).encode()).hexdigest();known=declared.get((case['name'],case['seed'],action,raw_index))
    if known:need(compact_hash==known['nativePlanSHA256'],'Whitespace-only compact tokens must reproduce every declared native plan SHA')
    all_plans.append(dict(sourceIndex=known['sourceIndex'] if known else -1,fixture=case['name'],seed=case['seed'],actionIndex=action,rawStepIndex=raw_index,nativePlanSHA256=compact_hash,rawTurnPath=original,rawTurnSHA256=sha(path),rawPlanJsonSHA256=hashlib.sha256(fragment.encode()).hexdigest(),rawPlanJson=fragment))
 packet=dict(version=1,level=56,definitionSHA256=stage['definitionSHA256'],sourceManifestSHA256=stage['sourceManifestSHA256'],stageCoverageSHA256=sha(native/'StageCoverage.json'),policy=POLICY,plans=plans,rawPlans=all_plans,sweepActions=sweep,verificationSHA256=sha(native/'Verification.json'),componentControlsSHA256=sha(native/'ComponentControls.json'),routesSHA256=sha(native/'CurrentReplays.json'),fixturesSHA256=sha(args.cases))
 need(not output.exists() and not receipt.exists(),'Fresh complete-plan payload and receipt required');output.parent.mkdir(parents=True,exist_ok=True);output.write_text(json.dumps(packet,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
 result=dict(status='PASS_LEVEL56_COMPLETE_NATIVE_PLAN_BINDING',scope='File/JSON provenance only; typed original plan SHA and bounded comparison require actual preflight/player.',policy=POLICY,sourceManifestSHA256=stage['sourceManifestSHA256'],stageCoverageSHA256=packet['stageCoverageSHA256'],payloadSHA256=sha(output),plans=len(plans),allRawPlans=len(all_plans),contextPlans=sum(p['sourceIndex']<0 for p in all_plans),planBearingRawTurns=plan_raw_count,originalRawTurns=len(raw_files),sweepActions=len(sweep),rawFiles=[dict(path=k,sha256=v) for k,v in raw_files.items()]);receipt.parent.mkdir(parents=True,exist_ok=True);receipt.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8');print(json.dumps({k:v for k,v in result.items() if k!='rawFiles'}))
if __name__=='__main__':main()
