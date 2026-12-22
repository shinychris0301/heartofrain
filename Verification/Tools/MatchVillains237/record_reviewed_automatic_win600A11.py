"""Settle the source-verified automatic600A11 win after its new Journey handoff."""
from pathlib import Path
from datetime import datetime, timezone
import json, hashlib, sys
from PIL import Image

R=Path(__file__).resolve().parents[3]
P=R/'.verification-cache/MatchVillains237/Proposals'
B=R/'Verification/Evidence/MatchVillains237'
sys.path[:0]=[str(P),str(Path(__file__).parent),str(P/'MaintenanceToolkit')]
from maintenance_common import WindowsBackend
from bluestacks_target import BlueStacksTarget
from play_native_moves import GuardedCLI
from native_home_level400 import HomeLevelReader
from stopped_continuous_controller400 import require_stopped
import accelerated_campaign_v151 as pilot

state_path=P/'CurrentContinuation.json'
old=state_path.read_bytes();s=json.loads(old)
assert (s['current_level'],s['current_attempt'],s['cleared_through'])==(600,11,599)
assert s['active_exec_session'] is None
require_stopped(s)
run=R/s['continuous_driver']['evidence']
assert run.name=='20261215T134231_373246'
receipt=run/'L600_A11_NativeHomeWin.json'
assert not receipt.exists()
e=s['emulator']
t=BlueStacksTarget(e['serial'],e['pid'],r'C:\Program Files\BlueStacks_polar\HD-Player.exe',e['filetime'],e['boot'],B/'Setup/ADBBlueStacksPrivateAuthHold.json')
t.require_released()
cli=GuardedCLI(t,R/'.verification-cache/MatchVillains237/IsolatedADB/mv237-adb.exe',server_port=5047)
epoch=cli.out
native=epoch/'Fullscreen600Decisions.jsonl'
rows=[json.loads(x) for x in native.read_text(encoding='utf-8').splitlines()]
prefix='Continuous_L600_A11_G'
rows=[x for x in rows if x.get('label','').startswith(prefix)]
debits=[x for x in rows if x['phase']=='exact_debit_observed']
commands=[x for x in rows if x['phase']=='transport_completed']
assert len(commands)==len(debits)==17
assert [x['expected_next'] for x in debits]==list(range(16,-1,-1))
assert not any(x['phase']=='confirmed_non_debit' for x in rows)
driver=[json.loads(x) for x in (run/'Decisions.jsonl').read_text(encoding='utf-8').splitlines()]
assert not any(x.get('phase')=='owned_starter_selected' for x in driver)
batch=[x['outcome'] for x in driver if x.get('phase')=='batch_finished']
assert len(batch)==1 and batch[0]['accepted']==batch[0]['dispatched']==17
assert batch[0]['expected_next']==0 and not batch[0]['acceptance_unresolved']
pilot.PINS=R/s['reference_counter_pins']
final=Path(debits[-1]['frame'])
assert pilot.Reader().read(Image.open(final).convert('RGB'))['moves']==0

def pin(path):
    path=Path(path)
    return dict(file=path.relative_to(R).as_posix(),sha256=hashlib.sha256(path.read_bytes()).hexdigest())

reader=HomeLevelReader(R);homes=[]
for i in range(2):
    frame=cli.capture(f'L600_A11_VerifiedHome601_{i}')
    reading=reader.read(Image.open(frame).convert('RGB'))
    assert reading['level']==601
    homes.append(dict(**pin(frame),reading=reading))
actions=[json.loads(x) for x in (epoch/'Actions.jsonl').read_text(encoding='utf-8').splitlines()]
completed={x['action_id'] for x in actions if x.get('phase')=='dispatch_result' and x.get('dispatch_status')=='adb_completed'}
assert all(x['receipt']['action_id'] in completed for x in commands)
record=dict(level=600,attempt=11,result='win',opening_moves=17,used_moves=17,
    remaining_moves_inferred=0,exact_debits_observed=17,dispatched=17,
    last_dispatch_unresolved=False,transport_commands=17,confirmed_non_debit_commands=0,
    owned_starters_selected_by_controller=[],in_level_tools_used=[],paid_continues=0,ads_used=0,
    home=homes[-1],additional_home_witness=homes[0],final_hud=pin(final),
    all_five_goal_checks_visually_reviewed=True,
    layout=pin(run/'Level600_A11_ReviewedGroup0.json'),
    frozen_native_decisions=pin(native),frozen_driver_decisions=pin(run/'Decisions.jsonl'),
    settlement_source=pin(Path(__file__)),
    qualification='17 exact automatic debits from17to0; all five final HUD goals visibly checked. Final RocketH4,2 toFlyer4,3 completed PinkGems9. New Flamin Bandido Journey interrupted automatic Home reading; reviewed slider/earned welcome claim completed handoff. Two fresh source-pinned literalHome601 captures verify saved clear. No selected starter, tool, ad or paidContinue. Existing contact metadata loaded; no isolated benefit or minimum-time claim. Postclear menus are excluded from board move count.')
assert state_path.read_bytes()==old
with receipt.open('x',encoding='utf-8') as f:f.write(json.dumps(record,indent=2)+'\n')
s.update(updated_utc=datetime.now(timezone.utc).isoformat(),cleared_through=600,current_level=601,
    current_attempt=1,active_exec_session=None,continuous_last_frame=homes[-1]['file'],
    manual_settlement=receipt.relative_to(R).as_posix(),pause_reason=None,
    notes='Clear600 verified by final0/all-check HUD and two freshHome601 witnesses. Do not start601; finalize native recording and reference audit.')
for path in (state_path,B/'Derived/Campaign501_600/Progress.json'):
    path.write_bytes((json.dumps(s,indent=2)+'\n').encode())
print(json.dumps(dict(cleared_through=600,current_level=601,receipt=receipt.relative_to(R).as_posix(),exact_moves=17,home=homes[-1]['file'])))
