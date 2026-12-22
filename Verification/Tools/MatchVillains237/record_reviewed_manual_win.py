"""Reconcile a manually reviewed finish using fresh native Home and counter evidence."""
from pathlib import Path
from campaign_range import span_for_state
import argparse
import datetime as dt
import hashlib
import json
import sys
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
B=ROOT/'Verification/Evidence/MatchVillains237'
sys.path[:0]=[str(P),str(Path(__file__).parent),str(P/'MaintenanceToolkit')]
from native_home_level400 import HomeLevelReader
from play_native_moves import GuardedCLI
from bluestacks_target import BlueStacksTarget
from maintenance_common import WindowsBackend
from stopped_continuous_controller400 import require_stopped
import accelerated_campaign_v151 as pilot

p=argparse.ArgumentParser()
for key in ('level','attempt','opening','used','auto_debits','manual_count'):
    p.add_argument('--'+key.replace('_','-'),type=int,required=True)
p.add_argument('--note',required=True)
p.add_argument('--manual-non-debit-label', action='append', default=[],
               help='Recorded gameplay action label with matching positive before and after counters')
p.add_argument('--manual-opening-count', type=int, default=0, help='Guided opening moves before the automatic batch')
p.add_argument('--tool-review',type=Path)
p.add_argument('--entry-review',type=Path)
p.add_argument('--continue-review',type=Path,help='Source-pinned one earned-coin Continue after base exhaustion')
p.add_argument('--final-hud-moves',type=int,help='Exact retained final gameplay counter, before native Home transition')
p.add_argument('--final-hud-review', type=Path, help='Source-pinned frame from the final manual gesture recording')
p.add_argument('--final-after-capture-timeout', action='store_true',
               help='Reconcile a final manual gesture whose after screenshot timed out using a pinned native recording')
p.add_argument('--automatic-debit-witness', type=Path, help='Native frame resolving the last automatic swipe after observer interruption')
p.add_argument('--capture-timeout-review', type=Path, help='Source-pinned recovery of a dispatched automatic move followed by a guarded resume')
a=p.parse_args()
assert a.final_hud_review is None or a.final_hud_moves is not None
assert not a.final_after_capture_timeout or a.final_hud_review
assert not (a.automatic_debit_witness and a.capture_timeout_review)
assert 0 <= a.manual_opening_count <= a.manual_count
if a.manual_opening_count:
    assert a.manual_opening_count < a.manual_count, 'The last move must be a reviewed manual finish'
    assert not a.continue_review, 'Guided opening and added-move reconciliation must be reviewed separately'
continued=None
added=0
if a.continue_review:
    cp=(ROOT/a.continue_review).resolve();assert cp.is_relative_to(B/'Derived'/('Campaign'+span_for_state(json.loads((P/'CurrentContinuation.json').read_bytes()))))
    continued=json.loads(cp.read_bytes())
    assert (continued['level'],continued['attempt'],continued['original_budget'])==(a.level,a.attempt,a.opening)
    assert continued['automatic_debits']==a.auto_debits
    assert continued['base_manual_count']>0 and a.opening==a.auto_debits+continued['base_manual_count']
    assert continued['continue_cost_earned_coins']==900 and continued['added_moves']==5
    assert continued['wallet_before']>=900
    assert a.manual_count>continued['base_manual_count']
    for source in continued['sources']:assert hashlib.sha256((ROOT/source['file']).read_bytes()).hexdigest()==source['sha256']
    added=continued['added_moves']
total=a.opening+added
state_path=P/'CurrentContinuation.json'
old=state_path.read_bytes()
s=json.loads(old)
assert (s['current_level'],s['current_attempt'])==(a.level,a.attempt)
require_stopped(s)
e=s['emulator']
t=BlueStacksTarget(e['serial'],e['pid'],r'C:\Program Files\BlueStacks_polar\HD-Player.exe',e['filetime'],e['boot'],B/'Setup/ADBBlueStacksPrivateAuthHold.json')
t.require_released()
cli=GuardedCLI(t,ROOT/'.verification-cache/MatchVillains237/IsolatedADB/mv237-adb.exe',server_port=5047)
reader=HomeLevelReader(ROOT)
homes=[]
for i in range(2):
    frame=cli.capture(f'L{a.level}_A{a.attempt}_VerifiedHome{a.level+1}_{i}')
    reading=reader.read(Image.open(frame).convert('RGB'))
    assert reading['level']==a.level+1
    homes.append(dict(file=frame.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(frame.read_bytes()).hexdigest(),reading=reading))
