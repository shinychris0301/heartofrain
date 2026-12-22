"""Reconcile a retry stopped by zero lives without counting a played attempt.

No input. Two fresh native Home captures and the previous immutable loss are
required; the current next-attempt number is preserved.
"""
from pathlib import Path
import datetime as dt
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[3]
P = ROOT / '.verification-cache/MatchVillains237/Proposals'
sys.path[:0] = [str(P), str(P/'MaintenanceToolkit')]
from PIL import Image
from native_home_level400 import HomeLevelReader
from maintenance_common import WindowsBackend
from bluestacks_target import BlueStacksTarget
from play_native_moves import GuardedCLI
from campaign_range import MAX_RESEARCH_TARGET, span_for_state

path = P/'CurrentContinuation.json'
raw = path.read_bytes()
state = json.loads(raw)
level, attempt = state['current_level'], state['current_attempt']
assert 501 <= level <= MAX_RESEARCH_TARGET and attempt > 1
span = span_for_state(state)
assert WindowsBackend().pid_absent(state['continuous_driver']['pid'])
run = ROOT/state['continuous_driver']['evidence']
loss_path = run/f'L{level}_A{attempt-1}_NativeLoss.json'
loss = json.loads(loss_path.read_bytes())
assert (loss['level'], loss['attempt'], loss['result']) == (level, attempt-1, 'loss')
assert not (run/f'L{level}_A{attempt}_ReviewedGroup0.json').exists()
e = state['emulator']
target = BlueStacksTarget(e['serial'], e['pid'], r'C:\Program Files\BlueStacks_polar\HD-Player.exe',
    e['filetime'], e['boot'], ROOT/'Verification/Evidence/MatchVillains237/Setup/ADBBlueStacksPrivateAuthHold.json')
target.require_released()
cli = GuardedCLI(target, ROOT/'.verification-cache/MatchVillains237/IsolatedADB/mv237-adb.exe', server_port=5047)
homes = []
for i in range(2):
    frame = cli.capture(f'L{level}_BlockedRetryHome_{i}')
    reading = HomeLevelReader(ROOT).read(Image.open(frame).convert('RGB'))
    assert reading['level'] == level
    homes.append(dict(file=frame.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(frame.read_bytes()).hexdigest(), reading=reading))
out = run/f'L{level}_A{attempt}_BlockedByLivesReturnedHome.json'
assert not out.exists() and path.read_bytes() == raw
receipt = dict(level=level, next_attempt=attempt, attempted_play=False, home=homes,
    previous_loss=dict(file=loss_path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(loss_path.read_bytes()).hexdigest()),
    qualification='Retry activation opened More Lives instead of gameplay. Controller exited before reviewed gameplay group. Root dismissed the life dialog and failed-level panel. Two native same-level Home readings agree; next attempt unchanged. No game input or claim in this reconciliation.')
out.write_text(json.dumps(receipt,indent=2)+'\n',encoding='utf-8')
state.update(updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(),continuous_last_frame=homes[-1]['file'],
    blocked_retry_return=dict(file=out.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(out.read_bytes()).hexdigest()),
    notes=f'Home{level}; next attempt{attempt} remains unplayed after zero-life retry gate. Target{span.split("_")[1]} active.')
for destination in [path, ROOT/f'Verification/Evidence/MatchVillains237/Derived/Campaign{span}/Progress.json']:
    destination.write_text(json.dumps(state,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(receipt=str(out),next_attempt=attempt)))
