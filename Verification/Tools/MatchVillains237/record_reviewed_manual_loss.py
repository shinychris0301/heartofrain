"""Settle a mixed automatic/manual native attempt at a fresh Continue dialog."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import subprocess
import sys
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path[:0]=[str(P),str(P/'MaintenanceToolkit')]
from maintenance_common import WindowsBackend
from stopped_continuous_controller400 import require_stopped
from fast_retry_native import gate
from campaign_range import span_for_state
from reviewed_interrupted_batch import verify as verify_interrupted_batch
import accelerated_campaign_v151 as pilot

p=argparse.ArgumentParser()
p.add_argument('--level',type=int,required=True)
p.add_argument('--attempt',type=int,required=True)
p.add_argument('--opening',type=int,required=True)
p.add_argument('--auto-debits',type=int,required=True)
p.add_argument('--manual-count',type=int,required=True)
p.add_argument('--manual-action-label', action='append', default=[],
               help='Exact recorded gameplay label when it differs from the standard level-attempt label')
p.add_argument('--interleaved', action='store_true', help='Verify exact automatic and reviewed manual debits in recorded time order')
p.add_argument('--manual-opening-count', type=int, default=0, help='Guided opening moves before the automatic batch')
p.add_argument('--manual-non-debit-label', action='append', default=[],
               help='Recorded gameplay action label with matching positive before and after counters')
p.add_argument('--note',required=True)
p.add_argument('--tool-review',type=Path)
p.add_argument('--final-zero-hud',action='store_true',help='Verify retained zero-move gameplay HUD, followed by two fresh Continue frames')
p.add_argument('--reviewed-zero-sha256', help='Pin a manually read zero HUD under the Out of Moves overlay')
p.add_argument('--automatic-debit-witness', type=Path,
               help='Native frame resolving one interrupted automatic move before the manual finish')
p.add_argument('--interrupted-batch-review', type=Path, help='Pinned interrupted move and later guarded resume')
a=p.parse_args()
assert not (a.interrupted_batch_review and (a.interleaved or a.automatic_debit_witness))
assert not (a.final_zero_hud and a.reviewed_zero_sha256)
exact_zero=a.final_zero_hud or a.reviewed_zero_sha256 is not None
state=json.loads((P/'CurrentContinuation.json').read_bytes())
assert state['active_exec_session'] is None
require_stopped(state)
assert (state['current_level'],state['current_attempt'])==(a.level,a.attempt)
assert a.auto_debits+a.manual_count==a.opening
assert 0 <= a.manual_opening_count <= a.manual_count
epoch=ROOT/'Verification/Evidence/MatchVillains237/ADBBlueStacks'/('Boot_'+state['emulator']['boot'])
rows=[json.loads(s) for s in (epoch/'Actions.jsonl').read_text(encoding='utf-8').splitlines()]
pattern=re.compile(fr'L{a.level}_A{a.attempt}_M(\d+[a-z]?)_.*_after')
explicit_labels = {label + '_after' for label in a.manual_action_label}
assert len(explicit_labels) == len(a.manual_action_label)
manual=[r for r in rows if r.get('phase')=='capture'
        and (pattern.fullmatch(r.get('label','')) or r.get('label') in explicit_labels)]
assert explicit_labels <= {row['label'] for row in manual}
manual.sort(key=lambda r:r['utc'])
non_debit_labels = set(a.manual_non_debit_label)
assert len(non_debit_labels) == len(a.manual_non_debit_label)
assert non_debit_labels <= {row['label'].removesuffix('_after') for row in manual}
assert len(manual) == a.manual_count + len(non_debit_labels)
pilot.PINS=ROOT/state['reference_counter_pins']
reader=pilot.Reader()
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
decisions=[json.loads(s) for s in (epoch/f'Fullscreen{a.level}Decisions.jsonl').read_text().splitlines()]
prefix=f'Continuous_L{a.level}_A{a.attempt}_G'
debits=[r for r in decisions if r.get('label','').startswith(prefix) and r.get('phase')=='exact_debit_observed']
if a.interleaved:
    assert not a.manual_opening_count and not a.automatic_debit_witness
    assert len(debits) == a.auto_debits
actions=[]
non_debits=[]
for row in manual:
    frame=epoch/row['file']
    assert sha(frame)==row['sha256']
    if a.interleaved:
        applied_automatic = sum(debit['utc'] < row['utc'] for debit in debits)
    else:
        applied_automatic = a.auto_debits if len(actions) >= a.manual_opening_count else 0
    remaining = a.opening - applied_automatic - len(actions)
    picture=Image.open(frame).convert('RGB')
    label = row['label'].removesuffix('_after')
    if label in non_debit_labels:
        assert remaining > 0 and reader.read(picture)['moves'] == remaining
        action_id = row['action_id']
        (before,) = [capture for capture in rows
                     if capture.get('phase') == 'capture' and capture.get('action_id') == action_id
                     and capture.get('label') == label + '_before']
        before_frame = epoch / before['file']
        assert sha(before_frame) == before['sha256']
        assert reader.read(Image.open(before_frame).convert('RGB'))['moves'] == remaining
        assert any(entry.get('phase') == 'after' and entry.get('action_id') == action_id
                   and entry.get('dispatch_status') == 'adb_completed' for entry in rows)
        non_debits.append(dict(label=label, action_id=action_id, remaining_moves=remaining,
                               before=dict(file=before_frame.relative_to(ROOT).as_posix(), sha256=before['sha256']),
                               after=dict(file=frame.relative_to(ROOT).as_posix(), sha256=row['sha256'])))
        continue
    remaining -= 1
    if remaining:
        assert reader.read(picture)['moves']==remaining
    elif a.final_zero_hud:
        assert reader.read(picture)['moves']==0
    elif a.reviewed_zero_sha256:
        assert row['sha256']==a.reviewed_zero_sha256 and picture.size==(900,1600)
    else:assert gate(picture,'continue')
    actions.append(dict(label=row['label'],after=str(frame),sha256=row['sha256'],
                        remaining_moves=remaining,terminal_continue=not remaining))
resolved_debits=[]
if a.interrupted_batch_review:
    campaign = ROOT / 'Verification/Evidence/MatchVillains237/Derived' / ('Campaign' + span_for_state(state))
    resolved_debits.append(verify_interrupted_batch((ROOT / a.interrupted_batch_review).resolve(), ROOT,
                                                    campaign, epoch, rows, decisions, reader,
                                                    a.level, a.attempt, a.opening))
elif a.automatic_debit_witness:
    assert manual and len(debits) == a.auto_debits - 1
    session = ROOT / state['continuous_driver']['evidence']
    events = [json.loads(line) for line in (session / 'Decisions.jsonl').read_text(encoding='utf-8').splitlines()]
    batch = next(event for event in reversed(events) if event['phase'] == 'batch_finished')
    outcome = batch['outcome']
    assert batch['level'] == a.level and outcome.get('acceptance_unresolved')
    group = [row for row in decisions if row.get('label') == f"{prefix}{batch['group']}"]
    group_debits = sum(row['phase'] == 'exact_debit_observed' for row in group)
    group_transports = [row for row in group if row['phase'] == 'transport_completed']
    assert outcome['accepted'] == group_debits and outcome['dispatched'] == len(group_transports) == group_debits + 1
    decision = next(row for row in reversed(group) if row['phase'] == 'decision')
    transport = group_transports[-1]
    assert transport['utc'] > decision['utc']
    action_id = transport['receipt']['action_id']
    (dispatch,) = [row for row in rows if row.get('action_id') == action_id and row['phase'] == 'dispatch_result']
    assert dispatch['dispatch_status'] == 'adb_completed'
    frame = (ROOT / a.automatic_debit_witness).resolve()
    assert frame.is_relative_to(epoch / 'Screens')
    (witness,) = [row for row in rows if row['phase'] == 'capture' and (epoch / row['file']).resolve() == frame]
    first_manual_finish = next(row for row in manual if row['utc'] > witness['utc'])
    (manual_before,) = [row for row in rows if row['phase'] == 'capture'
                        and row.get('action_id') == first_manual_finish['action_id'] and row.get('label', '').endswith('_before')]
    assert dispatch['utc'] < witness['utc'] <= manual_before['utc']
    assert not any(row['phase'] == 'dispatch_result' and row.get('dispatch_status') == 'adb_completed'
                   for row in rows if dispatch['utc'] < row['utc'] < manual_before['utc'])
    remaining = a.opening - a.auto_debits - a.manual_opening_count
    assert decision['expected'] == remaining + 1
    for capture in (witness, manual_before):
        source = epoch / capture['file']
        assert sha(source) == capture['sha256']
        assert reader.read(Image.open(source).convert('RGB'))['moves'] == remaining
    resolved_debits.append(dict(file=frame.relative_to(ROOT).as_posix(), sha256=witness['sha256'],
                                group=batch['group'], remaining_moves=remaining, action_id=action_id))
elif len(debits)!=a.auto_debits:
    session=ROOT/state['continuous_driver']['evidence']
    events=[json.loads(line) for line in (session/'Decisions.jsonl').read_text(encoding='utf-8').splitlines()]
    for i,event in enumerate(events[:-1]):
        if event.get('phase')!='batch_finished' or event.get('level')!=a.level:
            continue
        outcome=event['outcome']
        witness=events[i+1]
        if not outcome.get('acceptance_unresolved') or witness.get('phase')!='native_debit_resolved':
            continue
        assert witness['level']==a.level and outcome['dispatched']==outcome['accepted']+1
        label=f"{prefix}{event['group']}"
        batch=[row for row in decisions if row.get('label')==label]
        assert len([row for row in batch if row['phase']=='exact_debit_observed'])==outcome['accepted']
        assert len([row for row in batch if row['phase']=='transport_completed'])==outcome['dispatched']
        last=next(row for row in reversed(batch) if row['phase']=='decision')
        remaining=witness['moves']
        assert remaining==last['expected']-1
        frame=Path(witness['frame']).resolve()
        assert frame.is_relative_to(epoch/'Screens')
        capture=next(row for row in rows if row.get('phase')=='capture' and epoch/row['file']==frame)
        assert sha(frame)==capture['sha256']
        assert reader.read(Image.open(frame).convert('RGB'))['moves']==remaining
        resolved_debits.append(dict(file=frame.relative_to(ROOT).as_posix(),sha256=capture['sha256'],
                                    group=event['group'],remaining_moves=remaining))
automatic_counters = sorted([row['expected_next'] for row in debits] + [row['remaining_moves'] for row in resolved_debits])
if a.interleaved:
    assert sorted(automatic_counters + [row['remaining_moves'] for row in actions]) == list(range(a.opening))
else:
    assert automatic_counters == list(range(a.manual_count - a.manual_opening_count, a.opening - a.manual_opening_count))
transports=[r for r in decisions if r.get('label','').startswith(prefix) and r.get('phase')=='transport_completed']
assert len(transports)>=a.auto_debits
fresh=[]
for i in range(2):
    result=subprocess.run([sys.executable,str(ROOT/state['adapter']),'capture','--label',f'L{a.level}_A{a.attempt}_ManualLossVerify{i}'],cwd=ROOT,capture_output=True,text=True,check=True)
    frame=Path(json.loads(result.stdout.strip().splitlines()[-1])['file'])
    assert gate(Image.open(frame).convert('RGB'),'continue')
    fresh.append(dict(file=frame.relative_to(ROOT).as_posix(),sha256=sha(frame)))
out=ROOT/state['continuous_driver']['evidence']/f'L{a.level}_A{a.attempt}_NativeLoss.json'
assert not out.exists()
record=dict(level=a.level,attempt=a.attempt,result='loss',opening_moves=a.opening,
            exact_debits_observed=a.opening if exact_zero else a.opening-1,dispatched=a.opening,
            transport_commands=len(transports)+len(manual),
            confirmed_non_debit_commands=len(transports)-a.auto_debits+len(non_debits),
            resolved_automatic_debits=resolved_debits,
            automatic_transport_commands=len(transports),
            last_dispatch_unresolved=False,terminal=fresh[-1],fresh_continue_witnesses=fresh,
            manual_gestures=actions,automatic_exact_debits=a.auto_debits,
            terminal_continue_confirms_final_move=True,
            reviewed_zero_sha256=a.reviewed_zero_sha256,
            qualification='Mixed native attempt. Positive manual counters decrease exactly; final input at one move led to Continue, confirmed twice fresh. No paid continuation or tool. '+a.note)
if non_debits:
    record['manual_non_debit_gestures'] = non_debits
if a.manual_opening_count:
    record['manual_opening_moves'] = a.manual_opening_count
if a.tool_review:
    tool_path=(ROOT/a.tool_review).resolve();assert tool_path.is_relative_to(ROOT/'Verification/Evidence/MatchVillains237')
    tool=json.loads(tool_path.read_bytes());assert (tool['level'],tool['attempt'])==(a.level,a.attempt)
    for source in tool['sources']:assert hashlib.sha256((ROOT/source['file']).read_bytes()).hexdigest()==source['sha256']
    record.update(in_level_tools_used=tool['in_level_tools_used'],tool_review=dict(file=tool_path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(tool_path.read_bytes()).hexdigest()))
    record['qualification']=record['qualification'].replace('No tools or paidContinue used.','No paidContinue; attached tool review records inventory and counters.').replace('No paid continuation or tool.','No paid continuation; attached tool review records inventory and counters.')
    if record.get('automatic_only'):record.update(automatic_only=False,all_charged_moves_automatic=True)
with out.open('x',encoding='utf-8') as stream:stream.write(json.dumps(record,indent=2)+'\n')
print(json.dumps(dict(receipt=out.relative_to(ROOT).as_posix(),result='loss',automatic=a.auto_debits,manual=a.manual_count)))