rows=[json.loads(line) for line in (cli.out/'Actions.jsonl').read_text(encoding='utf-8').splitlines()]
prefix=f'L{a.level}_A{a.attempt}_M'
labels={r['action_id']:r['label'] for r in rows if r.get('action_id') and r.get('label','').startswith(prefix)}
manual=[dict(r,label=labels[r['action_id']]) for r in rows if r.get('phase')=='after' and r.get('action_id') in labels]
final_timeout = None
if a.final_after_capture_timeout:
    completed_manual_ids = {row['action_id'] for row in manual}
    (before,) = [row for row in rows if row['phase'] == 'before' and row.get('label', '').startswith(prefix)
                 and row['action_id'] not in completed_manual_ids]
    action_id = before['action_id']
    (dispatch,) = [row for row in rows if row.get('action_id') == action_id and row['phase'] == 'dispatch_result']
    (failure,) = [row for row in rows if row.get('action_id') == action_id and row['phase'] == 'error']
    assert dispatch['dispatch_status'] == failure['dispatch_status'] == 'adb_completed'
    assert 'screencap' in failure['error'] and 'timed out' in failure['error']
    assert before['utc'] < dispatch['utc'] < failure['utc']
    assert all(action['utc'] < before['utc'] for action in manual)
    manual.append(dict(failure, label=before['label'], after=None))
    final_timeout = dict(action_id=action_id, dispatch_utc=dispatch['utc'], screenshot_timeout_utc=failure['utc'])
non_debit_labels = set(a.manual_non_debit_label)
assert len(non_debit_labels) == len(a.manual_non_debit_label)
non_debits = [row for row in manual if row['label'].removesuffix('_after') in non_debit_labels]
assert len(non_debits) == len(non_debit_labels)
assert all(row['dispatch_status']=='adb_completed' for row in manual)
charged_manual = [row for row in manual if row['label'].removesuffix('_after') not in non_debit_labels]
assert len(charged_manual) == a.manual_count
journal=[json.loads(line) for line in (cli.out/f'Fullscreen{a.level}Decisions.jsonl').read_text(encoding='utf-8').splitlines()]
debits=[r for r in journal if r.get('phase')=='exact_debit_observed' and r.get('label','').startswith(f'Continuous_L{a.level}_A{a.attempt}_')]
manual = charged_manual
assert a.used==a.auto_debits+len(manual) and 0<=total-a.used<total
if a.manual_opening_count:
    automatic_start = a.opening - a.manual_opening_count
    assert sorted(row['expected_next'] for row in debits) == list(range(automatic_start - a.auto_debits, automatic_start))
pilot.PINS=ROOT/s['reference_counter_pins']
counter=pilot.Reader()
non_debit_witnesses = []
for row in non_debits:
    preceding = sum(action['utc'] < row['utc'] for action in charged_manual)
    automatic = a.auto_debits if preceding >= a.manual_opening_count else 0
    continued_moves = added if continued and preceding >= continued['base_manual_count'] else 0
    remaining = a.opening - automatic - preceding + continued_moves
    assert remaining > 0
    sources = {}
    for kind in ('before', 'after'):
        (capture,) = [entry for entry in rows if entry.get('phase') == 'capture'
                      and entry.get('action_id') == row['action_id'] and entry.get('label') == row['label'].removesuffix('_after') + '_' + kind]
        frame = (cli.out / capture['file']).resolve()
        assert frame.is_relative_to(cli.out / 'Screens')
        assert hashlib.sha256(frame.read_bytes()).hexdigest() == capture['sha256']
        assert counter.read(Image.open(frame).convert('RGB'))['moves'] == remaining
        sources[kind] = dict(file=frame.relative_to(ROOT).as_posix(), sha256=capture['sha256'])
    non_debit_witnesses.append(dict(label=row['label'], action_id=row['action_id'], remaining_moves=remaining, **sources))
