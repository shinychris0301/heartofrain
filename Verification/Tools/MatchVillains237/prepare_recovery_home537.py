"""Bind the existing archived-error recovery workflow to the confirmed537 close."""
from pathlib import Path
import datetime as dt
import hashlib
import json
import sys

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
sys.path[:0]=[str(P/'MaintenanceToolkit'),str(Path(__file__).parent)]
from bluestacks_target import process_identity,listener_owners

folder=ROOT/'Verification/Evidence/MatchVillains237/Setup/Capture537Home'
prior=folder/'Close.json'
record=json.loads(prior.read_bytes())
assert record['executed'] and record['send_return']==1
try:process_identity(10520)
except RuntimeError:pass
else:raise RuntimeError('Old research host still exists')
assert listener_owners(6610)==[]
record.update(status='CLOSED_WITH_ARCHIVED_RECORDING_ERROR',process_absent=True,
    listener_owners_after=[],confirmed_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
    prior_close=prior.relative_to(ROOT).as_posix(),prior_close_sha256=hashlib.sha256(prior.read_bytes()).hexdigest())
confirmed=folder/'LateNormalCloseConfirmed.json'
assert not confirmed.exists()
confirmed.write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8')

source=(P/'recover_capture417a1.py').read_text(encoding='utf-8')
assert '(416,417,1)' in source
source=source.replace('(416,417,1)','(536,537,5)')
source=source.replace("(33700,134412740831128208,'acb110fa-d450-4ce7-a0ee-a79bf1fbf923')",
    "(10520,134416210132707655,'15070400-3eb6-4f8a-b1ba-3379fb753357')")
source=source.replace('Capture417A1','Capture537Home').replace('417A1','537Home').replace('417a1','537home')
source=source.replace('7344','7354').replace('Derived/Campaign401_500/Progress.json','Derived/Campaign501_600/Progress.json')
source=source.replace("host=subprocess.Popen([str(image)",
    "launch_info=subprocess.STARTUPINFO();launch_info.dwFlags|=subprocess.STARTF_USESHOWWINDOW;launch_info.wShowWindow=0\nhost=subprocess.Popen([str(image)")
source=source.replace("'--source=desktop_shortcut'],creationflags=subprocess.CREATE_NO_WINDOW)",
    "'--source=desktop_shortcut'],startupinfo=launch_info,creationflags=subprocess.CREATE_NO_WINDOW)")
start=source.index("q=subprocess.run([sys.executable,str(P/'position_research_window.py')]")
end=source.index('\ntime.sleep(45)',start)
source=source[:start]+source[end:]
source=source.replace("template=re.sub(r'^OLD_HOLD_SHA", "template=template.replace('Levels 101-200','Levels 501-600').replace('saved Level537Home with three moves remaining','saved Home537 with no active attempt')\ntemplate=re.sub(r'^OLD_HOLD_SHA",1)
source=source.replace('Inspect actualnative417state before resume;18 confirmed inputs and three moves remaining. No input replay.',
    'Inspect actual native Home537 after restart. No active attempt; pending reward-panel tap remains unverified. No input replay.')
source=source.replace('saved Level417A1 with three moves remaining','saved Home537 with no active attempt')
destination=P/'recover_capture537home.py'
assert not destination.exists()
destination.write_text(source,encoding='utf-8')
compile(source,str(destination),'exec')
print(json.dumps(dict(confirmed_close=str(confirmed),recovery_helper=str(destination))))
