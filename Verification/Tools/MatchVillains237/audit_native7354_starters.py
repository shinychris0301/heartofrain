"""Offline audit of source-reviewed positive stock and selected controls."""
from pathlib import Path
import hashlib
import json
import sys
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path.insert(0,str(P))
import owned_starters7354 as reader

pins=json.loads((P/'OwnedStarter7354Pins.json').read_bytes())
checks=[]
for source in pins['sources']:
    path=ROOT/source['file']
    assert hashlib.sha256(path.read_bytes()).hexdigest()==source['sha256']
    kind=min(reader.CENTERS,key=lambda k:abs(reader.CENTERS[k]-source['center'][0]))
    image=Image.open(path).convert('RGB')
    accepted=reader.gate(image,kind,source['stage'])
    assert accepted,(source,kind)
    checks.append(dict(file=source['file'],sha256=source['sha256'],kind=kind,
                       stage=source['stage'],quantity=source.get('count',1) if source['stage']=='owned_one' else None,accepted=accepted))

negative_sources=[
    # These prelevels have a literal Orb stock-one/check but Rocket/TNT plus controls.
    (pins['sources'][0]['file'],('Rocket','TNT')),
    (pins['sources'][1]['file'],('Rocket','TNT')),
    ('Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_42b5edaf-242b-4023-a06e-4a99edba5d8e/Screens/20261213T105105_857274900_Home542_FreshSession.png',tuple(reader.CENTERS)),
    ('Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0b537788-bb53-488d-a495-66d4bdfcfd5b/Screens/20261213T104022_416429600_L542_A4_OpeningWithStarters.png',tuple(reader.CENTERS)),
]
negatives=[]
for file,kinds in negative_sources:
    path=ROOT/file
    image=Image.open(path).convert('RGB')
    values={f'{kind}:{stage}':reader.gate(image,kind,stage)
            for kind in kinds for stage in ('owned_one','selected')}
    assert not any(values.values()),(file,values)
    negatives.append(dict(file=file,sha256=hashlib.sha256(path.read_bytes()).hexdigest(),values=values))

out=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/Native7354StarterExpandedAudit.json'
out.write_text(json.dumps(dict(scope='Offline original-native-image control audit; no UI inputs, Unity tests or win-rate claims.',
                              positive_sources=checks,negative_sources=negatives),indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(positive_sources=len(checks),negative_controls=sum(len(v['values']) for v in negatives),output=out.relative_to(ROOT).as_posix())))