resolved_debits = []
if a.capture_timeout_review:
    assert manual and len(debits) == a.auto_debits - 1
    campaign = B/'Derived'/('Campaign'+span_for_state(s))
    review_path = (ROOT/a.capture_timeout_review).resolve()
    assert review_path.is_relative_to(campaign)
    review = json.loads(review_path.read_bytes())
    assert (review['level'], review['attempt'], review['opening_moves']) == (a.level, a.attempt, a.opening)
    action = review['interrupted_action']
    action_id = action['action_id']
    history = [row for row in rows if row.get('action_id') == action_id]
    (before,) = [row for row in history if row['phase'] == 'before']
    (dispatch,) = [row for row in history if row['phase'] == 'dispatch_result']
    (failure,) = [row for row in history if row['phase'] == 'error']
    label_prefix = f'Continuous_L{a.level}_A{a.attempt}_G'
    assert before['label'].startswith(label_prefix)
    assert dispatch['dispatch_status'] == 'adb_completed' and dispatch['utc'] == action['dispatch_utc']
    assert 'screencap' in failure['error'] and 'timed out' in failure['error']
    remaining = review['fresh_exact_moves']
    verified = {}
    for kind, source, expected in (
        ('before', action['before'], remaining + 1),
        ('witness', review['witness'], remaining),
        ('resume', review['resume_frame'], remaining),
    ):
        frame = (ROOT/source['file']).resolve()
        assert frame.is_relative_to(cli.out/'Screens')
        (capture,) = [row for row in rows if row['phase'] == 'capture' and (cli.out/row['file']).resolve() == frame]
        assert hashlib.sha256(frame.read_bytes()).hexdigest() == capture['sha256'] == source['sha256']
        assert counter.read(Image.open(frame).convert('RGB'))['moves'] == expected
        verified[kind] = (frame, capture['utc'])
    assert Path(before['before']).resolve() == verified['before'][0]
    assert verified['before'][1] < dispatch['utc'] < failure['utc'] < verified['witness'][1] < verified['resume'][1]
    assert verified['resume'][1] < manual[0]['utc']
    assert not any(row['phase'] == 'dispatch_result' and row.get('dispatch_status') == 'adb_completed'
                   and dispatch['utc'] < row['utc'] < verified['resume'][1] for row in rows)
    decisions = [row for row in journal if row['phase'] == 'decision' and row.get('label', '').startswith(label_prefix)]
    last_before = max((row for row in decisions if row['utc'] < dispatch['utc']), key=lambda row: row['utc'])
    first_after = min((row for row in decisions if row['utc'] > verified['resume'][1]), key=lambda row: row['utc'])
    assert last_before['expected'] == remaining + 1 and first_after['expected'] == remaining
    assert sorted([row['expected_next'] for row in debits] + [remaining]) == list(range(a.opening-a.auto_debits, a.opening))
    resolved_debits.append(dict(**review['witness'], remaining_moves=remaining, action_id=action_id,
                                recovery_review=dict(file=review_path.relative_to(ROOT).as_posix(),
                                                     sha256=hashlib.sha256(review_path.read_bytes()).hexdigest())))
elif a.automatic_debit_witness:
    assert manual and len(debits) == a.auto_debits - 1
    run = ROOT / s['continuous_driver']['evidence']
    events = [json.loads(line) for line in (run/'Decisions.jsonl').read_text(encoding='utf-8').splitlines()]
    batch = next(row for row in reversed(events) if row['phase'] == 'batch_finished')
    outcome = batch['outcome']
    assert batch['level'] == a.level and outcome.get('acceptance_unresolved')
    assert (outcome['accepted'], outcome['dispatched']) == (len(debits), a.auto_debits)
    label = f'Continuous_L{a.level}_A{a.attempt}_G{batch["group"]}'
    decisions = [row for row in journal if row.get('label') == label]
    last_decision = next(row for row in reversed(decisions) if row['phase'] == 'decision')
    transport = next(row for row in reversed(decisions) if row['phase'] == 'transport_completed')
    assert transport['utc'] > last_decision['utc']
    action_id = transport['receipt']['action_id']
    (dispatch,) = [row for row in rows if row.get('action_id') == action_id and row.get('phase') == 'dispatch_result']
    assert dispatch['dispatch_status'] == 'adb_completed'
    frame = (ROOT / a.automatic_debit_witness).resolve()
    assert frame.is_relative_to(cli.out/'Screens')
    (witness,) = [row for row in rows if row.get('phase') == 'capture' and (cli.out/row['file']).resolve() == frame]
    (manual_before,) = [row for row in rows if row.get('phase') == 'capture'
                        and row.get('action_id') == manual[0]['action_id'] and row.get('label','').endswith('_before')]
    assert dispatch['utc'] < witness['utc'] <= manual_before['utc']
    intervening = [row for row in rows if dispatch['utc'] < row['utc'] < manual_before['utc']
                   and row.get('phase') == 'dispatch_result' and row.get('dispatch_status') == 'adb_completed']
    assert not intervening
    remaining = a.opening - a.auto_debits
    assert last_decision['expected'] == remaining + 1
    for capture in (witness, manual_before):
        source = cli.out / capture['file']
        assert hashlib.sha256(source.read_bytes()).hexdigest() == capture['sha256']
        assert counter.read(Image.open(source).convert('RGB'))['moves'] == remaining
    resolved_debits.append(dict(file=frame.relative_to(ROOT).as_posix(),sha256=witness['sha256'],
                                group=batch['group'],remaining_moves=remaining,action_id=action_id))
