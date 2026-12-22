"""Offline source and negative-cell audit for manually reviewed Orb poses."""
from pathlib import Path
import hashlib
import json
import sys
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path[:0]=[str(P),str(Path(__file__).parent)]
import accelerated_campaign_v151 as m

run=ROOT/'Verification/Evidence/MatchVillains237/Derived/ContinuousCampaign501_600/20261213T085358_907386'
layout=json.loads((run/'Level533_A6_ReviewedGroup0.json').read_bytes())
m.ROOT=ROOT
m.LAYOUT=layout
m.G=layout['geometry']
m.PLAYABLE={(r,c) for r,row in enumerate(layout['playable_rows']) for c in row}
m.STATIONARY_BLOCKED=set()
m.PRIORITY_PINS=ROOT/layout['priority_pins']
m.PINS=ROOT/layout['counter_pins']
inspector=m.Inspector()
spec=json.loads((P/'Native7354ReviewedOrbs.json').read_bytes())
positives=[]
for source in spec['sources']:
    path=ROOT/source['file']
    assert hashlib.sha256(path.read_bytes()).hexdigest()==source['sha256']
    picture=Image.open(path).convert('RGB')
    for cell in source['cells']:
        result=inspector.powers.classify(picture,*cell['center'],source['pitch'])
        assert result['accepted'] and result['accepted_tier']=='strict' and result['type']=='Orb'
        positives.append(dict(file=source['file'],center=cell['center'],result=result))

negatives=[]
from native_regular_cells import RegularCells
regular=RegularCells(ROOT)
for ledger_name in ('Level531','Level532','Level533','Level534'):
    ledger=json.loads((ROOT/f'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/Layouts/{ledger_name}.json').read_bytes())
    picture=Image.open(ROOT/ledger['reviewed_source']['file']).convert('RGB')
    g=ledger['geometry']
    checked=0
    for r,row in enumerate(ledger['playable_rows']):
        for c in row:
            x,y=g['x0']+c*g['dx'],g['y0']+r*g['dy']
            proof=regular.classify(picture,x,y,g['dx'])
            if proof['accepted']:
                power=inspector.powers.classify(picture,x,y,g['dx'])
                assert not power['accepted'], f'Ordinary negative accepted as power at {ledger_name}:{r},{c}'
                checked+=1
    negatives.append(dict(level=ledger['level'],strict_regular_negatives=checked))
report=dict(scope='Offline retained-native-image audit; no dispatched input or Unity test.',
    source_sha256=hashlib.sha256((P/'accelerated_campaign_v151.py').read_bytes()).hexdigest(),
    positives=positives,negative_frames=negatives)
out=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/Native7354OrbAudit.json'
out.write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(positive_poses=len(positives),strict_regular_negatives=sum(v['strict_regular_negatives'] for v in negatives),passed=True)))
