"""Archive the observed absent research host and prepare an exact-guest recovery."""
from pathlib import Path
import datetime as dt
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
B=ROOT/'Verification/Evidence/MatchVillains237'
sys.path[:0]=[str(P/'MaintenanceToolkit'),str(Path(__file__).parent)]
from bluestacks_target import process_identity, listener_owners, BlueStacksTarget

state=json.loads((P/'CurrentContinuation.json').read_bytes())
e=state['emulator']
assert (state['cleared_through'],state['current_level'],state['current_attempt'])==(547,548,6)
assert (e['pid'],e['filetime'],e['boot'])==(31596,134416376565969601,'5d24189a-5a61-4194-a4ad-0c382164501c')
try:process_identity(e['pid'])
except RuntimeError:pass
else:raise RuntimeError('Old exact host still running')
assert not listener_owners(6610)
target=BlueStacksTarget(e['serial'],e['pid'],r'C:\Program Files\BlueStacks_polar\HD-Player.exe',e['filetime'],e['boot'],B/'Setup/ADBBlueStacksPrivateAuthHold.json')
epoch=B/'ADBBlueStacks'/('Boot_'+e['boot'])
source=epoch/('VideoState_bluestacks_'+e['boot']+'_adb5047.json')
recorder=json.loads(source.read_bytes())
assert recorder['status']=='error' and recorder['bluestacks_target']==target.record()
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
folder=B/'Setup/UnexpectedExit548Home'
folder.mkdir(exist_ok=True)
out=folder/'Observation.json'
assert not out.exists()
record=dict(utc=dt.datetime.now(dt.timezone.utc).isoformat(),
    status='UNEXPECTED_EXIT_WITH_ARCHIVED_RECORDING_ERROR',target=target.record(),
    source_status='error',source_state=str(source),source_state_sha256=sha(source),
    journal_sha256=sha(epoch/'Actions.jsonl'),pending=recorder.get('pending'),
    qualification='Research host observed absent, isolated serial offline and port6610 unowned. No close or kill was issued by Root. Recorder reported lost exact-game focus at13:23UTC. Shop scrolls preceded the exit; subsequent attempted Home tap was blocked before input. Campaign checkpoint remainsHome548,nextattempt6. Original recorder state and journal preserved; pending guest media must be recovered after restart.')
out.write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')
source_text=(P/'recover_capture537home.py').read_text(encoding='utf-8')
source_text=source_text.replace('(536,537,5)','(547,548,6)')
source_text=source_text.replace("(10520,134416210132707655,'15070400-3eb6-4f8a-b1ba-3379fb753357')",repr((e['pid'],e['filetime'],e['boot'])).replace(', ',','))
source_text=source_text.replace('Capture537Home/LateNormalCloseConfirmed.json','UnexpectedExit548Home/Observation.json')
source_text=source_text.replace('CLOSED_WITH_ARCHIVED_RECORDING_ERROR','UNEXPECTED_EXIT_WITH_ARCHIVED_RECORDING_ERROR')
source_text=source_text.replace('537Home','548Home').replace('537home','548home').replace('Home537','Home548')
source_text=source_text.replace('after archived ADB capture timeout','after separately observed unexpected research-host exit')
helper=P/'recover_unexpected_exit548home.py'
assert not helper.exists()
compile(source_text,str(helper),'exec')
helper.write_text(source_text,encoding='utf-8')
print(json.dumps(dict(observation=str(out),recovery=str(helper))))
