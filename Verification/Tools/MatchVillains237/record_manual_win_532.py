"""Reconcile the recorded manual finish with two fresh native Home533 frames."""
from pathlib import Path
import datetime as dt
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[3]
PROPOSALS = ROOT / '.verification-cache/MatchVillains237/Proposals'
BASE = ROOT / 'Verification/Evidence/MatchVillains237'
sys.path[:0] = [str(PROPOSALS),str(Path(__file__).parent),str(PROPOSALS/'MaintenanceToolkit')]
from PIL import Image
from native_home_level400 import HomeLevelReader
from play_native_moves import GuardedCLI
from bluestacks_target import BlueStacksTarget
from maintenance_common import WindowsBackend

state_path = PROPOSALS/'CurrentContinuation.json'
old = state_path.read_bytes()
state = json.loads(old)
assert state['current_level'] == 532 and state['current_attempt'] == 9
assert WindowsBackend().pid_absent(state['continuous_driver']['pid'])
epoch = state['emulator']
target = BlueStacksTarget(epoch['serial'],epoch['pid'],r'C:\Program Files\BlueStacks_polar\HD-Player.exe',
    epoch['filetime'],epoch['boot'],BASE/'Setup/ADBBlueStacksPrivateAuthHold.json')
target.require_released()
cli = GuardedCLI(target,ROOT/'.verification-cache/MatchVillains237/IsolatedADB/mv237-adb.exe',server_port=5047)
reader = HomeLevelReader(ROOT)
homes = []
for index in range(2):
    frame = cli.capture(f'L532_A9_VerifiedHome533_{index}')
    reading = reader.read(Image.open(frame).convert('RGB'))
    assert reading['level'] == 533
    homes.append(dict(file=frame.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(frame.read_bytes()).hexdigest(),reading=reading))
rows = [json.loads(line) for line in (cli.out/'Actions.jsonl').read_text(encoding='utf-8').splitlines()]
labels = {row['action_id']:row['label'] for row in rows
          if row.get('action_id') and 'L532_A9_M' in row.get('label','')}
manual = [dict(row,label=labels[row['action_id']]) for row in rows
          if row.get('phase') == 'after' and row.get('action_id') in labels]
assert len(manual) == 6 and all(row['dispatch_status'] == 'adb_completed' for row in manual)
out = ROOT / state['continuous_driver']['evidence']
receipt = out/'L532_A9_NativeHomeWin.json'
record = dict(level=532,attempt=9,result='win',opening_moves=18,used_moves=18,remaining_moves=0,
    exact_debits_observed=17,dispatched=18,last_dispatch_unresolved=False,
    owned_starters_selected_by_controller=[],in_level_tools_used=[],paid_continues=0,
    home=homes[-1],additional_home_witness=homes[0],
    manual_gestures=[dict(action_id=r['action_id'],label=r['label'],after=r['after']) for r in manual],
    qualification='Twelve automated gestures, followed by six reviewed manual gestures. The six-move paused frame resolves automated gesture12. Manual after-frames show5,4,3,2,1. Final Rocket from1move reaches nativeHome533, verified twice. Zero unused moves is inferred from that final1move gesture, not a retained zero-counter HUD frame. No tool or paidContinue used.')
with receipt.open('x',encoding='utf-8') as stream:
    stream.write(json.dumps(record,indent=2)+'\n')
assert state_path.read_bytes() == old
state.update(updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(),cleared_through=532,current_level=533,
    current_attempt=1,active_exec_session=None,continuous_last_frame=homes[-1]['file'],
    manual_settlement=receipt.relative_to(ROOT).as_posix(),
    notes='NativeHome533 confirmed twice after18move level532 attempt9. Manual final six gestures are separately recorded. UnlimitedLives and timedTNT visible; continue toward600.')
for path in (state_path,BASE/'Derived/Campaign501_600/Progress.json'):
    path.write_text(json.dumps(state,indent=2)+'\n',encoding='utf-8')
pause = cli.out/'PauseGameplay.flag'
assert pause.read_text().startswith('Pause for direct strategy review on level532 attempt9.')
pause.rename(BASE/'Derived/Campaign501_600/L532_A9_StrategyPause.flag')
print(json.dumps(dict(status='native_manual_win_reconciled',level=532,next_level=533,receipt=str(receipt),home=homes[-1]['file'])))
