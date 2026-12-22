"""Read retained native goal counters beside recorded automatic gestures.

No device calls. A row is a transported gesture, not a confirmed charged move.
Only consecutive one-counter-debit observations yield a goal-delta row.
"""
from pathlib import Path
import argparse
import csv
import hashlib
import json
import re
import sys
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path[:0]=[str(P),str(Path(__file__).parent)]
from campaign_range import span_for_target
from native_goal_digits400 import trace_values
from opening_goal_icons400 import numbers
from native_goal_checks186 import GoalChecks

BASE=ROOT/'Verification/Evidence/MatchVillains237'
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--levels',type=int,nargs='+',help='Refresh selected levels while retaining other coverage rows')
parser.add_argument('--through', type=int, help='Select the archived hundred')
args=parser.parse_args()
target = args.through or (max(args.levels) if args.levels else 700)
span = span_for_target(target)
first, last = map(int, span.split('_'))
assert first >= 601 and (args.levels is None or all(first <= level <= last for level in args.levels))
OUT = BASE / f'Derived/Campaign{span}'
DEST = OUT / 'GoalsByMove'
DEST.mkdir(exist_ok=True)
bank = numbers()
checks = GoalChecks(ROOT)
summary = []
if args.levels and (DEST/'Coverage.json').exists():
    summary=[row for row in json.loads((DEST/'Coverage.json').read_bytes())['levels'] if row['level'] not in args.levels]

def records(path):
    for line in path.read_text(encoding='utf-8').splitlines():
        yield json.loads(line)

for ledger_file in sorted((OUT/'Layouts').glob('Level*.json')):
    ledger=json.loads(ledger_file.read_bytes())
    level=ledger['level']
    if args.levels and level not in args.levels:
        continue
    goals=list(ledger['goals'])
    boots={(ROOT/ledger['reviewed_source']['file']).parents[1]}
    runs = BASE / f'Derived/ContinuousCampaign{span}'
    for path in runs.glob(f'*/Level{level}_A*_ProvisionalLayout.json'):
        value=json.loads(path.read_bytes())
        boots.add((ROOT/value['reviewed_source']['file']).parents[1])
    result=[]
    for boot in sorted(boots):
        journal=boot/f'Fullscreen{level}Decisions.jsonl'
        if not journal.exists():
            continue
        actions=list(records(boot/'Actions.jsonl'))
        dispatched={r['action_id']:r['utc'] for r in actions if r.get('phase')=='dispatch_result' and r.get('dispatch_status')=='adb_completed'}
        captures={Path(r['file']).name:r['sha256'] for r in actions if r.get('phase')=='capture' and r.get('file') and r.get('sha256')}
        pending=None
        for entry in records(journal):
            if entry.get('phase')=='decision':
                pending=entry
            elif entry.get('phase')=='batch_end':
                pending=None
            elif entry.get('phase')=='transport_completed' and pending:
                decision,pending=pending,None
                action_id=entry['receipt']['action_id']
                match=re.fullmatch(rf'Continuous_L{level}_A(\d+)_G\d+',decision['label'])
                if not match or action_id not in dispatched:
                    continue
                source=Path(decision['frame'])
                assert source.parent==(boot/'Screens')
                digest=hashlib.sha256(source.read_bytes()).hexdigest()
                assert captures.get(source.name)==digest,'Native capture hash absent or changed'
                with Image.open(source) as opened:
                    picture=opened.convert('RGB')
                reading,values=trace_values(picture,len(goals),bank,checks.read(picture,0))
                result.append(dict(attempt=int(match[1]),dispatch_utc=dispatched[action_id],
                    moves_before=decision['expected'],action=decision['move']['action'],
                    powers=' + '.join(decision['move'].get('power_types',[])),
                    from_cell=decision['move']['from_cell'],to_cell=decision['move'].get('to_cell'),
                    reading=reading,**dict(zip(goals,values)),action_id=action_id,
                    screenshot=source.relative_to(ROOT).as_posix(),sha256=digest))
    result.sort(key=lambda r:r['dispatch_utc'])
    if not result:
        continue
    with (DEST/f'Level{level}.csv').open('w',encoding='utf-8',newline='') as stream:
        writer=csv.DictWriter(stream,fieldnames=list(result[0]))
        writer.writeheader()
        writer.writerows(result)
    pairs=[]
    for before,after in zip(result,result[1:]):
        if before['attempt']!=after['attempt'] or before['moves_before']!=after['moves_before']+1:
            continue
        pairs.append(dict(attempt=before['attempt'],moves_before=before['moves_before'],
            action=before['action'],powers=before['powers'],
            before={g:before[g] for g in goals},after={g:after[g] for g in goals},
            source_before=before['screenshot'],source_after=after['screenshot'],
            action_id=before['action_id']))
    (DEST/f'Level{level}_Pairs.json').write_text(json.dumps(dict(level=level,pairs=pairs,
        qualification='Consecutive native move-start counter readings, including cascades. Unknown slots remain null. These are observational differences, not isolated power damage or guaranteed settled animation timing.'),indent=2)+'\n',encoding='utf-8')
    summary.append(dict(level=level,transported_gestures=len(result),complete_goal_readings=sum(r['reading']=='observed' for r in result),paired_one_debit_observations=len(pairs)))
summary.sort(key=lambda row:row['level'])
(DEST/'Coverage.json').write_text(json.dumps(dict(levels=summary,
    qualification='Offline transcription of source-hashed native imagery. Continuous campaign-driver gestures only; standalone qualified remainders and manual finishes are documented separately. Gesture count is not charged move count. In-progress attempts may be included.'),indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(levels=len(summary),gestures=sum(r['transported_gestures'] for r in summary),full_readings=sum(r['complete_goal_readings'] for r in summary))))
