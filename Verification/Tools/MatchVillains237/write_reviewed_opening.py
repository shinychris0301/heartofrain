"""Write a manually reviewed opening ledger from a retained native screenshot.

This utility does not infer a mask, goals or mechanics and performs no UI input.
"""
from pathlib import Path
import argparse
import hashlib
import json

ROOT=Path(__file__).resolve().parents[3]
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--level',type=int,required=True)
p.add_argument('--moves',type=int,required=True)
p.add_argument('--geometry',choices=['11x9','11x8','10x9','10x8'],required=True)
p.add_argument('--rows',required=True,help='Reviewed columns per row, separated with /; - is empty')
p.add_argument('--goals',required=True,help='Ordered name=count pairs separated by commas')
p.add_argument('--source',required=True)
p.add_argument('--anchors',action='append',default=[],help='Ledger property:r,c:r,c')
p.add_argument('--priority',action='append',default=[],help='Reviewed existing weight5 unrecognized-cell ranking: Goal:r,c:r,c')
p.add_argument('--note',required=True)
p.add_argument('--prefer-broad',action='store_true')
a=p.parse_args()
rows,cols=map(int,a.geometry.split('x'))
mask=[[] if s=='-' else list(map(int,s)) for s in a.rows.split('/')]
assert len(mask)==rows and all(len(s)==len(set(s)) and all(0<=c<cols for c in s) for s in mask)
source=(ROOT/a.source).resolve()
assert source.is_file() and source.is_relative_to(ROOT/'Verification/Evidence/MatchVillains237')
assert 501<=a.level<=700 and 1<=a.moves<=40
goals={k:int(v) for k,v in (s.split('=') for s in a.goals.split(','))}
value=dict(level=a.level,reference_version_code=7354,opening_moves=a.moves,goals=goals,
    geometry=dict(rows=rows,cols=cols,x0=76.5 if cols==9 else 124.0,
                  y0=376.0 if rows==11 else 423.0,dx=93.5,dy=93.5,radius=29),
    playable_rows=mask,physical_cells=sum(map(len,mask)),mask_review_complete=True,
    stationary_blocked_cells=[],prefer_broad_power_setup=a.prefer_broad,
    reviewed_source=dict(file=source.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(source.read_bytes()).hexdigest()),
    qualification=a.note)
for specification in a.anchors:
    key,*points=specification.split(':')
    assert key.endswith(('_footprints','_anchors','_cells'))
    value[key]=[list(map(int,point.split(','))) for point in points]
    assert all(len(v)==2 and 0<=v[0]<rows and v[1] in mask[v[0]] for v in value[key])
for specification in a.priority:
    goal,*points=specification.split(':')
    assert goal in goals and points
    cells=[list(map(int,point.split(','))) for point in points]
    assert all(len(v)==2 and 0<=v[0]<rows and v[1] in mask[v[0]] for v in cells)
    value.setdefault('fixed_priority_cells',[]).extend(dict(cell=cell,weight=5,only_while_unrecognized=True,until_goal=goal) for cell in cells)
span='601_700' if a.level>=601 else '501_600'
out=ROOT/f'Verification/Evidence/MatchVillains237/Derived/Campaign{span}/Layouts/Level{a.level}.json'
assert not out.exists(), 'Preserve an existing reviewed ledger; use a narrow explicit update.'
out.write_text(json.dumps(value,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(file=str(out),cells=value['physical_cells'],goals=goals)))
