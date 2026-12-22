"""Finish loss bookkeeping after a recorded retry close reached Home behind a tooltip.

No input is sent. Requires the prior close, a native loss receipt and two fresh
same-level Home readings. Never increments an already reconciled attempt.
"""
from pathlib import Path
import datetime as dt
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[3]
PROPOSALS = ROOT/'.verification-cache/MatchVillains237/Proposals'
BASE = ROOT/'Verification/Evidence/MatchVillains237'
sys.path[:0] = [str(PROPOSALS),str(Path(__file__).parent),str(PROPOSALS/'MaintenanceToolkit')]
from PIL import Image
from native_home_level400 import HomeLevelReader
from bluestacks_target import BlueStacksTarget
from play_native_moves import GuardedCLI
from maintenance_common import WindowsBackend

path = PROPOSALS/'CurrentContinuation.json'
old = path.read_bytes()
state = json.loads(old)
level,attempt = state['current_level'],state['current_attempt']
assert WindowsBackend().pid_absent(state['continuous_driver']['pid'])
run = ROOT/state['continuous_driver']['evidence']
loss_file = run/f'L{level}_A{attempt}_NativeLoss.json'
loss = json.loads(loss_file.read_bytes())
assert (loss['level'],loss['attempt'],loss['result']) == (level,attempt,'loss')
e = state['emulator']
target = BlueStacksTarget(e['serial'],e['pid'],r'C:\Program Files\BlueStacks_polar\HD-Player.exe',
    e['filetime'],e['boot'],BASE/'Setup/ADBBlueStacksPrivateAuthHold.json')
target.require_released()
cli = GuardedCLI(target,ROOT/'.verification-cache/MatchVillains237/IsolatedADB/mv237-adb.exe',server_port=5047)
result_path = cli.out/f'ReturnHomeAfterLoss_L{level}_A{attempt}.json'
assert not result_path.exists()
close_frames = sorted((cli.out/'Screens').glob(f'*_L{level}_A{attempt}_ReturnHomeForShortSession_CloseRetry_after.png'))
assert len(close_frames) == 1
reader = HomeLevelReader(ROOT)
homes = []
for index in range(2):
    frame = cli.capture(f'L{level}_A{attempt}_RecoveredHome_{index}')
    reading = reader.read(Image.open(frame).convert('RGB'))
    assert reading['level'] == level
    homes.append(dict(file=frame.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(frame.read_bytes()).hexdigest(),reading=reading))
assert path.read_bytes() == old
record = dict(level=level,failed_attempt=attempt,next_attempt=attempt+1,
    result='native_loss_returned_to_same_home',loss_receipt=dict(file=loss_file.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(loss_file.read_bytes()).hexdigest()),
    prior_recorded_retry_close=close_frames[0].relative_to(ROOT).as_posix(),home=homes[-1],additional_home_witness=homes[0],
    qualification='Read-only completion of interrupted return bookkeeping. The prior close was already dispatched; an event tooltip obscured the Level label. Two fresh Home readings agree. No replayed decline/close, game input, claim or purchase.')
with result_path.open('x',encoding='utf-8') as stream:
    stream.write(json.dumps(record,indent=2)+'\n')
state.update(updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(),current_attempt=attempt+1,
    continuous_last_frame=homes[-1]['file'],last_failed_attempt_returned_home=dict(file=result_path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(result_path.read_bytes()).hexdigest()),
    notes=f'Native loss on{level} attempt{attempt} returned Home; interrupted receipt reconciled without further input. Attempt{attempt+1} is next.')
for destination in (path,BASE/'Derived/Campaign501_600/Progress.json'):
    destination.write_text(json.dumps(state,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(status='interrupted_return_reconciled',level=level,next_attempt=attempt+1,receipt=str(result_path))))