elif manual and len(debits) < a.auto_debits:
    run = ROOT / s['continuous_driver']['evidence']
    events = [json.loads(line) for line in (run/'Decisions.jsonl').read_text(encoding='utf-8').splitlines()]
    for batch, observation in zip(events, events[1:]):
        if (batch['phase'], observation['phase']) != ('batch_finished', 'native_debit_resolved'):
            continue
        outcome = batch['outcome']
        if batch['level'] != a.level or not outcome.get('acceptance_unresolved'):
            continue
        label = f'Continuous_L{a.level}_A{a.attempt}_G{batch["group"]}'
        group = [row for row in journal if row.get('label') == label]
        transports = [row for row in group if row['phase'] == 'transport_completed']
        if not transports or transports[-1]['utc'] >= batch['utc']:
            continue
        assert outcome['accepted'] == sum(row['phase'] == 'exact_debit_observed' for row in group)
        assert outcome['dispatched'] == len(transports) == outcome['accepted'] + 1
        decision = next(row for row in reversed(group) if row['phase'] == 'decision')
        action_id = transports[-1]['receipt']['action_id']
        (dispatch,) = [row for row in rows if row.get('action_id') == action_id and row['phase'] == 'dispatch_result']
        assert dispatch['dispatch_status'] == 'adb_completed'
        frame = Path(observation['frame']).resolve()
        assert frame.is_relative_to(cli.out/'Screens')
        (capture,) = [row for row in rows if row['phase'] == 'capture' and (cli.out/row['file']).resolve() == frame]
        assert decision['utc'] < dispatch['utc'] < capture['utc'] <= observation['utc']
        assert not any(row['phase'] == 'dispatch_result' and row.get('dispatch_status') == 'adb_completed'
                       and dispatch['utc'] < row['utc'] < capture['utc'] for row in rows)
        remaining = observation['moves']
        assert observation['level'] == a.level and remaining == decision['expected'] - 1
        assert hashlib.sha256(frame.read_bytes()).hexdigest() == capture['sha256']
        assert counter.read(Image.open(frame).convert('RGB'))['moves'] == remaining
        resolved_debits.append(dict(file=frame.relative_to(ROOT).as_posix(),sha256=capture['sha256'],
                                    group=batch['group'],remaining_moves=remaining,action_id=action_id))
    opening = a.opening - a.manual_opening_count
    assert sorted([row['expected_next'] for row in debits] + [row['remaining_moves'] for row in resolved_debits]) == list(range(opening - a.auto_debits, opening))
assert len(debits) + len(resolved_debits) == a.auto_debits

