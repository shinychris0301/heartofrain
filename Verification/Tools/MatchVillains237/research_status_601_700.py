"""Read the current reference checkpoint and recent journals; no UI calls."""
from pathlib import Path
import json
R=Path(__file__).resolve().parents[3];P=R/'.verification-cache/MatchVillains237/Proposals';s=json.loads((P/'CurrentContinuation.json').read_bytes());d=s.get('continuous_driver',{});run=R/d.get('evidence','');events=[json.loads(l)for l in (run/'Decisions.jsonl').read_text().splitlines()]if(run/'Decisions.jsonl').is_file()else[]
keep=('phase','level','moves','frame','error','completed','seconds','receipt')
epoch=R/'Verification/Evidence/MatchVillains237/ADBBlueStacks'/('Boot_'+s['emulator']['boot']);actions=[json.loads(l)for l in (epoch/'Actions.jsonl').read_text().splitlines()]if(epoch/'Actions.jsonl').is_file()else[];captures=[r for r in actions if r.get('phase')=='capture'];last=captures[-1]if captures else{}
print(json.dumps({'cleared':s['cleared_through'],'level':s['current_level'],'attempt':s['current_attempt'],'status':s['task_status'],'epoch':s['emulator']['boot'],'adapter':s['adapter'],'driver':d,'events':[{k:r[k]for k in keep if k in r}for r in events[-3:]],'latest_capture':str(epoch/last['file'])if last else None}))
