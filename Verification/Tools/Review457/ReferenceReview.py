from pathlib import Path
import hashlib,json,shutil,subprocess
R=Path(__file__).resolve().parents[3]; B=R/'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_f6c67ea0-7541-4db4-b9fe-784117dc5724'; O=R/'Verification/Evidence/GoldenHeart/Review457'; D=O/'Reference';D.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
actions=[json.loads(x) for x in (B/'Actions.jsonl').read_text(encoding='utf-8-sig').splitlines()]
captures=[j for j in actions if j.get('phase')=='capture' and '_L045_' in j.get('label','')]
verified=[]
for j in captures:
 p=B/j['file'];assert sha(p)==j['sha256'],p
 verified.append(dict(source=j['file'],sha256=j['sha256']))
names={
 'Prelevel.png':'20261110T214129_037475200_BS_L045_PlayNoOwnedStarters_before.png',
 'AssistedOpening.png':'20261110T214137_331633500_BS_L045_PlayNoOwnedStarters_after.png',
 'SeedBefore.png':'20261110T214936_135469800_BS_L045_ManualSeedGreenH3_before.png',
 'SeedAfter.png':'20261110T214941_599365900_BS_L045_ManualSeedGreenH3_after.png',
 'LastFloor.png':'20261110T221101_919053500_BS_L045_Q02_FinalFloor_3_before.png',
 'NextHome46.png':'20261110T221127_816056900_BS_L045_Q02_FinalFloor_3_after_retry_4.png'}
for name,src in names.items():
 assert any(Path(v['source']).name==src for v in verified),src
 shutil.copy2(B/'Screens'/src,D/name)
prefixes=['20261110T214045_324101000','20261110T214540_538882600','20261110T215018_758089900','20261110T215212_316017100','20261110T215403_334544400','20261110T220522_371648000','20261110T220735_146680900','20261110T221003_919616700']
videos=[]
for prefix in prefixes:
 p=B/'VideoSessions'/(prefix+'.json');j=json.loads(p.read_text(encoding='utf-8-sig'));assert j['status']=='stopped'
 for seg in j['segments']:
  f=B/seg['file'];assert sha(f)==seg['sha256'];videos.append(dict(session=prefix,source=seg['file'],sha256=sha(f)))
first=B/videos[0]['source']
subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-ss','48.5','-i',str(first),'-frames:v','1',str(D/'BeforeEventPlacement.png')],check=True)
subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-ss','46','-i',str(first),'-t','5','-vf','scale=-2:800','-an','-c:v','libx264','-crf','24',str(D/'EventPlacement.mp4')],check=True)
seed=next(v for v in videos if v['session']==prefixes[2]);subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-i',str(B/seed['source']),'-t','16','-vf','scale=-2:800','-an','-c:v','libx264','-crf','24',str(D/'SecondSeedContact.mp4')],check=True)
report=dict(status='REVIEWED_RAW_REFERENCE457',level=45,canonicalReviewedLedgerPresent=False,actionsSHA256=sha(B/'Actions.jsonl'),verifiedCaptures=verified,finalizedVideoSources=videos,selectedScreens=names,
 derivedCleanColors=dict(source=videos[0]['source'],sourceSHA256=videos[0]['sha256'],encodedSeekSeconds=48.5,derivedPNG='Reference/BeforeEventPlacement.png',derivedSHA256=sha(D/'BeforeEventPlacement.png'),nativeTopY10Colors=[5,4,5,4,5,4,5],nativeLowerY9Colors=[4,5,4,5,4,5,4]),
 native=dict(columns=8,rows=11,activeCells=83,openingMoves=20,eggs=63,seals=2,floorTargets=81,emptyBottomPurpleSeeds=2,bonusWingedBodies=5,ownedStarterSelections=0,timedTNT='expired',firstAidedMove=dict(movesLeft=19,eggs=59,seals=2,floor=81),seedContactBefore=dict(movesLeft=15,eggs=14,seals=2,floor=81),seedContactAfter=dict(movesLeft=14,eggs=14,seals=2,floor=79),lastObservedBoard=dict(movesLeft=5,eggs=0,seals=0,floor=1),lastObservedHome='Level46'),
 local=dict(columns=9,rows=11,activeCells=85,extraAdaptationCells=[[8,9],[8,10]],extraCellsCovered=True,openingMoves=20,eggs=63,seals=2,floorTargets=81,startingPowers=0,initialGems=16,ordinaryFirstSwap=[2,10,2,9]),
 observations=['Fourteen ordinary corridor gems are visible before five SkyDrop seekers replace entry bodies. Two bottom-left purple seed cells start empty.','Two fixed left-edge generators occupy1x2 footprints and send horizontal rays rightward. Our existing Guardian Seal art fits the historical setting.','Eggs are one-hit falling obstacles; powers are intercepted on crossing the beams while ordinary falling tiles pass. Existing approved seal rules andeffects are reused.','Matching through a purple seed visibly changes floor81 to79 while egg/seal goals stay14/2. Covered surface spreads with contact rather than being an ordinary removable obstacle.','The last reviewed board has no eggs/seals andone uncovered cell; subsequent captures show the Home Level46 button.'],
 qualifications=['No reviewed L045 campaign ledger exists. This report hashes raw captures andfinalized source recordings; transport completion is not treated as an accepted board move.','The native opening has five SkyDrop powers. Its first aided move andwinning run are not clean no-bonus balance comparisons. No accepted native move count or final move remainder is asserted.','The existing9-column adaptation adds two covered ordinary cells to an8-column reference. Exact geometry parity is not claimed.','Our own approved egg,seals,purple floor anddebris artwork is preserved. Exact native art,random refill,cascade/power targeting,audio andhuman difficulty are not established.'])
(O/'ReferenceReview.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('Verified',len(verified),'raw Level45 captures and',len(videos),'finalized video segments; recorded bounded reference qualifications.')