def reviewed_video_frame(review, action, home_level=None):
    assert review['action_id'] == action['action_id']
    frame_pin, video_pin = review['frame'], review['video']
    frame = (ROOT / frame_pin['file']).resolve()
    video = (ROOT / video_pin['file']).resolve()
    study = B / 'Derived' / ('Campaign' + span_for_state(s))
    assert frame.is_relative_to(study) and video.is_relative_to(cli.out / 'Video')
    assert hashlib.sha256(frame.read_bytes()).hexdigest() == frame_pin['sha256']
    assert hashlib.sha256(video.read_bytes()).hexdigest() == video_pin['sha256']
    video_rows = [r for r in rows if r.get('file') and (cli.out / r['file']).resolve() == video]
    (start,) = [r for r in video_rows if r['phase'] == 'video_segment_begin']
    final_segment_phases = ('video_segment_saved', 'video_segment_recovered')
    assert any(r['phase'] in final_segment_phases and r['sha256'] == video_pin['sha256'] for r in video_rows)
    (before,) = [r for r in rows if r.get('action_id') == action['action_id'] and r['phase'] == 'before']
    observed = dt.datetime.fromisoformat(start['utc']) + dt.timedelta(seconds=frame_pin['pts_seconds'])
    if action.get('after') is None:
        assert dt.datetime.fromisoformat(review['dispatch_utc']) <= observed
    upper_bound = dt.datetime.fromisoformat(action['utc'])
    if 'post_action_home' in review:
        assert home_level is not None
        home_pin = review['post_action_home']
        home = (ROOT / home_pin['file']).resolve()
        assert home.is_relative_to(cli.out / 'Screens')
        (capture,) = [r for r in rows if r['phase'] == 'capture' and (cli.out / r['file']).resolve() == home]
        assert hashlib.sha256(home.read_bytes()).hexdigest() == home_pin['sha256'] == capture['sha256']
        assert HomeLevelReader(ROOT).read(Image.open(home).convert('RGB'))['level'] == home_level
        assert action['utc'] < capture['utc']
        assert not any(r['phase'] == 'dispatch_result' and r.get('dispatch_status') == 'adb_completed'
                       and r.get('action_id') != action['action_id'] and before['utc'] < r['utc'] < capture['utc']
                       for r in rows)
        upper_bound = dt.datetime.fromisoformat(capture['utc'])
    assert dt.datetime.fromisoformat(before['utc']) <= observed <= upper_bound
    return frame

for i,row in enumerate(manual[:-1]):
    applied_automatic = a.auto_debits if i >= a.manual_opening_count else 0
    expected=a.opening-applied_automatic-i-1+(added if continued and i>=continued['base_manual_count'] else 0)
    frame = row['after']
    if expected == 0 and continued and 'base_zero_hud' in continued:
        frame = reviewed_video_frame(continued['base_zero_hud'], row)
    reading=counter.read(Image.open(frame).convert('RGB'))
    assert reading['moves']==expected
final_review = None
if not manual:
    assert a.final_hud_review is None
    from reviewed_automatic_finish import final_frame
    commands=[r for r in journal if r.get('phase')=='transport_completed' and r.get('label','').startswith(f'Continuous_L{a.level}_A{a.attempt}_')]
    completed={r['action_id'] for r in rows if r.get('phase')=='dispatch_result' and r.get('dispatch_status')=='adb_completed'}
    final_auto=Path(final_frame(a.opening,a.used,a.final_hud_moves,debits,commands,completed))
    assert final_auto.is_relative_to(cli.out/'Screens')
    assert counter.read(Image.open(final_auto).convert('RGB'))['moves']==a.final_hud_moves
elif a.final_hud_moves is None:
    last=HomeLevelReader(ROOT).read(Image.open(manual[-1]['after']).convert('RGB'))
    assert last['level']==a.level+1
else:
    assert a.final_hud_moves==total-a.used
    if a.final_hud_review:
        review_path = (ROOT / a.final_hud_review).resolve()
        study_root = B / 'Derived' / ('Campaign' + span_for_state(s))
        assert review_path.is_relative_to(study_root)
        final_review = json.loads(review_path.read_bytes())
        assert (final_review['level'], final_review['attempt']) == (a.level, a.attempt)
        if final_timeout:
            assert final_review['post_action_home'] and final_review['dispatch_utc'] == final_timeout['dispatch_utc']
            assert final_review['capture_timeout_utc'] == final_timeout['screenshot_timeout_utc']
        final_path = reviewed_video_frame(final_review, manual[-1], home_level=a.level + 1)
    else:
        final_path = Path(manual[-1]['after'])
    last=counter.read(Image.open(final_path).convert('RGB'))
    assert last['moves']==a.final_hud_moves
receipt=ROOT/s['continuous_driver']['evidence']/f'L{a.level}_A{a.attempt}_NativeHomeWin.json'
assert not receipt.exists()
record=dict(level=a.level,attempt=a.attempt,result='win',opening_moves=a.opening,used_moves=a.used,
    remaining_moves_inferred=total-a.used,exact_debits_observed=a.used if a.final_hud_moves is not None else a.used-1,dispatched=a.used,
    last_dispatch_unresolved=a.final_hud_moves is None,owned_starters_selected_by_controller=[],in_level_tools_used=[],paid_continues=0,
    home=homes[-1],additional_home_witness=homes[0],
    manual_gestures=[dict(action_id=r['action_id'],label=r['label'],after=r['after']) for r in manual],
    qualification=a.note+' Automatic debits and all positive manual after-counters checked. NativeHomeN+1 verified twice. '+('Final gameplayHUD counter also checked; all dispatched moves have exact debit proof.' if a.final_hud_moves is not None else 'Final input reaches Home; its debit is not separately witnessed and unused moves are inferred.')+' No tools or paidContinue used.')
