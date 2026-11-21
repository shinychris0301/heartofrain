from pathlib import Path
import hashlib,json,shutil

ROOT=Path(__file__).resolve().parents[3]
REF=ROOT/'Verification/Evidence/MatchVillains237'
OUT=ROOT/'Verification/Evidence/GoldenHeart/Review454'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
clean_path=REF/'ADBBlueStacks/NativeCampaign/Attempts/L042_A01_FailedCheckpoint.json'
assisted_path=REF/'ADBBlueStacks/NativeCampaign/Levels/L042.json'
clean=read(clean_path);assisted=read(assisted_path)
assert clean['level']==assisted['level']==42
screens=[('Opening.png',clean['opening']['evidence']),('BeforeFirst.png',clean['accepted_actions'][0]['before_evidence']),('AfterFirst.png',clean['accepted_actions'][0]['after_evidence']),('SelectedOwnedStarters.png',assisted['opening']['prelevel_evidence']),('AssistedOpening.png',assisted['opening']['evidence']),('SealedPockets.png',assisted['accepted_actions'][0]['checked_counter_evidence'])]
verified=[]
for name,item in screens:
 p=REF/item['file'];assert sha(p)==item['sha256'];shutil.copy2(p,OUT/'Reference'/name)
 verified.append(dict(name=name,source=item['file'],sha256=sha(p)))
videos=[]
for attempt,ledger,sessions in [('cleanA01',clean,[0]),('assistedA02',assisted,[0,1,2])]:
 for index in sessions:
  for segment in ledger['video_sessions'][index]['segments']:
   p=REF/segment['file'];assert sha(p)==segment['sha256']
   videos.append(dict(attempt=attempt,source=segment['file'],sha256=sha(p)))
level=read(ROOT/'Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L042.json')
colors=[5,5,1,2,5,5,2,5,2,2]
assert [t['color'] for t in sorted(level['initialTiles'],key=lambda t:-t['y'])]==colors
report=dict(status='REVIEWED_NATIVE_REFERENCE454',level=42,ledgers=[dict(attempt='cleanA01',sha256=sha(clean_path),status='failed after16 initial moves plus5 Continue moves;not a clean win'),dict(attempt='assistedA02',sha256=sha(assisted_path),status='won in11 board moves with5 left;three selected owned starters plusowned row tool andHammer')],screenshots=verified,reviewedVideoSources=videos,native=dict(columns=9,rows=10,activeCells=90,moves=16,eggs=40,crates=40,cleanStartingPowers=0,afterCleanFirst=dict(eggs=34,crates=34,moves=15),assistedStartingPowers=3),openingColorsTopDown=colors,firstLocalGesture=dict(ax=4,ay=3,bx=4,by=2),observations=['Clean opening hasfour egg columns,left;four plain wooden crate columns,right;ten ordinary gems incenter.','A02 three powers are selected withowned inventory before entry;they are not default freebies.','Plain crates haveone-hit destruction andremain fixed whilecells beneath can be empty. The assisted Hammer hit reduces2 crates to1 without a second-hit stage.','Eggs descend into cleared spaces;contact cracks precede independent falling shell pieces.','New gems enter fromthe top orfall diagonally throughopen corners. Sealed pockets belowfixed crates are visible inthe native first assisted checkpoint.','Known egg/crate families have no repeated first-encounter tutorial.'],qualifications=['The first clean native turn leaves34 eggs and34 crates;local leaves28 and21. Later random refill,cascade length,contact priorities andpower births remain unproven.','Failed clean A01 andassisted successful A02 are separate attempts. Their moves,Continue andinventory are never merged.','Eight-move local automated no-stock clear does not establish human difficulty parity.','Approved original ivory/gold/purple egg andwood artwork is reused;not a pixel copy ofreference.','Retain our approved tool roles:Axeclears a column andRam a row. Do not change them to match reference tool naming.'])
(OUT/'ReferenceReview.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('PASS_REFERENCE454: separate clean/assisted provenance,6 screenshots,4 video sources and10 colors.')
