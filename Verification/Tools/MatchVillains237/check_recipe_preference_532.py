"""Offline comparison on retained native frames; never dispatches Android input."""
from pathlib import Path
import hashlib
import importlib.util
import json
import sys

ROOT = Path(__file__).resolve().parents[3]
PROPOSALS = ROOT / '.verification-cache/MatchVillains237/Proposals'
OUT = ROOT / 'Verification/Evidence/MatchVillains237/Derived/Campaign501_600'
sys.path[:0] = [str(PROPOSALS),str(Path(__file__).parent)]
from play_native_moves import candidate_identity


def load(name, path, layout):
    spec = importlib.util.spec_from_file_location(name,path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.ROOT = ROOT
    module.LAYOUT = dict(layout)
    module.G = layout['geometry']
    module.PLAYABLE = {(r,c) for r,row in enumerate(layout['playable_rows']) for c in row}
    module.STATIONARY_BLOCKED = set(map(tuple,layout.get('stationary_blocked_cells',[])))
    module.PRIORITY_PINS = ROOT / layout['priority_pins']
    module.PINS = ROOT / layout['counter_pins']
    return module


def identity(move):
    return json.dumps(candidate_identity(move),sort_keys=True)


def describe(move):
    return {k:move[k] for k in ('action','from_cell','to_cell','power_types','shapes',
                               'planning_score','reviewed_broad_recipe_preference') if k in move}


original = OUT / 'SourceSnapshots/BeforeSession_accelerated_campaign_v151.py'
assert hashlib.sha256(original.read_bytes()).hexdigest() == '297402353fcc3d3eb8fe2677756d503f3eff384f5fac36ddfd7b71c741f1571d'
layout_path = ROOT / 'Verification/Evidence/MatchVillains237/Derived/ContinuousCampaign501_600/20261213T081657_438886/Level532_A7_ReviewedGroup0.json'
layout = json.loads(layout_path.read_bytes())
layout['prefer_orb_combinations'] = True
before = load('native532_before',original,layout)
after = load('native532_after',PROPOSALS/'accelerated_campaign_v151.py',layout)
inspectors = [before.Inspector(),after.Inspector()]
journal = ROOT/'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_15070400-3eb6-4f8a-b1ba-3379fb753357/Fullscreen532Decisions.jsonl'
decisions = [json.loads(line) for line in journal.read_text().splitlines()]
frames = [ROOT / layout['reviewed_source']['file']]
frames.append(ROOT/'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_15070400-3eb6-4f8a-b1ba-3379fb753357/Screens/20261213T082200_525371000_L532_A9_StrategyCheckpoint.png')
for row in decisions:
    if row.get('phase') == 'decision' and '_A2_' in row.get('label','') and row.get('expected') in (15,12,8):
        frames.append(Path(row['frame']))
results = []
for path in frames:
    readings = [inspector.read(path) for inspector in inspectors]
    candidates = [reading['candidates'] for reading in readings]
    same = {identity(m) for m in candidates[0]} == {identity(m) for m in candidates[1]}
    assert same, 'Planning preference changed admitted actions'
    assert readings[0]['moves'] == readings[1]['moves']
    results.append(dict(file=path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
        counter=readings[0]['moves'],same_admitted_actions=same,
        counts=[len(c) for c in candidates],before=describe(candidates[0][0]),after=describe(candidates[1][0])))
report = dict(scope='Offline analysis of retained Android screenshots; no Unity/device test and no dispatched input.',
    original_source_sha256=hashlib.sha256(original.read_bytes()).hexdigest(),
    current_source_sha256=hashlib.sha256((PROPOSALS/'accelerated_campaign_v151.py').read_bytes()).hexdigest(),
    checks=results)
(OUT/'CandidateAudit532.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(frames=len(results),same_admitted_actions=True,changed_leaders=sum(r['before']!=r['after'] for r in results))))