if non_debit_witnesses:
    record.update(manual_non_debit_gestures=non_debit_witnesses,
                  confirmed_non_debit_commands=len(non_debit_witnesses),
                  transport_commands=a.used+len(non_debit_witnesses))
if resolved_debits:
    record['resolved_automatic_debits'] = resolved_debits
if a.manual_opening_count:
    record['manual_opening_moves'] = a.manual_opening_count
if not manual:
    record.update(final_hud=dict(file=final_auto.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(final_auto.read_bytes()).hexdigest()),automatic_only=True)
if final_review:
    record.update(final_hud=final_review['frame'], final_hud_recording=final_review['video'],
                  final_hud_review=dict(file=review_path.relative_to(ROOT).as_posix(),
                                        sha256=hashlib.sha256(review_path.read_bytes()).hexdigest()))
if final_timeout:
    record['final_capture_timeout'] = final_timeout
if a.entry_review:
    entry_path=(ROOT/a.entry_review).resolve();assert entry_path.is_relative_to(B/'Derived'/('Campaign'+span_for_state(s)))
    entry=json.loads(entry_path.read_bytes());assert (entry['level'],entry['attempt'],entry['settled_opening_moves'])==(a.level,a.attempt,a.opening)
    for source in entry['sources']:assert hashlib.sha256((ROOT/source['file']).read_bytes()).hexdigest()==source['sha256']
    record.update(external_entry_review=dict(file=entry_path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(entry_path.read_bytes()).hexdigest()),owned_starters_selected_before_resume=entry['owned_starters_selected'])
if a.tool_review:
    tool_path=(ROOT/a.tool_review).resolve();assert tool_path.is_relative_to(ROOT/'Verification/Evidence/MatchVillains237')
    tool=json.loads(tool_path.read_bytes());assert (tool['level'],tool['attempt'])==(a.level,a.attempt)
    for source in tool['sources']:assert hashlib.sha256((ROOT/source['file']).read_bytes()).hexdigest()==source['sha256']
    record.update(in_level_tools_used=tool['in_level_tools_used'],tool_review=dict(file=tool_path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(tool_path.read_bytes()).hexdigest()))
    record['qualification']=record['qualification'].replace('No tools or paidContinue used.','No paidContinue; attached tool review records inventory and counters.').replace('No paid continuation or tool.','No paid continuation; attached tool review records inventory and counters.')
    if record.get('automatic_only'):record.update(automatic_only=False,all_charged_moves_automatic=True)
if continued:
    record.update(added_moves=added,total_available_moves=total,paid_continues=1,continue_cost_earned_coins=900,
        continue_review=dict(file=cp.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(cp.read_bytes()).hexdigest()))
    record['qualification']=record['qualification'].replace('No tools or paidContinue used.','One900earnedcoinContinue; attached budget and tool reviews record use.').replace('No paidContinue; attached tool review records inventory and counters.','One900earnedcoinContinue; attached budget and tool reviews record use.')
receipt.write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
assert state_path.read_bytes()==old
s.update(updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(),cleared_through=a.level,current_level=a.level+1,
    current_attempt=1,active_exec_session=None,continuous_last_frame=homes[-1]['file'],manual_settlement=receipt.relative_to(ROOT).as_posix(),
    notes=f"NativeHome{a.level+1} confirmed twice after reviewed manual finish. Continue toward{s['target_level']}.")
for path in (state_path,B/f'Derived/Campaign{span_for_state(s)}/Progress.json'):
    path.write_text(json.dumps(s,indent=2)+'\n',encoding='utf-8')
review=P/'ReviewBeforeLastMoves.json'
if review.exists():
    value=json.loads(review.read_bytes())
    assert (value['level'],value['attempt'])==(a.level,a.attempt)
    review.rename(B/f'Derived/Campaign{span_for_state(s)}/L{a.level}_A{a.attempt}_LastMovesReview.json')
print(json.dumps(dict(level=a.level,next_level=a.level+1,receipt=str(receipt),used=a.used,unused_inferred=total-a.used)))
