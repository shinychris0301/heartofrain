'''Summarize deterministic gameplay experiments and check their comparison pairs.'''
import json, hashlib, zipfile
from pathlib import Path
from collections import Counter
from statistics import median
HERE = Path(__file__).resolve().parent
REVIEW = HERE.parents[1]
CACHE = HERE.parents[5]/'.verification-cache/PlayerReview451_500/L455Analysis/Spatial'
def read(p):
    return json.loads(p.read_bytes())
def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
def first(p):
    sample=read(p)['samples'][0]
    return [sample['after'],[t['column'] for t in sample['targets']]]
def row(p):
    example=next(s for s in read(p)['cases'] if s['mode']=='observedRefillRow5')
    assert example['sameRefill'] and example['shots']==2
    return example['remaining']
def member(name,raw):
    f=zipfile.ZipInfo(name,(2026,12,16,0,0,0))
    ar.writestr(f,raw,compress_type=zipfile.ZIP_DEFLATED)
def total(trials):
    assert len(trials)==180 and all(not t['error'] for t in trials)
    return dict(wins=sum(t['status']=='Won' for t in trials),
                pinnedAtEnd=sum(t['pins']>0 for t in trials),
                inputs=sum(len(t['inputs']) for t in trials),
                pairs=sum(len(t['pairs']) for t in trials))
current=HERE.parent
controls=dict(live=first(current/'Payload/Payload.json'),split=first(CACHE/'Split/Payload.json'),
             stacked=first(CACHE/'Payload/Payload.json'),
             row5=[row(current/'Row/BeforeRow455.json'),row(CACHE/'Row455/Row455.json')])
assert controls=={'live':[8,[5,9]],'split':[4,[3,5]],'stacked':[0,[5,5]],'row5':[0,2]},controls
traces=read(CACHE/'Routes/Routes.json')['rows']
assert len(traces)==18 and all(t['divergence'] and t['rejected'] for t in traces)
variant=sha(CACHE/'Assembly-CSharp.dll')
results=[]
with zipfile.ZipFile(REVIEW/'DifficultyTrials.zip') as previous,zipfile.ZipFile(HERE/'Comparisons.zip','w') as ar:
    for name in ['Routes/Routes.json','Payload/Payload.json','Split/Payload.json','Row455/Row455.json','Timing/Timing.json']:
        data=read(CACHE/name)
        assert data.get('assembly',data.get('assemblySha256'))==sha(CACHE/Path(name).parent/'Assembly-CSharp.dll')
        member(name,(CACHE/name).read_bytes())
    for n in (455,465,470,480,490,495):
        name=f'Level{n}.json'
        pre=json.loads(previous.read(name))
        post=read(CACHE/'Player/Trials-0-90'/name)
        assert pre['definition']==post['definition'] and pre['player']==post['player']==sha(REVIEW/'Player.cs')
        assert post['runtime']==variant
        old,new=pre['trials'],post['trials']
        keys=('sample','style','decisionSeed','seed','combo')
        assert all(all(a[k]==b[k] for k in keys)for a,b in zip(old,new))
        if n==455:
            base=read(HERE.parent/'Tracks/BeforeTracks.json')['results'][3:]
            experiment=read(CACHE/'Timing/Timing.json')['rows']
            assert len(base)==len(experiment)==len(old)==180
            assert all(a['seed']==b['seed']==t['seed'] and a['source']=='trial'+str(i) and b['trial']==i for i,(a,b,t) in enumerate(zip(base,experiment,old)))
            def times(records,plays):
                opened=[d['turn'] for d in records if d['turn'] is not None]
                winners=[d['turn'] for d,t in zip(records,plays) if t['status']=='Won']
                return dict(open=len(opened),byMove5=sum(t<=5 for t in opened),median=median(opened),medianWin=median(winners))
            timing=dict(current=times(base,old),experiment=times(experiment,new))
            print('Observed reveals',timing)
        transfers=Counter(('W' if a['status']=='Won' else 'L')+('W' if b['status']=='Won' else 'L')for a,b in zip(old,new))
        results.append(dict(level=n,baseline=total(old),experiment=total(new),paired=dict(sorted(transfers.items()))))
        for t in new:
            t.pop('attemptId',None)
        member('Trials/'+name,json.dumps(post,separators=(',',':')).encode('utf-8'))
report=dict(host='Offline managed model. Alternative rule only. No changes applied to any game build.',
    controls=controls,level455Timing=timing,rejectedRecordedPaths=len(traces),levels=results,
    experimentSha256=variant,compilerScriptSha256=sha(HERE/'compile_variant.py'),
    archiveSha256=sha(HERE/'Comparisons.zip'))
(HERE/'Results.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
for r in results:
    print(r['level'],r['baseline']['wins'],r['experiment']['wins'],r['paired'])
