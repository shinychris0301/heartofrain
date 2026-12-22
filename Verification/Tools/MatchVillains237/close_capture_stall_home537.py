"""One exact-host normal close after archiving a Home537 capture interruption."""
from pathlib import Path
import datetime as dt
import json
import shutil
import sys

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path[:0]=[str(P/'MaintenanceToolkit'),str(Path(__file__).parent)]
from bluestacks_target import process_identity
from maintenance_common import StudyPaths,Target,WindowsBackend,exact_host,unique_main_window,file_sha,write_immutable

state=json.loads((P/'CurrentContinuation.json').read_bytes())
e=state['emulator']
assert (state['cleared_through'],state['current_level'],state['current_attempt'])==(536,537,5)
assert (e['pid'],e['filetime'],e['boot'])==(10520,134416210132707655,'15070400-3eb6-4f8a-b1ba-3379fb753357')
paths=StudyPaths(ROOT)
target=Target(e['serial'],e['pid'],r'C:\Program Files\BlueStacks_polar\HD-Player.exe',e['filetime'],e['boot'])
video_path=paths.state(target)
video=json.loads(video_path.read_bytes())
assert video['status']=='error' and video['bluestacks_target']==target.record()
for pid in (state['continuous_driver']['pid'],video['host_pid']):
    try:process_identity(pid)
    except RuntimeError:pass
    else:raise RuntimeError('Controller/recorder remains present')
folder=paths.setup/'Capture537Home'
folder.mkdir(exist_ok=True)
receipt=folder/'Close.json'
assert not receipt.exists()
archive=folder/'OriginalVideoState.json'
assert not archive.exists()
archive.write_bytes(video_path.read_bytes())
epoch=paths.epoch(target)
preserved=epoch/'Video/MV237_20261213T092656_077290400_0001_InterruptedPreserved.mp4'
assert preserved.is_file() and preserved.stat().st_size==8815002
canonical=epoch/video['pending']['file']
assert not canonical.exists()
shutil.copyfile(preserved,canonical)
assert file_sha(preserved)==file_sha(canonical)
screen=epoch/'Screens/20261213T092732_947535300_Home537_ClaimPanelReview_before.png'
assert screen.is_file()
backend=WindowsBackend()
exact_host(backend,target,'bdca1c9a8441a01bf0896cd05b7eddf7924fe9881ebd73eadb2c6226911ee493')
window=unique_main_window(backend,target)
handle=backend.open_wait_handle(target)
record=dict(utc=dt.datetime.now(dt.timezone.utc).isoformat(),target=target.record(),
    source_status='error',source_state=str(video_path),source_state_sha256=file_sha(video_path),
    journal_sha256=file_sha(epoch/'Actions.jsonl'),original_video_state=dict(file=str(archive),sha256=file_sha(archive)),
    pending_original=dict(remote=video['pending']['remote'],file=str(canonical),sha256=file_sha(canonical),bytes=canonical.stat().st_size,
                          qualification='Readable37.5698-second MP4 copied before close; recording stalls at the last Home-panel tap. Guest original retained.'),
    last_screen=dict(file=str(screen),sha256=file_sha(screen)),executed=False,
    scope='One exact-host WM_CLOSE. NativeHome537 verified after537A4 loss, no active attempt. Subsequent IcyBlocks inspection returnedHome; Claim-panel tap dispatched but after-frame timed out. Reward unverified. No forced termination, reset or other workload changes.')
try:
    record.update(backend.send_close(window['hwnd']))
    record['executed']=True
    record['wait_result']=backend.wait_exit(handle)
    record['listener_owners_after']=backend.listeners(6610)
    record['status']='CLOSED_WITH_ARCHIVED_RECORDING_ERROR' if record['wait_result']==0 and record['listener_owners_after']==[] else 'NOT_CONFIRMED'
finally:backend.close_handle(handle)
write_immutable(receipt,record)
print(json.dumps(record),flush=True)
