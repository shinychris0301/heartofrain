from pathlib import Path
import json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Verification/Evidence/GoldenHeart/Review453';REF=ROOT/'Verification/Evidence/MatchVillains237'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
p=REF/'ADBBlueStacks/NativeCampaign/Levels/L041.json';j=json.loads(p.read_text(encoding='utf-8-sig'));first=j['accepted_actions'][0]
items=[('Introduction.png',j['opening']['evidence']),('Opening.png',first['before_evidence']),('AfterFirst.png',first['after_evidence'])];verified=[]
for name,e in items:
 f=REF/e['file'];assert sha(f)==e['sha256'];shutil.copy2(f,OUT/'Reference'/name);verified.append(dict(name=name,file=e['file'],sha256=sha(f)))
l=json.loads((ROOT/'Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L041.json').read_text(encoding='utf-8-sig'))
sources=[]
for v in j['video_sessions'][:3]:
 for part in v['segments']:
  f=REF/part['file'];assert sha(f)==part['sha256'];sources.append(dict(file=part['file'],sha256=sha(f)))
r=dict(status='REVIEWED_NATIVE_REFERENCE453',level=41,ledgerSHA256=sha(p),screenshots=verified,reviewedVideos=sources,native=dict(columns=9,rows=9,activeCells=81,moves=18,eggs=63,startingPowers=0,acceptedBoardMoves=10,movesLeft=8,ownedCannon=1,afterFirstEggs=43),openingColors=[dict(referenceColumn=t['x'],referenceRowTopDown=8-t['y'],localX=t['x'],localY=t['y'],color=t['color']) for t in l['initialTiles']],firstLocalGesture=[8,5,7,5],observed=['Full9x9 layout withseven egg columns andtwo gem columns.','Eggs move downward into spaces cleared by adjacent matches.','Initial egg destruction is followed by several visible gem matches andordinary earned power births.','Fragments leave the contact in different directions andcontinue falling during refill.'],qualifications=['An aided native ten-move clear is not human difficulty evidence.','Native first63to43 includes cascades;universal eggHP/hatching or special power grant rules cannot be inferred from the total alone.','Our first63to58 and9-move no-stock route are not exact native refill/RNG/contact parity.','No extra starter orowned Cannon is granted in this preview.'])
(OUT/'ReferenceReview.json').write_text(json.dumps(r,indent=2)+'\n',encoding='utf-8');print('Reference screenshots/video hashes and18 mapped colors recorded.')
