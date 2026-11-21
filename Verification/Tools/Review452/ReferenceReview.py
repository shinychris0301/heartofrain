from pathlib import Path
import json,hashlib
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Verification/Evidence/GoldenHeart/Review452';REF=ROOT/'Verification/Evidence/MatchVillains237'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
l=json.loads((ROOT/'Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L040.json').read_text(encoding='utf-8-sig'))
ledger=REF/'ADBBlueStacks/NativeCampaign/Levels/L040.json';j=json.loads(ledger.read_text(encoding='utf-8-sig'))
video=REF/'ADBBlueStacks/Boot_24f2749b-596c-4ca4-a414-c9e2d6a40bec/Video/MV237_20261110T074630_213200100_0001.mp4'
first=j['accepted_actions'][0];before=REF/first['before_evidence']['file'];after=REF/first['after_evidence']['file']
assert sha(before)==first['before_evidence']['sha256'] and sha(after)==first['after_evidence']['sha256']
colors=[dict(referenceColumn=t['x']-1,referenceRowTopDown=9-t['y'],localX=t['x'],localY=t['y'],color=t['color']) for t in l['initialTiles'] if t['x']>=2]
assert len(colors)==42 and next(t for t in colors if t['localX']==6 and t['localY']==5)['color']==2
r=dict(status='REVIEWED_LOCAL_NATIVE_REFERENCE452',level=40,ledgerSHA256=sha(ledger),video=dict(path=video.relative_to(ROOT).as_posix(),sha256=sha(video),reviewedEntrySeconds=[92,98],cleanFrameSeconds=95.375),native=dict(columns=8,rows=10,activeCells=74,moves=18,crates=28,seals=2,soil=28,clearMoves=17,movesLeft=1,ownedHammers=2),adaptation=dict(columns=9,rows=10,activeCells=84,extraGemLane=1,nativeColumns1to7MapToLocal2to8=True,mappedCleanColors=colors,retainedExtraLaneColors=[t for t in l['initialTiles'] if t['x']==1]),entryAid=dict(removed=True,kind='Timed event orb;Bomb Hill delivery label visible',cleanUnderlyingColorAtLocal6_5=2,manualGrantAdded=False),firstAccepted=dict(nativeGesture=first['values'],mappedLocal=[3,4,4,4],beforeSHA256=sha(before),afterSHA256=sha(after),nativeCountersAfter=[17,28,2,28]),qualifications=['Visually reviewed clean entry,orb delivery,opening andfirst accepted checkpoint.','Exact later damage contacts,HP/refill priorities,audio andhuman balance are not established by this review.','Guardian Seal is the approved Murom adaptation of the reference laser;known30/35 rules remain version-bound.'])
(OUT/'ReferenceReview.json').write_text(json.dumps(r,indent=2)+'\n',encoding='utf-8')
print('Reference hashes and42 clean mapped colors verified.')
