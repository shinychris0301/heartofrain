"""Offline comparison of existing and five-goal Coil ranking; no device calls."""
from pathlib import Path
import copy
import datetime
import hashlib
import json
import sys
import types

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path[:0]=[str(P),str(Path(__file__).parent)]
import accelerated_campaign_v151 as m
import coil_charge400 as terminal
import coil_opportunities400 as mixed

OUT=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/FiveGoalCoilRanking'
OUT.mkdir(exist_ok=True)
functions=[]
sources=[]
for module in (mixed,terminal):
    file=Path(module.__file__)
    raw=file.read_bytes()
    text=raw.decode('utf-8')
    assert text.count('len(goals) not in (3,4)')==1
    digest=hashlib.sha256(raw).hexdigest()
    snapshot=OUT/(digest[:12]+'_'+file.name)
    if not snapshot.exists():snapshot.write_bytes(raw)
    assert snapshot.read_bytes()==raw
    prototype=types.ModuleType('offline_five_goal_'+module.__name__)
    prototype.__file__=str(file)
    exec(compile(text.replace('len(goals) not in (3,4)','len(goals) not in (3,4,5)'),str(snapshot),'exec'),prototype.__dict__)
    functions.append((module,prototype))
    sources.append(dict(file=file.relative_to(ROOT).as_posix(),sha256=digest,snapshot=snapshot.relative_to(ROOT).as_posix()))

base=ROOT/'Verification/Evidence/MatchVillains237'
layout=base/'Derived/ContinuousCampaign501_600/20261213T160857_225658/Level550_A2_ReviewedGroup0.json'
boot=base/'ADBBlueStacks/Boot_5aaab042-bb23-4f46-94d3-2c386319a33f'
journal=[json.loads(line) for line in (boot/'Fullscreen550Decisions.jsonl').read_text().splitlines()]
last=next(x for x in journal if x.get('label')=='Continuous_L550_A2_G0' and x.get('phase')=='decision' and x['expected']==1)
cases=[('five_goals_mixed',layout,boot/'Screens/20261213T161129_693181000_Continuous_L550_A2_G0_12_after_3.png'),
       ('five_goals_late',layout,Path(last['frame'])),
       ('four_goal_control',base/'Derived/Campaign401_500/Layouts/Level427.json',None),
       ('no_coil_control',base/'Derived/Campaign501_600/Layouts/Level549.json',None)]
results=[]
for name,file,frame in cases:
    value=json.loads(file.read_bytes())
    frame=frame or ROOT/value['reviewed_source']['file']
    m.LAYOUT=value;m.G=value['geometry'];m.PLAYABLE={(r,c) for r,row in enumerate(value['playable_rows']) for c in row}
    m.STATIONARY_BLOCKED=set(map(tuple,value.get('stationary_blocked_cells',())))
    m.PRIORITY_PINS=ROOT/value['priority_pins'];m.PINS=ROOT/value['counter_pins']
    sample=m.Inspector().read(frame)
    board=sample['matrix'];image=sample['picture'];checks=m.GoalChecks(ROOT)
    row=dict(case=name,source=frame.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(frame.read_bytes()).hexdigest(),
             moves=sample['moves'],goal_count=len(value['goals']),coil_stages={str(p):terminal.stage(image,m.G,p) for p in value.get('reviewed_coil_cells',())},comparisons=[])
    for old,new in functions:
        before=copy.deepcopy(sample['candidates']);after=copy.deepcopy(sample['candidates'])
        old.prioritize(before,image,board,m.PLAYABLE,value,checks,sample['moves'])
        new.prioritize(after,image,board,m.PLAYABLE,value,checks,sample['moves'])
        assert len(before)==len(after)
        changes=[]
        for a,b in zip(before,after):
            assert m.candidate_identity(a)==m.candidate_identity(b)
            if a['planning_score']!=b['planning_score']:
                changes.append(dict(action=b['action'],from_cell=b['from_cell'],to_cell=b.get('to_cell'),
                    old_score=a['planning_score'],new_score=b['planning_score'],
                    plan=b.get('mixed_coil_plan') or b.get('volt_supply_plan')))
        if name.endswith('control'):assert not changes
        row['comparisons'].append(dict(module=old.__name__,changed_scores=len(changes),examples=changes[:5]))
    results.append(row)
    print(json.dumps(dict(case=name,moves=row['moves'],changed_scores=[c['changed_scores'] for c in row['comparisons']])),flush=True)
(OUT/'PrototypeCases.json').write_text(json.dumps(results,indent=2,default=str)+'\n',encoding='utf-8')
assert any(c['changed_scores'] for row in results[:2] for c in row['comparisons'])
assert results[0]['comparisons'][0]['changed_scores']>0
assert results[1]['comparisons'][1]['changed_scores']>0
report=dict(checked_utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),sources=sources,cases=results,
    qualification='Offline ranking prototype only. Candidate identities/count unchanged; no new action admitted, no gesture dispatched. Native frame hashes retained. Four-goal and no-Coil controls produce identical scores. No win-rate or timing benefit established.')
dest=OUT/'PrototypeAudit.json'
with dest.open('x',encoding='utf-8') as f:json.dump(report,f,indent=2,default=str);f.write('\n')
print(json.dumps(dict(report=dest.relative_to(ROOT).as_posix(),status='passed')))
