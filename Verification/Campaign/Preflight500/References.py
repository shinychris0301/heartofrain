"""Re-check the survey files against the frozen campaign and newly simulated openings."""
import hashlib, json, sys, importlib, subprocess
from pathlib import Path
src=Path(__file__).resolve().parent
campaign=src.parent
repo=campaign.parents[1]
levels=repo/'Unity/Assets/HeartOfTheRain/M47/Data/Levels'
work=Path(sys.argv[1]).resolve()
assert work.is_relative_to(Path('F:/HOTR_BuildTemp'))
def read(f):return json.loads(Path(f).read_bytes())
def sha(f):return hashlib.sha256(Path(f).read_bytes()).hexdigest()
ch=int(sys.argv[2])
here=campaign/f'Chapter{ch}'
sys.path.insert(0,str(here))
def audit():
 out=[]
 if ch<=4:
  saved={n:val.lower() for line in (campaign/'Chapter10/EarlierLevels.sha256').read_text(encoding="utf-8").splitlines() for val,n in [line.split('  ')]}
  if ch==4:earlier={x['level']:x for x in read(here/'ReferenceAudit.json')['levels']}
 if ch in (5,6):
  subprocess.run([sys.executable,'-B',campaign/'Chapter4/audit_reference.py','--chapter',str(ch),'--check'],check=True)
  prior={x['level']:x for x in read(here/'ReferenceAudit.json')['levels']}
 if ch in (7,8):checker=importlib.import_module("review_reference")
 if ch in (9,10):checker=importlib.import_module("audit_openings")
 for n in range(50*ch-49,50*ch+1):
  level=levels/f'C{ch:02d}_L{n:03d}.json'
  data=read(level)
  raw=(work/f'Openings/Level{n}.json').read_bytes()
  snap=json.loads(raw)
  # Unity JsonUtility writes an unallocated array field as []. The player host writes null.
  for key in ('coveredFloorCells','petalCells','spikeTrapCells','diamondKeyCells','snowCells','snowmanCells','blueprintPins'):
   if snap[key] is None:snap[key]=[]
  raw=json.dumps(snap).encode()
  assert data['globalLevel']==n and snap['moves']==data['movesProposal'] and len(snap['pieces'])==len({(p['x'],p['y']) for p in snap['pieces']})
  active={(x['x'],x['y']) for x in data['activeCells']}
  assert all((p['x'],p['y']) in active for p in snap['pieces'])
  row=dict(level=n,definition=sha(level),cells=len(active),moves=snap['moves'],snapshot=hashlib.sha256(raw).hexdigest())
  if ch<=4:
   assert saved[level.name]==sha(level) and saved[level.name+'.meta']==sha(str(level)+'.meta')
   if ch==4:
    a=earlier[n]
    assert a['definitionSHA256'].lower()==sha(level) and a['cells']==len(active) and a['moves']==snap['moves']
   if ch==2:
    if n<73:old=read(campaign/'Chapter2Draft/Review051_072/SourceAudit.json')['levels'][n-51]['definitionSHA256']
    else:old=read(campaign/'Chapter2Draft/Approvals/Levels073-100.json')['approvedLevels'][n-73]['sha256']
    row['earlierReviewMatches']=old.lower()==sha(level)
   if ch==1:
    prior=read(campaign/f'Integrated001_100/Stages/L{n:03d}.json')
    row['earlierDevicePayloadMatches']=prior['definitionSHA256'].lower()==sha(level)
   row['scope']='Retained records only'
  if ch in (5,6):
   assert prior[n]['definitionSHA256'].lower()==sha(level)
   row['scope']='Source frames, mask and obstacle audit'
  if ch==7:
   values,_=checker.check_level(n,raw)
   row['scope']='Cell and group survey'
  if ch==8:
   values=checker.audit(n,raw)
   row['scope']='Cell and group survey'
  if ch in (9,10):
   original=read(checker.REFERENCE/f'Layouts/Level{n}.json')['reviewed_source']
   assert sha(repo/original['file'])==original['sha256'].lower(),n
   values=checker.audit(n,snap)
   row['scope']='Source frame hash, mask, counts, layers and piece footprints'
  out.append(row)
 (work/f'Survey{ch}.json').write_text(json.dumps(out,indent=2),encoding='utf-8')
 print('chapter',ch,len(out),'checked',sum(x['cells'] for x in out),'cells')
if __name__=='__main__':audit()
