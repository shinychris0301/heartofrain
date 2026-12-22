"""Read retained native reference imagery; no emulator inputs."""
from pathlib import Path
import argparse
import json
import sys

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path[:0]=[str(P),str(Path(__file__).parent)]
import accelerated_campaign_v151 as m

a=argparse.ArgumentParser()
a.add_argument('--layout',required=True)
a.add_argument('--frame',required=True)
a.add_argument('--out',required=True)
args=a.parse_args()
layout=json.loads((ROOT/args.layout).read_bytes())
if layout['level']>=501:
    layout.setdefault('prefer_orb_combinations',True)
m.ROOT=ROOT
m.LAYOUT=layout
m.G=layout['geometry']
m.PLAYABLE={(r,c) for r,row in enumerate(layout['playable_rows']) for c in row}
m.STATIONARY_BLOCKED=set(map(tuple,layout.get('stationary_blocked_cells',[])))
m.PRIORITY_PINS=ROOT/layout['priority_pins']
m.PINS=ROOT/layout['counter_pins']
value=m.Inspector().read(ROOT/args.frame)
value.pop('picture',None)
value.pop('hsv',None)
out=ROOT/args.out
out.write_text(json.dumps(value,default=str,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(output=str(out),keys=list(value),board=value.get('matrix'),
    moves=value.get('moves'),candidates=[{k:v for k,v in c.items() if k in ('action','from_cell','to_cell','power_types','planning_score','shapes')} for c in value.get('candidates',[])[:12]])))
